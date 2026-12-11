using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetMobileSuitBattleStatsCommand(string AccessCode, uint MobileSuitId)
    : IRequest<MobileSuitBattleStatsDto>;

/// <summary>
/// 单台机体的战绩统计：累计胜负、近一天/七天/三十天窗口、觉醒分布、单人/队伍分布。
/// 全部按 exvs2ob_battle_history 的实际对战时间聚合，与赛季无关。
/// </summary>
public class GetMobileSuitBattleStatsCommandHandler
    : IRequestHandler<GetMobileSuitBattleStatsCommand, MobileSuitBattleStatsDto>
{
    private readonly ServerDbContext _context;

    public GetMobileSuitBattleStatsCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<MobileSuitBattleStatsDto> Handle(GetMobileSuitBattleStatsCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefault(x => !x.IsNewCard && x.AccessCode == request.AccessCode);

        if (cardProfile is null)
        {
            return Task.FromResult(new MobileSuitBattleStatsDto());
        }

        // SQLite 的 EF 提供程序无法翻译 ulong 比较，先按卡片 + 机体取出最小投影，再在内存里聚合。
        var rows = (from history in _context.BattleHistoryDbSet.AsNoTracking()
                    join self in _context.BattleSelfDbSet.AsNoTracking()
                        on history.Id equals self.BattleHistoryId
                    where history.CardId == cardProfile.Id && self.MobileSuitId == request.MobileSuitId
                    select new BattleRow
                    {
                        PlayedAt = history.PlayedAt,
                        IsWin = history.IsWin,
                        BurstType = history.BurstType,
                        BattleMode = history.BattleMode,
                        TakenDamage = history.TakenDamage,
                        OverheatCount = history.OverheatCount,
                        PerfectWinFlag = history.PerfectWinFlag,
                        DownNum = self.DownNum
                    }).ToList();

        var now = DateTimeOffset.UtcNow;
        var sinceToday = (ulong) now.AddDays(-1).ToUnixTimeSeconds();
        var sinceWeek = (ulong) now.AddDays(-7).ToUnixTimeSeconds();
        var sinceMonth = (ulong) now.AddDays(-30).ToUnixTimeSeconds();

        var suitStatistic = _context.MobileSuitPvPStatisticDbSet.AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardProfile.Id && x.MstMobileSuitId == request.MobileSuitId);

        var usages = _context.MobileSuitUsageDbSet.AsNoTracking()
            .Where(x => x.CardId == cardProfile.Id)
            .Select(x => new { x.MstMobileSuitId, x.MsUsedNum })
            .ToList();

        var usedNum = usages.FirstOrDefault(x => x.MstMobileSuitId == request.MobileSuitId)?.MsUsedNum ?? 0;
        var usedTotal = usages.Sum(x => (long) x.MsUsedNum);

        var dto = new MobileSuitBattleStatsDto
        {
            CardId = cardProfile.Id,
            MstMobileSuitId = request.MobileSuitId,
            BattleCount = (uint) rows.Count,
            WinCount = (uint) rows.Count(row => row.IsWin),
            Windows = new BattlePeriodWindows
            {
                Today = BuildWindow(rows, sinceToday),
                Week = BuildWindow(rows, sinceWeek),
                Month = BuildWindow(rows, sinceMonth)
            },
            MsUsedNum = usedNum,
            MsUsedRank = usedNum == 0 ? 0 : 1 + usages.Count(x => x.MsUsedNum > usedNum),
            MsUsedRate = usedTotal <= 0 ? 0 : Math.Round(usedNum * 100.0 / usedTotal, 2),
            TotalGivenDamage = suitStatistic?.TotalGivenDamage ?? 0,
            TotalEnemyDefeatedCount = suitStatistic?.TotalEnemyDefeatedCount ?? 0,
            TotalClassMatchTenConsecutiveWinCount = suitStatistic?.TotalClassMatchTenConsecutiveWinCount ?? 0,
            TotalNoDamageBattleCount = suitStatistic?.TotalNoDamageBattleCount ?? 0,
            TotalExBurstDamage = suitStatistic?.TotalExBurstDamage ?? 0
        };

        foreach (var row in rows)
        {
            switch (row.BurstType)
            {
                // 0 = Extend, 1 = Fighting, 2 = Shooting（与 BurstType 枚举一致）
                case 0:
                    dto.ExtendBattleCount++;
                    break;
                case 1:
                    dto.FightingBattleCount++;
                    break;
                case 2:
                    dto.ShootingBattleCount++;
                    break;
            }

            dto.TotalTakenDamage += row.TakenDamage;
            dto.TotalOverheatCount += row.OverheatCount;
            dto.TotalDownedCount += row.DownNum;

            // 新记录用客户端自己判定的完胜标记；老记录没有标记，回落到"获胜且未受伤"。
            if (row.PerfectWinFlag || (row.IsWin && row.TakenDamage == 0))
            {
                dto.TotalPerfectWinCount++;
            }

            if (IsTeamMode(row.BattleMode))
            {
                dto.TeamBattleCount++;

                if (row.IsWin)
                {
                    dto.TeamWinCount++;
                }
            }
            else
            {
                dto.SoloBattleCount++;

                if (row.IsWin)
                {
                    dto.SoloWinCount++;
                }
            }
        }

        dto.Modes = rows
            .GroupBy(x => x.BattleMode)
            .OrderByDescending(g => g.Count())
            .Select(g => new MobileSuitModeStats
            {
                BattleMode = g.Key,
                BattleCount = (uint) g.Count(),
                WinCount = (uint) g.Count(x => x.IsWin)
            })
            .ToList();

        return Task.FromResult(dto);
    }

    private static BattleModeRecord BuildWindow(IReadOnlyList<BattleRow> rows, ulong since)
    {
        uint battleCount = 0;
        uint winCount = 0;

        foreach (var row in rows)
        {
            if (row.PlayedAt < since)
            {
                continue;
            }

            battleCount++;

            if (row.IsWin)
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

    private static bool IsTeamMode(string battleMode)
    {
        return battleMode.EndsWith("Team", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class BattleRow
    {
        public ulong PlayedAt { get; init; }

        public bool IsWin { get; init; }

        public uint BurstType { get; init; }

        public string BattleMode { get; init; } = string.Empty;

        public uint TakenDamage { get; init; }

        public uint OverheatCount { get; init; }

        public bool PerfectWinFlag { get; init; }

        public uint DownNum { get; init; }
    }
}
