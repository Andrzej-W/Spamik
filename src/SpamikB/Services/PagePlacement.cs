using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.JSInterop;
using Spamik.Core.Model;

namespace SpamikB.Services;

/// <summary>Places movable windows inside the page. Their positions are relative to it.</summary>
internal static class PagePlacement
{
    internal const string PageSizeFunction = "document.documentElement.getBoundingClientRect";

    [SuppressMessage("Reliability", "BL0016", Justification = "There is no connection to lose, and the message loop reports errors.")]
    public static ValueTask<PageSize> GetPageSizeAsync(IJSRuntime javaScript) =>
        javaScript.InvokeAsync<PageSize>(PageSizeFunction);

    /// <summary>
    /// Returns the saved placement, or the middle of the page for a window that has none. Keeps the whole window
    /// inside the page, which may be smaller than at the time of saving.
    /// </summary>
    public static WindowPlacement Fit(WindowPlacement? saved, PageSize defaultSize, PageSize page)
    {
        var width = Math.Min(saved?.Width ?? defaultSize.Width, page.Width);
        var height = Math.Min(saved?.Height ?? defaultSize.Height, page.Height);
        return new(
            Math.Round(Math.Clamp(saved?.Left ?? (page.Width - width) / 2, 0, page.Width - width)),
            Math.Round(Math.Clamp(saved?.Top ?? (page.Height - height) / 2, 0, page.Height - height)),
            Math.Round(width),
            Math.Round(height),
            IsMaximized: false);
    }

    public static string ToPixels(double size) => FormattableString.Invariant($"{size}px");

    /// <summary>Returns the number of whole pixels, or <see langword="null"/> for a size in other units.</summary>
    public static double? ParsePixels(string? size) =>
        size is not null
        && size.EndsWith("px", StringComparison.Ordinal)
        && double.TryParse(size.AsSpan(0, size.Length - 2), CultureInfo.InvariantCulture, out var value)
            ? Math.Round(value)
            : null;
}

/// <summary>Size of the page or of a window inside it, in CSS pixels.</summary>
internal readonly record struct PageSize(double Width, double Height);
