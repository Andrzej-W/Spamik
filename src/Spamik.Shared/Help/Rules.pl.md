# Reguły

Ten widok pokazuje wszystkie Twoje reguły i to, jak często trafiają w spam. Tutaj sprawdzisz, które są skuteczne, poprawisz je i usuniesz niepotrzebne. Reguły działają dla wiadomości ze wszystkich serwerów pocztowych.

Nowe reguły tworzy się na liście wiadomości: wybierz po lewej stronie folder **Spam** lub **Odebrane**, zaznacz wiadomość i kliknij pod tabelą **Dodaj regułę**.

## Kolumny tabeli

| Kolumna | Znaczenie |
| --- | ------- |
| **Nr** | Stały numer reguły. Numer usuniętej reguły nie jest używany ponownie, więc w numeracji mogą być luki. |
| **Włączona** | Czy reguła działa. |
| **Warunki** | Warunki, które musi spełnić wiadomość. |
| **7 dni**, **30 dni**, **90 dni** | Ile wiadomości reguła uznała za spam w tym czasie, licząc z dniem dzisiejszym. |
| **Ostatnie trafienie** | Dzień, w którym reguła ostatni raz uznała jakąś wiadomość za spam. |
| **Zmieniona** | Kiedy ostatnio zmieniono warunki reguły. |
| **Utworzona** | Kiedy powstała reguła. Ta kolumna jest na początku ukryta. |
| **Nieużywana** | Czy włączona reguła od 90 dni nie uznała za spam żadnej wiadomości. |

Tabelę możesz sortować, filtrować i przeszukiwać tak samo jak listę wiadomości. Przycisk **Kolumny…** pozwala wybrać, które kolumny są wyświetlane.

## Zmienianie i usuwanie reguły

Zaznacz regułę w tabeli. Pod nią pojawi się edytor.

- Popraw warunki i kliknij **Zapisz zmiany**. Przycisk **Odrzuć zmiany** przywraca zapisaną wersję.
- Przełącznik **Włączona** pozwala na jakiś czas wyłączyć regułę. Zmianę także trzeba zapisać. Wyłączona reguła działa tak, jakby jej nie było.
- **Usuń regułę** usuwa regułę razem z jej statystykami.
- **Pokaż…** wyświetla pobrane wiadomości, które spełniają warunki. Użyj go po każdej zmianie, aby sprawdzić, czy reguła nie obejmuje ważnych wiadomości.

Sposoby porównywania tekstów i ostrzeżenia są opisane w pomocy listy wiadomości.

> Zmiana warunków zeruje statystyki reguły, bo dotychczasowe liczby dotyczyły innych warunków. Samo włączenie lub wyłączenie reguły ich nie zeruje.

Zmieniona reguła działa sama tylko dla wiadomości, które dopiero nadejdą. Aby zastosować ją także do wcześniejszych, kliknij **Zastosuj reguły do wszystkich wiadomości**.

## Jak działają statystyki

- Program liczy trafienia także wtedy, gdy usuwanie spamu jest wyłączone. Dzięki temu możesz przez kilka dni obserwować nową regułę, zanim włączysz usuwanie.
- Każda wiadomość jest liczona dla danej reguły tylko raz, nawet jeśli była sprawdzana wielokrotnie.
- Jeśli wiadomość spełnia warunki kilku reguł, jest liczona w każdej z nich.

## Usuwanie nieużywanych reguł

Spamerzy często zmieniają adresy, więc z czasem część reguł przestaje być potrzebna. Przycisk **Usuń nieużywane** usuwa wszystkie reguły zaznaczone w kolumnie **Nieużywana**. Wcześniej program wyświetla ich numery i prosi o potwierdzenie.

Za nieużywane nie są uznawane:

- reguły utworzone, zmienione lub ponownie włączone w ciągu ostatnich 90 dni, bo nie miały jeszcze dość czasu, aby się wykazać,
- reguły wyłączone.
