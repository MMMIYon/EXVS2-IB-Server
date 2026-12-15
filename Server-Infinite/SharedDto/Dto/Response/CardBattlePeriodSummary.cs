namespace WebUIInfinite.Shared.Dto.Response;

/// <summary>
/// 一个统计范围在「近一天 / 近七天 / 近三十天」三个滚动窗口内的战绩。
/// 与赛季无关，纯粹按对战时间计算。
/// </summary>
public class BattlePeriodWindows
{
    /// <summary>近 24 小时。</summary>
    public BattleModeRecord Today { get; set; } = new();

    /// <summary>近 7 天。</summary>
    public BattleModeRecord Week { get; set; } = new();

    /// <summary>近 30 天。</summary>
    public BattleModeRecord Month { get; set; } = new();
}

/// <summary>
/// 战绩页时间区间统计：全部模式 / 排位 / 店内 三套窗口。
/// </summary>
public class CardBattlePeriodSummary
{
    /// <summary>卡片 Id，0 表示没有找到对应卡片。</summary>
    public int CardId { get; set; } = 0;

    public BattlePeriodWindows Overall { get; set; } = new();

    public BattlePeriodWindows ClassMatch { get; set; } = new();

    public BattlePeriodWindows Offline { get; set; } = new();
}
