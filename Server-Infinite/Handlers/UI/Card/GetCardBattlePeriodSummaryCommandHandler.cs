using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetCardBattlePeriodSummaryCommand(string AccessCode, string ChipId) : IRequest<CardBattlePeriodSummary>;

/// <summary>
/// 按「近一天 / 近七天 / 近三十天」聚合对战记录。
/// 数据来源是 exvs2ob_battle_history，按 PlayedAt（Unix 秒）滚动窗口统计，与赛季无关。
/// </summary>
public class GetCardBattlePeriodSummaryCommandHandler
    : IRequestHandler<GetCardBattlePeriodSummaryCommand, CardBattlePeriodSummary>
{
    private const string ClassMatchModePrefix = "ClassMatch";
    private const string OfflineModePrefix = "Offline";

    private readonly ServerDbContext _context;

    public GetCardBattlePeriodSummaryCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<CardBattlePeriodSummary> Handle(GetCardBattlePeriodSummaryCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefault(x => !x.IsNewCard && x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            return Task.FromResult(new CardBattlePeriodSummary());
        }

        var now = DateTimeOffset.UtcNow;
        var sinceMonth = (ulong) now.AddDays(-30).ToUnixTimeSeconds();
        var sinceWeek = (ulong) now.AddDays(-7).ToUnixTimeSeconds();
        var sinceToday = (ulong) now.AddDays(-1).ToUnixTimeSeconds();

        // SQLite 的 EF 提供程序无法翻译 ulong 比较，这里按 CardId 取出最小投影后在内存里切片。
        // 每张卡只取 3 个字段，量级远小于整行记录，30 天窗口也因此精确。
        var rows = _context.BattleHistoryDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardProfile.Id)
            .Select(x => new BattleHistoryRow
            {
                BattleMode = x.BattleMode,
                IsWin = x.IsWin,
                PlayedAt = x.PlayedAt
            })
            .ToList();

        var histories = rows.Where(row => row.PlayedAt >= sinceMonth).ToList();

        var summary = new CardBattlePeriodSummary
        {
            CardId = cardProfile.Id,
            Overall = BuildWindows(histories, _ => true, sinceToday, sinceWeek, sinceMonth),
            ClassMatch = BuildWindows(
                histories,
                row => row.BattleMode.StartsWith(ClassMatchModePrefix, StringComparison.OrdinalIgnoreCase),
                sinceToday,
                sinceWeek,
                sinceMonth),
            Offline = BuildWindows(
                histories,
                row => row.BattleMode.StartsWith(OfflineModePrefix, StringComparison.OrdinalIgnoreCase),
                sinceToday,
                sinceWeek,
                sinceMonth)
        };

        return Task.FromResult(summary);
    }

    private static BattlePeriodWindows BuildWindows(
        IReadOnlyList<BattleHistoryRow> histories,
        Func<BattleHistoryRow, bool> scopeFilter,
        ulong sinceToday,
        ulong sinceWeek,
        ulong sinceMonth)
    {
        var scoped = histories.Where(scopeFilter).ToList();

        return new BattlePeriodWindows
        {
            Today = BuildRecord(scoped, sinceToday),
            Week = BuildRecord(scoped, sinceWeek),
            Month = BuildRecord(scoped, sinceMonth)
        };
    }

    private static BattleModeRecord BuildRecord(IReadOnlyList<BattleHistoryRow> histories, ulong since)
    {
        uint battleCount = 0;
        uint winCount = 0;

        foreach (var history in histories)
        {
            if (history.PlayedAt < since)
            {
                continue;
            }

            battleCount++;

            if (history.IsWin)
            {
                winCount++;
            }
        }

        return new BattleModeRecord
        {
            BattleCount = battleCount,
            WinCount = winCount,
            LoseCount = battleCount - winCount
        };
    }

    private sealed class BattleHistoryRow
    {
        public string BattleMode { get; init; } = string.Empty;

        public bool IsWin { get; init; }

        public ulong PlayedAt { get; init; }
    }
}
