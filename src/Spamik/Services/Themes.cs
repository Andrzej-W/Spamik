using System.Windows.Media;
using DevExpress.Xpf.Core;
using Spamik.Core.Model;

namespace Spamik.Services;

/// <summary>
/// Windows 11 themes of the library with colors changed so that panels stand out from the window. In the original light
/// theme panels are darker than the window, and the frames of text boxes are hardly visible on a panel.
/// </summary>
internal static class Themes
{
    private const string DarkName = "SpamikDark";
    private const string LightName = "SpamikLight";
    private const string SystemName = "SpamikSystem";

    public static void Register()
    {
        var light = Create(LightweightTheme.Win11Light, LightName, new Dictionary<string, Color>
        {
            ["WindowBackground"] = Gray(0xF0),
            ["PanelBackground"] = Gray(0xFF),
            ["PanelBorder"] = Gray(0xD7),
            ["Editor.Border"] = Gray(0xC0),
            ["Control.Background"] = Gray(0xF9),
        });
        var dark = Create(LightweightTheme.Win11Dark, DarkName, new Dictionary<string, Color>
        {
            ["PanelBorder"] = Gray(0x4C),
            ["Editor.Border"] = Gray(0x60),
            ["Border"] = Gray(0x4C),
            ["Delimiter"] = Gray(0x4C),
            ["Control.Background"] = Gray(0x30),
        });
        LightweightThemeManager.RegisterTheme(light);
        LightweightThemeManager.RegisterTheme(dark);
        LightweightThemeManager.RegisterTheme(LightweightTheme.CreateSystemTheme(SystemName, light, dark, null));
    }

    public static string GetName(InterfaceTheme theme) => theme switch
    {
        InterfaceTheme.Dark => DarkName,
        InterfaceTheme.Light => LightName,
        _ => SystemName,
    };

    private static LightweightTheme Create(LightweightTheme basedOn, string name, Dictionary<string, Color> colors) =>
        LightweightTheme.OverridePalette(basedOn, name, false, name, colors);

    private static Color Gray(byte level) => Color.FromRgb(level, level, level);
}
