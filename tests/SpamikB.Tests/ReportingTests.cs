using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Spamik.Shared.Resources;
using SpamikB.Components;

namespace SpamikB.Tests;

/// <summary>Errors in components must reach the message loop, because Blazor writes them only to the console of the browser.</summary>
internal sealed class ReportingTests
{
    [Test]
    public async Task Content_with_an_error_can_be_displayed_again()
    {
        await using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddDevExpressBlazor();
        var errors = new Queue<Exception>([new InvalidOperationException("Broken page")]);
        var boundary = context.Render<ReportingBoundary>(parameters => parameters.AddChildContent(
            builder => builder.AddContent(0, errors.TryDequeue(out var error) ? throw error : "Page")));
        Assert.That(boundary.Markup, Does.Contain(Strings.DisplayFailed));

        await boundary.InvokeAsync(boundary.Instance.Recover);

        Assert.That(boundary.Markup, Is.EqualTo("Page"));
    }

    [Test]
    public void Reported_error_is_thrown_by_the_message_loop()
    {
        var loop = new MessageLoop();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(loop);
        try
        {
            ViewComponent.Report(new InvalidOperationException("Broken page"));
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        Assert.That(loop.Run, Throws.InvalidOperationException.With.Message.EqualTo("Broken page"));
    }

    /// <summary>Executes posted actions later, like the message loop of the application.</summary>
    private sealed class MessageLoop : SynchronizationContext
    {
        private readonly Queue<Action> actions = [];

        public override void Post(SendOrPostCallback d, object? state) => actions.Enqueue(() => d(state));

        public void Run()
        {
            while (actions.TryDequeue(out var action))
            {
                action();
            }
        }
    }
}
