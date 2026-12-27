# Lista wiadomości

Ten widok pokazuje wiadomości z jednego folderu na serwerze pocztowym. Pod tabelą jest edytor, w którym tworzysz reguły rozpoznające spam.

Program pobiera tylko nagłówki wiadomości, czyli nadawcę, adresata, tytuł i dane techniczne. Nie pobiera treści ani załączników i nie oznacza wiadomości jako przeczytanych.

## Jak pozbyć się spamu od wybranego nadawcy

1. Zaznacz wiadomość w tabeli.
2. Obejrzyj regułę, którą program zaproponował pod tabelą. Zwykle wystarczy proponowany warunek: adres nadawcy taki sam jak w zaznaczonej wiadomości.
3. Sprawdź, ile pobranych wiadomości pasuje do reguły. Przycisk **Pokaż…** wyświetla ich listę w osobnym oknie, które możesz przesuwać i którego rozmiar możesz zmieniać.
4. Kliknij **Dodaj regułę**. Numer reguły pojawi się w kolumnie **Reguły** przy każdej wiadomości, którą reguła obejmuje.

> Nowa reguła działa sama tylko dla wiadomości, które dopiero nadejdą. Aby objęła także wcześniejsze, kliknij **Zastosuj reguły do wszystkich wiadomości**. Wiadomości są usuwane tylko wtedy, gdy w widoku **Ustawienia** jest włączona opcja **Usuwaj wiadomości pasujące do reguł**. Bez niej program tylko liczy trafienia.

## Przyciski u góry okna

- **Sprawdź teraz** (klawisz F5) pobiera nowe wiadomości ze wszystkich aktywnych serwerów i stosuje reguły tylko do nich. Program robi to także sam co kilka minut.
- **Zastosuj reguły do wszystkich wiadomości** pobiera nowe wiadomości, a potem stosuje reguły do wszystkich pobranych, także do sprawdzonych wcześniej. Jeśli usuwanie jest włączone, program najpierw prosi o potwierdzenie.

## Panel z lewej strony okna

Liczba obok folderu mówi, ile pobrano z niego wiadomości. Gdy usuwanie spamu jest wyłączone, są tam dwie liczby. Na przykład `6/10` oznacza, że do włączonych reguł pasuje 6 z 10 wiadomości. To te same wiadomości, które mają numer w kolumnie **Reguły**. Program liczy je także w folderze, do którego reguły nie są stosowane.

Szerokość panelu zmienisz, przeciągając jego prawą krawędź. Program ją zapamiętuje. Jeśli okno jest wąskie, panel może być chwilowo węższy, żeby zostało miejsce na resztę widoku.

## Kolumny tabeli

| Kolumna | Znaczenie |
| --- | ------- |
| **Reguły** | Numery włączonych reguł, które uznają wiadomość za spam. Puste pole oznacza, że nie obejmuje jej żadna reguła. |
| **Nazwa nadawcy** | Nazwa, którą nadawca sam wpisał. Może być dowolna, dlatego spamerzy często podszywają się w niej pod znane firmy. |
| **Adres nadawcy** | Adres e-mail nadawcy. |
| **Tytuł** | Temat wiadomości. |
| **Odebrano** | Data i godzina odebrania wiadomości przez serwer. Program nie używa daty podanej przez nadawcę, bo może być nieprawdziwa. |
| **Domena SPF** | Domena, z której według serwera wysłano wiadomość. Często należy do firmy zajmującej się masową wysyłką. |
| **Domena DKIM** | Domena, która podpisała wiadomość cyfrowo. |
| **Nazwa adresata**, **Adres adresata** | Osoba, do której wiadomość jest zaadresowana. W spamie często nie jest to Twój adres. |
| **Wynik SPF**, **Wynik DKIM** | Wynik sprawdzenia nadawcy przez serwer, np. **zgodny** lub **niezgodny**. Te kolumny są na początku ukryte. |

Adres nadawcy łatwo sfałszować. Domeny SPF i DKIM mówią więcej o prawdziwym pochodzeniu wiadomości, zwłaszcza gdy wynikiem jest **zgodny**. Jeśli spam przychodzi ciągle z innych adresów, ale z tą samą domeną SPF lub DKIM, utwórz regułę z tą domeną.

## Praca z tabelą

- *Sortowanie:* kliknij nagłówek kolumny, a kolejne kliknięcie odwróci kolejność. Aby posortować według kilku kolumn, klikaj ich nagłówki z wciśniętym klawiszem Shift.
- *Filtrowanie:* wskaż nagłówek kolumny i kliknij ikonę filtra, która się w nim pojawi.
- *Wyszukiwanie:* wpisz tekst w polu nad tabelą.
- *Układ kolumn:* przeciągnij nagłówek, aby przenieść kolumnę, albo jego krawędź, aby zmienić szerokość. Przycisk **Kolumny…** pozwala wybrać, które kolumny są wyświetlane.
- *Podział okna:* przeciągnij granicę między tabelą a edytorem reguł.

