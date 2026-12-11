using MediatR;
using ServerInfinite.Models.Config;
using Microsoft.Extensions.Options;
using ServerInfinite.Common.Telemetry;
using nue.protocol.exvs;
using ServerInfinite.Commands.Common;
using ServerInfinite.Commands.SaveBattle;
using ServerInfinite.Commands.SaveBattle.Common;
using ServerInfinite.Mapper.Context;
using ServerInfinite.Persistence;

namespace ServerInfinite.Handlers.Game;

public record SavePracticeResultCommand(Request Request) : IRequest<Response>;

public class SavePracticeResultCommandHandler : IRequestHandler<SavePracticeResultCommand, Response>
{
    private readonly ServerDbContext _context;
    private readonly CardServerConfig _config;

    public SavePracticeResultCommandHandler(ServerDbContext context, IOptions<CardServerConfig> options)
    {
        _context = context;
        _config = options.Value;
    }

    public Task<Response> Handle(SavePracticeResultCommand request, CancellationToken cancellationToken)
    {
        var saveRequest = request.Request.save_practice_result;
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.SessionId == saveRequest.SessionId && x.Id == saveRequest.PilotId);

        if (cardProfile == null)
        {
            return Task.FromResult(SuccessResponse(request));
        }

        var playResultGroup = saveRequest.Result;
        var battleResultContext = playResultGroup.ToBattleResultContext();

        var saveBattleDataCommands = new List<ISaveBattleDataCommand>
        {
            new SavePlayerLevelCommand(_context),
            new SaveNaviCommand(_context, _config.NaviFamiliarityBoost),
            new SaveMobileSuitMasteryCommand(_context),
        };

        // 经验/亲密度埋点（练习模式）
        ExpTelemetry.Write(
            cardProfile.Id,
            "practice",
            "practice",
            battleResultContext.CommonDomain.IsWin,
            battleResultContext.BattleStatisticDomain.Score,
            battleResultContext.BattleStatisticDomain.ScoreRank,
            battleResultContext.BattleStatisticDomain.ElapsedSeconds,
            battleResultContext.BattleStatisticDomain.TotalGivenDamage,
            battleResultContext.BattleStatisticDomain.TotalTakenDamage,
            battleResultContext.BattleStatisticDomain.ComboGivenDamage,
            battleResultContext.PlayerLevelDomain.LevelIdBefore,
            battleResultContext.PlayerLevelDomain.LevelIdAfter,
            battleResultContext.PlayerLevelDomain.LevelIdAfter,
            battleResultContext.PlayerLevelDomain.ExpIncrement,
            0,
            0,
            battleResultContext.NaviDomain.GuestNavId,
            battleResultContext.NaviDomain.GuestNavFamiliarityIncrement,
            battleResultContext.NaviDomain.BattleNavId,
            battleResultContext.NaviDomain.BattleNavFamiliarityIncrement,
            0);

        saveBattleDataCommands.ForEach(command => command.Save(cardProfile, battleResultContext));
        new SaveQuickStartSettingCommand(_context).Save(cardProfile, playResultGroup.QuickStartInfo);

        _context.SaveChanges();

        return Task.FromResult(SuccessResponse(request));
    }

    private static Response SuccessResponse(SavePracticeResultCommand request) =>
        new()
        {
            Type = request.Request.Type,
            RequestId = request.Request.RequestId,
            Error = Error.Success,
            save_practice_result = new Response.SavePracticeResult()
        };
}
