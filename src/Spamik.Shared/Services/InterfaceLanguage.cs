using System.Globalization;

namespace Spamik.Shared.Services;

internal static class InterfaceLanguage
{
    public const string English = "en";
    public const string Polish = "pl";

    /// <summary>
    /// Sets the language of all texts. Must be called before any window or control is created. Numbers and dates always
    /// follow the regional settings of Windows.
    /// </summary>
    /// <param name="selected">Language chosen by the user, or <see langword="null"/> to follow Windows.</param>
    public static void Apply(string? selected)
    {
        var culture = CultureInfo.GetCultureInfo(Resolve(selected, CultureInfo.CurrentUICulture));
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    public static string Resolve(string? selected, CultureInfo windowsLanguage) => selected switch
    {
        English or Polish => selected,
        _ => windowsLanguage.TwoLetterISOLanguageName == Polish ? Polish : English,
    };
}
