using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.News;

/// <summary>
/// 站点新闻 / 公告。内容按语言分列存储，前端按当前语言取对应列。
/// Category 取值与前端标签一致：update / event / notice / other。
/// </summary>
[Table("exvs2ob_news_article")]
[Index(nameof(Id))]
[Index(nameof(PublishedAt))]
[Index(nameof(Category), nameof(PublishedAt))]
public class NewsArticle : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; }

    [Required]
    [MaxLength(32)]
    public string Category { get; set; } = "notice";

    /// <summary>发布时间（Unix 秒）。</summary>
    [Required]
    public ulong PublishedAt { get; set; } = 0;

    /// <summary>是否对外展示。</summary>
    [Required]
    public bool IsEnabled { get; set; } = true;

    [Required]
    public string TitleZhHans { get; set; } = string.Empty;

    public string TitleZhHant { get; set; } = string.Empty;

    public string TitleZhHantTw { get; set; } = string.Empty;

    public string TitleJa { get; set; } = string.Empty;

    public string TitleEn { get; set; } = string.Empty;

    [Required]
    public string BodyZhHans { get; set; } = string.Empty;

    public string BodyZhHant { get; set; } = string.Empty;

    public string BodyZhHantTw { get; set; } = string.Empty;

    public string BodyJa { get; set; } = string.Empty;

    public string BodyEn { get; set; } = string.Empty;
}
