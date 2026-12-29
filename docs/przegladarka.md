# Podgląd w przeglądarce – instrukcja

Podgląd służy do **szybkiego sprawdzania** bazy na dowolnym komputerze, np. na Linuksie.
Działa **tylko do odczytu**: nie zmienia pliku XML i niczego nigdzie nie wysyła.

![Podgląd – motyw jasny](img/podglad-jasny.png)

## Uruchomienie

1. Pobierz plik `Szufladka-podglad.html` (z zakładki *Releases* albo z folderu `web/`).
2. Otwórz go dwuklikiem. Otworzy się w domyślnej przeglądarce (Firefox lub Chrome).
3. Kliknij **Otwórz plik XML…** albo przeciągnij plik XML na okno.

Plik XML robisz w Szufladce na Windows: *Plik → Eksportuj do XML…*.
Pasują też pliki `BazaElementow_*.xml` z programu „Katalog Elektronika”.

## Wyszukiwanie i filtry

* **kategoria / typ / status / lokalizacja** – listy rozwijane z wartościami z bazy.
  Status ma też pozycje: *na stanie*, *brak (ilość 0)*, *poniżej minimum*,
  *z dokumentacją*, *bez dokumentacji* oraz własne statusy.
* **szukaj wszędzie** – szuka we wszystkich polach. Kilka słów oddzielonych spacją oznacza,
  że element musi zawierać wszystkie. Wielkość liter i polskie znaki nie mają znaczenia
  („uklad” znajdzie „Układ”).
* **wartość**, **obudowa** – fragment tekstu, np. `10k`, `0805`, `DIP`.
* **ukryte** – pokazuje też elementy oznaczone w Szufladce jako ukryte.
* **Czyść** (lub klawisz Esc) – usuwa wszystkie filtry.

Aktywne filtry mają niebieską ramkę. Na górze widać liczbę elementów w bazie i ile z nich pasuje.

## Tabela

* Kliknięcie nagłówka sortuje, drugie kliknięcie odwraca kolejność, nagłówek *Lp* wraca do kolejności z pliku.
* Szerokość kolumny zmienisz, przeciągając krawędź nagłówka.
* Widoczność kolumn, motyw i wielkość czcionki: menu **Widok**.
* Czerwona ilość = poniżej stanu minimalnego, szara = brak.
* Po prawej jest panel szczegółów zaznaczonego elementu, z przyciskami *Kopiuj wartość* i *Kopiuj opis*.

## Skróty klawiszowe

| Klawisz | Działanie |
|---|---|
| Ctrl+O | otwórz plik XML |
| Ctrl+F lub / | przejdź do wyszukiwarki |
| Esc | wyczyść filtry |
| ↑ ↓ PgUp PgDn Home End | poruszanie po liście |
| Enter | otwórz dokumentację zaznaczonego elementu |
| Ctrl+C | kopiuj wartość zaznaczonego elementu |
| Ctrl + / Ctrl − | większa / mniejsza czcionka |
| F1 | pomoc |

## Pamięć przeglądarki

Ostatnio wczytana baza jest zapamiętywana i przy następnym otwarciu wczytuje się sama
(menu **Pamięć** – można to wyłączyć albo zapomnieć bazę). Baza zostaje tylko w tej
przeglądarce na tym komputerze.

Ograniczenie: przeglądarka daje na to około **5 MB**, co wystarcza na kilka tysięcy elementów.
Przy większej bazie podgląd działa normalnie, ale po zamknięciu trzeba ją wczytać ponownie.

![Podgląd – motyw ciemny](img/podglad-ciemny.png)
