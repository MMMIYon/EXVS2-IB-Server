using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using WebUIInfinite.Client.Command.CustomizeCard.Fill;
using WebUIInfinite.Client.Command.CustomizeCard.Save;
using WebUIInfinite.Client.Context.CustomizeCard;

namespace WebUIInfinite.Client.Pages;

/// <summary>
/// 卡片编辑各页面共享的上下文基类：负责按 ChipId 加载卡片数据、保存逻辑。
/// </summary>
public abstract class CustomizeCardPageBase : ComponentBase
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;

    [Inject]
    protected IConfiguration Configuration { get; set; } = null!;

    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = null!;

    [Inject]
    protected ISnackbar Snackbar { get; set; } = null!;

    // ---- Fillers ----
    [Inject] protected BasicProfileFiller _basicProfileFiller { get; set; } = null!;
    [Inject] protected PlayerLevelProfileFiller _playerLevelProfileFiller { get; set; } = null!;
    [Inject] protected NaviProfileFiller _naviProfileFiller { get; set; } = null!;
    [Inject] protected MsSkillGroupAggregator _msSkillGroupAggregator { get; set; } = null!;
    [Inject] protected FavouriteMobileSuitFiller _favouriteMobileSuitFiller { get; set; } = null!;
    [Inject] protected MsAlternativeCostumeAggregator _msAlternativeCostumeAggregator { get; set; } = null!;
    [Inject] protected MsAlternativeSkinAggregator _msAlternativeSkinAggregator { get; set; } = null!;
    [Inject] protected CustomMessageGroupFiller _customMessageGroupFiller { get; set; } = null!;
    [Inject] protected DefaultStickerSettingFiller _defaultStickerSettingFiller { get; set; } = null!;
    [Inject] protected MobileSuitStickersSettingFiller _mobileSuitStickersSettingFiller { get; set; } = null!;
    [Inject] protected GamepadConfigFiller _gamepadConfigFiller { get; set; } = null!;
    [Inject] protected TrainingProfileFiller _trainingProfileFiller { get; set; } = null!;

    // ---- Savers ----
    [Inject] protected BasicProfileSaver _basicProfileSaver { get; set; } = null!;
    [Inject] protected NaviProfileSaver _naviProfileSaver { get; set; } = null!;
    [Inject] protected NaviCostumeSaver _naviCostumeSaver { get; set; } = null!;
    [Inject] protected FavouriteMobileSuitSaver _favouriteMobileSuitSaver { get; set; } = null!;
    [Inject] protected MsCostumeSaver _msCostumeSaver { get; set; } = null!;
    [Inject] protected MsSkinSaver _msSkinSaver { get; set; } = null!;
    [Inject] protected CustomMessageGroupSaver _customMessageGroupSaver { get; set; } = null!;
    [Inject] protected DefaultStickerSettingSaver _defaultStickerSettingSaver { get; set; } = null!;
    [Inject] protected MobileSuitStickerSettingsSaver _mobileSuitStickerSettingsSaver { get; set; } = null!;
    [Inject] protected GamepadConfigSaver _gamepadConfigSaver { get; set; } = null!;
    [Inject] protected TrainingProfileSaver _TrainingProfileSaver { get; set; } = null!;

    protected bool EnableImagePreview { get; set; }

    protected string? _errorMessage;

    protected bool _loading = true;

    protected readonly CustomizeCardContext _customizeCardContext = new();
    protected readonly ButtonStatusContext _buttonStatusContext = new();
    protected readonly ProgressContext _progressContext = new();

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        EnableImagePreview = Configuration.GetValue<bool>("EnableImagePreview");

        var accessCode = await JsRuntime.InvokeAsync<string>("accessCode.get");

        if (string.IsNullOrEmpty(accessCode))
        {
            _errorMessage = "Invalid access code!";
            Snackbar.Add("Invalid access code!", Severity.Error);
            return;
        }

        _customizeCardContext.AccessCode = accessCode;
        _customizeCardContext.ChipId = ChipId;

        await _basicProfileFiller.Fill(_customizeCardContext);
        await _playerLevelProfileFiller.Fill(_customizeCardContext);
        await _naviProfileFiller.Fill(_customizeCardContext);
        await _msSkillGroupAggregator.Fill(_customizeCardContext);
        await _favouriteMobileSuitFiller.Fill(_customizeCardContext);
        await _msAlternativeCostumeAggregator.Fill(_customizeCardContext);
        await _msAlternativeSkinAggregator.Fill(_customizeCardContext);
        await _customMessageGroupFiller.Fill(_customizeCardContext);
        await _defaultStickerSettingFiller.Fill(_customizeCardContext);
        await _mobileSuitStickersSettingFiller.Fill(_customizeCardContext);
        await _gamepadConfigFiller.Fill(_customizeCardContext);
        await _trainingProfileFiller.Fill(_customizeCardContext);
    }

    protected override void OnParametersSet()
    {
        _loading = false;
    }

    protected async Task SaveAll()
    {
        _buttonStatusContext.SaveAllButtonDisabled = true;
        _progressContext.HideSaveAllProgress = "visible";
        StateHasChanged();

        await _basicProfileSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);

        await _naviProfileSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _naviCostumeSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _favouriteMobileSuitSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _msCostumeSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _msSkinSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _customMessageGroupSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _defaultStickerSettingSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _mobileSuitStickerSettingsSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _gamepadConfigSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        await _TrainingProfileSaver.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);

        _progressContext.HideSaveAllProgress = "invisible";
        _buttonStatusContext.SaveAllButtonDisabled = false;
        StateHasChanged();
    }
}
