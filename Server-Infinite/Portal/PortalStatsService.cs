using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle;
using ServerInfinite.Models.Cards.Replay;
using ServerInfinite.Models.Cards.Upload;
using ServerInfinite.Persistence;

namespace ServerInfinite.Portal;

/// <summary>
/// 站点统计类功能（移植自 server-another 的 Python 实现，接口形状按 Snow 的规则）：
/// 机体使用率排行（含 COST 过滤/百分比/名次）、段位排行、店内对战排行、战队积分排行、
/// 录像与截图列表（含删除）。
/// </summary>
public class PortalStatsService
{
    private static readonly Lazy<Dictionary<uint, (string Name, uint Cost)>> SuitCatalog = new(LoadSuitCatalog);

    private readonly ServerDbContext _context;

    public PortalStatsService(ServerDbContext context)
    {
        _context = context;
    }

    // ---------------------------------------------------------------- 机体使用率

    public async Task<UsageRankingResult> UsageRanking(string? costType, string? keyword, int page, int pageSize)
    {
        var rows = await _context.MobileSuitUsageViews.AsNoTracking().ToListAsync();

        var totalBattles = rows.Sum(x => (long) x.AggregatedTotalBattle);

        var items = rows.Select(x =>
        {
            SuitCatalog.Value.TryGetValue(x.MstMobileSuitId, out var meta);
            return new UsageRow(
                x.MstMobileSuitId,
                meta.Item1,
                meta.Item2,
                x.AggregatedTotalBattle,
                x.AggregatedTotalWin,
                Rate(x.AggregatedTotalBattle, totalBattles),
                Rate(x.AggregatedTotalWin, x.AggregatedTotalBattle),
                0);
        }).ToList();

        // COST 过滤：支持 "1500"、"all"、空
        if (!string.IsNullOrWhiteSpace(costType) && costType != "0" && costType != "all")
        {
            if (uint.TryParse(costType, out var cost)) items = items.Where(x => x.Cost == cost).ToList();
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            items = items.Where(x => x.Name.Contains(key, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        // 过滤后重算百分比
        var filteredTotal = items.Sum(x => (long) x.Battles);
        items = items
            .OrderByDescending(x => x.Battles)
            .Select((x, i) => x with { Rank = i + 1, UsageRate = Rate(x.Battles, filteredTotal) })
            .ToList();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return new UsageRankingResult(
            items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            items.Count,
            totalBattles,
            page,
            pageSize);
    }

    // ---------------------------------------------------------------- 段位排行

    public async Task<RankingResult<ClassRankRow>> ClassRanking(bool team, int page, int pageSize)
    {
        var query = team
            ? _context.Set<TeamClassMatchRecord>().AsNoTracking().Select(x => new RawClass(x.CardId, x.ClassId, x.Grade, x.Rate))
            : _context.Set<SoloClassMatchRecord>().AsNoTracking().Select(x => new RawClass(x.CardId, x.ClassId, x.Grade, x.Rate));

        var raws = await query.ToListAsync();
        var cardIds = raws.Select(x => x.CardId).ToList();

        var names = await _context.CardProfiles.AsNoTracking()
            .Where(x => cardIds.Contains(x.Id))
            .Select(x => new { x.Id, x.UserName })
            .ToListAsync();

        var nameById = names.ToDictionary(x => x.Id, x => x.UserName);

        var items = raws
            .OrderByDescending(x => x.Rate)
            .Select((x, i) =>
            {
                var tier = Math.Clamp((int) x.ClassId, 1, 4);
                if (team && tier < 2) tier = 2;

                var grade = Math.Clamp(x.Grade, 1, 11);
                if (tier < 4 && grade > 10) grade = 10;

                return new ClassRankRow(
                    x.CardId,
                    nameById.GetValueOrDefault(x.CardId, "未知"),
                    tier,
                    grade,
                    Math.Round(x.Rate, 2),
                    i + 1);
            })
            .ToList();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return new RankingResult<ClassRankRow>(items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            items.Count, page, pageSize);
    }

    // ---------------------------------------------------------------- 店内对战排行

    public async Task<RankingResult<ShopRankRow>> ShopRanking(int page, int pageSize)
    {
        var rows = await WinLossRecordsView().ToListAsync();

        var items = rows
            .Where(x => x.Wins + x.Loses > 0)
            .OrderByDescending(x => x.Wins)
            .ThenByDescending(x => Rate(x.Wins, x.Wins + x.Loses))
            .Select((x, i) => new ShopRankRow(
                x.CardId,
                x.Name,
                x.Wins,
                x.Loses,
                Rate(x.Wins, x.Wins + x.Loses),
                i + 1))
            .ToList();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return new RankingResult<ShopRankRow>(items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            items.Count, page, pageSize);
    }

    private IQueryable<ShopRaw> WinLossRecordsView()
    {
        var cards = _context.CardProfiles.AsNoTracking();

        return _context.Set<WinLossRecord>().AsNoTracking()
            .Where(x => x.ShuffleWin + x.ShuffleLose + x.TeamWin + x.TeamLose > 0)
            .Join(cards, r => r.CardId, c => c.Id, (r, c) => new ShopRaw(
                r.CardId,
                c.UserName,
                r.ShuffleWin + r.TeamWin,
                r.ShuffleLose + r.TeamLose));
    }

    // ---------------------------------------------------------------- 战队积分排行

    public async Task<RankingResult<GroupRankRow>> GroupRanking(int page, int pageSize)
    {
        var groups = await _context.PortalGroupDbSet.AsNoTracking().ToListAsync();
        var members = await _context.PortalGroupMemberDbSet.AsNoTracking().ToListAsync();
        var wins = await _context.Set<WinLossRecord>().AsNoTracking()
            .Select(x => new { x.CardId, x.TotalWin, x.TotalLose })
            .ToListAsync();

        var winByCard = wins.ToDictionary(x => x.CardId, x => (x.TotalWin, x.TotalLose));

        var items = groups.Select(g =>
            {
                var memberIds = members.Where(m => m.GroupId == g.Id).Select(m => m.CardId).ToList();
                var win = memberIds.Sum(id => (long) (winByCard.GetValueOrDefault(id).TotalWin));
                var lose = memberIds.Sum(id => (long) (winByCard.GetValueOrDefault(id).TotalLose));

                return new GroupRankRow(g.Id, g.GroupName, memberIds.Count, win, lose, Rate(win, win + lose));
            })
            .OrderByDescending(x => x.Wins)
            .Select((x, i) => x with { Rank = i + 1 })
            .ToList();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return new RankingResult<GroupRankRow>(items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            items.Count, page, pageSize);
    }

    // ---------------------------------------------------------------- 录像 / 截图

    public async Task<List<ReplayRow>> ReplayList(int cardId)
    {
        // SQLite 不支持对 ulong 列做 ORDER BY，排序放到内存里做。
        var own = await _context.Set<UploadReplay>().AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new ReplayRow(x.ReplayId, x.Filename, x.ReplaySize, x.PlayedAt, x.StageId, false))
            .ToListAsync();

        var shared = await _context.Set<SharedUploadReplay>().AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new ReplayRow(x.ReplayId, x.Filename, x.ReplaySize, x.PlayedAt, x.StageId, true))
            .ToListAsync();

        return own.Concat(shared).OrderByDescending(x => x.PlayedAt).ToList();
    }

    public async Task<(bool Ok, string Message)> DeleteReplay(int cardId, int replayId, bool shared)
    {
        if (shared)
        {
            var sharedRow = await _context.Set<SharedUploadReplay>().FirstOrDefaultAsync(x => x.ReplayId == replayId && x.CardId == cardId);
            if (sharedRow is null) return (false, "录像不存在。");

            _context.Set<SharedUploadReplay>().Remove(sharedRow);
        }
        else
        {
            var row = await _context.Set<UploadReplay>().FirstOrDefaultAsync(x => x.ReplayId == replayId && x.CardId == cardId);
            if (row is null) return (false, "录像不存在。");

            _context.Set<UploadReplay>().Remove(row);
        }

        await _context.SaveChangesAsync();
        return (true, "已删除。");
    }

    public async Task<List<CaptureRow>> CaptureList(int cardId)
    {
        return await _context.Set<UploadImage>().AsNoTracking()
            .Where(x => x.CardId == cardId)
            .OrderByDescending(x => x.ImageId)
            .Select(x => new CaptureRow(x.ImageId, x.Filename, x.CreateTime))
            .ToListAsync();
    }

    public async Task<(bool Ok, string Message)> DeleteCapture(int cardId, int imageId)
    {
        var row = await _context.Set<UploadImage>().FirstOrDefaultAsync(x => x.ImageId == imageId && x.CardId == cardId);
        if (row is null) return (false, "截图不存在。");

        _context.Set<UploadImage>().Remove(row);
        await _context.SaveChangesAsync();
        return (true, "已删除。");
    }

    // ---------------------------------------------------------------- 工具

    private static double Rate(long part, long total) => total <= 0 ? 0 : Math.Round(part * 100.0 / total, 2);

    private static Dictionary<uint, (string Name, uint Cost)> LoadSuitCatalog()
    {
        var result = new Dictionary<uint, (string, uint)>();

        try
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "wwwroot", "data", "MobileSuits.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "data", "MobileSuits.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "..", "WebUIInfinite", "Client", "wwwroot", "data", "MobileSuits.json")
            };

