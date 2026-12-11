using ServerInfinite.Models.News;

namespace ServerInfinite.Persistence;

/// <summary>
/// 首次启动时写入初始新闻，避免空表导致首页新闻区没有内容。
/// 之后的内容可以直接在 exvs2ob_news_article 表里维护。
/// </summary>
public static class NewsSeed
{
    public static void Apply(ServerDbContext context, ILogger logger)
    {
        if (context.NewsArticleDbSet.Any())
        {
            return;
        }

        var now = DateTime.UtcNow;

        var articles = new List<NewsArticle>
        {
            new()
            {
                Category = "notice",
                PublishedAt = 1796860800,
                IsEnabled = true,
                TitleZhHans = "关于本项目的免费声明",
                TitleZhHant = "關於本專案的免費聲明",
                TitleZhHantTw = "關於本專案的免費聲明",
                TitleJa = "本プロジェクトの無償提供について",
                TitleEn = "About this project",
                BodyZhHans = "本项目为开放源代码项目，永久免费提供。\n任何以本项目名义收费、代充、售卖整合包的行为均属非官方行为，请勿付费，并请通过项目主页的渠道进行举报。",
                BodyZhHant = "本專案為開放原始碼專案，永久免費提供。\n任何以本專案名義收費、代充、販售整合包的行為均屬非官方行為，請勿付費，並請透過專案主頁的管道進行檢舉。",
                BodyZhHantTw = "本專案為開放原始碼專案，永久免費提供。\n任何以本專案名義收費、代充、販售整合包的行為均屬非官方行為，請勿付費，並請透過專案主頁的管道進行檢舉。",
                BodyJa = "本プロジェクトはオープンソースで、永久に無償で提供されます。\n本プロジェクトの名義で料金を請求する行為はすべて非公式です。支払わないでください。",
                BodyEn = "This project is open source and permanently free.\nAny paid resale, top-up service or bundled package claiming to be ours is unofficial. Please do not pay and report it via the project page.",
                CreateTime = now,
                UpdateTime = now
            },
            new()
            {
                Category = "update",
                PublishedAt = 1796774400,
                IsEnabled = true,
                TitleZhHans = "战绩页改版与移动端适配",
                TitleZhHant = "戰績頁改版與行動端適配",
                TitleZhHantTw = "戰績頁改版與行動端適配",
                TitleJa = "戦績ページの刷新とモバイル対応",
                TitleEn = "Battle record page redesign",
                BodyZhHans = "战绩页现在分为「战绩 / 排位对战战绩 / 店内对战战绩 / 机体别战绩」四个入口。\n新增当日、7日、30日的滚动窗口统计，以及 COST、觉醒、单双人三张分布图；机体别战绩可以点进单台机体查看详情。\n同时修复了窄屏下的排版溢出问题。",
                BodyZhHant = "戰績頁現在分為「戰績 / 排位對戰戰績 / 店內對戰戰績 / 機體別戰績」四個入口。\n新增當日、7 日、30 日的滾動視窗統計，以及 COST、覺醒、單雙人三張分布圖；機體別戰績可以點進單台機體查看詳情。\n同時修正了窄螢幕下的排版溢出問題。",
                BodyZhHantTw = "戰績頁現在分為「戰績 / 排位對戰戰績 / 店內對戰戰績 / 機體別戰績」四個入口。\n新增當日、7 日、30 日的滾動視窗統計，以及 COST、覺醒、單雙人三張分布圖；機體別戰績可以點進單台機體查看詳情。\n同時修正了窄螢幕下的排版溢出問題。",
                BodyJa = "戦績ページを「戦績 / クラスマッチ / 店内対戦 / 機体別」の4つに分けました。\n当日・7日・30日の集計と、コスト・覚醒・ソロ/チームの3つのグラフを追加し、機体別からは各機体の詳細へ移動できます。\n狭い画面でのレイアウト崩れも修正しました。",
                BodyEn = "The battle record page is now split into four entries: overall, class match, offline and per mobile suit.\nNew rolling windows (today / 7 days / 30 days) and three charts (cost, burst, solo-team) were added, and each mobile suit can be opened for details.\nLayout overflow on narrow screens has also been fixed.",
                CreateTime = now,
                UpdateTime = now
            },
            new()
            {
                Category = "event",
                PublishedAt = 1796688000,
                IsEnabled = true,
                TitleZhHans = "示例活动公告",
                TitleZhHant = "範例活動公告",
                TitleZhHantTw = "範例活動公告",
                TitleJa = "イベント告知のサンプル",
                TitleEn = "Sample event announcement",
                BodyZhHans = "这是一条示例活动公告，用于验证新闻列表的分类筛选与详情页。\n可以直接在数据库中维护 exvs2ob_news_article 表。",
                BodyZhHant = "這是一條範例活動公告，用於驗證新聞列表的分類篩選與詳情頁。\n可以直接在資料庫中維護 exvs2ob_news_article 表。",
                BodyZhHantTw = "這是一條範例活動公告，用於驗證新聞列表的分類篩選與詳情頁。\n可以直接在資料庫中維護 exvs2ob_news_article 表。",
                BodyJa = "これはサンプルのイベント告知です。一覧の絞り込みと詳細ページの確認用に追加しました。\n内容はデータベースの exvs2ob_news_article テーブルで管理できます。",
                BodyEn = "This is a sample event announcement, used to verify the category filter and the detail page.\nArticles are maintained in the exvs2ob_news_article table.",
                CreateTime = now,
                UpdateTime = now
            }
        };

        context.NewsArticleDbSet.AddRange(articles);
        context.SaveChanges();

        logger.LogInformation("Seeded {Count} news articles", articles.Count);
    }
}
