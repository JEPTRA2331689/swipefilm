using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using swipefilm.Auth;

namespace swipefilm.Hubs
{
    /// <summary>
    /// Diffusion temps réel d'une session de groupe. Ne porte aucune logique
    /// métier (adhésion, genre, swipe, matchs — tout passe par SessionController
    /// et AppDbContext) : ce hub gère seulement l'abonnement au groupe SignalR
    /// nommé par le code de session, et les contrôleurs poussent les événements
    /// via IHubContext&lt;SessionHub&gt; après chaque mutation en base.
    /// </summary>
    [Authorize]
    public class SessionHub : Hub
    {
        private readonly SessionService _sessions;

        public SessionHub(SessionService sessions)
        {
            _sessions = sessions;
        }

        public async Task JoinGroup(string code)
        {
            var normalized = code.Trim().ToUpperInvariant();
            var session = await _sessions.GetViewableSessionByCodeAsync(normalized);
            if (session is null) return;

            // ✅ Seuls les participants reçoivent les événements du groupe.
            var rawId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(rawId, out var userId)
                || !await _sessions.IsMemberAsync(session.Id, userId))
                return;

            await Groups.AddToGroupAsync(Context.ConnectionId, normalized);
            if (session.Status != Models.SessionStatus.Active) return;

            var state = await _sessions.GetSessionStateAsync(session.Id);
            if (state != null)
                await Clients.Group(normalized).SendAsync("MemberJoined", state);
        }

        public async Task LeaveGroup(string code)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, code.Trim().ToUpperInvariant());
        }
    }
}
