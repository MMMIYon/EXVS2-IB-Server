using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;

namespace ServerInfinite.Persistence;

/// <summary>
/// EF Core 在 SQLite 上无法表达"列已存在就跳过"：<c>ADD COLUMN</c> 一旦重复就整条迁移失败并回滚，
/// 之后程序虽然继续运行，但所有读写都会因为缺列而报错。
///
/// 这里在 <c>Migrate()</c> 之前做一次幂等的结构补齐：
/// 逐项检查列 / 表 / 索引 / 视图是否存在，只补缺失的部分，最后把对应迁移记为已应用。
/// 仅对"已经有数据表、且结构已经部分新于 v1.1.1"的旧库生效；
/// 全新数据库不会进入这里，仍然走 EF 原生迁移（基线 + 升级）。
/// </summary>
public static class SchemaCompatibilityUpgrade
{
    private const string BaselineMigrationId = "20260530083847_AddDefaultStickerPilotImageFields";
    private const string V120MigrationId = "20261031010000_UpgradeToVersion120";
    private const string AddClassGradeMigrationId = "20261209082444_AddClassGrade";

    private const string CardProfileTable = "exvs2ob_card_profile";
    private const string PlayerLevelTable = "exvs2ob_battle_player_level";
    private const string GeneralSettingTable = "exvs2ob_general_setting";
    private const string DefaultStickerTable = "exvs2ob_default_sticker_profile";
    private const string MobileSuitStickerTable = "exvs2ob_ms_sticker";
    private const string UserTitleSettingTable = "exvs2ob_user_title_setting";
    private const string RouteBattleHighScoreTable = "exvs2ob_route_battle_high_score";
    private const string SubTitle1Table = "exvs2ob_user_sub_title_1";
    private const string SubTitle2Table = "exvs2ob_user_sub_title_2";
    private const string TeamClassRecordTable = "exvs2ob_battle_team_class_record";
    private const string SoloClassRecordTable = "exvs2ob_battle_solo_class_record";
    private const string PlayerLevelRankView = "exvs2ob_player_level_rank_view";
    private const string HistoryTable = "__EFMigrationsHistory";

    /// <summary>
    /// 在 EF 迁移之前调用。只有在检测到"部分升级"的旧库时才动手，其余情况完全不碰数据库。
    /// </summary>
    public static void Apply(ServerDbContext context, ILogger logger)
    {
        var connection = context.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;

        if (openedHere)
        {
            connection.Open();
        }

        try
        {
            EnsureHistoryTable(connection);

            var appliedMigrations = GetAppliedMigrations(connection);
            var baselineApplied = appliedMigrations.Contains(BaselineMigrationId);

            // 没有任何业务表 = 全新数据库，交给 EF 原生迁移处理。
            if (!TableExists(connection, CardProfileTable))
            {
                return;
            }

            if (!appliedMigrations.Contains(V120MigrationId))
            {
                ApplyV120UpgradeIfNeeded(connection, logger, baselineApplied);
            }

            if (!appliedMigrations.Contains(AddClassGradeMigrationId))
            {
                ApplyClassGradeUpgradeIfNeeded(connection, logger);
            }

            NormalizeClassMatchDefaults(connection, logger);
        }
        finally
        {
            if (openedHere)
            {
                connection.Close();
            }
        }
    }

