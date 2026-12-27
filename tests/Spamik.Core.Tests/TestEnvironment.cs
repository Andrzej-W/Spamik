using Microsoft.Extensions.Logging.Abstractions;
using Spamik.Core.Mail;
using Spamik.Core.Model;
using Spamik.Core.Processing;
using Spamik.Core.Rules;
using Spamik.Core.Security;
using Spamik.Core.Statistics;
using Spamik.Core.Storage;

namespace Spamik.Core.Tests;

/// <summary>All core services working on a temporary folder and a clock controlled by the test.</summary>
internal sealed class TestEnvironment : IDisposable
{
    public const string Password = "correct horse";

    private readonly bool ownsFolder;

    public TestEnvironment(string? folder = null, IUserDataProtector? protector = null, TestClock? clock = null)
    {
        ownsFolder = folder is null;
        Paths = new DataPaths(folder ?? Path.Combine(Path.GetTempPath(), $"spamik-test-{Guid.NewGuid():N}"));
        Clock = clock ?? new TestClock();
        Settings = new SettingsStore(Paths, NullLogger<SettingsStore>.Instance);
        Vault = new KeyVault(Settings, protector ?? new FakeProtector("this computer"), iterations: 1000);
        Statistics = new StatisticsStore(Paths, Vault, Clock, NullLogger<StatisticsStore>.Instance);
        Rules = new RuleStore(Paths, Statistics, Clock, NullLogger<RuleStore>.Instance);
        History = new HistoryStore(Paths, Vault, Clock, NullLogger<HistoryStore>.Instance);
        Caches = new MailCacheStore(Paths, Vault, NullLogger<MailCacheStore>.Instance);
        Checker = new SpamChecker(
            Settings, Vault, Rules, Statistics, History, Caches, new ImapConnector(), Clock, NullLogger<SpamChecker>.Instance);
    }

    public DataPaths Paths { get; }

    public TestClock Clock { get; }

    public SettingsStore Settings { get; }

    public KeyVault Vault { get; }

    public StatisticsStore Statistics { get; }

    public RuleStore Rules { get; }

    public HistoryStore History { get; }

    public MailCacheStore Caches { get; }

    public SpamChecker Checker { get; }

    /// <summary>Creates an environment with a password that is already set.</summary>
    public static TestEnvironment CreateUnlocked()
    {
        var environment = new TestEnvironment();
        environment.Vault.Create(Password);
        return environment;
    }

    /// <summary>Opens the same folder again, like a restarted application.</summary>
    public TestEnvironment Reopen(IUserDataProtector? protector = null) => new(Paths.Root, protector, Clock);

    public MailAccount AddAccount(int port, bool analyzeInbox = false, string password = FakeImapServer.Password)
    {
        var id = Guid.NewGuid();
        var account = new MailAccount
        {
            Id = id,
            Name = "Test",
            Host = "127.0.0.1",
            Port = port,
            Security = ConnectionSecurity.None,
            UserName = FakeImapServer.UserName,
            Secret = Vault.EncryptText(password, SpamChecker.GetSecretPurpose(id)),
            AnalyzeInbox = analyzeInbox,
        };
        Settings.Update(settings => settings with { Accounts = [.. settings.Accounts, account] });
        return account;
    }

    public int AddRule(MailField field, MatchOperator @operator, string value) =>
        Rules.Add(new SpamRule { Conditions = [new RuleCondition(field, @operator, value)] });

    public void Dispose()
    {
        Checker.Dispose();
        Vault.Dispose();
        if (ownsFolder)
        {
            Directory.Delete(Paths.Root, recursive: true);
        }
    }
}

internal sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Imitates DPAPI: data protected on one computer cannot be read on another.</summary>
internal sealed class FakeProtector(string computer) : IUserDataProtector
{
    private readonly byte key = (byte)computer.Sum(character => character);

    public byte[] Protect(byte[] data) => [key, .. data.Select(value => (byte)(value ^ key))];

    public byte[]? Unprotect(byte[] data) =>
        data.Length > 0 && data[0] == key ? [.. data.Skip(1).Select(value => (byte)(value ^ key))] : null;
}
