namespace ServerInfinite.Common.Telemetry;

/// <summary>
/// 经验/亲密度埋点：把客户端每局上报的经验、亲密度增量写成 CSV，
/// 用来反推客户端的经验公式（等级经验、领航员亲密度）。
/// 输出到 Logs/exp-telemetry.csv，一行一局。
/// </summary>
public static class ExpTelemetry
{
    private static readonly object Sync = new();

    private static readonly string CsvPath =
        Path.Combine(AppContext.BaseDirectory, "Logs", "exp-telemetry.csv");

    private const string Header =
        "time,cardId,scene,mode,win,score,scoreRank,elapsedSeconds,givenDamage,takenDamage,comboDamage," +
        "levelIdBefore,levelIdAfter,playerLevelId,levelExp,badgeId,badgePoint," +
        "guestNavId,guestNavFamiliarityDelta,battleNavId,battleNavFamiliarityDelta,consecutiveWin";

    public static void Write(
        int cardId,
        string scene,
        string mode,
        bool isWin,
        uint score,
        uint scoreRank,
        uint elapsedSeconds,
        uint givenDamage,
        uint takenDamage,
        uint comboDamage,
        uint levelIdBefore,
        uint levelIdAfter,
        uint playerLevelId,
        uint levelExp,
        uint badgeId,
        uint badgePoint,
        uint guestNavId,
        uint guestNavFamiliarityDelta,
        uint battleNavId,
        uint battleNavFamiliarityDelta,
        uint consecutiveWin)
    {
        try
        {
            var line = string.Join(',',
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                cardId,
                scene,
                mode,
                isWin ? 1 : 0,
                score,
                scoreRank,
                elapsedSeconds,
                givenDamage,
                takenDamage,
                comboDamage,
                levelIdBefore,
                levelIdAfter,
                playerLevelId,
                levelExp,
                badgeId,
                badgePoint,
                guestNavId,
                guestNavFamiliarityDelta,
                battleNavId,
                battleNavFamiliarityDelta,
                consecutiveWin);

            lock (Sync)
            {
                var directory = Path.GetDirectoryName(CsvPath);

                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (!File.Exists(CsvPath))
                {
                    File.WriteAllText(CsvPath, Header + Environment.NewLine);
                }

                File.AppendAllText(CsvPath, line + Environment.NewLine);
            }
        }
        catch
        {
            // 埋点失败不影响对局保存
        }
    }
}
