using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;

namespace Spamik.Core.Storage;

/// <summary>
/// Reads and writes one JSON file in a way that survives a power failure. New content goes to "*.json.new" and
/// is flushed to the disk, the current file becomes "*.json.bak" and only then the new file takes its name.
/// </summary>
internal sealed partial class JsonFile<T>(string path, JsonTypeInfo<T> typeInfo, ILogger logger)
    where T : class
{
    private readonly string newPath = path + ".new";
    private readonly string backupPath = path + ".bak";
    private readonly Lock gate = new();

    /// <summary>Returns the stored value, or <see langword="null"/> when there is no readable file.</summary>
    public T? Load()
    {
        lock (gate)
        {
            if (File.Exists(path))
            {
                if (TryRead(path) is { } current)
                {
                    return current;
                }

                // Keep the damaged file for analysis, because the next save would replace it.
                File.Move(path, $"{path}.damaged", overwrite: true);
                LogDamaged(Path.GetFileName(path));
            }

            // The file is missing when the power failed between the two renames. The new file is complete then.
            foreach (var candidate in new[] { newPath, backupPath })
            {
                if (File.Exists(candidate) && TryRead(candidate) is { } recovered)
                {
                    File.Copy(candidate, path, overwrite: true);
                    LogRecovered(Path.GetFileName(path), Path.GetFileName(candidate));
                    return recovered;
                }
            }

            return null;
        }
    }

    public void Save(T value)
    {
        lock (gate)
        {
            using (var stream = new FileStream(newPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, typeInfo);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(path))
            {
                File.Move(path, backupPath, overwrite: true);
            }

            File.Move(newPath, path);
        }
    }

    public void Delete()
    {
        lock (gate)
        {
            foreach (var file in new[] { path, newPath, backupPath })
            {
                File.Delete(file);
            }
        }
    }

    private T? TryRead(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            return JsonSerializer.Deserialize(stream, typeInfo);
        }
        catch (JsonException exception)
        {
            LogUnreadable(exception, Path.GetFileName(file));
            return null;
        }
    }

    [LoggerMessage(LogLevel.Error, "File {File} is damaged; it was kept with the .damaged extension")]
    private partial void LogDamaged(string file);

    [LoggerMessage(LogLevel.Warning, "File {File} was recovered from {Source}")]
    private partial void LogRecovered(string file, string source);

    [LoggerMessage(LogLevel.Error, "File {File} does not contain valid data")]
    private partial void LogUnreadable(Exception exception, string file);
}
