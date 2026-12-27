# Deleted messages

Here you can check what the application has deleted in the last 90 days. Look at this list especially after adding new rules, to make sure that nothing important has disappeared.

The list is empty until you turn on **Delete messages that match rules** in the **Settings** view. It does not contain messages deleted in other ways, for example in your mail program.

## Table columns

| Column | Meaning |
| --- | ------- |
| **Deleted** | When the application deleted the message. |
| **Rules** | Numbers of the rules that classified the message as spam. |
| **Sender name**, **Sender address** | The sender of the message. |
| **Subject** | The subject of the message. |
| **Received** | When the server received the message. |
| **Server** | The name of the server from the **Mail servers** view. |
| **Folder** | The folder from which the message was deleted. |
| **Method** | **To the trash**: the message was moved to the trash on the server. **Permanently**: the message was deleted without the trash. |

You can sort, filter and search the table in the same way as the message list. The **Columns…** button lets you choose which columns are displayed.

## How to recover a message

You can recover only a message that has **To the trash** in the **Method** column.

1. Find the rule with the number from the **Rules** column, and correct it or turn it off in the **Rules** view. You can also add the sender in the **Trusted senders** view.
2. Open the trash in your mail program or on the website of your mail service, and move the message to your inbox.

> Keep this order. For the application a restored message is a new one, so a rule that has not been corrected could delete it again at once.

Do not wait too long, because many servers empty the trash by themselves, often after 30 days. A message marked **Permanently** cannot be recovered.

## Clearing the history

The **Clear history** button removes the whole list. It does not change anything on mail servers or in the statistics of rules. Entries older than 90 days disappear by themselves.

The history contains data from messages, so it is encrypted on the disk.
