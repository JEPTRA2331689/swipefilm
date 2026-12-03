// swipefilm/Auth/MediaRequestService.cs
using Microsoft.EntityFrameworkCore;
using swipefilm.Models;

namespace swipefilm.Auth
{
    /// <summary>
    /// Demandes de films/séries. Seerr décide de tout (approbation, quotas,
    /// qualité, envoi à Radarr/Sonarr) ; SwipeFilm crée la demande au nom de
    /// l'utilisateur et tient une copie locale à jour (SyncFromSeerrAsync).
    /// </summary>
    public class MediaRequestService
    {
        private readonly AppDbContext _db;
        private readonly SeerrService _seerr;
        private readonly ILogger<MediaRequestService> _logger;

        public MediaRequestService(
            AppDbContext db, SeerrService seerr, ILogger<MediaRequestService> logger)
        {
            _db = db;
            _seerr = seerr;
            _logger = logger;
        }

        // ─── Créer une demande ────────────────────────────────────────

        public async Task<MediaRequest> CreateRequestAsync(
            Guid userId, Guid? movieId, Guid? seriesId, List<int>? seasonNumbers = null)
        {
            if ((movieId is null) == (seriesId is null))
                throw new InvalidOperationException(
                    "Il faut renseigner soit un film soit une série, jamais les deux ni aucun");
            if (!_seerr.IsConfigured)
                throw new SeerrException("Les demandes sont désactivées : Seerr n'est pas configuré.");

            var user = await _db.Users.FindAsync(userId)
                ?? throw new KeyNotFoundException("Utilisateur introuvable");

            var type = movieId.HasValue ? MediaRequestType.Movie : MediaRequestType.Tv;
            int tmdbId;
            if (movieId.HasValue)
            {
                tmdbId = (await _db.Movies.FindAsync(movieId.Value)
                    ?? throw new KeyNotFoundException("Film introuvable")).TmdbId;
                if (await _db.MediaRequests.AnyAsync(r => r.UserId == userId && r.MovieId == movieId
                        && r.Status != RequestStatus.Declined && r.Status != RequestStatus.Failed))
                    throw new InvalidOperationException("Tu as déjà demandé ce film");
            }
            else
            {
                tmdbId = (await _db.Series.FindAsync(seriesId!.Value)
                    ?? throw new KeyNotFoundException("Série introuvable")).TmdbId;
            }

            var seerrUserId = await _seerr.ResolveUserIdAsync(user);
            if (user.SeerrUserId != seerrUserId)
                user.SeerrUserId = seerrUserId;

            var seasons = seasonNumbers?.Distinct().Order().ToList();
            var created = await _seerr.CreateRequestAsync(seerrUserId, type, tmdbId, seasons);

            var request = new MediaRequest
            {
                Id = Guid.NewGuid(),
                SeerrRequestId = created.Id,
                UserId = userId,
                MovieId = movieId,
                SeriesId = seriesId,
                Type = type,
                Status = SeerrService.MapStatus(created),
                RequestedAt = DateTime.UtcNow,
                Seasons = SeasonsOf(created, seasons),
            };
            if (request.Status == RequestStatus.Available) request.AvailableAt = DateTime.UtcNow;
            _db.MediaRequests.Add(request);

            await AddToListAsync(userId, movieId, seriesId);
            await _db.SaveChangesAsync();
            return request;
        }

        // ─── Annuler (demande en attente uniquement) ─────────────────

        public async Task CancelAsync(Guid requestId, Guid userId, bool isAdmin)
        {
            var request = await _db.MediaRequests.Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == requestId)
                ?? throw new KeyNotFoundException("Demande introuvable");

            if (request.UserId != userId && !isAdmin)
                throw new UnauthorizedAccessException("Ce n'est pas ta demande");
            if (request.Status != RequestStatus.Pending)
                throw new InvalidOperationException("Seules les demandes en attente peuvent être annulées");

            if (request.SeerrRequestId is { } seerrId && _seerr.IsConfigured)
            {
                var seerrUserId = request.User.SeerrUserId
                    ?? await _seerr.ResolveUserIdAsync(request.User);
                await _seerr.DeleteRequestAsync(seerrUserId, seerrId);
            }

