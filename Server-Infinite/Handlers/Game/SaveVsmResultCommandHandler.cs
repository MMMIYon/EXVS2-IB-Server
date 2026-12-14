using MediatR;
using ServerInfinite.Models.Config;
using Microsoft.Extensions.Options;
using ServerInfinite.Common.Telemetry;
using nue.protocol.exvs;
using ServerInfinite.Commands.Common;
using ServerInfinite.Commands.SaveBattle;
using ServerInfinite.Commands.SaveBattle.Common;
using ServerInfinite.Commands.SaveBattle.PvP;
using ServerInfinite.Mapper.Context;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Enum;

namespace ServerInfinite.Handlers.Game;

public record SaveVsmResultCommand(Request Request) : IRequest<Response>;

public class SaveVsmResultCommandHandler : IRequestHandler<SaveVsmResultCommand, Response>
{
    private readonly ILogger<SaveVsmResultCommandHandler> _logger;
    private readonly ServerDbContext _context;
    private readonly CardServerConfig _config;

    public SaveVsmResultCommandHandler(ILogger<SaveVsmResultCommandHandler> logger, ServerDbContext context, IOptions<CardServerConfig> options)
    {
        _logger = logger;
        _context = context;
        _config = options.Value;
    }
    
    public Task<Response> Handle(SaveVsmResultCommand request, CancellationToken cancellationToken)
    {
        var sessionId = request.Request.save_vsm_result.SessionId;
        var cardId = ServerInfinite.Common.Utils.PilotIdCodec.ToLocalOrZero(request.Request.save_vsm_result.PilotId);

        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.SessionId == sessionId && x.Id == cardId);

        if (cardProfile == null)
        {
            return Task.FromResult(new Response
            {
                Type = request.Request.Type,
                RequestId = request.Request.RequestId,
                Error = Error.Success,
                save_vsm_result = new Response.SaveVsmResult()
            });
        }

        var isShuffle = request.Request.save_vsm_result.ShuffleFlag;
        var playResultGroup = request.Request.save_vsm_result.Result;
        var battleResultContext = playResultGroup.ToBattleResultContext();

        battleResultContext.CommonDomain.BattleMode = isShuffle ? BattleModeConstant.OfflineSolo : BattleModeConstant.OfflineTeam;

        var ally = playResultGroup.Partner;

        if (ally is not null)
        {
            if (ally.CpuFlag == 0)
            {
                battleResultContext.BattleHistoryDomain.Ally = ally;
            }
        }

        battleResultContext.BattleHistoryDomain.PlayerActions = playResultGroup.PlayerBattleLogs;
        
        battleResultContext.BattleHistoryDomain.FilteredTargets = playResultGroup.Foes
            .Where(foe => foe.CpuFlag == 0)
            .ToList();
        
        battleResultContext.BattleHistoryDomain.FilteredTargets
            .ForEach(foe =>
            {
                battleResultContext.BattleStatisticDomain.TotalEnemyDefeatedCount += foe.DownNum;
            });

        // 经验/亲密度埋点：记录客户端计算后上报的原始数值，用于反推经验公式。
        ExpTelemetry.Write(
            cardProfile.Id,
            "vsm",
            battleResultContext.CommonDomain.BattleMode,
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
            battleResultContext.BattleStatisticDomain.ConsecutiveWinCount);
        
        var saveBattleDataCommands = new List<ISaveBattleDataCommand>()
        {
            // Common Commands
            new SaveGpCommand(_context),
            new SavePlayerLevelCommand(_context),
            new SaveNaviCommand(_context, _config.NaviFamiliarityBoost),
            new SaveMobileSuitMasteryCommand(_context),
            new SaveTeamCommand(_context),
            // PvP Commands
            new SaveWinLossRecordCommand(_context),
            new SavePlayerStatisticCommand(_context),
            new SaveChallengeMissionDataCommand(_context),
            new SaveMobileSuitTrackerStatCommand(_context),
            new SaveBurstTypeCommand(_context),
            new SaveBattleHistoryCommand(_context),
            new RemovePreBattleHistoryCommand(_context)
        };
        
        saveBattleDataCommands.ForEach(command => command.Save(cardProfile, battleResultContext));

        new SaveQuickStartSettingCommand(_context).Save(cardProfile, playResultGroup.QuickStartInfo);
        
        _context.SaveChanges();
        
        return Task.FromResult(new Response
        {
            Type = request.Request.Type,
            RequestId = request.Request.RequestId,
            Error = Error.Success,
            save_vsm_result = new Response.SaveVsmResult()
        });
    }
}
