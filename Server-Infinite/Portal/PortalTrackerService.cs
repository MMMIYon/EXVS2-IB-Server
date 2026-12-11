using Microsoft.EntityFrameworkCore;
using ServerInfinite.Commands.LoadCard.MobileUser;
using ServerInfinite.Context.Tracker;
using ServerInfinite.Processor.Tracker;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Common;

namespace ServerInfinite.Portal;

/// <summary>
/// 贴纸标签（tracker）的预览数据。网站要显示与游戏内完全一致的标签数值，
/// 所以这里直接复用 LoadCard 的 <see cref="PilotTrackerContextGenerator"/> 与
/// <see cref="StickerTrackerFactory"/>，不另写一套口径。
/// </summary>
public class PortalTrackerService
{
    private readonly ServerDbContext _context;
    private readonly ITrackerCatalog _catalog;

    public PortalTrackerService(ServerDbContext context, ITrackerCatalog catalog)
    {
        _context = context;
        _catalog = catalog;
    }

    /// <param name="mobileSuitId">机体维度的标签（12 到 19、25）用哪台机体的数据；0 表示没有指定。</param>
    public async Task<TrackerView?> Build(int cardId, uint mobileSuitId)
    {
        var card = await _context.CardProfiles.AsNoTracking()
            .Include(x => x.PlayerLevel)
            .Include(x => x.SoloClassMatchRecord)
            .Include(x => x.TeamClassMatchRecord)
            .FirstOrDefaultAsync(x => x.Id == cardId);

        if (card is null) return null;

        var pilot = new PilotTrackerContextGenerator(_context).Generate(card);

        var stats = await _context.MobileSuitPvPStatisticDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToListAsync();

        var usages = await _context.MobileSuitUsageDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToListAsync();

        var statById = stats.GroupBy(x => x.MstMobileSuitId).ToDictionary(g => g.Key, g => g.First());
        var usageById = usages.GroupBy(x => x.MstMobileSuitId).ToDictionary(g => g.Key, g => g.First().MsUsedNum);

        var factory = new StickerTrackerFactory(_catalog, pilot, new TitleTrackerResolver(_context, card),
            statById, usageById);

        var definitions = _catalog.Load();

        var trackers = definitions.Values
            .OrderBy(x => x.Id)
            .Select(definition => factory.Create(definition.Id, mobileSuitId) is { } proto
                ? ToValue(definition, proto)
                : null)
            .Where(x => x is not null)
            .Select(x => x!)
            .ToList();

        var suits = PortalCatalogService.Catalog("mobileSuits")
            .GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => g.First());

        var usageTotal = usages.Sum(x => (long) x.MsUsedNum);

        var rows = statById.Keys.Union(usageById.Keys)
            .Select(id =>
            {
                statById.TryGetValue(id, out var stat);
                suits.TryGetValue(id, out var suit);

                var battles = stat?.TotalBattleCount ?? 0;
                var wins = stat?.TotalWinCount ?? 0;

                return new TrackerMobileSuitView(
                    id,
                    suit?.Name ?? $"机体 #{id}",
                    suit?.Cost ?? 0,
                    usageById.GetValueOrDefault(id),
                    battles,
                    wins,
                    Rate(wins, battles),
                    stat?.TotalGivenDamage ?? 0,
                    stat?.TotalEnemyDefeatedCount ?? 0,
                    stat?.TotalClassMatchTenConsecutiveWinCount ?? 0,
                    stat?.TotalNoDamageBattleCount ?? 0,
                    stat?.TotalExBurstDamage ?? 0,
                    pilot.MobileSuitDailyBattleCounts.GetValueOrDefault(id),
                    pilot.MobileSuitDailyWinRates.GetValueOrDefault(id));
            })
            .OrderByDescending(x => x.TotalBattleCount)
            .ThenByDescending(x => x.MsUsedNum)
            .ThenBy(x => x.MstMobileSuitId)
            .ToList();

        for (var i = 0; i < rows.Count; i++)
        {
            var rank = 1 + rows.Count(x => x.TotalBattleCount > rows[i].TotalBattleCount);
            rows[i] = rows[i] with { MsUsedRank = rank, MsUsedRate = Rate(rows[i].MsUsedNum, usageTotal) };
        }

