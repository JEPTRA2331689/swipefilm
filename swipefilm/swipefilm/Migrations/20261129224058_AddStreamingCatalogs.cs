using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace swipefilm.Migrations
{
    /// <inheritdoc />
    public partial class AddStreamingCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StreamingProviders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    LogoPath = table.Column<string>(type: "text", nullable: true),
                    DisplayPriority = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StreamingProviders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProviderAvailabilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderId = table.Column<int>(type: "integer", nullable: false),
                    Region = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    MovieId = table.Column<Guid>(type: "uuid", nullable: true),
                    SeriesId = table.Column<Guid>(type: "uuid", nullable: true),
                    FirstSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderAvailabilities", x => x.Id);
                    table.CheckConstraint("CK_ProviderAvailabilities_MovieXorSeries", "(\"MovieId\" IS NULL) <> (\"SeriesId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_ProviderAvailabilities_Movies_MovieId",
                        column: x => x.MovieId,
                        principalTable: "Movies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProviderAvailabilities_Series_SeriesId",
                        column: x => x.SeriesId,
                        principalTable: "Series",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProviderAvailabilities_StreamingProviders_ProviderId",
                        column: x => x.ProviderId,
                        principalTable: "StreamingProviders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "StreamingProviders",
                columns: new[] { "Id", "DisplayPriority", "IsActive", "LogoPath", "Name" },
                values: new object[,]
                {
                    { 8, 1, true, "/rK1KljqmbvO9HQa1PBFLILWah72.png", "Netflix" },
                    { 119, 2, true, "/gMZdpavHmxFNnLpMHwVxfqeux2g.png", "Prime Video" },
                    { 283, 6, true, "/uFL3c4Cq8M6WoLymlC5Y8bmGytV.png", "Crunchyroll" },
                    { 337, 3, true, "/5eZ872CghnHFLB1j8grszbrx0dx.png", "Disney+" },
                    { 350, 4, true, null, "Apple TV+" },
                    { 531, 5, true, "/pkx3klJlwW5JdtaulvDx6hDNtch.png", "Paramount+" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderAvailabilities_MovieId",
                table: "ProviderAvailabilities",
                column: "MovieId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderAvailabilities_ProviderId_Region_MovieId",
                table: "ProviderAvailabilities",
                columns: new[] { "ProviderId", "Region", "MovieId" },
                unique: true,
                filter: "\"MovieId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderAvailabilities_ProviderId_Region_SeriesId",
                table: "ProviderAvailabilities",
                columns: new[] { "ProviderId", "Region", "SeriesId" },
                unique: true,
                filter: "\"SeriesId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderAvailabilities_Region_ProviderId",
                table: "ProviderAvailabilities",
                columns: new[] { "Region", "ProviderId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderAvailabilities_SeriesId",
                table: "ProviderAvailabilities",
                column: "SeriesId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProviderAvailabilities");

            migrationBuilder.DropTable(
                name: "StreamingProviders");
        }
    }
}
