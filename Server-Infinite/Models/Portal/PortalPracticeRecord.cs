using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Portal;

/// <summary>
/// 练习模式（トライアル/コース）成绩。协议只在文本里带过练习结果，没有可写表，
/// 因此网站侧单独落一份，用于战绩页的"练习课程"区块。
/// </summary>
[Table("exvs2ob_portal_practice_record")]
[Index(nameof(CardId), nameof(CourseId))]
public class PortalPracticeRecord : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>课程 id（练习关卡）。</summary>
    public uint CourseId { get; set; } = 0;

    /// <summary>最高分。</summary>
    public uint BestScore { get; set; } = 0;

    /// <summary>最快通关时间（秒）。</summary>
    public uint BestTimeSeconds { get; set; } = 0;

    /// <summary>完成次数。</summary>
    public uint ClearCount { get; set; } = 0;
}
