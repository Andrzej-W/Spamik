# Ustawienia

Każda zmiana jest zapisywana i działa od razu. Wyjątkiem jest język, który zmienia się po ponownym uruchomieniu programu.

## Ogólne

- **Uruchamiaj automatycznie po zalogowaniu do Windows**: program uruchomi się bez otwierania okna i pokaże tylko ikonę obok zegara. Służy do tego skrót w folderze Autostart.
- **Język**: polski, angielski lub taki jak w Windows. Liczby i daty mają zawsze format ustawiony w Windows.
- **Motyw**: ciemny, jasny lub taki jak w Windows.

## Sprawdzanie poczty

- **Sprawdzaj serwery pocztowe co**: jak często program szuka nowych wiadomości, od 1 do 15 minut. Robi to także wtedy, gdy okno jest zamknięte.
- **Pobieraj wiadomości z ostatnich dni (1–30)**: z ilu dni program przechowuje i pokazuje wiadomości. Starsze znikają tylko z programu, a na serwerze pozostają.

> Jeśli zwiększysz liczbę dni, program pobierze także starsze wiadomości i potraktuje je jak nowe. Obejmą je więc wszystkie reguły.

## Usuwanie spamu

Na początku opcja **Usuwaj wiadomości pasujące do reguł** jest wyłączona. Program niczego wtedy nie usuwa, tylko liczy, ile wiadomości obejmuje każda reguła. Z lewej strony okna, obok każdego folderu, pokazuje też, ile wiadomości uznaje za spam, np. `6/10`. To dobry sposób na bezpieczny początek:

1. Zdefiniuj kilka reguł na liście wiadomości.
2. Przez kilka dni sprawdzaj, które wiadomości mają numer w kolumnie **Reguły**.
3. Jeśli nie ma wśród nich niczego ważnego, włącz usuwanie.

Po włączeniu usuwania wybierz sposób:

- **Przenoś do kosza**: wiadomości trafiają do kosza na serwerze, więc w razie pomyłki można je odzyskać.
- **Usuwaj z pominięciem kosza**: wiadomości od razu znikają na zawsze. Wybierz ten sposób dopiero wtedy, gdy masz pewność, że reguły są dobre.

Włączenie usuwania nie dotyczy wiadomości, które program sprawdził wcześniej. Aby usunąć także te, kliknij u góry okna **Zastosuj reguły do wszystkich wiadomości**. To, co program usunął, zobaczysz w widoku **Usunięte wiadomości**.

## Hasło chroniące dane

Program szyfruje hasła do poczty, pobrane wiadomości i historię. Chroni je hasło, które ustawiasz przed dodaniem pierwszego serwera. Musi mieć co najmniej 8 znaków. Nie jest to hasło do poczty i najlepiej, żeby było inne.

Windows pamięta je dla Twojego konta, więc na co dzień nie trzeba go wpisywać. Będzie potrzebne po przeniesieniu danych na inny komputer lub po ponownej instalacji Windows. Zapisz je w bezpiecznym miejscu.

- **Zmień hasło…** ustawia nowe hasło po podaniu obecnego. Nic nie zostaje usunięte.
- **Nie pamiętam hasła…** ustawia nowe hasło bez znajomości starego. Z tego komputera znikają wtedy hasła do poczty, pobrane wiadomości i historia usuniętych wiadomości. Reguły, ich statystyki, ustawienia i lista serwerów pozostają, ale do każdego serwera trzeba ponownie podać hasło.

Jeśli Windows nie może odblokować danych, u góry okna pojawia się ostrzeżenie z przyciskiem **Podaj hasło…**. Dopóki go nie podasz, poczta nie jest sprawdzana.

*Szczegóły techniczne:* dane są zaszyfrowane algorytmem AES-256-GCM z losowym kluczem. Klucz chronią mechanizm DPAPI systemu Windows oraz klucz wyprowadzony z Twojego hasła (PBKDF2, 600 000 iteracji). Samo hasło nie jest nigdzie zapisane.

## Dane i wersja

Przycisk **Otwórz folder** pokazuje katalog z plikami programu:

| Plik | Zawartość |
| --- | ------ |
| `settings.json` | Ustawienia i serwery. Hasła do poczty są w nim zaszyfrowane. |
| `rules.json` | Reguły i zaufani nadawcy, bez szyfrowania. |
| `statistics.json` | Liczba trafień każdej reguły. |
| `history.json` | Usunięte wiadomości, zaszyfrowane. |
| `mailbox-….json` | Pobrane wiadomości, osobny zaszyfrowany plik dla każdego serwera. |
| `logs` | Dziennik błędów, bez danych z wiadomości. |

Aby przenieść program na inny komputer, zakończ jego działanie i skopiuj zawartość tego katalogu do katalogu danych programu na nowym komputerze. Jego położenie pokazuje tam ten sam widok. Po uruchomieniu program poprosi o hasło.

## Program działa w tle

Zamknięcie okna nie kończy działania programu. Jego ikona pozostaje obok zegara, czasem ukryta pod strzałką:

- kliknięcie ikony otwiera okno,
- kliknięcie prawym przyciskiem myszy i wybranie **Zamknij** kończy działanie programu. Poczta nie jest wtedy sprawdzana.
