using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServerInfinite.Models.Cards.Battle.History;

public class BattlePerson : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; }
    
    [Required]
    public int BattleHistoryId { get; set; }
    
    [Required]
    public uint CardId { get; set; }

    /// <summary>
    /// 玩家卡号（ChipId）。CardId 只是本服务器的自增主键，
    /// 不同服务器之间会重复（都从 1 开始），因此跨服/对局双方的身份必须用 CardId + ChipId 组合判断。
    /// 旧数据为空字符串，表示"未记录卡号"，退回只按 CardId 处理。
    /// </summary>
    public string ChipId { get; set; } = string.Empty;
    
    [Required]
    public string PlayerName { get; set; } = string.Empty;
    
    [Required]
    public uint ClassId { get; set; }
    
    [Required]
    public uint PrestigeId { get; set; }
    
    [Required]
    public uint LevelId { get; set; }
    
    [Required]
    public uint MobileSuitId { get; set; }
    
    [Required]
    public uint SkinId { get; set; }
    
    [Required]
    public uint Mastery { get; set; }
    
    [Required]
    public uint BurstType { get; set; }

    /// <summary>该玩家被击坠（阵亡）次数。自己取自 downed_num，敌我队友取自各自的 down_num。</summary>
    public uint DownNum { get; set; } = 0;

    /// <summary>该玩家击坠敌机的次数。协议只提供我方总数（total_defeat_num），敌方该值未知时记 0。</summary>
    public uint KillNum { get; set; } = 0;

    /// <summary>
    /// 对局内槽位：1 = 自己，2 = 队友，3/4 = 敌方 1/2。
    /// 时间轴按槽位分组，这样即使两个人的 CardId 相同（跨服撞号）也不会串台。
    /// 老数据为 0，前端回退到按 CardId 分组。
    /// </summary>
    public int PlayerSlot { get; set; } = 0;
    
    public virtual BattleHistory BattleHistory { get; set; } = null!;
}