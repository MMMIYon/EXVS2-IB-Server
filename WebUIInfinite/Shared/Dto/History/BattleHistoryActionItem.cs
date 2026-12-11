namespace WebUIInfinite.Shared.Dto.History;

public class BattleHistoryActionItem
{
    public required int CardId { get; set; }

    /// <summary>动作所属的对局内槽位（1 = 自己，2 = 队友，3/4 = 敌方），0 表示老数据未记录。</summary>
    public int PlayerSlot { get; set; } = 0;

    public required string PlayerName { get; set; } = string.Empty;
    public required uint FrameTime { get; set; }
    public required uint ActionType { get; set; }
}