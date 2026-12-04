using Hangfire.Dashboard;
using swipefilm.Models;

namespace swipefilm.Auth
{
    public class HangfireAuthFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            var httpContext = context.GetHttpContext();

            // ✅ En dev → tout le monde accède
            if (httpContext.RequestServices
                .GetRequiredService<IWebHostEnvironment>()
                .IsDevelopment())
                return true;

            // En prod → admins seulement : le dashboard permet de supprimer
            // ou relancer n'importe quel job (même règle que JobsController).
            return httpContext.User.Identity?.IsAuthenticated == true
                && PermissionHelper.HasPermission(
                    AuthManager.GetPermissions(httpContext.User), Permission.Admin);
        }
    }
}