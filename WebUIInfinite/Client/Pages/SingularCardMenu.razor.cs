using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Throw;
using WebUIInfinite.Client.Services.Mastery;
using WebUIInfinite.Client.Services.Name;
using WebUIInfinite.Shared.Dto.Response;

namespace WebUIInfinite.Client.Pages;

public partial class SingularCardMenu
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;
    
    [Parameter]
    public string AccessCode { get; set; } = string.Empty;
    
    [Inject]
    private IJSRuntime? _jsRuntime { get; set; }

    [Inject]
    private INameService NameService { get; set; } = null!;

    [Inject]
    private IFamiliarityDataService FamiliarityDataService { get; set; } = null!;
    
    private BareboneCardProfile _cardProfile = new BareboneCardProfile()
    {
        CardId = 0,
        ChipId = "",
        UserName = ""
    };
    
    private string? errorMessage = null;

    /// <summary>页面下方战绩汇总（4 种对战模式 + 使用过的机体）。</summary>
    private CardBattleSummary _battleSummary = new();

    private List<BattleModeRow> _battleModeRows = new();

    private bool _statsLoading = true;

    private string? _statsError = null;
    
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        errorMessage = null;

        AccessCode = await _jsRuntime.InvokeAsync<string>("accessCode.get");
        
        if (string.IsNullOrEmpty(AccessCode))
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
            return;
        }
        
        var cardProfileResponse = await Http.GetFromJsonAsync<BareboneCardProfile>($"ui/card/getBy/{AccessCode}");
        cardProfileResponse.ThrowIfNull();

        _cardProfile = cardProfileResponse;

        if (_cardProfile.CardId == 0)
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
            return;
        }

        await LoadBattleSummaryAsync();
    }

    /// <summary>
    /// 拉取战绩汇总。登录（getBy / authorize）成功后本页额外请求一次，避免把统计字段塞进登录接口。
    /// </summary>
    private async Task LoadBattleSummaryAsync()
    {
        _statsLoading = true;
        _statsError = null;

        try
        {
            var battleSummary = await Http.GetFromJsonAsync<CardBattleSummary>($"ui/card/getBattleSummary/{AccessCode}");
            battleSummary.ThrowIfNull();

            _battleSummary = battleSummary;

            _battleModeRows =
            [
                new(localizer["card_stats_offline_solo"].Value, battleSummary.OfflineSolo),
                new(localizer["card_stats_offline_team"].Value, battleSummary.OfflineTeam),
                new(localizer["card_stats_class_solo"].Value, battleSummary.ClassMatchSolo),
                new(localizer["card_stats_class_team"].Value, battleSummary.ClassMatchTeam)
            ];
        }
        catch (Exception)
        {
            _battleSummary = new CardBattleSummary();
            _battleModeRows = [];
            _statsError = localizer["card_stats_load_failed"].Value;
        }
        finally
        {
            _statsLoading = false;
        }
    }

    private static string FormatWinRate(double winRate)
    {
        return string.Format("{0:0.00}%", winRate);
    }
    
    private void OnEditCardClicked()
    {
        NavManager.NavigateTo($"Cards/Customize/{ChipId}"); 
    }
    
    private void OnViewCardClicked()
    {
        NavManager.NavigateTo($"Cards/ViewDetail/{ChipId}"); 
    }

    private sealed record BattleModeRow(string Label, BattleModeRecord Record);
}
