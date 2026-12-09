namespace WebUIInfinite.Shared.Dto.Response;

/// <summary>
/// 官方战绩页头图所需的数据。
/// </summary>
public class OfficialPlayerHeaderDto
{
    public int CardId { get; set; } = 0;

    public string ChipId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public uint PlayerLevelId { get; set; } = 1;

    public uint BadgeId { get; set; } = 0;

    public uint TotalBattle { get; set; } = 0;

    public uint TotalWin { get; set; } = 0;

    public uint SoloClassId { get; set; } = 0;

    public int SoloGrade { get; set; } = 1;

    public uint TeamClassId { get; set; } = 0;

    public int TeamGrade { get; set; } = 1;

    public uint FavouriteMsId { get; set; } = 1;

    public uint PoseId { get; set; } = 0;

    public uint MsBattle { get; set; } = 0;

    public uint MsWin { get; set; } = 0;

    public uint MasteryPoint { get; set; } = 0;
}
