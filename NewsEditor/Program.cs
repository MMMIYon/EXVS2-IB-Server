using System.Globalization;
using Microsoft.Data.Sqlite;

namespace NewsEditor;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // 调试用：不弹窗，把库里的新闻导出成文本，便于验证能否连上数据库。
        if (args.Length > 0 && args[0] == "--dump")
        {
            RunDump();
            return;
        }

        // 调试用：在数据库副本上跑一遍增/改/删，验证写库逻辑。
        if (args.Length > 0 && args[0] == "--selftest")
        {
            RunSelfTest();
            return;
        }

        ApplicationConfiguration();

        try
        {
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            File.WriteAllText(
                Path.Combine(AppContext.BaseDirectory, "newseditor-crash.log"),
                ex.ToString(),
                System.Text.Encoding.UTF8);
            throw;
        }
    }

    private static void ApplicationConfiguration()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
    }

    private static void RunDump()
    {
        var path = NewsStore.ResolveDatabasePath();
        var output = Path.Combine(AppContext.BaseDirectory, "news-dump.txt");

        try
        {
            var rows = NewsStore.List(path);
            using var writer = new StreamWriter(output, false, System.Text.Encoding.UTF8);
            writer.WriteLine($"database: {path}");
            writer.WriteLine($"count: {rows.Count}");

            foreach (var row in rows)
            {
                writer.WriteLine(
                    $"{row.Id}\t{row.Category}\t{NewsStore.FormatTime(row.PublishedAt)}\t{(row.IsEnabled ? "on" : "off")}\t{row.TitleZhHans}");
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(output, $"database: {path}\r\nerror: {ex.Message}", System.Text.Encoding.UTF8);
            Environment.ExitCode = 1;
        }
    }

    private static void RunSelfTest()
    {
        var source = NewsStore.ResolveDatabasePath();
        var temp = Path.Combine(Path.GetTempPath(), $"news-selftest-{Guid.NewGuid():N}.db");
        var output = Path.Combine(AppContext.BaseDirectory, "news-selftest.txt");
        var log = new List<string>();

        try
        {
            File.Copy(source, temp, true);
            log.Add($"copied: {source} -> {temp}");

            var before = NewsStore.List(temp).Count;
            log.Add($"before: {before}");

            var row = new NewsRow
            {
                Category = "notice",
                PublishedAt = (ulong) DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                IsEnabled = true,
                TitleZhHans = "自检标题",
                BodyZhHans = "第一行\n第二行"
            };

            var id = NewsStore.Insert(temp, row);
            log.Add($"insert id: {id}");

            var loaded = NewsStore.Get(temp, id);
            log.Add($"loaded: {loaded?.TitleZhHans} / body lines={loaded?.BodyZhHans.Split('\n').Length}");

            loaded!.TitleEn = "Self test";
            NewsStore.Update(temp, loaded);
            log.Add($"updated title: {NewsStore.Get(temp, id)?.TitleEn}");

            NewsStore.Delete(temp, id);
            log.Add($"after delete count: {NewsStore.List(temp).Count}");

            log.Add("RESULT: OK");
        }
        catch (Exception ex)
        {
            log.Add($"RESULT: FAIL {ex.GetType().Name}: {ex.Message}");
            Environment.ExitCode = 1;
        }
        finally
        {
            // 再验证一次：空库上自动建表
            var fresh = Path.Combine(Path.GetTempPath(), $"news-fresh-{Guid.NewGuid():N}.db");
            try
            {
                log.Add($"fresh table exists before: {NewsStore.TableExists(fresh)}");
                NewsStore.CreateTable(fresh);
                log.Add($"fresh table exists after: {NewsStore.TableExists(fresh)}");

                var freshId = NewsStore.Insert(fresh, new NewsRow
                {
                    Category = "notice",
                    PublishedAt = (ulong) DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    IsEnabled = true,
                    TitleZhHans = "空库建表测试",
                    BodyZhHans = "ok"
                });
                log.Add($"fresh insert id: {freshId}, list count: {NewsStore.List(fresh).Count}");
            }
            catch (Exception ex)
            {
                log.Add($"FRESH FAIL {ex.GetType().Name}: {ex.Message}");
                Environment.ExitCode = 1;
            }
            finally
            {
                if (File.Exists(fresh))
                {
                    File.Delete(fresh);
                }
            }

            File.WriteAllLines(output, log, System.Text.Encoding.UTF8);

            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }
}
