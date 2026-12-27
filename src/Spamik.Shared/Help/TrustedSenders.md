# Trusted senders

No rule matches messages from trusted senders, so the application never deletes them. Add people and companies whose messages are important to you but sometimes end up in the spam folder.

## Adding a sender

Enter an address or a domain in the box above the list and click **Add** or press Enter. The button is not available until the text is a valid address or domain.

| Entry | Who is trusted |
| --- | ------ |
| `anna@example.com` | Only this address. |
| `example.com` | All addresses in this domain and its subdomains, such as `john@example.com` and `john@mail.example.com`. |
| `@example.com` | The same as `example.com`. |

Upper and lower case letters are the same.

You can also add a sender in the message list: select a message and click **Trust sender**.

## Removing a sender

Select an entry in the list and click **Delete**. From now on the rules are applied again to new messages from this sender.

## Good to know

- Trust protects messages only from the rules of this application. The mail server still decides what goes to the spam folder. The application does not move messages between folders.
- Do not add whole domains of public mail services, such as `gmail.com` or `wp.pl`. The application would then trust everyone who has an account there, including spammers.
- A sender address can be forged. If someone pretends to be a trusted sender, the rules do not match such a message, so stay careful.
- If a message has several senders, it is enough that one of them is trusted.
