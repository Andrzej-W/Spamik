using DevExpress.Blazor;
using Spamik.Core.Model;
using SpamikB.Components;
using SpamikB.Services;

namespace SpamikB.Tests;

internal sealed class TableLayoutTests
{
    private static readonly TableColumn[] Columns =
    [
        new("Subject", "Subject", 300),
        new("ReceivedAt", "Received", 130) { SortIndex = 0, IsDescending = true },
        new("SpfOutcome", "SPF result", 90) { IsVisible = false },
    ];

    [Test]
    public void Table_without_a_saved_layout_has_the_default_one() =>
        Assert.That(TableLayout.Restore(Columns, saved: null), Is.EqualTo(Columns));

    [Test]
    public void Saved_layout_replaces_the_default_one()
    {
        var restored = TableLayout.Restore(
            Columns,
            [
                new ColumnLayout("Subject", IsVisible: false, 2, 250, SortIndex: 0, IsDescending: false),
                new ColumnLayout("ReceivedAt", IsVisible: true, 0, 0, SortIndex: null, IsDescending: false),
                new ColumnLayout("RemovedColumn", IsVisible: true, 1, 100, SortIndex: null, IsDescending: false),
            ]);

        Assert.That(restored, Is.EqualTo(new[]
        {
            Columns[0] with { IsVisible = false, Position = 2, Width = 250, SortIndex = 0 },
            Columns[1] with { Position = 0, SortIndex = null, IsDescending = false },
            Columns[2] with { Position = 2 },
        }));
    }

    [Test]
    public void Layout_of_the_table_is_read_and_restored_without_changes()
    {
        GridPersistentLayoutColumn[] columns =
        [
            new()
            {
                FieldName = "ReceivedAt",
                Visible = true,
                VisibleIndex = 0,
                Width = "151.6px",
                SortIndex = 1,
                SortOrder = GridColumnSortOrder.Descending,
            },
            new() { FieldName = "Subject", Visible = false, VisibleIndex = 1, Width = "20%", SortIndex = -1 },
        ];
        var layout = new GridPersistentLayout { Columns = new GridPersistentLayoutCollection<GridPersistentLayoutColumn>(columns) };

        var saved = TableLayout.Read(Columns, layout);

        Assert.That(saved, Is.EqualTo(new[]
        {
            new ColumnLayout("Subject", IsVisible: false, 1, 300, SortIndex: null, IsDescending: false),
            new ColumnLayout("ReceivedAt", IsVisible: true, 0, 152, SortIndex: 1, IsDescending: true),
            new ColumnLayout("SpfOutcome", IsVisible: false, 2, 90, SortIndex: null, IsDescending: false),
        }));
        Assert.That(TableLayout.Restore(Columns, saved).Select(column => column.Position), Is.EqualTo(new int?[] { 1, 0, 2 }));
    }
}
