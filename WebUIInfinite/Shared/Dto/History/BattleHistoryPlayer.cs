namespace WebUIInfinite.Shared.Dto.History;

public class BattleHistoryPlayer
{
    public required uint CardId { get; set; }
    public required string PlayerName { get; set; }
    public bool HasCard { get; set; }
    public uint BurstType { get; set; }
    public required uint ClassId { get; set; }
    public required uint PrestigeId { get; set; }
    public required uint LevelId { get; set; }
    public required uint MobileSuitId { get; set; }
    public uint CostumeId { get; set; } = 0;
    public required uint SkinId { get; set; }
    public required uint Mastery { get; set; }
    public uint ConsecutiveWinCount { get; set; } = 0;

    /// <summary>被击坠（阵亡）次数。</summary>
    public uint DownNum { get; set; } = 0;

    /// <summary>击坠敌机次数（仅我方有协议数据，敌方未知时为 0）。</summary>
    public uint KillNum { get; set; } = 0;

    /// <summary>对局内槽位：1 = 自己，2 = 队友，3/4 = 敌方；0 表示老数据未记录。</summary>
    public int PlayerSlot { get; set; } = 0;
}