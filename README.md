# SpoolKeeper

A small Windows program that keeps track of your filament spools for 3D printing. All data stays on your PC.

## Download

Get `SpoolKeeper.exe` from the [latest release](https://github.com/nkpolymers/SpoolKeeper/releases/latest) and run it. No installation needed.

The file is not signed, so Windows may show a warning the first time. Choose "More info" and then "Run anyway" to start the program.

## Features

- **Stock:** filaments with brand, material, color and spool weight, plus the amount in stock and your target amount; search it, filter by brand, material and color, or sort it by clicking a column
- **Groups:** sort filaments into groups with your own names and filter stock and statistics by them
- **Alternatives:** mark a filament as an alternative to another one; when that one runs low, the alert shows which alternatives you have in stock
- **Custom colors:** add your own colors to the palette and give them a name
- **Spool empty:** takes one spool out of stock and logs the usage
- **Finished products:** models with a picture and up to twelve filaments; logged prints go into the statistics
- **Statistics:** usage by week, month or year, broken down by material and filament, plus the top 5 filaments of the last 30 days
- **Alerts and forecasts:** tells you when something drops below target or will run out soon at your current usage; red means below target, yellow running out, green covered by alternatives
- **Small mode:** a small bar to keep open on the side, with an icon next to the clock
- English and German, light and dark mode, and a short introduction on first start

## Requirements

Windows 10 or 11 with .NET Framework 4.8 (included in Windows 11 and in current versions of Windows 10).

## Building

You need neither Visual Studio nor an SDK. The script uses the C# compiler that comes with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File bauen.ps1
```

This creates `SpoolKeeper.exe` in the project folder. To run the logic tests:

```powershell
powershell -ExecutionPolicy Bypass -File bauen.ps1 -Test
```

The compiler only supports C# 5, so newer language features will not work. Names and comments in the source code are in German.

## Where your data is stored

In `Documents\SpoolKeeper`:

| File | Contents |
|---|---|
| `filaments.xml` | stock, groups, custom colors, products, log entries and alerts |
| `filaments.backup.xml` | the state before the last change |
| `settings.xml` | settings |
| `pictures` | product pictures |

To try things out, you can use a different folder: `SpoolKeeper.exe --daten "D:\Test"`

## Project structure

| Path | Contents |
|---|---|
| `src\Modell.cs` | data, rules for stock and forecasts, loading and saving |
| `src\Hauptfenster.*` | main window with its four tabs |
| `src\Kleinleiste.cs`, `src\TraySymbol.cs` | small mode and the icon next to the clock |
| `src\Dialoge.cs`, `src\Gruppen.cs`, `src\EigeneFarben.cs`, `src\Einfuehrung.cs`, `src\Ueber.cs` | dialogs, settings, groups, custom colors, introduction and about page |
| `src\Sprache.cs` | all texts in German and English |
| `src\Theme.xaml`, `src\Thema.cs` | look and colors |
| `tests\LogikTests.cs` | tests without the user interface |
