// swipefilm/Controllers/UserSettingsController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using swipefilm.Auth;
using swipefilm.Models;

namespace swipefilm.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UserSettingsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;

        public UserSettingsController(
            AppDbContext db,
            UserManager<User> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        private Guid CurrentUserId =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private long CurrentUserPermissions =>
            AuthManager.GetPermissions(User);

        // ─── GET /api/users/me ────────────────────────────────────────
        // Profil complet de l'utilisateur connecté

        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Id == CurrentUserId);

            if (user is null) return Unauthorized();

            return Ok(MapToDto(user));
        }

        // ─── PUT /api/users/me ────────────────────────────────────────
        // Mettre à jour son propre profil

        [HttpPut("me")]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateUserDto dto)
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user is null) return Unauthorized();

            if (!string.IsNullOrWhiteSpace(dto.DisplayName))
                user.DisplayName = dto.DisplayName.Trim();

            if (!string.IsNullOrWhiteSpace(dto.AvatarUrl))
                user.AvatarUrl = dto.AvatarUrl.Trim();

            if (dto.BlockAdultContent is { } blockAdult)
                user.BlockAdultContent = blockAdult;

            await _db.SaveChangesAsync();

            // ✅ Plus besoin de "régénérer un token" comme avec le JWT — les
            // claims de session se rafraîchissent depuis la base à chaque
            // requête (voir Program.cs, OnValidatePrincipal).
            return Ok(new
            {
                Message = "Profil mis à jour",
                User = MapToDto(user)
            });
        }

        // ─── GET /api/users/me/preferences ───────────────────────────
        // Préférences d'affichage et de comportement

        [HttpGet("me/preferences")]
        public async Task<IActionResult> GetPreferences()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user is null) return Unauthorized();

            return Ok(new
            {
                Locale = user.Locale ?? "en",
                Region = user.Region ?? "US",
                OriginalLanguage = user.OriginalLanguage ?? "en",
                DiscordId = user.DiscordId,
                TelegramChatId = user.TelegramChatId
            });
        }

        // ─── PUT /api/users/me/preferences ───────────────────────────
        // Mettre à jour ses préférences

        [HttpPut("me/preferences")]
        public async Task<IActionResult> UpdatePreferences(
            [FromBody] UpdatePreferencesDto dto)
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user is null) return Unauthorized();

            if (dto.Locale is not null)
                user.Locale = dto.Locale.ToLower().Trim();

            if (dto.Region is not null)
                user.Region = dto.Region.ToUpper().Trim();

            if (dto.OriginalLanguage is not null)
                user.OriginalLanguage = dto.OriginalLanguage.ToLower().Trim();

            if (dto.DiscordId is not null)
                user.DiscordId = string.IsNullOrWhiteSpace(dto.DiscordId)
                    ? null
                    : dto.DiscordId.Trim();

            if (dto.TelegramChatId is not null)
                user.TelegramChatId = string.IsNullOrWhiteSpace(dto.TelegramChatId)
                    ? null
                    : dto.TelegramChatId.Trim();

            await _db.SaveChangesAsync();
            return Ok(new { Message = "Préférences mises à jour" });
        }

        // ─── PUT /api/users/me/password ───────────────────────────────

        [HttpPut("me/password")]
        public async Task<IActionResult> ChangePassword(
            [FromBody] ChangePasswordDto dto)
        {
            var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());
            if (user is null) return Unauthorized();

            // ✅ Jellyfin users n'ont pas de vrai mot de passe SwipeFilm
            if (user.JellyfinUserId is not null)
                return BadRequest(new
                {
                    error = "Les utilisateurs Jellyfin gèrent leur mot de passe directement sur Jellyfin"
                });

            var result = await _userManager.ChangePasswordAsync(
                user, dto.CurrentPassword, dto.NewPassword);

            if (!result.Succeeded)
                return BadRequest(new
                {
                    error = "Mot de passe incorrect",
                    errors = result.Errors.Select(e => e.Description)
                });

            // ✅ Révoque toutes les autres sessions, garde la courante
            var sidClaim = User.FindFirstValue("sid");
            Guid.TryParse(sidClaim, out var currentSid);
            var others = await _db.AuthSessions
                .Where(s => s.UserId == user.Id && s.Id != currentSid)
                .ToListAsync();
            _db.AuthSessions.RemoveRange(others);
            await _db.SaveChangesAsync();

            return Ok(new { Message = "Mot de passe mis à jour" });
        }

        // ═══════════════════════════════════════════════════════════════
        // ADMIN — gestion des autres utilisateurs
        // ═══════════════════════════════════════════════════════════════

        // ─── GET /api/users ───────────────────────────────────────────
        // Liste tous les utilisateurs

        [HttpGet]
        [RequirePermission(Permission.ManageUsers)]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _db.Users
                .OrderBy(u => u.DisplayName)
                .ToListAsync();

            return Ok(users.Select(MapToDto));
        }

        // ─── GET /api/users/{userId} ──────────────────────────────────
        // Détail d'un utilisateur spécifique

        [HttpGet("{userId:guid}")]
        [RequirePermission(Permission.ManageUsers)]
        public async Task<IActionResult> GetUser(Guid userId)
        {
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user is null) return NotFound();
            return Ok(MapToDto(user));
        }

        // ─── PUT /api/users/{userId} ──────────────────────────────────
        // Modifier un utilisateur (admin)

        [HttpPut("{userId:guid}")]
        [RequirePermission(Permission.ManageUsers)]
        public async Task<IActionResult> UpdateUser(
            Guid userId, [FromBody] UpdateUserDto dto)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return NotFound();

            // ✅ Impossible de modifier un Admin si tu n'es pas Admin
            if (user.IsAdmin && !PermissionHelper.HasPermission(
                CurrentUserPermissions, Permission.Admin))
                return StatusCode(403, new
                {
                    error = "Impossible de modifier un administrateur"
                });

            if (!string.IsNullOrWhiteSpace(dto.DisplayName))
                user.DisplayName = dto.DisplayName.Trim();

            if (!string.IsNullOrWhiteSpace(dto.AvatarUrl))
                user.AvatarUrl = dto.AvatarUrl.Trim();

            if (dto.BlockAdultContent is { } blockAdult)
                user.BlockAdultContent = blockAdult;

            await _db.SaveChangesAsync();
            return Ok(new { Message = "Utilisateur mis à jour", User = MapToDto(user) });
        }

        // ─── GET /api/users/{userId}/preferences ──────────────────────
        // Préférences d'un user spécifique (admin)

        [HttpGet("{userId:guid}/preferences")]
        [RequirePermission(Permission.ManageUsers)]
        public async Task<IActionResult> GetUserPreferences(Guid userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return NotFound();

            return Ok(new
            {
                Locale = user.Locale ?? "en",
                Region = user.Region ?? "US",
                OriginalLanguage = user.OriginalLanguage ?? "en",
                DiscordId = user.DiscordId,
                TelegramChatId = user.TelegramChatId
            });
        }

        // ─── PUT /api/users/{userId}/preferences ──────────────────────
        // Modifier les préférences d'un user (admin)

        [HttpPut("{userId:guid}/preferences")]
        [RequirePermission(Permission.ManageUsers)]
        public async Task<IActionResult> UpdateUserPreferences(
            Guid userId, [FromBody] UpdatePreferencesDto dto)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return NotFound();

            if (dto.Locale is not null)
                user.Locale = dto.Locale.ToLower().Trim();

            if (dto.Region is not null)
                user.Region = dto.Region.ToUpper().Trim();

            if (dto.OriginalLanguage is not null)
                user.OriginalLanguage = dto.OriginalLanguage.ToLower().Trim();

            if (dto.DiscordId is not null)
                user.DiscordId = string.IsNullOrWhiteSpace(dto.DiscordId)
                    ? null : dto.DiscordId.Trim();

            if (dto.TelegramChatId is not null)
                user.TelegramChatId = string.IsNullOrWhiteSpace(dto.TelegramChatId)
                    ? null : dto.TelegramChatId.Trim();

            await _db.SaveChangesAsync();
            return Ok(new { Message = "Préférences mises à jour" });
        }

        // ─── DELETE /api/users/{userId} ───────────────────────────────
        // Désactiver un utilisateur (soft delete)

        [HttpDelete("{userId:guid}")]
        [RequirePermission(Permission.Admin)]
        public async Task<IActionResult> DeleteUser(Guid userId)
        {
            // ✅ Impossible de se supprimer soi-même
            if (userId == CurrentUserId)
                return BadRequest(new { error = "Impossible de supprimer votre propre compte" });

            var user = await _db.Users.FindAsync(userId);
            if (user is null) return NotFound();

            // ✅ Impossible de supprimer un Admin sans être Admin
            if (user.IsAdmin && !PermissionHelper.HasPermission(
                CurrentUserPermissions, Permission.Admin))
                return StatusCode(403, new
                {
                    error = "Impossible de supprimer un administrateur"
                });

            // ✅ Soft delete — désactive sans supprimer les données
            user.Permissions = (long)Permission.None;
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;

            await _db.SaveChangesAsync();
            return Ok(new { Message = "Utilisateur désactivé" });
        }

        // ─── Helpers ──────────────────────────────────────────────────

        private static object MapToDto(User user) => new
        {
            user.Id,
            user.Email,
            user.DisplayName,
            user.AvatarUrl,
            user.CreatedAt,
            user.LastLoginAt,
            user.Permissions,
            IsAdmin = user.IsAdmin,
            user.JellyfinUserId,
            user.PlexUserId,
            user.Locale,
            user.Region,
            user.OriginalLanguage,
            user.SeerrUserId,
            user.DiscordId,
            user.TelegramChatId,
            user.BlockAdultContent,
        };
    }

    // ─── DTOs ─────────────────────────────────────────────────────────

    public record UpdateUserDto(
        string? DisplayName,
        string? AvatarUrl,
        bool? BlockAdultContent = null
    );

    public record UpdatePreferencesDto(
        string? Locale,
        string? Region,
        string? OriginalLanguage,
        string? DiscordId,
        string? TelegramChatId
    );

    public record ChangePasswordDto(
        string CurrentPassword,
        string NewPassword
    );
}