using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace Filamentbestand
{
    /// <summary>Ein fester Text der Oberfläche. Gebundene Elemente wechseln beim Umschalten der Sprache sofort mit.</summary>
    public class Uebersetzung : INotifyPropertyChanged
    {
        readonly string schluessel;

        public Uebersetzung(string schluessel) { this.schluessel = schluessel; }

        public event PropertyChangedEventHandler PropertyChanged;
        public string Text { get { return Sprache.T(schluessel); } }
        public void Melde() { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Text")); }
    }

    /// <summary>
    /// Deutsch oder Englisch. Schlüssel ist immer der deutsche Text; steht er nicht in der Tafel, erscheint er unverändert.
    /// Eigene Eingaben des Benutzers (Namen, Bauteile) werden nie übersetzt.
    /// </summary>
    public static class Sprache
    {
        static readonly Dictionary<string, Uebersetzung> eintraege = new Dictionary<string, Uebersetzung>();

        public static bool Englisch { get; private set; }

        /// <summary>Schreibweise von Zahlen und Monatsnamen.</summary>
        public static CultureInfo Kultur { get; private set; }

        static Sprache() { Kultur = CultureInfo.GetCultureInfo("de-DE"); }

        public static void Setze(bool englisch)
        {
            Englisch = englisch;
            Kultur = CultureInfo.GetCultureInfo(englisch ? "en-US" : "de-DE");
            Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = Kultur;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Kultur;
            foreach (var e in eintraege.Values.ToList()) e.Melde();
        }

        public static string T(string deutsch, params object[] werte)
        {
            string text;
            if (!Englisch || !Tafel.TryGetValue(deutsch, out text)) text = deutsch;
            return werte.Length == 0 ? text : string.Format(Kultur, text, werte);
        }

        public static bool Kennt(string deutsch) { return deutsch != null && Tafel.ContainsKey(deutsch); }

        public static Uebersetzung Eintrag(string deutsch)
        {
            Uebersetzung e;
            if (!eintraege.TryGetValue(deutsch, out e)) eintraege[deutsch] = e = new Uebersetzung(deutsch);
            return e;
        }

        public static readonly Dictionary<string, string> Tafel = new Dictionary<string, string>
        {
            // Kopfzeile und Reiter
            { "Bestand", "Stock" },
            { "Fertige Produkte", "Finished products" },
            { "Statistik", "Statistics" },
            { "Hinweise", "Alerts" },
            { "Version", "Version" },
            { "Small Mode", "Small mode" },
            { "Zu einer kleinen Leiste einklappen", "Collapse to a small bar" },
            { "Light Mode einschalten", "Switch to light mode" },
            { "Dark Mode einschalten", "Switch to dark mode" },
            { "Alle aktuellen Hinweise anzeigen", "Show all current alerts" },

            // Bestand
            { "Mein Bestand", "My stock" },
            { "Suchen, z. B. Matte oder Rot", "Search, e.g. Matte or Red" },
            { "Bestand durchsuchen", "Search stock" },
            { "Nach Hersteller filtern", "Filter by brand" },
            { "Nach Material filtern", "Filter by material" },
            { "Alle Hersteller", "All brands" },
            { "Alle Materialien", "All materials" },
            { "Filament", "Filament" },
            { "Spule", "Spool" },
            { "Ist (Spulen)", "In stock (spools)" },
            { "Soll (Spulen)", "Target (spools)" },
            { "Status", "Status" },
            { "Ist-Menge", "Stock amount" },
            { "Ist-Menge {0}", "Stock amount {0}" },
            { "Soll-Menge", "Target amount" },
            { "Leere Spulen über „Spule leer“ buchen, Korrekturen über den Stift", "Log empty spools with “Spool empty”, make corrections with the pencil" },
            { "Bearbeiten", "Edit" },
            { "Löschen", "Delete" },
            { "Noch etwa {0}", "About {0} left" },
            { "{0} fehlt", "{0} missing" },
            { "{0} fehlen", "{0} missing" },
            { "Im Soll", "On target" },
            { "Noch keine Filamente angelegt", "No filaments added yet" },
            { "{0} · {1} · etwa {2}", "{0} · {1} · about {2}" },
            { "Dein Bestand ist noch leer", "Your stock is still empty" },
            { "Nichts gefunden", "Nothing found" },
            { "Lege rechts dein erstes Filament an. Es erscheint dann hier mit Ist- und Soll-Menge.", "Add your first filament on the right. It will then appear here with its stock and target amounts." },
            { "Ändere die Suche oder setze die Filter zurück.", "Change the search or reset the filters." },

            // Spule leer
            { "Spule leer", "Spool empty" },
            { "Nimmt eine Spule aus dem Bestand und bucht den Verbrauch.", "Takes one spool out of stock and logs the usage." },
            { "Filament wählen", "Choose filament" },
            { "Leere Spule: Filament", "Empty spool: filament" },
            { "Spule entfernen", "Remove spool" },
            { "Im Bestand: {0}, danach {1}. Soll: {2}.", "In stock: {0}, then {1}. Target: {2}." },
            { "Zurzeit ist keine Spule im Bestand.", "There are no spools in stock right now." },
            { "Wähle das Material der leeren Spule.", "Choose the filament of the empty spool." },
            { "Welche Spule ist leer?", "Which spool is empty?" },

            // Filament anlegen und bearbeiten
            { "Filament anlegen", "Add filament" },
            { "Aus der Liste wählen oder etwas Neues eintippen.", "Choose from the list or type something new." },
            { "Zum Bestand hinzufügen", "Add to stock" },
            { "Hersteller", "Brand" },
            { "Materialtyp", "Material type" },
            { "Herstellerbezeichnung", "Product name" },
            { "Spulengewicht", "Spool weight" },
            { "Farbe", "Color" },
            { "Wählen oder eintippen", "Choose or type" },
            { "z. B. PLA Matte", "e.g. PLA Matte" },
            { "z. B. 1 kg", "e.g. 1 kg" },
            { "Filament auf der vollen Spule, ohne das Gewicht der leeren Spule", "Filament on a full spool, without the weight of the empty spool" },
            { "Bitte einen Hersteller wählen oder eintippen.", "Please choose or type a brand." },
            { "Bitte einen Materialtyp wählen oder eintippen.", "Please choose or type a material type." },
            { "Bitte eine Herstellerbezeichnung wählen oder eintippen.", "Please choose or type a product name." },
            { "Bitte ein Spulengewicht zwischen 10 g und 50 kg angeben, z. B. \"750 g\" oder \"1 kg\".", "Please enter a spool weight between 10 g and 50 kg, e.g. \"750 g\" or \"1 kg\"." },
            { "Bitte eine Farbe wählen.", "Please choose a color." },
            { "Filament bearbeiten", "Edit filament" },
            { "Änderungen gelten auch für Produkte, die dieses Filament verwenden.", "Changes also apply to products that use this filament." },
            { "Genau dieses Filament gibt es im Bestand schon.", "This exact filament is already in stock." },
            { "Dieses Filament gibt es schon. Ändern kannst du es in der Liste über den Stift.", "This filament already exists. You can change it in the list with the pencil." },
            { "Dieses Filament gibt es schon", "This filament already exists" },
            { "{0} in {1} ist bereits angelegt. Sollen {2} zum vorhandenen Bestand dazukommen? Die Soll-Menge bleibt bei {3}.", "{0} in {1} already exists. Add {2} to the existing stock? The target amount stays at {3}." },
            { "Dazuzählen", "Add to stock" },
            { "Filament löschen?", "Delete filament?" },
            { "{0} ({1}) wird mit {2} aus dem Bestand gelöscht. Der bisherige Verbrauch bleibt in der Statistik.", "{0} ({1}) will be deleted from your stock along with {2}. Past usage stays in the statistics." },
            { "Verwendet in: {0}. Dort musst du danach ein anderes Filament wählen.", "Used in: {0}. You will need to choose a different filament there." },
            { "Verringern", "Decrease" },
            { "Erhöhen", "Increase" },
            { "{0} verringern", "Decrease {0}" },
            { "{0} erhöhen", "Increase {0}" },
            { "Farbe wählen", "Choose color" },
            { "Farbcode", "Color code" },
            { "Eigene Farbe", "Custom color" },
            { "Übernehmen", "Apply" },

            // Kurzmeldungen
            { "Rückgängig", "Undo" },
            { "Buchung rückgängig gemacht", "Entry undone" },
            { "Eine Spule {0} entfernt", "Removed one spool of {0}" },
            { "{0} {1} hinzugefügt", "Added {0} of {1}" },
            { "{0} angelegt", "{0} added" },
            { "{0} aufgestockt", "{0} restocked" },
            { "{0} × {1} gebucht", "{0} × {1} logged" },
            { "{0} gespeichert", "{0} saved" },
            { "Alle Daten gelöscht", "All data deleted" },

            // Mengen
            { "{0} Spule", "{0} spool" },
            { "{0} Spulen", "{0} spools" },
            { "{0} Sorte", "{0} type" },
            { "{0} Sorten", "{0} types" },
            { "{0} Filament", "{0} filament" },
            { "{0} Filamente", "{0} filaments" },
            { "{0} Produkt", "{0} product" },
            { "{0} Produkte", "{0} products" },
            { "{0} Tag", "{0} day" },
            { "{0} Tage", "{0} days" },
            { "Tage", "days" },
            { "Ist {0} · Soll {1}", "Stock {0} · Target {1}" },
            { "{0} Spule fehlt", "{0} spool missing" },
            { "{0} Spulen fehlen", "{0} spools missing" },
            { "{0} Spule fehlte", "{0} spool was missing" },
            { "{0} Spulen fehlten", "{0} spools were missing" },
            { "Laut Buchung leer", "Logged as empty" },
            { "War laut Buchung leer", "Was logged as empty" },
            { "Reicht keinen Tag mehr", "Less than a day left" },
            { "Reicht noch 1 Tag", "1 day left" },
            { "Reicht noch {0} Tage", "{0} days left" },
            { "Reichte keinen Tag mehr", "Had less than a day left" },
            { "Reichte noch 1 Tag", "Had 1 day left" },
            { "Reichte noch {0} Tage", "Had {0} days left" },
            { "Rest {0} · {1}/Tag", "{0} left · {1}/day" },

            // Warnungen
            { "{0} unter Soll", "{0} below target" },
            { "{0} bald leer", "{0} running out" },
            { "{0} Hinweise", "{0} alerts" },
            { "{0} Filamente unter Soll", "{0} filaments below target" },
            { "{0} Filamente bald leer", "{0} filaments running out" },
            { "{0} Filamente werden knapp", "{0} filaments running low" },
            { "{0} und {1} mehr", "{0} and {1} more" },
            { "Sollmenge unterschritten", "Below target" },
            { "Unter Soll", "Below target" },
            { "Bald leer", "Running out" },
            { "Filament wird knapp", "Filament running low" },
            { "Von diesem Filament ist weniger da als gewünscht.", "You have less of this filament than you want." },
            { "Von diesen {0} Filamenten ist weniger da als gewünscht.", "You have less of these {0} filaments than you want." },
            { "Beim aktuellen Verbrauch reicht dieses Filament weniger als {0}.", "At your current usage, this filament will last less than {0}." },
            { "Beim aktuellen Verbrauch reichen diese Filamente weniger als {0}.", "At your current usage, these filaments will last less than {0}." },
            { "Unter Soll oder beim aktuellen Verbrauch in weniger als 1 Tag leer.", "Below target, or empty in less than 1 day at your current usage." },
            { "Unter Soll oder beim aktuellen Verbrauch in weniger als {0} Tagen leer.", "Below target, or empty in less than {0} days at your current usage." },
            { "Verstanden", "Got it" },

            // Produkte
            { "Neues Produkt", "New product" },
            { "Welche Filamente stecken in welchem Modell, und wie viel davon?", "Which filaments go into which model, and how much of each?" },
            { "Noch keine Produkte", "No products yet" },
            { "Lege ein Modell an und ordne ihm bis zu zwölf Filamente mit Bauteil und Gramm zu.", "Add a model and assign up to twelve filaments to it, each with a part and grams." },
            { "Produkt löschen", "Delete product" },
            { "Produkt bearbeiten", "Edit product" },
            { "Druck buchen", "Log print" },
            { "Noch kein Material zugeordnet", "No material assigned yet" },
            { "{0} pro Stück · {1}", "{0} each · {1}" },
            { "Filament fehlt", "filament missing" },
            { "Bestand reicht nicht", "not enough in stock" },
            { "Bestand reicht für etwa {0}", "stock is enough for about {0}" },
            { "Filament gelöscht", "Filament deleted" },
            { "Produkt löschen?", "Delete product?" },
            { "\"{0}\" wird mit Bild und Materialliste gelöscht. Bereits gebuchter Verbrauch bleibt in der Statistik.", "\"{0}\" will be deleted along with its picture and material list. Usage already logged stays in the statistics." },
            { "Bild nicht gespeichert", "Picture not saved" },
            { "Das Produkt wird ohne neues Bild gespeichert: {0}", "The product is saved without the new picture: {0}" },
            { "Der Verbrauch für \"{0}\" geht in die Statistik. Die Spulenzahl ändert sich erst, wenn du eine Spule als leer meldest.", "The usage for \"{0}\" goes into the statistics. The number of spools only changes when you mark a spool as empty." },
            { "Stückzahl", "Quantity" },
            { "Wie oft gedruckt?", "How many printed?" },
            { "Kein Filament zugeordnet, wird nicht gebucht", "No filament assigned, will not be logged" },
            { "{0} (nur noch etwa {1} da)", "{0} (only about {1} left)" },
            { "Verbrauch buchen", "Log usage" },
            { "Ordne dem Modell bis zu zwölf Filamente zu, jeweils mit Bauteil und Gramm.", "Assign up to twelve filaments to the model, each with a part and grams." },
            { "Hierher ziehen", "Drop here" },
            { "Name des Modells", "Model name" },
            { "z. B. Tischlampe Mond", "e.g. Moon table lamp" },
            { "Bild auswählen", "Choose picture" },
            { "Bild entfernen", "Remove picture" },
            { "Bauteil", "Part" },
            { "Menge", "Amount" },
            { "Gramm", "Grams" },
            { "Material hinzufügen", "Add material" },
            { "Material entfernen", "Remove material" },
            { "Gelöscht, bitte neu wählen", "Deleted, please choose again" },
            { "Erst Filament anlegen", "Add a filament first" },
            { "z. B. Bodenplatte", "e.g. Base plate" },
            { "{0} von {1}", "{0} of {1}" },
            { "Bild vom Modell auswählen", "Choose a picture of the model" },
            { "Bilder", "Pictures" },
            { "Alle Dateien", "All files" },
            { "Das Bild \"{0}\" lässt sich nicht lesen. Am besten klappt PNG oder JPG.", "The picture \"{0}\" could not be read. PNG or JPG works best." },
            { "Bitte einen Namen für das Modell eingeben.", "Please enter a name for the model." },
            { "Zeile {0}: Bitte ein Filament wählen.", "Row {0}: Please choose a filament." },
            { "Zeile {0}: Bitte die Menge in Gramm angeben, z. B. 12,5.", "Row {0}: Please enter the amount in grams, e.g. 12.5." },

            // Statistik
            { "Verbrauch", "Usage" },
            { "Früher", "Earlier" },
            { "Später", "Later" },
            { "Woche", "Week" },
            { "Monat", "Month" },
            { "Jahr", "Year" },
            { "Statistik nach Material filtern", "Filter statistics by material" },
            { "Material", "Material" },
            { "Letzte Buchungen", "Latest entries" },
            { "Die jeweils neueste Buchung lässt sich rückgängig machen.", "The most recent entry can be undone." },
            { "Diese Woche", "This week" },
            { "Dieser Monat", "This month" },
            { "Dieses Jahr", "This year" },
            { "Vorwoche", "Last week" },
            { "Vormonat", "Last month" },
            { "Vorjahr", "Last year" },
            { "{0} bis {1}", "{0} to {1}" },
            { "KW {0}", "W{0}" },
            { "KW {0} {1} ({2} bis {3})", "Week {0}, {1} ({2} to {3})" },
            { "{0} verbraucht", "{0} used" },
            { "Kein Verbrauch in diesem Zeitraum", "No usage in this period" },
            { "In diesem Zeitraum wurde nichts verbraucht.", "Nothing was used in this period." },
            { "Sobald du eine Spule als leer meldest oder einen Druck buchst, steht das hier.", "When you mark a spool as empty or log a print, it will show up here." },
            { "Spule leer: {0}", "Spool empty: {0}" },
            { "Spule leer: {0} (schon komplett über Drucke gebucht)", "Spool empty: {0} (already fully logged through prints)" },
            { "{0} × {1} gedruckt", "{0} × {1} printed" },

            // Hinweise
            { "Aktuelle Hinweise", "Current alerts" },
            { "Abgelaufene Hinweise", "Past alerts" },
            { "Soll gesenkt", "Target lowered" },
            { "Wieder aufgefüllt", "Restocked" },
            { "Aufgebraucht", "Used up" },
            { "Reicht wieder länger", "Lasts longer again" },
            { "Alles in Ordnung", "Everything is fine" },
            { "{0} Filament unter Soll", "{0} filament below target" },
            { "{0} Filament bald leer", "{0} filament running out" },
            { "Die neuesten {0} von {1}", "The latest {0} of {1}" },
            { "Hinweise, die sich erledigt haben", "Alerts that have been resolved" },
            { "Zurzeit fehlt nichts. Fällt ein Filament unter Soll oder ist es bald leer, steht es hier.", "Nothing is missing right now. If a filament drops below target or is running out, it will show up here." },
            { "Noch keine abgelaufenen Hinweise. Sobald sich ein Hinweis erledigt hat, wandert er hierher.", "No past alerts yet. Once an alert is resolved, it moves here." },
            { "Offen", "Open" },
            { "seit {0}", "since {0}" },

            // Small Mode
            { "Großes Fenster öffnen", "Open large window" },
            { "Filament hinzufügen", "Add filament" },
            { "Meldungen", "Notifications" },
            { "Meldungen anzeigen", "Show notifications" },
            { "Benachrichtigung", "Notification" },
            { "Beenden", "Quit" },
            { "Vorhandenes Filament", "Existing filament" },
            { "Neue Spulen", "New spools" },
            { "Hinzufügen", "Add" },
            { "Vorhandenes", "Existing" },
            { "Neues", "New" },

            // Einstellungen
            { "Einstellungen", "Settings" },
            { "Sprache", "Language" },
            { "Gilt sofort im ganzen Programm.", "Applies everywhere right away." },
            { "Dark Mode", "Dark mode" },
            { "Dunkle Farben im ganzen Programm.", "Dark colors in the whole program." },
            { "Im Small Mode starten", "Start in small mode" },
            { "Beim Programmstart erscheint nur die kleine Leiste statt des großen Fensters.", "Only the small bar appears at startup instead of the large window." },
            { "Small Mode im Vordergrund", "Keep small mode on top" },
            { "Die kleine Leiste liegt immer über anderen Programmen.", "The small bar always stays above other programs." },
            { "Mit Windows starten", "Start with Windows" },
            { "SpoolKeeper öffnet sich, sobald du dich am PC anmeldest.", "SpoolKeeper opens as soon as you sign in to your PC." },
            { "Autostart nicht geändert", "Autostart not changed" },
            { "Windows hat die Änderung nicht zugelassen: {0}", "Windows did not allow the change: {0}" },
            { "Warnen, wenn bald leer", "Warn when running out" },
            { "Wenn ein Filament beim aktuellen Verbrauch weniger als so viele Tage reicht. 0 schaltet die Warnung aus.", "When a filament will last less than this many days at your current usage. 0 turns the warning off." },
            { "Verbrauch berechnen aus", "Calculate usage from" },
            { "So viele zurückliegende Tage bestimmen das Verbrauchstempo.", "This many past days determine your rate of usage." },
            { "Zurücksetzen", "Reset" },
            { "Alle Daten löschen", "Delete all data" },
            { "Leert Bestand, Produkte, Statistik und Hinweise.", "Clears stock, products, statistics and alerts." },
            { "Fertig", "Done" },
            { "Wirklich alle Daten löschen?", "Really delete all data?" },
            { "{0}, {1} mit Bildern, die gesamte Statistik und alle Hinweise werden endgültig gelöscht, auch die Sicherung. Das lässt sich nicht rückgängig machen.\n\nDeine Einstellungen bleiben erhalten.",
              "{0}, {1} with pictures, all statistics and all alerts will be permanently deleted, including the backup. This cannot be undone.\n\nYour settings are kept." },
            { "Ja, alles löschen", "Yes, delete everything" },
            { "Nicht zurückgesetzt", "Not reset" },
            { "Deine Daten sind noch da: {0}", "Your data is still there: {0}" },
            { "Fast alles gelöscht", "Almost everything deleted" },
            { "Diese Dateien im Datenordner ließen sich nicht löschen: {0}", "These files in the data folder could not be deleted: {0}" },
            { "Einstellung nicht gespeichert", "Setting not saved" },
            { "Sie gilt nur, bis du das Programm beendest: {0}", "It only applies until you quit the program: {0}" },

            // Einführung
            { "Willkommen bei SpoolKeeper", "Welcome to SpoolKeeper" },
            { "Danach folgen sechs kurze Seiten zu den wichtigsten Funktionen. Du kannst sie jederzeit überspringen.", "Next come six short pages about the main features. You can skip them at any time." },
            { "Überspringen", "Skip" },
            { "Zurück", "Back" },
            { "Weiter", "Next" },
            { "Loslegen", "Get started" },
            { "Einführung", "Introduction" },
            { "Erklärt noch einmal kurz die wichtigsten Funktionen.", "Briefly explains the main features again." },
            { "Ansehen", "View" },
            { "Grundfunktionen", "The basics" },
            { "Im Reiter „Bestand“ siehst du, wie viele Spulen von jedem Filament da sind.", "The “Stock” tab shows how many spools of each filament you have." },
            { "Rechts wählst du Hersteller, Material und Farbe. Neue Spulen eines vorhandenen Filaments trägst du genauso ein.", "Choose brand, material and color on the right. Add new spools of an existing filament the same way." },
            { "Ist und Soll", "In stock and target" },
            { "Ist sind die Spulen, die du hast. Soll ist die Menge, die du immer dahaben möchtest.", "In stock is the number of spools you have. Target is the number you always want to have." },
            { "Ist eine Spule aufgebraucht, melde sie rechts als leer. So stimmen Bestand und Statistik.", "When a spool is used up, mark it as empty on the right. This keeps your stock and statistics correct." },
            { "Hier hinterlegst du, welche Filamente in deinen Modellen stecken.", "This is where you record which filaments go into your models." },
            { "Modell anlegen", "Add a model" },
            { "Mit Name, Bild und bis zu zwölf Filamenten, jeweils mit Bauteil und Gramm.", "With a name, a picture and up to twelve filaments, each with a part and grams." },
            { "Gib an, wie oft du das Modell gedruckt hast. Der Verbrauch geht dann in die Statistik.", "Enter how many times you printed the model. The usage then goes into the statistics." },
            { "Spulen zählen getrennt", "Spools are counted separately" },
            { "Die Spulenzahl ändert sich erst, wenn du eine Spule als leer meldest. Doppelt gezählt wird dabei nichts.", "The number of spools only changes when you mark a spool as empty. Nothing is counted twice." },
            { "Hier siehst du, wie viel Filament du verbrauchst.", "This is where you see how much filament you use." },
            { "Zeitraum wählen", "Choose a period" },
            { "Zeigt den Verbrauch nach Woche, Monat oder Jahr. Ein Klick auf eine Säule zeigt mehr dazu.", "Shows your usage by week, month or year. Click a bar to see more about it." },
            { "Aufteilung ansehen", "See the breakdown" },
            { "Du siehst, welche Materialien und Filamente am meisten verbraucht wurden.", "You can see which materials and filaments were used the most." },
            { "Rückgängig machen", "Undo" },
            { "Vertippt? Unter „Letzte Buchungen“ nimmst du die jeweils neueste Buchung zurück.", "Made a mistake? Under “Latest entries” you can undo the most recent entry." },
            { "SpoolKeeper meldet sich, wenn ein Filament knapp wird.", "SpoolKeeper lets you know when a filament is running low." },
            { "Es sind weniger Spulen da, als du haben möchtest.", "You have fewer spools than you want to have." },
            { "Bei deinem aktuellen Verbrauch ist das Filament in wenigen Tagen aufgebraucht.", "At your current usage, the filament will be used up in a few days." },
            { "Was sich erledigt hat, bleibt im Reiter „Hinweise“ nachlesbar.", "Resolved alerts can still be found in the “Alerts” tab." },
            { "Verbrauchsprognosen", "Usage forecasts" },
            { "SpoolKeeper schätzt, wie lange ein Filament noch reicht.", "SpoolKeeper estimates how long a filament will last." },
            { "So wird gerechnet", "How it is calculated" },
            { "Der Rest wird durch deinen Verbrauch pro Tag geteilt. Voreingestellt zählen dafür die letzten 30 Tage.", "What is left is divided by your usage per day. By default, this is based on the last 30 days." },
            { "Regelmäßig buchen", "Log regularly" },
            { "Die Schätzung entsteht aus gebuchten Drucken und leeren Spulen. Je vollständiger du buchst, desto genauer wird sie.", "The estimate is based on logged prints and empty spools. The more completely you log, the more accurate it gets." },
            { "Grenzen anpassen", "Adjust the limits" },
            { "Voreingestellt warnt SpoolKeeper bei weniger als 7 Tagen. Diese Grenze und den Zeitraum änderst du in den Einstellungen.", "By default, you are warned at less than 7 days. You can change this limit and the period in the settings." },
            { "Eine kleine Leiste, mit der du nebenbei schnell buchst.", "A small bar for quick logging on the side." },
            { "Ein- und ausklappen", "Collapse and expand" },
            { "Der Knopf „Small Mode“ oben rechts klappt das Fenster ein. Die Spule oben in der Leiste öffnet es wieder.", "The “Small mode” button at the top right collapses the window. The spool at the top of the bar opens it again." },
            { "Symbol neben der Uhr", "Icon next to the clock" },
            { "Im Small Mode findest du SpoolKeeper dort statt in der Taskleiste.", "In small mode you will find SpoolKeeper there instead of in the taskbar." },
            { "Dort findest du Dark Mode, Start mit Windows und auch diese Einführung wieder.", "This is where you find dark mode, starting with Windows and this introduction again." },
            { "Tischlampe Mond", "Moon table lamp" },
            { "Ist", "In stock" },
            { "Soll", "Target" },
            { "Rest", "Left" },
            { "Verbrauch pro Tag", "Usage per day" },
            { "Reicht noch", "Will last" },
            // Dialoge allgemein, Laden und Speichern
            { "Schließen", "Close" },
            { "Abbrechen", "Cancel" },
            { "Speichern", "Save" },
            { "OK", "OK" },
            { "Daten wiederhergestellt", "Data restored" },
            { "Speichern fehlgeschlagen", "Saving failed" },
            { "Die letzte Änderung steht noch nicht auf der Festplatte: {0}\n\nSie wird bei der nächsten Änderung erneut gespeichert.", "The last change has not been written to disk yet: {0}\n\nIt will be saved again with the next change." },
            { "Die Datendatei war beschädigt und wurde als {0} aufgehoben.", "The data file was damaged and has been kept as {0}." },
            { "Geladen wurde die letzte Sicherung. Bitte prüfe, ob die letzte Änderung fehlt.", "The last backup was loaded. Please check whether your latest change is missing." },
            { "Es gibt keine lesbare Sicherung, deshalb startet das Programm mit leerem Bestand.", "There is no readable backup, so the program starts with an empty stock." },
            { "SpoolKeeper ist bereits geöffnet.", "SpoolKeeper is already open." },
            { "Die Daten in\n{0}\nlassen sich nicht öffnen:\n\n{1}", "The data in\n{0}\ncould not be opened:\n\n{1}" },
            { "Es ist ein unerwarteter Fehler aufgetreten:\n\n{0}\n\nDetails stehen in error.log im Datenordner.", "An unexpected error occurred:\n\n{0}\n\nDetails are in error.log in the data folder." },

            // Vorgeschlagene Bauteile
            { "Bodenplatte", "Base plate" },
            { "Gehäuse", "Housing" },
            { "Deckel", "Lid" },
            { "Hauptkörper", "Main body" },
            { "Rahmen", "Frame" },
            { "Schrift", "Lettering" },
            { "Logo", "Logo" },
            { "Griff", "Handle" },
            { "Fuß", "Foot" },
            { "Halterung", "Bracket" },
            { "Details", "Details" },
            { "Stützstruktur", "Support" },
            { "Einlage", "Inlay" },

            // Farben
            { "Ohne Farbe", "No color" },
            { "Weiß", "White" },
            { "Naturweiß", "Off-white" },
            { "Hellgrau", "Light gray" },
            { "Silber", "Silver" },
            { "Grau", "Gray" },
            { "Dunkelgrau", "Dark gray" },
            { "Anthrazit", "Anthracite" },
            { "Schwarz", "Black" },
            { "Rosa", "Light pink" },
            { "Pink", "Pink" },
            { "Magenta", "Magenta" },
            { "Koralle", "Coral" },
            { "Hellrot", "Light red" },
            { "Rot", "Red" },
            { "Dunkelrot", "Dark red" },
            { "Weinrot", "Burgundy" },
            { "Pfirsich", "Peach" },
            { "Apricot", "Apricot" },
            { "Orange", "Orange" },
            { "Dunkelorange", "Dark orange" },
            { "Zitronengelb", "Lemon yellow" },
            { "Gelb", "Yellow" },
            { "Gold", "Gold" },
            { "Senfgelb", "Mustard" },
            { "Beige", "Beige" },
            { "Sand", "Sand" },
            { "Holz", "Wood" },
            { "Bronze", "Bronze" },
            { "Kupfer", "Copper" },
            { "Braun", "Brown" },
            { "Schokobraun", "Chocolate brown" },
            { "Khaki", "Khaki" },
            { "Mint", "Mint" },
            { "Hellgrün", "Light green" },
            { "Neongrün", "Neon green" },
            { "Limette", "Lime" },
            { "Grün", "Green" },
            { "Jade", "Jade" },
            { "Dunkelgrün", "Dark green" },
            { "Oliv", "Olive" },
            { "Hellblau", "Light blue" },
            { "Himmelblau", "Sky blue" },
            { "Türkis", "Turquoise" },
            { "Blau", "Blue" },
            { "Marineblau", "Navy blue" },
            { "Flieder", "Lilac" },
            { "Violett", "Purple" },
            { "Dunkelviolett", "Dark purple" }
        };
    }
}
