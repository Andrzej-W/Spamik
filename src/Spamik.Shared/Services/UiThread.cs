namespace Spamik.Shared.Services;

/// <summary>Runs code on the user interface thread, which is the thread that created the object.</summary>
internal sealed class UiThread
{
    /// <summary>Tests run without any message loop. All actions are then executed at once.</summary>
    private readonly SynchronizationContext? context = SynchronizationContext.Current;

    private readonly int threadId = Environment.CurrentManagedThreadId;

    /// <summary>
    /// Runs an action: at once when called from the user interface thread, otherwise in the background,
    /// so that a mail check never waits for the interface.
    /// </summary>
    public void Post(Action action)
    {
        if (Environment.CurrentManagedThreadId == threadId)
        {
            action();
        }
        else
        {
            PostLater(action);
        }
    }

    /// <summary>Runs an action after the code that the thread is executing now.</summary>
    public void PostLater(Action action)
    {
        if (context is null)
        {
            action();
        }
        else
        {
            context.Post(static state => ((Action)state!)(), action);
        }
    }
}
