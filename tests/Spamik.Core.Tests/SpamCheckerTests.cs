using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Spamik.Core.Mail;
using Spamik.Core.Model;
using Spamik.Core.Processing;
using Spamik.Core.Security;

namespace Spamik.Core.Tests;

/// <summary>Whole path from the IMAP protocol to the files, against a server on the local computer.</summary>
internal sealed class SpamCheckerTests : IDisposable
{
    private const string SpamHeaders = "From: Promo <promo@spam.example>\r\nTo: user@example.com\r\nSubject: Offer {0}\r\nMessage-ID: <{0}@spam.example>\r\n";
    private const string GoodHeaders = "From: Anna <anna@example.com>\r\nTo: user@example.com\r\nSubject: Letter {0}\r\nMessage-ID: <{0}@example.com>\r\n";

    private readonly TestEnvironment environment = TestEnvironment.CreateUnlocked();

    private DateTimeOffset Now => environment.Clock.Now;

    /// <summary>Greets one client using a certificate that nobody trusts and returns everything that the client sends.</summary>
    private static Task<string> ReceiveOverTlsAsync(out int port)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        port = ((IPEndPoint)listener.LocalEndpoint).Port;
        return ReceiveAsync(listener);
    }

    private static async Task<string> ReceiveAsync(TcpListener listener)
    {
        using var ownedListener = listener;
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

        // Windows cannot use a key that exists only in memory for a TLS server.
        using var certificate = X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pfx), password: null);
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = new SslStream(client.GetStream());
        try
        {
            await stream.AuthenticateAsServerAsync(certificate);
            await stream.WriteAsync("* OK ready\r\n"u8.ToArray());
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }
        catch (Exception exception) when (exception is IOException or AuthenticationException)
        {
            return "";
        }
    }

    [Test]
    public async Task Headers_from_both_folders_are_stored_encrypted()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1, 2);
        AddMessages(server, "INBOX", GoodHeaders, 3);
        var account = environment.AddAccount(server.Port);

        var summary = await CheckAsync(CheckScope.NewMessages);

        Assert.That(summary, Is.EqualTo(new CheckSummary(3, 0, 0, 0)));
        using var reopened = environment.Reopen();
        reopened.Vault.TryUnlockWithWindows();
        var cache = reopened.Caches.Get(account.Id);
        Assert.That(cache.Spam.Messages.Select(message => message.Subject), Is.EqualTo(["Offer 1", "Offer 2"]));
        Assert.That(cache.Inbox.Messages.Select(message => message.SenderAddress), Is.EqualTo(["anna@example.com"]));
        AssertNotStored("Offer", "spam.example", "anna@example.com", FakeImapServer.Password);
    }

    [Test]
    public async Task Only_new_messages_are_downloaded_and_old_or_removed_ones_are_forgotten()
    {
        await using var server = new FakeImapServer();
        var spam = server.Folders["Spam"];
        spam.Add(Format(SpamHeaders, 1), Now.AddDays(-6.5));
        spam.Add(Format(SpamHeaders, 2), Now.AddDays(-7.5));
        spam.Add(Format(SpamHeaders, 3), Now);
        spam.Add(Format(SpamHeaders, 4), Now);
        var account = environment.AddAccount(server.Port);
        await CheckAsync(CheckScope.NewMessages);
        Assert.That(GetSpamUids(account), Is.EqualTo([101u, 103u, 104u]));

        spam.Messages.RemoveAll(message => message.Uid == 103);
        spam.Add(Format(SpamHeaders, 5), Now.AddDays(1));
        environment.Clock.Now += TimeSpan.FromDays(1);
        var summary = await CheckAsync(CheckScope.NewMessages);

        Assert.That(summary.NewMessages, Is.EqualTo(1));
        Assert.That(GetSpamUids(account), Is.EqualTo([104u, 105u]));
        Assert.That(
            server.Commands
                .Where(command => command.StartsWith("UID FETCH", StringComparison.Ordinal))
                .Select(command => command[..(command.IndexOf('(', StringComparison.Ordinal))]),
            Is.EqualTo(["UID FETCH 101:104 ", "UID FETCH 105 "]));
    }

    [Test]
    public async Task Longer_period_includes_messages_just_beyond_the_previous_one()
    {
        await using var server = new FakeImapServer();
        var spam = server.Folders["Spam"];
        spam.Add(Format(SpamHeaders, 1), Now.AddDays(-12));
        spam.Add(Format(SpamHeaders, 2), Now.AddDays(-7.8));
        spam.Add(Format(SpamHeaders, 3), Now.AddDays(-7.2));
        spam.Add(Format(SpamHeaders, 4), Now);
        var account = environment.AddAccount(server.Port);
        await CheckAsync(CheckScope.NewMessages);
        Assert.That(GetSpamUids(account), Is.EqualTo([104u]));

        environment.Settings.Update(settings => settings with { MessageAgeDays = 10 });
        await CheckAsync(CheckScope.NewMessages);

        Assert.That(GetSpamUids(account), Is.EqualTo([102u, 103u, 104u]));
    }

    [Test]
    public async Task Messages_skipped_by_a_version_that_did_not_store_the_age_limit_are_checked_again()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        var account = environment.AddAccount(server.Port);
        var folder = new FolderCache { Path = "Spam", UidValidity = server.Folders["Spam"].UidValidity, SkippedUids = [101] };
        environment.Caches.Save(account.Id, new MailCache { Spam = folder });

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(GetSpamUids(account), Is.EqualTo([101u]));
    }

    [Test]
    public async Task Changed_uid_validity_downloads_the_folder_again()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        var account = environment.AddAccount(server.Port);
        await CheckAsync(CheckScope.NewMessages);

        server.Folders["Spam"].UidValidity = 2;
        server.Folders["Spam"].Messages.Clear();
        server.Folders["Spam"].Messages.Add(new FakeMessage(101, Format(SpamHeaders, 9), Now));
        await CheckAsync(CheckScope.NewMessages);

        Assert.That(GetSpamSubjects(account), Is.EqualTo(["Offer 9"]));
    }

    [Test]
    public async Task Statistics_only_mode_does_not_touch_messages()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1, 2);
        environment.AddAccount(server.Port);
        var rule = AddSpamRule();

        var first = await CheckAsync(CheckScope.NewMessages);
        var second = await CheckAsync(CheckScope.NewMessages);
        var all = await CheckAsync(CheckScope.AllMessages);

        Assert.That(first, Is.EqualTo(new CheckSummary(2, 2, 0, 0)));
        Assert.That(second, Is.EqualTo(CheckSummary.Empty));
        Assert.That(all, Is.EqualTo(new CheckSummary(0, 2, 0, 0)));
        Assert.That(environment.Statistics.Count(rule, 7), Is.EqualTo(2));
        Assert.That(server.Folders["Spam"].Messages, Has.Count.EqualTo(2));
        Assert.That(server.Commands, Has.None.StartsWith("SELECT").Using(StringComparison.Ordinal));
    }

    [TestCase("UIDPLUS MOVE SPECIAL-USE")]
    [TestCase("UIDPLUS SPECIAL-USE")]
    [TestCase("SPECIAL-USE")]
    [TestCase("")]
    public async Task Spam_is_moved_to_trash_on_servers_with_different_capabilities(string capabilities)
    {
        await using var server = new FakeImapServer(capabilities);
        AddMessages(server, "Spam", SpamHeaders, 1);
        AddMessages(server, "Spam", GoodHeaders, 2);
        AddMessages(server, "Spam", SpamHeaders, 3);
        AddMessages(server, "Spam", GoodHeaders, 4);

        // Another program marked this message, but nobody asked this application to remove it.
        server.Folders["Spam"].Messages[3].IsDeleted = true;
        var account = environment.AddAccount(server.Port);
        var rule = AddSpamRule();
        TurnDeletionOn(DeletionMode.Trash);

        var summary = await CheckAsync(CheckScope.NewMessages);

        Assert.That(summary, Is.EqualTo(new CheckSummary(4, 2, 2, 0)));
        Assert.That(server.Folders["Spam"].Messages.Select(message => message.Uid), Is.EqualTo([102u, 104u]));
        Assert.That(server.Folders["Spam"].Messages[1].IsDeleted, Is.True);
        Assert.That(server.Folders["Trash"].Messages, Has.Count.EqualTo(2));
        Assert.That(GetSpamUids(account), Is.EqualTo([102u, 104u]));
        Assert.That(environment.History.GetAll().Select(entry => entry.Subject), Is.EqualTo(["Offer 1", "Offer 3"]));
        Assert.That(environment.History.GetAll().Select(entry => entry.Rules), Is.All.EqualTo(new[] { rule }));
    }

    [Test]
    public async Task Permanent_deletion_bypasses_the_trash()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        environment.AddAccount(server.Port);
        AddSpamRule();
        TurnDeletionOn(DeletionMode.Permanent);

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(server.Folders["Spam"].Messages, Is.Empty);
        Assert.That(server.Folders["Trash"].Messages, Is.Empty);
    }

    [Test]
    public async Task Permanent_deletion_on_gmail_goes_through_the_trash()
    {
        await using var server = new FakeImapServer("UIDPLUS MOVE SPECIAL-USE X-GM-EXT-1");
        server.Folders["Trash"].Add(Format(GoodHeaders, 7), Now);
        AddMessages(server, "INBOX", SpamHeaders, 1);
        environment.AddAccount(server.Port, analyzeInbox: true);
        AddSpamRule();
        TurnDeletionOn(DeletionMode.Permanent);

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(server.Folders["INBOX"].Messages, Is.Empty);
        Assert.That(server.Folders["Trash"].Messages.Select(message => message.Headers), Is.EqualTo([Format(GoodHeaders, 7)]));
        Assert.That(server.Commands, Has.Some.StartsWith("UID MOVE").Using(StringComparison.Ordinal));
    }

    [TestCase(false, 1)]
    [TestCase(true, 0)]
    public async Task Inbox_is_analyzed_only_when_selected(bool analyzeInbox, int remaining)
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "INBOX", SpamHeaders, 1);
        environment.AddAccount(server.Port, analyzeInbox);
        AddSpamRule();
        TurnDeletionOn(DeletionMode.Trash);

        await CheckAsync(CheckScope.AllMessages);

        Assert.That(server.Folders["INBOX"].Messages, Has.Count.EqualTo(remaining));
    }

    [Test]
    public async Task New_rule_affects_earlier_messages_only_on_demand()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        environment.AddAccount(server.Port);
        TurnDeletionOn(DeletionMode.Trash);
        await CheckAsync(CheckScope.NewMessages);
        AddSpamRule();

        await CheckAsync(CheckScope.NewMessages);
        Assert.That(server.Folders["Spam"].Messages, Has.Count.EqualTo(1));

        await CheckAsync(CheckScope.AllMessages);
        Assert.That(server.Folders["Spam"].Messages, Is.Empty);
    }

    [Test]
    public async Task Failed_deletion_is_reported_and_tried_again()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        var account = environment.AddAccount(server.Port);
        var rule = AddSpamRule();
        TurnDeletionOn(DeletionMode.Trash);
        server.RejectedCommand = "UID MOVE";

        var failed = await CheckAsync(CheckScope.NewMessages);
        Assert.That(failed.FailedAccounts, Is.EqualTo(1));
        Assert.That(environment.Checker.GetStatus(account.Id)!.Error, Is.Not.Null);
        Assert.That(environment.History.GetAll(), Is.Empty);

        server.RejectedCommand = null;
        var retried = await CheckAsync(CheckScope.NewMessages);
        Assert.That(retried.DeletedMessages, Is.EqualTo(1));
        Assert.That(environment.Checker.GetStatus(account.Id)!.Error, Is.Null);
        Assert.That(environment.Statistics.Count(rule, 7), Is.EqualTo(1));
    }

    [Test]
    public async Task Missing_trash_folder_never_leads_to_permanent_deletion()
    {
        await using var server = new FakeImapServer();
        server.Folders.Remove("Trash");
        AddMessages(server, "Spam", SpamHeaders, 1);
        var account = environment.AddAccount(server.Port);
        AddSpamRule();
        TurnDeletionOn(DeletionMode.Trash);

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(server.Folders["Spam"].Messages, Has.Count.EqualTo(1));
        Assert.That(environment.Checker.GetStatus(account.Id)!.Error, Is.EqualTo(MailError.TrashFolderNotFound));
    }

    [TestCase("INBOX.Spam", "INBOX.Trash")]
    [TestCase("Wiadomo&AVs-ci-&AVs-mieci", "Kosz")]
    [TestCase("INBOX.Junk E-mail", "INBOX.Elementy usuni&ARk-te")]
    public async Task Folders_are_detected_by_name_when_the_server_does_not_mark_them(string spam, string trash)
    {
        await using var server = new FakeImapServer("UIDPLUS MOVE");
        server.Folders.Clear();
        server.Folders["INBOX"] = new FakeFolder();
        server.Folders["INBOX.Work"] = new FakeFolder();
        server.Folders[spam] = new FakeFolder();
        server.Folders[trash] = new FakeFolder();
        AddMessages(server, spam, SpamHeaders, 1);
        environment.AddAccount(server.Port);
        AddSpamRule();
        TurnDeletionOn(DeletionMode.Trash);

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(server.Folders[spam].Messages, Is.Empty);
        Assert.That(server.Folders[trash].Messages, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Folder_selected_by_the_user_has_priority()
    {
        await using var server = new FakeImapServer();
        server.Folders["Podejrzane"] = new FakeFolder();
        AddMessages(server, "Podejrzane", SpamHeaders, 5);
        AddMessages(server, "Spam", SpamHeaders, 6);
        var account = environment.AddAccount(server.Port);
        environment.Settings.UpdateAccount(account.Id, current => current with { SpamFolder = "Podejrzane" });

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(GetSpamSubjects(account), Is.EqualTo(["Offer 5"]));
    }

    [Test]
    public async Task Errors_of_one_account_do_not_stop_the_others()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        var wrongPassword = environment.AddAccount(server.Port, password: "wrong");
        var unreachable = environment.AddAccount(port: 1);
        var unencrypted = environment.AddAccount(server.Port);
        environment.Settings.UpdateAccount(unencrypted.Id, account => account with { Host = "imap.example.com" });
        var wrongMode = environment.AddAccount(server.Port);
        environment.Settings.UpdateAccount(wrongMode.Id, account => account with { Security = ConnectionSecurity.Tls });
        var inactive = environment.AddAccount(server.Port);
        environment.Settings.UpdateAccount(inactive.Id, account => account with { IsActive = false });
        var working = environment.AddAccount(server.Port);

        var summary = await CheckAsync(CheckScope.NewMessages);

        Assert.That(summary, Is.EqualTo(new CheckSummary(1, 0, 0, 4)));
        Assert.That(environment.Checker.GetStatus(wrongPassword.Id)!.Error, Is.EqualTo(MailError.Authentication));
        Assert.That(environment.Checker.GetStatus(unreachable.Id)!.Error, Is.EqualTo(MailError.Connection));
        Assert.That(environment.Checker.GetStatus(wrongMode.Id)!.Error, Is.EqualTo(MailError.Connection));
        Assert.That(environment.Checker.GetStatus(unencrypted.Id)!.Error, Is.EqualTo(MailError.EncryptionRequired));
        Assert.That(environment.Checker.GetStatus(inactive.Id), Is.Null);
        Assert.That(environment.Checker.GetStatus(working.Id)!.Error, Is.Null);
    }

    [Test]
    public async Task Server_with_an_untrusted_certificate_does_not_receive_the_password()
    {
        var received = ReceiveOverTlsAsync(out var port);
        var account = environment.AddAccount(port);
        environment.Settings.UpdateAccount(account.Id, stored => stored with { Security = ConnectionSecurity.Tls });

        await CheckAsync(CheckScope.NewMessages);

        Assert.That(environment.Checker.GetStatus(account.Id)!.Error, Is.EqualTo(MailError.Certificate));
        Assert.That(await received.WaitAsync(TimeSpan.FromSeconds(10), TestContext.CurrentContext.CancellationToken), Is.EqualTo(""));
    }

    [Test]
    public async Task Stored_messages_are_counted_on_demand_without_the_server()
    {
        var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        environment.AddAccount(server.Port);
        await CheckAsync(CheckScope.NewMessages);
        await server.DisposeAsync();
        var rule = AddSpamRule();

        var summary = await CheckAsync(CheckScope.AllMessages);

        Assert.That(summary, Is.EqualTo(new CheckSummary(0, 1, 0, 1)));
        Assert.That(environment.Statistics.Count(rule, 7), Is.EqualTo(1));
    }

    [Test]
    public async Task Lost_password_reset_removes_encrypted_data_and_keeps_rules()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        var account = environment.AddAccount(server.Port);
        var rule = AddSpamRule();
        TurnDeletionOn(DeletionMode.Trash);
        await CheckAsync(CheckScope.NewMessages);

        await environment.Checker.ResetPasswordAsync("another password", TestContext.CurrentContext.CancellationToken);

        Assert.That(environment.Caches.Get(account.Id).Spam.Messages, Is.Empty);
        Assert.That(environment.History.GetAll(), Is.Empty);
        Assert.That(environment.Settings.Current.Accounts, Has.Count.EqualTo(1));
        Assert.That(environment.Settings.Current.Accounts[0].Secret, Is.Null);
        Assert.That(environment.Statistics.Count(rule, 7), Is.EqualTo(1));
        Assert.That(environment.Rules.Find(rule), Is.Not.Null);
        await CheckAsync(CheckScope.NewMessages);
        Assert.That(environment.Checker.GetStatus(account.Id)!.Error, Is.EqualTo(MailError.PasswordMissing));
    }

    [Test]
    public async Task Deleted_account_leaves_no_files()
    {
        await using var server = new FakeImapServer();
        AddMessages(server, "Spam", SpamHeaders, 1);
        var account = environment.AddAccount(server.Port);
        await CheckAsync(CheckScope.NewMessages);
        await CheckAsync(CheckScope.NewMessages);
        Assert.That(Directory.GetFiles(environment.Paths.Root, "mailbox-*"), Is.Not.Empty);

        await environment.Checker.DeleteAccountAsync(account.Id, TestContext.CurrentContext.CancellationToken);

        Assert.That(Directory.GetFiles(environment.Paths.Root, "mailbox-*"), Is.Empty);
        Assert.That(environment.Settings.Current.Accounts, Is.Empty);
    }

    [Test]
    public async Task Locked_vault_stops_checking()
    {
        await using var server = new FakeImapServer();
        environment.AddAccount(server.Port);
        using var moved = environment.Reopen(new FakeProtector("other"));

        await moved.Checker.CheckAsync(CheckScope.NewMessages, TestContext.CurrentContext.CancellationToken);

        Assert.That(moved.Vault.State, Is.EqualTo(VaultState.Locked));
        Assert.That(server.Commands, Is.Empty);
    }

    public void Dispose() => environment.Dispose();

    private static string Format(string headers, int number) =>
        headers.Replace("{0}", $"{number}", StringComparison.Ordinal);

    private Task<CheckSummary> CheckAsync(CheckScope scope) =>
        environment.Checker.CheckAsync(scope, TestContext.CurrentContext.CancellationToken);

    private int AddSpamRule() => environment.AddRule(MailField.SenderAddress, MatchOperator.EndsWith, "@spam.example");

    private void TurnDeletionOn(DeletionMode mode) =>
        environment.Settings.Update(settings => settings with { DeleteSpam = true, DeletionMode = mode });

    private void AddMessages(FakeImapServer server, string folder, string headers, params int[] numbers)
    {
        foreach (var number in numbers)
        {
            server.Folders[folder].Add(Format(headers, number), Now);
        }
    }

    private IEnumerable<uint> GetSpamUids(MailAccount account) =>
        environment.Caches.Get(account.Id).Spam.Messages.Select(message => message.Uid);

    private IEnumerable<string> GetSpamSubjects(MailAccount account) =>
        environment.Caches.Get(account.Id).Spam.Messages.Select(message => message.Subject);

    private void AssertNotStored(params string[] texts)
    {
        foreach (var content in Directory.GetFiles(environment.Paths.Root).Select(File.ReadAllText))
        {
            foreach (var text in texts)
            {
                Assert.That(content, !Contains.Substring(text).Using(StringComparison.OrdinalIgnoreCase));
            }
        }
    }
}
