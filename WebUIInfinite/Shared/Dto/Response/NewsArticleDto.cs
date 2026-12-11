namespace WebUIInfinite.Shared.Dto.Response;

/// <summary>
/// 站点新闻 / 公告。五种语言的内容一起下发，由前端按当前语言挑选。
/// </summary>
public class NewsArticleDto
{
    public int Id { get; set; } = 0;

    /// <summary>分类：update / event / notice / other。</summary>
    public string Category { get; set; } = "notice";

    /// <summary>发布时间（Unix 秒）。</summary>
    public ulong PublishedAt { get; set; } = 0;

    public string TitleZhHans { get; set; } = string.Empty;

    public string TitleZhHant { get; set; } = string.Empty;

    public string TitleZhHantTw { get; set; } = string.Empty;

    public string TitleJa { get; set; } = string.Empty;

    public string TitleEn { get; set; } = string.Empty;

    public string BodyZhHans { get; set; } = string.Empty;

    public string BodyZhHant { get; set; } = string.Empty;

    public string BodyZhHantTw { get; set; } = string.Empty;

    public string BodyJa { get; set; } = string.Empty;

    public string BodyEn { get; set; } = string.Empty;

    /// <summary>按当前界面语言挑标题，缺失时回落到中文。</summary>
    public string TitleFor(string culture)
    {
        var value = culture switch
        {
            "ja" => TitleJa,
            "en-US" => TitleEn,
            "zh-Hant" => TitleZhHant,
            "zh-Hant-TW" => TitleZhHantTw,
            "zh-Hans" => TitleZhHans,
            _ => TitleEn
        };

        return string.IsNullOrWhiteSpace(value) ? TitleZhHans : value;
    }

    /// <summary>按当前界面语言挑正文，缺失时回落到中文。</summary>
    public string BodyFor(string culture)
    {
        var value = culture switch
        {
            "ja" => BodyJa,
            "en-US" => BodyEn,
            "zh-Hant" => BodyZhHant,
            "zh-Hant-TW" => BodyZhHantTw,
            "zh-Hans" => BodyZhHans,
            _ => BodyEn
        };

        return string.IsNullOrWhiteSpace(value) ? BodyZhHans : value;
    }
}
