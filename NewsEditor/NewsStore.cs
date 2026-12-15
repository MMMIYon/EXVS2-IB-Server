using System.Globalization;
using Microsoft.Data.Sqlite;

namespace NewsEditor;

/// <summary>
/// 一条新闻。字段与 exvs2ob_news_article 表一一对应。
/// </summary>
internal sealed class NewsRow
{
    public int Id { get; set; }

    public string Category { get; set; } = "notice";

    public ulong PublishedAt { get; set; }

    public bool IsEnabled { get; set; } = true;

    public string TitleZhHans { get; set; } = "";
    public string TitleZhHant { get; set; } = "";
    public string TitleZhHantTw { get; set; } = "";
    public string TitleJa { get; set; } = "";
    public string TitleEn { get; set; } = "";

    public string BodyZhHans { get; set; } = "";
    public string BodyZhHant { get; set; } = "";
    public string BodyZhHantTw { get; set; } = "";
    public string BodyJa { get; set; } = "";
    public string BodyEn { get; set; } = "";
}

/// <summary>
/// 直接读写 ServerInfinite.db 的 exvs2ob_news_article 表。
/// </summary>
internal static class NewsStore
{
    public const string TableName = "exvs2ob_news_article";

    private const string SelectColumns =
        "Id, Category, PublishedAt, IsEnabled, " +
        "TitleZhHans, TitleZhHant, TitleZhHantTw, TitleJa, TitleEn, " +
        "BodyZhHans, BodyZhHant, BodyZhHantTw, BodyJa, BodyEn";

    private const string InsertSql =
        "INSERT INTO exvs2ob_news_article " +
        "(Category, PublishedAt, IsEnabled, " +
        " TitleZhHans, TitleZhHant, TitleZhHantTw, TitleJa, TitleEn, " +
        " BodyZhHans, BodyZhHant, BodyZhHantTw, BodyJa, BodyEn, CreateTime, UpdateTime) " +
        "VALUES " +
        "($category, $publishedAt, $enabled, " +
        " $tHans, $tHant, $tHantTw, $tJa, $tEn, " +
        " $bHans, $bHant, $bHantTw, $bJa, $bEn, $createTime, $updateTime) " +
        "RETURNING Id;";

    private const string UpdateSql =
        "UPDATE exvs2ob_news_article SET " +
        "Category = $category, PublishedAt = $publishedAt, IsEnabled = $enabled, " +
        "TitleZhHans = $tHans, TitleZhHant = $tHant, TitleZhHantTw = $tHantTw, TitleJa = $tJa, TitleEn = $tEn, " +
        "BodyZhHans = $bHans, BodyZhHant = $bHant, BodyZhHantTw = $bHantTw, BodyJa = $bJa, BodyEn = $bEn, " +
        "UpdateTime = $updateTime " +
        "WHERE Id = $id;";

