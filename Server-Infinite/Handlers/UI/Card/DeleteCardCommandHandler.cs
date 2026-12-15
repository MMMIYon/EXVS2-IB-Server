using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.Replay;
using ServerInfinite.Models.Cards.Upload;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record DeleteCardCommand(CardAuthorizationRequest Request) : IRequest<BasicResponse>;

public class DeleteCardCommandHandler(ServerDbContext context) : IRequestHandler<DeleteCardCommand, BasicResponse>
{
    public async Task<BasicResponse> Handle(DeleteCardCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        if (request.CardId <= 0 || string.IsNullOrWhiteSpace(request.ChipId) || string.IsNullOrWhiteSpace(request.AccessCode))
            return new BasicResponse();

        var cardId = request.CardId;
        var card = context.CardProfiles.Where(c => c.Id == cardId && c.ChipId == request.ChipId &&
                                                   c.AccessCode == request.AccessCode);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await card.AnyAsync(cancellationToken))
            return new BasicResponse();

        // Legacy SQLite foreign keys without ON DELETE CASCADE require dependent rows to be deleted first.
        var histories = context.BattleHistoryDbSet.Where(row => row.CardId == cardId);
        var historyIds = histories.Select(row => row.Id);
        await context.BattleActionLogsDbSet.Where(row => historyIds.Contains(row.BattleHistoryId)).ExecuteDeleteAsync(cancellationToken);
        await context.BattleSelfDbSet.Where(row => historyIds.Contains(row.BattleHistoryId)).ExecuteDeleteAsync(cancellationToken);
        await context.BattleAllyDbSet.Where(row => historyIds.Contains(row.BattleHistoryId)).ExecuteDeleteAsync(cancellationToken);
        await context.BattleTargetDbSet.Where(row => historyIds.Contains(row.BattleHistoryId)).ExecuteDeleteAsync(cancellationToken);
        await histories.ExecuteDeleteAsync(cancellationToken);
        await context.PreBattleHistoryDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);

        var teams = context.TagTeamDataDbSet.Where(row => row.CardId == cardId || row.TeammateCardId == (uint)cardId);
        var teamIds = teams.Select(row => row.Id);
        await context.OnlinePairDbSet.Where(row => row.CardId == cardId || teamIds.Contains(row.TeamId)).ExecuteDeleteAsync(cancellationToken);
        await teams.ExecuteDeleteAsync(cancellationToken);
        await context.TeamSettingDbSet.Where(row => row.CardId != cardId && row.QuickOnlineTagCardId == (uint)cardId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.QuickOnlineTagCardId, 0u), cancellationToken);

        await context.ChallengeMissionProfileDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.FavouriteMobileSuitDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.MobileSuitPvPStatisticDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.MobileSuitStickerDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.MobileSuitUsageDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.NaviDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.PlayerBurstStatisticsDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.TriadClearTimeDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.TriadCourseDataDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.TriadHighScoreDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.TriadTargetDefeatedCountDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.TriadWantedDefeatedCountDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.RouteBattleHighScoreDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.StageSaveDataDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.Set<SharedUploadReplay>().Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.Set<UploadReplay>().Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.Set<UploadImage>().Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);

        // Portal / Social / Practice / ReplayConfig tables
        await context.PortalPracticeRecordDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.PracticeSceneRecordDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.PracticeSummaryRecordDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.RouteBattleSettingDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.ReplayConfigDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.PortalMailDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.PortalTokenDbSet.Where(row => row.OwnerCardId == cardId).ExecuteDeleteAsync(cancellationToken);
        await context.PortalFriendDbSet.Where(row => row.RequesterCardId == cardId || row.TargetCardId == cardId).ExecuteDeleteAsync(cancellationToken);

        // Handle group membership & leadership transfer or disband
        await context.PortalGroupMemberDbSet.Where(row => row.CardId == cardId).ExecuteDeleteAsync(cancellationToken);
        var ledGroups = await context.PortalGroupDbSet
            .Where(g => g.LeaderCardId == cardId)
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);
        foreach (var groupId in ledGroups)
        {
            var nextLeader = await context.PortalGroupMemberDbSet
                .Where(m => m.GroupId == groupId)
                .OrderBy(m => m.Id)
                .Select(m => (int?)m.CardId)
                .FirstOrDefaultAsync(cancellationToken);
            if (nextLeader is int newLeaderId)
            {
                await context.PortalGroupDbSet.Where(g => g.Id == groupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(g => g.LeaderCardId, newLeaderId), cancellationToken);
            }
            else
            {
                await context.PortalGroupDbSet.Where(g => g.Id == groupId).ExecuteDeleteAsync(cancellationToken);
            }
        }

        if (await card.ExecuteDeleteAsync(cancellationToken) != 1)
            return new BasicResponse();

        await transaction.CommitAsync(cancellationToken);
        return new BasicResponse { Success = true };
    }
}
