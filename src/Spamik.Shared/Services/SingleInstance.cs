using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Spamik.Shared.Services;

/// <summary>
/// Makes sure that only one instance works with a data folder, and passes requests to it from other instances.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private readonly Mutex mutex;
    private readonly EventWaitHandle showRequest;
    private readonly EventWaitHandle exitRequest;
    private readonly List<RegisteredWaitHandle> waits = [];

    public SingleInstance(string dataFolder)
    {
        var name = GetName(dataFolder);
        mutex = new Mutex(initiallyOwned: true, $@"Local\{name}", out var isNew);
        showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}.Show");
        exitRequest = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}.Exit");
        IsFirst = isNew;
    }

    public bool IsFirst { get; }

    /// <summary>Starts receiving requests. Both actions are called on a background thread.</summary>
    public void Listen(Action show, Action exit)
    {
        waits.Add(Register(showRequest, show));
        waits.Add(Register(exitRequest, exit));
    }

    public void RequestShow() => showRequest.Set();

    /// <summary>Asks the running instance to exit and waits until it does.</summary>
    public void RequestExit(TimeSpan timeout)
    {
        exitRequest.Set();

        // The running instance owns the mutex until the very end of its work.
        try
        {
            if (mutex.WaitOne(timeout))
            {
                mutex.ReleaseMutex();
            }
        }
        catch (AbandonedMutexException)
        {
            mutex.ReleaseMutex();
        }

        WaitForProcesses();
    }

    /// <summary>Must be called on the thread that created the object, because a mutex belongs to a thread.</summary>
    public void Dispose()
    {
        if (IsFirst)
        {
            mutex.ReleaseMutex();
        }

        foreach (var wait in waits)
        {
            wait.Unregister(null);
        }

        showRequest.Dispose();
        exitRequest.Dispose();
        mutex.Dispose();
    }

    /// <summary>The mutex is released a moment before the process ends, and only then its files can be replaced.</summary>
    private static void WaitForProcesses()
    {
        using var current = Process.GetCurrentProcess();
        foreach (var process in Process.GetProcessesByName(current.ProcessName))
        {
            using (process)
            {
                if (process.Id != current.Id && process.SessionId == current.SessionId)
                {
                    process.WaitForExit(TimeSpan.FromSeconds(3));
                }
            }
        }
    }

    private static RegisteredWaitHandle Register(EventWaitHandle request, Action action) =>
        ThreadPool.RegisterWaitForSingleObject(
            request, (_, _) => action(), null, Timeout.Infinite, executeOnlyOnce: false);

    /// <summary>
    /// Returns the same name for the same folder in all applications, so that two of them never work with one folder.
    /// </summary>
    internal static string GetName(string dataFolder)
    {
        var path = Path.GetFullPath(dataFolder);

        // Installers look for a mutex with the name of the application to find out whether it is running.
        var owner = AppIdentity.All.FirstOrDefault(
            application => path.Equals(application.DefaultDataFolder, StringComparison.OrdinalIgnoreCase));
        return owner?.Name
            ?? $"Spamik.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())), 0, 8)}";
    }
}
