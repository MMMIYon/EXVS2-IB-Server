using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using WebUIInfinite.Client.Command.ViewCard.Filler;
using WebUIInfinite.Client.Context.ViewCard;

namespace WebUIInfinite.Client.Pages;

/// <summary>
/// 战绩查看各页面共享的上下文基类。
/// </summary>
public abstract class ViewCardPageBase : ComponentBase
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;

    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = null!;

    [Inject]
    protected ISnackbar Snackbar { get; set; } = null!;

    [Inject]
    protected TriadCourseOverallResultFiller _triadCourseOverallResultFiller { get; set; } = null!;

    [Inject]
    protected BattleHistoriesFiller _battleHistoriesFiller { get; set; } = null!;

    protected string? errorMessage;

    protected bool _loading = true;

    protected readonly ViewCardContext _viewCardContext = new();

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        var accessCode = await JsRuntime.InvokeAsync<string>("accessCode.get");

        if (string.IsNullOrEmpty(accessCode))
        {
            errorMessage = "Invalid access code!";
            Snackbar.Add("Invalid access code!", Severity.Error);
            return;
        }

        _viewCardContext.AccessCode = accessCode;
        _viewCardContext.ChipId = ChipId;

        await _triadCourseOverallResultFiller.Fill(_viewCardContext);
        await _battleHistoriesFiller.Fill(_viewCardContext);
    }

    protected override void OnParametersSet()
    {
        _loading = false;
    }
}
