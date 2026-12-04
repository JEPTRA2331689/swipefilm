namespace swipefilm.Auth
{
    // swipefilm/Services/TmdbService.cs
    using System.Text.Json;
    using global::swipefilm.Models;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Caching.Memory;
    using Microsoft.Extensions.Configuration;


    namespace swipefilm.Services
    {
        public class TmdbService
        {
            // Étiquettes TMDB qui décrivent la production, pas le contenu : elles
            // dominaient les profils (presque tous les blockbusters les portent).
            // TMDB classe les spectacles d'humour en « Comédie » : ils gonflaient
            // ce genre dans le profil et ramenaient des films de comédie (et
            // inversement). On les isole dans un genre « Stand-up » à part.
            public const string StandUpKeyword = "stand-up comedy";
            public const string StandUpGenre = "Stand-up";

            public static string[] TagStandUp(string[] genres, string[] keywords) =>
                keywords.Contains(StandUpKeyword)
                    ? genres.Select(g => g is "Comédie" or "Comedy" ? StandUpGenre : g)
                        .Append(StandUpGenre).Distinct().ToArray()
                    : genres;

            public static readonly HashSet<string> NoiseKeywords =
            [
                "duringcreditsstinger", "aftercreditsstinger", "post-credits scene",
                "sequel", "prequel", "remake", "reboot", "spin off",
                "woman director", "3d", "imax", "live action remake",
                "based on novel or book", "based on young adult novel", "based on short story",
                "based on play or musical", "based on video game", "based on tv series",
                "duringcredits", "stinger",
            ];

            private readonly HttpClient _http;
            private readonly AppDbContext _db;
            private readonly IMemoryCache _cache;
            private readonly string _apiKey;

            public TmdbService(
                IHttpClientFactory httpClientFactory,
                AppDbContext db,
                IMemoryCache cache,
                IConfiguration config)
            {
                _http = httpClientFactory.CreateClient("Tmdb");
                _db = db;
                _cache = cache;
                _apiKey = config["Tmdb:ApiKey"]
                    ?? throw new InvalidOperationException("Tmdb:ApiKey manquant");
            }

            // ─── Cartes légères (feed/recommandations) ─────────────────────
            // Contrairement à GetMovieDetailsAsync/GetSeriesDetailsAsync (page
            // détail, un seul appel), celles-ci sont appelées ~100x par page
            // d'accueil chargée — pas d'append_to_response (credits/keywords
            // inutiles ici), et un cache court en mémoire pour ne pas refaire
            // le même appel TMDB à chaque utilisateur qui voit le même titre.

            /// <summary>true si TMDB marque le film « adult ». null si TMDB est injoignable.</summary>
            public async Task<bool?> IsMovieAdultAsync(int tmdbId)
            {
                var cacheKey = $"movieadult:{tmdbId}";
                if (_cache.TryGetValue(cacheKey, out bool cachedAdult)) return cachedAdult;
                try
                {
                    var response = await _http.GetAsync(
                        $"https://api.themoviedb.org/3/movie/{tmdbId}?api_key={_apiKey}");
                    if (!response.IsSuccessStatusCode) return null;
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                    var adult = json.TryGetProperty("adult", out var a) && a.ValueKind == JsonValueKind.True;
                    _cache.Set(cacheKey, adult, TimeSpan.FromHours(24));
                    return adult;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    return null;
                }
            }

            public async Task<MovieCardDto?> GetMovieCardAsync(int tmdbId, string locale)
            {
                var cacheKey = $"moviecard:{tmdbId}:{locale}";
                if (_cache.TryGetValue(cacheKey, out MovieCardDto? cached)) return cached;

                try
                {
                    var response = await _http.GetAsync(
                        $"https://api.themoviedb.org/3/movie/{tmdbId}" +
                        $"?api_key={_apiKey}&language={locale}");

                    if (!response.IsSuccessStatusCode) return null;

                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                    var card = new MovieCardDto(
                        Title: json.GetProperty("title").GetString() ?? "",
                        PosterPath: json.TryGetProperty("poster_path", out var pp) && pp.ValueKind != JsonValueKind.Null
                            ? pp.GetString() : null,
                        BackdropPath: json.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind != JsonValueKind.Null
                            ? bp.GetString() : null,
                        Overview: json.TryGetProperty("overview", out var ov) ? ov.GetString() : null
                    );

                    _cache.Set(cacheKey, card, TimeSpan.FromHours(6));
                    return card;
                }
                catch { return null; }
            }

            public async Task<MovieCardDto?> GetSeriesCardAsync(int tmdbId, string locale)
            {
                var cacheKey = $"seriescard:{tmdbId}:{locale}";
                if (_cache.TryGetValue(cacheKey, out MovieCardDto? cached)) return cached;

                try
                {
                    var response = await _http.GetAsync(
                        $"https://api.themoviedb.org/3/tv/{tmdbId}" +
                        $"?api_key={_apiKey}&language={locale}");

                    if (!response.IsSuccessStatusCode) return null;

                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                    var card = new MovieCardDto(
                        Title: json.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                        PosterPath: json.TryGetProperty("poster_path", out var pp) && pp.ValueKind != JsonValueKind.Null
                            ? pp.GetString() : null,
                        BackdropPath: json.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind != JsonValueKind.Null
                            ? bp.GetString() : null,
                        Overview: json.TryGetProperty("overview", out var ov) ? ov.GetString() : null
                    );

                    _cache.Set(cacheKey, card, TimeSpan.FromHours(6));
                    return card;
                }
                catch { return null; }
            }

            // ─── Bande-annonce — appelée seulement au survol (4s), jamais en
            // masse pour tout un carrousel/toute une page. Cache long (les
            // bandes-annonces ne changent quasiment jamais).

            public async Task<string?> GetMovieTrailerAsync(int tmdbId)
                => await GetTrailerAsync("movie", tmdbId);

            public async Task<string?> GetSeriesTrailerAsync(int tmdbId)
                => await GetTrailerAsync("tv", tmdbId);

            private async Task<string?> GetTrailerAsync(string endpointType, int tmdbId)
            {
                var cacheKey = $"trailer:{endpointType}:{tmdbId}";
                if (_cache.TryGetValue(cacheKey, out string? cached)) return cached;

                try
                {
                    var response = await _http.GetAsync(
                        $"https://api.themoviedb.org/3/{endpointType}/{tmdbId}/videos" +
                        $"?api_key={_apiKey}");

                    if (!response.IsSuccessStatusCode) return null;

                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                    if (!json.TryGetProperty("results", out var results)) return null;

                    var videos = results.EnumerateArray()
                        .Where(v => v.TryGetProperty("site", out var site)
                                 && site.GetString() == "YouTube")
                        .ToList();

                    string? Key(JsonElement v) =>
                        v.ValueKind == JsonValueKind.Undefined
                            ? null
                            : v.TryGetProperty("key", out var k) ? k.GetString() : null;

                    // Priorité : Trailer officiel > Trailer > Teaser
                    var best =
                        Key(videos.FirstOrDefault(v =>
                            v.TryGetProperty("type", out var t) && t.GetString() == "Trailer"
                            && v.TryGetProperty("official", out var o) && o.GetBoolean()))
                        ?? Key(videos.FirstOrDefault(v =>
                            v.TryGetProperty("type", out var t) && t.GetString() == "Trailer"))
                        ?? Key(videos.FirstOrDefault(v =>
                            v.TryGetProperty("type", out var t) && t.GetString() == "Teaser"));

                    _cache.Set(cacheKey, best, TimeSpan.FromHours(24));
                    return best;
                }
                catch { return null; }
            }

            // ─── Enrichir tous les films sans métadonnées ─────────────────

            // Genres, casting et mots-clés ne bougent presque jamais : inutile de
            // retélécharger tout le catalogue chaque semaine.
            private const int MetadataRefreshDays = 30;
            // ~6 appels simultanés × ~150 ms ≈ 40 req/s, sous la limite TMDB (~50/s).
            private const int EnrichConcurrency = 6;
            private const int EnrichBatchSize = 100;

            public async Task EnrichAllMoviesAsync()
            {
                var cutoff = DateTime.UtcNow.AddDays(-MetadataRefreshDays);
                var movies = await _db.Movies
                    .Where(m => m.CachedAt == DateTime.MinValue || m.CachedAt < cutoff)
                    .ToListAsync();

                await EnrichInBatchesAsync(movies, MovieEndpoint, ApplyMovieDetails, m => m.Title);
            }

            // ─── Enrichir un film spécifique ──────────────────────────────

            public async Task EnrichMovieAsync(Movie movie)
            {
                if (await FetchDetailsAsync(MovieEndpoint(movie)) is not { } json) return;
                ApplyMovieDetails(movie, json);
                await _db.SaveChangesAsync();
            }

            private static string MovieEndpoint(Movie movie) =>
                movie.ContentType == "movie" ? $"movie/{movie.TmdbId}" : $"tv/{movie.TmdbId}";

            private async Task<JsonElement?> FetchDetailsAsync(string endpoint)
            {
                for (var attempt = 0; attempt < 3; attempt++)
                {
                    using var response = await _http.GetAsync(
                        $"https://api.themoviedb.org/3/{endpoint}" +
                        $"?api_key={_apiKey}" +
                        $"&language=fr-FR" +
                        $"&append_to_response=credits,keywords,external_ids");

                    if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1 << attempt));
                        continue;
                    }
                    if (!response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"TMDB {response.StatusCode} pour {endpoint}");
                        return null;
                    }
                    return await response.Content.ReadFromJsonAsync<JsonElement>();
                }
                Console.WriteLine($"TMDB 429 persistant pour {endpoint}");
                return null;
            }

            // Appels TMDB en parallèle, application et sauvegarde en série : le
            // DbContext n'accepte pas d'opérations concurrentes.
            private async Task EnrichInBatchesAsync<T>(
                List<T> items, Func<T, string> endpoint, Action<T, JsonElement> apply, Func<T, string> title)
            {
                using var gate = new SemaphoreSlim(EnrichConcurrency);

                foreach (var batch in items.Chunk(EnrichBatchSize))
                {
                    var fetched = await Task.WhenAll(batch.Select(async item =>
                    {
                        await gate.WaitAsync();
                        try
                        {
                            return (Item: item, Json: await FetchDetailsAsync(endpoint(item)));
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Erreur TMDB pour {title(item)}: {ex.Message}");
                            return (Item: item, Json: (JsonElement?)null);
                        }
                        finally
                        {
                            gate.Release();
                        }
                    }));

                    foreach (var (item, json) in fetched)
                    {
                        if (json is not { } j) continue;
                        try { apply(item, j); }
                        catch (Exception ex) { Console.WriteLine($"Erreur TMDB pour {title(item)}: {ex.Message}"); }
                    }

                    await _db.SaveChangesAsync();
                }
            }

            private static void ApplyMovieDetails(Movie movie, JsonElement json)
            {
                // Titre
                movie.Title = movie.ContentType == "movie"
                    ? json.GetProperty("title").GetString() ?? movie.Title
                    : json.GetProperty("name").GetString() ?? movie.Title;

                movie.OriginalTitle = movie.ContentType == "movie"
                    ? json.TryGetProperty("original_title", out var ot)
                        ? ot.GetString() : null
                    : json.TryGetProperty("original_name", out var on)
                        ? on.GetString() : null;

                // Synopsis
                movie.Overview = json.TryGetProperty("overview", out var ov)
                    ? ov.GetString() : null;

                // Images
                movie.PosterPath = json.TryGetProperty("poster_path", out var pp)
                    ? pp.GetString() : null;

                movie.BackdropPath = json.TryGetProperty("backdrop_path", out var bp)
                    ? bp.GetString() : null;

                // Date de sortie
                var dateStr = movie.ContentType == "movie"
                    ? json.TryGetProperty("release_date", out var rd)
                        ? rd.GetString() : null
                    : json.TryGetProperty("first_air_date", out var fd)
                        ? fd.GetString() : null;

                if (DateOnly.TryParse(dateStr, out var date))
                    movie.ReleaseDate = date;

                // Durée
                if (movie.ContentType == "movie"
                    && json.TryGetProperty("runtime", out var rt))
                    movie.RuntimeMinutes = rt.GetInt32();

                // Note et popularité
                if (json.TryGetProperty("vote_average", out var va))
                    movie.TmdbRating = va.GetSingle();

                // Note et popularité
                if (json.TryGetProperty("vote_count", out var vc))
                    movie.TmdbVoteCount = vc.GetInt32();

                if (json.TryGetProperty("popularity", out var pop))
                    movie.TmdbPopularity = pop.GetSingle();

                // Genres
                if (json.TryGetProperty("genres", out var genres))
                    movie.Genres = genres.EnumerateArray()
                        .Select(g => g.GetProperty("name").GetString()!)
                        .Where(g => g is not null)
                        .ToArray();
                if (json.TryGetProperty("original_language", out var originalLanguage))
                    movie.OriginalLanguage = originalLanguage.GetString();

                // TvdbId (séries uniquement — récupéré dans le même appel via
                // append_to_response=external_ids, pas d'aller-retour séparé
                // au moment de la demande Sonarr, cf. Overseerr/Jellyseerr)
                if (movie.ContentType != "movie"
                    && json.TryGetProperty("external_ids", out var externalIds)
                    && externalIds.TryGetProperty("tvdb_id", out var tvdbId)
                    && tvdbId.ValueKind == JsonValueKind.Number)
                    movie.TvdbId = tvdbId.GetInt32();

                // Keywords
                if (json.TryGetProperty("keywords", out var kw))
                {
                    var keywordList = movie.ContentType == "movie"
                        ? kw.TryGetProperty("keywords", out var kwList)
                            ? kwList : kw
                        : kw.TryGetProperty("results", out var kwRes)
                            ? kwRes : kw;

                    movie.Keywords = keywordList.EnumerateArray()
                        .Select(k => k.GetProperty("name").GetString()!)
                        .Where(k => k is not null && !NoiseKeywords.Contains(k))
                        .Take(10)
                        .ToArray();
                }
                movie.Genres = TagStandUp(movie.Genres, movie.Keywords);


                // Credits (réalisateurs + casting)
                if (json.TryGetProperty("credits", out var credits))
                {
                    // Réalisateurs
                    if (credits.TryGetProperty("crew", out var crew))
                        movie.Directors = crew.EnumerateArray()
                            .Where(c => c.GetProperty("job").GetString() == "Director")
                            .Select(c => c.GetProperty("name").GetString()!)
                            .Where(c => c is not null)
                            .ToArray();

                    // Top 5 acteurs
                    if (credits.TryGetProperty("cast", out var cast))
                        movie.CastTop5 = cast.EnumerateArray()
                            .Take(5)
                            .Select(c => c.GetProperty("name").GetString()!)
                            .Where(c => c is not null)
                            .ToArray();
                }

                movie.CachedAt = DateTime.UtcNow;
            }

            // ─── Enrichir toutes les séries sans métadonnées ──────────────

            public async Task EnrichAllSeriesAsync()
            {
                var cutoff = DateTime.UtcNow.AddDays(-MetadataRefreshDays);
                var series = await _db.Series
                    .Where(s => s.CachedAt == DateTime.MinValue || s.CachedAt < cutoff)
                    .ToListAsync();

                await EnrichInBatchesAsync(series, s => $"tv/{s.TmdbId}", ApplySeriesDetails, s => s.Title);
            }

            // ─── Enrichir une série spécifique ─────────────────────────────

            public async Task EnrichSeriesAsync(Series series)
            {
                if (await FetchDetailsAsync($"tv/{series.TmdbId}") is not { } json) return;
                ApplySeriesDetails(series, json);
                await _db.SaveChangesAsync();
            }

            private static void ApplySeriesDetails(Series series, JsonElement json)
            {
                series.Title = json.TryGetProperty("name", out var name)
                    ? name.GetString() ?? series.Title : series.Title;

                series.OriginalTitle = json.TryGetProperty("original_name", out var on)
                    ? on.GetString() : null;

                series.Overview = json.TryGetProperty("overview", out var ov)
                    ? ov.GetString() : null;

                series.PosterPath = json.TryGetProperty("poster_path", out var pp)
                    ? pp.GetString() : null;

                series.BackdropPath = json.TryGetProperty("backdrop_path", out var bp)
                    ? bp.GetString() : null;

                if (json.TryGetProperty("first_air_date", out var fd)
                    && DateOnly.TryParse(fd.GetString(), out var date))
                    series.FirstAirDate = date;

                if (json.TryGetProperty("vote_average", out var va))
                    series.TmdbRating = va.GetSingle();

                if (json.TryGetProperty("vote_count", out var vc))
                    series.TmdbVoteCount = vc.GetInt32();

                if (json.TryGetProperty("popularity", out var pop))
                    series.TmdbPopularity = pop.GetSingle();

                if (json.TryGetProperty("number_of_seasons", out var ns))
                    series.NumberOfSeasons = ns.GetInt32();

                if (json.TryGetProperty("number_of_episodes", out var ne))
                    series.NumberOfEpisodes = ne.GetInt32();

                if (json.TryGetProperty("genres", out var genres))
                    series.Genres = genres.EnumerateArray()
                        .Select(g => g.GetProperty("name").GetString()!)
                        .Where(g => g is not null)
                        .ToArray();

                if (json.TryGetProperty("original_language", out var originalLanguage))
                    series.OriginalLanguage = originalLanguage.GetString();

                if (json.TryGetProperty("external_ids", out var externalIds)
                    && externalIds.TryGetProperty("tvdb_id", out var tvdbId)
                    && tvdbId.ValueKind == JsonValueKind.Number)
                    series.TvdbId = tvdbId.GetInt32();

                // Créateurs — les séries n'ont pas de "Director" fiable au niveau
                // show, TMDB expose created_by séparément.
                if (json.TryGetProperty("created_by", out var createdBy))
                    series.CreatedBy = createdBy.EnumerateArray()
                        .Select(c => c.GetProperty("name").GetString()!)
                        .Where(c => c is not null)
                        .ToArray();

                if (json.TryGetProperty("keywords", out var kw)
                    && kw.TryGetProperty("results", out var kwResults))
                    series.Keywords = kwResults.EnumerateArray()
                        .Select(k => k.GetProperty("name").GetString()!)
                        .Where(k => k is not null && !NoiseKeywords.Contains(k))
                        .Take(10)
                        .ToArray();
                series.Genres = TagStandUp(series.Genres, series.Keywords);

                if (json.TryGetProperty("credits", out var credits)
                    && credits.TryGetProperty("cast", out var cast))
                    series.CastTop5 = cast.EnumerateArray()
                        .Take(5)
                        .Select(c => c.GetProperty("name").GetString()!)
                        .Where(c => c is not null)
                        .ToArray();

                series.CachedAt = DateTime.UtcNow;
            }

            // ─── Détail film — live, paramétré par région/langue utilisateur ─
            // Contrairement à EnrichMovieAsync (cache DB, sert au scoring,
            // langue fixe), ceci n'est jamais stocké : appelé à chaque
            // ouverture de fiche détail, avec la langue/région du user connecté.

            public async Task<MovieDetailDto?> GetMovieDetailsAsync(
                int tmdbId, string locale, string region)
            {
                var response = await _http.GetAsync(
                    $"https://api.themoviedb.org/3/movie/{tmdbId}" +
                    $"?api_key={_apiKey}" +
                    $"&language={locale}" +
                    $"&append_to_response=credits,release_dates");

                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                string? certification = null;
                if (json.TryGetProperty("release_dates", out var rd)
                    && rd.TryGetProperty("results", out var rdResults))
                {
                    foreach (var country in rdResults.EnumerateArray())
                    {
                        if (country.GetProperty("iso_3166_1").GetString() != region) continue;
                        certification = country.GetProperty("release_dates")
                            .EnumerateArray()
                            .Select(d => d.TryGetProperty("certification", out var c) ? c.GetString() : null)
                            .FirstOrDefault(c => !string.IsNullOrEmpty(c));
                        break;
                    }
                }

                var directors = json.TryGetProperty("credits", out var credits)
                    && credits.TryGetProperty("crew", out var crew)
                    ? crew.EnumerateArray()
                        .Where(c => c.GetProperty("job").GetString() == "Director")
                        .Select(c => c.GetProperty("name").GetString()!)
                        .ToArray()
                    : [];

                var cast = credits.ValueKind == JsonValueKind.Object
                    && credits.TryGetProperty("cast", out var castArr)
                    ? castArr.EnumerateArray().Take(10)
                        .Select(c => c.GetProperty("name").GetString()!)
                        .ToArray()
                    : [];

                return new MovieDetailDto(
                    TmdbId: tmdbId,
                    Title: json.GetProperty("title").GetString() ?? "",
                    OriginalTitle: json.TryGetProperty("original_title", out var ot) ? ot.GetString() : null,
                    Overview: json.TryGetProperty("overview", out var ov) ? ov.GetString() : null,
                    PosterPath: json.TryGetProperty("poster_path", out var pp) && pp.ValueKind != JsonValueKind.Null
                        ? pp.GetString() : null,
                    BackdropPath: json.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind != JsonValueKind.Null
                        ? bp.GetString() : null,
                    ReleaseDate: json.TryGetProperty("release_date", out var rdate)
                        && DateOnly.TryParse(rdate.GetString(), out var date) ? date : null,
                    RuntimeMinutes: json.TryGetProperty("runtime", out var rt) && rt.ValueKind == JsonValueKind.Number ? rt.GetInt32() : null,
                    Genres: json.TryGetProperty("genres", out var genres)
                        ? genres.EnumerateArray().Select(g => g.GetProperty("name").GetString()!).ToArray() : [],
                    Certification: certification,
                    Directors: directors,
                    CastTop10: cast,
                    TmdbRating: json.TryGetProperty("vote_average", out var va) ? va.GetSingle() : 0f,
                    TmdbVoteCount: json.TryGetProperty("vote_count", out var vc) ? vc.GetInt32() : 0,
                    TmdbPopularity: json.TryGetProperty("popularity", out var pop) ? pop.GetSingle() : 0f
                );
            }

            // ─── Détail série — même principe que le film, endpoint /tv ───

            public async Task<SeriesDetailDto?> GetSeriesDetailsAsync(
                int tmdbId, string locale, string region)
            {
                var response = await _http.GetAsync(
                    $"https://api.themoviedb.org/3/tv/{tmdbId}" +
                    $"?api_key={_apiKey}" +
                    $"&language={locale}" +
                    $"&append_to_response=credits,content_ratings");

                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                string? certification = null;
                if (json.TryGetProperty("content_ratings", out var cr)
                    && cr.TryGetProperty("results", out var crResults))
                {
                    var match = crResults.EnumerateArray()
                        .FirstOrDefault(c => c.GetProperty("iso_3166_1").GetString() == region);

                    if (match.ValueKind == JsonValueKind.Object
                        && match.TryGetProperty("rating", out var rating))
                        certification = rating.GetString();
                }

                var createdBy = json.TryGetProperty("created_by", out var cb)
                    ? cb.EnumerateArray().Select(c => c.GetProperty("name").GetString()!).ToArray() : [];

                var cast = json.TryGetProperty("credits", out var credits)
                    && credits.TryGetProperty("cast", out var castArr)
                    ? castArr.EnumerateArray().Take(10)
                        .Select(c => c.GetProperty("name").GetString()!)
                        .ToArray()
                    : [];

                // ✅ season_number=0 = "Specials" TMDB — exclu, pas une vraie saison
                var seasons = json.TryGetProperty("seasons", out var seasonsArr)
                    ? seasonsArr.EnumerateArray()
                        .Select(s => new TmdbSeasonDto(
                            SeasonNumber: s.GetProperty("season_number").GetInt32(),
                            EpisodeCount: s.TryGetProperty("episode_count", out var ec) ? ec.GetInt32() : 0,
                            Name: s.TryGetProperty("name", out var sn) ? sn.GetString() : null,
                            PosterPath: s.TryGetProperty("poster_path", out var sp) && sp.ValueKind != JsonValueKind.Null
                                ? sp.GetString() : null
                        ))
                        .Where(s => s.SeasonNumber > 0)
                        .OrderBy(s => s.SeasonNumber)
                        .ToArray()
                    : [];

                return new SeriesDetailDto(
                    TmdbId: tmdbId,
                    Title: json.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                    OriginalTitle: json.TryGetProperty("original_name", out var on) ? on.GetString() : null,
                    Overview: json.TryGetProperty("overview", out var ov) ? ov.GetString() : null,
                    PosterPath: json.TryGetProperty("poster_path", out var pp) && pp.ValueKind != JsonValueKind.Null
                        ? pp.GetString() : null,
                    BackdropPath: json.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind != JsonValueKind.Null
                        ? bp.GetString() : null,
                    FirstAirDate: json.TryGetProperty("first_air_date", out var fd)
                        && DateOnly.TryParse(fd.GetString(), out var date) ? date : null,
                    NumberOfSeasons: json.TryGetProperty("number_of_seasons", out var ns) ? ns.GetInt32() : 0,
                    NumberOfEpisodes: json.TryGetProperty("number_of_episodes", out var ne) ? ne.GetInt32() : 0,
                    Genres: json.TryGetProperty("genres", out var genres)
                        ? genres.EnumerateArray().Select(g => g.GetProperty("name").GetString()!).ToArray() : [],
                    Certification: certification,
                    CreatedBy: createdBy,
                    CastTop10: cast,
                    TmdbRating: json.TryGetProperty("vote_average", out var va) ? va.GetSingle() : 0f,
                    TmdbVoteCount: json.TryGetProperty("vote_count", out var vc) ? vc.GetInt32() : 0,
                    TmdbPopularity: json.TryGetProperty("popularity", out var pop) ? pop.GetSingle() : 0f,
                    Seasons: seasons
                );
            }

            // ─── Populaires — fallback quand le moteur de reco n'a rien à
            // proposer (catalogue vide/utilisateur neuf) et décor de fond des
            // pages login/signup/onboarding (avant authentification, jamais
            // de données sensibles ici — juste ce que TMDB expose déjà en public).

            public async Task<List<TmdbPopularItemDto>> GetPopularMoviesAsync(int page)
            {
                var response = await _http.GetAsync(
                    $"https://api.themoviedb.org/3/movie/popular" +
                    $"?api_key={_apiKey}&language=fr-FR&page={page}");

                if (!response.IsSuccessStatusCode) return [];

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (!json.TryGetProperty("results", out var results)) return [];

                return results.EnumerateArray()
                    .Where(m => m.TryGetProperty("poster_path", out var pp) && pp.ValueKind != JsonValueKind.Null)
                    .Take(18)
                    .Select(m => new TmdbPopularItemDto(
                        TmdbId: m.GetProperty("id").GetInt32(),
                        Title: m.GetProperty("title").GetString() ?? "",
                        PosterPath: m.GetProperty("poster_path").GetString(),
                        BackdropPath: m.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind != JsonValueKind.Null
                            ? bp.GetString() : null,
                        TmdbRating: m.TryGetProperty("vote_average", out var va) ? va.GetSingle() : 0f,
                        ReleaseDate: m.TryGetProperty("release_date", out var rd)
                            && DateOnly.TryParse(rd.GetString(), out var date) ? date : null
                    ))
                    .ToList();
            }

            // ─── Extra fiche film — cast avec photos + tagline, en plus de ce
            // que GetMovieDetailsAsync renvoie déjà (pas de photos de cast ni
            // de tagline là-bas) ───────────────────────────────────────────

            public async Task<MovieExtraDto?> GetMovieExtraAsync(int tmdbId, string locale)
            {
                var response = await _http.GetAsync(
                    $"https://api.themoviedb.org/3/movie/{tmdbId}" +
                    $"?api_key={_apiKey}&language={locale}&append_to_response=credits");

                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                var directors = json.TryGetProperty("credits", out var credits)
                    && credits.TryGetProperty("crew", out var crew)
                    ? crew.EnumerateArray()
                        .Where(c => c.GetProperty("job").GetString() == "Director")
                        .Select(c => c.GetProperty("name").GetString()!)
                        .Take(3)
                        .ToArray()
                    : [];

                var cast = credits.ValueKind == JsonValueKind.Object
                    && credits.TryGetProperty("cast", out var castArr)
                    ? castArr.EnumerateArray().Take(5)
                        .Select(c => new MovieExtraCastDto(
                            Name: c.GetProperty("name").GetString() ?? "",
                            Character: c.TryGetProperty("character", out var ch) ? ch.GetString() ?? "" : "",
                            ProfilePath: c.TryGetProperty("profile_path", out var pp) && pp.ValueKind != JsonValueKind.Null
                                ? $"https://image.tmdb.org/t/p/w185{pp.GetString()}" : null
                        ))
                        .ToArray()
                    : [];

                return new MovieExtraDto(
                    Directors: directors,
                    Cast: cast,
                    BackdropPath: json.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind != JsonValueKind.Null
                        ? $"https://image.tmdb.org/t/p/original{bp.GetString()}" : null,
                    Tagline: json.TryGetProperty("tagline", out var tl) && tl.ValueKind != JsonValueKind.Null
                        ? tl.GetString() : null
                );
            }

            // ─── Recherche par titre (fallback si pas de TmdbId) ─────────

            public async Task<int?> SearchTmdbIdAsync(string title, int? year, string type)
            {
                var endpoint = type == "movie" ? "search/movie" : "search/tv";
                var yearParam = year.HasValue
                    ? $"&{'p'}rimary_release_year={year}" : "";

                var response = await _http.GetAsync(
                    $"https://api.themoviedb.org/3/{endpoint}" +
                    $"?api_key={_apiKey}" +
                    $"&query={Uri.EscapeDataString(title)}" +
                    $"&language=fr-FR" +
                    $"&include_adult=false" +
                    yearParam
                );

                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                var results = json.GetProperty("results");

                if (!results.EnumerateArray().Any()) return null;

                return results.EnumerateArray()
                    .First()
                    .GetProperty("id")
                    .GetInt32();
            }

            // ─── Recherche utilisateur (page /search) ────────────────────
            // /search/multi renvoie films + séries + personnes en un appel —
            // on ne garde que movie/tv, les personnes ne sont pas pertinentes ici.

            public async Task<TmdbSearchResultDto?> SearchMultiAsync(string query, string locale, int page)
            {
                var response = await _http.GetAsync(
                    $"https://api.themoviedb.org/3/search/multi" +
                    $"?api_key={_apiKey}" +
                    $"&query={Uri.EscapeDataString(query)}" +
                    $"&language={locale}" +
                    $"&page={page}" +
                    $"&include_adult=false");

                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (!json.TryGetProperty("results", out var resultsEl)) return null;

                var items = resultsEl.EnumerateArray()
                    .Where(r => r.TryGetProperty("media_type", out var mt)
                             && (mt.GetString() == "movie" || mt.GetString() == "tv"))
                    .Select(r =>
                    {
                        var mediaType = r.GetProperty("media_type").GetString()!;
                        var isMovie = mediaType == "movie";

                        var title = isMovie
                            ? (r.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "")
                            : (r.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "");

                        var dateStr = isMovie
                            ? (r.TryGetProperty("release_date", out var rd) ? rd.GetString() : null)
                            : (r.TryGetProperty("first_air_date", out var fad) ? fad.GetString() : null);

                        return new TmdbSearchItemDto(
                            TmdbId: r.GetProperty("id").GetInt32(),
                            MediaType: mediaType,
                            Title: title,
                            PosterPath: r.TryGetProperty("poster_path", out var pp) && pp.ValueKind != JsonValueKind.Null
                                ? pp.GetString() : null,
                            Overview: r.TryGetProperty("overview", out var ov) ? ov.GetString() : null,
                            ReleaseDate: dateStr is not null && DateOnly.TryParse(dateStr, out var date) ? date : null,
                            TmdbRating: r.TryGetProperty("vote_average", out var va) ? va.GetSingle() : 0f
                        );
                    })
                    .ToList();

                var totalPages = json.TryGetProperty("total_pages", out var tp) ? tp.GetInt32() : 1;

                return new TmdbSearchResultDto(items, page, totalPages);
            }
        }

        public record MovieCardDto(
            string Title,
            string? PosterPath,
            string? BackdropPath,
            string? Overview
        );

        public record MovieDetailDto(
            int TmdbId,
            string Title,
            string? OriginalTitle,
            string? Overview,
            string? PosterPath,
            string? BackdropPath,
            DateOnly? ReleaseDate,
            int? RuntimeMinutes,
            string[] Genres,
            string? Certification,
            string[] Directors,
            string[] CastTop10,
            float TmdbRating,
            int TmdbVoteCount,
            float TmdbPopularity
        );

        public record SeriesDetailDto(
            int TmdbId,
            string Title,
            string? OriginalTitle,
            string? Overview,
            string? PosterPath,
            string? BackdropPath,
            DateOnly? FirstAirDate,
            int NumberOfSeasons,
            int NumberOfEpisodes,
            string[] Genres,
            string? Certification,
            string[] CreatedBy,
            string[] CastTop10,
            float TmdbRating,
            int TmdbVoteCount,
            float TmdbPopularity,
            TmdbSeasonDto[] Seasons
        );

        // ✅ Liste complète des saisons telles que TMDB les connaît — inclut
        // les saisons que l'utilisateur ne possède pas encore, contrairement à
        // la table locale SeriesSeasons qui n'est peuplée qu'au fil des sync
        // Jellyfin/Plex (donc uniquement les saisons déjà possédées).
        public record TmdbSeasonDto(
            int SeasonNumber,
            int EpisodeCount,
            string? Name,
            string? PosterPath
        );

        public record TmdbSearchItemDto(
            int TmdbId,
            string MediaType, // "movie" | "tv"
            string Title,
            string? PosterPath,
            string? Overview,
            DateOnly? ReleaseDate,
            float TmdbRating
        );

        public record TmdbSearchResultDto(
            List<TmdbSearchItemDto> Results,
            int Page,
            int TotalPages
        );

        // ✅ Forme alignée sur le type `Movie` du frontend (types/index.ts) —
        // pas le DTO complet, juste ce qu'un poster de fallback affiche.
        public record TmdbPopularItemDto(
            int TmdbId,
            string Title,
            string? PosterPath,
            string? BackdropPath,
            float TmdbRating,
            DateOnly? ReleaseDate
        );

        public record MovieExtraCastDto(
            string Name,
            string Character,
            string? ProfilePath
        );

        public record MovieExtraDto(
            string[] Directors,
            MovieExtraCastDto[] Cast,
            string? BackdropPath,
            string? Tagline
        );
    }
}
