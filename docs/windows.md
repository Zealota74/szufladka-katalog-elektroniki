# Szufladka dla Windows – instrukcja

## Uruchomienie

Z zakładki *Releases* pobierz jedną z wersji, rozpakuj i uruchom `Szufladka.exe`:

* **pełna** (`…-windows-pelna.zip`, ok. 64 MB) – nic nie trzeba instalować, program zawiera w sobie środowisko .NET,
* **mała** (`…-windows-maly.zip`, ok. 2 MB) – wymaga zainstalowanego
  [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (jeśli go brak, Windows sam zaproponuje pobranie).

Windows może pokazać okno **„System Windows ochronił ten komputer”** (SmartScreen),
bo program nie ma jeszcze podpisu cyfrowego. Kliknij *Więcej informacji → Uruchom mimo to*.

Przy pierwszym uruchomieniu program zaproponuje import pliku XML
(np. `BazaElementow_*.xml` z programu „Katalog Elektronika”).

## Gdzie są dane

Domyślnie w folderze `Dane` obok programu, a gdy tam nie można pisać – w `%AppData%\Szufladka`.
Katalog można zmienić w *Opcje → Ustawienia → Katalog domowy aplikacji*.
Szybki dostęp: *Plik → Otwórz folder z danymi*.

W katalogu są: baza (SQLite), ustawienia i folder `Kopie` z kopiami zapasowymi.

## Menu

| Menu | Pozycja | Skrót |
|---|---|---|
| Plik | Importuj z XML… | Ctrl+I |
| | Eksportuj do XML… | Ctrl+E |
| | Zrób kopię zapasową teraz | |
| | Otwórz folder z danymi | |
| Elementy | Nowy element… | Ctrl+N |
| | Edytuj… | Enter |
| | Duplikuj… | Ctrl+D |
| | Usuń | Del |
| | Ilość +1 / −1 | + / − |
| | Otwórz dokumentację | F4 |
| Widok | Kolumny, większa/mniejsza czcionka, wyczyść filtry | Ctrl+ / Ctrl− / Esc |
| Opcje | Ustawienia…, Motyw | Ctrl+, |
| Pomoc | Pomoc i o programie | F1 |

## Ustawienia

* **Widoczność kolumn** – które kolumny pokazywać.
* **Katalog domowy aplikacji** – gdzie trzymać bazę, ustawienia i kopie.
* **Baza danych** – kopia przy uruchomieniu, kopia co N minut (tylko gdy coś się zmieniło),
  ile dni przechowywać kopie (zawsze zostają co najmniej 3 najnowsze), folder kopii.
* **Eksport** – folder eksportu, pytanie o miejsce zapisu, automatyczny eksport przy zamykaniu.
* **Okno** – zapamiętywanie stanu okna i wyszukiwarki, motyw (jasny / ciemny / jak w Windows).

## Współpraca z podglądem w przeglądarce

Zrób *Plik → Eksportuj do XML…* i otwórz powstały plik w `Szufladka-podglad.html`
(np. na laptopie z Linuksem). Zobacz [instrukcję podglądu](przegladarka.md).
