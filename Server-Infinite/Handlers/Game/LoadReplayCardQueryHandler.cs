using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using nue.protocol.exvs;
using ServerInfinite.Models.Config;
using ServerInfinite.Persistence;

namespace ServerInfinite.Handlers.Game;

public record LoadReplayCardQuery(Request Request) : IRequest<Response>;

/// <summary>
/// MTHD_LOAD_REPLAY_CARD：回放画面打开时，把「玩家设置 → 回放设置」下发给机台
/// （Response.LoadReplayCard.user.replay_config）。
/// </summary>
public class LoadReplayCardQueryHandler : IRequestHandler<LoadReplayCardQuery, Response>
{
    private readonly ServerDbContext _context;

    private readonly CardServerConfig _config;

    public LoadReplayCardQueryHandler(ServerDbContext context, IOptions<CardServerConfig> options)
    {
        _context = context;
        _config = options.Value;
    }

    public Task<Response> Handle(LoadReplayCardQuery query, CancellationToken cancellationToken)
    {
        var request = query.Request;
        var replayRequest = request.load_replay_card;

        var response = new Response
        {
            Type = request.Type,
            RequestId = request.RequestId,
            Error = Error.Success,
            load_replay_card = new Response.LoadReplayCard
            {
                AcidError = AcidError.AcidSuccess
            }
        };

        if (replayRequest is null || (string.IsNullOrWhiteSpace(replayRequest.AccessCode) && string.IsNullOrWhiteSpace(replayRequest.ChipId)))
        {
            return Task.FromResult(response);
        }

        var cardQuery = _context.CardProfiles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(replayRequest.ChipId))
        {
            cardQuery = cardQuery.Where(x => x.ChipId == replayRequest.ChipId);
        }
        if (!string.IsNullOrWhiteSpace(replayRequest.AccessCode))
        {
            cardQuery = cardQuery.Where(x => x.AccessCode == replayRequest.AccessCode);
        }
        var card = cardQuery.OrderBy(x => x.Id).FirstOrDefault();

        if (card is null)
        {
            return Task.FromResult(response);
        }

        var config = _context.ReplayConfigDbSet.AsNoTracking()
            .FirstOrDefault(x => x.CardId == card.Id);

        uint[]? bgmIds = null;
        if (config is not null && config.UseCustomizeBgmFlag != 0)
        {
            var bgmRaw = _context.CustomizeProfileDbSet.AsNoTracking()
                .Where(x => x.CardId == card.Id)
                .Select(x => x.DefaultBgmSettings)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(bgmRaw))
            {
                var parsed = bgmRaw
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => uint.TryParse(s, out var id) ? id : 0u)
                    .Where(id => id > 0)
                    .ToArray();

                if (parsed.Length > 0)
                {
                    bgmIds = parsed;
                }
            }
        }

        var usedSlots = (uint)_context.Set<ServerInfinite.Models.Cards.Replay.UploadReplay>().AsNoTracking()
            .Count(x => x.CardId == card.Id);
        var remainSlots = usedSlots >= _config.MaxReplaySaveSlotPerPlayer
            ? 0u
            : _config.MaxReplaySaveSlotPerPlayer - usedSlots;

        response.load_replay_card.PilotId = ServerInfinite.Common.Utils.PilotIdCodec.ToWire(card.Id);
        response.load_replay_card.IsNewCard = card.IsNewCard;
        response.load_replay_card.User = new Response.LoadReplayCard.MobileUserGroup
        {
            UserId = ServerInfinite.Common.Utils.PilotIdCodec.ToWire(card.Id),
            Paid = true,
            TicketNum = 99,
            SlotNum = remainSlots,
            replay_config = new Response.LoadReplayCard.MobileUserGroup.ReplayConfig
            {
                View1 = config?.View1 ?? 0,
                View2Player = config?.View2Player ?? 0,
                View2Team = config?.View2Team ?? 0,
                Timeline = (config?.Timeline ?? 1) != 0,
                HideName = (config?.HideName ?? 0) != 0,
                BgmIds = bgmIds
            }
        };

        return Task.FromResult(response);
    }
}
