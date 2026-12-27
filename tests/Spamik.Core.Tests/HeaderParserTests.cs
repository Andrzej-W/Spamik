using System.Text;
using MimeKit;
using Spamik.Core.Mail;
using Spamik.Core.Model;

namespace Spamik.Core.Tests;

internal sealed class HeaderParserTests
{
    private static readonly Guid Account = new("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset ReceivedAt = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    static HeaderParserTests() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    [TestCase("iso-8859-2", "Zażółć gęślą jaźń")]
    [TestCase("windows-1250", "Zażółć gęślą jaźń – „promocja”")]
    [TestCase("utf-8", "Wygrałeś 🎉 nagrodę")]
    [TestCase("koi8-r", "Привет, мир")]
    [TestCase("shift_jis", "無料プレゼント")]
    [TestCase("gb18030", "免费赠送")]
    [TestCase("windows-1256", "عرض خاص")]
    public void Subject_encoded_with_any_character_set_is_decoded(string charset, string subject)
    {
        var encoded = Convert.ToBase64String(Encoding.GetEncoding(charset).GetBytes(subject));

        var message = Parse($"Subject: =?{charset}?B?{encoded}?=");

        Assert.That(message.Subject, Is.EqualTo(subject));
    }

    [Test]
    public void Subject_with_quoted_printable_words_is_joined_without_the_folding_space()
    {
        var message = Parse("Subject: =?ISO-8859-2?Q?Za=BF=F3=B3=E6_?=\r\n =?ISO-8859-2?Q?g=EA=B6l=B1?=");

        Assert.That(message.Subject, Is.EqualTo("Zażółć gęślą"));
    }

    [Test]
    public void Subject_sent_as_raw_utf8_is_decoded() =>
        Assert.That(Parse("Subject: Zażółć gęślą").Subject, Is.EqualTo("Zażółć gęślą"));

    [Test]
    public void Sender_name_and_address_are_separated()
    {
        var name = Convert.ToBase64String(Encoding.GetEncoding("iso-8859-2").GetBytes("Łukasz Żółty"));

        var message = Parse($"From: =?iso-8859-2?B?{name}?= <lukasz@example.com>");

        Assert.That(message.SenderName, Is.EqualTo("Łukasz Żółty"));
        Assert.That(message.SenderAddress, Is.EqualTo("lukasz@example.com"));
    }

    [Test]
    public void All_recipients_are_listed()
    {
        var message = Parse("To: \"Nowak, Anna\" <anna@example.com>, jan@example.com,\r\n Group: ewa@example.com;");

        Assert.That(message.RecipientName, Is.EqualTo("Nowak, Anna"));
        Assert.That(message.RecipientAddress, Is.EqualTo("anna@example.com; jan@example.com; ewa@example.com"));
    }

    [TestCase("From: Best offer <<win@spam.example>> !!", "win@spam.example")]
    [TestCase("From: win@spam.example", "win@spam.example")]
    [TestCase("From:", "")]
    public void Malformed_sender_still_gives_an_address(string header, string address) =>
        Assert.That(Parse(header).SenderAddress, Is.EqualTo(address));

    [Test]
    public void Characters_that_reverse_the_text_are_removed()
    {
        var name = Convert.ToBase64String(Encoding.UTF8.GetBytes("\u202Emoc.knab\u202C"));

        Assert.That(Parse($"From: =?utf-8?B?{name}?= <a@b.example>").SenderName, Is.EqualTo("moc.knab"));
    }

    [TestCase("mx.google.com; dkim=pass header.i=@shop.example header.s=s1 header.b=ab; spf=pass (google.com: domain of bounce@mail.shop.example designates 1.2.3.4 as permitted sender) smtp.mailfrom=bounce@Mail.Shop.example; dmarc=pass (p=NONE) header.from=shop.example", "mail.shop.example", AuthenticationOutcome.Pass)]
    [TestCase("spf=softfail (sender IP is 1.2.3.4) smtp.mailfrom=spam.example; dkim=none (message not signed) header.d=none;", "spam.example", AuthenticationOutcome.SoftFail)]
    [TestCase("mx.example.com;\r\n\tspf=fail (reason (nested; smtp.mailfrom=fake.example)) smtp.mailfrom=\"real.example\"", "real.example", AuthenticationOutcome.Fail)]
    [TestCase("mx.example.com; spf=none smtp.mailfrom=<>", "", AuthenticationOutcome.None)]
    [TestCase("mx.example.com; dkim=pass header.d=example.com", "", AuthenticationOutcome.Unknown)]
    public void Spf_domain_and_result_come_from_the_server_report(string header, string domain, AuthenticationOutcome outcome)
    {
        var message = Parse($"Authentication-Results: {header}");

        Assert.That(message.SpfDomain, Is.EqualTo(domain));
        Assert.That(message.SpfOutcome, Is.EqualTo(outcome));
    }

    [Test]
    public void Spf_domain_is_taken_from_the_first_report_that_contains_it()
    {
        var message = Parse(
            "Authentication-Results: dmarc.example; dmarc=pass header.from=a.example\r\n"
            + "Authentication-Results: spf.example; spf=pass smtp.mailfrom=first@b.example\r\n"
            + "Authentication-Results: old.example; spf=fail smtp.mailfrom=c.example");

        Assert.That(message.SpfDomain, Is.EqualTo("b.example"));
        Assert.That(message.SpfOutcome, Is.EqualTo(AuthenticationOutcome.Pass));
    }

    [Test]
    public void Dkim_domain_comes_from_the_first_signature_and_its_own_result()
    {
        var message = Parse(
            "Authentication-Results: mx.example; dkim=fail header.d=second.example; dkim=pass header.d=first.example\r\n"
            + "DKIM-Signature: v=1; a=rsa-sha256; bh=d=wrong; c=relaxed/relaxed;\r\n d=First.exa\r\n mple; s=k1\r\n"
            + "DKIM-Signature: v=1; d=second.example; s=k1");

        Assert.That(message.DkimDomain, Is.EqualTo("first.example"));
        Assert.That(message.DkimOutcome, Is.EqualTo(AuthenticationOutcome.Pass));
    }

    [Test]
    public void Dkim_result_of_another_domain_is_not_shown()
    {
        var message = Parse(
            "Authentication-Results: mx.example; dkim=pass header.d=other.example\r\nDKIM-Signature: v=1; d=spam.example");

        Assert.That(message.DkimOutcome, Is.EqualTo(AuthenticationOutcome.Unknown));
    }

    [Test]
    public void Date_header_is_not_used()
    {
        const string headers = "Message-ID: <1@a.example>\r\nSubject: Hello\r\n";

        var message = Parse(headers + "Date: Sat, 19 Dec 2037 08:30:00 +0200");

        Assert.That(HeaderParser.RequiredHeaders, Does.Not.Contain(HeaderId.Date));
        Assert.That(message.ReceivedAt, Is.EqualTo(ReceivedAt));
        Assert.That(message, Is.EqualTo(Parse(headers + "Date: yesterday evening")));
    }

    [Test]
    public void Key_is_the_same_after_moving_a_message_to_another_folder()
    {
        const string headers = "Message-ID: <1@a.example>\r\nSubject: Hello";

        var inbox = Parse(headers);
        var spam = Parse(headers, folder: MailFolderKind.Spam, uid: 99, receivedAt: ReceivedAt.ToOffset(TimeSpan.FromHours(1)));

        Assert.That(spam.Key, Is.EqualTo(inbox.Key));
    }

    [Test]
    public void Key_differs_for_other_messages_with_a_repeated_or_missing_identifier()
    {
        string[] keys =
        [
            Parse("Message-ID: <1@a.example>\r\nSubject: One").Key,
            Parse("Message-ID: <1@a.example>\r\nSubject: Two").Key,
            Parse("Message-ID: <1@a.example>\r\nSubject: One", receivedAt: ReceivedAt.AddSeconds(1)).Key,
            Parse("Subject: One").Key,
            Parse("Subject: One", receivedAt: ReceivedAt.AddSeconds(1)).Key,
            Parse("Subject: One", account: Guid.NewGuid()).Key,
        ];

        Assert.That(keys, Is.Unique);
    }

    private static MailHeader Parse(
        string headers,
        MailFolderKind folder = MailFolderKind.Inbox,
        uint uid = 1,
        DateTimeOffset? receivedAt = null,
        Guid? account = null)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(headers + "\r\n\r\n"));
        return HeaderParser.Parse(account ?? Account, folder, uid, receivedAt ?? ReceivedAt, HeaderList.Load(stream));
    }
}
