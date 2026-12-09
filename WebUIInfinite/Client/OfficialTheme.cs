using MudBlazor;

namespace WebUIInfinite.Client;

/// <summary>
/// 「ガンダムVS.モバイル」(EXVS2 Infinite Boost) 官方风格的深色主题。
/// 黑底 + 青色(#00c8e6)主色 + 深色面板，配合 wwwroot/css/official.css 使用。
/// </summary>
public static class OfficialTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteDark = new PaletteDark
        {
            Black = "#000000",
            White = "#ffffff",

            Primary = "#00c8e6",
            PrimaryContrastText = "#00161c",
            Secondary = "#00a8c6",
            SecondaryContrastText = "#00161c",
            Tertiary = "#7fdcf0",

            Dark = "#000000",
            Background = "#000000",
            Surface = "#0d141b",

            DrawerBackground = "#0a1016",
            DrawerText = "#d8edf5",
            DrawerIcon = "#00c8e6",

            AppbarBackground = "#0a1016",
            AppbarText = "#d8edf5",

            TextPrimary = "#ffffff",
            TextSecondary = "rgba(230,246,252,0.72)",
            TextDisabled = "rgba(255,255,255,0.38)",

            ActionDefault = "#cfe9f1",
            ActionDisabled = "rgba(255,255,255,0.26)",

            LinesDefault = "rgba(0,200,230,0.30)",
            LinesInputs = "rgba(0,200,230,0.45)",
            Divider = "rgba(0,200,230,0.16)",

            Info = "#00c8e6",
            Success = "#35c07a",
            Warning = "#f5a623",
            Error = "#ff5b5b",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "4px",
        },
    };
}
