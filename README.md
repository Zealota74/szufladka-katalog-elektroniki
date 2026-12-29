# Szufladka – katalog części elektronicznych

Szufladka to prosty spis własnych części elektronicznych dla hobbystów i amatorów.
Został w całości napisany przez Claude AI, jako prosty prompt odtworzenia działania programu oryginalnego, ale bez jego wad i z okrojoną funkcjonalnością dopasowaną do pomysłodawcy.
Czytaj sekcję "Inspiracje".
Odpowiada na pytania: co mam, ile tego jest, w jakiej obudowie i w którym pudełku leży.

Są dwie wersje, które czytają ten sam plik XML:

| | **Szufladka dla Windows** | **Podgląd w przeglądarce** |
|---|---|---|
| Do czego | prowadzenie bazy: dodawanie, edycja, ilości, kopie zapasowe | szybkie sprawdzenie, czy coś mam i gdzie leży |
| System | Windows 10/11 | każdy (Linux, Windows, macOS) – Firefox lub Chrome |
| Edycja | tak | nie, tylko do odczytu |
| Instalacja | żadna, jeden plik `Szufladka.exe` (wersja pełna lub mała) | żadna, jeden plik `Szufladka-podglad.html` |
| Gdzie w repozytorium | [`src/`](src/) | [`web/`](web/) |

![Podgląd w przeglądarce](docs/img/podglad-jasny.png)

## Szybki start

**Windows:** z zakładki *Releases* pobierz jedną z wersji i rozpakuj:
* `Szufladka-…-windows-pelna.zip` – działa od razu na każdym Windows 10/11 (ok. 64 MB),
* `Szufladka-…-windows-maly.zip` – mały plik (ok. 2 MB), wymaga zainstalowanego
  [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

Uruchom `Szufladka.exe`.
Przy pierwszym uruchomieniu program zaproponuje import pliku XML.
Szczegóły: [instrukcja wersji Windows](docs/windows.md).

**Przeglądarka:** pobierz `Szufladka-podglad.html`, otwórz go dwuklikiem i wczytaj plik XML
wyeksportowany z Szufladki (*Plik → Eksportuj do XML…*).
Szczegóły: [instrukcja podglądu w przeglądarce](docs/przegladarka.md).

## Najważniejsze możliwości

* jedna tabela z filtrami: kategoria, typ, status, lokalizacja, wartość, obudowa i „szukaj wszędzie”,
* działa płynnie także przy dziesiątkach tysięcy elementów,
* podświetlenie elementów poniżej stanu minimalnego,
* linki do dokumentacji (datasheetów) otwierane jednym kliknięciem,
* import i eksport XML zgodny z plikami `BazaElementow_*.xml` (opis: [format XML](docs/format-xml.md)),
* automatyczne kopie zapasowe bazy (wersja Windows),
* jasny i ciemny motyw.

## Dokumentacja

* [Instrukcja – Windows](docs/windows.md)
* [Instrukcja – podgląd w przeglądarce](docs/przegladarka.md)
* [Format pliku XML](docs/format-xml.md)
* [Budowanie ze źródeł i wydawanie wersji](docs/budowanie.md)
* [Historia zmian](CHANGELOG.md)

## Struktura repozytorium

```
.
├── README.md               ten plik
├── CHANGELOG.md            historia zmian
├── LICENSE                 licencja MIT
├── Szufladka.sln           rozwiązanie Visual Studio / dotnet
├── src/
│   ├── Szufladka.Core/     logika: baza SQLite, filtry, import/eksport XML
│   └── Szufladka/          program okienkowy (WinForms)
├── tests/
│   └── Szufladka.Tests/    testy automatyczne (m.in. import/eksport XML)
├── web/
│   └── Szufladka-podglad.html   podgląd w przeglądarce (jeden samodzielny plik)
├── docs/                   instrukcje i zrzuty ekranu
└── .github/workflows/      automatyczne budowanie na GitHubie
```

## Inspiracja

Pomysł i układ okna są wzorowane na darmowym programie „Katalog Elektronika”, dostępny pod adresem https://katalogelektronika.pl/
Szufladka jest niezależnym programem napisanym od nowa przy pomocy AI i nie zawiera kodu, grafik ani innych elementów tamtego programu.
Usuwa dwie utrudniające prace wady, czyli powolny interfejs przy dużej bazie danych oraz "crash" bazy przy zbyt długim komentarzu do elementu.
Dodaje również wersję html do dowolnej przeglądarki internetowej w wersji "tylko do odczytu"

## Licencja

MIT – zobacz plik [LICENSE](LICENSE).