            _db.MediaRequests.Remove(request);
            await _db.SaveChangesAsync();
        }

        // ─── Synchronisation depuis Seerr ─────────────────────────────

        /// <summary>
        /// Aligne la copie locale sur Seerr : statuts, demandes faites
        /// directement dans Seerr, demandes supprimées. Rattache aussi les
        /// demandes d'avant Seerr (par utilisateur + TMDB) et supprime celles
        /// que Seerr ne connaît pas. Ne supprime rien si la liste est incomplète.
        /// </summary>
        public async Task SyncFromSeerrAsync()
        {
            if (!_seerr.IsConfigured) return;

            var startedAt = DateTime.UtcNow;
            var seerrRequests = await _seerr.GetAllRequestsAsync();
            if (seerrRequests is null) return;

            var seerrUsers = await _seerr.GetUsersAsync();
            var users = await _db.Users.Where(u => !u.IsGuest).ToListAsync();

            // Seerr user id → utilisateur SwipeFilm
            var userBySeerrId = new Dictionary<int, User>();
            foreach (var user in users)
            {
                var match = SeerrService.FindMatch(seerrUsers, user);
                if (user.SeerrUserId != match?.Id) user.SeerrUserId = match?.Id;
                if (match is not null) userBySeerrId[match.Id] = user;
            }

            var local = await _db.MediaRequests
                .Include(r => r.Seasons).Include(r => r.Movie).Include(r => r.Series)
                .ToListAsync();
            var byseerrId = local.Where(r => r.SeerrRequestId is not null)
                .ToDictionary(r => r.SeerrRequestId!.Value);
            var legacy = local.Where(r => r.SeerrRequestId is null).ToList();

            var tmdbIds = seerrRequests.Select(r => r.Media?.TmdbId ?? 0).Where(id => id > 0).ToHashSet();
            var movies = await _db.Movies.Where(m => tmdbIds.Contains(m.TmdbId))
                .ToDictionaryAsync(m => m.TmdbId);
            var series = await _db.Series.Where(s => tmdbIds.Contains(s.TmdbId))
                .ToDictionaryAsync(s => s.TmdbId);

            var seen = new HashSet<int>();
            int added = 0, linked = 0, updated = 0;

            foreach (var sr in seerrRequests)
            {
                seen.Add(sr.Id);
                if (sr.Media is null || sr.RequestedBy is null) continue;
                var status = SeerrService.MapStatus(sr);
                var isMovie = (sr.Type ?? sr.Media.MediaType) == "movie";

                if (!byseerrId.TryGetValue(sr.Id, out var request))
                {
                    if (!userBySeerrId.TryGetValue(sr.RequestedBy.Id, out var owner)) continue;

                    // Demande d'avant Seerr pour le même titre et le même utilisateur ?
                    request = legacy.FirstOrDefault(r => r.UserId == owner.Id && (isMovie
                        ? r.Movie?.TmdbId == sr.Media.TmdbId
                        : r.Series?.TmdbId == sr.Media.TmdbId));

                    if (request is not null)
                    {
                        legacy.Remove(request);
                        request.SeerrRequestId = sr.Id;
                        linked++;
                    }
                    else
                    {
                        var movieId = isMovie ? movies.GetValueOrDefault(sr.Media.TmdbId)?.Id : null;
                        var seriesId = isMovie ? null : series.GetValueOrDefault(sr.Media.TmdbId)?.Id;
                        // Titre absent du catalogue local : il y entrera au prochain import.
                        if (movieId is null && seriesId is null) continue;

                        request = new MediaRequest
                        {
                            Id = Guid.NewGuid(),
                            SeerrRequestId = sr.Id,
                            UserId = owner.Id,
                            MovieId = movieId,
                            SeriesId = seriesId,
                            Type = isMovie ? MediaRequestType.Movie : MediaRequestType.Tv,
                            RequestedAt = sr.CreatedAt,
                            Seasons = SeasonsOf(sr, null),
                        };
                        _db.MediaRequests.Add(request);
                        added++;
                    }
                }

                if (request.Status != status)
                {
                    request.Status = status;
                    updated++;
                }
                if (status is RequestStatus.Available && request.AvailableAt is null)
                    request.AvailableAt = sr.UpdatedAt;
            }

            // Liste complète : ce que Seerr ne connaît pas (ou plus) disparaît.
            // Pas les demandes créées pendant la lecture, absentes de la liste.
            var removed = local.Where(r => r.RequestedAt < startedAt
                    && (r.SeerrRequestId is { } id ? !seen.Contains(id) : legacy.Contains(r)))
                .ToList();
            _db.MediaRequests.RemoveRange(removed);

            await _db.SaveChangesAsync();

            if (added + linked + updated + removed.Count > 0)
                _logger.LogInformation(
                    "Sync Seerr : {Added} ajoutées, {Linked} rattachées, {Updated} mises à jour, {Removed} supprimées",
                    added, linked, updated, removed.Count);
        }

