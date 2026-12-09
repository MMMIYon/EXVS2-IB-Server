namespace WebUIInfinite.Shared.Dto.Response;

/// <summary>
/// 单台机体的战绩统计：累计胜负、滚动窗口、觉醒与单人/队伍分布。
/// 数据来自 exvs2ob_battle_history + exvs2ob_battle_self，按对战时间精确统计。
/// </summary>
public class MobileSuitBattleStatsDto
{
    /// <summary>卡片 Id，0 表示没有找到对应卡片。</summary>
    public int CardId { get; set; } = 0;

    public uint MstMobileSuitId { get; set; } = 0;

    /// <summary>该机体的累计对战场数。</summary>
    public uint BattleCount { get; set; } = 0;

    /// <summary>该机体的累计胜场。</summary>
    public uint WinCount { get; set; } = 0;

    /// <summary>近一天 / 近七天 / 近三十天的滚动窗口。</summary>
    public BattlePeriodWindows Windows { get; set; } = new();

    /// <summary>EX 觉醒为 Extend 的对战场数。</summary>
    public uint ExtendBattleCount { get; set; } = 0;

    /// <summary>EX 觉醒为 Fighting 的对战场数。</summary>
    public uint FightingBattleCount { get; set; } = 0;

    /// <summary>EX 觉醒为 Shooting 的对战场数。</summary>
    public uint ShootingBattleCount { get; set; } = 0;

    public uint SoloBattleCount { get; set; } = 0;

    public uint SoloWinCount { get; set; } = 0;

    public uint TeamBattleCount { get; set; } = 0;

    public uint TeamWinCount { get; set; } = 0;
}
