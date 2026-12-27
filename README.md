# Spamik

Program do automatycznego usuwania spamu od znanych nadawców.

> UWAGA: Program został stworzony w ramach eksperymentu w 100% przez Claude Code Opus 5.6 - patrz PROMPT.md. Ani jedna linia kodu ani tekstu pomocy nie została napisana przez człowieka.

## Opis

Spamik działa w zasobniku systemu Windows. Łączy się z serwerami IMAP, odczytuje nagłówki najnowszych wiadomości z folderu ze spamem (oraz z folderu odebrane, jeśli użytkownik tak ustawił) i usuwa te, które pasują do reguł zdefiniowanych przez użytkownika. Po zainstalowaniu program tylko zlicza trafienia. Usuwanie trzeba włączyć w ustawieniach.

Program ma dwie wersje o takiej samej funkcjonalności. Różnią się biblioteką użytą do wyświetlania okna:

| Aplikacja | Interfejs użytkownika |
| --- | --- |
| Spamik | WPF, komponenty DevExpress WPF. |
| SpamikB | Blazor Hybrid w oknie WinForms, komponenty DevExpress Blazor. |

Każda z nich ma własny instalator, ikonę i katalog danych, dlatego można je zainstalować i uruchomić jednocześnie. Reguły i ustawienia nie są między nimi wymieniane. Jeśli obie mają usuwać spam z tego samego konta, trzeba je skonfigurować osobno.

Do kont pocztowych program loguje się za pomocą nazwy użytkownika i hasła. Gmail i iCloud wymagają hasła aplikacji. Outlook.com nie jest obsługiwany, ponieważ wymaga OAuth 2.0.

Przycisk **Pomoc** w prawym górnym rogu okna (lub klawisz F1) wyświetla szczegółowy opis aktywnego widoku. Opis zmienia się po przejściu do innego widoku.

## Kompilacja

Wymagania: .NET SDK 11, licencja na DevExpress WPF i Blazor 26.2, dostęp do źródła pakietów NuGet tej firmy, Inno Setup 7 (tylko do utworzenia instalatora).

```powershell
dotnet build Spamik.slnx

# Testy
dotnet test --project tests/Spamik.Core.Tests/Spamik.Core.Tests.csproj
dotnet test --project tests/Spamik.Shared.Tests/Spamik.Shared.Tests.csproj
dotnet test --project tests/Spamik.Tests/Spamik.Tests.csproj
dotnet test --project tests/SpamikB.Tests/SpamikB.Tests.csproj

# Instalatory obu aplikacji, tworzone w folderze "artifacts"
pwsh installer/Build-Installer.ps1

# Instalator tylko jednej z nich
pwsh installer/Build-Installer.ps1 -Application SpamikB
```

| Folder | Zawartość |
| --- | --- |
| `src/Spamik.Core` | Dostęp do poczty, reguły, statystyki, szyfrowanie i pliki. Nie zależy od interfejsu użytkownika. |
| `src/Spamik.Shared` | Część wspólna obu aplikacji: ikona w zasobniku i jej menu, parametry uruchomienia, jedna działająca kopia, automatyczne uruchamianie, teksty w obu językach i modele widoków. Teksty pomocy są w plikach Markdown w podfolderze `Help`. |
| `src/Spamik` | Aplikacja WPF: okna i kontrolki. |
| `src/SpamikB` | Aplikacja Blazor Hybrid: okno WinForms z kontrolką WebView2 i komponenty Razor. |
| `tests` | Testy. Obsługa poczty jest testowana na serwerze IMAP działającym wewnątrz testów, a strony SpamikB za pomocą bUnit. Testy sprawdzają też, czy nazwy przycisków i pól pogrubione w tekstach pomocy są zgodne z interfejsem. |
| `installer` | Skrypty Inno Setup. `Common.iss` zawiera część wspólną, a na jego początku jest ustawiona wersja .NET pobierana w razie jej braku. |
| `tools` | Skrypt rysujący ikony obu aplikacji. |

## Wymagania

Obie aplikacje działają w 64-bitowych (x64) systemach Windows 10 (od wersji 1607), Windows 11 i Windows Server (od wersji 2016). Wymagają środowiska .NET Desktop Runtime 11, które instalator w razie potrzeby pobiera ze strony firmy Microsoft. SpamikB wymaga także środowiska Microsoft Edge WebView2, które jest częścią Windows 11, a w starszych systemach może wymagać osobnego zainstalowania. Jeśli go brakuje, program informuje o tym przy otwieraniu okna i proponuje otwarcie strony, z której można je pobrać. Sprawdzanie poczty działa także bez niego.

## Dane

Wszystkie pliki znajdują się w katalogu `%LOCALAPPDATA%\Spamik`, a w przypadku SpamikB w katalogu `%LOCALAPPDATA%\SpamikB`. Program nie zapisuje niczego w rejestrze systemu Windows. Środowisko WebView2, z którego korzysta SpamikB, przechowuje tam jedynie własne ustawienia techniczne, wspólne dla wszystkich programów, które go używają.

Hasła do poczty, pobrane nagłówki, historia usuniętych wiadomości i identyfikatory policzonych wiadomości są zaszyfrowane algorytmem AES-256-GCM. Losowy klucz jest chroniony przez system Windows (DPAPI) oraz hasłem użytkownika, które jest potrzebne po przeniesieniu plików na inny komputer. Reguły i pozostałe ustawienia nie są szyfrowane.

SpamikB ma w swoim katalogu dodatkowo folder `WebView2` z plikami roboczymi przeglądarki. Działa ona w trybie prywatnym, więc nie zapisuje w nim niczego z wyświetlanych danych.

## Parametry uruchomienia

| Parametr | Znaczenie |
| --- | --- |
| `--show` | Otwiera okno po uruchomieniu. |
| `--autostart` | Używany przez skrót w folderze Autostart. Program kończy działanie, jeśli użytkownik wyłączył automatyczne uruchamianie. |
| `--exit` | Zamyka działający program i czeka na jego zakończenie. |
| `--data <katalog>` | Używa innego katalogu danych, np. do testów. |
