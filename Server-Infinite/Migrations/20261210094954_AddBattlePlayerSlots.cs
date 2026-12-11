using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddBattlePlayerSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PlayerSlot",
                table: "exvs2ob_battle_target",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PlayerSlot",
                table: "exvs2ob_battle_self",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PlayerSlot",
                table: "exvs2ob_battle_ally",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PlayerSlot",
                table: "exvs2ob_battle_action_log",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // 老数据回填：自己=1、队友=2、敌方按 Id 顺序 3/4，行动日志再按 CardId 归到对应槽位。
            // 撞号的老数据无法区分（那时还没有外服记录），归到最小槽位即可。
            migrationBuilder.Sql(@"UPDATE exvs2ob_battle_self SET PlayerSlot = 1 WHERE PlayerSlot = 0;");
            migrationBuilder.Sql(@"UPDATE exvs2ob_battle_ally SET PlayerSlot = 2 WHERE PlayerSlot = 0;");
            migrationBuilder.Sql(@"UPDATE exvs2ob_battle_target SET PlayerSlot = 3 + (
    SELECT COUNT(*) FROM exvs2ob_battle_target AS t2
    WHERE t2.BattleHistoryId = exvs2ob_battle_target.BattleHistoryId AND t2.Id < exvs2ob_battle_target.Id
) WHERE PlayerSlot = 0;");
            migrationBuilder.Sql(@"UPDATE exvs2ob_battle_action_log SET PlayerSlot = COALESCE(
    (SELECT 1 FROM exvs2ob_battle_self s
        WHERE s.BattleHistoryId = exvs2ob_battle_action_log.BattleHistoryId AND s.CardId = exvs2ob_battle_action_log.CardId LIMIT 1),
    (SELECT 2 FROM exvs2ob_battle_ally a
        WHERE a.BattleHistoryId = exvs2ob_battle_action_log.BattleHistoryId AND a.CardId = exvs2ob_battle_action_log.CardId LIMIT 1),
    (SELECT t.PlayerSlot FROM exvs2ob_battle_target t
        WHERE t.BattleHistoryId = exvs2ob_battle_action_log.BattleHistoryId AND t.CardId = exvs2ob_battle_action_log.CardId
        ORDER BY t.PlayerSlot LIMIT 1),
    0
) WHERE PlayerSlot = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlayerSlot",
                table: "exvs2ob_battle_target");

            migrationBuilder.DropColumn(
                name: "PlayerSlot",
                table: "exvs2ob_battle_self");

            migrationBuilder.DropColumn(
                name: "PlayerSlot",
                table: "exvs2ob_battle_ally");

            migrationBuilder.DropColumn(
                name: "PlayerSlot",
                table: "exvs2ob_battle_action_log");
        }
    }
}
