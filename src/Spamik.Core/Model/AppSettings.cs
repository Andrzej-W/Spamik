namespace Spamik.Core.Model;

internal enum DeletionMode
{
    Trash,
    Permanent,
}

/// <summary>Colors of all windows.</summary>
internal enum InterfaceTheme
{
    /// <summary>Follows the mode chosen in Windows.</summary>
    Windows,
    Dark,
    Light,
}

/// <summary>Content of the settings file. Secrets inside are encrypted.</summary>
internal sealed record AppSettings
{
    public const int DefaultCheckInterval = 5;
    public const int DefaultMessageAge = 7;
    public const int MaxMessageAge = 30;

    /// <summary>Narrowest navigation pane. Names of the pages and folders still fit in it.</summary>
    public const double MinNavigationWidth = 220;

    public static IReadOnlyList<int> CheckIntervals { get; } = [1, 2, 3, 5, 10, 15];

    /// <summary>Interface language ("en" or "pl"), or <see langword="null"/> to follow Windows.</summary>
    public string? Language { get; init; }

    public InterfaceTheme Theme { get; init; } = InterfaceTheme.Windows;

    public int CheckIntervalMinutes { get; init; } = DefaultCheckInterval;

    /// <summary>Number of days for which message headers are downloaded and kept.</summary>
    public int MessageAgeDays { get; init; } = DefaultMessageAge;

    /// <summary>When not set, matching messages are only counted in the statistics.</summary>
    public bool DeleteSpam { get; init; }

    public DeletionMode DeletionMode { get; init; } = DeletionMode.Trash;

    /// <summary>
    /// Set when the user turned autostart off, but the shortcut was installed for all users and cannot be removed.
    /// </summary>
    public bool IgnoreSharedAutostart { get; init; }

    public SecuritySettings? Security { get; init; }

    public IReadOnlyList<MailAccount> Accounts { get; init; } = [];

    public WindowPlacement? Window { get; init; }

    /// <summary>Width of the navigation pane set by the user, or <see langword="null"/> for the default one.</summary>
    public double? NavigationWidth { get; init; }

    /// <summary>Window with help. In SpamikB its position is relative to the page inside the main window.</summary>
    public WindowPlacement? HelpWindow { get; init; }

    /// <summary>Window with messages that match a rule. In SpamikB its position is relative to the page, like that of the help.</summary>
    public WindowPlacement? MatchesWindow { get; init; }

    /// <summary>
    /// Columns of each table as arranged by the user. Filters are not saved, because their values come from messages
    /// and this file is not encrypted.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<ColumnLayout>> Tables { get; init; } =
        new Dictionary<string, IReadOnlyList<ColumnLayout>>();

    /// <summary>Replaces values outside the allowed range, for example after a manual change of the file.</summary>
    public AppSettings Validated() => this with
    {
        CheckIntervalMinutes = CheckIntervals.Contains(CheckIntervalMinutes) ? CheckIntervalMinutes : DefaultCheckInterval,
        MessageAgeDays = MessageAgeDays is >= 1 and <= MaxMessageAge ? MessageAgeDays : DefaultMessageAge,
        NavigationWidth = NavigationWidth is >= MinNavigationWidth and < double.PositiveInfinity ? NavigationWidth : null,
    };
}

/// <summary>Data needed to recover the encryption key.</summary>
internal sealed record SecuritySettings
{
    public required int Iterations { get; init; }

    public required string Salt { get; init; }

    /// <summary>Data key encrypted with a key derived from the user's password.</summary>
    public required string PasswordProtectedKey { get; init; }

    /// <summary>Data key encrypted by Windows for the current user of this computer (DPAPI).</summary>
    public string? WindowsProtectedKey { get; init; }
}

internal sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool IsMaximized);

/// <param name="Name">Name of the displayed property. It does not depend on the interface language.</param>
/// <param name="IsVisible">Whether the column is displayed.</param>
/// <param name="Position">Position among visible columns.</param>
/// <param name="Width">Width in device-independent units.</param>
/// <param name="SortIndex">Position among sorted columns, or <see langword="null"/> when the column is not sorted.</param>
/// <param name="IsDescending">Sort order.</param>
internal sealed record ColumnLayout(
    string Name, bool IsVisible, int Position, double Width, int? SortIndex, bool IsDescending);
