using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.Message;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Enum;
using WebUIInfinite.Shared.Dto.Message;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Message;

public record GetCustomMessageGroupSettingCommand(string AccessCode, string ChipId) : IRequest<CustomMessageGroupSetting>;

/// <summary>
/// Reads the per-card command message setting from the client-aligned table (Q2=A).
/// Each mode owns up to three sets (official セット1/2/3); the active set is mirrored into
/// the legacy single-group fields so older callers keep working.
/// </summary>
public class GetCustomMessageGroupSettingCommandHandler
    : IRequestHandler<GetCustomMessageGroupSettingCommand, CustomMessageGroupSetting>
{
    public const int SetCount = 3;

    private readonly ServerDbContext _context;

    public GetCustomMessageGroupSettingCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<CustomMessageGroupSetting> Handle(GetCustomMessageGroupSettingCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var messageSetting = _context.MessageSettingDbSet
            .Include(x => x.CommandMessageDatas)
            .First(x => x.CardId == cardProfile.Id);

        var soloSets = BuildSets(messageSetting, CommandMessageMode.Solo);
        var teamSets = BuildSets(messageSetting, CommandMessageMode.Team);
        var instantSets = BuildSets(messageSetting, CommandMessageMode.InstantTeam);

        var soloIndex = Clamp(messageSetting.SoloActiveSet);
        var teamIndex = Clamp(messageSetting.TeamActiveSet);
        var instantIndex = Clamp(messageSetting.InstantTeamActiveSet);

        return Task.FromResult(new CustomMessageGroupSetting
        {
            MessagePosition = (MessagePosition) messageSetting.MessagePosition,
            AllowReceiveMessage = messageSetting.AllowReceiveMessage,
            CommandMessageAutoFlag = messageSetting.CommandMessageAutoFlag,
            PlayingStampFlag = messageSetting.PlayingStampFlag,
            SoloSets = soloSets,
            TeamSets = teamSets,
            InstantTeamSets = instantSets,
            SoloSetIndex = soloIndex,
            TeamSetIndex = teamIndex,
            InstantTeamSetIndex = instantIndex,
            SoloGroup = soloSets[soloIndex],
            TeamGroup = teamSets[teamIndex],
            InstantTeamGroup = instantSets[instantIndex],
        });
    }

    public static int Clamp(int index) => index < 0 ? 0 : index >= SetCount ? SetCount - 1 : index;

    public static List<CustomMessageGroup> BuildSets(Models.Cards.Settings.MessageSetting messageSetting,
        CommandMessageMode mode)
    {
        var rows = messageSetting.CommandMessageDatas
            .Where(x => x.Mode == mode)
            .GroupBy(x => x.SetIndex)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).First());

        var sets = new List<CustomMessageGroup>(SetCount);

        for (var i = 0; i < SetCount; i++)
        {
            sets.Add(rows.TryGetValue(i, out var row)
                ? ToCustomMessageGroup(row)
                : new CustomMessageGroup());
        }

        return sets;
    }

    public static CustomMessageGroup ToCustomMessageGroup(CommandMessageData data)
    {
        return new CustomMessageGroup
        {
            StartMessage = new CustomMessage { MessageText = data.StartMessageText, UniqueMessageId = data.StartMessageId },
            UpMessage = new CustomMessage { MessageText = data.UpMessageText, UniqueMessageId = data.UpMessageId },
            DownMessage = new CustomMessage { MessageText = data.DownMessageText, UniqueMessageId = data.DownMessageId },
            LeftMessage = new CustomMessage { MessageText = data.LeftMessageText, UniqueMessageId = data.LeftMessageId },
            RightMessage = new CustomMessage { MessageText = data.RightMessageText, UniqueMessageId = data.RightMessageId },
            EndMessage = new CustomMessage { MessageText = data.EndMessageText, UniqueMessageId = data.EndMessageId },
        };
    }
}
