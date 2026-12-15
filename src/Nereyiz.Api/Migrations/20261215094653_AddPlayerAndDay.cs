using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nereyiz.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerAndDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "Day",
                table: "GameRuns",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PlayerId",
                table: "GameRuns",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_GameRuns_PlayerId_Day",
                table: "GameRuns",
                columns: new[] { "PlayerId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameRuns_PlayerId_StartedAt",
                table: "GameRuns",
                columns: new[] { "PlayerId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GameRuns_PlayerId_Day",
                table: "GameRuns");

            migrationBuilder.DropIndex(
                name: "IX_GameRuns_PlayerId_StartedAt",
                table: "GameRuns");

            migrationBuilder.DropColumn(
                name: "Day",
                table: "GameRuns");

            migrationBuilder.DropColumn(
                name: "PlayerId",
                table: "GameRuns");
        }
    }
}
