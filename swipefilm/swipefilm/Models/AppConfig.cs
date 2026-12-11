namespace swipefilm.Models
{
    /// <summary>
    /// Config d'instance — un seul serveur média et un seul Seerr pour tout
    /// le foyer. Vit dans config/settings.json, jamais en
    /// base (même principe qu'Overseerr/Jellyseerr) : c'est de la config
    /// d'admin, pas de la donnée relationnelle. En clair, pas chiffré —
    /// le fichier est protégé par les permissions du volume, pas par
    /// l'application (même choix qu'Overseerr).
    /// </summary>
    public class AppConfig
    {
        /// <summary>Même principe que le flag "public.initialized" d'Overseerr —
        /// passe à true une fois le wizard de setup terminé.</summary>
        public bool Initialized { get; set; }
        public ServerSettings? Server { get; set; }
        public SeerrSettings? Seerr { get; set; }

        /// <summary>Null : repli sur la variable d'environnement Tmdb__ApiKey.</summary>
        public string? TmdbApiKey { get; set; }

        /// <summary>Adresse à laquelle les autres appareils joignent SwipeFilm
        /// (QR code pour rejoindre une session) — pas forcément celle du
        /// navigateur de l'admin. Ex: "http://10.0.0.45:8000".</summary>
        public string? PublicUrl { get; set; }
    }

    public class ServerSettings
    {
        public ServerType Type { get; set; }
        public string FriendlyName { get; set; } = "";
        public string Url { get; set; } = "";
        public string Token { get; set; } = "";

        /// <summary>Plex uniquement — nécessaire pour construire un lien direct
        /// vers une fiche (app.plex.tv/desktop#!/server/{MachineIdentifier}/...).</summary>
        public string? MachineIdentifier { get; set; }
        public DateTime? LastSyncAt { get; set; }
    }

    /// <summary>Seerr gère toutes les demandes (approbation, quotas, envoi à
    /// Radarr/Sonarr) ; SwipeFilm n'a besoin que de l'URL et de la clé admin.</summary>
    public class SeerrSettings
    {
        public string Url { get; set; } = "";
        public string ApiKey { get; set; } = "";
    }

    public enum ServerType { Plex, Jellyfin }
}
