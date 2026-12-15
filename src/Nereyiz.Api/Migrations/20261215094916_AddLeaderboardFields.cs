using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nereyiz.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaderboardFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Nickname",
                table: "GameRuns",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAt",
                table: "GameRuns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UsedSeconds",
                table: "GameRuns",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Nickname",
                table: "GameRuns");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "GameRuns");

            migrationBuilder.DropColumn(
                name: "UsedSeconds",
                table: "GameRuns");
        }
    }
}
