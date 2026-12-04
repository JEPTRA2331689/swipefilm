using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace swipefilm.Migrations
{
    /// <summary>
    /// Les spectacles d'humour (mot-clé TMDB « stand-up comedy ») passent du
    /// genre « Comédie » au genre « Stand-up » (cf. TmdbService.TagStandUp).
    /// Les profils de goût se recalculent à la prochaine synchro.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261204000000_TagStandUpGenre")]
    public partial class TagStandUpGenre : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "Movies", "Series" })
                migrationBuilder.Sql($@"
UPDATE ""{table}""
SET ""Genres"" = array_append(array_remove(array_remove(array_remove(""Genres"", 'Comédie'), 'Comedy'), 'Stand-up'), 'Stand-up')
WHERE 'stand-up comedy' = ANY(""Keywords"");");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "Movies", "Series" })
                migrationBuilder.Sql($@"
UPDATE ""{table}""
SET ""Genres"" = array_replace(""Genres"", 'Stand-up', 'Comédie')
WHERE 'stand-up comedy' = ANY(""Keywords"");");
        }
    }
}
