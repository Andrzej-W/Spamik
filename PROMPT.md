# Wymagania ogólne

Napisz program Spamik w języku C# z wykorzystaniem .NET 11, który będzie mógł być używany w 64-bitowych (x64) systemach Windows 10 (od wersji 1607), Windows 11 i Windows Server (od wersji 2016). Program jest przeznaczony do użytku prywatnego: dla mnie i ewentualnie kilku znajomych, bez publicznej dystrybucji.

Program ma mieć dwie wersje o takiej samej funkcjonalności: `Spamik` z interfejsem użytkownika w WPF i `SpamikB` z interfejsem w technologii Blazor Hybrid. Jeśli w opisie nie zaznaczono inaczej, dotyczy on obu wersji.

Program ma służyć do automatycznego kasowania spamu od znanych nadawców, tzn. takich, których użytkownik oznakował jako nadawców spamu. Do folderu przeznaczonego na spam najczęściej trafiają wiadomości, które faktycznie są spamem, ale czasami trafiają tam też wiadomości, które mogą być dla użytkownika ważne. Użytkownik traci codziennie dużo czasu, aby sprawdzić, czy któraś z wiadomości w folderze spam nie jest przypadkiem ważna. Program ma w tym użytkownika wyręczać, tzn. automatycznie kasować takie wiadomości z folderu `spam` oraz z folderu `odebrane`, które ze stuprocentową pewnością są spamem.

*Poniżej znajduje się opis sugerowanej funkcjonalności programu. Jeśli uznasz, że czegoś brakuje, albo jakąś funkcję można zaimplementować lepiej, to masz pełną swobodę wyboru lepszego rozwiązania. Podobnie w przypadku wykrycia jakiegoś błędu w opisie.*

## Technologia i wygląd

- Interfejs użytkownika ma być zbudowany z komponentów firmy DevExpress: w programie Spamik z komponentów WPF, a w programie SpamikB z komponentów Blazor. W razie potrzeby można używać pakietów NuGet, np. MailKit do obsługi poczty i Markdig do odczytywania tekstów pomocy.
- Komponenty Blazor mają być wyświetlane w oknie WinForms. Tak jak w programie Spamik ikona w zasobniku i jej menu pochodzą z WinForms, a program nie wymaga innego środowiska niż .NET Desktop Runtime i Microsoft Edge WebView2, które jest częścią systemu Windows 11, a w starszych systemach może wymagać osobnego zainstalowania.
- Logika programu (poczta, reguły, statystyki, szyfrowanie, pliki) ma być w osobnym projekcie `Spamik.Core`, niezależnym od interfejsu użytkownika. Projekt `Spamik.Shared` ma zawierać wszystko, co mogą współdzielić obie aplikacje: ikonę w zasobniku i jej menu, analizę parametrów uruchomienia, pilnowanie jednej kopii programu, automatyczne uruchamianie, teksty (także pomocy) i modele widoków. W projektach `Spamik` i `SpamikB` ma pozostać tylko to, co zależy od biblioteki interfejsu.
- Testy automatyczne mają być napisane z wykorzystaniem NUnit. Obsługa poczty ma być testowana na serwerze IMAP działającym wewnątrz testów, a komponenty Blazor za pomocą bUnit.
- Wygląd programu SpamikB ma być zbliżony do programu Spamik, ale nie musi być identyczny. Do rozmieszczania elementów mają służyć mechanizmy układu z biblioteki (np. `DxGridLayout`, `DxFormLayout`, `DxSplitter`), a nie współrzędne w pikselach.
- Program ma prawidłowo wyświetlać wszystkie elementy wizualne bez względu na skalowanie ekranu ustawione w systemie Windows. Ma też prawidłowo reagować na przesuwanie okna pomiędzy monitorami o różnych współczynnikach skalowania.
- Program ma się automatycznie dostosowywać do trybu ciemnego lub jasnego ustawionego w systemie Windows, chyba że użytkownik wybierze w konfiguracji motyw ciemny lub jasny. Wybrany motyw obejmuje wszystkie okna i menu programu. Służą do tego motywy z biblioteki DevExpress: w programie Spamik motywy oparte na Win11Light i Win11Dark, ze zmienionymi kolorami tła i ramek, a w programie SpamikB jasny i ciemny Fluent.
- Treść każdego widoku ma być umieszczona w panelach z cienkimi ramkami i lekko zaokrąglonymi rogami: osobny panel mają nagłówek widoku z przyciskami, tabela lub lista, edytor reguły i każda grupa ustawień. Kolor paneli ma się nieco różnić od tła okna. W obu motywach, także w jasnym, tło okna ma być nieco ciemniejsze niż panele. Menu i pasek stanu mają być oddzielone od reszty okna cienkimi liniami.
- Ikony mają być takie same w obu programach. W ciemnym motywie okno pomocy ma być nieco jaśniejsze niż okno główne, a tekst pomocy oraz teksty i ikony nieaktywnych pozycji menu mają być jasnoszare, żeby były mniej kontrastowe niż białe. W jasnym motywie okno pomocy ma mieć taki sam kolor jak tło okna głównego. Napisy i ikony nieaktywnych pozycji menu oraz poleceń w górnej części okna mają mieć takie same kolory w obu programach. W ciemnym motywie napisy poleceń mają być jasnoszare, a białe dopiero po wskazaniu myszą. W jasnym motywie napisy menu i poleceń mają być prawie czarne.
- Na przyciskach i w pozycjach menu mają być używane ikony z biblioteki DevExpress, takie same w obu aplikacjach. Teksty i ikony menu, paska poleceń i przycisków mają mieć w obu aplikacjach ten sam rozmiar, a tabele mogą mieć mniejszą czcionkę. Ikona samego programu (instalator, menu Start, zasobnik) ma być unikalnym, własnym projektem, nieco innym dla każdej aplikacji. Druga wersja tej ikony, z ostrzeżeniem, ma sygnalizować problemy w zasobniku.
- Elementy interfejsu mają być dostępne dla czytników ekranu.

