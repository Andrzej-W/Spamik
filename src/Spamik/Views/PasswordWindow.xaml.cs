using DevExpress.Xpf.Core;
using Spamik.Shared.ViewModels;

namespace Spamik.Views;

internal sealed partial class PasswordWindow : ThemedWindow
{
    public PasswordWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => (DataContext is PasswordViewModel { AsksForCurrent: true } ? CurrentPassword : NewPassword).Focus();
    }
}
