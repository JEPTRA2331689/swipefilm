namespace swipefilm.Models
{
    /// <summary>
    /// Une ligne par saison réellement présente dans la bibliothèque Jellyfin/Plex —
    /// une série peut être partiellement disponible (ex: toutes les saisons ne
    /// sont pas encore téléchargées).
    /// </summary>
    public class ServerSeriesSeason
    {
        public Guid Id { get; set; }
        public Guid SeriesSeasonId { get; set; }

        public SeriesSeason SeriesSeason { get; set; } = null!;
    }
}
