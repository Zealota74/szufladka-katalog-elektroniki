# Budowanie ze źródeł i wydawanie wersji

## Wersja Windows

Wymagany [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
dotnet test tests/Szufladka.Tests
dotnet publish src/Szufladka -c Release -o publish
```

Wynik: `publish/Szufladka.exe` – jeden plik, który zawiera w sobie środowisko .NET.

Mniejszy plik (wymaga zainstalowanego *.NET 8 Desktop Runtime* na komputerze użytkownika):

```
dotnet publish src/Szufladka -c Release -o publish-maly --self-contained false -p:EnableCompressionInSingleFile=false
```

Na Linuksie/macOS też da się zbudować `.exe` dla Windows (projekt ma `EnableWindowsTargeting`),
potrzebny jest pełny .NET SDK od Microsoftu. Samego programu nie da się tam uruchomić.

### Testy z własną bazą

Własny plik `BazaElementow_*.xml` można wrzucić do `tests/Szufladka.Tests/data/` –
testy same go wykryją i sprawdzą import oraz zapis „tam i z powrotem”.
Takie pliki są w `.gitignore`, więc nie trafią do repozytorium.

## Podgląd w przeglądarce

Nie wymaga budowania: `web/Szufladka-podglad.html` to gotowy program.
Wystarczy edytować ten plik i odświeżyć stronę w przeglądarce.

## GitHub Actions

Workflow [`build.yml`](../.github/workflows/build.yml) przy każdym wypchnięciu zmian:

1. uruchamia testy,
2. buduje obie wersje `Szufladka.exe` (pełną z wbudowanym .NET i małą „light”),
3. udostępnia je jako `Szufladka-windows-pelna.zip` i `Szufladka-windows-maly.zip`
   razem z `Szufladka-podglad.html` jako artefakt do pobrania
   (zakładka *Actions* → wybrany przebieg → *Artifacts*).

### Wydanie nowej wersji (Release)

1. Zmień numer `<Version>` w `src/Szufladka/Szufladka.csproj` i dopisz zmiany w `CHANGELOG.md`.
2. Utwórz tag zaczynający się od `v`, np. `v1.2.0`, i wypchnij go:
   ```
   git tag v1.2.0
   git push origin v1.2.0
   ```
   (albo na stronie GitHuba: *Releases → Draft a new release → Choose a tag → v1.2.0*).
3. Workflow sam utworzy wydanie i dołączy do niego oba pliki .zip z programem oraz `Szufladka-podglad.html`.

Wydanie można też zrobić ręcznie: *Releases → Draft a new release*, wybrać tag
i przeciągnąć gotowe pliki w pole *Attach binaries*.