Program zapamiętuje układ kolumn i sortowanie każdej tabeli. Nie zapamiętuje filtrów, bo zawierają dane z wiadomości, a plik z ustawieniami nie jest w całości zaszyfrowany.

## Definiowanie reguły

Reguła składa się z co najmniej jednego warunku. Nad warunkami wybierasz, kiedy wiadomość jest spamem:

- **wszystkie warunki**: gdy spełnia każdy z nich. Im więcej warunków, tym mniej wiadomości obejmuje reguła.
- **dowolny z warunków**: gdy spełnia chociaż jeden.

Warunek to kolumna, sposób porównania i tekst. Po zmianie kolumny program wpisuje tekst z zaznaczonej wiadomości, a Ty możesz go poprawić. Na przykład adres `oferta@sklep.example` spełnia każdy z tych warunków:

| Sposób porównania | Tekst |
| ---- | ------ |
| **jest równe** | `oferta@sklep.example` |
| **zaczyna się od** | `oferta@` |
| **kończy się na** | `@sklep.example` |
| **zawiera** | `sklep` |

Kolejny warunek dodaje przycisk **Dodaj warunek**, a zbędny usuwa przycisk z krzyżykiem na końcu wiersza.

Przy porównywaniu tekstów:

- wielkość liter nie ma znaczenia, ale litery ze znakami diakrytycznymi są inne niż bez nich (`a` i `ą`),
- spacje na początku i na końcu tekstu mają znaczenie,
- program pomija niewidoczne znaki, którymi spamerzy rozdzielają słowa,
- jeśli wiadomość ma kilku nadawców lub adresatów, kolumna zawiera wszystkich, oddzielonych średnikami. Aby znaleźć jednego z nich, użyj porównania **zawiera**.

### Ostrzeżenia

Program ostrzega, gdy reguła może objąć także wiadomości, na których Ci zależy. Dzieje się tak, gdy:

- reguła wskazuje całą domenę, z której korzysta wielu nadawców, np. `gmail.com`, `wp.pl` lub serwis do masowej wysyłki,
- szukany tekst ma mniej niż 4 znaki, a porównanie jest inne niż **jest równe**.

Możesz mimo to zapisać regułę, ale lepiej dodać do niej jeszcze jeden warunek, np. z tytułem, i wybrać **wszystkie warunki**.

## Wiadomość, która ma już regułę

Pod tabelą widać wtedy pierwszą z reguł, które obejmują tę wiadomość. Jeśli jest ich więcej, następną i poprzednią wyświetlają przyciski ze strzałkami obok numeru reguły.

- **Zapisz zmiany** i **Odrzuć zmiany** kończą edycję reguły. Jeśli zmienisz coś w regule i wybierzesz inną wiadomość bez zapisania, program zapyta, czy zrezygnować ze zmian.
- **Usuń regułę** usuwa regułę razem z jej statystykami.
- Przełącznik **Włączona** pozwala na jakiś czas wyłączyć regułę bez usuwania jej. Tę zmianę także trzeba zapisać.
- **Nowa reguła dla tej wiadomości** dodaje kolejną regułę.

Reguły są wspólne dla wszystkich serwerów. Pełną listę znajdziesz w widoku **Reguły**.

## Ważna wiadomość w folderze ze spamem

Zaznacz ją i kliknij **Zaufaj nadawcy**. Od tej chwili żadna reguła nie obejmie wiadomości z tego adresu. Program nie przenosi wiadomości do folderu odebranych. Zrób to w swoim programie pocztowym lub na stronie poczty. Listę zaufanych adresów znajdziesz w widoku **Zaufani nadawcy**.

## Częste pytania

### Dlaczego nie widzę wiadomości, która jest w folderze?

Program pobiera tylko wiadomości z ostatnich dni, na początku z siedmiu. Ich liczbę zmienisz w widoku **Ustawienia**. W folderze odebranych program pomija podfoldery.

### Dlaczego wiadomość pasująca do reguły nie została usunięta?

- Usuwanie może być wyłączone. Informacja o tym jest w prawym dolnym rogu okna.
- Wiadomość mogła zostać sprawdzona, zanim powstała reguła. Kliknij wtedy **Zastosuj reguły do wszystkich wiadomości**.
- Reguły mogą nie być stosowane do tego folderu. Pod nazwą folderu widać wtedy informację o tym. Dla folderu odebranych włączysz je w edycji serwera, w widoku **Serwery pocztowe**.
- Serwer mógł zgłosić błąd. Jego opis jest w widoku **Serwery pocztowe**, w kolumnie **Stan**. Program spróbuje ponownie przy następnym sprawdzaniu.
