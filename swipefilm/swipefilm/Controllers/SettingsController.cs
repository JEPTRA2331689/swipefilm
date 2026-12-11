// swipefilm/Controllers/SettingsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using swipefilm.Auth;
using swipefilm.Models;

namespace swipefilm.Controllers
{
    /// <summary>Réglages d'instance transversaux — pas spécifiques à un
    /// service (Seerr et le serveur média ont leurs propres contrôleurs).</summary>
    [ApiController]
    [Route("api/settings")]
    [Authorize]
    [RequirePermission(Permission.Admin)]
    public class SettingsController : ControllerBase
    {
        private readonly IAppConfigService _config;
        private readonly IHttpClientFactory _httpFactory;

        public SettingsController(IAppConfigService config, IHttpClientFactory httpFactory)
        {
            _config = config;
            _httpFactory = httpFactory;
        }

        /// <summary>Adresse à laquelle les autres appareils joignent SwipeFilm
        /// (QR code pour rejoindre une session).</summary>
        [HttpGet("public-url")]
        public IActionResult GetPublicUrl()
        {
            return Ok(new { url = _config.GetPublicUrl() });
        }

        [HttpPut("public-url")]
        public async Task<IActionResult> SetPublicUrl([FromBody] PublicUrlDto dto)
        {
            await _config.SetPublicUrlAsync(dto.Url);
            return Ok(new { url = _config.GetPublicUrl() });
        }

        // ─── TMDB ───────────────────────────────────────────────────────
        // Sert aussi à l'assistant d'installation : l'admin y est déjà connecté.

        [HttpGet("tmdb")]
        public IActionResult GetTmdb()
        {
            var key = _config.GetTmdbApiKey();
            return Ok(new
            {
                isConfigured = key is not null,
                apiKeyHint = key is null ? null : key.Length > 4 ? $"{key[..4]}…" : "…",
            });
        }

        [HttpPut("tmdb")]
        public async Task<IActionResult> SetTmdb([FromBody] TmdbKeyDto dto)
        {
            var key = dto.ApiKey?.Trim();
            if (string.IsNullOrEmpty(key))
                return BadRequest(new { error = "Clé TMDB requise." });

            // Erreur la plus courante : copier le jeton v4, juste à côté sur la page TMDB.
            if (key.StartsWith("eyJ"))
                return BadRequest(new { error = "C'est le « jeton d'accès en lecture ». Copie plutôt la « clé d'API », plus courte (32 caractères)." });

            try
            {
                var http = _httpFactory.CreateClient("Tmdb");
                using var response = await http.GetAsync(
                    $"https://api.themoviedb.org/3/configuration?api_key={Uri.EscapeDataString(key)}");
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return BadRequest(new { error = "TMDB refuse cette clé. Vérifie qu'elle est copiée en entier." });
                if (!response.IsSuccessStatusCode)
                    return BadRequest(new { error = "TMDB ne répond pas correctement. Réessaie dans un instant." });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return BadRequest(new { error = "TMDB est injoignable. Vérifie la connexion Internet du serveur." });
            }

            await _config.SetTmdbApiKeyAsync(key);
            return Ok(new { message = "Clé TMDB enregistrée" });
        }
    }

    public record PublicUrlDto(string? Url);
    public record TmdbKeyDto(string? ApiKey);
}