            var path = candidates.FirstOrDefault(File.Exists);
            if (path is null) return result;

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (!item.TryGetProperty("Id", out var idElement)) continue;

                var id = idElement.GetUInt32();
                var name = item.TryGetProperty("ValueCN", out var cn) ? cn.GetString() : null;
                if (string.IsNullOrWhiteSpace(name) && item.TryGetProperty("Value", out var value)) name = value.GetString();

                var cost = item.TryGetProperty("Cost", out var costElement) ? costElement.GetUInt32() : 0u;
                result[id] = (name ?? "未知", cost);
            }
        }
        catch
        {
            // 素材目录缺失时不影响主体功能，名称回落到"未知"
        }

        return result;
    }
}

// ---------------------------------------------------------------- 行模型 / 结果

public record UsageRow(uint MstMobileSuitId, string Name, uint Cost, uint Battles, uint Wins, double UsageRate, double WinRate, int Rank);

public record UsageRankingResult(List<UsageRow> Items, int Total, long TotalBattles, int Page, int PageSize);

public record ClassRankRow(int CardId, string Name, int ClassId, int Grade, double Rate, int Rank);

public record ShopRankRow(int CardId, string Name, long Wins, long Loses, double WinRate, int Rank);

public record GroupRankRow(int GroupId, string Name, int MemberCount, long Wins, long Loses, double WinRate)
{
    public int Rank { get; init; }
}

public record RankingResult<T>(List<T> Items, int Total, int Page, int PageSize);

public record ReplayRow(int ReplayId, string Filename, uint Size, ulong PlayedAt, uint StageId, bool Shared);

public record CaptureRow(int ImageId, string Filename, DateTime CreatedAt);

internal readonly record struct RawClass(int CardId, uint ClassId, int Grade, float Rate);

internal readonly record struct ShopRaw(int CardId, string Name, long Wins, long Loses);
