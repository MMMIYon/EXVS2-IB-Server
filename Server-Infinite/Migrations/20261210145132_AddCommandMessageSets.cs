using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddCommandMessageSets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_exvs2ob_command_message_data_MessageSettingId_Mode",
                table: "exvs2ob_command_message_data");

            migrationBuilder.AddColumn<int>(
                name: "InstantTeamActiveSet",
                table: "exvs2ob_message_setting",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SoloActiveSet",
                table: "exvs2ob_message_setting",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TeamActiveSet",
                table: "exvs2ob_message_setting",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SetIndex",
                table: "exvs2ob_command_message_data",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_command_message_data_MessageSettingId_Mode_SetIndex",
                table: "exvs2ob_command_message_data",
                columns: new[] { "MessageSettingId", "Mode", "SetIndex" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_exvs2ob_command_message_data_MessageSettingId_Mode_SetIndex",
                table: "exvs2ob_command_message_data");

            migrationBuilder.DropColumn(
                name: "InstantTeamActiveSet",
                table: "exvs2ob_message_setting");

            migrationBuilder.DropColumn(
                name: "SoloActiveSet",
                table: "exvs2ob_message_setting");

            migrationBuilder.DropColumn(
                name: "TeamActiveSet",
                table: "exvs2ob_message_setting");

            migrationBuilder.DropColumn(
                name: "SetIndex",
                table: "exvs2ob_command_message_data");

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_command_message_data_MessageSettingId_Mode",
                table: "exvs2ob_command_message_data",
                columns: new[] { "MessageSettingId", "Mode" },
                unique: true);
        }
    }
}
