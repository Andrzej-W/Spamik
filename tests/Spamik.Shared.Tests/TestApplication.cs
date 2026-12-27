using Spamik.Core.Model;
using Spamik.Core.Security;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Tests;

/// <summary>Services of the application working on a temporary folder, with answers given by the test.</summary>
internal sealed class TestApplication : IAsyncDisposable
{
    public TestApplication()
    {
        Folder = Path.Combine(Path.GetTempPath(), $"spamik-test-{Guid.NewGuid():N}");
        Services = new AppServices(AppIdentity.Spamik, Folder, protector: new PlainProtector());
    }

    public string Folder { get; }

    public AppServices Services { get; }

    public FakeDialogs Dialogs { get; } = new();

    public static MailHeader CreateMessage(uint uid, string sender = "promo@spam.example", string subject = "Offer") => new()
    {
        Folder = MailFolderKind.Spam,
        Uid = uid,
        Key = $"key{uid}",
        ReceivedAt = DateTimeOffset.Now,
        SenderName = "Shop",
        SenderAddress = sender,
        RecipientName = "",
        RecipientAddress = "anna@example.com",
        Subject = subject,
        SpfDomain = "bounce.example",
        DkimDomain = "",
    };

    public int AddRule(MailField field, MatchOperator matchOperator, string value) =>
        Services.Rules.Add(new SpamRule { Conditions = [new RuleCondition(field, matchOperator, value)] });

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }

    private sealed class PlainProtector : IUserDataProtector
    {
        public byte[] Protect(byte[] data) => data;

        public byte[]? Unprotect(byte[] data) => data;
    }
}

internal sealed class FakeDialogs : IDialogs
{
    /// <summary>Answer to all questions.</summary>
    public bool Answer { get; set; }

    public int QuestionCount { get; private set; }

    public Task<bool> ConfirmAsync(string question)
    {
        QuestionCount++;
        return Task.FromResult(Answer);
    }

    public Task ShowErrorAsync(string message) => throw new InvalidOperationException(message);

    public Task<bool> ShowAsync(PasswordViewModel password) => Task.FromResult(false);

    public Task<bool> ShowAsync(AccountEditorViewModel account) => Task.FromResult(false);

    public Task ShowAsync(MatchesViewModel matches) => Task.CompletedTask;
}
