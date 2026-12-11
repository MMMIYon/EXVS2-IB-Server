using ServerInfinite.Mapper.Card.Battle;
using WebUIInfinite.Shared.Dto.Enum;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Context.Tracker;

public class PilotTrackerContextGenerator
{
    private readonly ServerDbContext _context;

    public PilotTrackerContextGenerator(ServerDbContext context)
    {
        _context = context;
    }
    
    public PilotTrackerContext Generate(CardProfile cardProfile)
    {
        var playerBattleStatistic = _context.PlayerBattleStatisticDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id);
        
        var winLossRecord = _context.WinLossRecordDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id);
        
        var playerLevel = _context.PlayerLevelDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id);
        
        var soloClassMatchRecord = _context.SoloClassMatchRecordDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id);
        
        var teamClassMatchRecord = _context.TeamClassMatchRecordDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id);
        
        var pilotTrackerContext = playerBattleStatistic?.ToPilotTrackerContext() ?? new PilotTrackerContext();

        pilotTrackerContext.TotalBattleCount = (uint)Math.Min((ulong)(winLossRecord?.TotalWin ?? 0) + (winLossRecord?.TotalLose ?? 0), uint.MaxValue);
        pilotTrackerContext.TotalWinCount = winLossRecord?.TotalWin ?? 0;
        pilotTrackerContext.PlayerLevel = playerLevel?.PlayerLevelId ?? 0;
        pilotTrackerContext.SoloClassRate = soloClassMatchRecord?.Rate ?? 0;
        pilotTrackerContext.TeamClassRate = teamClassMatchRecord?.Rate ?? 0;

        pilotTrackerContext.LicenseScore = _context.LicenseScoreRecordDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id)?.LicenseScore ?? 0;

        // Daily means the server's local calendar day; both solo and team class matches count.
        // SQLite 的 EF 提供程序无法翻译 ulong 比较：只取最小投影，日期聚合放到内存里做，
        // 顺便复用同一批数据算出游玩天数，避免为了一个标签再查一次全表。
        var histories = _context.BattleHistoryDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardProfile.Id)
            .Select(x => new { x.PlayedAt, x.IsWin, x.BattleMode, x.BattleSelf.MobileSuitId })
            .ToList();

        var dayStart = new DateTimeOffset(DateTime.Today).ToUnixTimeSeconds();
        var dayEnd = new DateTimeOffset(DateTime.Today.AddDays(1)).ToUnixTimeSeconds();

        var today = histories
            .Where(x => (long) x.PlayedAt >= dayStart && (long) x.PlayedAt < dayEnd
                && (x.BattleMode == BattleModeConstant.ClassMatchSolo || x.BattleMode == BattleModeConstant.ClassMatchTeam))
            .ToList();

        pilotTrackerContext.ClassMatchDailyBattleCount = (uint) today.Count;
        pilotTrackerContext.ClassMatchDailyWinCount = (uint) today.Count(x => x.IsWin);
        pilotTrackerContext.ClassMatchDailyWinRate = today.Count == 0 ? 0f : 100f * today.Count(x => x.IsWin) / today.Count;
        pilotTrackerContext.MobileSuitDailyWinRates = today.GroupBy(x => x.MobileSuitId)
            .ToDictionary(x => x.Key, x => 100f * x.Count(b => b.IsWin) / x.Count());
        pilotTrackerContext.MobileSuitDailyBattleCounts = today.GroupBy(x => x.MobileSuitId)
            .ToDictionary(x => x.Key, x => (uint) x.Count());
        pilotTrackerContext.TotalPlayDays = (uint) histories
            .Select(x => DateTimeOffset.FromUnixTimeSeconds((long) x.PlayedAt).ToLocalTime().Date)
            .Distinct()
            .Count();
        // Do not substitute current-version battles for OB battles or PvP-only days for all play days.
        return pilotTrackerContext;
    }
}