    private static void ApplyV120UpgradeIfNeeded(DbConnection connection, ILogger logger, bool baselineApplied)
    {
            if (!NeedsRepair(connection, baselineApplied))
            {
                // 干净的 v1.1.1 旧库：EF 原生升级迁移可以正常执行，不做任何改动。
                logger.LogInformation(
                    "Database is at the v1.1.1 baseline; leaving schema upgrade to EF migrations");
                return;
            }

            logger.LogInformation(
                "Database schema is partially newer than v1.1.1 (missing migration history for {Migration}); " +
                "applying missing columns/tables idempotently",
                V120MigrationId);

            var changes = 0;

            // 1. 先补列：存在就跳过（这正是原有迁移失败的原因）。
            changes += AddColumnIfMissing(connection, logger, GeneralSettingTable, "MarkerColorId", "INTEGER NOT NULL DEFAULT 0");
            changes += AddColumnIfMissing(connection, logger, PlayerLevelTable, "BadgeExp", "INTEGER NOT NULL DEFAULT 0");
            changes += AddColumnIfMissing(connection, logger, PlayerLevelTable, "BadgeId", "INTEGER NOT NULL DEFAULT 0");
            changes += AddColumnIfMissing(connection, logger, DefaultStickerTable, "SubBackgroundId", "INTEGER NOT NULL DEFAULT 0");

            // 2. 再补表 / 索引（CREATE ... IF NOT EXISTS 天然幂等）。
            var routeBattleSql = """
                CREATE TABLE IF NOT EXISTS "exvs2ob_route_battle_high_score" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_exvs2ob_route_battle_high_score" PRIMARY KEY AUTOINCREMENT,
                    "CardId" INTEGER NOT NULL,
                    "Difficulty" INTEGER NOT NULL,
                    "ClearTime1" INTEGER NOT NULL,
                    "ClearScore1" INTEGER NOT NULL,
                    "ClearTime2" INTEGER NOT NULL,
                    "ClearScore2" INTEGER NOT NULL,
                    "ClearTime3" INTEGER NOT NULL,
                    "ClearScore3" INTEGER NOT NULL,
                    "TotalClearTime" INTEGER NOT NULL,
                    "TotalClearScore" INTEGER NOT NULL,
                    "CreateTime" TEXT NOT NULL,
                    "UpdateTime" TEXT NOT NULL,
                    CONSTRAINT "FK_exvs2ob_route_battle_high_score_exvs2ob_card_profile_CardId"
                        FOREIGN KEY ("CardId") REFERENCES "exvs2ob_card_profile" ("Id") ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_exvs2ob_route_battle_high_score_CardId_Difficulty"
                    ON "exvs2ob_route_battle_high_score" ("CardId", "Difficulty");
                CREATE INDEX IF NOT EXISTS "IX_exvs2ob_route_battle_high_score_Id"
                    ON "exvs2ob_route_battle_high_score" ("Id");
                """;

            var subTitle1Sql = """
                CREATE TABLE IF NOT EXISTS "exvs2ob_user_sub_title_1" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_exvs2ob_user_sub_title_1" PRIMARY KEY AUTOINCREMENT,
                    "CreateTime" TEXT NOT NULL,
                    "UpdateTime" TEXT NOT NULL,
                    "TitleTextId" INTEGER NOT NULL,
                    "TitleOrnamentId" INTEGER NOT NULL,
                    "TitleEffectId" INTEGER NOT NULL,
                    "TitleBackgroundPartsId" INTEGER NOT NULL,
                    "CustomText" TEXT NOT NULL,
                    "UserTitleSettingId" INTEGER NOT NULL,
                    CONSTRAINT "FK_exvs2ob_user_sub_title_1_exvs2ob_user_title_setting_UserTitleSettingId"
                        FOREIGN KEY ("UserTitleSettingId") REFERENCES "exvs2ob_user_title_setting" ("UserTitleSettingId") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_exvs2ob_user_sub_title_1_Id"
                    ON "exvs2ob_user_sub_title_1" ("Id");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_exvs2ob_user_sub_title_1_UserTitleSettingId"
                    ON "exvs2ob_user_sub_title_1" ("UserTitleSettingId");
                """;

            var subTitle2Sql = """
                CREATE TABLE IF NOT EXISTS "exvs2ob_user_sub_title_2" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_exvs2ob_user_sub_title_2" PRIMARY KEY AUTOINCREMENT,
                    "CreateTime" TEXT NOT NULL,
                    "UpdateTime" TEXT NOT NULL,
                    "TitleTextId" INTEGER NOT NULL,
                    "TitleOrnamentId" INTEGER NOT NULL,
                    "TitleEffectId" INTEGER NOT NULL,
                    "TitleBackgroundPartsId" INTEGER NOT NULL,
                    "CustomText" TEXT NOT NULL,
                    "UserTitleSettingId" INTEGER NOT NULL,
                    CONSTRAINT "FK_exvs2ob_user_sub_title_2_exvs2ob_user_title_setting_UserTitleSettingId"
                        FOREIGN KEY ("UserTitleSettingId") REFERENCES "exvs2ob_user_title_setting" ("UserTitleSettingId") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_exvs2ob_user_sub_title_2_Id"
                    ON "exvs2ob_user_sub_title_2" ("Id");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_exvs2ob_user_sub_title_2_UserTitleSettingId"
                    ON "exvs2ob_user_sub_title_2" ("UserTitleSettingId");
                """;

            changes += Execute(connection, routeBattleSql, "create exvs2ob_route_battle_high_score");
            changes += Execute(connection, subTitle1Sql, "create exvs2ob_user_sub_title_1");
            changes += Execute(connection, subTitle2Sql, "create exvs2ob_user_sub_title_2");

            // 3. 给已有卡片补齐一对一副称号行；已经有行的卡片不会重复插入。
            changes += Execute(connection, """
                INSERT INTO exvs2ob_user_sub_title_1
                    (UserTitleSettingId, TitleTextId, TitleOrnamentId, TitleEffectId,
                     TitleBackgroundPartsId, CustomText, CreateTime, UpdateTime)
                SELECT s.UserTitleSettingId, 0, 0, 0, 0, '', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
                FROM exvs2ob_user_title_setting s
                WHERE NOT EXISTS (
                    SELECT 1 FROM exvs2ob_user_sub_title_1 t WHERE t.UserTitleSettingId = s.UserTitleSettingId
                );
                """, "seed exvs2ob_user_sub_title_1");

            changes += Execute(connection, """
                INSERT INTO exvs2ob_user_sub_title_2
                    (UserTitleSettingId, TitleTextId, TitleOrnamentId, TitleEffectId,
                     TitleBackgroundPartsId, CustomText, CreateTime, UpdateTime)
                SELECT s.UserTitleSettingId, 0, 0, 0, 0, '', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
                FROM exvs2ob_user_title_setting s
                WHERE NOT EXISTS (
                    SELECT 1 FROM exvs2ob_user_sub_title_2 t WHERE t.UserTitleSettingId = s.UserTitleSettingId
                );
                """, "seed exvs2ob_user_sub_title_2");

            // 4. tracker 24 → 100 的重映射本身就是幂等的。
            changes += Execute(connection, $"""
                UPDATE "{DefaultStickerTable}" SET
                    Tracker1 = CASE Tracker1 WHEN 24 THEN 100 ELSE Tracker1 END,
                    Tracker2 = CASE Tracker2 WHEN 24 THEN 100 ELSE Tracker2 END,
                    Tracker3 = CASE Tracker3 WHEN 24 THEN 100 ELSE Tracker3 END;
                """, "remap default sticker trackers");

            if (TableExists(connection, MobileSuitStickerTable))
            {
                changes += Execute(connection, $"""
                    UPDATE "{MobileSuitStickerTable}" SET
                        Tracker1 = CASE Tracker1 WHEN 24 THEN 100 ELSE Tracker1 END,
                        Tracker2 = CASE Tracker2 WHEN 24 THEN 100 ELSE Tracker2 END,
                        Tracker3 = CASE Tracker3 WHEN 24 THEN 100 ELSE Tracker3 END;
                    """, "remap mobile suit sticker trackers");
            }

            // 5. 排行视图按 v1.2.0 的排序重建。
            changes += Execute(connection, $"""
                DROP VIEW IF EXISTS {PlayerLevelRankView};
                CREATE VIEW {PlayerLevelRankView} AS
                SELECT DENSE_RANK() OVER (ORDER BY PlayerLevelId DESC, PlayerExp DESC) AS Rank,
                       CardProfile.UserName,
                       PlayerLevel.PrestigeId, PlayerLevel.PlayerLevelId, PlayerLevel.PlayerExp,
                       TotalWin, TotalLose
                FROM exvs2ob_battle_player_level PlayerLevel
                JOIN exvs2ob_card_profile CardProfile ON PlayerLevel.CardId = CardProfile.Id
                JOIN exvs2ob_battle_win_loss_record WinLossRecord ON PlayerLevel.CardId = WinLossRecord.CardId;
                """, "recreate player level rank view");

            // 6. 结构已对齐，把基线与升级都记为已应用，避免 EF 再次执行同一条迁移。
            var productVersion = ProductInfo.GetVersion();
            RecordMigration(connection, BaselineMigrationId, productVersion);
            RecordMigration(connection, V120MigrationId, productVersion);

            logger.LogInformation(
                "Schema compatibility upgrade finished: {Changes} statement(s) applied, migrations recorded",
                changes);
    }

