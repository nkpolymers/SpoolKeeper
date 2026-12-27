# SpoolKeeper

Ein kleines Windows-Programm, das den Überblick über deine Filamentspulen für den 3D-Druck behält. Alle Daten bleiben auf deinem PC.

## Funktionen

- **Bestand:** Filamente mit Hersteller, Material, Farbe und Spulengewicht, dazu Ist- und Soll-Menge
- **Spule leer:** nimmt eine Spule aus dem Bestand und bucht den Verbrauch
- **Fertige Produkte:** Modelle mit Bild und bis zu zwölf Filamenten; ein gebuchter Druck geht in die Statistik
- **Statistik:** Verbrauch nach Woche, Monat oder Jahr, aufgeteilt nach Material und Filament
- **Hinweise und Prognosen:** meldet, wenn etwas unter Soll fällt oder beim aktuellen Verbrauch bald leer ist
- **Small Mode:** kleine Leiste für nebenbei, mit Symbol im Infobereich neben der Uhr
- Deutsch und Englisch, heller und dunkler Modus, Einführung beim ersten Start

## Voraussetzungen

Windows 10 oder 11 mit .NET Framework 4.8 (in Windows 11 und aktuellen Versionen von Windows 10 enthalten). Eine Installation ist nicht nötig.

## Bauen

Es braucht weder Visual Studio noch ein SDK, das Skript nutzt den in Windows enthaltenen C#-Compiler:

```powershell
powershell -ExecutionPolicy Bypass -File bauen.ps1
```

Danach liegt `SpoolKeeper.exe` im Projektordner. Die Logiktests laufen mit:

```powershell
powershell -ExecutionPolicy Bypass -File bauen.ps1 -Test
```

Der Compiler versteht nur C# 5, neuere Sprachmerkmale funktionieren also nicht.

## Wo die Daten liegen

Unter `Dokumente\SpoolKeeper`:

| Datei | Inhalt |
|---|---|
| `filaments.xml` | Bestand, Produkte, Buchungen und Hinweise |
| `filaments.backup.xml` | der Stand vor der letzten Änderung |
| `settings.xml` | Einstellungen |
| `pictures` | Bilder der Produkte |

Zum Ausprobieren lässt sich ein anderer Ordner angeben: `SpoolKeeper.exe --daten "D:\Test"`

## Aufbau

| Pfad | Inhalt |
|---|---|
| `src\Modell.cs` | Daten, Regeln für Bestand und Prognosen, Laden und Speichern |
| `src\Hauptfenster.*` | großes Fenster mit den vier Reitern |
| `src\Kleinleiste.cs`, `src\TraySymbol.cs` | Small Mode und Symbol neben der Uhr |
| `src\Dialoge.cs`, `src\Einfuehrung.cs` | Dialoge, Einstellungen und Einführung |
| `src\Sprache.cs` | alle Texte auf Deutsch und Englisch |
| `src\Theme.xaml`, `src\Thema.cs` | Aussehen und Farben |
| `tests\LogikTests.cs` | Tests ohne Oberfläche |
