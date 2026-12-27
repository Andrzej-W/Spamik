using DevExpress.Blazor;

namespace SpamikB.Components;

/// <summary>Column of a table with its default layout.</summary>
/// <param name="Name">Name of the displayed property. The saved layout refers to it.</param>
/// <param name="Caption">Displayed name.</param>
/// <param name="Width">Width in device-independent units.</param>
public sealed record TableColumn(string Name, string Caption, int Width)
{
    public bool IsVisible { get; init; } = true;

    /// <summary>Position among visible columns, or <see langword="null"/> for the order of definition.</summary>
    public int? Position { get; init; }

    /// <summary>Position among sorted columns, or <see langword="null"/> when the table is not sorted by this column.</summary>
    public int? SortIndex { get; init; }

    public bool IsDescending { get; init; }

    /// <summary>Property used for sorting, when it is not the displayed one.</summary>
    public string? SortProperty { get; init; }

    /// <summary>Format of dates and numbers.</summary>
    public string? Format { get; init; }

    internal GridColumnSortOrder SortOrder => SortIndex is null ? GridColumnSortOrder.None
        : IsDescending ? GridColumnSortOrder.Descending
        : GridColumnSortOrder.Ascending;
}
