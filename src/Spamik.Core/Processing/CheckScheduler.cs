using Microsoft.Extensions.Logging;
using Spamik.Core.Security;
using Spamik.Core.Storage;

namespace Spamik.Core.Processing;

/// <summary>Starts a check at regular intervals, regardless of whether the window is open.</summary>
internal sealed partial class CheckScheduler(
    SpamChecker checker, SettingsStore settings, KeyVault vault, TimeProvider time, ILogger<CheckScheduler> logger)
    : IAsyncDisposable
{
    private readonly CancellationTokenSource stop = new();
    private Task? loop;

    /// <summary>Starts the first check immediately.</summary>
    public void Start() => loop ??= Task.Run(() => RunAsync(stop.Token));

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync().ConfigureAwait(false);
        if (loop is not null)
        {
            await loop.ConfigureAwait(false);
        }

        stop.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        // A short tick makes a changed interval and an unlocked vault take effect without waiting for the whole period.
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5), time);
        try
        {
            do
            {
                if (IsDue())
                {
                    await CheckAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            // The application is closing.
        }
    }

    private bool IsDue() =>
        vault.State == VaultState.Unlocked
        && !checker.IsRunning
        && settings.Current.Accounts.Any(account => account.IsActive)
        && (checker.LastFinishedAt is not { } last
            || (time.GetLocalNow() - last).Duration() >= TimeSpan.FromMinutes(settings.Current.CheckIntervalMinutes));

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await checker.CheckAsync(CheckScope.NewMessages, cancellationToken).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // The loop has to survive any error, for example a full disk.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogFailed(exception);
            await Task.Delay(TimeSpan.FromMinutes(1), time, cancellationToken).ConfigureAwait(false);
        }
    }

    [LoggerMessage(LogLevel.Error, "The scheduled check failed")]
    private partial void LogFailed(Exception exception);
}
