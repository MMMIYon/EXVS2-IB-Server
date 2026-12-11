using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.Message;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Message;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Message;

public record UpsertCustomMessagesCommand(UpsertCustomMessagesRequest Request) : IRequest<BasicResponse>;

/// <summary>
/// Persists the WebUI-edited command message setting. Each mode keeps up to three sets
/// (official 銈汇儍銉?/2/3) plus the index of the set currently in effect.
/// </summary>
public class UpsertCustomMessagesCommandHandler : IRequestHandler<UpsertCustomMessagesCommand, BasicResponse>
{
    private const int SetCount = 3;

    private readonly ServerDbContext _context;

    public UpsertCustomMessagesCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<BasicResponse> Handle(UpsertCustomMessagesCommand request, CancellationToken cancellationToken)
    {
        var updateRequest = request.Request;

        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == updateRequest.AccessCode && x.ChipId == updateRequest.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var requestMessageSetting = updateRequest.MessageSetting;

        var playerMessageSetting = _context.MessageSettingDbSet
            .Include(x => x.CommandMessageDatas)
            .First(x => x.CardId == cardProfile.Id);

        playerMessageSetting.MessagePosition = (uint) requestMessageSetting.MessagePosition;
        playerMessageSetting.AllowReceiveMessage = requestMessageSetting.AllowReceiveMessage;
        playerMessageSetting.CommandMessageAutoFlag = requestMessageSetting.CommandMessageAutoFlag;
        playerMessageSetting.PlayingStampFlag = requestMessageSetting.PlayingStampFlag;

        playerMessageSetting.SoloActiveSet = GetCustomMessageGroupSettingCommandHandler.Clamp(requestMessageSetting.SoloSetIndex);
        playerMessageSetting.TeamActiveSet = GetCustomMessageGroupSettingCommandHandler.Clamp(requestMessageSetting.TeamSetIndex);
        playerMessageSetting.InstantTeamActiveSet = GetCustomMessageGroupSettingCommandHandler.Clamp(requestMessageSetting.InstantTeamSetIndex);

        UpsertSets(playerMessageSetting, CommandMessageMode.Solo,
            requestMessageSetting.SoloSets, requestMessageSetting.SoloGroup);
        UpsertSets(playerMessageSetting, CommandMessageMode.Team,
            requestMessageSetting.TeamSets, requestMessageSetting.TeamGroup);
        UpsertSets(playerMessageSetting, CommandMessageMode.InstantTeam,
            requestMessageSetting.InstantTeamSets, requestMessageSetting.InstantTeamGroup);

        _context.SaveChanges();

        return Task.FromResult(new BasicResponse { Success = true });
    }

    private void UpsertSets(Models.Cards.Settings.MessageSetting setting, CommandMessageMode mode,
        List<CustomMessageGroup>? sets, CustomMessageGroup? fallback)
    {
        // 鍏煎鏃у鎴风锛氭病鏈?sets 鏃舵寜鍗曞鍐欒繘 SetIndex 0
        if (sets is null || sets.Count == 0)
        {
            if (fallback is not null) UpsertGroup(setting, mode, 0, fallback);
            return;
        }

        for (var i = 0; i < SetCount; i++)
        {
            if (i < sets.Count) UpsertGroup(setting, mode, i, sets[i]);
        }
    }

    private void UpsertGroup(Models.Cards.Settings.MessageSetting setting,
        CommandMessageMode mode, int setIndex, CustomMessageGroup source)
    {
        var target = setting.CommandMessageDatas.FirstOrDefault(x => x.Mode == mode && x.SetIndex == setIndex)
                     ?? _context.CommandMessageDataDbSet
                         .FirstOrDefault(x => x.MessageSettingId == setting.MessageSettingId
                                              && x.Mode == mode && x.SetIndex == setIndex);

        if (target is null)
        {
            target = new CommandMessageData
            {
                MessageSettingId = setting.MessageSettingId,
                Mode = mode,
                SetIndex = setIndex,
            };
            _context.CommandMessageDataDbSet.Add(target);
            setting.CommandMessageDatas.Add(target);
        }

        target.StartMessageText = source.StartMessage.MessageText;
        target.StartMessageId = source.StartMessage.UniqueMessageId;
        target.UpMessageText = source.UpMessage.MessageText;
        target.UpMessageId = source.UpMessage.UniqueMessageId;
        target.DownMessageText = source.DownMessage.MessageText;
        target.DownMessageId = source.DownMessage.UniqueMessageId;
        target.LeftMessageText = source.LeftMessage.MessageText;
        target.LeftMessageId = source.LeftMessage.UniqueMessageId;
        target.RightMessageText = source.RightMessage.MessageText;
        target.RightMessageId = source.RightMessage.UniqueMessageId;
        target.EndMessageText = source.EndMessage.MessageText;
        target.EndMessageId = source.EndMessage.UniqueMessageId;
    }
}

