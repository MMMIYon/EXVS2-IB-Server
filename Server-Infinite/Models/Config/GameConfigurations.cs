namespace ServerInfinite.Models.Config;

public class GameConfigurations
{
    public uint TrainingMinutes { get; set; }
    public uint[]? NewMobileSuits { get; set; } = null;
    public uint[]? UpdatedMobileSuits { get; set; } = null;
    public FesConfigurations FesConfigurations { get; set; } = new();
    public TriadConfigurations TriadConfigurations { get; set; } = new();
    public RouteBattleConfigurations RouteBattleConfigurations { get; set; } = new();

    /// <summary>玩家点数（等级经验）加成活动。</summary>
    public PlayerPointBonusConfigurations PlayerPointBonus { get; set; } = new();
}
