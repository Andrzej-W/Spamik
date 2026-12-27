namespace Spamik.Core.Storage;

/// <summary>Locations of all files written by the application.</summary>
internal sealed class DataPaths
{
    public DataPaths(string root)
    {
        Root = Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string Settings => Path.Combine(Root, "settings.json");

    public string Rules => Path.Combine(Root, "rules.json");

    public string Statistics => Path.Combine(Root, "statistics.json");

    public string History => Path.Combine(Root, "history.json");

    public string Logs => Path.Combine(Root, "logs");

    public string Mailbox(Guid accountId) => Path.Combine(Root, $"mailbox-{accountId:N}.json");
}