## Działanie w zasobniku i okno programu

- Program po uruchomieniu ma wyświetlić jedynie ikonę w zasobniku (tray). Wyjątek: jeśli nie skonfigurowano jeszcze żadnego serwera pocztowego, okno ma się otworzyć samo.
- Pojedyncze kliknięcie ikony lewym przyciskiem myszy ma wyświetlać okno programu. Kliknięcie prawym przyciskiem ma wyświetlić menu z dwoma pozycjami: `Zamknij` oraz `Otwórz`. Funkcja `Zamknij` ma zakończyć działanie programu bez wyświetlania żadnego pytania. Funkcja `Otwórz` ma wyświetlić okno programu.
- Menu ikony ma wyglądać tak samo w obu programach: okienko z zaokrąglonymi rogami (w systemach starszych niż Windows 11 z prostymi), w kolorach wybranego motywu, z wyraźnymi, kolorowymi ikonami. Ma się otwierać z prawej strony wskaźnika myszy, z rogiem dokładnie przy wskaźniku: pod nim albo, gdy na dole ekranu brakuje miejsca, nad nim. Tylko przy prawej krawędzi ekranu ma się otwierać z lewej strony wskaźnika.
- Określenia lewy i prawy przycisk myszy dotyczą standardowego ustawienia przycisków. Jeśli w systemie Windows zamieniono ich funkcje, ma to być brane pod uwagę.
- Zamknięcie okna przyciskiem X ma je tylko ukryć, a program ma nadal działać w zasobniku. Ukryty program nie może być widoczny na liście programów, np. podczas naciskania klawiszy `Alt`+`Tab`.
- Podpowiedź ikony w zasobniku ma pokazywać wynik ostatniego sprawdzania poczty. Błędy połączenia i logowania mają być widoczne jako ikona z ostrzeżeniem i opis w podpowiedzi oraz jako pasek ostrzeżenia w oknie.
- Może działać tylko jedna kopia programu. Próba uruchomienia drugiej ma wyświetlić okno już działającej. Spamik i SpamikB mogą jednak działać jednocześnie, bo są niezależnymi aplikacjami.
- Jeśli brakuje środowiska WebView2, SpamikB ma o tym poinformować przy otwieraniu okna i zaproponować otwarcie strony, z której można je pobrać. Poczta ma być w tym czasie nadal sprawdzana. Awaria przeglądarki wyświetlającej okno ma zamknąć tylko to okno, a nie cały program.
- Nieoczekiwany błąd ma zostać zapisany w dzienniku i pokazany użytkownikowi, a program ma dalej działać. Jeśli SpamikB nie może wyświetlić części okna (np. strony lub panelu nawigacji), to w jej miejscu ma pokazać informację o tym i przycisk ponowienia próby, a reszta okna ma działać. Okno dialogowe, którego nie można wyświetlić, ma zostać zamknięte tak, jak po rezygnacji użytkownika.
- Okno ma po lewej stronie panel nawigacji. W górnej części panelu są nazwy serwerów pocztowych z folderami `Spam` i `Odebrane` (z liczbą wiadomości, opisaną niżej), a w dolnej kolejno `Reguły`, `Zaufani nadawcy`, `Usunięte wiadomości`, `Serwery pocztowe` i `Ustawienia`. Jeśli serwery nie mieszczą się w oknie, to ich lista ma się przewijać w górę i w dół (z widocznym paskiem przewijania), a pozycje z dolnej części mają być zawsze widoczne. Wybranie pozycji ani sprawdzenie poczty nie może zmieniać położenia przewiniętej listy. Zbyt długa nazwa serwera ma być skrócona wielokropkiem. Panel jest zawsze wyświetlany w pełnej postaci i nie ma przycisku, który go zwija. Na górze są przyciski sprawdzania poczty, a w tej samej linii przy prawej krawędzi okna przycisk `Pomoc`. Na dole, na całej szerokości okna, jest pasek stanu z wynikiem ostatniego sprawdzania (przy lewej krawędzi okna) i informacją, czy spam jest usuwany, czy tylko zliczany.
- Użytkownik ma mieć możliwość zmiany szerokości panelu nawigacji przez przeciągnięcie jego prawej krawędzi. Szerokość ma być zapamiętywana w pliku konfiguracyjnym. Panel nie może być węższy niż nazwy jego stałych pozycji ani tak szeroki, żeby brakowało miejsca na stronę. Jeśli okno jest zbyt wąskie dla wybranej szerokości, panel ma się zwęzić tylko na ten czas, a po poszerzeniu okna wrócić do szerokości wybranej przez użytkownika.
- Obok folderu ma być wyświetlana liczba pobranych z niego wiadomości. Jeśli usuwanie spamu jest wyłączone, przed nią ma być liczba wiadomości uznanych za spam, np. `6/10`, gdy na 10 wiadomości 6 to spam. Są to wiadomości, które pasują do co najmniej jednej włączonej reguły i nie pochodzą od zaufanego nadawcy, czyli te, które w tabeli mają numer reguły. W folderze `Odebrane` są liczone także wtedy, gdy reguły nie są do niego stosowane. Obok pustego folderu nie ma żadnej liczby. Liczby mają się zmieniać od razu po zmianie reguł, zaufanych nadawców i ustawień.
- Klawisz TAB ma przechodzić przez pola i przyciski na wszystkich stronach i we wszystkich oknach w kolejności, w jakiej są wyświetlane.
- Położenie i rozmiar okna mają być zapamiętywane w pliku konfiguracyjnym.
- W każdej tabeli, także w tabeli serwerów pocztowych i w oknie z wiadomościami pasującymi do reguły, program ma zapamiętywać w pliku konfiguracyjnym kolejność, szerokość i widoczność kolumn oraz sortowanie i odtwarzać je po ponownym uruchomieniu. Zmiana ma być zapisywana od razu, żeby nie zginęła, gdy program zostanie przerwany.

