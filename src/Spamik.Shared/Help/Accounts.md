# Mail servers

Here you enter the mail accounts that the application should check. You can add any number of accounts available through the IMAP protocol, which most mail programs use.

## Adding a server

1. Click **Add**. Before the first server, the application asks you to set a password that will protect your data. The help of the **Settings** view tells more about it.
2. Choose the service: Gmail, iCloud or **Other (IMAP)**.
3. Enter the user name and password. The user name is usually the whole email address.
4. Click **Test connection**. The application signs in to the server and displays the names of the folders it has found, or a description of the error.
5. Click **Save**. The application immediately downloads messages from the last days and applies the existing rules to them.

## Gmail and iCloud: app password

These services do not accept the normal password in other programs. You need to create an *app password*, which is a separate password for one program only. You can revoke it at any time without changing your main password. The **Open the page with app passwords** button opens the right page.

### Gmail

1. Turn on 2-Step Verification in your Google account if you do not use it yet.
2. On the page with app passwords, enter any name and create a password.
3. Copy the 16 displayed characters to the **App password** field. Spaces between them do not matter.

The page with passwords may not be available for work and school accounts or when Advanced Protection is turned on. See [Google help](https://support.google.com/accounts/answer/185833?hl=en) for details.

### iCloud

1. Turn on two-factor authentication in your Apple account if you do not use it yet.
2. On the page of your Apple account, in the “Sign-In and Security” section, select “App-Specific Passwords” and generate a password.
3. Paste it into the **App password** field.

As the user name, enter the part of your address before `@icloud.com`. If you cannot sign in, try the whole address. See [Apple help](https://support.apple.com/en-us/102654) for details.

> Changing the main password of a Google or Apple account revokes all its app passwords. You then need to create a new one and enter it by editing the server.

## Another IMAP server

The connection data is in the help pages of your mail provider, usually under “IMAP” or “mail program settings”.

| Field | Meaning |
| --- | ------ |
| **Server address and port** | For example `imap.example.com` and 993. |
| **Encryption** | Usually **TLS (usually port 993)**. Less often **STARTTLS (usually port 143)**. A connection without encryption is possible only to a server running on the same computer. |

Outlook.com, Hotmail and Live mail is not supported, because it requires another way of signing in (OAuth 2.0).

## Other fields

| Field | Meaning |
| --- | ------ |
| **Name** | The name displayed in the application. If you leave it empty, the application uses the user name. |
| **Spam folder**, **Trash** | The application usually recognizes these folders by itself. If it cannot, click **Test connection** and choose the folder from the list. |
| **Check this account** | Turn it off to stop checking the account for some time without deleting it. |
| **Also apply rules to the Inbox (without subfolders)** | At first rules work only in the spam folder. Turning this on does not affect messages that the application has downloaded earlier. |

## Changing and deleting

- **Edit** or a double click opens the data of a server. An empty password field with the text **Unchanged** means that the application uses the saved password.
- After a change of the server address or user name, the application removes the downloaded messages from this computer and downloads them again.
- **Delete** removes the server from the application with its downloaded data. Messages on the server, rules and the history do not change.
- To change the order of servers, drag a row to another place with the mouse (if the row begins with a dotted handle, drag the handle) or use **Move up** and **Move down**. The panel on the left has the same order.

## Server status and errors

The **Status** column shows the time of the last check or an error. The yellow bar at the top of the window and the application icon next to the clock also tell you about errors. An error of one server does not stop checking the others.

| Message | What to do |
| ---- | ------ |
| **The server rejected the user name or password.** | Check both. In Gmail and iCloud use an app password. Some providers also require turning on IMAP access in the mail settings. |
| **Cannot connect to the server.** | Check your internet connection, the address, port and encryption. |
| **The certificate of the server is not trusted.** | The application ended the connection before it sent the password. Check the server address. If it is correct, ask your mail provider. |
| **The spam folder was not found. Choose it in the server settings.** | Edit the server, click **Test connection** and choose the folder from the list. |
| **The trash folder was not found. Choose it in the server settings.** | Do the same for the trash. Until the application knows the trash, it does not delete messages that should go there. |
| **The server refused to delete messages.** | The application tries again at the next check. |
| **The password is missing. Edit the server and enter it.** | Enter the password again. This happens after setting a new data password without knowing the old one. |

## Security

Mail passwords are stored only on this computer, and they are encrypted. The application sends each of them only to its own server.
