using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Spamik.Core.Tests;

/// <summary>A small IMAP server on the local computer that supports the commands needed by the application.</summary>
internal sealed partial class FakeImapServer : IAsyncDisposable
{
    public const string UserName = "user@example.com";
    public const string Password = "pass word\"1";

    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stop = new();
    private readonly Lock gate = new();
    private readonly List<string> commands = [];
    private readonly Task loop;

    public FakeImapServer(string capabilities = "UIDPLUS MOVE SPECIAL-USE", int port = 0)
    {
        listener = new TcpListener(IPAddress.Loopback, port);
        Capabilities = $"IMAP4rev1 {capabilities}";
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        loop = AcceptAsync();
    }

    public int Port { get; }

    public string Capabilities { get; }

    /// <summary>Folders by their name in the form used by the protocol (modified UTF-7).</summary>
    public Dictionary<string, FakeFolder> Folders { get; } = new()
    {
        ["INBOX"] = new FakeFolder(),
        ["Spam"] = new FakeFolder { Attributes = @"\Junk" },
        ["Trash"] = new FakeFolder { Attributes = @"\Trash" },
    };

    /// <summary>Commands starting with this text are rejected.</summary>
    public string? RejectedCommand { get; set; }

    public IReadOnlyList<string> Commands
    {
        get
        {
            lock (gate)
            {
                return [.. commands];
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        listener.Stop();
        await loop;
        listener.Dispose();
        stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        var sessions = new List<Task>();
        try
        {
            while (true)
            {
                sessions.Add(ServeAsync(await listener.AcceptTcpClientAsync(stop.Token)));
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            await Task.WhenAll(sessions);
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using var ownedClient = client;
        try
        {
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.Latin1);
            await WriteAsync(stream, $"* OK [CAPABILITY {Capabilities}] ready\r\n");
            FakeFolder? selected = null;
            while (await reader.ReadLineAsync(stop.Token) is { } line && line.Contains(' ', StringComparison.Ordinal))
            {
                var separator = line.IndexOf(' ', StringComparison.Ordinal);
                var tag = line[..separator];
                var command = line[(separator + 1)..];
                string response;
                lock (gate)
                {
                    commands.Add(command);
                    response = RejectedCommand is { } rejected && command.StartsWith(rejected, StringComparison.OrdinalIgnoreCase)
                        ? "NO [CANNOT] rejected\r\n"
                        : Execute(command, ref selected);
                }

                // The last line of a response carries the tag of the command.
                var last = response.LastIndexOf("\r\n", response.Length - 3, StringComparison.Ordinal);
                await WriteAsync(stream, last < 0 ? $"{tag} {response}" : $"{response[..(last + 2)]}{tag} {response[(last + 2)..]}");
                if (command == "LOGOUT")
                {
                    return;
                }
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException)
        {
            // The client or the test has ended.
        }
    }

    private async Task WriteAsync(NetworkStream stream, string text) =>
        await stream.WriteAsync(Encoding.Latin1.GetBytes(text), stop.Token);

    private string Execute(string command, ref FakeFolder? selected)
    {
        var words = Tokens().Matches(command).Select(match => Unquote(match.Value)).ToList();
        var name = words[0].ToUpperInvariant();
        switch (name)
        {
            case "CAPABILITY":
                return $"* CAPABILITY {Capabilities}\r\nOK done\r\n";
            case "LOGIN":
                return words[1] == UserName && words[2] == Password
                    ? $"OK [CAPABILITY {Capabilities}] done\r\n"
                    : "NO [AUTHENTICATIONFAILED] wrong password\r\n";
            case "LIST":
                return List(words[^1]);
            case "SELECT" or "EXAMINE":
                if (!Folders.TryGetValue(words[1], out selected))
                {
                    return "NO [NONEXISTENT] no such folder\r\n";
                }

                return $"* {selected.Messages.Count} EXISTS\r\n* 0 RECENT\r\n* FLAGS (\\Deleted \\Seen)\r\n"
                    + $"* OK [PERMANENTFLAGS (\\Deleted \\Seen)]\r\n* OK [UIDVALIDITY {selected.UidValidity}]\r\n"
                    + $"OK [{(name == "SELECT" ? "READ-WRITE" : "READ-ONLY")}] done\r\n";
            case "EXPUNGE":
                return Expunge(selected!, null) + "OK done\r\n";
            case "UID":
                return ExecuteForMessages(command, words[1..], selected!, byUid: true);
            case "SEARCH" or "STORE" or "COPY" or "MOVE":
                return ExecuteForMessages(command, words, selected!, byUid: false);
            case "LOGOUT":
                return "* BYE\r\nOK done\r\n";
            case "NOOP" or "CLOSE" or "UNSELECT":
                return "OK done\r\n";
            default:
                return "BAD unknown command\r\n";
        }
    }

    private string List(string pattern)
    {
        var useMarks = Capabilities.Contains("SPECIAL-USE", StringComparison.Ordinal);
        var lines = Folders
            .Where(folder => pattern is "*" or "%" || folder.Key == pattern)
            .Select(folder => $"* LIST ({(useMarks ? folder.Value.Attributes : "")}) \".\" \"{folder.Key}\"\r\n");
        return string.Concat(pattern.Length == 0 ? ["* LIST (\\Noselect) \".\" \"\"\r\n"] : lines) + "OK done\r\n";
    }

    private string ExecuteForMessages(string command, List<string> words, FakeFolder folder, bool byUid)
    {
        if (words[0] == "SEARCH")
        {
            var found = Search(words, folder)
                .Select(message => byUid ? message.Uid : (uint)folder.Messages.IndexOf(message) + 1);
            return $"* SEARCH {string.Join(' ', found)}\r\nOK done\r\n";
        }

        var messages = Find(folder, words[1], byUid);
        switch (words[0])
        {
            case "FETCH":
                return Fetch(command, messages, folder);
            case "STORE":
                messages.ForEach(message => message.IsDeleted = words[2][0] == '+');
                return "OK done\r\n";
            case "EXPUNGE":
                return Expunge(folder, messages) + "OK done\r\n";
            case "MOVE":
                return Copy(messages, words[2], "* OK") + Expunge(folder, messages, force: true) + "OK done\r\n";
            case "COPY":
                return Copy(messages, words[2], "OK");
            default:
                return "BAD unknown command\r\n";
        }
    }

    private static List<FakeMessage> Search(List<string> words, FakeFolder folder)
    {
        var found = folder.Messages.ToList();
        for (var index = 1; index < words.Count; index++)
        {
            var isNegated = words[index] == "NOT";
            index += isNegated ? 1 : 0;
            Predicate<FakeMessage> condition;
            switch (words[index])
            {
                case "DELETED":
                    condition = message => message.IsDeleted;
                    break;
                case "UID":
                    var selected = Find(folder, words[++index], byUid: true);
                    condition = selected.Contains;
                    break;
                case "SINCE":
                    var since = DateTime.ParseExact(words[++index], "d-MMM-yyyy", CultureInfo.InvariantCulture);
                    condition = message => message.ReceivedAt.Date >= since;
                    break;
                default:
                    throw new NotSupportedException(words[index]);
            }

            found.RemoveAll(message => condition(message) == isNegated);
        }

        return found;
    }

    private string Copy(List<FakeMessage> messages, string folder, string prefix)
    {
        if (!Folders.TryGetValue(folder, out var target))
        {
            return "NO [TRYCREATE] no such folder\r\n";
        }

        var copies = messages.ConvertAll(message => target.Add(message.Headers, message.ReceivedAt));
        return Capabilities.Contains("UIDPLUS", StringComparison.Ordinal)
            ? $"{prefix} [COPYUID {target.UidValidity} {Join(messages)} {Join(copies)}] done\r\n"
            : $"{prefix} done\r\n";
    }

    private static string Join(IEnumerable<FakeMessage> messages) => string.Join(',', messages.Select(message => message.Uid));

    private static string Fetch(string command, List<FakeMessage> messages, FakeFolder folder)
    {
        if (!command.Contains("BODY.PEEK[HEADER.FIELDS (", StringComparison.OrdinalIgnoreCase))
        {
            return "BAD this request would mark messages as read\r\n";
        }

        var response = new StringBuilder();
        foreach (var message in messages)
        {
            var date = message.ReceivedAt.ToString("dd-MMM-yyyy HH:mm:ss zzz", CultureInfo.InvariantCulture);
            var headers = $"{message.Headers}\r\n";
            response
                .Append(CultureInfo.InvariantCulture, $"* {folder.Messages.IndexOf(message) + 1} FETCH (UID {message.Uid} ")
                .Append(CultureInfo.InvariantCulture, $"INTERNALDATE \"{date.Remove(date.Length - 3, 1)}\" ")
                .Append(CultureInfo.InvariantCulture, $"BODY[HEADER.FIELDS (FROM)] {{{headers.Length}}}\r\n{headers})\r\n");
        }

        return response.Append("OK done\r\n").ToString();
    }

    private static string Expunge(FakeFolder folder, List<FakeMessage>? scope, bool force = false)
    {
        var response = new StringBuilder();
        foreach (var message in folder.Messages
            .Where(message => (force || message.IsDeleted) && (scope is null || scope.Contains(message))).ToList())
        {
            response.Append(CultureInfo.InvariantCulture, $"* {folder.Messages.IndexOf(message) + 1} EXPUNGE\r\n");
            folder.Messages.Remove(message);
        }

        return response.ToString();
    }

    private static List<FakeMessage> Find(FakeFolder folder, string set, bool byUid)
    {
        var ranges = set.Split(',').Select(range => range.Split(':'))
            .Select(range => (First: uint.Parse(range[0], CultureInfo.InvariantCulture), Last: uint.Parse(range[^1], CultureInfo.InvariantCulture)))
            .ToList();
        return [.. folder.Messages.Where((message, index) =>
        {
            var number = byUid ? message.Uid : (uint)index + 1;
            return ranges.Exists(range => number >= range.First && number <= range.Last);
        })];
    }

    private static string Unquote(string token) => token.StartsWith('"', StringComparison.Ordinal)
        ? token[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal).Replace(@"\\", @"\", StringComparison.Ordinal)
        : token;

    [GeneratedRegex(""" "(?:[^"\\]|\\.)*"|\([^)]*\)|[^\s"()]+""", RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Tokens();
}

internal sealed class FakeFolder
{
    private uint lastUid = 100;

    public string Attributes { get; init; } = "";

    public uint UidValidity { get; set; } = 1;

    public List<FakeMessage> Messages { get; } = [];

    /// <param name="headers">Header lines, one character per byte.</param>
    /// <param name="receivedAt">Value of INTERNALDATE.</param>
    public FakeMessage Add(string headers, DateTimeOffset receivedAt)
    {
        var message = new FakeMessage(++lastUid, headers, receivedAt);
        Messages.Add(message);
        return message;
    }
}

internal sealed class FakeMessage(uint uid, string headers, DateTimeOffset receivedAt)
{
    public uint Uid { get; } = uid;

    public string Headers { get; } = headers;

    public DateTimeOffset ReceivedAt { get; } = receivedAt;

    public bool IsDeleted { get; set; }
}
