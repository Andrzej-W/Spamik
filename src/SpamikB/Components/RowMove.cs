namespace SpamikB.Components;

/// <summary>Move of a table row, made by the user with the mouse.</summary>
/// <param name="Row">The dragged row.</param>
/// <param name="Target">The row next to the new place, or <see langword="null"/> for the end of the table.</param>
/// <param name="IsAfter">The new place is below the target, not above it.</param>
public sealed record RowMove(object Row, object? Target, bool IsAfter);
