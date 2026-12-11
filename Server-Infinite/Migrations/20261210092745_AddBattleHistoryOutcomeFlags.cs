using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleHistoryOutcomeFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CompleteDefeatFlag",
                table: "exvs2ob_battle_history",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "CompleteDownFlag",
                table: "exvs2ob_battle_history",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "GreatWinFlag",
                table: "exvs2ob_battle_history",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NoDamageFlag",
                table: "exvs2ob_battle_history",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PerfectWinFlag",
                table: "exvs2ob_battle_history",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompleteDefeatFlag",
                table: "exvs2ob_battle_history");

            migrationBuilder.DropColumn(
                name: "CompleteDownFlag",
                table: "exvs2ob_battle_history");

            migrationBuilder.DropColumn(
                name: "GreatWinFlag",
                table: "exvs2ob_battle_history");

            migrationBuilder.DropColumn(
                name: "NoDamageFlag",
                table: "exvs2ob_battle_history");

            migrationBuilder.DropColumn(
                name: "PerfectWinFlag",
                table: "exvs2ob_battle_history");
        }
    }
}
