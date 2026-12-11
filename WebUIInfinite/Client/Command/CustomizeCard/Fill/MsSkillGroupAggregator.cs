using System.Net.Http.Json;
using Throw;
using WebUIInfinite.Client.Context.CustomizeCard;
using WebUIInfinite.Client.Services.Mastery;
using WebUIInfinite.Client.Services.MS;
using WebUIInfinite.Shared.Dto.Common;
using WebUIInfinite.Shared.Dto.Group;
using WebUIInfinite.Shared.Dto.Response;

namespace WebUIInfinite.Client.Command.CustomizeCard.Fill;

public class MsSkillGroupAggregator : ICustomizeCardContextFiller
{
    private HttpClient _httpClient;
    private IMobileSuitDataService _mobileSuitDataService;
    private IFamiliarityDataService _iFamiliarityDataService;

    public MsSkillGroupAggregator(HttpClient httpClient, IMobileSuitDataService mobileSuitDataService, IFamiliarityDataService iFamiliarityDataService)
    {
        _httpClient = httpClient;
        _mobileSuitDataService = mobileSuitDataService;
        _iFamiliarityDataService = iFamiliarityDataService;
    }

    public async Task Fill(CustomizeCardContext customizeCardContext)
    {
        var msSkillGroup = await _httpClient.GetFromJsonAsync<List<MsSkillGroup>>($"/ui/mobileSuit/getUsedMobileSuitData/{customizeCardContext.AccessCode}/{customizeCardContext.ChipId}");
        msSkillGroup.ThrowIfNull();

        customizeCardContext.MsSkillGroups = msSkillGroup;

        // 机体维度的战/胜/胜率来自游戏累计统计（exvs2ob_ms_pvp_stat），
        // 偏好机体详情页和“全机体一览”都直接用这份数据。
        var battleSummary = await _httpClient.GetFromJsonAsync<CardBattleSummary>($"/ui/card/getBattleSummary/{customizeCardContext.AccessCode}");

        var battleRecords = battleSummary?.MobileSuits?
            .GroupBy(x => x.MstMobileSuitId)
            .ToDictionary(g => g.Key, g => g.First())
            ?? new Dictionary<uint, MobileSuitBattleRecord>();
        
        customizeCardContext.AggregetedMobileSuits = new();
        
        _mobileSuitDataService.GetWritableMobileSuitSortedById()
            .ForEach(ms => customizeCardContext.AggregetedMobileSuits.Add((MobileSuit) ms.Clone()));
        
        customizeCardContext.AggregetedMobileSuits
            .ForEach(mobileSuit =>
            {
                if (mobileSuit.Id == 0)
                {
                    mobileSuit.MasteryPoint = -1;
                    return;
                }

                if (battleRecords.TryGetValue(mobileSuit.Id, out var battleRecord))
                {
                    mobileSuit.TotalBattleCount = battleRecord.BattleCount;
                    mobileSuit.WinCount = battleRecord.WinCount;
                    mobileSuit.WinRate = battleRecord.WinRate;
                }
                    
                var msData = customizeCardContext.MsSkillGroups
                    .FirstOrDefault(msSkill => msSkill.MstMobileSuitId == mobileSuit.Id);

                if (msData is null)
                {
                    mobileSuit.MasteryPoint = 0;
                    mobileSuit.MasteryDomain = _iFamiliarityDataService.GetMsFamiliaritySortedById().First();
                    return;
                }

                mobileSuit.MasteryPoint = (int) msData.MsUsedNum;
                mobileSuit.MasteryDomain = _iFamiliarityDataService.GetMsFamiliaritySortedById()
                    .Reverse()
                    .First(msFamiliarity => msData.MsUsedNum >= msFamiliarity.MinimumPoint);
            });
        
        customizeCardContext.MobileSuitWithSkillGroups = customizeCardContext.AggregetedMobileSuits
            .Select(x => new MobileSuitWithSkillGroup { MobileSuit = x }).ToList();
    }
}