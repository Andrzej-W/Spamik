# Serwery pocztowe

Tu podajesz konta pocztowe, które program ma sprawdzać. Możesz dodać dowolną liczbę kont dostępnych przez protokół IMAP, z którego korzysta większość programów pocztowych.

## Dodawanie serwera

1. Kliknij **Dodaj**. Przy pierwszym serwerze program poprosi najpierw o ustawienie hasła, które będzie chronić Twoje dane. Więcej o nim znajdziesz w pomocy widoku **Ustawienia**.
2. Wybierz usługę: Gmail, iCloud lub **Inna (IMAP)**.
3. Podaj nazwę użytkownika i hasło. Nazwą użytkownika jest zwykle cały adres e-mail.
4. Kliknij **Sprawdź połączenie**. Program zaloguje się na serwer i poda nazwy znalezionych folderów albo opis błędu.
5. Kliknij **Zapisz**. Program od razu pobierze wiadomości z ostatnich dni i zastosuje do nich istniejące reguły.

## Gmail i iCloud: hasło aplikacji

Te usługi nie przyjmują w innych programach zwykłego hasła. Trzeba utworzyć *hasło aplikacji*, czyli osobne hasło tylko dla jednego programu. Możesz je w każdej chwili unieważnić, nie zmieniając głównego hasła. Odpowiednią stronę otwiera przycisk **Otwórz stronę z hasłami aplikacji**.

### Gmail

1. Włącz na koncie Google weryfikację dwuetapową, jeśli jeszcze jej nie używasz.
2. Na stronie z hasłami aplikacji wpisz dowolną nazwę i utwórz hasło.
3. Skopiuj 16 wyświetlonych znaków do pola **Hasło aplikacji**. Spacje między nimi nie mają znaczenia.

Strona z hasłami może być niedostępna na kontach służbowych i szkolnych oraz przy włączonej Ochronie zaawansowanej. Szczegóły podaje [pomoc Google](https://support.google.com/accounts/answer/185833?hl=pl).

### iCloud

1. Włącz na koncie Apple uwierzytelnianie dwupoziomowe, jeśli jeszcze go nie używasz.
2. Na stronie konta Apple w sekcji „Logowanie i zabezpieczenia” wybierz „Hasła aplikacji” i wygeneruj hasło.
3. Wklej je do pola **Hasło aplikacji**.

Jako nazwę użytkownika podaj część adresu przed `@icloud.com`. Jeśli logowanie się nie uda, spróbuj podać cały adres. Szczegóły podaje [pomoc Apple](https://support.apple.com/pl-pl/102654).

> Zmiana głównego hasła do konta Google lub Apple unieważnia wszystkie hasła aplikacji. Trzeba wtedy utworzyć nowe i podać je w edycji serwera.

## Inny serwer IMAP

Dane połączenia znajdziesz na stronach pomocy swojego dostawcy poczty, zwykle pod hasłem „IMAP” lub „konfiguracja programu pocztowego”.

| Pole | Znaczenie |
| --- | ------ |
| **Adres serwera i port** | Na przykład `imap.example.com` i 993. |
| **Szyfrowanie** | Najczęściej **TLS (zwykle port 993)**. Rzadziej **STARTTLS (zwykle port 143)**. Połączenie bez szyfrowania jest możliwe tylko z serwerem działającym na tym samym komputerze. |

Poczta Outlook.com, Hotmail i Live nie jest obsługiwana, bo wymaga innego sposobu logowania (OAuth 2.0).

## Pozostałe pola

| Pole | Znaczenie |
| --- | ------ |
| **Nazwa** | Nazwa wyświetlana w programie. Jeśli ją pominiesz, program użyje nazwy użytkownika. |
| **Folder ze spamem**, **Kosz** | Program zwykle sam rozpoznaje te foldery. Jeśli mu się nie uda, kliknij **Sprawdź połączenie** i wybierz folder z listy. |
| **Sprawdzaj to konto** | Wyłącz, aby na jakiś czas przestać sprawdzać konto bez usuwania go. |
| **Stosuj reguły także do folderu Odebrane (bez podfolderów)** | Na początku reguły działają tylko w folderze ze spamem. Włączenie tej opcji nie obejmuje wiadomości, które program pobrał wcześniej. |

## Zmienianie i usuwanie

- **Edytuj** albo dwukrotne kliknięcie otwiera dane serwera. Puste pole hasła z napisem **Bez zmian** oznacza, że program użyje zapisanego hasła.
- Po zmianie adresu serwera lub nazwy użytkownika program usuwa pobrane wiadomości z tego komputera i pobiera je od nowa.
- **Usuń** usuwa serwer z programu razem z pobranymi danymi. Wiadomości na serwerze, reguły i historia pozostają bez zmian.
- Aby zmienić kolejność serwerów, przeciągnij wiersz myszą w inne miejsce (jeśli wiersz zaczyna się uchwytem z kropek, złap za ten uchwyt) albo użyj przycisków **W górę** i **W dół**. Panel po lewej stronie ma taką samą kolejność.

## Stan serwera i błędy

Kolumna **Stan** pokazuje czas ostatniego sprawdzenia albo błąd. O błędach informują też żółty pasek u góry okna i ikona programu obok zegara. Błąd jednego serwera nie przerywa sprawdzania pozostałych.

| Komunikat | Co zrobić |
| ---- | ------ |
| **Serwer odrzucił nazwę użytkownika lub hasło.** | Sprawdź obie dane. W Gmailu i iCloud użyj hasła aplikacji. Niektórzy dostawcy wymagają też włączenia dostępu przez IMAP w ustawieniach poczty. |
| **Nie można połączyć się z serwerem.** | Sprawdź połączenie z internetem, adres, port i sposób szyfrowania. |
| **Certyfikat serwera nie jest zaufany.** | Program przerwał połączenie, zanim wysłał hasło. Sprawdź adres serwera. Jeśli jest poprawny, zapytaj dostawcę poczty. |
| **Nie znaleziono folderu ze spamem. Wskaż go w edycji serwera.** | Otwórz edycję serwera, kliknij **Sprawdź połączenie** i wybierz folder z listy. |
| **Nie znaleziono kosza. Wskaż go w edycji serwera.** | Zrób to samo dla kosza. Dopóki program nie zna kosza, nie usuwa wiadomości, które miały do niego trafić. |
| **Serwer odmówił usunięcia wiadomości.** | Program spróbuje ponownie przy następnym sprawdzaniu. |
| **Brakuje hasła. Podaj je w edycji serwera.** | Podaj hasło jeszcze raz. Dzieje się tak po ustawieniu nowego hasła chroniącego dane bez znajomości starego. |

## Bezpieczeństwo

Hasła do poczty są zapisane tylko na tym komputerze i zaszyfrowane. Program wysyła je wyłącznie do serwera, którego dotyczą.
