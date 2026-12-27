namespace Spamik.Shared.Services;

/// <summary>Command line arguments.</summary>
/// <param name="IsAutostart">Windows started the application after the user signed in.</param>
/// <param name="ShowsWindow">Opens the window at once. Used when the application restarts itself.</param>
/// <param name="IsExitRequest">Closes the running instance. Used by the installer.</param>
/// <param name="DataFolder">Folder with all files of the application.</param>
internal sealed record StartupOptions(bool IsAutostart, bool ShowsWindow, bool IsExitRequest, string DataFolder)
{
    public const string AutostartArgument = "--autostart";
    public const string ShowArgument = "--show";
    public const string ExitArgument = "--exit";
    public const string DataArgument = "--data";

    public static StartupOptions Parse(string[] arguments, string defaultDataFolder)
    {
        var dataIndex = Array.IndexOf(arguments, DataArgument);
        return new StartupOptions(
            arguments.Contains(AutostartArgument),
            arguments.Contains(ShowArgument),
            arguments.Contains(ExitArgument),
            dataIndex >= 0 && dataIndex + 1 < arguments.Length ? arguments[dataIndex + 1] : defaultDataFolder);
    }
}