        var solo = card.SoloClassMatchRecord;
        var team = card.TeamClassMatchRecord;

        return new TrackerView(
            card.Id,
            card.UserName,
            card.PlayerLevel?.PlayerLevelId ?? 0,
            card.PlayerLevel?.BadgeId ?? 0,
            pilot.TotalBattleCount,
            pilot.TotalWinCount,
            Rate(pilot.TotalWinCount, pilot.TotalBattleCount),
            pilot.TotalGivenDamage,
            pilot.TotalEnemyDefeatedCount,
            pilot.TotalClassMatchTenConsecutiveWinCount,
            pilot.TotalNoDamageBattleCount,
            pilot.TotalExBurstDamage,
            pilot.ObBattleCount,
            pilot.TotalPlayDays,
            solo?.ClassId ?? 0,
            solo?.Grade ?? 0,
            Math.Round(solo?.Rate ?? 0f, 2),
            team?.ClassId ?? 0,
            team?.Grade ?? 0,
            Math.Round(team?.Rate ?? 0f, 2),
            Math.Round(pilot.ClassMatchDailyWinRate, 2),
            pilot.ClassMatchDailyBattleCount,
            pilot.ClassMatchDailyWinCount,
            mobileSuitId,
            rows,
            trackers);
    }

    private static TrackerValueView ToValue(TrackerType definition, nue.protocol.exvs.Response.LoadCard.MobileUserGroup.PlayerSticker.Tracker proto)
    {
        double? value;

        if (definition.Type is TrackerProtocolTypes.Empty or TrackerProtocolTypes.Title)
        {
            // 空槽与称号标签没有数值，只有文案
            value = null;
        }
        else if (proto.ShouldSerializeFloatTrackerValue())
        {
            value = proto.FloatTrackerValue;
        }
        else
        {
            value = proto.IntgerTrackerValue;
        }

        return new TrackerValueView(
            definition.Id,
            definition.Type,
            string.IsNullOrWhiteSpace(definition.ValueCN) ? definition.Value : definition.ValueCN!,
            value,
            proto.ShouldSerializeFloatTrackerValue(),
            proto.Rarity,
            proto.TextId,
            proto.CustomText ?? string.Empty);
    }

    private static double Rate(long part, long total) => total <= 0 ? 0 : Math.Round(part * 100.0 / total, 2);
}

// ---------------------------------------------------------------- 视图模型

/// <summary>标签数值；Value 为 null 表示这类标签没有数值（空槽 / 称号）。</summary>
public record TrackerValueView(
    uint Id,
    uint Type,
    string Name,
    double? Value,
    bool IsFloat,
    uint Rarity,
    uint TextId,
    string CustomText);

public record TrackerMobileSuitView(
    uint MstMobileSuitId,
    string Name,
    uint Cost,
    uint MsUsedNum,
    uint TotalBattleCount,
    uint TotalWinCount,
    double TotalWinRate,
    uint TotalGivenDamage,
    uint TotalEnemyDefeatedCount,
    uint TotalClassMatchTenConsecutiveWinCount,
    uint TotalNoDamageBattleCount,
    uint TotalExBurstDamage,
    uint DailyClassBattleCount,
    double DailyClassWinRate)
{
    public int MsUsedRank { get; init; }

    public double MsUsedRate { get; init; }
}

public record TrackerView(
    int CardId,
    string UserName,
    uint PlayerLevelId,
    uint BadgeId,
    uint TotalBattleCount,
    uint TotalWinCount,
    double TotalWinRate,
    uint TotalGivenDamage,
    uint TotalEnemyDefeatedCount,
    uint TotalClassMatchTenConsecutiveWinCount,
    uint TotalNoDamageBattleCount,
    uint TotalExBurstDamage,
    uint ObBattleCount,
    uint TotalPlayDays,
    uint SoloClassId,
    int SoloGrade,
    double SoloClassRate,
    uint TeamClassId,
    int TeamGrade,
    double TeamClassRate,
    double ClassMatchDailyWinRate,
    uint ClassMatchDailyBattleCount,
    uint ClassMatchDailyWinCount,
    uint MobileSuitId,
    List<TrackerMobileSuitView> MobileSuits,
    List<TrackerValueView> Trackers);