    private static void ApplyClassGradeUpgradeIfNeeded(DbConnection connection, ILogger logger)
    {
        if (!TableExists(connection, TeamClassRecordTable) && !TableExists(connection, SoloClassRecordTable))
        {
            return;
        }

        logger.LogInformation(
            "Ensuring Grade columns exist idempotently for migration {Migration}",
            AddClassGradeMigrationId);

        var changes = 0;
        changes += AddColumnIfMissing(connection, logger, TeamClassRecordTable, "Grade", "INTEGER NOT NULL DEFAULT 10");
        changes += AddColumnIfMissing(connection, logger, SoloClassRecordTable, "Grade", "INTEGER NOT NULL DEFAULT 10");

        RecordMigration(connection, AddClassGradeMigrationId, ProductInfo.GetVersion());

        logger.LogInformation(
            "Class grade compatibility upgrade finished: {Changes} statement(s) applied, migration {Migration} recorded",
            changes,
            AddClassGradeMigrationId);
    }

    /// <summary>
    /// 幂等修正旧库中不合规的默认段位/等级：单人最低 1-10，队伍最低 2-10。
    /// </summary>
    private static void NormalizeClassMatchDefaults(DbConnection connection, ILogger logger)
    {
        var updated = 0;

        if (TableExists(connection, TeamClassRecordTable))
        {
            updated += ExecuteNonQuery(connection,
                $"""UPDATE "{TeamClassRecordTable}" SET "ClassId" = 2 WHERE "ClassId" < 2;""");
            if (ColumnExists(connection, TeamClassRecordTable, "Grade"))
            {
                updated += ExecuteNonQuery(connection,
                    $"""UPDATE "{TeamClassRecordTable}" SET "Grade" = 1 WHERE "Grade" <= 0;""");
            }
        }

        if (TableExists(connection, SoloClassRecordTable))
        {
            updated += ExecuteNonQuery(connection,
                $"""UPDATE "{SoloClassRecordTable}" SET "ClassId" = 1 WHERE "ClassId" < 1;""");
            if (ColumnExists(connection, SoloClassRecordTable, "Grade"))
            {
                updated += ExecuteNonQuery(connection,
                    $"""UPDATE "{SoloClassRecordTable}" SET "Grade" = 1 WHERE "Grade" <= 0;""");
            }
        }

        if (updated > 0)
        {
            logger.LogInformation(
                "Normalized {Count} class match record(s) to valid defaults (Solo >= 1-10, Team >= 2-10)",
                updated);
        }
    }

