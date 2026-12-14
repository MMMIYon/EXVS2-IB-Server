using nue.protocol.exvs;
using ServerInfinite.Context.Battle;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle.History;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Enum;

namespace ServerInfinite.Commands.SaveBattle.PvP;

public class SaveBattleHistoryCommand : ISaveBattleDataCommand
{
    private readonly ServerDbContext _context;
    
    public SaveBattleHistoryCommand(ServerDbContext context)
    {
        _context = context;
    }

    public void Save(CardProfile cardProfile, BattleResultContext battleResultContext)
    {
        var commonDomain = battleResultContext.CommonDomain;
        var battleStatisticsDomain = battleResultContext.BattleStatisticDomain;
        var teamDomain = battleResultContext.TeamDomain;
        var playerLevelDomain = battleResultContext.PlayerLevelDomain;
        var masteryDomain = battleResultContext.MobileSuitMasteryDomain;
        var battleHistoryDomain = battleResultContext.BattleHistoryDomain;
        
        var battleHistory = new BattleHistory()
        {
            BattleMode = commonDomain.BattleMode,
            IsWin = commonDomain.IsWin,
            PlayedAt = battleStatisticsDomain.PlayedAt,
            ElapsedSeconds = battleStatisticsDomain.ElapsedSeconds,
            TeamId = teamDomain.TeamId,
            StageId = battleStatisticsDomain.StageId,
            Score = battleStatisticsDomain.Score,
            ScoreRank = battleStatisticsDomain.ScoreRank,
            BurstType = battleStatisticsDomain.BurstType,
            BurstCount = battleStatisticsDomain.BurstCount,
            TotalExBurstDamage = battleStatisticsDomain.TotalExBurstDamage,
            GivenDamage = battleStatisticsDomain.TotalGivenDamage,
            TakenDamage = battleStatisticsDomain.TotalTakenDamage,
            OverheatCount = battleStatisticsDomain.OverheatCount,
            ComboGivenDamage = battleStatisticsDomain.ComboGivenDamage,
            ConsecutiveWinCount = battleStatisticsDomain.ConsecutiveWinCount >= 1 ? battleStatisticsDomain.ConsecutiveWinCount - 1 : 0,
            NoDamageFlag = battleStatisticsDomain.NoDamageFlag,
            CompleteDownFlag = battleStatisticsDomain.CompleteDownFlag,
            PerfectWinFlag = battleStatisticsDomain.PerfectWinFlag,
            GreatWinFlag = battleStatisticsDomain.GreatWinFlag,
            CompleteDefeatFlag = battleStatisticsDomain.CompleteDefeatFlag,
            CardProfile = cardProfile
        };

        battleHistory.BattleSelf = new BattleSelf()
        {
            BattleHistory = battleHistory,
            CardId = (uint) cardProfile.Id,
            PlayerName = cardProfile.UserName,
            ClassId = FindSelfClassId(cardProfile, commonDomain.BattleMode),
            PrestigeId = playerLevelDomain.PrestigeId,
            LevelId = playerLevelDomain.LevelIdBefore,
            MobileSuitId = masteryDomain.ActualMobileSuitId,
            SkinId = battleStatisticsDomain.SkinId,
            Mastery = FindSelfMasteryId(cardProfile, masteryDomain.ActualMobileSuitId),
            BurstType = battleStatisticsDomain.BurstType,
            ChipId = cardProfile.ChipId,
            DownNum = battleStatisticsDomain.DownedNum,
            KillNum = battleStatisticsDomain.TotalEnemyDefeatedCount,
            PlayerSlot = 1
        };

        battleHistoryDomain.PlayerActions.ForEach(playerAction =>
        {
            battleHistory.ActionLogs.Add(new BattleActionLog()
            {
                BattleHistory = battleHistory,
                FrameTime = playerAction.Frame,
                PlayerName = cardProfile.UserName,
                CardId = cardProfile.Id,
                PlayerSlot = 1,
                ActionType = playerAction.Status
            });
        });

        // 槽位固定：1 = 自己，2 = 队友，3/4 = 敌方 1/2。
        // 1v1 没有队友时槽位 2 空着，敌方仍然是 3，保证前后端映射稳定。
        if (battleHistoryDomain.Ally is not null)
        {
            battleHistory.Ally = ConstructAllyWithActionLogAppend(battleHistory, battleHistoryDomain.Ally, 2);
        }
        else
        {
            battleHistory.Ally = null;
        }
        
        uint targetSlot = 3;

        battleHistoryDomain.FilteredTargets
            .ForEach(target =>
            {
                battleHistory.Targets.Add(ConstructTargetWithActionLogAppend(battleHistory, target, targetSlot));
                targetSlot++;
            });
        
        if (commonDomain.IsWin == false)
        {
            UpdateConsecutiveWinsWhenLose(battleHistory, cardProfile);
        }

        _context.BattleHistoryDbSet.Add(battleHistory);
        _context.SaveChanges();
    }

