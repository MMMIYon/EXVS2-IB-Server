using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Cards.Battle.History;

[Table("exvs2ob_battle_action_log")]
[Index(nameof(Id))]
[Index(nameof(Id), nameof(BattleHistoryId))]
[Index(nameof(BattleHistoryId), nameof(CardId))]
public class BattleActionLog : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; }
    
    [Required]
    public int BattleHistoryId { get; set; }
    
    [Required]
    public int CardId { get; set; }

    /// <summary>动作所属的对局内槽位（1 = 自己，2 = 队友，3/4 = 敌方），与 BattlePerson.PlayerSlot 对应。</summary>
    public int PlayerSlot { get; set; } = 0;
    
    [Required]
    public uint FrameTime { get; set; }

    [Required] 
    public string PlayerName { get; set; } = string.Empty;
    
    [Required]
    public uint ActionType { get; set; }
    
    public virtual BattleHistory BattleHistory { get; set; } = null!;
}