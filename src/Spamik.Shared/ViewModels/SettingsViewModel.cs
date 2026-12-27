using System.Reflection;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Security;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Settings page. Every change takes effect at once.</summary>
[GenerateViewModel]
internal sealed partial class SettingsViewModel
{
    /// <summary>The list does not accept an empty value, which it displays as nothing selected.</summary>
    private const string WindowsLanguage = "windows";

    private readonly AppServices services;
    private readonly IDialogs dialogs;
    private readonly Action restart;
    private readonly UiThread thread = new();

    public SettingsViewModel(AppServices services, IDialogs dialogs, Action restart)
    {
        this.services = services;
        this.dialogs = dialogs;
        this.restart = restart;

        services.Settings.Changed += (_, _) => thread.Post(RaiseAll);
        services.Vault.StateChanged += (_, _) => thread.Post(RaiseAll);
    }

    public static IReadOnlyList<Option<string>> Languages { get; } =
    [
        new(WindowsLanguage, Strings.LanguageOfWindows),
        new(InterfaceLanguage.English, "English"),
        new(InterfaceLanguage.Polish, "polski"),
    ];

    public static IReadOnlyList<Option<InterfaceTheme>> Themes { get; } =
    [
        new(InterfaceTheme.Windows, Strings.ThemeOfWindows),
        new(InterfaceTheme.Dark, Strings.ThemeDark),
        new(InterfaceTheme.Light, Strings.ThemeLight),
    ];

    public static IReadOnlyList<Option<int>> CheckIntervals { get; } =
        [.. AppSettings.CheckIntervals.Select(minutes => new Option<int>(minutes, Labels.Format(Strings.Minutes, minutes)))];

    public static decimal MaxMessageAge => AppSettings.MaxMessageAge;

    public static string Version => Labels.Format(
        Strings.VersionText, Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "");

    public string DataFolder => services.Paths.Root;

    public bool IsAutostartEnabled
    {
        get => services.Autostart.IsEnabled;
        set
        {
            try
            {
                services.Autostart.SetEnabled(value);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                ShowError(Labels.Format(Strings.SaveFailed, exception.Message));
            }

            RaiseAll();
        }
    }

    public string Language
    {
        get => Current.Language ?? WindowsLanguage;
        set
        {
            if (value == Language)
            {
                return;
            }

            Update(settings => settings with { Language = value == WindowsLanguage ? null : value });
            Ask(Strings.ConfirmRestart, restart);
        }
    }

    public InterfaceTheme Theme
    {
        get => Current.Theme;
        set => Update(settings => settings with { Theme = value });
    }

    public int CheckInterval
    {
        get => Current.CheckIntervalMinutes;
        set => Update(settings => settings with { CheckIntervalMinutes = value });
    }

    public decimal MessageAge
    {
        get => Current.MessageAgeDays;
        set => Update(settings => settings with { MessageAgeDays = (int)value });
    }

    public bool DeleteSpam
    {
        get => Current.DeleteSpam;
        set => Update(settings => settings with { DeleteSpam = value });
    }

    public bool UsesTrash
    {
        get => Current.DeletionMode == DeletionMode.Trash;
        set
        {
            if (value)
            {
                Update(settings => settings with { DeletionMode = DeletionMode.Trash });
            }
        }
    }

    public bool DeletesPermanently
    {
        get => !UsesTrash;
        set
        {
            if (value && !DeletesPermanently)
            {
                Ask(
                    Strings.ConfirmPermanentDeletion,
                    () => Update(settings => settings with { DeletionMode = DeletionMode.Permanent }));
            }
        }
    }

    public string PasswordStatus => services.Vault.State switch
    {
        VaultState.NotConfigured => Strings.PasswordNotSet,
        VaultState.Locked => Strings.PasswordLocked,
        _ => Strings.PasswordSet,
    };

    private AppSettings Current => services.Settings.Current;

    [GenerateCommand]
    private async void ChangePassword() => await dialogs.ShowAsync(new PasswordViewModel(PasswordTask.Change, services, dialogs));

    private bool CanChangePassword() => services.Vault.State == VaultState.Unlocked;

    [GenerateCommand]
    private async void ResetPassword() => await dialogs.ShowAsync(new PasswordViewModel(PasswordTask.Reset, services, dialogs));

    private bool CanResetPassword() => services.Vault.State != VaultState.NotConfigured;

    [GenerateCommand]
    private void OpenDataFolder() => dialogs.Open(DataFolder);

    /// <summary>Displays a question after the control has finished its update. A no restores the displayed values.</summary>
    private void Ask(string question, Action accept) => thread.PostLater(() => AskNow(question, accept));

    private async void AskNow(string question, Action accept)
    {
        if (await dialogs.ConfirmAsync(question))
        {
            accept();
        }
        else
        {
            RaiseAll();
        }
    }

    private async void ShowError(string message) => await dialogs.ShowErrorAsync(message);

    private void Update(Func<AppSettings, AppSettings> change) => services.Settings.Update(change);

    private void RaiseAll() => PropertyChanged?.Invoke(this, new(null));
}
