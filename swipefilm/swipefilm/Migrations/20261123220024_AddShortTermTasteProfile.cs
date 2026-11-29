using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace swipefilm.Migrations
{
    /// <inheritdoc />
    public partial class AddShortTermTasteProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<float>(
                name: "RecencyAlpha",
                table: "UserSeriesProfiles",
                type: "real",
                nullable: false,
                defaultValue: 0.85f);

            migrationBuilder.AddColumn<Dictionary<string, Dictionary<string, float>>>(
                name: "ShortTermWeights",
                table: "UserSeriesProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.AddColumn<float>(
                name: "RecencyAlpha",
                table: "UserProfiles",
                type: "real",
                nullable: false,
                defaultValue: 0.85f);

            migrationBuilder.AddColumn<Dictionary<string, Dictionary<string, float>>>(
                name: "ShortTermWeights",
                table: "UserProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecencyAlpha",
                table: "UserSeriesProfiles");

            migrationBuilder.DropColumn(
                name: "ShortTermWeights",
                table: "UserSeriesProfiles");

            migrationBuilder.DropColumn(
                name: "RecencyAlpha",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ShortTermWeights",
                table: "UserProfiles");
        }
    }
}
