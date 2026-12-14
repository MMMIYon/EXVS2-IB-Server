using Microsoft.Extensions.Logging;
using nue.protocol.exvs;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle;
using ServerInfinite.Persistence;

namespace ServerInfinite.Commands.SaveBattle.Common;

/// <summary>
/// 回写排位对局结算（Request.SaveVsmOnResult.Result.class_match_result）：
/// - ShuffleFlag == true  -> SoloClassMatchRecord（ClassId 范围 1..4，Grade 10..1，Class 4 另有 11=∞）
/// - ShuffleFlag == false -> TeamClassMatchRecord（ClassId 范围 2..4，Grade 10..1，Class 4 另有 11=∞）
/// </summary>
public class SaveClassMatchCommand
{
    private readonly ServerDbContext _context;
    private readonly ILogger? _logger;

    public SaveClassMatchCommand(ServerDbContext context, ILogger? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    public void Save(CardProfile cardProfile, Request.SaveVsmOnResult save)
    {
        var result = save.Result;
        var cmr = result?.class_match_result;
        if (result is null || cmr is null)
        {
            return;
        }

        // 仅排位模式（OMM_CLASS）回写段位与分数；如果协议带了 class_match_result 但模式不是 OMM_CLASS，记录后跳过。
        if (result.OnlineMatchingMode != OnlineMatchingMode.OmmClass)
        {
            _logger?.LogDebug(
                "SaveClassMatch skipped CardId={CardId}: mode={Mode} is not OmmClass",
                cardProfile.Id,
                result.OnlineMatchingMode);
            return;
        }

        var isTeam = !save.ShuffleFlag;
        var minClassId = isTeam ? 2u : 1u;

        BaseClassMatchRecord? record = isTeam
            ? _context.TeamClassMatchRecordDbSet.FirstOrDefault(x => x.CardId == cardProfile.Id)
            : _context.SoloClassMatchRecordDbSet.FirstOrDefault(x => x.CardId == cardProfile.Id);

        if (record is null)
        {
            if (isTeam)
            {
                var teamRecord = new TeamClassMatchRecord { CardId = cardProfile.Id, CardProfile = cardProfile };
                _context.TeamClassMatchRecordDbSet.Add(teamRecord);
                record = teamRecord;
            }
            else
            {
                var soloRecord = new SoloClassMatchRecord { CardId = cardProfile.Id, CardProfile = cardProfile };
                _context.SoloClassMatchRecordDbSet.Add(soloRecord);
                record = soloRecord;
            }
        }

        var oldClassId = record.ClassId;
        var oldGrade = record.Grade;
        var oldRate = record.Rate;

        var reportedClassId = isTeam ? cmr.ClassIdTeam : cmr.ClassIdSolo;
        if (reportedClassId > 0)
        {
            record.ClassId = Math.Clamp(reportedClassId, minClassId, 4u);
        }
        else if (record.ClassId < minClassId)
        {
            record.ClassId = minClassId;
        }

        if (cmr.GradeId > 0)
        {
            var maxGrade = record.ClassId >= 4u ? 11 : 10;
            record.Grade = Math.Clamp((int)cmr.GradeId, 1, maxGrade);
        }
        else if (record.Grade <= 0)
        {
            record.Grade = 1;
        }

        if (!float.IsNaN(cmr.AfterRate) && !float.IsInfinity(cmr.AfterRate) &&
            (cmr.AfterRate > 0f || cmr.ObtainedRate != 0f))
        {
            record.Rate = Math.Max(0f, cmr.AfterRate);
        }
        else if (!float.IsNaN(cmr.ObtainedRate) && !float.IsInfinity(cmr.ObtainedRate) && cmr.ObtainedRate != 0f)
        {
            record.Rate = Math.Max(0f, record.Rate + cmr.ObtainedRate);
        }

        record.WeeklyTotalBattleCount += 1;
        if (result.WinFlag)
        {
            record.WeeklyTotalWinCount += 1;
        }

        var oldOrder = ComputeRankOrder(oldClassId, oldGrade);
        var newOrder = ComputeRankOrder(record.ClassId, record.Grade);
        record.ClassChangeStatus = newOrder > oldOrder ? 1u : newOrder < oldOrder ? 2u : 0u;

        _logger?.LogInformation(
            "SaveClassMatch CardId={CardId} side={Side} class={OldClass}-{OldGrade}->{NewClass}-{NewGrade} rate={OldRate:F1}->{NewRate:F1} (delta={Delta:+0.#;-0.#;0}) win={Win} status={Status}",
            cardProfile.Id,
            isTeam ? "Team" : "Solo",
            oldClassId,
            oldGrade,
            record.ClassId,
            record.Grade,
            oldRate,
            record.Rate,
            cmr.ObtainedRate,
            result.WinFlag,
            record.ClassChangeStatus);
    }

    private static int ComputeRankOrder(uint classId, int grade)
    {
        var maxGrade = classId >= 4u ? 11 : 10;
        return (int)classId * 100 + Math.Clamp(grade <= 0 ? 1 : grade, 1, maxGrade);
    }
}