    uint FindSelfClassId(CardProfile cardProfile, string battleMode)
    {
        if (battleMode == BattleModeConstant.OfflineTeam || battleMode == BattleModeConstant.ClassMatchTeam
            || battleMode == BattleModeConstant.FesTeam || battleMode == BattleModeConstant.FreeTeam){
            return _context.TeamClassMatchRecordDbSet
                .Where(x => x.CardProfile == cardProfile)
                .Select(x => x.ClassId)
                .FirstOrDefault();
        }
            
        return _context.SoloClassMatchRecordDbSet
            .Where(x => x.CardProfile == cardProfile)
            .Select(x => x.ClassId)
            .FirstOrDefault();
    }

    uint FindSelfMasteryId(CardProfile cardProfile, uint mobileSuitId)
    {
        var usage = _context.MobileSuitUsageDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile && x.MstMobileSuitId == mobileSuitId);

        if (usage is null)
        {
            return 0;
        }

        int actualUsage = (int) usage.MsUsedNum - 1;

        return actualUsage >= 0 ? (uint) actualUsage : 0;
    }
    
    BattleAlly ConstructAllyWithActionLogAppend(BattleHistory battleHistory, AdversaryManGroup adversaryMan, uint playerCount)
    {
        var (localCardId, playerName, chipId) = ResolveParticipant(adversaryMan, playerCount);

        var battlePerson = new BattleAlly()
        {
            BattleHistory = battleHistory,
            CardId = (uint) localCardId,
            PlayerName = playerName,
            ClassId = adversaryMan.ClassId,
            PrestigeId = adversaryMan.PrestigeId,
            LevelId = adversaryMan.PlayerLevelId,
            MobileSuitId = adversaryMan.MstMobileSuitId,
            SkinId = adversaryMan.SkinId,
            Mastery = adversaryMan.SkillPoint,
            BurstType = adversaryMan.BurstType,
            ChipId = chipId,
            DownNum = adversaryMan.DownNum,
            KillNum = 0,
            PlayerSlot = (int) playerCount
        };
        
        AppendBattleLog(battleHistory, adversaryMan, localCardId, playerName, (int) playerCount);
        
        return battlePerson;
    }
    
    BattleTarget ConstructTargetWithActionLogAppend(BattleHistory battleHistory, AdversaryManGroup adversaryMan, uint playerCount)
    {
        var (localCardId, playerName, chipId) = ResolveParticipant(adversaryMan, playerCount);

        var battlePerson = new BattleTarget()
        {
            BattleHistory = battleHistory,
            CardId = (uint) localCardId,
            PlayerName = playerName,
            ClassId = adversaryMan.ClassId,
            PrestigeId = adversaryMan.PrestigeId,
            LevelId = adversaryMan.PlayerLevelId,
            MobileSuitId = adversaryMan.MstMobileSuitId,
            SkinId = adversaryMan.SkinId,
            Mastery = adversaryMan.SkillPoint,
            BurstType = adversaryMan.BurstType,
            ChipId = chipId,
            DownNum = adversaryMan.DownNum,
            KillNum = 0,
            PlayerSlot = (int) playerCount
        };
        
        AppendBattleLog(battleHistory, adversaryMan, localCardId, playerName, (int) playerCount);
        
        return battlePerson;
    }

    private (int LocalCardId, string PlayerName, string ChipId) ResolveParticipant(AdversaryManGroup adversaryMan, uint playerCount)
    {
        if (adversaryMan.CpuFlag != 0)
        {
            return (0, "CPU", string.Empty);
        }

        if (ServerInfinite.Common.Utils.PilotIdCodec.TryToLocal(adversaryMan.PilotId, out var localId))
        {
            var player = _context.CardProfiles.FirstOrDefault(x => x.Id == localId);
            if (player is not null)
            {
                return (player.Id, player.UserName, player.ChipId);
            }
        }

        return (0, "Player " + playerCount, string.Empty);
    }

    private void AppendBattleLog(BattleHistory battleHistory, AdversaryManGroup adversaryMan, int localCardId, string playerName, int playerSlot)
    {
        adversaryMan.BattleLogs.ForEach(battleLog =>
        {
            battleHistory.ActionLogs.Add(new BattleActionLog()
            {
                BattleHistory = battleHistory,
                FrameTime = battleLog.Frame,
                CardId = localCardId,
                PlayerName = playerName,
                PlayerSlot = playerSlot,
                ActionType = battleLog.Status
            });
        });
    }

    private void UpdateConsecutiveWinsWhenLose(BattleHistory battleHistory, CardProfile cardProfile)
    {
        var preBattleHistory = _context.PreBattleHistoryDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile);

        if (preBattleHistory is null)
        {
            return;
        }

        battleHistory.ConsecutiveWinCount = preBattleHistory.CurrentConsecutiveWins;
    }
}