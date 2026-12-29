# Format pliku XML

Obie wersje Szufladki czytają i zapisują pliki w tym samym formacie co pliki
`BazaElementow_*.xml` (zapis `DataSet.WriteXml` z .NET), kodowanie UTF-8.

```xml
<?xml version="1.0" encoding="utf-8"?>
<KatalogElektronika>
  <BazaElementow_01.06.2026_23_22_13>
    <ELEMENT>
      <ID_BAZY>2</ID_BAZY>
      <NAZWA>Układ scalony</NAZWA>
      <WARTOSC>NE555</WARTOSC>
      <OBUDOWA>DIP8</OBUDOWA>
      <TYP_NAZWA>Analogowy</TYP_NAZWA>
      <KATEGORIA_NAZWA>Timer</KATEGORIA_NAZWA>
      <JEDNOSTKA>szt</JEDNOSTKA>
      <ILOSC>3</ILOSC>
      <CENA>1.5</CENA>
      <STAN_MINIMALNY>1</STAN_MINIMALNY>
      <LOKALIZACJA_NAZWA>Szuflada A1</LOKALIZACJA_NAZWA>
      <DOKUMENTACJA_LINK>https://www.ti.com/lit/ds/symlink/ne555.pdf</DOKUMENTACJA_LINK>
      <KOMENTARZ />
    </ELEMENT>
  </BazaElementow_01.06.2026_23_22_13>
</KatalogElektronika>
```

Nazwa drugiego znacznika zawiera datę i godzinę eksportu (`dd.MM.yyyy_HH_mm_ss`).

| Pole | Znaczenie | Typ |
|---|---|---|
| `ID_BAZY` | numer elementu w bazie | liczba całkowita |
| `NAZWA` | rodzaj elementu, np. „Układ scalony”, „Rezystor” | tekst |
| `WARTOSC` | wartość lub oznaczenie, np. „10k”, „NE555” | tekst |
| `OBUDOWA` | np. „0805”, „DIP8” | tekst |
| `TYP_NAZWA` | np. „Analogowy”, „Cyfrowy”, „SMD” | tekst |
| `KATEGORIA_NAZWA` | np. „Mikrokontroler”, „I2C” | tekst |
| `JEDNOSTKA` | np. „szt”, „m” | tekst |
| `ILOSC` | ilość na stanie | liczba (kropka dziesiętna) |
| `CENA` | cena jednostkowa | liczba |
| `STAN_MINIMALNY` | poniżej tej ilości element jest podświetlany | liczba |
| `LOKALIZACJA_NAZWA` | gdzie leży, np. „Szuflada A1” | tekst |
| `DOKUMENTACJA_LINK` | link do datasheetu | tekst (URL) |
| `KOMENTARZ` | dowolna notatka | tekst |

Puste pole zapisywane jest jako `<POLE />`. Przy imporcie brak pola i pole puste znaczą to samo.
Przy liczbach akceptowana jest też kropka lub przecinek.

## Pola dodatkowe Szufladki

Tych pól nie ma w plikach „Katalogu Elektronika”. Szufladka zapisuje je tylko wtedy, gdy mają wartość,
więc pliki bez nich pozostają zgodne.

| Pole | Znaczenie |
|---|---|
| `WLASNY_STATUS` | własny status, np. „Aliexpress”, „do zamówienia” |
| `ZAMIENNIK` | zamiennik elementu |
| `WIDOCZNY` | `false` = element ukryty (domyślnie widoczny) |
