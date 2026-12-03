// swipefilm/Models/Permission.cs
namespace swipefilm.Models
{
    [Flags]
    public enum Permission : long
    {
        // ─── Aucune permission ────────────────────────────────────────
        None = 0,

        // ─── Administration ───────────────────────────────────────────
        /// <summary>Accès total — bypass toutes les vérifications</summary>
        Admin = 1 << 1,          // 2

        /// <summary>Peut gérer les autres utilisateurs (rôles, permissions)</summary>
        ManageUsers = 1 << 3,    // 8

        // ─── Demandes ─────────────────────────────────────────────────
        /// <summary>Affiche le bouton « Demander ». Approbation, quotas et
        /// droits réels sont gérés dans Seerr (bits 128/1024/2048 retirés).</summary>
        CanRequest = 1 << 5,     // 32

        // ─── Application SwipeFilm ────────────────────────────────────
        /// <summary>Peut utiliser l'app de swipe et voir les recommandations</summary>
        CanSwipe = 1 << 12,      // 4096

        /// <summary>Peut voir l'historique de visionnage des autres</summary>
        ViewOthersHistory = 1 << 13, // 8192

        /// <summary>Peut accéder au dashboard admin</summary>
        ViewAdminDashboard = 1 << 14, // 16384

        // ─── Combinaisons prédéfinies ─────────────────────────────────
        /// <summary>User standard — peut swiper et faire des requêtes</summary>
        DefaultUser = CanSwipe | CanRequest,

        /// <summary>Admin complet — tous les droits</summary>
        FullAdmin = Admin | ManageUsers | CanRequest | CanSwipe |
                    ViewOthersHistory | ViewAdminDashboard,
    }

    /// <summary>
    /// Vérifie si un utilisateur possède une permission.
    /// Si l'utilisateur a Admin, retourne toujours true (comme Overseerr).
    /// </summary>
    public static class PermissionHelper
    {
        public static bool HasPermission(long userPermissions, Permission required)
        {
            // Admin bypass tout
            if ((userPermissions & (long)Permission.Admin) != 0)
                return true;

            return (userPermissions & (long)required) != 0;
        }

        public static long AddPermission(long current, Permission toAdd)
            => current | (long)toAdd;

        public static long RemovePermission(long current, Permission toRemove)
            => current & ~(long)toRemove;

        public static bool HasAnyPermission(long userPermissions, params Permission[] permissions)
            => permissions.Any(p => HasPermission(userPermissions, p));

        public static bool HasAllPermissions(long userPermissions, params Permission[] permissions)
            => permissions.All(p => HasPermission(userPermissions, p));
    }
}