namespace WebUIInfinite.Client.Models;

/// <summary>与后端 PortalResult&lt;T&gt; 对应的统一返回包。</summary>
public class PortalResult<T>
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public T? Data { get; set; }
}

public class BattleDayView
{
    public string Date { get; set; } = string.Empty;

    public int Battles { get; set; }

    public int Wins { get; set; }

    public int Loses { get; set; }
}

public class BattleDayItemView
{
    public int BattleHistoryId { get; set; }

    public ulong PlayedAt { get; set; }

    public string BattleMode { get; set; } = string.Empty;

    public bool IsWin { get; set; }

    public uint Score { get; set; }

    public uint ElapsedSeconds { get; set; }
}

public class BattlePlayerView
{
    public int CardId { get; set; }

    public string ChipId { get; set; } = string.Empty;

    public string PlayerName { get; set; } = string.Empty;

    public uint ClassId { get; set; }

    public uint PrestigeId { get; set; }

    public uint LevelId { get; set; }

    public uint MobileSuitId { get; set; }

    public uint SkinId { get; set; }

    public uint Mastery { get; set; }

    public uint BurstType { get; set; }

    public uint DownNum { get; set; }

    public uint KillNum { get; set; }

    public int PlayerSlot { get; set; }
}

public class BattleActionView
{
    public uint FrameTime { get; set; }

    public int CardId { get; set; }

    public int PlayerSlot { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public uint ActionType { get; set; }
}

public class BattleDetailView
{
    public int BattleHistoryId { get; set; }

    public string BattleMode { get; set; } = string.Empty;

    public bool IsWin { get; set; }

    public ulong PlayedAt { get; set; }

    public uint ElapsedSeconds { get; set; }

    public uint StageId { get; set; }

    public uint Score { get; set; }

    public uint ScoreRank { get; set; }

    public uint BurstType { get; set; }

    public uint BurstCount { get; set; }

    public uint TotalExBurstDamage { get; set; }

    public uint GivenDamage { get; set; }

    public uint TakenDamage { get; set; }

    public uint ComboGivenDamage { get; set; }

    public uint OverheatCount { get; set; }

    public uint ConsecutiveWinCount { get; set; }

    public bool NoDamageFlag { get; set; }

    public bool PerfectWinFlag { get; set; }

    public bool GreatWinFlag { get; set; }

    public bool CompleteDownFlag { get; set; }

    public bool CompleteDefeatFlag { get; set; }

    public BattlePlayerView? Self { get; set; }

    public BattlePlayerView? Ally { get; set; }

    public List<BattlePlayerView> Targets { get; set; } = new();

    public List<BattleActionView> Actions { get; set; } = new();
}

/// <summary>路线战单个难度的最佳成绩。</summary>
public class RouteRecordView
{
    public uint Difficulty { get; set; }

    public uint ClearTime1 { get; set; }

    public uint ClearScore1 { get; set; }

    public uint ClearTime2 { get; set; }

    public uint ClearScore2 { get; set; }

    public uint ClearTime3 { get; set; }

    public uint ClearScore3 { get; set; }

    public uint TotalClearTime { get; set; }

    public uint TotalClearScore { get; set; }

    public bool HasRecord { get; set; }
}

public class RouteProgressView
{
    public uint Difficulty { get; set; }

    public uint StageNum { get; set; }

    public uint PatternId { get; set; }

    public uint BossId1 { get; set; }

    public uint? BossId2 { get; set; }

    public uint CurrentGauge { get; set; }

    public uint MaxGauge { get; set; }

    public uint MstMobileSuitId { get; set; }

    public List<uint> CustomChipIds { get; set; } = new();
}

public class RouteRecordResult
{
    public int DifficultyCount { get; set; }

    public List<RouteRecordView> Records { get; set; } = new();

    public RouteProgressView? Progress { get; set; }
}

public class PracticeRecordView
{
    public uint CourseId { get; set; }

    public uint BestScore { get; set; }

    public uint BestTimeSeconds { get; set; }

    public uint ClearCount { get; set; }
}

public class ClassDailyView
{
    public string Date { get; set; } = string.Empty;

    public int Battles { get; set; }

    public int Wins { get; set; }

    public int Loses { get; set; }
}

public class ClassRecordView
{
    public bool Team { get; set; }

    public int ClassId { get; set; }

    public int Grade { get; set; }

    public double Rate { get; set; }

    public List<ClassDailyView> Daily { get; set; } = new();
}