    /// <summary>exe 同级目录 → 当前工作目录，都找不到时返回 null。</summary>
    public static string? FindDatabase()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "ServerInfinite.db"),
            Path.Combine(Environment.CurrentDirectory, "ServerInfinite.db")
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    public static string ResolveDatabasePath()
    {
        return FindDatabase() ?? throw new InvalidOperationException("没有找到 ServerInfinite.db");
    }

    private static SqliteConnection Open(string databasePath, bool createIfMissing = false)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = createIfMissing ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite,
            Pooling = false
        };

        var connection = new SqliteConnection(builder.ConnectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA busy_timeout = 5000;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    public static bool TableExists(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            return false;
        }

        using var connection = Open(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", TableName);

        return Convert.ToInt64(command.ExecuteScalar()) > 0;
    }


    /// <summary>表不存在时按 EF 迁移的结构建表（含索引）。</summary>
    public static void CreateTable(string databasePath)
    {
        using var connection = Open(databasePath, createIfMissing: true);
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS exvs2ob_news_article (
                Id INTEGER NOT NULL CONSTRAINT PK_exvs2ob_news_article PRIMARY KEY AUTOINCREMENT,
                Category TEXT NOT NULL,
                PublishedAt INTEGER NOT NULL,
                IsEnabled INTEGER NOT NULL,
                TitleZhHans TEXT NOT NULL,
                TitleZhHant TEXT NOT NULL,
                TitleZhHantTw TEXT NOT NULL,
                TitleJa TEXT NOT NULL,
                TitleEn TEXT NOT NULL,
                BodyZhHans TEXT NOT NULL,
                BodyZhHant TEXT NOT NULL,
                BodyZhHantTw TEXT NOT NULL,
                BodyJa TEXT NOT NULL,
                BodyEn TEXT NOT NULL,
                CreateTime TEXT NOT NULL,
                UpdateTime TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_exvs2ob_news_article_Category_PublishedAt
                ON exvs2ob_news_article (Category, PublishedAt);
            CREATE INDEX IF NOT EXISTS IX_exvs2ob_news_article_Id
                ON exvs2ob_news_article (Id);
            CREATE INDEX IF NOT EXISTS IX_exvs2ob_news_article_PublishedAt
                ON exvs2ob_news_article (PublishedAt);
            """;
        command.ExecuteNonQuery();
    }

    public static List<NewsRow> List(string databasePath)
    {
        using var connection = Open(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {SelectColumns} FROM {TableName} ORDER BY PublishedAt DESC, Id DESC;";

        var rows = new List<NewsRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(ReadRow(reader));
        }

        return rows;
    }

    public static NewsRow? Get(string databasePath, int id)
    {
        using var connection = Open(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {SelectColumns} FROM {TableName} WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadRow(reader) : null;
    }

    public static int Insert(string databasePath, NewsRow row)
    {
        using var connection = Open(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = InsertSql;
        FillParameters(command, row);
        command.Parameters.AddWithValue("$createTime", Stamp());
        command.Parameters.AddWithValue("$updateTime", Stamp());

        return Convert.ToInt32(command.ExecuteScalar());
    }

    public static void Update(string databasePath, NewsRow row)
    {
        using var connection = Open(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = UpdateSql;
        FillParameters(command, row);
        command.Parameters.AddWithValue("$updateTime", Stamp());
        command.Parameters.AddWithValue("$id", row.Id);
        command.ExecuteNonQuery();
    }

    public static void Delete(string databasePath, int id)
    {
        using var connection = Open(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"DELETE FROM {TableName} WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public static string Stamp()
    {
        return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture);
    }

    public static string FormatTime(ulong publishedAt)
    {
        if (publishedAt == 0)
        {
            return "";
        }

        return DateTimeOffset.FromUnixTimeSeconds((long) publishedAt).ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private static void FillParameters(SqliteCommand command, NewsRow row)
    {
        command.Parameters.AddWithValue("$category", row.Category);
        command.Parameters.AddWithValue("$publishedAt", (long) row.PublishedAt);
        command.Parameters.AddWithValue("$enabled", row.IsEnabled ? 1 : 0);
        command.Parameters.AddWithValue("$tHans", row.TitleZhHans);
        command.Parameters.AddWithValue("$tHant", row.TitleZhHant);
        command.Parameters.AddWithValue("$tHantTw", row.TitleZhHantTw);
        command.Parameters.AddWithValue("$tJa", row.TitleJa);
        command.Parameters.AddWithValue("$tEn", row.TitleEn);
        command.Parameters.AddWithValue("$bHans", row.BodyZhHans);
        command.Parameters.AddWithValue("$bHant", row.BodyZhHant);
        command.Parameters.AddWithValue("$bHantTw", row.BodyZhHantTw);
        command.Parameters.AddWithValue("$bJa", row.BodyJa);
        command.Parameters.AddWithValue("$bEn", row.BodyEn);
    }

    private static NewsRow ReadRow(SqliteDataReader reader)
    {
        return new NewsRow
        {
            Id = reader.GetInt32(0),
            Category = reader.GetString(1),
            PublishedAt = (ulong) reader.GetInt64(2),
            IsEnabled = reader.GetInt64(3) != 0,
            TitleZhHans = reader.IsDBNull(4) ? "" : reader.GetString(4),
            TitleZhHant = reader.IsDBNull(5) ? "" : reader.GetString(5),
            TitleZhHantTw = reader.IsDBNull(6) ? "" : reader.GetString(6),
            TitleJa = reader.IsDBNull(7) ? "" : reader.GetString(7),
            TitleEn = reader.IsDBNull(8) ? "" : reader.GetString(8),
            BodyZhHans = reader.IsDBNull(9) ? "" : reader.GetString(9),
            BodyZhHant = reader.IsDBNull(10) ? "" : reader.GetString(10),
            BodyZhHantTw = reader.IsDBNull(11) ? "" : reader.GetString(11),
            BodyJa = reader.IsDBNull(12) ? "" : reader.GetString(12),
            BodyEn = reader.IsDBNull(13) ? "" : reader.GetString(13)
        };
    }
}
