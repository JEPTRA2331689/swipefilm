// swipefilm/Controllers/SeerrController.cs
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using swipefilm.Auth;
using swipefilm.Models;

namespace swipefilm.Controllers
{
    [ApiController]
    [Route("api/seerr")]
    [Authorize]
    public class SeerrController : ControllerBase
    {
        private readonly SeerrService _seerr;
        private readonly IAppConfigService _config;

        public SeerrController(SeerrService seerr, IAppConfigService config)
        {
            _seerr = seerr;
            _config = config;
        }

        /// <summary>Ouvert à tous : le frontend affiche « Demander » et le lien
        /// vers Seerr seulement si Seerr est configuré.</summary>
        [HttpGet("status")]
        public IActionResult GetStatus() =>
            Ok(new { isConfigured = _seerr.IsConfigured, url = _seerr.WebUrl });

        [HttpGet]
        [RequirePermission(Permission.Admin)]
        public IActionResult GetConfig()
        {
            var seerr = _config.GetSeerr();
            if (seerr is null) return NotFound(new { error = "Seerr non configuré" });
            return Ok(new { seerr.Url, ApiKeyHint = Hint(seerr.ApiKey), IsConfigured = true });
        }

        [HttpPost("test")]
        [RequirePermission(Permission.Admin)]
        public async Task<IActionResult> Test([FromBody] SeerrConfigDto dto)
        {
            var (ok, version, error) = await _seerr.TestConnectionAsync(dto.Url, ApiKeyOrSaved(dto));
            return ok
                ? Ok(new { success = true, version, message = $"Connexion à Seerr {version} réussie" })
                : BadRequest(new { success = false, error });
        }

        [HttpPut]
        [RequirePermission(Permission.Admin)]
        public async Task<IActionResult> Configure([FromBody] SeerrConfigDto dto)
        {
            var apiKey = ApiKeyOrSaved(dto);
            var (ok, version, error) = await _seerr.TestConnectionAsync(dto.Url, apiKey);
            if (!ok) return BadRequest(new { error });

            await _config.SetSeerrAsync(dto.Url, apiKey);
            // Rattache tout de suite les comptes et les demandes existantes.
            BackgroundJob.Enqueue<SyncBackgroundJobService>("default", x => x.SyncAllRequestStatusesAsync());
            return Ok(new { message = "Seerr configuré", version });
        }

        [HttpDelete]
        [RequirePermission(Permission.Admin)]
        public async Task<IActionResult> Remove()
        {
            if (_config.GetSeerr() is null) return NotFound();
            await _config.RemoveSeerrAsync();
            return Ok(new { message = "Seerr déconnecté" });
        }

        // Champ clé laissé vide dans le formulaire : on garde la clé enregistrée.
        private string ApiKeyOrSaved(SeerrConfigDto dto) =>
            string.IsNullOrWhiteSpace(dto.ApiKey) ? _config.GetSeerr()?.ApiKey ?? "" : dto.ApiKey;

        private static string Hint(string key) =>
            key.Length > 4 ? key[..4] + new string('*', key.Length - 4) : "****";
    }

    public record SeerrConfigDto(string Url, string? ApiKey);
}