        // ─── Disponibilité réelle (sync Jellyfin/Plex) ────────────────

        /// <summary>
        /// Confirme Available/PartiallyAvailable d'après la bibliothèque
        /// Jellyfin/Plex, sans attendre que Seerr ait rescanné — appelé après
        /// chaque sync du serveur média (toutes les 5 min).
        /// </summary>
        public async Task ConfirmAvailabilityAsync()
        {
            var pending = await _db.MediaRequests
                .Include(r => r.Seasons)
                .Where(r => r.Status == RequestStatus.Approved
                         || r.Status == RequestStatus.Downloading
                         || r.Status == RequestStatus.PartiallyAvailable)
                .ToListAsync();

            if (pending.Count == 0) return;

            foreach (var req in pending.Where(r => r.Type == MediaRequestType.Movie))
            {
                if (!await _db.ServerMovie.AnyAsync(sm => sm.MovieId == req.MovieId)) continue;
                req.Status = RequestStatus.Available;
                req.AvailableAt ??= DateTime.UtcNow;
            }

            foreach (var req in pending.Where(r => r.Type == MediaRequestType.Tv))
            {
                if (!req.Seasons.Any())
                {
                    if (!await _db.ServerSeries.AnyAsync(ss => ss.SeriesId == req.SeriesId)) continue;
                    req.Status = RequestStatus.Available;
                    req.AvailableAt ??= DateTime.UtcNow;
                    continue;
                }

                var wanted = req.Seasons.Select(s => s.SeasonNumber).ToHashSet();
                var present = (await _db.ServerSeriesSeasons
                    .Where(sss => sss.SeriesSeason.SeriesId == req.SeriesId)
                    .Select(sss => sss.SeriesSeason.SeasonNumber)
                    .ToListAsync()).ToHashSet();

                var ready = wanted.Count(present.Contains);
                if (ready == 0) continue;

                req.Status = ready == wanted.Count
                    ? RequestStatus.Available
                    : RequestStatus.PartiallyAvailable;
                if (req.Status == RequestStatus.Available)
                    req.AvailableAt ??= DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
        }

        // ─── Helpers ──────────────────────────────────────────────────

        private static List<MediaRequestSeason> SeasonsOf(SeerrRequest sr, List<int>? fallback)
        {
            var numbers = sr.Seasons is { Count: > 0 }
                ? sr.Seasons.Select(s => s.SeasonNumber)
                : fallback ?? [];
            return numbers.Distinct()
                .Select(n => new MediaRequestSeason { Id = Guid.NewGuid(), SeasonNumber = n })
                .ToList();
        }

        /// <summary>
        /// « Ma liste » se base sur les swipes à droite solo : une demande doit
        /// y apparaître sans dépendre d'un swipe préalable.
        /// </summary>
        private async Task AddToListAsync(Guid userId, Guid? movieId, Guid? seriesId)
        {
            var alreadyOnList = await _db.Swipes.AnyAsync(s =>
                s.UserId == userId && s.SessionId == null
                && s.Direction == SwipeDirection.Right
                && (movieId.HasValue ? s.MovieId == movieId : s.SeriesId == seriesId));

            if (!alreadyOnList)
                _db.Swipes.Add(new Swipe
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    MovieId = movieId,
                    SeriesId = seriesId,
                    Direction = SwipeDirection.Right,
                    DurationMs = 0,
                    ContextMode = SwipeContext.Solo,
                    CreatedAt = DateTime.UtcNow,
                });
        }
    }
}
