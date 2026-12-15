using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nereyiz.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddGameModes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "GameRuns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Mode",
                table: "GameRuns",
                type: "text",
                nullable: false,
                defaultValue: "daily"); // Önceki kayıtların hepsi günlük mod kurallarıyla oynandı.

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "GameRuns",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "GameRuns");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "GameRuns");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "GameRuns");
        }
    }
}
