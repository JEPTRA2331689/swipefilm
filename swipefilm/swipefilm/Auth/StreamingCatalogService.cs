using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using swipefilm.Auth.swipefilm.Services;
using swipefilm.Data;
using swipefilm.Models;

namespace swipefilm.Auth
{
    /// <summary>
    /// Importe chaque nuit le catalogue « inclus dans l'abonnement » des plateformes suivies,
    /// pour le pays de chaque utilisateur (TMDB discover, données JustWatch). Les titres
    /// manquants deviennent des Movie/Series ordinaires, enrichis ensuite par TmdbService.
    /// </summary>
    public class StreamingCatalogService
    {
        private const int RemoveAfterDays = 2;
        private const int Concurrency = 6;
        private const int MaxResultsPerQuery = 10_000; // plafond TMDB : 500 pages × 20
        private const int MaxPages = 500;

        private readonly HttpClient _http;
        private readonly AppDbContext _db;
        private readonly TmdbService _tmdb;
        private readonly string _apiKey;

        public StreamingCatalogService(
            IHttpClientFactory httpClientFactory, AppDbContext db, TmdbService tmdb, IConfiguration config)
        {
            _http = httpClientFactory.CreateClient("Tmdb");
            _db = db;
            _tmdb = tmdb;
            _apiKey = config["Tmdb:ApiKey"] ?? throw new InvalidOperationException("Tmdb:ApiKey manquant");
        }

        private sealed record DiscoverItem(
            int TmdbId, string Title, string? PosterPath, string? BackdropPath, string? Overview,
            string? Date, float Rating, int VoteCount, float Popularity, string? Language);

        // Deux synchros simultanées (lancement manuel + job de la nuit, ou une reprise
        // Hangfire) se marchent dessus sur les index d'unicité.
        [Hangfire.DisableConcurrentExecution(timeoutInSeconds: 60 * 60)]
        public async Task SyncAllAsync()
        {
            var regions = await _db.Users
                .Where(u => !u.IsGuest && u.Region != null && u.Region != "")
                .Select(u => u.Region!.ToUpper())
                .Distinct()
                .ToListAsync();
            if (regions.Count == 0) regions = ["CA"];

            var providers = await _db.StreamingProviders.Where(p => p.IsActive).ToListAsync();
            var now = DateTime.UtcNow;

            foreach (var region in regions)
            foreach (var provider in providers)
            foreach (var isMovie in new[] { true, false })
            {
                var (items, complete) = await FetchCatalogAsync(isMovie, provider.Id, region);
                await UpsertAsync(isMovie, provider.Id, region, items, now);

                // Une synchro incomplète (erreur réseau) ne doit rien retirer.
                if (complete) await RemoveStaleAsync(isMovie, provider.Id, region, now);

                Console.WriteLine(
                    $"[Streaming] {provider.Name} {region} {(isMovie ? "films" : "séries")} : " +
                    $"{items.Count} titres{(complete ? "" : " (incomplet)")}");
            }

            await _tmdb.EnrichAllMoviesAsync();
            await _tmdb.EnrichAllSeriesAsync();
        }

        // ─── Récupération du catalogue ────────────────────────────────

        private async Task<(List<DiscoverItem> Items, bool Complete)> FetchCatalogAsync(
            bool isMovie, int providerId, string region)
        {
            var first = await DiscoverPageAsync(isMovie, providerId, region, 1, null);
            if (first is null) return ([], false);

            var (firstItems, totalResults, totalPages) = first.Value;
            var queries = new List<(int Page, int? Year)>();

            if (totalResults <= MaxResultsPerQuery)
            {
                for (var p = 2; p <= Math.Min(totalPages, MaxPages); p++) queries.Add((p, null));
            }
            else
            {
                // Au-delà de 10 000 résultats, TMDB ne pagine plus : on découpe par année.
                // Les titres sans date de sortie sont alors ignorés (marginal).
                firstItems = [];
                for (var y = 1900; y <= DateTime.UtcNow.Year + 1; y++) queries.Add((1, y));
            }

            var all = new Dictionary<int, DiscoverItem>();
            foreach (var item in firstItems) all[item.TmdbId] = item;
            var complete = true;

            using var gate = new SemaphoreSlim(Concurrency);
            var pending = new List<(int Page, int? Year)>(queries);

            while (pending.Count > 0)
            {
                var results = await Task.WhenAll(pending.Select(async q =>
                {
                    await gate.WaitAsync();
                    try { return (q, Result: await DiscoverPageAsync(isMovie, providerId, region, q.Page, q.Year)); }
                    finally { gate.Release(); }
                }));

                pending = [];
                foreach (var (q, result) in results)
                {
                    if (result is null) { complete = false; continue; }
                    foreach (var item in result.Value.Items) all[item.TmdbId] = item;

                    // Première page d'une année : planifie les pages suivantes de cette année.
                    if (q.Year is not null && q.Page == 1)
                        for (var p = 2; p <= Math.Min(result.Value.TotalPages, MaxPages); p++)
                            pending.Add((p, q.Year));
                }
            }

            return (all.Values.ToList(), complete);
        }

