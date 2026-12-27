using DevExpress.Images.Blazor;

namespace SpamikB.Components;

/// <summary>Icons of the items in the navigation pane.</summary>
internal static class IconNames
{
    /// <summary>These icons exist in the library, but not among its properties.</summary>
    public const string ArrowUp = "icon:arrow_up";

    /// <inheritdoc cref="ArrowUp" />
    public const string ArrowDown = "icon:arrow_down";

    /// <summary>Returns an icon by its name in the library, which is common for WPF and Blazor.</summary>
    public static Icon Get(string name) => name switch
    {
        "filter_funnel" => Icons.FilterFunnel,
        "history" => Icons.History,
        "mail" => Icons.Mail,
        "mail_inbox" => Icons.MailInbox,
        "server" => Icons.Server,
        "settings_gear" => Icons.SettingsGear,
        "shield" => Icons.Shield,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };
}
