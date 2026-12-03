using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace swipefilm.Migrations
{
    /// <inheritdoc />
    public partial class ResyncSeriesSeasonDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Les dates de saison venaient de l'heure de la synchro (Jellyfin ne date
            // pas les saisons). Sans hash, la prochaine synchro relit tout l'historique
            // séries avec les dates des épisodes (cf. SyncService.SyncServerAsync).
            migrationBuilder.Sql(@"UPDATE ""SeriesWatchHistory"" SET ""ContentHash"" = NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
