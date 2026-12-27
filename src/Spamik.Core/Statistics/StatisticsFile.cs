namespace Spamik.Core.Statistics;

/// <summary>Content of the statistics file.</summary>
internal sealed record StatisticsFile
{
    /// <summary>Number of matches by rule number and day.</summary>
    public Dictionary<int, Dictionary<DateOnly, int>> DailyCounts { get; init; } = [];

    /// <summary>Encrypted identifiers of messages that have already been counted, by rule number.</summary>
    public string? CountedMessages { get; init; }

    /// <summary>
    /// Rules changed or deleted while the data was locked. They still have to be removed from <see cref="CountedMessages"/>.
    /// </summary>
    public IReadOnlyList<int> RulesToForget { get; init; } = [];
}
