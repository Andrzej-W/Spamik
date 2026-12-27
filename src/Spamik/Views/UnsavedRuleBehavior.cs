using System.Windows;
using DevExpress.Mvvm.UI.Interactivity;
using DevExpress.Xpf.Grid;
using Spamik.Shared.ViewModels;

namespace Spamik.Views;

/// <summary>Asks about an unsaved rule before another row is selected. The old row stays selected when the user says no.</summary>
internal sealed class UnsavedRuleBehavior : Behavior<TableView>
{
    public static readonly DependencyProperty EditorProperty = DependencyProperty.Register(
        nameof(Editor), typeof(RuleEditorViewModel), typeof(UnsavedRuleBehavior));

    /// <summary>The table reports the same change more than once, but the question must be displayed only once.</summary>
    private bool isAsking;

    public RuleEditorViewModel? Editor
    {
        get => (RuleEditorViewModel?)GetValue(EditorProperty);
        set => SetValue(EditorProperty, value);
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.FocusedRowHandleChanging += OnRowChanging;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.FocusedRowHandleChanging -= OnRowChanging;
        base.OnDetaching();
    }

    private void OnRowChanging(object sender, FocusedRowHandleChangingEventArgs e)
    {
        if (Editor is not { HasChanges: true } editor || e.NewRowHandle == e.OldRowHandle)
        {
            return;
        }

        var requestedRow = AssociatedObject.Grid.GetRow(e.NewRowHandle);
        e.NewRowHandle = e.OldRowHandle;
        if (!isAsking)
        {
            // The question opens a window, which is not safe while the table is still processing the click.
            isAsking = true;
            Dispatcher.BeginInvoke(() => Ask(editor, requestedRow));
        }
    }

    private async void Ask(RuleEditorViewModel editor, object? requestedRow)
    {
        try
        {
            if (await editor.ConfirmDiscardAsync() && requestedRow is not null)
            {
                AssociatedObject.Grid.CurrentItem = requestedRow;
            }
        }
        finally
        {
            isAsking = false;
        }
    }
}
