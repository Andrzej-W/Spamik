using System.Windows.Forms;
using Spamik.Shared.Services;
using SpamikB.Services;

namespace SpamikB;

internal static class Program
{
    [STAThread]
    private static void Main(string[] arguments)
    {
        // This must be the first call. In the dark mode, setting the color mode processes messages when another instance
        // is running. This creates a hidden window, and then the mode of handling exceptions cannot be changed.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);

        // The common code returns to this thread through the context, which would otherwise appear with the first control.
        using var context = new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(context);

        using var userInterface = new BlazorInterface();
        using var application = new TrayApplication(AppIdentity.SpamikB, userInterface);
        Application.ThreadException += (_, e) => application.ReportError(e.Exception);

        // The start is a part of the message loop, so that its errors are reported like all others.
        context.Post(
            _ =>
            {
                if (!application.Start(arguments))
                {
                    userInterface.Shutdown();
                }
            },
            null);
        Application.Run();
        userInterface.CloseWindow();
    }
}