    private static int ExecuteNonQuery(DbConnection connection, string sql)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteNonQuery();
    }

    private static bool NeedsRepair(DbConnection connection, bool baselineApplied)
    {
        // 历史表里没有基线记录，但业务表已经存在 = 未发布过的调试结构。
        if (!baselineApplied)
        {
            return true;
        }

        // 只要有任何一件 v1.2.0 才有的对象已经存在，就说明这库是"半升级"状态。
        return ColumnExists(connection, PlayerLevelTable, "BadgeExp")
               || ColumnExists(connection, PlayerLevelTable, "BadgeId")
               || ColumnExists(connection, GeneralSettingTable, "MarkerColorId")
               || ColumnExists(connection, DefaultStickerTable, "SubBackgroundId")
               || TableExists(connection, RouteBattleHighScoreTable)
               || TableExists(connection, SubTitle1Table)
               || TableExists(connection, SubTitle2Table);
    }

    private static int AddColumnIfMissing(
        DbConnection connection,
        ILogger logger,
        string table,
        string column,
        string definition)
    {
        if (!TableExists(connection, table))
        {
            logger.LogWarning("Skip adding {Table}.{Column}: table does not exist", table, column);
            return 0;
        }

        if (ColumnExists(connection, table, column))
        {
            logger.LogInformation("Column {Table}.{Column} already exists; skipped", table, column);
            return 0;
        }

        Execute(connection, $"""ALTER TABLE "{table}" ADD COLUMN "{column}" {definition};""",
            $"add column {table}.{column}");
        logger.LogInformation("Column {Table}.{Column} added", table, column);

        return 1;
    }

    private static void EnsureHistoryTable(DbConnection connection)
    {
        Execute(connection, $"""
            CREATE TABLE IF NOT EXISTS "{HistoryTable}" (
                "MigrationId" TEXT NOT NULL CONSTRAINT "PK_{HistoryTable}" PRIMARY KEY,
                "ProductVersion" TEXT NOT NULL
            );
            """, "ensure migration history table");
    }

    private static HashSet<string> GetAppliedMigrations(DbConnection connection)
    {
        var migrations = new HashSet<string>(StringComparer.Ordinal);

        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT \"MigrationId\" FROM \"{HistoryTable}\";";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            migrations.Add(reader.GetString(0));
        }

        return migrations;
    }

    private static bool TableExists(DbConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        AddParameter(command, "$name", table);

        return Convert.ToInt64(command.ExecuteScalar() ?? 0L) > 0;
    }

    private static bool ColumnExists(DbConnection connection, string table, string column)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info(\"{table}\");";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void RecordMigration(DbConnection connection, string migrationId, string productVersion)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            $"INSERT OR IGNORE INTO \"{HistoryTable}\" (\"MigrationId\", \"ProductVersion\") VALUES ($id, $version);";
        AddParameter(command, "$id", migrationId);
        AddParameter(command, "$version", productVersion);
        command.ExecuteNonQuery();
    }

    private static int Execute(DbConnection connection, string sql, string description)
    {
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Schema compatibility step failed: {description}", ex);
        }

        return 1;
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
