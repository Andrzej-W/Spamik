using Spamik.Core.Storage;

namespace Spamik.Shared.Services;

/// <summary>
/// Starts the application after the user signs in, using a shortcut in the Startup folder. The registry is not used.
/// </summary>
/// <param name="settings">Settings with the user's decision about the shared shortcut.</param>
/// <param name="identity">Application to start.</param>
/// <param name="userFolder">Startup folder of the current user.</param>
/// <param name="sharedFolder">Startup folder of all users, where only an administrator can write.</param>
internal sealed class AutostartService(SettingsStore settings, AppIdentity identity, string userFolder, string sharedFolder)
{
    private readonly string userShortcut = Path.Combine(userFolder, $"{identity.Name}.lnk");
    private readonly string sharedShortcut = Path.Combine(sharedFolder, $"{identity.Name}.lnk");

    public AutostartService(SettingsStore settings, AppIdentity identity)
        : this(
            settings,
            identity,
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup))
    {
    }

    public bool IsEnabled =>
        File.Exists(userShortcut) || (File.Exists(sharedShortcut) && !settings.Current.IgnoreSharedAutostart);

    public void SetEnabled(bool value)
    {
        var isShared = File.Exists(sharedShortcut);
        settings.Update(current => current with { IgnoreSharedAutostart = isShared && !value });
        if (!value)
        {
            if (File.Exists(userShortcut))
            {
                File.Delete(userShortcut);
            }
        }
        else if (!isShared)
        {
            Directory.CreateDirectory(userFolder);
            ShellShortcut.Create(
                userShortcut, Environment.ProcessPath!, StartupOptions.AutostartArgument, identity.Name);
        }
    }
}
