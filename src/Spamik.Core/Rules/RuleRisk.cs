using System.Collections.Frozen;
using Spamik.Core.Model;

namespace Spamik.Core.Rules;

/// <summary>Reasons why a rule may also catch messages that are not spam.</summary>
internal enum RuleRisk
{
    /// <summary>The condition points to a domain that sends mail for many unrelated companies or people.</summary>
    SharedDomain,

    /// <summary>The searched text is so short that it can appear in ordinary messages.</summary>
    ShortText,
}

internal static class RuleRiskAnalyzer
{
    private const int MinTextLength = 4;

    private static readonly FrozenSet<string> SharedDomains = new[]
    {
        // Mass mailing services.
        "amazonses.com", "sendgrid.net", "sendgrid.com", "mailgun.org", "mailgun.net", "mcsv.net", "mcdlv.net",
        "rsgsv.net", "mailchimpapp.net", "mandrillapp.com", "sparkpostmail.com", "mailjet.com", "sendinblue.com",
        "brevo.com", "hubspotemail.net", "exacttarget.com", "salesforce.com", "constantcontact.com",
        "klaviyomail.com", "mtasv.net", "zendesk.com", "getresponse.com", "getresponse-mail.com", "freshmail.com",
        "createsend.com", "cmail19.com", "cmail20.com", "gappssmtp.com", "onmicrosoft.com",

        // Mailboxes of private persons.
        "gmail.com", "googlemail.com", "outlook.com", "hotmail.com", "live.com", "msn.com", "yahoo.com", "icloud.com",
        "me.com", "mac.com", "aol.com", "gmx.net", "gmx.com", "proton.me", "protonmail.com", "wp.pl", "o2.pl",
        "tlen.pl", "onet.pl", "op.pl", "poczta.onet.pl", "vp.pl", "interia.pl", "interia.eu", "poczta.fm", "gazeta.pl",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<RuleRisk> Analyze(SpamRule rule)
    {
        // With "all conditions" a risky condition is harmless as long as another one narrows the rule down.
        var risks = rule.Conditions.Where(condition => condition.IsComplete).Select(GetRisk).ToList();
        return rule.Mode == MatchMode.All && risks.Contains(null)
            ? []
            : [.. risks.OfType<RuleRisk>().Distinct().Order()];
    }

    private static RuleRisk? GetRisk(RuleCondition condition)
    {
        var value = condition.Value.Trim();
        var isDomainOnly = condition.Field is MailField.SpfDomain or MailField.DkimDomain
            || (condition.Field == MailField.SenderAddress && condition.Operator != MatchOperator.Exact);
        if (isDomainOnly && IsShared(value.TrimStart('@', '.')))
        {
            return RuleRisk.SharedDomain;
        }

        return condition.Operator != MatchOperator.Exact && value.Length < MinTextLength ? RuleRisk.ShortText : null;
    }

    private static bool IsShared(string domain) =>
        SharedDomains.Contains(domain)
        || SharedDomains.Any(shared => domain.EndsWith($".{shared}", StringComparison.OrdinalIgnoreCase));
}
