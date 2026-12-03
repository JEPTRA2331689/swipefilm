// swipefilm/Auth/SeerrService.cs
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using swipefilm.Models;

namespace swipefilm.Auth
{
    /// <summary>
    /// Client de l'API Seerr (successeur d'Overseerr/Jellyseerr), qui gère seul
    /// les demandes : approbation, quotas, qualité, envoi à Radarr/Sonarr.
    /// SwipeFilm n'utilise que la clé API admin ; l'en-tête X-API-User fait
    /// agir chaque appel au nom de l'utilisateur Seerr ciblé, donc ce sont ses
    /// permissions et quotas Seerr qui s'appliquent.
    /// </summary>
    public class SeerrService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IAppConfigService _config;
        private readonly ILogger<SeerrService> _logger;

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public SeerrService(
            IHttpClientFactory httpFactory, IAppConfigService config, ILogger<SeerrService> logger)
        {
            _httpFactory = httpFactory;
            _config = config;
            _logger = logger;
        }

        public bool IsConfigured => _config.GetSeerr() is not null;

        // ─── Connexion ────────────────────────────────────────────────

        /// <summary>Vérifie l'URL (status public) puis la clé (settings, authentifié).</summary>
        public async Task<(bool ok, string? version, string? error)> TestConnectionAsync(
            string url, string apiKey)
        {
            var baseUrl = url.Trim().TrimEnd('/');
            try
            {
                using var http = CreateClient(baseUrl, apiKey);
                var status = await http.GetAsync("api/v1/status");
                if (!status.IsSuccessStatusCode)
                    return (false, null, $"Seerr introuvable à cette adresse ({(int)status.StatusCode})");

                var version = (await status.Content.ReadFromJsonAsync<JsonElement>())
                    .TryGetProperty("version", out var v) ? v.GetString() : null;

                var settings = await http.GetAsync("api/v1/settings/main");
                if (settings.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    return (false, version, "Clé API Seerr refusée");
                if (!settings.IsSuccessStatusCode)
                    return (false, version, $"Seerr a répondu {(int)settings.StatusCode}");

                return (true, version, null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return (false, null, "Seerr injoignable à cette adresse");
            }
        }

        // ─── Utilisateurs ─────────────────────────────────────────────

        public async Task<List<SeerrUser>> GetUsersAsync()
        {
            using var http = CreateClient();
            var users = new List<SeerrUser>();
            for (var skip = 0; ; skip += 100)
            {
                var page = await GetJsonAsync<SeerrPage<SeerrUser>>(
                    http, $"api/v1/user?take=100&skip={skip}");
                users.AddRange(page.Results);
                if (page.Results.Count < 100) return users;
            }
        }

        /// <summary>
        /// Retrouve le compte Seerr d'un utilisateur SwipeFilm par son identifiant
        /// Jellyfin/Plex, et l'importe dans Seerr s'il n'y existe pas encore.
        /// </summary>
        public async Task<int> ResolveUserIdAsync(User user)
        {
            if (user.SeerrUserId is { } cached) return cached;

            var match = FindMatch(await GetUsersAsync(), user);
            if (match is not null) return match.Id;

            using var http = CreateClient();
            HttpResponseMessage response;
            if (user.JellyfinUserId is { } jellyfinId)
                response = await http.PostAsJsonAsync("api/v1/user/import-from-jellyfin",
                    new { jellyfinUserIds = new[] { jellyfinId } });
            else if (user.PlexUserId is { } plexId)
                response = await http.PostAsJsonAsync("api/v1/user/import-from-plex",
                    new { plexIds = new[] { plexId } });
            else
                throw new SeerrException(
                    "Ton compte n'est lié à aucun utilisateur Jellyfin/Plex : impossible de le retrouver dans Seerr.");

            if (response.IsSuccessStatusCode)
            {
                var imported = await response.Content.ReadFromJsonAsync<List<SeerrUser>>(Json) ?? [];
                match = FindMatch(imported, user) ?? FindMatch(await GetUsersAsync(), user);
                if (match is not null) return match.Id;
            }

            _logger.LogWarning("Import Seerr impossible pour {User} ({Status})",
                user.DisplayName, (int)response.StatusCode);
            throw new SeerrException(
                "Ton compte n'existe pas dans Seerr. Demande à l'admin de l'y importer.");
        }

        public static SeerrUser? FindMatch(IEnumerable<SeerrUser> seerrUsers, User user) =>
            seerrUsers.FirstOrDefault(s =>
                (user.JellyfinUserId is not null && SameJellyfinId(s.JellyfinUserId, user.JellyfinUserId))
                || (user.PlexUserId is not null && s.PlexId?.ToString() == user.PlexUserId));

        // Jellyfin renvoie ses GUID avec ou sans tirets selon l'endpoint.
        private static bool SameJellyfinId(string? a, string b) =>
            a is not null && string.Equals(a.Replace("-", ""), b.Replace("-", ""),
                StringComparison.OrdinalIgnoreCase);

        // ─── Demandes ─────────────────────────────────────────────────

        public async Task<SeerrRequest> CreateRequestAsync(
            int seerrUserId, MediaRequestType type, int tmdbId, IReadOnlyCollection<int>? seasons)
        {
            using var http = CreateClient(asUser: seerrUserId);
            object body = type == MediaRequestType.Movie
                ? new { mediaType = "movie", mediaId = tmdbId }
                : new { mediaType = "tv", mediaId = tmdbId,
                        seasons = seasons is { Count: > 0 } ? (object)seasons : "all" };

            var response = await http.PostAsJsonAsync("api/v1/request", body);
            if (!response.IsSuccessStatusCode)
                throw new SeerrException(await ErrorMessageAsync(response), response.StatusCode);

            return await response.Content.ReadFromJsonAsync<SeerrRequest>(Json)
                ?? throw new SeerrException("Réponse Seerr vide");
        }

        /// <summary>Seerr n'autorise un utilisateur à supprimer que ses demandes en attente.</summary>
        public async Task DeleteRequestAsync(int seerrUserId, int requestId)
        {
            using var http = CreateClient(asUser: seerrUserId);
            var response = await http.DeleteAsync($"api/v1/request/{requestId}");
            if (response.StatusCode == HttpStatusCode.NotFound) return;
            if (!response.IsSuccessStatusCode)
                throw new SeerrException(await ErrorMessageAsync(response), response.StatusCode);
        }

        /// <summary>Toutes les demandes, tous utilisateurs (clé admin). Null si la lecture a échoué.</summary>
        public async Task<List<SeerrRequest>?> GetAllRequestsAsync(int maxPages = 50)
        {
            using var http = CreateClient();
            var requests = new List<SeerrRequest>();
            try
            {
                for (var page = 0; page < maxPages; page++)
                {
                    var result = await GetJsonAsync<SeerrPage<SeerrRequest>>(
                        http, $"api/v1/request?take=100&skip={page * 100}&filter=all&sort=added");
                    requests.AddRange(result.Results);
                    if (result.Results.Count < 100) return requests;
                }
                return null; // tronqué : on ne déduit pas de suppressions d'une liste incomplète
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or SeerrException)
            {
                _logger.LogWarning("Lecture des demandes Seerr impossible : {Error}", ex.Message);
                return null;
            }
        }

        public string? WebUrl => _config.GetSeerr()?.Url;

        // ─── Correspondance des statuts ───────────────────────────────

        /// <summary>
        /// Statut de demande Seerr (1 en attente, 2 approuvée, 3 refusée, 4 échec,
        /// 5 terminée) combiné au statut du média (3 en cours, 4 partiel, 5 dispo).
        /// </summary>
        public static RequestStatus MapStatus(SeerrRequest r) => r.Status switch
        {
            1 => RequestStatus.Pending,
            3 => RequestStatus.Declined,
            4 => RequestStatus.Failed,
            _ => r.Media?.Status switch
            {
                5 => RequestStatus.Available,
                4 => RequestStatus.PartiallyAvailable,
                3 => RequestStatus.Downloading,
                _ => RequestStatus.Approved,
            },
        };

        // ─── HTTP ─────────────────────────────────────────────────────

        private HttpClient CreateClient(int? asUser = null)
        {
            var seerr = _config.GetSeerr()
                ?? throw new SeerrException("Seerr n'est pas configuré");
            var http = CreateClient(seerr.Url, seerr.ApiKey);
            if (asUser is { } id)
                http.DefaultRequestHeaders.Add("X-API-User", id.ToString());
            return http;
        }

        private HttpClient CreateClient(string baseUrl, string apiKey)
        {
            var http = _httpFactory.CreateClient("Seerr");
            http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(15);
            http.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
            return http;
        }

        private static async Task<T> GetJsonAsync<T>(HttpClient http, string path)
        {
            var response = await http.GetAsync(path);
            if (!response.IsSuccessStatusCode)
                throw new SeerrException(await ErrorMessageAsync(response), response.StatusCode);
            return await response.Content.ReadFromJsonAsync<T>(Json)
                ?? throw new SeerrException("Réponse Seerr vide");
        }

        private static async Task<string> ErrorMessageAsync(HttpResponseMessage response)
        {
            try
            {
                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (json.TryGetProperty("message", out var m) && m.GetString() is { Length: > 0 } msg)
                    return Translate(msg, response.StatusCode);
            }
            catch (JsonException) { }
            return Translate(null, response.StatusCode);
        }

        // Les messages Seerr sont en anglais ; on traduit les cas fréquents.
        private static string Translate(string? message, HttpStatusCode code)
        {
            var m = message?.ToLowerInvariant() ?? "";
            if (m.Contains("quota")) return "Quota de demandes Seerr atteint.";
            if (m.Contains("already")) return "Ce titre a déjà été demandé dans Seerr.";
            if (code == HttpStatusCode.Forbidden)
                return "Seerr refuse : ton compte n'a pas le droit de faire des demandes.";
            return message is null ? $"Seerr a répondu {(int)code}" : $"Seerr : {message}";
        }
    }

    public class SeerrException(string message, HttpStatusCode? status = null) : Exception(message)
    {
        public HttpStatusCode? Status { get; } = status;
    }

    // ─── DTO Seerr (seuls les champs utilisés) ──────────────────────────

    public record SeerrPage<T>(List<T> Results);

    public record SeerrUser(
        int Id,
        string? DisplayName,
        string? JellyfinUserId,
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? PlexId);

    public record SeerrMedia(int Id, int TmdbId, string? MediaType, int Status);

    public record SeerrRequestSeason(int SeasonNumber);

    public record SeerrRequest(
        int Id,
        int Status,
        string? Type,
        SeerrMedia? Media,
        SeerrUser? RequestedBy,
        List<SeerrRequestSeason>? Seasons,
        DateTime CreatedAt,
        DateTime UpdatedAt);
}
