namespace Spamik.Shared.Services;

/// <summary>
/// Name of an application built on this library. Each application has its own data, startup shortcut and installer,
/// so all of them can be installed and run side by side.
/// </summary>
internal sealed record AppIdentity
{
    private AppIdentity(string name) => Name = name;

    /// <summary>Application with windows based on WPF.</summary>
    public static AppIdentity Spamik { get; } = new("Spamik");

    /// <summary>Application with windows based on Blazor.</summary>
    public static AppIdentity SpamikB { get; } = new("SpamikB");

    public static IReadOnlyList<AppIdentity> All { get; } = [Spamik, SpamikB];

    /// <summary>Displayed name. It is not translated.</summary>
    public string Name { get; }

    public string DefaultDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);
}
