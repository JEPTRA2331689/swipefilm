namespace swipefilm.Models
{
    /// <summary>Plateforme de streaming suivie (identifiant TMDB « watch provider »).</summary>
    public class StreamingProvider
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? LogoPath { get; set; }
        public int DisplayPriority { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<ProviderAvailability> Availabilities { get; set; } = [];
    }

    /// <summary>
    /// Un titre inclus dans l'abonnement d'une plateforme, pour un pays. Données TMDB
    /// (source JustWatch). N'a aucun effet sur « Disponible », qui reste le serveur média.
    /// </summary>
    public class ProviderAvailability
    {
        public Guid Id { get; set; }
        public int ProviderId { get; set; }
        public string Region { get; set; } = null!;
        public Guid? MovieId { get; set; }
        public Guid? SeriesId { get; set; }
        public DateTime FirstSeenAt { get; set; }
        public DateTime LastSeenAt { get; set; }

        public StreamingProvider Provider { get; set; } = null!;
        public Movie? Movie { get; set; }
        public Series? Series { get; set; }
    }
}
