using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Spamik.Shared.Services;

/// <summary>Writes diagnostic messages to a file of a limited size. Mail data is never logged.</summary>
internal sealed class FileLog : ILoggerFactory
{
    private const long MaxLength = 1024 * 1024;

    private readonly string path;
    private readonly string previousPath;
    private readonly Lock gate = new();

    public FileLog(string folder)
    {
        Directory.CreateDirectory(folder);
        path = Path.Combine(folder, "spamik.log");
        previousPath = Path.Combine(folder, "spamik.previous.log");
    }

    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

    public void Dispose()
    {
        // The file is open only while a message is being written.
    }

    private void Write(string category, LogLevel level, string message, Exception? exception)
    {
        var line = string.Create(
            CultureInfo.InvariantCulture, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} {level} {category}: {message}");
        lock (gate)
        {
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length > MaxLength)
                {
                    File.Move(path, previousPath, overwrite: true);
                }

                File.AppendAllText(
                    path, line + Environment.NewLine + (exception is null ? "" : exception + Environment.NewLine), Encoding.UTF8);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // A problem with the log must not stop the application.
            }
        }
    }

    private sealed class Logger(FileLog log, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Information and < LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                log.Write(category[(category.LastIndexOf('.', StringComparison.Ordinal) + 1)..], logLevel, formatter(state, exception), exception);
            }
        }
    }
}
