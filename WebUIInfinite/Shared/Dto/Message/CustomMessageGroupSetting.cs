using WebUIInfinite.Shared.Dto.Enum;

namespace WebUIInfinite.Shared.Dto.Message;

/// <summary>
/// Client-aligned (Q2=A) communication message configuration:
/// MessagePosition / AllowReceiveMessage / CommandMessageAutoFlag at the top, plus
/// three 6-direction groups, one per CommandMessageMode.
/// </summary>
public class CustomMessageGroupSetting
{
    public MessagePosition MessagePosition { get; set; } = MessagePosition.Center;
    public bool AllowReceiveMessage { get; set; } = true;
    public bool CommandMessageAutoFlag { get; set; } = false;

    /// <summary>战斗中的贴纸通信显示（官方「戦闘中のスタンプ通信表示」）。</summary>
    public bool PlayingStampFlag { get; set; } = true;

    public CustomMessageGroup SoloGroup { get; set; } = new();
    public CustomMessageGroup TeamGroup { get; set; } = new();
    public CustomMessageGroup InstantTeamGroup { get; set; } = new();

    /// <summary>每个模式可保存三套战斗中通讯（官方セット1/2/3）。</summary>
    public List<CustomMessageGroup> SoloSets { get; set; } = new();

    public List<CustomMessageGroup> TeamSets { get; set; } = new();

    public List<CustomMessageGroup> InstantTeamSets { get; set; } = new();

    /// <summary>当前生效的套组序号（0..2）。</summary>
    public int SoloSetIndex { get; set; } = 0;

    public int TeamSetIndex { get; set; } = 0;

    public int InstantTeamSetIndex { get; set; } = 0;
}
