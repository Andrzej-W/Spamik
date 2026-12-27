using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Spamik.Core.Model;
using Spamik.Core.Statistics;

namespace Spamik.Core.Storage;

[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(RuleBook))]
[JsonSerializable(typeof(StatisticsFile))]
[JsonSerializable(typeof(EncryptedFile))]
[JsonSerializable(typeof(MailCache))]
[JsonSerializable(typeof(IReadOnlyList<DeletedMessage>), TypeInfoPropertyName = "History")]
[JsonSerializable(typeof(Dictionary<int, Dictionary<string, DateOnly>>), TypeInfoPropertyName = "RegisteredMatches")]
internal sealed partial class StoreJsonContext : JsonSerializerContext
{
    /// <summary>Settings for files: readable, with national characters kept as they are.</summary>
    public static StoreJsonContext Files { get; } = new(CreateOptions(writeIndented: true));

    /// <summary>Settings for data that is encrypted before it is written.</summary>
    public static StoreJsonContext Compact { get; } = new(CreateOptions(writeIndented: false));

    private static JsonSerializerOptions CreateOptions(bool writeIndented) => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = writeIndented,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };
}

/// <summary>File whose whole content is encrypted.</summary>
internal sealed record EncryptedFile(string Data);
