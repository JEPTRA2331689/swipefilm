using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace swipefilm.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceArrWithSeerr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MediaRequests_AspNetUsers_ProcessedByUserId",
                table: "MediaRequests");

            migrationBuilder.DropTable(
                name: "UserSeerr");

            migrationBuilder.DropIndex(
                name: "IX_MediaRequests_ProcessedByUserId",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "DeclineReason",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "Message",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "ProcessedAt",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "ProcessedByUserId",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "RootFolderPath",
                table: "MediaRequests");

            migrationBuilder.DropColumn(
                name: "AutoRequestOnSwipe",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MovieQuotaDays",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MovieQuotaLimit",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TvQuotaDays",
                table: "AspNetUsers");

            // Colonnes nouvelles, pas des renommages : EF confondait
            // QualityProfileId/TvQuotaLimit avec SeerrRequestId/SeerrUserId.
            migrationBuilder.DropColumn(name: "QualityProfileId", table: "MediaRequests");
            migrationBuilder.DropColumn(name: "TvQuotaLimit", table: "AspNetUsers");

            migrationBuilder.AddColumn<int>(
                name: "SeerrRequestId", table: "MediaRequests", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(
                name: "SeerrUserId", table: "AspNetUsers", type: "integer", nullable: true);

            // Permissions retirées (AutoApprove 128, ViewRequests 1024,
            // ManageRequests 2048) : gérées dans Seerr désormais.
            migrationBuilder.Sql(
                "UPDATE \"AspNetUsers\" SET \"Permissions\" = \"Permissions\" & ~3200;");
            migrationBuilder.Sql(
                "DELETE FROM \"AppSettings\" WHERE \"Key\" LIKE 'Global%Quota%';");

            migrationBuilder.CreateIndex(
                name: "idx_requests_seerrrequestid",
                table: "MediaRequests",
                column: "SeerrRequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_requests_seerrrequestid",
                table: "MediaRequests");

            migrationBuilder.DropColumn(name: "SeerrRequestId", table: "MediaRequests");
            migrationBuilder.DropColumn(name: "SeerrUserId", table: "AspNetUsers");

            migrationBuilder.AddColumn<int>(
                name: "QualityProfileId", table: "MediaRequests", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(
                name: "TvQuotaLimit", table: "AspNetUsers", type: "integer", nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeclineReason",
                table: "MediaRequests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExternalId",
                table: "MediaRequests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Message",
                table: "MediaRequests",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessedAt",
                table: "MediaRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProcessedByUserId",
                table: "MediaRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RootFolderPath",
                table: "MediaRequests",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoRequestOnSwipe",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MovieQuotaDays",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MovieQuotaLimit",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TvQuotaDays",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UserSeerr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApiKeyEncrypted = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    UrlEncrypted = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSeerr", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserSeerr_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_ProcessedByUserId",
                table: "MediaRequests",
                column: "ProcessedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSeerr_UserId",
                table: "UserSeerr",
                column: "UserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_MediaRequests_AspNetUsers_ProcessedByUserId",
                table: "MediaRequests",
                column: "ProcessedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
