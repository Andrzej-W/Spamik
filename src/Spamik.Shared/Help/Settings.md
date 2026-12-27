# Settings

Every change is saved and works at once. The only exception is the language, which changes after the application restarts.

## General

- **Start automatically after sign-in to Windows**: the application starts without opening its window and shows only an icon next to the clock. It uses a shortcut in the Startup folder.
- **Language**: English, Polish or the same as Windows. Numbers and dates always have the format set in Windows.
- **Theme**: dark, light or the same as Windows.

## Checking mail

- **Check mail servers every**: how often the application looks for new messages, from 1 to 15 minutes. It does this also when the window is closed.
- **Download messages from the last days (1–30)**: for how many days the application keeps and shows messages. Older ones disappear only from the application and stay on the server.

> If you increase the number of days, the application also downloads older messages and treats them as new, so all rules apply to them.

## Deleting spam

At first **Delete messages that match rules** is turned off. The application then deletes nothing and only counts how many messages each rule matches. On the left side of the window, next to every folder, it also shows how many messages it considers spam, for example `6/10`. This is a good way to start safely:

1. Define a few rules in the message list.
2. For a few days, check which messages have a number in the **Rules** column.
3. If none of them is important, turn deletion on.

After turning deletion on, choose the method:

- **Move to the trash**: messages go to the trash on the server, so you can recover them after a mistake.
- **Delete without the trash**: messages disappear at once and forever. Choose this method only when you are sure that your rules are good.

Turning deletion on does not affect messages that the application has checked earlier. To delete them too, click **Apply rules to all messages** at the top of the window. The **Deleted messages** view shows what the application has deleted.

## Password that protects data

The application encrypts mail passwords, downloaded messages and the history. They are protected by a password that you set before adding the first server. It must have at least 8 characters. It is not your mail password, and it is best to use a different one.

Windows remembers it for your account, so you do not have to enter it every day. You will need it after moving the data to another computer or reinstalling Windows. Keep it in a safe place.

- **Change password…** sets a new password after you enter the current one. Nothing is deleted.
- **Forgotten password…** sets a new password without the old one. Mail passwords, downloaded messages and the history of deleted messages are then removed from this computer. Rules, their statistics, settings and the list of servers stay, but you have to enter the password of every server again.

If Windows cannot unlock the data, a warning with the **Enter password…** button appears at the top of the window. Mail is not checked until you enter the password.

*Technical details:* the data is encrypted with AES-256-GCM and a random key. The key is protected by the DPAPI mechanism of Windows and by a key derived from your password (PBKDF2, 600,000 iterations). The password itself is not stored anywhere.

## Data and version

The **Open folder** button shows the folder with the files of the application:

| File | Content |
| --- | ------ |
| `settings.json` | Settings and servers. Mail passwords in it are encrypted. |
| `rules.json` | Rules and trusted senders, not encrypted. |
| `statistics.json` | The number of matches of each rule. |
| `history.json` | Deleted messages, encrypted. |
| `mailbox-….json` | Downloaded messages, a separate encrypted file for every server. |
| `logs` | The error log, without data from messages. |

To move the application to another computer, exit it and copy the content of this folder to the data folder of the application on the new computer. The same view shows its location there. After starting, the application asks for the password.

## The application works in the background

Closing the window does not end the application. Its icon stays next to the clock, sometimes hidden under an arrow:

- a click on the icon opens the window,
- a right click and choosing **Exit** ends the application. Mail is then not checked.
