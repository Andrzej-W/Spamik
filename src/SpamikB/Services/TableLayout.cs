using DevExpress.Blazor;
using Spamik.Core.Model;
using SpamikB.Components;

namespace SpamikB.Services;

/// <summary>Converts layouts of tables between the settings of the application and the DevExpress library.</summary>
internal static class TableLayout
{
    /// <summary>
    /// Returns the columns with the layout chosen by the user. Columns added in a newer version of the application
    /// are not in the saved layout and keep their defaults.
    /// </summary>
    public static IReadOnlyList<TableColumn> Restore(IReadOnlyList<TableColumn> columns, IReadOnlyList<ColumnLayout>? saved)
    {
        if (saved is null)
        {
            return columns;
        }

        var layouts = saved.ToDictionary(layout => layout.Name);
        return
        [
            .. columns.Select((column, index) => layouts.TryGetValue(column.Name, out var layout)
                ? column with
                {
                    IsVisible = layout.IsVisible,
                    Position = layout.Position,
                    Width = layout.Width > 0 ? (int)layout.Width : column.Width,
                    SortIndex = layout.SortIndex,
                    IsDescending = layout.IsDescending,
                }
                : column with { Position = index, SortIndex = null }),
        ];
    }

    /// <summary>Returns the current layout of a table in the form saved in the settings.</summary>
    public static IReadOnlyList<ColumnLayout> Read(IReadOnlyList<TableColumn> columns, GridPersistentLayout layout)
    {
        var current = layout.Columns.OfType<GridPersistentLayoutColumn>()
            .Where(column => column.FieldName is not null)
            .ToDictionary(column => column.FieldName);
        return
        [
            .. columns.Select((column, index) => current.TryGetValue(column.Name, out var state)
                ? new ColumnLayout(
                    column.Name,
                    state.Visible ?? true,
                    state.VisibleIndex ?? index,
                    PagePlacement.ParsePixels(state.Width) ?? column.Width,
                    state.SortIndex is >= 0 ? state.SortIndex : null,
                    state.SortOrder == GridColumnSortOrder.Descending)
                : new ColumnLayout(column.Name, column.IsVisible, index, column.Width, column.SortIndex, column.IsDescending)),
        ];
    }
}
