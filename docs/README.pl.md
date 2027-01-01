# PhoneBox Now Playing — instrukcja po polsku

Rozbudowany widżet odtwarzacza dla PhoneBox. Pokazuje nazwę aplikacji, okładkę, tytuł, wykonawcę i album, umożliwia przełączanie utworów, pauzę oraz przewijanie, a przy długich filmach używa formatu `GG:MM:SS`. Rozpoznawane odtwarzacze mają własne kolory. Długie tytuły filmów zajmują do dwóch wierszy.

## Instalacja

Uruchom agenta PhoneBox w Windows, pobierz repozytorium i w jego folderze uruchom w PowerShell:

```powershell
.\Install.ps1
```

Dodana zostanie strona **Now Playing** i skrót do edytora Stremio na pulpicie. Moduł miniaturek uruchamia się także po zalogowaniu do Windows. Opcja `-Transparent` pozwala wyświetlać tapetę PhoneBox pod odtwarzaczem. Opcja `-FastSwipe` włącza wcześniejsze wykrywanie gestu zmiany strony.

## Stremio

1. Włącz film w aplikacji Stremio na komputerze.
2. Dotknij fioletowego napisu **Stremio** na ekranie telefonu albo użyj skrótu na pulpicie.
3. Wpisz tytuł i wklej obraz przez Ctrl+V lub wybierz plik.
4. Wybierz **Crop**, aby przesunąć i przybliżyć kadr. Przycinanie można poprawić później, bo oryginał zostaje zapisany.
5. Kliknij **Save**. Okno zamknie się po prawidłowym zapisie. Własne dane są pamiętane po zakończeniu filmu i pojawiają się tylko podczas sesji Stremio.

Więcej informacji, lista kolorów i wymagania są w [głównym README](../README.md).
