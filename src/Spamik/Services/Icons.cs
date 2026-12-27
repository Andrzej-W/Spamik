using System.Windows.Media;
using DevExpress.IconLibrary;
using DevExpress.Xpf.Core;

namespace Spamik.Services;

/// <summary>Icons of the DevExpress library used in code.</summary>
internal static class Icons
{
    /// <summary>
    /// Returns an icon displayed in the size of 20 pixels. When it has no drawing of this size, WPF takes the nearest one
    /// and Blazor the next larger one. The drawings of the server differ, so this one is chosen like in SpamikB.
    /// </summary>
    public static ImageSource Get(string name) =>
        DXImageExtension.CreateImageSource(
            name, XpfIconSet.Fluent, palette: IconPalette.Neutral, size: name == "server" ? IconSize.Size32 : IconSize.Size20);
}
