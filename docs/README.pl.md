# PhoneBox Now Playing — instrukcja po polsku

Rozbudowany widżet odtwarzacza dla PhoneBox. Pokazuje nazwę aplikacji, okładkę, tytuł, wykonawcę i album, umożliwia przełączanie utworów, pauzę oraz przewijanie, a przy długich filmach używa formatu `GG:MM:SS`. Rozpoznawane odtwarzacze mają własne kolory. Długie tytuły filmów zajmują do dwóch wierszy.

## Instalacja

Uruchom agenta PhoneBox w Windows. Dodatek sprawdzono na wersji 0.13.11. Inne wersje można instalować i usuwać z ostrzeżeniem, o ile API ustawień pozostaje zgodne. Pobierz i rozpakuj gotową paczkę Windows z [najnowszego wydania](https://github.com/Smorwex/phonebox-now-playing/releases/latest), potem uruchom w jej folderze w PowerShell:

```powershell
.\Install.ps1
```

Dodana zostanie strona **Now Playing** i skrót do edytora Stremio na pulpicie. Moduł miniaturek uruchamia się także po zalogowaniu do Windows. Opcja `-Transparent` pozwala wyświetlać tapetę PhoneBox pod odtwarzaczem. Opcja `-FastSwipe` włącza wcześniejsze wykrywanie gestu zmiany strony.

Aby usunąć dodatek, uruchom `.\Uninstall.ps1` z najnowszego wydania przy działającym agencie. Jest to możliwe również po aktualizacji PhoneBox, jeśli API ustawień zachowuje zgodność. Skrypt zachowuje pozostałe ustawienia PhoneBox oraz zapisany tytuł, okładkę i kadr Stremio.

## Stremio

1. Włącz film w aplikacji Stremio na komputerze.
2. Dotknij fioletowego napisu **Stremio** na ekranie telefonu albo użyj skrótu na pulpicie.
3. Wpisz tytuł i wklej obraz przez Ctrl+V lub wybierz plik.
4. Wybierz **Crop**, aby przesunąć i przybliżyć kadr. Przycinanie można poprawić później dzięki zapisanej skompresowanej kopii nieprzyciętego obrazu.
5. Kliknij **Save**. Okno zamknie się po prawidłowym zapisie. Własne dane są pamiętane po zakończeniu filmu i pojawiają się tylko podczas sesji Stremio.

Więcej informacji, lista kolorów i wymagania są w [głównym README](../README.md).
