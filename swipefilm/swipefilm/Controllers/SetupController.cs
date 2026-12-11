// swipefilm/Controllers/SetupController.cs
using System.Text.Json;
using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using swipefilm.Auth;
using swipefilm.Models;

namespace swipefilm.Controllers
{
    [ApiController]
    [Route("api/setup")]
    public class SetupController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly AuthManager _authManager;
        private readonly IAppConfigService _config;

        public SetupController(
            AppDbContext db,
            UserManager<User> userManager,
            AuthManager authManager,
            IAppConfigService config)
        {
            _db = db;
            _userManager = userManager;
            _authManager = authManager;
            _config = config;
        }

        // ─── Vérifie si le setup est nécessaire ──────────────────────
        // Appelé au démarrage de l'app mobile pour savoir où rediriger

        [HttpGet("status")]
        public async Task<IActionResult> GetStatus()
        {
            var hasAdmin = (await _userManager.GetUsersInRoleAsync("Admin")).Any();
            return Ok(new { IsSetupComplete = _config.IsSetupComplete, HasAdmin = hasAdmin });
        }

        // ─── Étape 1 : compte admin ───────────────────────────────────

        [HttpPost("admin")]
        public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminDto dto)
        {
            // Bloque si déjà configuré
            if (_config.IsSetupComplete)
                return BadRequest(new { Error = "L'application est déjà configurée" });

            // Vérifie qu'il n'y a pas déjà un admin
            var existingAdmin = await _userManager.GetUsersInRoleAsync("Admin");
            if (existingAdmin.Any())
                return BadRequest(new { Error = "Un administrateur existe déjà" });

            var user = new User
            {
                Email = dto.Email,
                UserName = dto.Email,
                DisplayName = dto.DisplayName,
                CreatedAt = DateTime.UtcNow,
                // ✅ Sans ça, le compte reste sur DefaultUser — bloqué par tous
                // les [RequirePermission(Permission.Admin)] du reste du setup
                // (test Radarr/Sonarr, /me, etc.)
                Permissions = (long)Permission.FullAdmin,
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            await _userManager.AddToRoleAsync(user, "Admin");
            await _authManager.SignInAsync(HttpContext, user);

            return Ok(new
            {
                UserId = user.Id,
                Message = "Compte admin créé — passez à l'étape serveur"
            });
        }

        // ─── Étape 1b : Adresse publique ───────────────────────────────
        // Toujours explicite, jamais deviné depuis Request.Host (localhost,
        // mauvais port derrière un proxy…) : c'est l'adresse encodée dans le
        // QR code des sessions. Modifiable ensuite dans Paramètres.

        [HttpPost("public-url")]
        public async Task<IActionResult> ConfigurePublicUrl([FromBody] SetupPublicUrlDto dto)
        {
            // Anonyme pendant l'onboarding seulement ; ensuite c'est
            // PUT /api/settings/public-url, réservé aux admins.
            if (_config.IsSetupComplete)
                return BadRequest(new { Error = "L'application est déjà configurée" });

            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            if (!admins.Any())
                return BadRequest(new { Error = "Créez d'abord le compte admin (étape 1)" });

            await _config.SetPublicUrlAsync(dto.Url);

            return Ok(new
            {
                Message = "Adresse publique enregistrée",
                NextStep = "media-server",
                PublicUrl = _config.GetPublicUrl(),
            });
        }

        [HttpPost("public-url/skip")]
        public IActionResult SkipPublicUrl() =>
            Ok(new { Message = "Adresse publique non renseignée", NextStep = "media-server" });

        // ─── Étape 2 : connexion serveur + import users ───────────────

        [HttpPost("server")]
        public async Task<IActionResult> ConfigureServer([FromBody] SetupServerDto dto)
        {
            if (_config.IsSetupComplete)
                return BadRequest(new { Error = "L'application est déjà configurée" });

            if (!string.IsNullOrWhiteSpace(dto.Url)
                && await ProbeServerTypeAsync(dto.Url) is { } detected
                && detected != dto.Type)
            {
                return BadRequest(new
                {
                    Error = $"Cette URL pointe vers un serveur {detected}, pas {dto.Type}. Choisis le bon type de serveur."
                });
            }

            // Récupère l'admin
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            var admin = admins.FirstOrDefault();
            if (admin is null)
                return BadRequest(new { Error = "Créez d'abord le compte admin (étape 1)" });

            // La première synchronisation part juste après et a besoin de TMDB.
            if (_config.GetTmdbApiKey() is null)
                return BadRequest(new { Error = "Renseignez d'abord la clé TMDB" });

            // ✅ Configure l'unique serveur de l'instance
            ServerSettings server;
            try
            {
                server = await _config.ConfigureServerAsync(new AddServerDto(
                    FriendlyName: dto.FriendlyName,
                    Type: dto.Type,
                    ApiKey: dto.ApiKey,
                    Username: dto.Username,
                    Password: dto.Password,
                    Url: dto.Url
                ));
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning("Setup serveur {Type} échoué : {Reason}", dto.Type, ex.Message);
                return BadRequest(new { Error = $"Connexion impossible : {ex.Message}" });
            }

            // ✅ Ce que ConfigureServerAsync a réellement résolu et sauvegardé —
            // dto.ApiKey peut être null (flux username/password), et dto.Url
            // peut être vide pour Plex (résolu dynamiquement à l'auth).
            var resolvedUrl = server.Url;
            var resolvedToken = server.Token;

            // Importe et synchronise les utilisateurs depuis Jellyfin/Plex
            var (imported, adminsImported) = await ImportUsersFromServerAsync(
                server, dto.Type, resolvedUrl, resolvedToken);

            // Marque le setup comme terminé
            await _config.MarkSetupCompleteAsync();

            var defaultPermSetting = await _db.AppSettings.FindAsync("DefaultPermissions");
            if (defaultPermSetting is null)
            {
                _db.AppSettings.Add(new AppSettings
                {
                    Key = "DefaultPermissions",
                    Value = ((long)Permission.DefaultUser).ToString() // 4128
                });
                await _db.SaveChangesAsync();
            }

            return Ok(new
            {
                Message = "Serveur configuré",
                UsersImported = imported,
                AdminsImported = adminsImported,
                NextStep = "seerr" // étape optionnelle, via PUT /api/seerr
            });
        }

        private static readonly HttpClient ProbeClient = new() { Timeout = TimeSpan.FromSeconds(5) };

        // null = type indéterminé (serveur injoignable) : on laisse ConfigureServerAsync trancher.
        private static async Task<ServerType?> ProbeServerTypeAsync(string url)
        {
            var baseUrl = url.TrimEnd('/');
            var jellyfin = ResponseContainsAsync($"{baseUrl}/System/Info/Public", "\"ProductName\"");
            var plex = ResponseContainsAsync($"{baseUrl}/identity", "machineIdentifier");
            await Task.WhenAll(jellyfin, plex);

            if (jellyfin.Result) return ServerType.Jellyfin;
            if (plex.Result) return ServerType.Plex;
            return null;
        }

        private static async Task<bool> ResponseContainsAsync(string url, string marker)
        {
            try
            {
                using var response = await ProbeClient.GetAsync(url);
                return response.IsSuccessStatusCode
                    && (await response.Content.ReadAsStringAsync()).Contains(marker, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ─── Import users depuis Jellyfin/Plex ───────────────────────

        private async Task<(int imported, int admins)> ImportUsersFromServerAsync(
            ServerSettings server, ServerType type, string url, string apiKey)
        {
            int imported = 0;
            int adminCount = 0;

            // ✅ Chaque utilisateur nouvellement importé (pas ceux qui existaient
            // déjà) doit avoir sync + profil + discover lancés en tâche de fond,
            // pour avoir des recommandations dès sa première visite.
            var newlyImported = new List<Guid>();

            // ✅ Récupère les permissions par défaut depuis AppSettings
            var defaultSetting = await _db.AppSettings.FindAsync("DefaultPermissions");
            var defaultPerms = long.TryParse(defaultSetting?.Value, out var dp)
                ? dp
                : (long)Permission.DefaultUser;

            if (type == ServerType.Jellyfin)
            {
                var users = await GetJellyfinUsersAsync(url, apiKey);

                foreach (var u in users)
                {
                    // ✅ Identifiant primaire = JellyfinUserId
                    var existingByJellyfinId = await _db.Users
                        .FirstOrDefaultAsync(x => x.JellyfinUserId == u.ServerId);

                    if (existingByJellyfinId is not null)
                    {
                        // ✅ Met à jour les permissions si le statut admin a changé
                        var shouldBeAdmin = u.IsAdmin;
                        var isCurrentlyAdmin = existingByJellyfinId.IsAdmin;

                        if (shouldBeAdmin != isCurrentlyAdmin)
                        {
                            existingByJellyfinId.Permissions = shouldBeAdmin
                                ? (long)Permission.FullAdmin
                                : defaultPerms;
                        }
                        continue;
                    }

                    // ✅ Gère les doublons d'email
                    var email = $"{u.Name.ToLower().Trim()}@jellyfin.local";
                    var emailConflict = await _userManager.FindByEmailAsync(email);
                    var (serverLocale, serverRegion) = await GetJellyfinServerLocaleAsync(url, apiKey);

                    if (emailConflict is not null)
                        email = $"{u.Name.ToLower().Trim()}.{u.ServerId[..8]}@jellyfin.local";

                    var newUser = new User
                    {
                        Email = email,
                        UserName = email,
                        DisplayName = u.Name,
                        CreatedAt = DateTime.UtcNow,
                        JellyfinUserId = u.ServerId,
                        // ✅ Admin Jellyfin → FullAdmin, sinon permissions par défaut
                        Permissions = u.IsAdmin
                            ? (long)Permission.FullAdmin
                            : defaultPerms,
                        Locale = serverLocale,   // ex: "fr" depuis UICulture "fr-FR"
                        Region = serverRegion,   // ex: "FR" depuis MetadataCountryCode
                        OriginalLanguage = serverLocale,   // même valeur — langue préférée = locale serveur
                    };

                    var tempPassword = $"{Guid.NewGuid():N}{Guid.NewGuid():N}"[..16] + "Aa1!";
                    var result = await _userManager.CreateAsync(newUser, tempPassword);
                    if (!result.Succeeded)
                    {
                        Console.WriteLine($"[Setup] Échec import {u.Name}: " +
                            string.Join(", ", result.Errors.Select(e => e.Description)));
                        continue;
                    }

                    // ✅ Rôle Identity gardé pour la compatibilité ASP.NET
                    // mais la vraie autorisation passe par Permissions (bitmask)
                    await _userManager.AddToRoleAsync(newUser, u.IsAdmin ? "Admin" : "User");
                    if (u.IsAdmin) adminCount++;

                    // ✅ Plus besoin de créer une ligne serveur par utilisateur —
                    // il y en a un seul, partagé (newUser.JellyfinUserId suffit).
                    newlyImported.Add(newUser.Id);
                    imported++;
                }

                await _db.SaveChangesAsync();
            }
            else
            {
                var users = await GetPlexUsersAsync(url, apiKey);

                foreach (var u in users)
                {
                    // ✅ Plex — déduplique par PlexUserId si disponible, sinon par email
                    var existing = string.IsNullOrEmpty(u.ServerId)
                        ? await _userManager.FindByEmailAsync(u.Email)
                        : await _db.Users.FirstOrDefaultAsync(
                            x => x.PlexUserId == u.ServerId);

                    if (existing is not null)
                    {
                        // ✅ Met à jour les permissions si changement
                        var shouldBeAdmin = u.IsAdmin;
                        if (existing.IsAdmin != shouldBeAdmin)
                        {
                            existing.Permissions = shouldBeAdmin
                                ? (long)Permission.FullAdmin
                                : defaultPerms;
                        }
                        continue;
                    }

                    var newUser = new User
                    {
                        Email = u.Email,
                        UserName = u.Email,
                        DisplayName = u.Name,
                        CreatedAt = DateTime.UtcNow,
                        PlexUserId = u.ServerId,
                        // ✅ Même logique que Jellyfin
                        Permissions = u.IsAdmin
                            ? (long)Permission.FullAdmin
                            : defaultPerms
                    };

                    var tempPassword = Guid.NewGuid().ToString("N")[..12] + "Aa1!";
                    var result = await _userManager.CreateAsync(newUser, tempPassword);
                    if (!result.Succeeded)
                    {
                        Console.WriteLine($"[Setup] Échec import Plex {u.Name}: " +
                            string.Join(", ", result.Errors.Select(e => e.Description)));
                        continue;
                    }

                    await _userManager.AddToRoleAsync(newUser, u.IsAdmin ? "Admin" : "User");
                    if (u.IsAdmin) adminCount++;

                    // ✅ Plus besoin de créer une ligne serveur par utilisateur —
                    // il y en a un seul, partagé (newUser.PlexUserId suffit).
                    newlyImported.Add(newUser.Id);
                    imported++;
                }

                await _db.SaveChangesAsync();
            }

            // ✅ Sync + profil + discover en tâche de fond pour chaque nouvel
            // utilisateur — après SaveChangesAsync pour que les lignes existent
            // déjà en base quand le job Hangfire s'exécute.
            foreach (var userId in newlyImported)
            {
                BackgroundJob.Enqueue<SyncBackgroundJobService>(
                    "default",
                    x => x.OnboardNewUserAsync(userId));
            }

            return (imported, adminCount);
        }

        private async Task<(string locale, string region)> GetJellyfinServerLocaleAsync(
    string url, string apiKey)
        {
            try
            {
                using var http = new HttpClient();
                var response = await JellyfinHttp.GetAsync(http, 
                    $"{url}/System/Configuration", apiKey);

                if (!response.IsSuccessStatusCode)
                    return ("en", "US"); // ✅ fallback sécurisé

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                // ✅ UICulture retourne "fr-FR" ou "en-US" — on veut juste "fr" ou "en"
                var uiCulture = json.TryGetProperty("UICulture", out var ui)
                    ? ui.GetString() ?? "en-US"
                    : "en-US";

                // ✅ MetadataCountryCode retourne "FR", "US", "CA" directement
                var region = json.TryGetProperty("MetadataCountryCode", out var rc)
                    ? rc.GetString() ?? "US"
                    : "US";

                // ✅ Extrait "fr" depuis "fr-FR"
                var locale = uiCulture.Contains('-')
                    ? uiCulture.Split('-')[0].ToLower()
                    : uiCulture.ToLower();

                return (locale, region.ToUpper());
            }
            catch
            {
                return ("en", "US"); // ✅ fallback si le serveur ne répond pas
            }
        }

        private async Task<List<ServerUser>> GetJellyfinUsersAsync(string url, string apiKey)
        {
            using var http = new HttpClient();
            var response = await JellyfinHttp.GetAsync(http, $"{url}/Users", apiKey);
            if (!response.IsSuccessStatusCode) return [];

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            var users = new List<ServerUser>();

            foreach (var u in json.EnumerateArray())
            {
                var jellyfinId = u.GetProperty("Id").GetString() ?? "";
                var name = u.GetProperty("Name").GetString() ?? "";

                // ✅ IsAdministrator est dans Policy — confirmé sur tes données réelles
                // jeph et lg ont IsAdministrator=true, les autres false
                var isAdmin = u.TryGetProperty("Policy", out var policy)
                    && policy.TryGetProperty("IsAdministrator", out var adminProp)
                    && adminProp.GetBoolean();

                // ✅ IsDisabled — skip les comptes désactivés
                var isDisabled = u.TryGetProperty("Policy", out var policy2)
                    && policy2.TryGetProperty("IsDisabled", out var disabledProp)
                    && disabledProp.GetBoolean();

                if (isDisabled) continue;

                // ✅ Jellyfin n'expose PAS l'email — on génère comme Seerr le fait
                // Format : username@jellyfin.local (simple et prévisible)
                var email = $"{name.ToLower().Trim()}@jellyfin.local";

                users.Add(new ServerUser(
                    ServerId: jellyfinId,
                    Name: name,
                    Email: email,
                    IsAdmin: isAdmin
                ));
            }

            return users;
        }

        private async Task<List<ServerUser>> GetPlexUsersAsync(string url, string apiKey)
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.Add("X-Plex-Token", apiKey);
            http.DefaultRequestHeaders.Add("Accept", "application/json");

            var response = await http.GetAsync($"{url}/accounts");
            if (!response.IsSuccessStatusCode) return [];

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            var users = new List<ServerUser>();

            var accounts = json
                .GetProperty("MediaContainer")
                .GetProperty("Account");

            foreach (var u in accounts.EnumerateArray())
            {
                users.Add(new ServerUser(
                    ServerId: u.GetProperty("id").GetInt32().ToString(),
                    Name: u.GetProperty("name").GetString() ?? "",
                    Email: u.TryGetProperty("email", out var e)
                        ? e.GetString() ?? "" : "",
                    IsAdmin: u.TryGetProperty("homeAdmin", out var ha)
                        && ha.GetBoolean()
                ));
            }

            return users;
        }
        // Étape 3 (Seerr, optionnelle) : PUT /api/seerr, réservé à l'admin connecté.
    }


    // ─── DTOs ─────────────────────────────────────────────────────────

    public record CreateAdminDto(string Email, string Password, string DisplayName);

    public record SetupServerDto(
        string FriendlyName,
        ServerType Type,
        string Url,
        string? ApiKey = null,
        string? Username = null,
        string? Password = null
    );

    public record SetupPublicUrlDto(string? Url);

    internal record ServerUser(
        string ServerId,
        string Name,
        string Email,
        bool IsAdmin
    );
}