## Pomoc

- Przycisk `Pomoc` (F1) ma wyświetlać okienko z tekstem pomocy dla aktywnego widoku: listy wiadomości, reguł, zaufanych nadawców, usuniętych wiadomości, serwerów pocztowych lub ustawień. Po przejściu do innego widoku tekst w otwartym okienku ma się zmieniać.
- Okienko nie może blokować pracy w oknie programu. Użytkownik może zmieniać jego położenie i rozmiar, które mają być zapamiętywane w pliku konfiguracyjnym. W programie Spamik jest to osobne okno, które można przesunąć w dowolne miejsce ekranu, a w programie SpamikB okienko wewnątrz okna programu. Jeśli okno programu SpamikB jest mniejsze niż wtedy, gdy zapamiętano położenie, okienko otwierane przyciskiem ma się w nim zmieścić w całości.
- Teksty pomocy mają być napisane w plikach `*.md`, osobno dla każdego widoku i języka, wspólnie dla obu aplikacji, i wyświetlane z formatowaniem (nagłówki, listy, tabele, wyróżnione uwagi, odnośniki).
- Teksty mają być szczegółowe, ale zrozumiałe dla przeciętnego użytkownika. Szczegóły techniczne podaje się tylko tam, gdzie są potrzebne.
- Pogrubienie w tekstach pomocy oznacza dokładny napis z interfejsu użytkownika. Testy mają sprawdzać, czy taki napis istnieje w zasobach danego języka i czy obie wersje językowe mają ten sam układ.

## Język i formaty

