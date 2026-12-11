using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddBattlePersonChipId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChipId",
                table: "exvs2ob_battle_target",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ChipId",
                table: "exvs2ob_battle_self",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ChipId",
                table: "exvs2ob_battle_ally",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChipId",
                table: "exvs2ob_battle_target");

            migrationBuilder.DropColumn(
                name: "ChipId",
                table: "exvs2ob_battle_self");

            migrationBuilder.DropColumn(
                name: "ChipId",
                table: "exvs2ob_battle_ally");
        }
    }
}
