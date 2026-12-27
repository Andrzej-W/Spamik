using Spamik.Core.Model;
using Spamik.Core.Rules;

namespace Spamik.Core.Tests;

internal sealed class RuleMatcherTests
{
    private static readonly MailHeader Message = new()
    {
        Folder = MailFolderKind.Spam,
        Uid = 1,
        Key = "key",
        ReceivedAt = default,
        SenderName = "Zażółć Sklep",
        SenderAddress = "promo@mail.spam.example",
        RecipientName = "Anna",
        RecipientAddress = "anna@example.com",
        Subject = " Super oferta",
        SpfDomain = "bounce.spam.example",
        DkimDomain = "spam.example",
    };

    [TestCase(MailField.SenderName, MatchOperator.Exact, "zażółć SKLEP", true)]
    [TestCase(MailField.SenderName, MatchOperator.Exact, "Zażółć", false)]
    [TestCase(MailField.SenderName, MatchOperator.StartsWith, "ZAŻÓŁĆ", true)]
    [TestCase(MailField.SenderName, MatchOperator.StartsWith, "Sklep", false)]
    [TestCase(MailField.SenderName, MatchOperator.EndsWith, "sklep", true)]
    [TestCase(MailField.SenderName, MatchOperator.Contains, "ółć s", true)]
    [TestCase(MailField.SenderName, MatchOperator.Contains, "zazolc", false)]
    [TestCase(MailField.SenderAddress, MatchOperator.EndsWith, ".spam.example", true)]
    [TestCase(MailField.RecipientName, MatchOperator.Exact, "Anna", true)]
    [TestCase(MailField.RecipientAddress, MatchOperator.StartsWith, "anna@", true)]
    [TestCase(MailField.SpfDomain, MatchOperator.Exact, "bounce.spam.example", true)]
    [TestCase(MailField.DkimDomain, MatchOperator.Exact, "bounce.spam.example", false)]
    [TestCase(MailField.Subject, MatchOperator.StartsWith, " Super", true)]
    [TestCase(MailField.Subject, MatchOperator.StartsWith, "Super", false)]
    [TestCase(MailField.Subject, MatchOperator.EndsWith, "oferta ", false)]
    public void Condition_compares_the_selected_field(MailField field, MatchOperator @operator, string value, bool expected)
    {
        var rule = CreateRule(MatchMode.All, new RuleCondition(field, @operator, value));

        Assert.That(RuleMatcher.IsMatch(rule, Message), Is.EqualTo(expected));
    }

    [Test]
    public void Text_written_with_combining_or_invisible_characters_matches()
    {
        var message = Message with { Subject = "Zaz\u0307o\u0301\u0142c\u0301 vi\u200Bag\u00ADra" };
        var rule = CreateRule(MatchMode.All, new RuleCondition(MailField.Subject, MatchOperator.Exact, "Zażółć viagra"));

        Assert.That(RuleMatcher.IsMatch(rule, message), Is.True);
    }

    [TestCase(MatchMode.All, false)]
    [TestCase(MatchMode.Any, true)]
    public void Mode_decides_whether_one_met_condition_is_enough(MatchMode mode, bool expected)
    {
        var rule = CreateRule(
            mode,
            new RuleCondition(MailField.DkimDomain, MatchOperator.Exact, "spam.example"),
            new RuleCondition(MailField.RecipientName, MatchOperator.Exact, "Ewa"));

        Assert.That(RuleMatcher.IsMatch(rule, Message), Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\u200B")]
    public void Rule_with_a_blank_value_never_matches(string value)
    {
        var condition = new RuleCondition(MailField.Subject, MatchOperator.Contains, value);

        Assert.That(condition.IsComplete, Is.False);
        Assert.That(RuleMatcher.IsMatch(CreateRule(MatchMode.Any, condition), Message), Is.False);
        Assert.That(RuleMatcher.IsMatch(CreateRule(MatchMode.All), Message), Is.False);
    }

    [Test]
    public void Disabled_rules_are_skipped_and_numbers_are_sorted()
    {
        var condition = new RuleCondition(MailField.DkimDomain, MatchOperator.Exact, "spam.example");
        var book = new RuleBook
        {
            Rules =
            [
                CreateRule(MatchMode.All, condition) with { Number = 7 },
                CreateRule(MatchMode.All, condition) with { Number = 5, IsEnabled = false },
                CreateRule(MatchMode.All, condition) with { Number = 2 },
            ],
        };

        Assert.That(RuleMatcher.FindMatches(book, Message), Is.EqualTo([2, 7]));
    }

    [TestCase("promo@mail.spam.example", true)]
    [TestCase("spam.example", true)]
    [TestCase("MAIL.spam.example", true)]
    [TestCase("am.example", false)]
    [TestCase("other@mail.spam.example", false)]
    public void Trusted_sender_overrides_all_rules(string trusted, bool isTrusted)
    {
        var book = new RuleBook
        {
            Rules = [CreateRule(MatchMode.All, new RuleCondition(MailField.DkimDomain, MatchOperator.Exact, "spam.example")) with { Number = 1 }],
            TrustedSenders = [trusted],
        };

        Assert.That(RuleMatcher.FindMatches(book, Message).Count == 0, Is.EqualTo(isTrusted));
    }

    [TestCase(" anna@example.com ", "anna@example.com")]
    [TestCase("@example.com", "example.com")]
    [TestCase("example", null)]
    [TestCase("a@b@example.com", null)]
    [TestCase("anna nowak@example.com", null)]
    [TestCase("example.com.", null)]
    [TestCase("", null)]
    public void Trusted_sender_has_to_be_an_address_or_a_domain(string text, string? expected) =>
        Assert.That(TrustedSender.Parse(text), Is.EqualTo(expected));

    [Test]
    public void Shared_domain_is_reported_unless_another_condition_narrows_the_rule()
    {
        var shared = new RuleCondition(MailField.DkimDomain, MatchOperator.Exact, "amazonses.com");
        var precise = new RuleCondition(MailField.SenderAddress, MatchOperator.Exact, "promo@spam.example");

        Assert.That(RuleRiskAnalyzer.Analyze(CreateRule(MatchMode.All, shared)), Is.EqualTo([RuleRisk.SharedDomain]));
        Assert.That(RuleRiskAnalyzer.Analyze(CreateRule(MatchMode.Any, shared, precise)), Is.EqualTo([RuleRisk.SharedDomain]));
        Assert.That(RuleRiskAnalyzer.Analyze(CreateRule(MatchMode.All, shared, precise)), Is.Empty);
    }

    [TestCase(MailField.SenderAddress, MatchOperator.EndsWith, "@gmail.com", true)]
    [TestCase(MailField.SenderAddress, MatchOperator.Exact, "spammer@gmail.com", false)]
    [TestCase(MailField.SpfDomain, MatchOperator.EndsWith, "eu-west-1.amazonses.com", true)]
    [TestCase(MailField.Subject, MatchOperator.Contains, "PIT", true)]
    [TestCase(MailField.Subject, MatchOperator.Exact, "PIT", false)]
    [TestCase(MailField.Subject, MatchOperator.Contains, "kredyt", false)]
    public void Risky_conditions_are_recognized(MailField field, MatchOperator @operator, string value, bool expected)
    {
        var rule = CreateRule(MatchMode.All, new RuleCondition(field, @operator, value));

        Assert.That(RuleRiskAnalyzer.Analyze(rule).Count > 0, Is.EqualTo(expected));
    }

    private static SpamRule CreateRule(MatchMode mode, params RuleCondition[] conditions) =>
        new() { Mode = mode, Conditions = conditions };
}
