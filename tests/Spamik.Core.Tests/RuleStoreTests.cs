using Spamik.Core.Model;

namespace Spamik.Core.Tests;

internal sealed class RuleStoreTests : IDisposable
{
    private readonly TestEnvironment environment = TestEnvironment.CreateUnlocked();

    [Test]
    public void Number_of_a_deleted_rule_is_never_reused()
    {
        AddRule("one");
        AddRule("two");
        AddRule("three");
        environment.Rules.Delete([1, 3]);

        Assert.That(AddRule("four"), Is.EqualTo(4));
        Assert.That(environment.Rules.Current.Rules.Select(rule => rule.Number), Is.EqualTo([2, 4]));
        using var reopened = environment.Reopen();
        Assert.That(reopened.AddRule(MailField.Subject, MatchOperator.Exact, "five"), Is.EqualTo(5));
    }

    [Test]
    public void Changed_conditions_clear_the_statistics_and_set_the_modification_date()
    {
        var number = AddRule("one");
        environment.Statistics.Register([(number, "message")]);
        environment.Clock.Now += TimeSpan.FromDays(1);
        var rule = environment.Rules.Find(number)!;

        environment.Rules.Save(rule with { Conditions = [rule.Conditions[0] with { Value = "other" }] });

        Assert.That(environment.Statistics.Count(number, 90), Is.EqualTo(0));
        var saved = environment.Rules.Find(number)!;
        Assert.That(saved.ModifiedAt, Is.EqualTo(environment.Clock.Now));
        Assert.That(saved.CreatedAt, Is.EqualTo(rule.CreatedAt));
        environment.Statistics.Register([(number, "message")]);
        Assert.That(environment.Statistics.Count(number, 90), Is.EqualTo(1));
    }

    [Test]
    public void Disabling_a_rule_keeps_its_statistics_and_modification_date()
    {
        var number = AddRule("one");
        environment.Statistics.Register([(number, "message")]);
        var rule = environment.Rules.Find(number)!;
        environment.Clock.Now += TimeSpan.FromDays(1);

        environment.Rules.Save(rule with { IsEnabled = false });

        Assert.That(environment.Statistics.Count(number, 90), Is.EqualTo(1));
        Assert.That(environment.Rules.Find(number)!.ModifiedAt, Is.EqualTo(rule.ModifiedAt));
    }

    [Test]
    public void Only_rules_that_had_90_days_to_match_are_unused()
    {
        var used = AddRule("used");
        var unused = AddRule("unused");
        var modified = AddRule("modified");
        var disabled = AddRule("disabled");
        var enabledAgain = AddRule("enabled again");
        SetEnabled(disabled, false);
        SetEnabled(enabledAgain, false);
        environment.Clock.Now += TimeSpan.FromDays(80);
        environment.Statistics.Register([(used, "message")]);
        environment.Rules.Save(environment.Rules.Find(modified)! with { Mode = MatchMode.Any });
        SetEnabled(enabledAgain, true);
        var recent = AddRule("recent");

        environment.Clock.Now += TimeSpan.FromDays(9);
        Assert.That(environment.Rules.FindUnused(), Is.Empty);

        environment.Clock.Now += TimeSpan.FromDays(1);
        Assert.That(environment.Rules.FindUnused().Select(rule => rule.Number), Is.EqualTo([unused]));
        Assert.That(environment.Rules.Find(recent), Is.Not.Null);
    }

    [Test]
    public void Incomplete_rule_is_rejected()
    {
        Assert.That(() => AddRule("  "), Throws.TypeOf<ArgumentException>());
        Assert.That(() => environment.Rules.Add(new SpamRule()), Throws.TypeOf<ArgumentException>());
        Assert.That(environment.Rules.Current.Rules, Is.Empty);
    }

    [Test]
    public void Trusted_sender_is_stored_once()
    {
        environment.Rules.AddTrustedSender("shop.example");
        environment.Rules.AddTrustedSender(" @SHOP.example");
        environment.Rules.AddTrustedSender("anna@example.com");

        using var reopened = environment.Reopen();
        Assert.That(reopened.Rules.Current.TrustedSenders, Is.EqualTo(["anna@example.com", "shop.example"]));
        reopened.Rules.RemoveTrustedSender("shop.example");
        Assert.That(reopened.Rules.Current.TrustedSenders, Is.EqualTo(["anna@example.com"]));
    }

    [Test]
    public void Rules_file_is_readable_and_uses_names_independent_of_the_language()
    {
        environment.AddRule(MailField.SpfDomain, MatchOperator.EndsWith, " łąka.example");

        var json = File.ReadAllText(environment.Paths.Rules);

        Assert.That(json, Contains.Substring("\"field\": \"SpfDomain\"").Using(StringComparison.Ordinal));
        Assert.That(json, Contains.Substring("\"operator\": \"EndsWith\"").Using(StringComparison.Ordinal));
        Assert.That(json, Contains.Substring("\"value\": \" łąka.example\"").Using(StringComparison.Ordinal));
    }

    public void Dispose() => environment.Dispose();

    private int AddRule(string subject) => environment.AddRule(MailField.Subject, MatchOperator.Exact, subject);

    private void SetEnabled(int number, bool value) =>
        environment.Rules.Save(environment.Rules.Find(number)! with { IsEnabled = value });
}
