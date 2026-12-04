// swipefilm/Controllers/MediaRequestController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using swipefilm.Auth;
using swipefilm.Auth.swipefilm.Services;
using swipefilm.Models;

namespace swipefilm.Controllers
{
    /// <summary>
    /// Demandes de l'utilisateur courant. L'approbation, le refus et les quotas
    /// se gèrent dans Seerr ; ici on crée, on liste et on annule.
    /// </summary>
    [ApiController]
    [Route("api/requests")]
    [Authorize]
    public class MediaRequestController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly MediaRequestService _requestService;
        private readonly TmdbService _tmdb;

        public MediaRequestController(AppDbContext db, MediaRequestService requestService, TmdbService tmdb)
        {
            _db = db;
            _requestService = requestService;
            _tmdb = tmdb;
        }

        private Guid CurrentUserId =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ─── GET /api/requests ────────────────────────────────────────

        [HttpGet]
        [RequirePermission(Permission.CanRequest)]
        public async Task<IActionResult> GetRequests(
            [FromQuery] RequestStatus? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var query = Detailed().Where(r => r.UserId == CurrentUserId);
            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            var total = await query.CountAsync();
            var requests = await query
                .OrderByDescending(r => r.RequestedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                Total = total,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize),
                Results = requests.Select(MapToDto)
            });
        }

        // ─── GET /api/requests/count ──────────────────────────────────

        [HttpGet("count")]
        [RequirePermission(Permission.CanRequest)]
        public async Task<IActionResult> GetCount()
        {
            var mine = _db.MediaRequests.Where(r => r.UserId == CurrentUserId);
            return Ok(new
            {
                MyTotal = await mine.CountAsync(),
                MyPending = await mine.CountAsync(r => r.Status == RequestStatus.Pending)
            });
        }

        // ─── POST /api/requests ───────────────────────────────────────

        [HttpPost]
        [RequirePermission(Permission.CanRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateRequestDto dto)
        {
            // Contrôle parental : refuse la demande d'un film marqué adulte.
            if (dto.MovieId is { } movieId)
            {
                var blockAdult = await _db.Users.Where(u => u.Id == CurrentUserId)
                    .Select(u => u.BlockAdultContent).FirstOrDefaultAsync();
                if (blockAdult)
                {
                    var tmdbId = await _db.Movies.Where(m => m.Id == movieId)
                        .Select(m => (int?)m.TmdbId).FirstOrDefaultAsync();
                    if (tmdbId is { } tid && await _tmdb.IsMovieAdultAsync(tid) == true)
                        return StatusCode(403, new
                        {
                            error = "Ce film est réservé aux adultes : le blocage du contenu pour adultes est activé sur ton compte."
                        });
                }
            }

            try
            {
                var created = await _requestService.CreateRequestAsync(
                    CurrentUserId, dto.MovieId, dto.SeriesId, dto.SeasonNumbers);

                var request = await Detailed().FirstAsync(r => r.Id == created.Id);
                return Ok(new
                {
                    Request = MapToDto(request),
                    AutoApproved = request.Status != RequestStatus.Pending,
                    Message = request.Status == RequestStatus.Pending
                        ? "Demande envoyée à Seerr — en attente d'approbation"
                        : "Demande approuvée par Seerr"
                });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
            catch (SeerrException ex)
            {
                // 403 (droits, quota) et 409 (déjà demandé) remontent tels quels.
                var code = ex.Status is { } s && (int)s is >= 400 and < 500 ? (int)s : 502;
                return StatusCode(code, new { error = ex.Message });
            }
        }

        // ─── DELETE /api/requests/{id} ────────────────────────────────

        [HttpDelete("{id:guid}")]
        [RequirePermission(Permission.CanRequest)]
        public async Task<IActionResult> Cancel(Guid id)
        {
            try
            {
                var isAdmin = PermissionHelper.HasPermission(
                    AuthManager.GetPermissions(User), Permission.Admin);
                await _requestService.CancelAsync(id, CurrentUserId, isAdmin);
                return Ok(new { Message = "Demande annulée" });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (UnauthorizedAccessException ex) { return StatusCode(403, new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
            catch (SeerrException ex) { return StatusCode(502, new { error = ex.Message }); }
        }

        // ─── GET /api/requests/movie|series/{tmdbId} ──────────────────
        // Une demande par titre dans Seerr : on montre aussi celle d'un autre
        // membre du foyer, pour ne pas proposer un bouton qui serait refusé.

        [HttpGet("movie/{tmdbId:int}")]
        [RequirePermission(Permission.CanRequest)]
        public Task<IActionResult> GetMovieRequestStatus(int tmdbId) =>
            RequestStatusAsync(r => r.Movie != null && r.Movie.TmdbId == tmdbId);

        [HttpGet("series/{tmdbId:int}")]
        [RequirePermission(Permission.CanRequest)]
        public Task<IActionResult> GetSeriesRequestStatus(int tmdbId) =>
            RequestStatusAsync(r => r.Series != null && r.Series.TmdbId == tmdbId);

        private async Task<IActionResult> RequestStatusAsync(
            System.Linq.Expressions.Expression<Func<MediaRequest, bool>> forTitle)
        {
            var me = CurrentUserId;
            var request = await Detailed()
                .Where(forTitle)
                .Where(r => r.Status != RequestStatus.Declined && r.Status != RequestStatus.Failed)
                .OrderByDescending(r => r.UserId == me)
                .ThenByDescending(r => r.RequestedAt)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                HasRequest = request is not null,
                IsMyRequest = request?.UserId == me,
                Request = request is null ? null : MapToDto(request)
            });
        }

        // ─── Helpers ──────────────────────────────────────────────────

        private IQueryable<MediaRequest> Detailed() => _db.MediaRequests
            .Include(r => r.Movie)
            .Include(r => r.Series)
            .Include(r => r.Seasons)
            .Include(r => r.User)
            .AsNoTracking();

        private static object MapToDto(MediaRequest r) => new
        {
            r.Id,
            r.SeerrRequestId,
            r.Status,
            r.Type,
            r.RequestedAt,
            r.AvailableAt,
            SeasonNumbers = r.Seasons.Select(s => s.SeasonNumber).OrderBy(n => n).ToList(),
            Movie = r.Movie is null ? null : new
            {
                r.Movie.Id,
                r.Movie.TmdbId,
                r.Movie.Title,
                r.Movie.PosterPath,
                r.Movie.TmdbRating,
                r.Movie.ContentType
            },
            Series = r.Series is null ? null : new
            {
                r.Series.Id,
                r.Series.TmdbId,
                r.Series.Title,
                r.Series.PosterPath,
                r.Series.TmdbRating
            },
            RequestedBy = r.User is null ? null : new
            {
                r.User.Id,
                r.User.DisplayName,
                r.User.AvatarUrl
            }
        };
    }

    public record CreateRequestDto(
        Guid? MovieId,
        Guid? SeriesId,
        List<int>? SeasonNumbers = null // séries uniquement, vide = toute la série
    );
}
