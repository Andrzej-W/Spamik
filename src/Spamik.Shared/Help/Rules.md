# Rules

This view shows all your rules and how often they catch spam. Here you can check which ones are effective, improve them and delete those you do not need. Rules work for messages from all mail servers.

New rules are created in the message list: choose the **Spam** or **Inbox** folder on the left, select a message and click **Add rule** below the table.

## Table columns

| Column | Meaning |
| --- | ------- |
| **No.** | The permanent number of the rule. The number of a deleted rule is never used again, so there can be gaps in the numbering. |
| **Enabled** | Whether the rule works. |
| **Conditions** | The conditions that a message has to meet. |
| **7 days**, **30 days**, **90 days** | How many messages the rule classified as spam in this period, including today. |
| **Last match** | The last day on which the rule classified a message as spam. |
| **Modified** | When the conditions of the rule were last changed. |
| **Created** | When the rule was created. This column is hidden at first. |
| **Not used** | Whether the rule is enabled but has not classified any message as spam for 90 days. |

You can sort, filter and search the table in the same way as the message list. The **Columns…** button lets you choose which columns are displayed.

## Changing and deleting a rule

Select a rule in the table. The editor appears below it.

- Correct the conditions and click **Save changes**. The **Discard changes** button restores the saved version.
- The **Enabled** switch lets you turn the rule off for some time. This change has to be saved too. A disabled rule works as if it did not exist.
- **Delete rule** deletes the rule with its statistics.
- **Show…** lists the downloaded messages that meet the conditions. Use it after every change to make sure that the rule does not match wanted messages.

The help of the message list describes the comparisons and warnings.

> Changing the conditions resets the statistics of the rule, because the previous numbers were about other conditions. Turning a rule on or off does not reset them.

By itself, a changed rule works only for messages that arrive later. To apply it to earlier messages as well, click **Apply rules to all messages**.

## How statistics work

- The application counts matches also when deleting spam is turned off. This lets you watch a new rule for a few days before you turn deletion on.
- Every message is counted only once for a rule, even if it was checked many times.
- If a message meets the conditions of several rules, it is counted for each of them.

## Deleting rules that are not used

Spammers often change their addresses, so some rules are no longer needed after a while. The **Delete unused** button deletes all rules marked in the **Not used** column. First the application displays their numbers and asks you to confirm.

These rules are never treated as not used:

- rules created, changed or enabled again in the last 90 days, because they have not had enough time to prove useful,
- disabled rules.
