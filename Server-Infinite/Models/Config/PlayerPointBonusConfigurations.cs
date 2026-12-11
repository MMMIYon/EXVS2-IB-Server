namespace ServerInfinite.Models.Config;

/// <summary>
/// 玩家等级经验（玩家点数）加速活动。对应 LoadGameData 的两组字段：
///   - 顶层 vs_player_level_point / cpu_player_level_point（每局基础点数）
///   - player_point_bonus_setting = { start_date, end_date, point_bonus }（活动窗口与额外点数）
///
/// 客户端在开局读一次 LoadGameData，之后自己按这些参数结算等级经验，
/// 所以改完配置需要「重启服务端 + 重启游戏客户端」才会生效。
/// </summary>
public class PlayerPointBonusConfigurations
{
    /// <summary>是否启用。关闭时不下发任何覆盖，客户端按 RouteBattleConfigurations 的默认值结算。</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// 倍率：把 VsPlayerLevelPoint / CpuPlayerLevelPoint 乘以该值（2 = 双倍经验）。
    /// 0 表示不使用倍率。绝对覆盖（下面两个字段）优先级更高。
    /// </summary>
    public double Multiplier { get; set; } = 0;

    /// <summary>
    /// PvP 每局玩家点数的绝对值；0 表示沿用倍率/默认值。
    /// 实测：练习模式（CPU 战）不受该值影响。
    /// </summary>
    public uint VsPlayerLevelPoint { get; set; } = 0;

    /// <summary>
    /// CPU 战每局玩家点数的绝对值；0 表示沿用倍率/默认值。
    /// 实测：设成 5 后练习模式经验仍为 3，说明该值不进入练习模式的经验公式。
    /// </summary>
    public uint CpuPlayerLevelPoint { get; set; } = 0;

    /// <summary>
    /// 经验倍率（实测：练习模式 baseline 3 exp，PointBonus=100 → 300 exp，PointBonus=0/1 → 3 exp）。
    /// 1 = 不变，2 = 双倍，3 = 三倍……0 按 1 处理。
    /// 这是「玩家等级加速」的实际开关。
    /// </summary>
    public uint PointBonus { get; set; } = 1;

    /// <summary>活动开始时间，本地时间，格式 yyyy-MM-dd HH:mm:ss。留空默认前一天。</summary>
    public string StartDate { get; set; } = string.Empty;

    /// <summary>活动结束时间，本地时间，格式 yyyy-MM-dd HH:mm:ss。留空默认后一天。</summary>
    public string EndDate { get; set; } = string.Empty;
}
