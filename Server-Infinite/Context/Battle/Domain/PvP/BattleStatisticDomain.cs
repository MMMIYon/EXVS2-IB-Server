namespace ServerInfinite.Context.Battle.Domain.PvP;

public class BattleStatisticDomain
{
    public ulong PlayedAt { get; set; } = 0;
    public uint ElapsedSeconds { get; set; } = 0;
    public uint StageId { get; set; } = 0;
    public uint Score { get; set; } = 0;
    public uint ScoreRank { get; set; } = 0;
    public uint TotalGivenDamage { get; set; } = 0;
    public uint TotalTakenDamage { get; set; } = 0;
    public uint TotalEnemyDefeatedCount { get; set; } = 0;
    public uint ConsecutiveWinCount { get; set; } = 0;
    /// <summary>自己（我方）被击坠次数，来自协议 PlayResultGroup.downed_num。</summary>
    public uint DownedNum { get; set; } = 0;

    public bool NoDamageFlag { get; set; } = false;

    /// <summary>完全击坠（协议 complete_down_flag）。</summary>
    public bool CompleteDownFlag { get; set; } = false;

    /// <summary>完胜（协议 perfect_win_flag）。</summary>
    public bool PerfectWinFlag { get; set; } = false;

    /// <summary>大胜（协议 great_win_flag）。</summary>
    public bool GreatWinFlag { get; set; } = false;

    /// <summary>完败（协议 complete_defeat_flag）。</summary>
    public bool CompleteDefeatFlag { get; set; } = false;
    public uint TotalExBurstDamage { get; set; } = 0;
    public uint BurstType { get; set; } = 0;
    public uint BurstCount { get; set; } = 0;
    public uint OverheatCount { get; set; } = 0;
    public uint ComboGivenDamage { get; set; } = 0;
    public uint SkinId { get; set; } = 0;
}