- Obsługiwane są dwa języki: polski i angielski. Domyślnie na polskiej wersji systemu Windows program ma wyświetlać polski interfejs użytkownika, a na pozostałych angielski.
- Użytkownik ma mieć możliwość samodzielnej zmiany języka i ta decyzja ma zostać zapamiętana w pliku konfiguracyjnym. Zmiana działa po ponownym uruchomieniu programu, które program ma zaproponować.
- Liczby, daty i godziny mają być zawsze formatowane zgodnie z ustawieniami systemu Windows, niezależnie od wybranego języka.
- Wszystkie teksty, z wyjątkiem tekstów pomocy, mają być zdefiniowane w plikach zasobów `*.resx`. Językiem neutralnym jest angielski, co jest zdefiniowane w pliku `Directory.Build.props`.

# Pliki i bezpieczeństwo danych

## Pliki programu

Wszystkie pliki programu mają być zapisywane w wydzielonym katalogu: `%LOCALAPPDATA%\Spamik` dla programu Spamik i `%LOCALAPPDATA%\SpamikB` dla programu SpamikB. Program nie może zapisywać żadnych danych w rejestrze systemu Windows (robi to tylko instalator, rejestrując program na liście zainstalowanych aplikacji, oraz środowisko WebView2, które przechowuje tam własne ustawienia techniczne).

