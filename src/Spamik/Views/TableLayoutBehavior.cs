using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using DevExpress.Data;
using DevExpress.Mvvm.UI.Interactivity;
using DevExpress.Xpf.Grid;
using Spamik.Core.Model;
using Spamik.Core.Storage;

namespace Spamik.Views;

/// <summary>Remembers the order, visibility, width and sorting of table columns.</summary>
internal sealed class TableLayoutBehavior : Behavior<GridControl>
{
    public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(
        nameof(Settings), typeof(SettingsStore), typeof(TableLayoutBehavior));

    /// <summary>Everything that is saved. The table has no event about a change of its layout.</summary>
    private static readonly DependencyPropertyDescriptor[] LayoutProperties =
    [
        .. new[]
        {
            BaseColumn.ActualWidthProperty,
            BaseColumn.VisibleProperty,
            BaseColumn.VisibleIndexProperty,
            ColumnBase.SortIndexProperty,
            ColumnBase.SortOrderProperty,
        }.Select(property => DependencyPropertyDescriptor.FromProperty(property, typeof(GridColumn))),
    ];

    /// <summary>The width changes many times while the user drags the edge of a column.</summary>
    private readonly DispatcherTimer saving = new() { Interval = TimeSpan.FromSeconds(0.5) };

    private bool isRestored;

    public TableLayoutBehavior() => saving.Tick += (_, _) => Save();

    public SettingsStore? Settings
    {
        get => (SettingsStore?)GetValue(SettingsProperty);
        set => SetValue(SettingsProperty, value);
    }

    /// <summary>Name under which the layout is saved.</summary>
    public string TableName { get; set; } = "";

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Loaded += OnLoaded;
        AssociatedObject.IsVisibleChanged += OnIsVisibleChanged;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.Loaded -= OnLoaded;
        AssociatedObject.IsVisibleChanged -= OnIsVisibleChanged;
        base.OnDetaching();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!isRestored && Settings is not null)
        {
            isRestored = true;
            Restore(Settings);
            if (AssociatedObject.IsVisible)
            {
                Watch();
            }
        }
    }

    /// <summary>The table disappears when the user opens another page, hides the window or exits.</summary>
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!isRestored)
        {
            return;
        }

        if (AssociatedObject.IsVisible)
        {
            Watch();
        }
        else
        {
            StopWatching();
            Save();
        }
    }

    /// <summary>
    /// Saves every change soon, so that it is not lost when the application is stopped without closing its windows.
    /// </summary>
    private void Watch()
    {
        foreach (var column in AssociatedObject.Columns)
        {
            foreach (var property in LayoutProperties)
            {
                property.AddValueChanged(column, OnLayoutChanged);
            }
        }
    }

    /// <summary>Must be called for every hidden table, because watched columns are never released from memory.</summary>
    private void StopWatching()
    {
        foreach (var column in AssociatedObject.Columns)
        {
            foreach (var property in LayoutProperties)
            {
                property.RemoveValueChanged(column, OnLayoutChanged);
            }
        }
    }

    private void OnLayoutChanged(object? sender, EventArgs e)
    {
        saving.Stop();
        saving.Start();
    }

    private void Restore(SettingsStore settings)
    {
        if (!settings.Current.Tables.TryGetValue(TableName, out var layouts))
        {
            return;
        }

        // Columns added in a newer version of the application are not in the saved layout and keep their defaults.
        var saved = layouts
            .Select(layout => (Layout: layout, Column: AssociatedObject.Columns[layout.Name]))
            .Where(item => item.Column is not null)
            .ToList();
        foreach (var (layout, column) in saved.OrderBy(item => item.Layout.Position))
        {
            column.Visible = layout.IsVisible;
            column.VisibleIndex = layout.Position;
            if (layout.Width > 0)
            {
                column.Width = layout.Width;
            }
        }

        AssociatedObject.ClearSorting();
        foreach (var (layout, column) in saved.Where(item => item.Layout.SortIndex is not null).OrderBy(item => item.Layout.SortIndex))
        {
            AssociatedObject.SortInfo.Add(new GridSortInfo(
                column.FieldName, layout.IsDescending ? ListSortDirection.Descending : ListSortDirection.Ascending));
        }
    }

    private void Save()
    {
        saving.Stop();
        if (Settings is not { } settings)
        {
            return;
        }

        ColumnLayout[] layouts =
        [
            .. AssociatedObject.Columns.Select(column => new ColumnLayout(
                column.FieldName,
                column.Visible,
                column.VisibleIndex,
                Math.Round(column.ActualWidth),
                column.SortIndex >= 0 ? column.SortIndex : null,
                column.SortOrder == ColumnSortOrder.Descending)),
        ];
        if (settings.Current.Tables.TryGetValue(TableName, out var previous) && previous.SequenceEqual(layouts))
        {
            return;
        }

        settings.Update(current => current with
        {
            Tables = new Dictionary<string, IReadOnlyList<ColumnLayout>>(current.Tables) { [TableName] = layouts },
        });
    }
}
