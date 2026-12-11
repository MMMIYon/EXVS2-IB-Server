using System.Globalization;
using nue.protocol.exvs;
using ServerInfinite.Models.Config;

namespace ServerInfinite.Commands.LoadGameData;

/// <summary>
/// 玩家点数（等级经验）活动下发。
///
/// 客户端负责计算升级，但它从 LoadGameData 读两组参数：
///   1) 顶层的 vs_player_level_point / cpu_player_level_point —— 每局获得的基础点数；
///   2) player_point_bonus_setting —— { start_date, end_date, point_bonus } 活动窗口与额外点数。
/// 所以「经验 N 倍」= 把基础点数乘以 N（本命令覆盖顶层值），或活动期间下发 point_bonus。
///
/// 领航员亲密度没有对应协议字段，不受本配置影响。
/// </summary>
public class PlayerPointBonusCommand : ILoadGameDataCommand
{
    private readonly CardServerConfig _config;

    public PlayerPointBonusCommand(CardServerConfig config)
    {
        _config = config;
    }

    public void Fill(Response.LoadGameData loadGameData)
    {
        var bonus = _config.GameConfigurations.PlayerPointBonus ?? new PlayerPointBonusConfigurations();

        if (!bonus.Enabled)
        {
            return;
        }

        var route = _config.GameConfigurations.RouteBattleConfigurations ?? new RouteBattleConfigurations();

        // 1) 倍率：以 RouteBattle 的基础点数为基准放大
        if (bonus.Multiplier > 0)
        {
            loadGameData.VsPlayerLevelPoint = (uint) Math.Round(route.VsPlayerLevelPoint * bonus.Multiplier, MidpointRounding.AwayFromZero);
            loadGameData.CpuPlayerLevelPoint = (uint) Math.Round(route.CpuPlayerLevelPoint * bonus.Multiplier, MidpointRounding.AwayFromZero);
        }

        // 2) 绝对覆盖（优先级更高）
        if (bonus.VsPlayerLevelPoint > 0)
        {
            loadGameData.VsPlayerLevelPoint = bonus.VsPlayerLevelPoint;
        }

        if (bonus.CpuPlayerLevelPoint > 0)
        {
            loadGameData.CpuPlayerLevelPoint = bonus.CpuPlayerLevelPoint;
        }

        // 3) 活动窗口 + 额外点数
        var now = DateTime.Now;
        var start = ParseLocal(bonus.StartDate, now.AddDays(-1));
        var end = ParseLocal(bonus.EndDate, now.AddDays(1));

        loadGameData.PlayerPointBonusSetting = new Response.LoadGameData.PlayerPointBonusEvent
        {
            StartDate = ToUnix(start),
            EndDate = ToUnix(end),
            // 0 视为 1（不加成），避免误配把经验乘成 0
            PointBonus = bonus.PointBonus > 0 ? bonus.PointBonus : 1u
        };
    }

    private static DateTime ParseLocal(string text, DateTime fallback)
    {
        if (DateTime.TryParseExact(text, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal, out var value))
        {
            return value;
        }

        return fallback;
    }

    private static ulong ToUnix(DateTime local)
    {
        return (ulong) new DateTimeOffset(local).ToUnixTimeSeconds();
    }
}
