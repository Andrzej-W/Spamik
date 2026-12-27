using System.Security.Cryptography;
using System.Text;
using Spamik.Core.Security;

namespace Spamik.Core.Tests;

internal sealed class SecurityTests : IDisposable
{
    private readonly TestEnvironment environment = TestEnvironment.CreateUnlocked();

    [Test]
    public void Same_windows_account_unlocks_without_the_password()
    {
        var encrypted = environment.Vault.EncryptText("sekret ąę", "test");

        using var reopened = environment.Reopen();
        Assert.That(reopened.Vault.State, Is.EqualTo(VaultState.Locked));
        Assert.That(reopened.Vault.TryUnlockWithWindows(), Is.True);
        Assert.That(reopened.Vault.DecryptText(encrypted, "test"), Is.EqualTo("sekret ąę"));
    }

    [Test]
    public void Another_computer_needs_the_password_only_once()
    {
        var encrypted = environment.Vault.EncryptText("secret", "test");
        var otherComputer = new FakeProtector("other");

        using (var moved = environment.Reopen(otherComputer))
        {
            Assert.That(moved.Vault.TryUnlockWithWindows(), Is.False);
            Assert.That(moved.Vault.TryUnlock("wrong password"), Is.False);
            Assert.That(moved.Vault.State, Is.EqualTo(VaultState.Locked));
            Assert.That(moved.Vault.TryUnlock(TestEnvironment.Password), Is.True);
            Assert.That(moved.Vault.DecryptText(encrypted, "test"), Is.EqualTo("secret"));
        }

        using var restarted = environment.Reopen(otherComputer);
        Assert.That(restarted.Vault.TryUnlockWithWindows(), Is.True);
    }

    [Test]
    public void Changed_password_replaces_the_old_one_and_keeps_the_data()
    {
        var encrypted = environment.Vault.EncryptText("secret", "test");

        environment.Vault.ChangePassword("new password ż");

        using var reopened = environment.Reopen(new FakeProtector("other"));
        Assert.That(reopened.Vault.TryUnlock(TestEnvironment.Password), Is.False);
        Assert.That(reopened.Vault.TryUnlock("new password z\u0307"), Is.True);
        Assert.That(reopened.Vault.DecryptText(encrypted, "test"), Is.EqualTo("secret"));
    }

    [Test]
    public void Backup_file_does_not_keep_the_key_protected_with_the_old_password()
    {
        var oldKey = environment.Settings.Current.Security!.PasswordProtectedKey;

        environment.Vault.ChangePassword("new password");

        foreach (var file in Directory.GetFiles(environment.Paths.Root, "settings.json*"))
        {
            Assert.That(File.ReadAllText(file), !Contains.Substring(oldKey).Using(StringComparison.Ordinal));
        }
    }

    [Test]
    public void Changed_or_moved_data_is_rejected()
    {
        var encrypted = environment.Vault.EncryptText("secret", "account:1");
        var bytes = Convert.FromBase64String(encrypted);
        bytes[^1] ^= 1;

        Assert.That(
            () => environment.Vault.DecryptText(Convert.ToBase64String(bytes), "account:1"),
            Throws.InstanceOf<CryptographicException>());
        Assert.That(() => environment.Vault.DecryptText(encrypted, "account:2"), Throws.InstanceOf<CryptographicException>());
        Assert.That(() => environment.Vault.DecryptText("not base64!", "account:1"), Throws.InstanceOf<CryptographicException>());
    }

    [Test]
    public void Password_and_key_are_not_stored_in_the_settings()
    {
        var json = File.ReadAllText(environment.Paths.Settings);

        Assert.That(json, !Contains.Substring(TestEnvironment.Password).Using(StringComparison.Ordinal));
        Assert.That(
            json,
            !Contains.Substring(Convert.ToBase64String(Encoding.UTF8.GetBytes(TestEnvironment.Password))).Using(StringComparison.Ordinal));
    }

    public void Dispose() => environment.Dispose();
}