        private async Task<(List<DiscoverItem> Items, int TotalResults, int TotalPages)?> DiscoverPageAsync(
            bool isMovie, int providerId, string region, int page, int? year)
        {
            var kind = isMovie ? "movie" : "tv";
            var dateField = isMovie ? "primary_release_date" : "first_air_date";
            var yearFilter = year is { } y ? $"&{dateField}.gte={y}-01-01&{dateField}.lte={y}-12-31" : "";

            var url = $"https://api.themoviedb.org/3/discover/{kind}?api_key={_apiKey}" +
                      $"&language=fr-FR&watch_region={region}&with_watch_providers={providerId}" +
                      $"&with_watch_monetization_types=flatrate&sort_by=popularity.desc" +
                      $"&page={page}{yearFilter}&include_adult=false";

            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    using var response = await _http.GetAsync(url);
                    if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1 << attempt));
                        continue;
                    }
                    if (!response.IsSuccessStatusCode) return null;

                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                    var items = json.GetProperty("results").EnumerateArray()
                        .Select(r => ParseItem(r, isMovie))
                        .Where(i => i is not null)
                        .Select(i => i!)
                        .ToList();
                    return (items, json.GetProperty("total_results").GetInt32(), json.GetProperty("total_pages").GetInt32());
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1 << attempt));
                }
            }
            return null;
        }

        private static DiscoverItem? ParseItem(JsonElement r, bool isMovie)
        {
            if (!r.TryGetProperty("id", out var id)) return null;
            static string? Str(JsonElement e, string name) =>
                e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

            return new DiscoverItem(
                id.GetInt32(),
                Str(r, isMovie ? "title" : "name") ?? Str(r, isMovie ? "original_title" : "original_name") ?? "",
                Str(r, "poster_path"),
                Str(r, "backdrop_path"),
                Str(r, "overview"),
                Str(r, isMovie ? "release_date" : "first_air_date"),
                r.TryGetProperty("vote_average", out var va) ? va.GetSingle() : 0f,
                r.TryGetProperty("vote_count", out var vc) ? vc.GetInt32() : 0,
                r.TryGetProperty("popularity", out var pop) ? pop.GetSingle() : 0f,
                Str(r, "original_language"));
        }

        // ─── Enregistrement ───────────────────────────────────────────

        private async Task UpsertAsync(
            bool isMovie, int providerId, string region, List<DiscoverItem> items, DateTime now)
        {
            if (items.Count == 0) return;
            var tmdbIds = items.Select(i => i.TmdbId).ToList();

            // TmdbId → Id interne, en créant les titres inconnus (enrichis plus tard).
            Dictionary<int, Guid> ids;
            if (isMovie)
            {
                ids = await _db.Movies.Where(m => m.ContentType == "movie" && tmdbIds.Contains(m.TmdbId))
                    .ToDictionaryAsync(m => m.TmdbId, m => m.Id);
                foreach (var i in items.Where(i => !ids.ContainsKey(i.TmdbId)))
                {
                    var movie = new Movie
                    {
                        Id = Guid.NewGuid(), TmdbId = i.TmdbId, Title = i.Title, ContentType = "movie",
                        PosterPath = i.PosterPath, BackdropPath = i.BackdropPath, Overview = i.Overview,
                        ReleaseDate = DateOnly.TryParse(i.Date, out var d) ? d : null,
                        TmdbRating = i.Rating, TmdbVoteCount = i.VoteCount, TmdbPopularity = i.Popularity,
                        OriginalLanguage = i.Language, CachedAt = DateTime.MinValue,
                    };
                    _db.Movies.Add(movie);
                    ids[i.TmdbId] = movie.Id;
                }
            }
            else
            {
                ids = await _db.Series.Where(s => tmdbIds.Contains(s.TmdbId))
                    .ToDictionaryAsync(s => s.TmdbId, s => s.Id);
                foreach (var i in items.Where(i => !ids.ContainsKey(i.TmdbId)))
                {
                    var series = new Series
                    {
                        Id = Guid.NewGuid(), TmdbId = i.TmdbId, Title = i.Title,
                        PosterPath = i.PosterPath, BackdropPath = i.BackdropPath, Overview = i.Overview,
                        FirstAirDate = DateOnly.TryParse(i.Date, out var d) ? d : null,
                        TmdbRating = i.Rating, TmdbVoteCount = i.VoteCount, TmdbPopularity = i.Popularity,
                        OriginalLanguage = i.Language, CachedAt = DateTime.MinValue,
                    };
                    _db.Series.Add(series);
                    ids[i.TmdbId] = series.Id;
                }
            }

            var existing = await _db.ProviderAvailabilities
                .Where(a => a.ProviderId == providerId && a.Region == region
                         && (isMovie ? a.MovieId != null : a.SeriesId != null))
                .ToDictionaryAsync(a => (isMovie ? a.MovieId : a.SeriesId)!.Value);

            foreach (var id in ids.Values.Distinct())
            {
                if (existing.TryGetValue(id, out var row))
                {
                    row.LastSeenAt = now;
                    continue;
                }
                _db.ProviderAvailabilities.Add(new ProviderAvailability
                {
                    Id = Guid.NewGuid(), ProviderId = providerId, Region = region,
                    MovieId = isMovie ? id : null, SeriesId = isMovie ? null : id,
                    FirstSeenAt = now, LastSeenAt = now,
                });
            }

            await _db.SaveChangesAsync();
            _db.ChangeTracker.Clear();
        }

        private Task RemoveStaleAsync(bool isMovie, int providerId, string region, DateTime now)
        {
            var cutoff = now.AddDays(-RemoveAfterDays);
            return _db.ProviderAvailabilities
                .Where(a => a.ProviderId == providerId && a.Region == region
                         && (isMovie ? a.MovieId != null : a.SeriesId != null)
                         && a.LastSeenAt < cutoff)
                .ExecuteDeleteAsync();
        }
    }
}
