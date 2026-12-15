namespace WebUIInfinite.Shared.Dto.Response;

/// <summary>
/// 单台机体的战绩统计：累计胜负、滚动窗口、觉醒与单人/队伍分布、
/// 使用率/使用排名，以及官方累计统计（输出/击破/十连胜/无伤/觉醒输出）。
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

    /// <summary>该机体的使用次数（exvs2ob_ms_usage.MsUsedNum）。</summary>
    public uint MsUsedNum { get; set; } = 0;

    /// <summary>该机体在卡片内的使用排名（按使用次数），0 表示没有使用记录。</summary>
    public int MsUsedRank { get; set; } = 0;

    /// <summary>该机体的使用占比（%），分母是卡片全部机体的使用次数之和。</summary>
    public double MsUsedRate { get; set; } = 0;

    /// <summary>该机体的累计输出。</summary>
    public uint TotalGivenDamage { get; set; } = 0;

    /// <summary>该机体的累计击破敌机数。</summary>
    public uint TotalEnemyDefeatedCount { get; set; } = 0;

    /// <summary>该机体在排位赛中达成十连胜的次数。</summary>
    public uint TotalClassMatchTenConsecutiveWinCount { get; set; } = 0;

    /// <summary>该机体的累计无伤场数。</summary>
    public uint TotalNoDamageBattleCount { get; set; } = 0;

    /// <summary>该机体的累计觉醒输出。</summary>
    public uint TotalExBurstDamage { get; set; } = 0;

    /// <summary>该机体的累计受伤（由对局记录汇总）。</summary>
    public uint TotalTakenDamage { get; set; } = 0;

    /// <summary>该机体的累计被击坠次数（由对局记录汇总）。</summary>
    public uint TotalDownedCount { get; set; } = 0;

    /// <summary>该机体的累计过热次数（由对局记录汇总）。</summary>
    public uint TotalOverheatCount { get; set; } = 0;

    /// <summary>该机体的累计完胜场数（获胜且没有受伤，由对局记录汇总）。</summary>
    public uint TotalPerfectWinCount { get; set; } = 0;

    /// <summary>按对战模式（OfflineSolo / OfflineTeam / ClassMatchSolo …）的场次分布。</summary>
    public List<MobileSuitModeStats> Modes { get; set; } = new();

    /// <summary>全服同机体 4 项排名（场次 / 胜场 / 胜率 / 使用率），无对局记录时为 null。</summary>
    public MobileSuitServerRanksDto? ServerRanks { get; set; }
}

/// <summary>全服同机体 4 项排名（同分并列）。</summary>
public class MobileSuitServerRanksDto
{
    public int Battles { get; set; }
    public int Wins { get; set; }
    public int WinRate { get; set; }
    public int Usage { get; set; }
    public int TotalPlayers { get; set; }
}

/// <summary>单台机体在某个对战模式下的场次与胜场。</summary>
public class MobileSuitModeStats
{
    public string BattleMode { get; set; } = string.Empty;

    public uint BattleCount { get; set; } = 0;

    public uint WinCount { get; set; } = 0;

    public uint LoseCount => BattleCount - WinCount;
}
