// swipefilm/Models/Request.cs
namespace swipefilm.Models
{
    /// <summary>
    /// Copie locale d'une demande Seerr — Seerr reste la source de vérité
    /// (approbation, quotas, envoi à Radarr/Sonarr). Le miroir garde l'accueil
    /// et les fiches rapides, et l'app utilisable si Seerr est hors ligne.
    /// </summary>
    public class MediaRequest
    {
        public Guid Id { get; set; }

        /// <summary>Id de la demande dans Seerr. Null : demande antérieure à
        /// Seerr pas encore rattachée (supprimée si Seerr ne la connaît pas).</summary>
        public int? SeerrRequestId { get; set; }

        // ─── Qui demande quoi ─────────────────────────────────────────
        public Guid UserId { get; set; }

        /// <summary>Renseigné si la requête porte sur un film — exclusif avec SeriesId.</summary>
        public Guid? MovieId { get; set; }

        /// <summary>Renseigné si la requête porte sur une série — exclusif avec MovieId.</summary>
        public Guid? SeriesId { get; set; }

        // ─── Type de contenu ──────────────────────────────────────────
        public MediaRequestType Type { get; set; } = MediaRequestType.Movie;

        // ─── Statut ───────────────────────────────────────────────────
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        // ─── Métadonnées de la requête ────────────────────────────────
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? AvailableAt { get; set; }  // quand dispo dans Jellyfin

        // ─── Navigation ───────────────────────────────────────────────
        public User User { get; set; } = null!;
        public Movie? Movie { get; set; }
        public Series? Series { get; set; }

        /// <summary>
        /// Saisons spécifiquement demandées (Type == Tv uniquement). Vide =
        /// toute la série (comportement historique, conservé par défaut).
        /// </summary>
        public ICollection<MediaRequestSeason> Seasons { get; set; } = [];
    }

    /// <summary>Une saison précise demandée dans une requête série.</summary>
    public class MediaRequestSeason
    {
        public Guid Id { get; set; }
        public Guid MediaRequestId { get; set; }
        public int SeasonNumber { get; set; }

        public MediaRequest MediaRequest { get; set; } = null!;
    }

    public enum RequestStatus
    {
        Pending,             // en attente d'approbation dans Seerr
        Approved,            // approuvé, envoyé à Radarr/Sonarr par Seerr
        Downloading,         // en cours de téléchargement
        PartiallyAvailable,  // série : certaines saisons demandées sont prêtes, pas toutes
        Available,           // disponible dans Jellyfin/Plex
        Declined,            // refusé dans Seerr
        Failed               // Seerr n'a pas pu l'envoyer à Radarr/Sonarr
    }

    public enum MediaRequestType
    {
        Movie,
        Tv
    }
}