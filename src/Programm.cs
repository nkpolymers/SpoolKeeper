using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("SpoolKeeper")]
[assembly: AssemblyProduct("SpoolKeeper")]
[assembly: AssemblyVersion("1.2.0.0")] // die ersten beiden Zahlen stehen auch im Hauptfenster
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace Filamentbestand
{
    public static class Ausgabe
    {
        public static readonly string Nummer = Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
    }

    static class Programm
    {
        /// <summary>Aufruf: SpoolKeeper.exe [--daten Ordner]. Ohne Angabe liegen die Daten unter Dokumente\SpoolKeeper.</summary>
        [STAThread]
        static int Main(string[] args)
        {
            bool eigenerOrdner = args.Length == 2 && args[0] == "--daten";
            string dokumente = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string ordner = Path.GetFullPath(eigenerOrdner ? args[1] : Path.Combine(dokumente, Speicher.OrdnerName));

            // Zwei gleichzeitig offene Programme würden sich gegenseitig die Daten überschreiben.
            // Der Schlüssel behält den früheren Namen und Ordner, damit auch keine ältere Version gleichzeitig läuft;
            // sonst würde ihr beim Umzug der Datenordner weggenommen.
            bool erster, ueblich = ordner.Equals(Path.GetFullPath(Path.Combine(dokumente, Speicher.OrdnerName)), StringComparison.OrdinalIgnoreCase);
            string sperre = ueblich ? Path.GetFullPath(Path.Combine(dokumente, Speicher.AlterOrdnerName)) : ordner;
            string schluessel = "Filamentbestand-" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(sperre.ToLowerInvariant())).Replace('/', '_');
            if (schluessel.Length > 240) schluessel = schluessel.Substring(schluessel.Length - 240);
            using (new Mutex(true, schluessel, out erster))
            {
                if (!eigenerOrdner) ordner = Path.GetFullPath(Speicher.Finde(dokumente, erster));
                Speicher speicher;
                Einstellungen einstellungen;
                try
                {
                    speicher = new Speicher(ordner, erster);
                    einstellungen = speicher.LadeEinstellungen();
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    return NichtLesbar(ordner, ex);
                }
                Sprache.Setze(einstellungen.Englisch);
                if (!erster)
                {
                    MessageBox.Show(Sprache.T("SpoolKeeper ist bereits geöffnet."), "SpoolKeeper", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }
                Datenbestand daten;
                try { daten = speicher.Laden(); }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    return NichtLesbar(ordner, ex);
                }

                var app = new Application();
                app.DispatcherUnhandledException += (s, e) =>
                {
                    try { File.AppendAllText(Path.Combine(ordner, Speicher.FehlerDatei), DateTime.Now + "\r\n" + e.Exception + "\r\n\r\n"); }
                    catch (IOException) { }
                    MessageBox.Show(Sprache.T("Es ist ein unerwarteter Fehler aufgetreten:\n\n{0}\n\nDetails stehen in error.log im Datenordner.", e.Exception.Message), "SpoolKeeper", MessageBoxButton.OK, MessageBoxImage.Error);
                    // Im Small Mode ist das Hauptfenster nie geladen, dort zählt die Leiste.
                    e.Handled = app.Windows.OfType<Window>().Any(f => f.IsLoaded);
                };
                app.Resources = (ResourceDictionary)Ui.LadeXaml("Theme.xaml");
                // Im Small Mode ist das Hauptfenster nur versteckt; beendet wird deshalb ausdrücklich.
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                Thema.Aktuell.Dunkel = einstellungen.Dunkel;
                string exe = "\"" + Assembly.GetExecutingAssembly().Location + "\"";
                // Ein eigener Datenordner bekommt einen eigenen Eintrag, damit er den normalen nicht überschreibt.
                var autostart = eigenerOrdner ? new Autostart("SpoolKeeper " + ordner, exe + " --daten \"" + ordner.TrimEnd('\\') + "\"") : new Autostart("SpoolKeeper", exe);
                autostart.Auffrischen();
                app.Startup += (s, e) =>
                {
                    var haupt = new Hauptfenster(speicher, daten, einstellungen, autostart);
                    app.MainWindow = haupt;
                    if (einstellungen.KleinStarten) haupt.StarteKlein(); else haupt.Show();
                };
                return app.Run();
            }
        }

        static int NichtLesbar(string ordner, Exception ex)
        {
            MessageBox.Show(Sprache.T("Die Daten in\n{0}\nlassen sich nicht öffnen:\n\n{1}", ordner, ex.Message), "SpoolKeeper", MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }
}
