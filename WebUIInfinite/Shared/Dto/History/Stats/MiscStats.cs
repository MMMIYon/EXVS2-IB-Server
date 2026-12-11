namespace WebUIInfinite.Shared.Dto.History.Stats;

public class MiscStats
{
    public uint Score { get; set; } = 0;
    public uint ScoreRank { get; set; } = 0;
    public uint OverheatCount { get; set; } = 0;

    /// <summary>完全击坠（客户端 complete_down_flag）。</summary>
    public bool CompleteDownFlag { get; set; } = false;

    /// <summary>完胜（客户端 perfect_win_flag）。</summary>
    public bool PerfectWinFlag { get; set; } = false;

    /// <summary>大胜（客户端 great_win_flag）。</summary>
    public bool GreatWinFlag { get; set; } = false;

    /// <summary>完败（客户端 complete_defeat_flag）。</summary>
    public bool CompleteDefeatFlag { get; set; } = false;
}
