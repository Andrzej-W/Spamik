# Message list

This view shows the messages of one folder on a mail server. Below the table there is an editor in which you create rules that recognize spam.

The application downloads only message headers: the sender, recipient, subject and technical data. It does not download the content or attachments, and it does not mark messages as read.

## How to get rid of spam from a sender

1. Select a message in the table.
2. Look at the rule that the application has proposed below the table. The proposed condition is usually enough: the sender address is the same as in the selected message.
3. Check how many downloaded messages match the rule. The **Show…** button lists them in a separate window, which you can move and resize.
4. Click **Add rule**. The number of the rule appears in the **Rules** column of every message that the rule matches.

> By itself, a new rule works only for messages that arrive later. To apply it to earlier messages as well, click **Apply rules to all messages**. Messages are deleted only when **Delete messages that match rules** is turned on in the **Settings** view. Otherwise the application only counts matches.

## Buttons at the top of the window

- **Check now** (the F5 key) downloads new messages from all active servers and applies the rules only to them. The application also does this by itself every few minutes.
- **Apply rules to all messages** downloads new messages and then applies the rules to all downloaded ones, including those checked before. If deletion is turned on, the application asks you to confirm first.

## The panel on the left side of the window

The number next to a folder tells how many messages have been downloaded from it. When deleting spam is turned off, there are two numbers. For example, `6/10` means that 6 of 10 messages match the enabled rules. They are the same messages that have a number in the **Rules** column. The application counts them also in a folder to which the rules are not applied.

To change the width of the panel, drag its right edge. The application remembers it. In a narrow window the panel may be narrower for a while, to leave space for the rest of the view.

## Table columns

| Column | Meaning |
| --- | ------- |
| **Rules** | Numbers of enabled rules that classify the message as spam. An empty cell means that no rule matches it. |
| **Sender name** | The name entered by the sender. It can be anything, so spammers often use it to pretend to be a well-known company. |
| **Sender address** | The email address of the sender. |
| **Subject** | The subject of the message. |
| **Received** | The date and time when the server received the message. The application does not use the date given by the sender, because it can be false. |
| **SPF domain** | The domain from which the message was sent, according to the server. It often belongs to a mass mailing company. |
| **DKIM domain** | The domain that digitally signed the message. |
| **Recipient name**, **Recipient address** | The person to whom the message is addressed. In spam this is often not your address. |
| **SPF result**, **DKIM result** | The result of the sender check made by the server, for example **passed** or **failed**. These columns are hidden at first. |

A sender address is easy to forge. The SPF and DKIM domains tell more about the real origin of a message, especially when the result is **passed**. If spam keeps coming from different addresses but with the same SPF or DKIM domain, create a rule with that domain.

## Working with the table

- *Sorting:* click a column header. Another click reverses the order. To sort by several columns, click their headers while holding down the Shift key.
- *Filtering:* point to a column header and click the filter icon that appears in it.
- *Searching:* enter a text in the box above the table.
- *Column layout:* drag a header to move the column, or drag its edge to change the width. The **Columns…** button lets you choose which columns are displayed.
- *Window layout:* drag the border between the table and the rule editor.

The application remembers the column layout and sorting of every table. It does not remember filters, because they contain data from messages and the settings file is not fully encrypted.

## Defining a rule

A rule consists of at least one condition. Above the conditions you choose when a message is spam:

- **all conditions**: when it meets every one of them. The more conditions, the fewer messages the rule matches.
- **any condition**: when it meets at least one.

A condition is a column, a comparison and a text. When you change the column, the application enters the text from the selected message, and you can edit it. For example, the address `offer@shop.example` meets each of these conditions:

| Comparison | Text |
| ---- | ------ |
| **is exactly** | `offer@shop.example` |
| **starts with** | `offer@` |
| **ends with** | `@shop.example` |
| **contains** | `shop` |

The **Add condition** button adds another condition, and the button with a cross at the end of a row removes one.

When texts are compared:

- upper and lower case letters are the same, but letters with diacritics differ from those without them (`a` and `ą`),
- spaces at the beginning and at the end of the text matter,
- the application ignores invisible characters that spammers use to split words,
- if a message has several senders or recipients, the column contains all of them, separated with semicolons. To find one of them, use the **contains** comparison.

### Warnings

The application warns you when a rule could also match messages that you want to keep. This happens when:

- the rule covers a whole domain used by many senders, such as `gmail.com`, `wp.pl` or a mass mailing service,
- the searched text is shorter than 4 characters and the comparison is not **is exactly**.

You can still save such a rule, but it is better to add one more condition, for example with the subject, and choose **all conditions**.

## A message that already has a rule

The first rule that matches the message is displayed below the table. If there are more, the arrow buttons next to the rule number show the next and the previous one.

- **Save changes** and **Discard changes** finish editing. If you change something in a rule and select another message without saving, the application asks whether to discard the changes.
- **Delete rule** deletes the rule with its statistics.
- The **Enabled** switch lets you turn a rule off for some time without deleting it. This change has to be saved too.
- **New rule for this message** adds another rule.

Rules are shared by all servers. The full list is in the **Rules** view.

## A wanted message in the spam folder

Select it and click **Trust sender**. From now on no rule matches messages from this address. The application does not move the message to your inbox. Do it in your mail program or on the website of your mail service. The list of trusted addresses is in the **Trusted senders** view.

## Common questions

### Why can I not see a message that is in the folder?

The application downloads only messages from the last days, seven at first. You can change this number in the **Settings** view. In the inbox, subfolders are ignored.

### Why was a message that matches a rule not deleted?

- Deletion may be turned off. The lower right corner of the window tells you about it.
- The message may have been checked before the rule was created. In that case click **Apply rules to all messages**.
- Rules may not be applied to this folder. A note below the folder name tells you about it. For the inbox you can turn them on by editing the server in the **Mail servers** view.
- The server may have reported an error. It is described in the **Mail servers** view, in the **Status** column. The application tries again at the next check.
