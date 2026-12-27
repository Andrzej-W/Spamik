namespace Spamik.Core.Tests;

internal sealed class StatisticsStoreTests : IDisposable
{
    private readonly TestEnvironment environment = TestEnvironment.CreateUnlocked();

    [Test]
    public void Message_is_counted_once_per_rule()
    {
        environment.Statistics.Register([(1, "a"), (1, "a"), (1, "b"), (2, "a")]);
        environment.Clock.Now += TimeSpan.FromDays(3);
        environment.Statistics.Register([(1, "a")]);

        using var reopened = environment.Reopen();
        Assert.That(reopened.Vault.TryUnlockWithWindows(), Is.True);
        reopened.Statistics.Register([(1, "b"), (2, "b")]);

        Assert.That(reopened.Statistics.Count(1, 90), Is.EqualTo(2));
        Assert.That(reopened.Statistics.Count(2, 90), Is.EqualTo(2));
    }

    [TestCase(6, 1, 1, 1)]
    [TestCase(7, 0, 1, 1)]
    [TestCase(29, 0, 1, 1)]
    [TestCase(30, 0, 0, 1)]
    [TestCase(89, 0, 0, 1)]
    [TestCase(90, 0, 0, 0)]
    public void Periods_include_today_and_end_after_the_given_number_of_days(int age, int week, int month, int quarter)
    {
        environment.Statistics.Register([(1, "a")]);
        environment.Clock.Now += TimeSpan.FromDays(age);

        Assert.That(environment.Statistics.Count(1, 7), Is.EqualTo(week));
        Assert.That(environment.Statistics.Count(1, 30), Is.EqualTo(month));
        Assert.That(environment.Statistics.Count(1, 90), Is.EqualTo(quarter));
    }

    [Test]
    public void Old_days_are_removed_from_the_file()
    {
        environment.Statistics.Register([(1, "a")]);
        environment.Clock.Now += TimeSpan.FromDays(100);
        environment.Statistics.Register([(1, "b")]);

        var json = File.ReadAllText(environment.Paths.Statistics);

        Assert.That(json, !Contains.Substring("2026-12-20").Using(StringComparison.Ordinal));
        Assert.That(environment.Statistics.GetLastMatch(1), Is.EqualTo(new DateOnly(2027, 3, 30)));
    }

    [Test]
    public void Statistics_can_be_reset_while_the_data_is_locked()
    {
        environment.Statistics.Register([(1, "a"), (2, "a")]);

        using (var locked = environment.Reopen(new FakeProtector("another computer")))
        {
            Assert.That(locked.Vault.TryUnlockWithWindows(), Is.False);
            locked.Statistics.Remove([1]);
            Assert.That(locked.Statistics.Count(1, 90), Is.EqualTo(0));
        }

        // The message is counted again only by the rule whose statistics were reset.
        using var unlocked = environment.Reopen();
        Assert.That(unlocked.Vault.TryUnlockWithWindows(), Is.True);
        unlocked.Statistics.Register([(1, "a"), (2, "a")]);
        Assert.That(unlocked.Statistics.Count(1, 90), Is.EqualTo(1));
        Assert.That(unlocked.Statistics.Count(2, 90), Is.EqualTo(1));

        using var reopened = environment.Reopen();
        Assert.That(reopened.Vault.TryUnlockWithWindows(), Is.True);
        reopened.Statistics.Register([(1, "a")]);
        Assert.That(reopened.Statistics.Count(1, 90), Is.EqualTo(1));
    }

    public void Dispose() => environment.Dispose();
}
