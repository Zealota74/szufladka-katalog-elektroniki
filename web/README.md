# Podgląd w przeglądarce

`Szufladka-podglad.html` to cały program – jeden plik bez żadnych dodatków.
Działa bez internetu i bez serwera: wystarczy otworzyć go dwuklikiem w Firefoksie lub Chrome.

Instrukcja: [docs/przegladarka.md](../docs/przegladarka.md).

Dla programisty: HTML, CSS i JavaScript są w jednym pliku, bez bibliotek i bez kroku budowania.
Plik XML jest czytany wbudowanym w przeglądarkę `DOMParser`, a tabela rysuje tylko
widoczne wiersze (wirtualne przewijanie), dlatego działa szybko nawet przy 50 000 elementów.