| Plik | Zawartość | Szyfrowanie |
| --- | --- | --- |
| `settings.json` | Konfiguracja, serwery pocztowe, układ okien i tabel | Tylko hasła do poczty i klucz szyfrujący |
| `rules.json` | Reguły i zaufani nadawcy | Brak |
| `statistics.json` | Dzienne liczniki trafień reguł i identyfikatory policzonych wiadomości | Tylko identyfikatory wiadomości |
| `history.json` | Historia usuniętych wiadomości | Cały |
| `mailbox-<id>.json` | Nagłówki wiadomości, oddzielny plik dla każdego serwera pocztowego | Cały |
| `logs\spamik.log` | Dziennik diagnostyczny do ok. 1 MB i jeden poprzedni plik, bez danych z wiadomości | Brak |
| `WebView2\` | Tylko SpamikB: pliki robocze przeglądarki, która działa w trybie prywatnym i nie zapisuje w nich wyświetlanych danych | Brak |

Zapis plików JSON ma minimalizować ryzyko utraty informacji, np. w przypadku awarii zasilania. Plik ma być zapisywany pod nazwą `*.json.new`, następnie nazwa dotychczasowego pliku ma być zmieniona na `*.json.bak` i w ostatnim kroku nazwę `*.json.new` należy zmienić na `*.json`. Jeśli przy odczycie pliku `*.json` brakuje lub jest uszkodzony, program ma odtworzyć dane z `*.json.new` lub `*.json.bak`, a uszkodzony plik zachować z rozszerzeniem `.damaged`.

## Szyfrowanie

- Zaszyfrowane mają być hasła do poczty oraz wszystkie dane odczytywane z serwerów pocztowych: nagłówki wiadomości, historia usuniętych wiadomości i identyfikatory wiadomości w statystykach. Reguły mają pozostać niezaszyfrowane, aby przetrwały utratę hasła.
- Dane mają być szyfrowane algorytmem AES-256-GCM przy użyciu losowego klucza. Klucz ma być zapisany w pliku konfiguracyjnym w dwóch postaciach: zaszyfrowany kluczem wyprowadzonym z hasła użytkownika (PBKDF2, SHA-512, 600 000 iteracji) oraz zaszyfrowany mechanizmem systemu Windows (DPAPI). Samo hasło użytkownika nie jest nigdzie zapisywane.
- Program uruchomiony na tym samym systemie Windows i na tym samym koncie użytkownika ma automatycznie odszyfrować klucz, bez pytania o hasło.
- Jeśli pliki zostaną skopiowane na inny komputer lub na inne konto użytkownika, program ma wykryć, że nie może automatycznie odszyfrować klucza, i wyświetlić okienko z prośbą o podanie hasła. Prawidłowe hasło to takie, którym da się odszyfrować klucz. Po jego podaniu klucz ma zostać ponownie zabezpieczony przez DPAPI na tym komputerze.
- Dopóki dane są zablokowane, poczta nie jest sprawdzana, a w oknie widać ostrzeżenie z przyciskiem do podania hasła. Reguły można w tym czasie nadal przeglądać i zmieniać.
- Program ma poprosić o ustawienie hasła przed skonfigurowaniem pierwszego serwera pocztowego. Hasło ma mieć co najmniej 8 znaków. Ma być na ekranie maskowane, z możliwością ujawnienia w celu kontroli wpisanych znaków. Nowe hasło wpisuje się w dwóch polach, a program przed jego zaakceptowaniem sprawdza zgodność obu tekstów.
- Użytkownik ma mieć możliwość zmiany hasła po podaniu dotychczasowego. Zmiana hasła nie usuwa żadnych danych.
- Użytkownik, który zapomniał hasła, ma mieć możliwość ustawienia nowego bez znajomości starego. Usuwane są wtedy hasła do poczty, pobrane nagłówki, historia usuniętych wiadomości i identyfikatory policzonych wiadomości. Pozostają reguły, dzienne liczniki statystyk, ustawienia i lista serwerów, a program od razu pokazuje, że trzeba ponownie podać hasła do serwerów.

# Interfejs użytkownika i funkcje programu

## Konfiguracja programu

W ramach konfiguracji programu użytkownik ma mieć możliwość:

- Wybrania, czy program ma się automatycznie uruchamiać po zalogowaniu użytkownika. Służy do tego skrót w folderze Autostart, a nie rejestr. Jeśli skrót został zainstalowany dla wszystkich użytkowników, to wyłączenie tej opcji ma działać tylko dla bieżącego użytkownika.
- Wybrania języka interfejsu: polski, angielski lub taki jak w Windows.
- Wybrania motywu: taki jak w Windows (domyślnie), ciemny lub jasny. Zmiana działa od razu, bez ponownego uruchamiania programu.
- Ustawienia częstotliwości sprawdzania serwerów pocztowych: 1, 2, 3, 5, 10 lub 15 minut (domyślnie 5).
- Ustawienia, z ilu ostatnich dni pobierane są nagłówki wiadomości (od 1 do 30, domyślnie 7).
- Ustawienia, czy wiadomości uznane za spam mają być faktycznie usuwane, czy mają być tylko zliczane statystyki wykorzystania reguł. Domyślnie po zainstalowaniu programu mają być tylko zliczane statystyki.
- Ustawienia metody usuwania wiadomości uznanych za spam: do kosza (domyślnie) lub z pominięciem kosza. Wybranie usuwania z pominięciem kosza wymaga potwierdzenia.
- Zmiany hasła chroniącego dane i ustawienia nowego, gdy stare zostało zapomniane.
- Otwarcia katalogu z plikami programu i sprawdzenia wersji programu.

## Konfigurowanie serwerów pocztowych użytkownika

- Program ma wyświetlać listę zdefiniowanych serwerów wraz z ich stanem (ostatnie sprawdzenie lub błąd). Użytkownik ma mieć możliwość dodawania, edycji, usuwania oraz zmiany kolejności serwerów na liście (przyciskami albo przeciąganiem wierszy tabeli myszą, w programie SpamikB za uchwyt na początku wiersza). Panel nawigacji ma pokazywać serwery w tej samej kolejności. Usunięcie serwera usuwa też pobrane z niego nagłówki, ale nie zmienia niczego na serwerze.
- Obsługiwane są serwery IMAP, do których dostęp uzyskuje się przez podanie nazwy użytkownika i hasła. Dla Gmail i iCloud program ma sam ustawiać dane połączenia i wymagać hasła aplikacji. Ma to wyjaśniać użytkownikowi i umożliwiać otwarcie strony, na której takie hasło się tworzy.
- Dla innych serwerów użytkownik podaje adres, port i sposób szyfrowania: TLS lub STARTTLS. Połączenie bez szyfrowania jest dozwolone tylko z serwerem na tym samym komputerze. Serwer z niezaufanym certyfikatem ma być odrzucany, zanim zostanie do niego wysłane hasło.
- Foldery ze spamem i kosz mają być wykrywane automatycznie, na podstawie oznaczeń podawanych przez serwer lub typowych nazw. Użytkownik może je też wybrać z listy folderów.
- Przed zapisaniem serwera można sprawdzić połączenie. Wynik ma zawierać nazwy wykrytych folderów lub zrozumiały opis błędu.
- Dla każdego serwera użytkownik może ustawić, czy jest on aktywny. Serwery nieaktywne są pomijane.
- Dla każdego serwera użytkownik może zdecydować, czy reguły mają być stosowane tylko do folderu `spam`, czy również do folderu `odebrane`. Jeśli folder skrzynki odbiorczej zawiera podfoldery, program ma je ignorować.

## Wyświetlanie maili z folderu `odebrane` oraz `spam`

Jak w typowym programie pocztowym ma być możliwość wyświetlenia listy wiadomości z wybranego serwera i wybranego folderu. Tabela ma zawierać następujące kolumny:

- `Reguły`: numery włączonych reguł kwalifikujących daną wiadomość jako spam, oddzielone przecinkami.
- `Nazwa nadawcy` i `Adres nadawcy` z nagłówka `From`.
- `Tytuł` z nagłówka `Subject`.
- `Odebrano`: data i godzina odebrania wiadomości przez serwer. Nagłówek `Date` nie jest w programie w ogóle używany, bo ustawia go nadawca i może być nieprawdziwy.
- `Domena SPF`: domena nadawcy z pierwszego nagłówka `Authentication-Results` zawierającego tę domenę po `smtp.mailfrom=`.
- `Domena DKIM`: domena nadawcy z pierwszego nagłówka `DKIM-Signature`, podana po `d=`.
- `Nazwa adresata` i `Adres adresata` z nagłówka `To`.
- `Wynik SPF` i `Wynik DKIM`: rezultat weryfikacji podany przez serwer pocztowy, np. zgodny lub niezgodny (domyślnie ukryte).

Użytkownik ma mieć możliwość sortowania, filtrowania i wyszukiwania wg dowolnej z tych kolumn, zmiany ich kolejności i szerokości oraz zdecydowania, które będą wyświetlane. Układ kolumn i sortowanie są zapamiętywane, tak jak w innych tabelach. Filtry nie są zapamiętywane, bo zawierają dane z wiadomości, a ten plik nie jest w całości zaszyfrowany.

Dane w nagłówkach maila mogą być kodowane z wykorzystaniem różnych zestawów znaków. Niezależnie od sposobu kodowania mają się prawidłowo wyświetlać w tabeli, także wtedy, gdy nagłówek nie jest zgodny ze standardem i nie podaje zestawu znaków. Jeśli nagłówek zawiera wiele adresów, są one wyświetlane w jednej kolumnie. Pobieranie nagłówków nie może oznaczać wiadomości na serwerze jako przeczytanych.

## Definiowanie reguł

Pod tabelą z listą wiadomości ma być wydzielona część ekranu umożliwiająca zdefiniowanie reguły uznawania zaznaczonej wiadomości za spam:

- Użytkownik decyduje, czy mają być spełnione wszystkie warunki (domyślnie), czy dowolny z warunków.
- Warunków może być dowolnie dużo (minimum jeden). Dla nowej reguły program ma od razu zaproponować warunek: adres nadawcy równy adresowi z zaznaczonej wiadomości.
- Pojedynczy warunek składa się z kolumny, sposobu porównania i tekstu:
  - Kolumna to nazwa lub adres nadawcy, nazwa lub adres adresata, tytuł, domena SPF albo domena DKIM. Zmiana języka programu ma zmieniać nazwy kolumn w tabeli i w warunkach, ale nie działanie warunków.
  - Sposób porównania to: jest równe (domyślnie), zaczyna się od, kończy się na, zawiera.
  - Tekst po zmianie kolumny jest pobierany z zaznaczonej wiadomości i można go edytować. Nie może być pusty ani składać się z samych spacji. Spacje na początku i na końcu są znaczące.
- Porównywanie nie rozróżnia wielkości liter, ale rozróżnia litery ze znakami diakrytycznymi (`a` i `ą`). Ma działać prawidłowo niezależnie od zestawu znaków użytego w wiadomości i pomijać niewidoczne znaki, którymi spamerzy rozdzielają słowa.
- Przed zapisaniem reguły program ma pokazywać, ile pobranych wiadomości do niej pasuje, i umożliwiać wyświetlenie ich listy przyciskiem `Pokaż…`. Położenie i rozmiar okna z tą listą, wspólne dla strony wiadomości i strony reguł, mają być zapamiętywane w pliku konfiguracyjnym. Tak jak w przypadku okienka pomocy, w programie Spamik okno można przesunąć w dowolne miejsce ekranu, a w programie SpamikB wewnątrz okna programu, w którym zawsze ma się zmieścić w całości po otwarciu.
- Program ma ostrzegać, gdy reguła może objąć także chciane wiadomości: gdy wskazuje całą domenę, z której korzysta wielu nadawców (np. gmail.com lub serwis do masowej wysyłki), albo gdy szukany tekst jest krótszy niż 4 znaki.
- Każdą regułę można włączyć lub wyłączyć. Wyłączona reguła działa tak, jakby jej w ogóle nie było.
- Reguły są globalne, tzn. działają dla wiadomości ze wszystkich serwerów pocztowych.

Próba wybrania innej wiadomości lub innego folderu, gdy użytkownik zmienił coś w regule i jej nie zapisał, ma wyświetlić pytanie, czy chce zrezygnować z definiowania tej reguły. Jeśli odpowie NIE, w tabeli nadal ma być podświetlony wcześniej wybrany wiersz. Jeśli odpowie TAK, niezapisana reguła ma zostać wyczyszczona i ma zostać zaznaczony nowy wiersz. Sama propozycja reguły, w której użytkownik niczego nie zmienił, nie wymaga pytania.

Jeśli wybrana wiadomość jest kwalifikowana jako spam przez istniejące reguły, pod tabelą ma zostać wyświetlona pierwsza z nich. Można ją edytować i usunąć (po potwierdzeniu). Jeśli takich reguł jest więcej, mają być dostępne przyciski do wyświetlania następnej i poprzedniej. Do wiadomości, która ma już reguły, można dodać kolejną. Zapisanie lub usunięcie reguły ma od razu aktualizować numery reguł w tabeli z listą wiadomości.

## Zaufani nadawcy

Program ma umożliwiać prowadzenie listy zaufanych nadawców: adresów e-mail lub domen (domena obejmuje też swoje poddomeny). Żadna reguła nie obejmuje wiadomości od zaufanych nadawców. Nadawcę można dodać także bezpośrednio z listy wiadomości, przyciskiem `Zaufaj nadawcy`.

## Wyświetlanie zdefiniowanych reguł

- Program ma wyświetlać listę zdefiniowanych reguł: numer, czy jest włączona, warunki, liczba trafień z ostatnich 7, 30 i 90 dni, data ostatniego trafienia, data zmiany, data utworzenia (domyślnie ukryta) oraz informacja, czy reguła jest nieużywana. Tabela ma umożliwiać sortowanie, filtrowanie i wyszukiwanie wg dowolnej kolumny.
- Pod tabelą ma być ten sam edytor reguł, co pod listą wiadomości. Umożliwia on modyfikowanie i usuwanie pojedynczych reguł.
- Osobny przycisk ma usuwać (po potwierdzeniu) reguły nieużywane. Reguła nieużywana to taka, która jest włączona i ani razu nie została użyta w ciągu ostatnich 90 dni. Reguły utworzone, zmienione lub ponownie włączone w ciągu ostatnich 90 dni nie są uznawane za nieużywane, bo nie miały jeszcze dość czasu, by się wykazać.
- Numer reguły jest stały i nie zależy od sortowania tabeli. Nowa reguła dostaje numer o 1 większy od najwyższego numeru, jaki kiedykolwiek został nadany, dlatego numer usuniętej reguły nigdy nie jest używany ponownie. Luk w numeracji nie należy usuwać.

## Historia usuniętych wiadomości

Program ma wyświetlać listę wiadomości, które usunął w ciągu ostatnich 90 dni: data usunięcia, numery reguł, nadawca, tytuł, data odebrania, serwer, folder i sposób usunięcia. Historię można wyczyścić, co nie zmienia niczego na serwerach pocztowych.

# Kwalifikowanie wiadomości jako spam

## Sprawdzanie poczty

- Program ma sprawdzać pocztę od razu po uruchomieniu, a potem co czas ustawiony w konfiguracji, niezależnie od tego, czy okno jest otwarte. Pobiera nagłówki nowych wiadomości i zapisuje je do pliku danego serwera. Błąd jednego serwera nie może przerywać sprawdzania pozostałych.
- W plikach mają być przechowywane nagłówki z tylu dni, ile użytkownik ustawił w konfiguracji. O wieku wiadomości decyduje data i godzina odebrania przez serwer. Wiadomości starsze oraz usunięte z serwera mają znikać z plików automatycznie.
- Sprawdzanie automatyczne oraz przycisk `Sprawdź teraz` (F5) stosują reguły tylko do nowych wiadomości, czyli takich, które nie były jeszcze sprawdzane. Dlatego nowa lub zmieniona reguła, a także włączenie usuwania, nie obejmują wiadomości sprawdzonych wcześniej.
- Przycisk `Zastosuj reguły do wszystkich wiadomości` pobiera nowe wiadomości i stosuje reguły do wszystkich pobranych wiadomości ze wszystkich aktywnych serwerów. Jeśli włączone jest usuwanie, przed wykonaniem ma pojawić się pytanie o potwierdzenie.

## Usuwanie wiadomości

- Wiadomości uznane za spam są przenoszone do kosza lub trwale usuwane, zgodnie z ustawieniem w konfiguracji. Jeśli wybrano usuwanie do kosza, a nie udało się go znaleźć, program nie może niczego usunąć i ma zgłosić błąd.
- Trwałe usuwanie musi działać również w Gmailu, gdzie usunięcie wiadomości z folderu tylko ją archiwizuje. Wiadomość trzeba tam najpierw przenieść do kosza, a potem usunąć z kosza.
- Jeśli usunięcie się nie powiodło, program ma spróbować ponownie przy następnym sprawdzaniu.

## Statystyki

- Dopasowanie wiadomości do reguł ma uaktualniać dzienne liczniki poszczególnych reguł, aby można było wyświetlać statystyki dla ostatnich 7, 30 i 90 dni.
- Ponieważ sprawdzanie może być uruchamiane wielokrotnie, każda wiadomość ma być liczona tylko raz dla danej reguły. Sam nagłówek `Message-ID` nie wystarcza, bo w spamie często go brakuje lub powtarza się w różnych wiadomościach. Identyfikator wiadomości ma więc być wyliczany osobno dla każdego serwera pocztowego z nagłówków `Message-ID`, `From` i `Subject` oraz z daty i godziny odebrania przez serwer.
- Zmiana warunków reguły lub wyboru między wszystkimi a dowolnym z warunków ma zerować jej statystyki i zapamiętywać datę modyfikacji. Samo włączenie lub wyłączenie reguły nie zeruje statystyk.

# Program instalacyjny

Instalator ma być przygotowany w Inno Setup 7 i umożliwiać zainstalowanie, zaktualizowanie oraz odinstalowanie programu zgodnie z najlepszymi praktykami systemu Windows. Ma działać w języku polskim i angielskim. Osobny skrypt ma publikować program i tworzyć plik instalatora.

Każda z aplikacji ma mieć własny instalator. Można je zainstalować na tym samym komputerze, a zainstalowanie, zaktualizowanie lub odinstalowanie jednej nie może wpływać na drugą. Wspólna część obu instalatorów ma być w jednym pliku.

## Instalacja i aktualizacja

- Instalator ma działać w systemie Windows w wersji co najmniej 10.0.14393, czyli w Windows 10 1607, Windows Server 2016 i nowszych. W starszym systemie ma o tym poinformować i niczego nie instalować.
- Użytkownik wybiera, czy program ma być zainstalowany tylko dla bieżącego użytkownika (bez uprawnień administratora), czy dla wszystkich użytkowników.
- Podczas instalacji ma być dostępna opcja: "Czy automatycznie uruchamiać program po zalogowaniu użytkownika?". Domyślnie ma być zaznaczona. Tworzy ona skrót w folderze Autostart.
- Zainstalowanie aplikacji ma dodać odpowiedni wpis w menu Start systemu Windows.
- Instalator ma sprawdzić, czy jest zainstalowany .NET Desktop Runtime 11, i w razie potrzeby pobrać go ze strony Microsoft, zweryfikować sumę kontrolną i zainstalować. Wymaga to zgody administratora także wtedy, gdy program jest instalowany tylko dla bieżącego użytkownika. .NET Desktop Runtime ma *nie* być dołączony do instalatora programu, aby nie zwiększać jego rozmiaru.
- Aktualizacja ma sama zamknąć działający program i zachować dotychczasowy wybór automatycznego uruchamiania, także jeśli użytkownik zmienił go w ustawieniach programu.

## Odinstalowanie

- Odinstalowanie ma zamknąć działający program i usunąć jego pliki oraz skróty, a także pliki robocze przeglądarki WebView2.
- Podczas odinstalowywania ma być możliwość usunięcia także całego katalogu z plikami konfiguracyjnymi i innymi danymi bieżącego użytkownika. Domyślnie ten katalog ma pozostawać na dysku. Należy go usuwać tylko na wyraźne polecenie użytkownika.

## Parametry uruchomienia programu

- `--show`: otwiera okno po uruchomieniu (używany przez skrót w menu Start).
- `--autostart`: używany przez skrót w folderze Autostart. Program kończy działanie, jeśli użytkownik wyłączył automatyczne uruchamianie.
- `--exit`: zamyka działający program i czeka na jego zakończenie (używany przez instalator).
- `--data <katalog>`: używa innego katalogu danych, np. do testów.

# Poza zakresem pierwszej wersji

- Obsługa kont Microsoftu (Outlook.com, Hotmail, Live). Wymaga ona OAuth 2.0 i zarejestrowania aplikacji w Microsoft Entra, dlatego z niej zrezygnowano.
- Logowanie do Gmaila przez OAuth 2.0. Wystarczą hasła aplikacji.
