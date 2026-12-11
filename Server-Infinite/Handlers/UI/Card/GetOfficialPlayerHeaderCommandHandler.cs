using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.MobileSuit;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetOfficialPlayerHeaderCommand(string AccessCode, string ChipId)
    : IRequest<OfficialPlayerHeaderDto>;

/// <summary>
/// 官方战绩页头图数据：玩家名 / 等级 / 徽章 / 总战绩 / 阶级 / 首位偏好机体与姿势 / 机体战绩 / 熟练度。
/// </summary>
public class GetOfficialPlayerHeaderCommandHandler
    : IRequestHandler<GetOfficialPlayerHeaderCommand, OfficialPlayerHeaderDto>
{
    // 元祖 RX-78-2
    private const uint DefaultMobileSuitId = 1;

    private readonly ServerDbContext _context;

    public GetOfficialPlayerHeaderCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<OfficialPlayerHeaderDto> Handle(GetOfficialPlayerHeaderCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefault(x => !x.IsNewCard
                                 && x.AccessCode == request.AccessCode
                                 && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            return Task.FromResult(new OfficialPlayerHeaderDto());
        }

        var cardId = cardProfile.Id;

        var playerLevel = _context.PlayerLevelDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var winLoss = _context.WinLossRecordDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var soloClass = _context.SoloClassMatchRecordDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var teamClass = _context.TeamClassMatchRecordDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var favourite = _context.FavouriteMobileSuitDbSet
            .AsNoTracking()
            // MstMobileSuitId == 0 是网站槽位对齐用的占位记录，不能当成主展示机体。
            .Where(x => x.CardId == cardId && x.MstMobileSuitId != 0)
            .OrderBy(x => x.Id)
            .FirstOrDefault();

        var mobileSuitId = favourite?.MstMobileSuitId ?? DefaultMobileSuitId;

        var sticker = _context.MobileSuitStickerDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId && x.MstMobileSuitId == mobileSuitId);

        var pvpStatistics = _context.MobileSuitPvPStatisticDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId && x.MstMobileSuitId == mobileSuitId)
            .ToList();

        var usages = _context.MobileSuitUsageDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId && x.MstMobileSuitId == mobileSuitId)
            .ToList();

        var totalWin = winLoss?.TotalWin ?? 0;
        var totalLose = winLoss?.TotalLose ?? 0;

        var dto = new OfficialPlayerHeaderDto
        {
            CardId = cardId,
            ChipId = cardProfile.ChipId,
            UserName = cardProfile.UserName,
            PlayerLevelId = playerLevel?.PlayerLevelId ?? 1,
            BadgeId = playerLevel?.BadgeId ?? 0,
            TotalBattle = totalWin + totalLose,
            TotalWin = totalWin,
            SoloClassId = soloClass?.ClassId ?? 0,
            SoloGrade = soloClass?.Grade ?? 10,
            TeamClassId = teamClass?.ClassId ?? 0,
            TeamGrade = teamClass?.Grade ?? 10,
            FavouriteMsId = mobileSuitId,
            PoseId = ResolvePoseId(sticker),
            MsBattle = (uint) pvpStatistics.Sum(x => x.TotalBattleCount),
            MsWin = (uint) pvpStatistics.Sum(x => x.TotalWinCount),
            MasteryPoint = usages.Count == 0 ? 0u : usages.Max(x => x.MsUsedNum)
        };

        return Task.FromResult(dto);
    }

    private static uint ResolvePoseId(MobileSuitSticker? sticker)
    {
        if (sticker is null)
        {
            return 0;
        }

        if (!string.IsNullOrWhiteSpace(sticker.PoseIds))
        {
            var first = sticker.PoseIds
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();

            if (uint.TryParse(first, out var poseId))
            {
                return poseId;
            }
        }

        return sticker.PoseId;
    }
}
