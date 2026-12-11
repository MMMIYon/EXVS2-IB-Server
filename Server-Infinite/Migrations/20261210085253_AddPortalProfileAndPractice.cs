using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddPortalProfileAndPractice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactQq",
                table: "exvs2ob_player_profile",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HiddenStickerBackgrounds",
                table: "exvs2ob_player_profile",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HiddenStickerEffects",
                table: "exvs2ob_player_profile",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "OpenEmailInfo",
                table: "exvs2ob_player_profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "OpenGroupInfo",
                table: "exvs2ob_player_profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "OpenSkillPointInfo",
                table: "exvs2ob_player_profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RandomStickerPose",
                table: "exvs2ob_player_profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "exvs2ob_portal_practice_record",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CardId = table.Column<int>(type: "INTEGER", nullable: false),
                    CourseId = table.Column<uint>(type: "INTEGER", nullable: false),
                    BestScore = table.Column<uint>(type: "INTEGER", nullable: false),
                    BestTimeSeconds = table.Column<uint>(type: "INTEGER", nullable: false),
                    ClearCount = table.Column<uint>(type: "INTEGER", nullable: false),
                    CreateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exvs2ob_portal_practice_record", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_portal_practice_record_CardId_CourseId",
                table: "exvs2ob_portal_practice_record",
                columns: new[] { "CardId", "CourseId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exvs2ob_portal_practice_record");

            migrationBuilder.DropColumn(
                name: "ContactQq",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "HiddenStickerBackgrounds",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "HiddenStickerEffects",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "OpenEmailInfo",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "OpenGroupInfo",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "OpenSkillPointInfo",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "RandomStickerPose",
                table: "exvs2ob_player_profile");
        }
    }
}
