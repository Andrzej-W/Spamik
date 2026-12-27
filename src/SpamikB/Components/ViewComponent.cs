using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using Microsoft.AspNetCore.Components;

namespace SpamikB.Components;

/// <summary>
/// Component that displays a view model. View models are internal, and parameters of a component must be public,
/// so view models are passed as cascading values.
/// </summary>
public abstract class ViewComponent : ComponentBase, IHandleEvent, IDisposable
{
    private readonly List<INotifyPropertyChanged> sources = [];

    /// <summary>
    /// Handles an event of the page. An unhandled exception would leave the page in an unknown state, so it goes
    /// to the message loop, which reports it like errors from all other parts of the application.
    /// </summary>
    [SuppressMessage("Design", "CA1031", Justification = "The message loop throws the exception again.")]
    [SuppressMessage("Design", "CA1033", Justification = "Only the renderer calls this method.")]
    async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem item, object? arg)
    {
        try
        {
            var task = item.InvokeAsync(arg);
            StateHasChanged();
            if (!task.IsCompletedSuccessfully)
            {
                await task;
                StateHasChanged();
            }
        }
        catch (Exception exception)
        {
            Report(exception);
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Throws an exception again in the message loop, which reports it.</summary>
    internal static void Report(Exception exception)
    {
        var error = ExceptionDispatchInfo.Capture(exception);
        SynchronizationContext.Current!.Post(_ => error.Throw(), null);
    }

    protected virtual void Dispose(bool disposing)
    {
        foreach (var source in sources)
        {
            source.PropertyChanged -= OnSourceChanged;
        }

        sources.Clear();
    }

    /// <summary>Displays every change of the object until the component is removed from the page.</summary>
    protected void Observe(INotifyPropertyChanged source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.PropertyChanged += OnSourceChanged;
        sources.Add(source);
    }

    /// <summary>Called after a change of an observed object. An empty name means that all properties have changed.</summary>
    protected virtual void OnSourceChanged(string? propertyName) => StateHasChanged();

    private void OnSourceChanged(object? sender, PropertyChangedEventArgs e) => OnSourceChanged(e.PropertyName);
}
