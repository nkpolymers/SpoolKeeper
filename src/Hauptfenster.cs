using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Filamentbestand
{
    public class ProduktKarte
    {
        public Produkt P;
        public string Name { get { return P.Name; } }
        public string Info { get; set; }
        public Brush Bild { get; set; }
        public bool OhneBild { get { return Bild == null; } }
        public bool KannDrucken { get; set; }
        public List<MaterialAnzeige> Materialien { get; set; }
    }

    public class MaterialAnzeige
    {
        public Brush Pinsel { get; set; }
        public string Bauteil { get; set; }
        public string Filament { get; set; }
        public string Gramm { get; set; }
        public string Kurzinfo { get; set; }
    }

    public class Hauptfenster : Window
    {
        readonly Speicher speicher;
        readonly Lager lager;
        readonly Einstellungen einstellungen;
        readonly Autostart autostart;
        readonly FrameworkElement w;
        Kleinleiste klein; // entsteht beim ersten Wechsel in den Small Mode

        readonly ItemsControl liste, produktListe;
        readonly ComboBox filterHersteller, filterMaterial, filterFarbe, filterGruppe, leerAuswahl, statMaterial, statGruppe;
        readonly TextBox suche;
        readonly FilamentFormular neuFormular = new FilamentFormular();
        readonly Diagramm diagramm;
        readonly Dictionary<string, FilamentZeile> zeilen = new Dictionary<string, FilamentZeile>();
        readonly Dictionary<string, BitmapSource> bilder = new Dictionary<string, BitmapSource>();

        HashSet<string> bekannteWarnungen = new HashSet<string>();
        readonly DispatcherTimer warnUhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        readonly DispatcherTimer meldungUhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        string meldungVorgang;

        Zeitraum zeitraum = Zeitraum.Monat;
        int seite;
        int gewaehlt = -1;
        List<Periode> perioden = new List<Periode>();
        bool fuellt;
        Spalte sortierung = Spalte.Filament;
        bool absteigend;

        public Hauptfenster(Speicher speicher, Datenbestand daten, Einstellungen einstellungen, Autostart autostart)
        {
            this.speicher = speicher;
            this.einstellungen = einstellungen;
            this.autostart = autostart;
            lager = new Lager(daten) { WarnTage = einstellungen.WarnTage, TempoTage = einstellungen.TempoTage };
            lager.FarbenGeaendert += () => { Speichern(); ZeigeAlles(); };

            Title = "SpoolKeeper";
            Width = Math.Min(1320, SystemParameters.WorkArea.Width);
            Height = Math.Min(955, SystemParameters.WorkArea.Height);
            MinWidth = Math.Min(1180, Width);
            MinHeight = Math.Min(620, Height);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            Background = Ui.Pinsel("Hintergrund");
            Foreground = Ui.Pinsel("Schrift");
            FontFamily = (FontFamily)Application.Current.Resources["SchriftArt"];
            FontSize = 13.5;

            w = (FrameworkElement)Ui.LadeXaml("Hauptfenster.xaml");
            Content = w;
            liste = Ui.Teil<ItemsControl>(w, "Liste");
            produktListe = Ui.Teil<ItemsControl>(w, "ProduktListe");
            filterHersteller = Ui.Teil<ComboBox>(w, "FilterHersteller");
            filterMaterial = Ui.Teil<ComboBox>(w, "FilterMaterial");
            filterFarbe = Ui.Teil<ComboBox>(w, "FilterFarbe");
            filterGruppe = Ui.Teil<ComboBox>(w, "FilterGruppe");
            statGruppe = Ui.Teil<ComboBox>(w, "StatGruppe");
            leerAuswahl = Ui.Teil<ComboBox>(w, "LeerAuswahl");
            statMaterial = Ui.Teil<ComboBox>(w, "StatMaterial");
            suche = Ui.Teil<TextBox>(w, "Suche");
            diagramm = Ui.Teil<Diagramm>(w, "Diagramm");
            Ui.Teil<ContentPresenter>(w, "NeuFormular").Content = neuFormular;

            // Bestand
            suche.TextChanged += (s, e) => ZeigeListe();
            filterHersteller.SelectionChanged += (s, e) => { if (!fuellt) ZeigeListe(); };
            filterMaterial.SelectionChanged += (s, e) => { if (!fuellt) ZeigeListe(); };
            filterFarbe.SelectionChanged += (s, e) => { if (!fuellt) ZeigeListe(); };
            filterGruppe.SelectionChanged += (s, e) => { if (!fuellt) ZeigeListe(); };
            Ui.Teil<Button>(w, "GruppenKnopf").Click += (s, e) => MitAbdunklung(new GruppenDialog(this, lager, () => { Speichern(); ZeigeAlles(); }).Zeigen);
            liste.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(ListeKlick));
            foreach (Spalte spalte in Enum.GetValues(typeof(Spalte)))
            {
                var diese = spalte;
                Ui.Teil<Button>(w, "Kopf" + spalte).Click += (s, e) => SortiereNach(diese);
            }
            leerAuswahl.SelectionChanged += (s, e) => ZeigeLeerInfo();
            Ui.Teil<Button>(w, "LeerKnopf").Click += (s, e) =>
            {
                var z = leerAuswahl.SelectedItem as FilamentZeile;
                if (z != null) SpuleLeer(z.F);
            };
            Ui.Teil<Button>(w, "NeuKnopf").Click += (s, e) => FilamentAnlegen(neuFormular);
            Ui.Teil<Button>(w, "WarnKnopf").Click += (s, e) => ZeigeWarnung(Warnungen());
            Ui.Teil<Button>(w, "KleinKnopf").Click += (s, e) => { ZeigeKlein(); Hide(); };
            Ui.Teil<Button>(w, "UeberKnopf").Click += (s, e) => MitAbdunklung(new UeberDialog(this).Zeigen);
            Ui.Teil<Button>(w, "EinstellungsKnopf").Click += (s, e) => ZeigeEinstellungen();
            Ui.Teil<Button>(w, "ModusKnopf").Click += (s, e) => { einstellungen.Dunkel = !einstellungen.Dunkel; UebernimmEinstellungen(); };

            // Produkte
            Ui.Teil<Button>(w, "ProduktNeu").Click += (s, e) => ProduktBearbeiten(null);
            produktListe.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(ProduktKlick));

            // Statistik
            var zeiten = new Dictionary<string, Zeitraum> { { "ZWoche", Zeitraum.Woche }, { "ZMonat", Zeitraum.Monat }, { "ZJahr", Zeitraum.Jahr } };
            Ui.Teil<RadioButton>(w, "ZMonat").IsChecked = true;
            foreach (var z in zeiten)
            {
                var wert = z.Value;
                Ui.Teil<RadioButton>(w, z.Key).Checked += (s, e) => { zeitraum = wert; seite = 0; gewaehlt = -1; ZeigeStatistik(); };
            }
            Ui.Teil<Button>(w, "FensterZurueck").Click += (s, e) => { seite++; gewaehlt = -1; ZeigeStatistik(); };
            Ui.Teil<Button>(w, "FensterVor").Click += (s, e) => { seite--; gewaehlt = -1; ZeigeStatistik(); };
            statMaterial.SelectionChanged += (s, e) => { if (!fuellt) ZeigeStatistik(); };
            statGruppe.SelectionChanged += (s, e) => { if (!fuellt) ZeigeStatistik(); };
            Ui.Teil<RadioButton>(w, "NachMaterial").Checked += (s, e) => ZeigeAnteile();
            Ui.Teil<RadioButton>(w, "NachFilament").Checked += (s, e) => ZeigeAnteile();
            diagramm.Ausgewaehlt += i => { gewaehlt = i; ZeigeStatistik(); };

            Ui.Teil<Button>(w, "MeldungRueck").Click += (s, e) => Rueckgaengig(meldungVorgang);
            meldungUhr.Tick += (s, e) => VersteckeMeldung();
            warnUhr.Tick += (s, e) =>
            {
                if (Dialog.Offen > 0) return; // erst warnen, wenn der offene Dialog zu ist
                warnUhr.Stop();
                PruefeWarnungen(null);
            };

            SourceInitialized += (s, e) => FaerbeTitelleiste();
            Activated += (s, e) =>
            {
                // Nach Mitternacht stimmen "Diese Woche" und die Prognosen sonst nicht mehr.
                ZeigeStatistik();
                PflegeStill();
                ZeigeWarnKnopf();
                ZeigeHinweise();
            };
            ContentRendered += Gestartet;
            Closing += (s, e) =>
            {
                // Übernimmt eine Zahl, die gerade noch im Feld getippt wird.
                var feld = System.Windows.Input.Keyboard.FocusedElement as TextBox;
                if (feld != null) System.Windows.Input.Keyboard.ClearFocus();
            };
            Closed += (s, e) => Application.Current.Shutdown();

            PflegeStill();
            ZeigeModus();
            ZeigeAlles();
            MerkeWarnungen(Warnungen());
        }

        void PflegeStill()
        {
            if (!lager.PflegeHinweise(DateTime.Now)) return;
            try { speicher.Speichern(lager.Daten); }
            catch (IOException) { } // nicht dringend: Die nächste Änderung speichert es mit und meldet Fehler.
            catch (UnauthorizedAccessException) { }
        }

        void Gestartet(object sender, EventArgs e)
        {
            ContentRendered -= Gestartet;
            if (speicher.Hinweis != null) MitAbdunklung(() => { Dialog.Hinweis(this, "Daten wiederhergestellt", speicher.Hinweis); return true; });
            if (!speicher.ErsterStart) return;
            MitAbdunklung(new Einfuehrung(this, englisch => { einstellungen.Englisch = englisch; UebernimmSprache(); }).Zeigen);
            // Erst jetzt: Mit den gespeicherten Einstellungen gilt der erste Start als erledigt, auch nach dem Überspringen.
            SpeichereEinstellungen();
        }

        // ---------- Small Mode ----------

        bool IstKlein { get { return klein != null && klein.IsVisible; } }

        /// <summary>Das Fenster, über dem Rückfragen erscheinen.</summary>
        Window Vorne { get { return IstKlein ? klein.Vorderes : this; } }

        /// <summary>Programmstart ohne großes Fenster. Was schon knapp ist, zeigt nur die Zahl an der Glocke.</summary>
        public void StarteKlein()
        {
            ContentRendered -= Gestartet;
            ZeigeKlein();
            if (speicher.Hinweis != null) Dialog.Hinweis(Vorne, "Daten wiederhergestellt", speicher.Hinweis);
        }

        void ZeigeKlein()
        {
            if (klein == null)
            {
                klein = new Kleinleiste(einstellungen, SpeichereEinstellungen, BaueKarte);
                klein.Gross += ZeigeGross;
                klein.EinstellungenOeffnen += ZeigeEinstellungen;
                klein.Rueckgaengig += Rueckgaengig;
                klein.Closed += (s, e) => Application.Current.Shutdown();
            }
            ZeigeWarnKnopf();
            klein.Show();
        }

        void ZeigeGross()
        {
            klein.RaeumeAuf();
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            klein.Hide();
        }

        Dialog BaueKarte(LeistenKarte art)
        {
            if (art == LeistenKarte.Hinzufuegen) return new HinzufuegenKarte(klein, lager, FilamentAnlegen, Auffuellen);
            if (art == LeistenKarte.SpuleLeer) return new SpuleLeerKarte(klein, lager, SpuleLeer);
            return new MeldungsKarte(klein, Warnungen());
        }

        void ZeigeEinstellungen()
        {
            // Eine Karte, die erst während des Dialogs zugeht (Zurücksetzen), ließe die Leiste gesperrt zurück.
            if (IstKlein) klein.RaeumeAuf();
            MitAbdunklung(new EinstellungsDialog(Vorne, einstellungen, autostart, UebernimmEinstellungen, Zuruecksetzen).Zeigen);
            if (lager.WarnTage == einstellungen.WarnTage && lager.TempoTage == einstellungen.TempoTage) return;
            lager.WarnTage = einstellungen.WarnTage;
            lager.TempoTage = einstellungen.TempoTage;
            SpeichereEinstellungen();
            Speichern();
            ZeigeWarnKnopf();
            ZeigeHinweise();
            MerkeWarnungen(Warnungen()); // was nur durch die neue Grenze dazukommt, zeigt die Zahl am Knopf
        }

        bool Zuruecksetzen(Window besitzer)
        {
            if (!Dialog.Frage(besitzer, "Wirklich alle Daten löschen?",
                Sprache.T("{0}, {1} mit Bildern, alle Gruppen und eigenen Farben, die gesamte Statistik und alle Hinweise werden endgültig gelöscht, auch die Sicherung. Das lässt sich nicht rückgängig machen.\n\nDeine Einstellungen bleiben erhalten.",
                    Text.Anzahl(lager.Daten.Filamente.Count, "{0} Filament", "{0} Filamente"), Text.Anzahl(lager.Daten.Produkte.Count, "{0} Produkt", "{0} Produkte")), "Ja, alles löschen", true)) return false;
            List<string> uebrig;
            try { uebrig = speicher.Zuruecksetzen(); }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                Dialog.Hinweis(besitzer, "Nicht zurückgesetzt", Sprache.T("Deine Daten sind noch da: {0}", ex.Message));
                return false;
            }
            warnUhr.Stop();
            lager.Leeren();
            zeilen.Clear();
            bilder.Clear();
            bekannteWarnungen.Clear();
            seite = 0;
            gewaehlt = -1;
            suche.Text = "";
            neuFormular.Leeren();
            ZeigeAlles();
            if (uebrig.Count > 0)
                Dialog.Hinweis(besitzer, "Fast alles gelöscht", Sprache.T("Diese Dateien im Datenordner ließen sich nicht löschen: {0}", string.Join(", ", uebrig)));
            Melde(Sprache.T("Alle Daten gelöscht"), null);
            return true;
        }

        void UebernimmSprache()
        {
            if (Sprache.Englisch == einstellungen.Englisch) return;
            Sprache.Setze(einstellungen.Englisch);
            VersteckeMeldung();
            neuFormular.SpracheGeaendert();
            ZeigeAlles();
            ZeigeModus();
        }

        void UebernimmEinstellungen()
        {
            UebernimmSprache();
            ZeigeModus();
            if (klein != null) klein.UebernimmEbene();
            SpeichereEinstellungen();
        }

        void ZeigeModus()
        {
            Thema.Aktuell.Dunkel = einstellungen.Dunkel;
            string name = Sprache.T(einstellungen.Dunkel ? "Light Mode einschalten" : "Dark Mode einschalten");
            Ui.Teil<Symbol>(w, "ModusSymbol").Art = einstellungen.Dunkel ? "sonne" : "mond";
            var knopf = Ui.Teil<Button>(w, "ModusKnopf");
            knopf.ToolTip = name;
            AutomationProperties.SetName(knopf, name);
            FaerbeTitelleiste();
        }

        void SpeichereEinstellungen()
        {
            try { speicher.Speichern(einstellungen); }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                Dialog.Hinweis(Vorne, "Einstellung nicht gespeichert", Sprache.T("Sie gilt nur, bis du das Programm beendest: {0}", ex.Message));
            }
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr fenster, int attribut, ref int wert, int groesse);

        void FaerbeTitelleiste()
        {
            var griff = new WindowInteropHelper(this).Handle;
            if (griff == IntPtr.Zero) return; // noch nie gezeigt; SourceInitialized holt es nach
            // Titelleiste im Ton des Hintergrunds, Schrift und Knöpfe passend dazu; ältere Windows-Versionen ignorieren es.
            int dunkel = Thema.Aktuell.Dunkel ? 1 : 0;
            var c = Thema.Aktuell["Hintergrund"];
            int farbe = c.R | c.G << 8 | c.B << 16;
            DwmSetWindowAttribute(griff, 20, ref dunkel, 4);
            DwmSetWindowAttribute(griff, 35, ref farbe, 4);
        }

        // ---------- Gemeinsames ----------

        public bool MitAbdunklung(Func<bool> dialog)
        {
            var a = Ui.Teil<Border>(w, "Abdunklung");
            a.Visibility = Visibility.Visible;
            try { return dialog(); }
            finally { a.Visibility = Visibility.Collapsed; }
        }

        bool Frage(string titel, string text, string ja, bool gefaehrlich)
        {
            return MitAbdunklung(() => Dialog.Frage(Vorne, titel, text, ja, gefaehrlich));
        }

        void Speichern()
        {
            lager.PflegeHinweise(DateTime.Now);
            try { speicher.Speichern(lager.Daten); }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                MitAbdunklung(() =>
                {
                    Dialog.Hinweis(Vorne, "Speichern fehlgeschlagen", Sprache.T("Die letzte Änderung steht noch nicht auf der Festplatte: {0}\n\nSie wird bei der nächsten Änderung erneut gespeichert.", ex.Message));
                    return true;
                });
            }
        }

        void ZeigeAlles()
        {
            ZeigeFilter();
            ZeigeWarnKnopf(); // vor der Liste, denn sie lässt sich nach dem Status sortieren
            ZeigeListe();
            neuFormular.Vorschlaege(lager);
            ZeigeProdukte();
            ZeigeStatistik();
            ZeigeHinweise();
        }

        void Melde(string text, string vorgang)
        {
            if (IstKlein) { klein.Melde(text, vorgang); return; }
            meldungVorgang = vorgang;
            Ui.Teil<TextBlock>(w, "MeldungText").Text = text;
            Ui.Teil<Button>(w, "MeldungRueck").Visibility = vorgang == null ? Visibility.Collapsed : Visibility.Visible;
            Ui.Teil<Border>(w, "Meldung").Visibility = Visibility.Visible;
            meldungUhr.Stop();
            meldungUhr.Start();
        }

        void VersteckeMeldung()
        {
            meldungUhr.Stop();
            Ui.Teil<Border>(w, "Meldung").Visibility = Visibility.Collapsed;
        }

        void Rueckgaengig(string vorgang)
        {
            if (!lager.Rueckgaengig(vorgang)) return;
            Speichern();
            ZeigeAlles();
            Melde(Sprache.T("Buchung rückgängig gemacht"), null);
            PruefeWarnungen(null);
        }

        // ---------- Warnungen ----------

        List<Warnung> Warnungen() { return lager.Warnungen(DateTime.Now); }

        void MerkeWarnungen(List<Warnung> alle) { bekannteWarnungen = new HashSet<string>(alle.SelectMany(x => x.Bekannt)); }

        /// <summary>Warnt bei allem, was neu unter Soll liegt oder bald leer ist, und bei <paramref name="immer"/> auch erneut.</summary>
        void PruefeWarnungen(Filament immer)
        {
            var alle = Warnungen();
            var melden = alle.Where(x => !bekannteWarnungen.Contains(x.Schluessel) || x.F == immer).ToList();
            MerkeWarnungen(alle);
            if (melden.Count > 0) ZeigeWarnung(melden);
        }

        void ZeigeWarnung(List<Warnung> liste)
        {
            if (liste.Count == 0) return;
            if (IstKlein) klein.Warne(liste);
            else MitAbdunklung(() => new WarnDialog(this, liste, lager.WarnTage).Zeigen());
        }

        void ZeigeWarnKnopf()
        {
            var alle = Warnungen();
            int n = alle.Count;
            string text = WarnDialog.Kurz(alle);
            var stufe = n == 0 ? Ampel.Keine : alle[0].Stufe; // der dringendste steht vorn
            if (klein != null) klein.ZeigeAnzahl(n, text, stufe);
            Ui.Teil<System.Windows.Shapes.Ellipse>(w, "WarnPunkt").Fill = Ui.AmpelPinsel(stufe);
            Ui.Teil<Button>(w, "WarnKnopf").Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            Ui.Teil<TextBlock>(w, "WarnText").Text = text;
            AutomationProperties.SetName(Ui.Teil<Button>(w, "WarnKnopf"), text);

            var stufen = alle.GroupBy(x => x.F.Id).ToDictionary(g => g.Key, g => g.Max(x => x.Stufe));
            foreach (var f in lager.Daten.Filamente)
            {
                var z = Zeile(f);
                Ampel neu;
                stufen.TryGetValue(f.Id, out neu);
                if (z.Stufe == neu) continue;
                z.Stufe = neu;
                z.Aktualisieren();
            }
        }

        // ---------- Reiter Bestand ----------

        FilamentZeile Zeile(Filament f)
        {
            FilamentZeile z;
            if (!zeilen.TryGetValue(f.Id, out z)) zeilen[f.Id] = z = new FilamentZeile(f, MengeGeaendert);
            return z;
        }

        void MengeGeaendert(FilamentZeile z)
        {
            z.Aktualisieren();
            Speichern();
            ZeigeListe(true); // sonst rutscht die Zeile beim Klicken auf Plus oder Minus unter der Maus weg
            ZeigeWarnKnopf();
            ZeigeProdukte();
            ZeigeHinweise();
            // Kurz warten, damit mehrfaches Klicken auf Plus oder Minus nicht unterbrochen wird.
            warnUhr.Stop();
            warnUhr.Start();
        }

        void FuelleFilter(ComboBox c, string alle, IEnumerable<string> werte)
        {
            var neu = new[] { alle }.Concat(werte.Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)).ToList();
            var alt = c.ItemsSource as List<string>;
            if (alt != null && alt.SequenceEqual(neu)) return;
            string auswahl = c.SelectedItem as string;
            fuellt = true;
            c.ItemsSource = neu;
            c.SelectedIndex = Math.Max(0, neu.IndexOf(auswahl));
            fuellt = false;
        }

        void ZeigeFilter()
        {
            string alleMaterialien = Sprache.T("Alle Materialien");
            FuelleFilter(filterHersteller, Sprache.T("Alle Hersteller"), lager.Daten.Filamente.Select(f => f.Hersteller));
            FuelleFilter(filterMaterial, alleMaterialien, lager.Daten.Filamente.Select(f => f.Material));
            FuelleFilter(statMaterial, alleMaterialien, lager.Daten.Buchungen.Select(b => b.Material));
            FuelleFarben();
            FuelleGruppen(filterGruppe, true);
            FuelleGruppen(statGruppe, false);
        }

        /// <summary>Eintrag im Farbfilter. Hex null steht für alle, ein leeres Hex für Filamente ohne Farbe.</summary>
        class FarbEintrag
        {
            public string Hex { get; set; }
            public string Name { get; set; }
            public bool MitPunkt { get { return !string.IsNullOrEmpty(Hex); } }
            public Brush Pinsel { get { return Ui.FarbPinsel(Hex); } }
            public override string ToString() { return Name; }
        }

        static string FarbSchluessel(string hex)
        {
            var p = Farben.Naechste(hex);
            return p == null ? "" : p.Hex;
        }

        /// <summary>Bietet die Farben im Bestand an. Ähnliche Töne mit demselben Namen sind ein Eintrag.</summary>
        void FuelleFarben()
        {
            var farben = lager.Daten.Filamente.Select(f => f.Farbe).ToList();
            var neu = new List<FarbEintrag> { new FarbEintrag { Name = Sprache.T("Alle Farben") } };
            neu.AddRange(Farben.Vorhandene(farben).Select(p => new FarbEintrag { Hex = p.Hex, Name = p.Anzeige }));
            if (farben.Any(x => Farben.Normal(x) == null)) neu.Add(new FarbEintrag { Hex = "", Name = Sprache.T("Ohne Farbe") });
            var alt = filterFarbe.ItemsSource as List<FarbEintrag>;
            if (alt != null && alt.Select(x => x.Hex + "|" + x.Name).SequenceEqual(neu.Select(x => x.Hex + "|" + x.Name))) return;
            var auswahl = filterFarbe.SelectedItem as FarbEintrag;
            fuellt = true;
            filterFarbe.ItemsSource = neu;
            filterFarbe.SelectedIndex = auswahl == null ? 0 : Math.Max(0, neu.FindIndex(x => x.Hex == auswahl.Hex));
            fuellt = false;
        }

        /// <summary>Eintrag im Gruppenfilter. Id null steht für alle, eine leere Id für Filamente ohne Gruppe.</summary>
        class GruppenWahl
        {
            public string Id, Name;
            public override string ToString() { return Name; }
        }

        /// <summary>Der Filter erscheint erst, wenn es eine Gruppe gibt.</summary>
        void FuelleGruppen(ComboBox c, bool mitOhne)
        {
            var neu = lager.Gruppen().Select(g => new GruppenWahl { Id = g.Id, Name = g.Name }).ToList();
            c.Visibility = neu.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (mitOhne && neu.Count > 0) neu.Add(new GruppenWahl { Id = "", Name = Sprache.T("Ohne Gruppe") });
            neu.Insert(0, new GruppenWahl { Name = Sprache.T("Alle Gruppen") });
            var alt = c.ItemsSource as List<GruppenWahl>;
            if (alt != null && alt.Select(x => x.Id + "|" + x.Name).SequenceEqual(neu.Select(x => x.Id + "|" + x.Name))) return;
            string auswahl = GewaehlteGruppe(c);
            fuellt = true;
            c.ItemsSource = neu;
            c.SelectedIndex = Math.Max(0, neu.FindIndex(x => x.Id == auswahl));
            fuellt = false;
        }

        static string GewaehlteGruppe(ComboBox c)
        {
            var x = c.SelectedItem as GruppenWahl;
            return x == null ? null : x.Id;
        }

        List<Filament> InGruppe(List<Filament> alle, string id)
        {
            if (id == null) return alle;
            if (id == "") return alle.Where(f => lager.Daten.Gruppen.All(g => !g.FilamentIds.Contains(f.Id))).ToList();
            var gruppe = lager.Daten.Gruppen.First(g => g.Id == id);
            return alle.Where(f => gruppe.FilamentIds.Contains(f.Id)).ToList();
        }

        /// <summary>Was Diagramm und Aufteilung zeigen: alles oder nur die Filamente der gewählten Gruppe.</summary>
        List<Buchung> StatistikBuchungen()
        {
            var gruppe = lager.Daten.Gruppen.FirstOrDefault(g => g.Id == GewaehlteGruppe(statGruppe));
            return gruppe == null ? lager.Daten.Buchungen : lager.Daten.Buchungen.Where(b => gruppe.FilamentIds.Contains(b.FilamentId)).ToList();
        }

        static bool Gleich(string a, string b) { return string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase); }

        /// <summary>Ein weiterer Klick auf dieselbe Spalte dreht die Reihenfolge um.</summary>
        void SortiereNach(Spalte spalte)
        {
            absteigend = spalte == sortierung ? !absteigend : spalte == Spalte.Status; // beim Status zuerst das Dringendste
            sortierung = spalte;
            ZeigeListe();
            Ui.Teil<ScrollViewer>(w, "ListeRollen").ScrollToTop();
        }

        void ZeigeSortierung()
        {
            foreach (Spalte spalte in Enum.GetValues(typeof(Spalte)))
            {
                var kopf = Ui.Teil<Button>(w, "Kopf" + spalte);
                kopf.Tag = spalte != sortierung ? null : absteigend ? "ab" : "auf";
                AutomationProperties.SetItemStatus(kopf, spalte != sortierung ? "" : Sprache.T(absteigend ? "Absteigend sortiert" : "Aufsteigend sortiert"));
            }
        }

        /// <param name="halten">Die Zeilen behalten ihren Platz, auch wenn sie nach der Sortierung woanders hingehören.</param>
        void ZeigeListe(bool halten = false)
        {
            ZeigeSortierung();
            var alle = lager.Sortiert();
            string h = filterHersteller.SelectedIndex > 0 ? (string)filterHersteller.SelectedItem : null;
            string m = filterMaterial.SelectedIndex > 0 ? (string)filterMaterial.SelectedItem : null;
            var farbwahl = filterFarbe.SelectedItem as FarbEintrag;
            string farbe = farbwahl == null ? null : farbwahl.Hex;
            var worte = suche.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var f in alle)
            {
                var z = Zeile(f);
                var original = lager.Finde(f.AlternativeFuerId);
                z.Gruppen = string.Join(", ", lager.GruppenVon(f).Select(g => g.Name));
                z.Original = original == null ? "" : Text.MitFarbe(original);
                z.Ersatz = string.Join(", ", lager.AlternativenZu(f).Select(Text.MitFarbe));
            }
            var inGruppe = InGruppe(lager.Sortiert(sortierung, absteigend, f => Zeile(f).Stufe), GewaehlteGruppe(filterGruppe));
            var sicht = inGruppe.Where(f => (h == null || Gleich(f.Hersteller, h)) && (m == null || Gleich(f.Material, m)) && (farbe == null || FarbSchluessel(f.Farbe) == farbe)
                    && worte.All(x => (f.Name + " " + f.Material + " " + Farben.Name(f.Farbe) + " " + Zeile(f).Gruppen + " " + Zeile(f).Original).IndexOf(x, StringComparison.CurrentCultureIgnoreCase) >= 0))
                .Select(Zeile).ToList();
            var bisher = liste.ItemsSource as List<FilamentZeile>;
            if (halten && bisher != null) sicht = sicht.OrderBy(z => bisher.IndexOf(z)).ToList();
            Uebernimm(liste, sicht);

            Ui.Teil<TextBlock>(w, "BestandInfo").Text = alle.Count == 0 ? Sprache.T("Noch keine Filamente angelegt")
                : Sprache.T("{0} · {1} · etwa {2}", Text.Spulen(inGruppe.Sum(f => f.Ist)), Text.Anzahl(inGruppe.Count, "{0} Sorte", "{0} Sorten"), Text.Gewicht(inGruppe.Sum(f => f.VerfuegbarG)));
            Ui.Teil<FrameworkElement>(w, "BestandLeer").Visibility = sicht.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Ui.Teil<FrameworkElement>(w, "Tabellenkopf").Visibility = sicht.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            Ui.Teil<TextBlock>(w, "BestandLeerTitel").Text = Sprache.T(alle.Count == 0 ? "Dein Bestand ist noch leer" : "Nichts gefunden");
            Ui.Teil<TextBlock>(w, "BestandLeerText").Text = Sprache.T(alle.Count == 0
                ? "Lege rechts dein erstes Filament an. Es erscheint dann hier mit Ist- und Soll-Menge."
                : "Ändere die Suche oder setze die Filter zurück.");

            var auswahl = leerAuswahl.SelectedItem;
            Uebernimm(leerAuswahl, alle.Where(f => f.Ist > 0).Select(Zeile).ToList());
            if (auswahl != null && leerAuswahl.Items.Contains(auswahl)) leerAuswahl.SelectedItem = auswahl;
            ZeigeLeerInfo();
        }

        /// <summary>Tauscht die Einträge nur aus, wenn sich die Reihenfolge ändert; so bleibt der Fokus erhalten.</summary>
        static void Uebernimm(ItemsControl c, List<FilamentZeile> neu)
        {
            var alt = c.ItemsSource as List<FilamentZeile>;
            if (alt == null || !alt.SequenceEqual(neu)) c.ItemsSource = neu;
            foreach (var z in neu) z.Aktualisieren();
        }

        void ZeigeLeerInfo()
        {
            var z = leerAuswahl.SelectedItem as FilamentZeile;
            Ui.Teil<Button>(w, "LeerKnopf").IsEnabled = z != null;
            Ui.Teil<TextBlock>(w, "LeerInfo").Text = z != null
                ? Sprache.T("Im Bestand: {0}, danach {1}. Soll: {2}.", z.F.Ist, z.F.Ist - 1, z.F.Soll)
                : Sprache.T(leerAuswahl.Items.Count == 0 ? "Zurzeit ist keine Spule im Bestand." : "Wähle das Material der leeren Spule.");
        }

        void SpuleLeer(Filament f)
        {
            if (f.Ist <= 0) return;
            string vorgang = lager.SpuleLeer(f, DateTime.Now);
            leerAuswahl.SelectedItem = null;
            Speichern();
            ZeigeAlles();
            Melde(Sprache.T("Eine Spule {0} entfernt", f.Name), vorgang);
            PruefeWarnungen(f);
        }

        /// <summary>Neue Spulen eines Filaments, das es im Bestand schon gibt.</summary>
        void Auffuellen(Filament f, int spulen)
        {
            f.Ist = Math.Min(999, f.Ist + spulen);
            Speichern();
            ZeigeAlles();
            Melde(Sprache.T("{0} {1} hinzugefügt", Text.Spulen(spulen), f.Name), null);
            PruefeWarnungen(null);
        }

        void FilamentAnlegen(FilamentFormular formular)
        {
            var f = formular.Lies();
            if (f == null) return;
            var gleich = lager.FindeGleiches(f);
            if (gleich != null)
            {
                if (f.Ist == 0) { formular.ZeigeFehler("Dieses Filament gibt es schon. Ändern kannst du es in der Liste über den Stift."); return; }
                if (!Frage("Dieses Filament gibt es schon", Sprache.T("{0} in {1} ist bereits angelegt. Sollen {2} zum vorhandenen Bestand dazukommen? Die Soll-Menge bleibt bei {3}.",
                    gleich.Name, Farben.Name(gleich.Farbe), Text.Spulen(f.Ist), gleich.Soll), "Dazuzählen", false)) return;
                gleich.Ist = Math.Min(999, gleich.Ist + f.Ist);
                if (f.AlternativeFuerId != null && f.AlternativeFuerId != gleich.Id) gleich.AlternativeFuerId = f.AlternativeFuerId;
            }
            else lager.Daten.Filamente.Add(f);
            var ziel = gleich ?? f;
            lager.SetzeGruppen(ziel, lager.GruppenVon(ziel).Select(g => g.Id).Concat(formular.GewaehlteGruppen));
            formular.NachHinzufuegen(f);
            Speichern();
            ZeigeAlles();
            Melde(Sprache.T(gleich == null ? "{0} angelegt" : "{0} aufgestockt", f.Name), null);
            PruefeWarnungen(null);
        }

        void ListeKlick(object sender, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var z = b == null ? null : b.DataContext as FilamentZeile;
            if (z == null) return;
            if ((b.Tag as string) == "bearbeiten")
            {
                var d = new FilamentDialog(this, lager, z.F);
                if (!MitAbdunklung(d.Zeigen)) return;
                var n = d.Ergebnis;
                z.F.Hersteller = n.Hersteller;
                z.F.Material = n.Material;
                z.F.Bezeichnung = n.Bezeichnung;
                z.F.SpulengewichtG = n.SpulengewichtG;
                z.F.Farbe = n.Farbe;
                z.F.Ist = n.Ist;
                z.F.Soll = n.Soll;
                z.F.AlternativeFuerId = n.AlternativeFuerId;
                lager.SetzeGruppen(z.F, d.Gruppen);
            }
            else if ((b.Tag as string) == "loeschen")
            {
                var p = lager.ProdukteMit(z.F);
                string text = Sprache.T("{0} ({1}) wird mit {2} aus dem Bestand gelöscht. Der bisherige Verbrauch bleibt in der Statistik.", z.Name, Farben.Name(z.F.Farbe), Text.Spulen(z.F.Ist))
                    + (p.Count == 0 ? "" : "\n\n" + Sprache.T("Verwendet in: {0}. Dort musst du danach ein anderes Filament wählen.", string.Join(", ", p.Select(x => x.Name))));
                if (!Frage("Filament löschen?", text, "Löschen", true)) return;
                lager.Loesche(z.F);
                zeilen.Remove(z.Id);
            }
            else return;
            Speichern();
            ZeigeAlles();
            PruefeWarnungen(null);
        }

        // ---------- Reiter Produkte ----------

        BitmapSource Bild(Produkt p)
        {
            if (string.IsNullOrEmpty(p.Bild)) return null;
            BitmapSource b;
            if (bilder.TryGetValue(p.Bild, out b)) return b;
            try { b = Ui.LadeBild(System.IO.Path.Combine(speicher.Bilder, System.IO.Path.GetFileName(p.Bild))); }
            catch (Exception ex)
            {
                // Ein fehlendes oder defektes Bild soll das Programm nicht aufhalten.
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException)) throw;
                b = null;
            }
            bilder[p.Bild] = b;
            return b;
        }

        void ZeigeProdukte()
        {
            produktListe.ItemsSource = lager.Daten.Produkte.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).Select(p =>
            {
                var bild = Bild(p);
                int? reicht = lager.ReichtFuer(p);
                bool fehlt = p.Materialien.Any(m => lager.Finde(m.FilamentId) == null);
                return new ProduktKarte
                {
                    P = p,
                    Bild = bild == null ? null : new ImageBrush(bild) { Stretch = Stretch.UniformToFill },
                    KannDrucken = p.Materialien.Any(m => lager.Finde(m.FilamentId) != null),
                    Info = p.Materialien.Count == 0 ? Sprache.T("Noch kein Material zugeordnet")
                        : Sprache.T("{0} pro Stück · {1}", Text.Gewicht(p.GesamtG), fehlt ? Sprache.T("Filament fehlt") : reicht == 0 ? Sprache.T("Bestand reicht nicht") : Sprache.T("Bestand reicht für etwa {0}", reicht)),
                    Materialien = p.Materialien.Select(m =>
                    {
                        var f = lager.Finde(m.FilamentId);
                        string name = f == null ? Sprache.T("Filament gelöscht") : f.Name;
                        return new MaterialAnzeige
                        {
                            Pinsel = f == null ? Brushes.Transparent : Ui.FarbPinsel(f.Farbe),
                            Bauteil = m.Bauteil, Filament = name, Gramm = Text.Gewicht(m.Gramm),
                            Kurzinfo = (string.IsNullOrEmpty(m.Bauteil) ? "" : m.Bauteil + "\n") + name + (f == null ? "" : ", " + Farben.Name(f.Farbe))
                        };
                    }).ToList()
                };
            }).ToList();
            Ui.Teil<FrameworkElement>(w, "ProduktLeer").Visibility = lager.Daten.Produkte.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void ProduktKlick(object sender, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var k = b == null ? null : b.DataContext as ProduktKarte;
            if (k == null) return;
            switch (b.Tag as string)
            {
                case "bearbeiten":
                    ProduktBearbeiten(k.P);
                    break;
                case "drucken":
                    var d = new DruckDialog(this, lager, k.P);
                    if (!MitAbdunklung(d.Zeigen)) return;
                    string vorgang = lager.DruckBuchen(k.P, d.Stueck, DateTime.Now);
                    if (vorgang == null) return;
                    Speichern();
                    ZeigeAlles();
                    Melde(Sprache.T("{0} × {1} gebucht", d.Stueck, k.P.Name), vorgang);
                    PruefeWarnungen(null);
                    break;
                case "loeschen":
                    if (!Frage("Produkt löschen?", Sprache.T("\"{0}\" wird mit Bild und Materialliste gelöscht. Bereits gebuchter Verbrauch bleibt in der Statistik.", k.P.Name), "Löschen", true)) return;
                    lager.Daten.Produkte.Remove(k.P);
                    Speichern();
                    LoescheBild(k.P.Bild);
                    ZeigeAlles();
                    break;
            }
        }

        void ProduktBearbeiten(Produkt p)
        {
            var d = new ProduktDialog(this, lager, p, p == null ? null : Bild(p));
            if (!MitAbdunklung(d.Zeigen)) return;
            bool neu = p == null;
            if (neu) p = new Produkt();
            p.Name = d.ProduktName;
            p.Materialien = d.Materialien;
            string altesBild = p.Bild;
            if (d.BildEntfernt) p.Bild = null;
            if (d.NeuesBild != null)
            {
                string datei = Guid.NewGuid().ToString("N") + ".png";
                try
                {
                    Ui.SpeichereBild(d.NeuesBild, System.IO.Path.Combine(speicher.Bilder, datei));
                    p.Bild = datei;
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    MitAbdunklung(() => { Dialog.Hinweis(this, "Bild nicht gespeichert", Sprache.T("Das Produkt wird ohne neues Bild gespeichert: {0}", ex.Message)); return true; });
                }
            }
            if (neu) lager.Daten.Produkte.Add(p);
            Speichern();
            if (altesBild != p.Bild) LoescheBild(altesBild);
            ZeigeAlles();
            Melde(Sprache.T("{0} gespeichert", p.Name), null);
        }

        void LoescheBild(string datei)
        {
            if (string.IsNullOrEmpty(datei)) return;
            bilder.Remove(datei);
            try { File.Delete(System.IO.Path.Combine(speicher.Bilder, System.IO.Path.GetFileName(datei))); }
            catch (IOException) { }                 // eine übrig gebliebene Bilddatei stört nicht
            catch (UnauthorizedAccessException) { }
        }

        // ---------- Reiter Hinweise ----------

        class HinweisZeile
        {
            public string Name, Material, Farbe, Titel, Zahlen, Ende;
            /// <summary>Nur bei offenen Hinweisen gesetzt.</summary>
            public Ampel Stufe;
            public DateTime Seit;
            public DateTime? Bis;
        }

        static HinweisZeile AlsZeile(SollHinweis h, HashSet<string> gedeckt)
        {
            bool offen = h.Bis == null, gruen = offen && gedeckt.Contains(h.FilamentId);
            return new HinweisZeile
            {
                Name = h.Name, Material = h.Material, Farbe = h.Farbe, Seit = h.Seit, Bis = h.Bis,
                Stufe = !offen ? Ampel.Keine : gruen ? Ampel.Gruen : Ampel.Rot,
                Titel = gruen ? Sprache.T("Gedeckt") : offen ? Text.Anzahl(h.Fehlend, "{0} Spule fehlt", "{0} Spulen fehlen") : Text.Anzahl(h.Fehlend, "{0} Spule fehlte", "{0} Spulen fehlten"),
                Zahlen = Sprache.T("Ist {0} · Soll {1}", h.Ist, h.Soll),
                Ende = Sprache.T(h.Ende == HinweisEnde.FilamentGeloescht ? "Filament gelöscht" : h.Ende == HinweisEnde.SollGesenkt ? "Soll gesenkt" : "Wieder aufgefüllt")
            };
        }

        static HinweisZeile AlsZeile(LeerlaufHinweis h)
        {
            return new HinweisZeile
            {
                Name = h.Name, Material = h.Material, Farbe = h.Farbe, Seit = h.Seit, Bis = h.Bis,
                Stufe = h.Bis == null ? Ampel.Gelb : Ampel.Keine,
                Titel = Text.Reicht(h.Tage, h.RestG, h.Bis != null),
                Zahlen = Text.Verbrauch(h.RestG, h.ProTagG),
                Ende = Sprache.T(h.Ende == LeerlaufEnde.FilamentGeloescht ? "Filament gelöscht" : h.Ende == LeerlaufEnde.Aufgebraucht ? "Aufgebraucht"
                    : h.Ende == LeerlaufEnde.Aufgefuellt ? "Wieder aufgefüllt" : "Reicht wieder länger")
            };
        }

        void ZeigeHinweise()
        {
            const int hoechstens = 100;
            var gedeckt = new HashSet<string>(Warnungen().Where(x => x.Stufe == Ampel.Gruen).Select(x => x.F.Id));
            var alle = lager.Daten.Hinweise.Select(h => AlsZeile(h, gedeckt)).Concat(lager.Daten.Leerlauf.Select(AlsZeile)).ToList();
            var offen = alle.Where(h => h.Bis == null).OrderByDescending(h => h.Stufe).ThenByDescending(h => h.Seit).ThenBy(h => h.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            var alt = alle.Where(h => h.Bis != null).OrderByDescending(h => h.Bis).ToList();
            int soll = lager.Daten.Hinweise.Count(h => h.Bis == null), leer = offen.Count - soll;
            string sollText = Text.Anzahl(soll, "{0} Filament unter Soll", "{0} Filamente unter Soll"), leerText = Text.Anzahl(leer, "{0} Filament bald leer", "{0} Filamente bald leer");
            Ui.Teil<TextBlock>(w, "OffenInfo").Text = offen.Count == 0 ? Sprache.T("Alles in Ordnung") : leer == 0 ? sollText : soll == 0 ? leerText : sollText + " · " + leerText;
            Ui.Teil<TextBlock>(w, "AltInfo").Text = alt.Count > hoechstens ? Sprache.T("Die neuesten {0} von {1}", hoechstens, alt.Count) : Sprache.T("Hinweise, die sich erledigt haben");
            FuelleHinweise(Ui.Teil<StackPanel>(w, "OffenListe"), offen, "Zurzeit fehlt nichts. Fällt ein Filament unter Soll oder ist es bald leer, steht es hier.");
            FuelleHinweise(Ui.Teil<StackPanel>(w, "AltListe"), alt.Take(hoechstens), "Noch keine abgelaufenen Hinweise. Sobald sich ein Hinweis erledigt hat, wandert er hierher.");
        }

        static void FuelleHinweise(StackPanel feld, IEnumerable<HinweisZeile> liste, string leer)
        {
            feld.Children.Clear();
            foreach (var h in liste)
            {
                bool offen = h.Bis == null;
                var zeile = new DockPanel { Height = 58 };
                var punkt = Ui.Punkt(h.Farbe, 26);
                punkt.Margin = new Thickness(0, 0, 12, 0);
                zeile.Children.Add(punkt);
                zeile.Children.Add(Doppelzeile(offen ? Sprache.T("Offen") : h.Ende,
                    offen ? Sprache.T("seit {0}", Text.Zeitpunkt(h.Seit)) : Sprache.T("{0} bis {1}", Text.Zeitpunkt(h.Seit), Text.Zeitpunkt(h.Bis.Value)), 270));
                zeile.Children.Add(Doppelzeile(h.Titel, h.Zahlen, 200));
                if (offen)
                {
                    var ampel = Ui.AmpelPunkt(h.Stufe);
                    ampel.Margin = new Thickness(0, 0, 10, 17); // auf Höhe der oberen Textzeile
                    DockPanel.SetDock(ampel, Dock.Right);
                    zeile.Children.Add(ampel);
                }
                zeile.Children.Add(Doppelzeile(h.Name, h.Material + " · " + Farben.Name(h.Farbe), 0));
                feld.Children.Add(new Border { BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(0, 1, 0, 0), Child = zeile });
            }
            if (feld.Children.Count == 0) feld.Children.Add(Ui.Block(leer, "Leise"));
        }
        /// <summary>Zwei Textzeilen untereinander; mit Breite als feste Spalte rechts, sonst füllt sie den Rest.</summary>
        static StackPanel Doppelzeile(string oben, string unten, double breite)
        {
            var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            if (breite > 0) { s.Width = breite; DockPanel.SetDock(s, Dock.Right); }
            s.Children.Add(new TextBlock { Text = oben, FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            s.Children.Add(new TextBlock { Text = unten, FontSize = 12.5, Foreground = Ui.Pinsel("SchriftLeise"), TextTrimming = TextTrimming.CharacterEllipsis });
            return s;
        }

        // ---------- Reiter Statistik ----------

        void ZeigeStatistik()
        {
            var heute = DateTime.Now;
            var alle = lager.Daten.Buchungen;
            string material = statMaterial.SelectedIndex > 0 ? (string)statMaterial.SelectedItem : null;

            var kacheln = Ui.Teil<UniformGrid>(w, "Kacheln");
            kacheln.Children.Clear();
            string[] titel = { "Diese Woche", "Dieser Monat", "Dieses Jahr" }, davor = { "Vorwoche", "Vormonat", "Vorjahr" };
            for (int i = 0; i < 3; i++)
            {
                var z = (Zeitraum)i;
                var jetzt = Statistik.Hole(z, heute);
                var vorher = Statistik.Hole(z, Statistik.Weiter(z, jetzt.Start, -1));
                var s = new StackPanel();
                s.Children.Add(Ui.Block(titel[i], "Leise"));
                s.Children.Add(new TextBlock { Text = Text.Gewicht(Statistik.In(alle, jetzt, null).Sum(b => b.Gramm)), FontSize = 28, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 2) });
                s.Children.Add(Ui.Block(Sprache.T(davor[i]) + ": " + Text.Gewicht(Statistik.In(alle, vorher, null).Sum(b => b.Gramm)), "Leise"));
                kacheln.Children.Add(new ContentControl { Style = Ui.Stil("KarteStil"), Content = s, Margin = new Thickness(8, 0, 8, 0), Padding = new Thickness(20, 16, 20, 16) });
            }

            int anzahl = zeitraum == Zeitraum.Jahr ? 6 : 12;
            perioden = Statistik.Fenster(zeitraum, heute, anzahl, seite * anzahl);
            if (gewaehlt < 0 || gewaehlt >= anzahl) gewaehlt = anzahl - 1;
            var gezeigt = StatistikBuchungen();
            diagramm.Setze(perioden.Select(p => new Balken { Kurz = p.Kurz, Lang = p.Lang, Gramm = Statistik.In(gezeigt, p, material).Sum(b => b.Gramm) }).ToList(), gewaehlt);
            var a = perioden[0];
            var e = perioden[anzahl - 1];
            Ui.Teil<TextBlock>(w, "FensterText").Text = zeitraum == Zeitraum.Woche
                ? Sprache.T("{0} bis {1}", Text.Datum(a.Start), Text.Datum(e.Ende.AddDays(-1))) : Sprache.T("{0} bis {1}", a.Lang, e.Lang);
            Ui.Teil<Button>(w, "FensterVor").IsEnabled = seite > 0;
            Ui.Teil<Button>(w, "FensterZurueck").IsEnabled = alle.Any(b => b.Zeit < a.Start);
            ZeigeAnteile();
            ZeigeTop(heute);
            ZeigeBuchungen();
        }

        /// <summary>Balken, der <paramref name="anteil"/> (0 bis 1) der Breite füllt.</summary>
        static Grid Bahn(double anteil)
        {
            var bahn = new Grid { Height = 6 };
            bahn.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(anteil, GridUnitType.Star) });
            bahn.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - anteil, GridUnitType.Star) });
            var grund = new Border { Background = Ui.Pinsel("Schwebe"), CornerRadius = new CornerRadius(3) };
            Grid.SetColumnSpan(grund, 2);
            bahn.Children.Add(grund);
            bahn.Children.Add(new Border { Background = Ui.Pinsel("Primaer"), CornerRadius = new CornerRadius(3) });
            return bahn;
        }

        /// <summary>Gilt wie die Kacheln immer für alles, unabhängig von Zeitraum und Filtern des Diagramms.</summary>
        void ZeigeTop(DateTime jetzt)
        {
            var feld = Ui.Teil<StackPanel>(w, "TopListe");
            feld.Children.Clear();
            var top = Statistik.Top(lager.Daten.Buchungen, jetzt, 30, 5);
            if (top.Count == 0) feld.Children.Add(Ui.Block("In den letzten 30 Tagen wurde nichts verbraucht.", "Leise"));
            for (int i = 0; i < top.Count; i++)
            {
                var x = top[i];
                var zeile = new DockPanel { Height = 52 };
                zeile.Children.Add(new TextBlock { Text = (i + 1).ToString(), Width = 26, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
                var punkt = Ui.Punkt(x.Farbe, 22);
                punkt.Margin = new Thickness(0, 0, 12, 0);
                zeile.Children.Add(punkt);
                zeile.Children.Add(new StackPanel
                {
                    Width = 260, VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = x.Name, FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = x.Name },
                        new TextBlock { Text = x.Material + " · " + Farben.Name(x.Farbe), Style = Ui.Stil("Leise"), TextTrimming = TextTrimming.CharacterEllipsis }
                    }
                });
                var wert = new TextBlock { Text = Text.Gewicht(x.Gramm), Width = 90, TextAlignment = TextAlignment.Right, FontSize = 13.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(wert, Dock.Right);
                zeile.Children.Add(wert);
                var bahn = Bahn(x.Gramm / top[0].Gramm);
                bahn.Margin = new Thickness(16, 0, 0, 0);
                bahn.VerticalAlignment = VerticalAlignment.Center;
                zeile.Children.Add(bahn);
                feld.Children.Add(new Border { BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(0, 1, 0, 0), Child = zeile });
            }
        }

        void ZeigeAnteile()
        {
            if (gewaehlt < 0 || gewaehlt >= perioden.Count) return;
            var p = perioden[gewaehlt];
            string material = statMaterial.SelectedIndex > 0 ? (string)statMaterial.SelectedItem : null;
            var posten = Statistik.Aufteilen(Statistik.In(StatistikBuchungen(), p, material), Ui.Teil<RadioButton>(w, "NachFilament").IsChecked == true);
            double summe = posten.Sum(x => x.Gramm);
            Ui.Teil<TextBlock>(w, "AnteilTitel").Text = p.Lang;
            Ui.Teil<TextBlock>(w, "AnteilInfo").Text = summe > 0 ? Sprache.T("{0} verbraucht", Text.Gewicht(summe)) : Sprache.T("Kein Verbrauch in diesem Zeitraum");
            var feld = Ui.Teil<StackPanel>(w, "Anteile");
            feld.Children.Clear();
            foreach (var x in posten)
            {
                var kopf = new DockPanel();
                if (x.Farbe != null)
                {
                    var punkt = Ui.Punkt(x.Farbe, 14);
                    punkt.Margin = new Thickness(0, 0, 8, 0);
                    kopf.Children.Add(punkt);
                }
                var wert = new TextBlock { Text = Text.Gewicht(x.Gramm), FontSize = 13.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 0) };
                DockPanel.SetDock(wert, Dock.Right);
                kopf.Children.Add(wert);
                kopf.Children.Add(new TextBlock { Text = x.Name, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = x.Name });
                var bahn = Bahn(x.Gramm / posten[0].Gramm);
                bahn.Margin = new Thickness(0, 6, 0, 14);
                feld.Children.Add(kopf);
                feld.Children.Add(bahn);
            }
        }

        void ZeigeBuchungen()
        {
            var feld = Ui.Teil<StackPanel>(w, "BuchungsListe");
            feld.Children.Clear();
            var vorgaenge = lager.Daten.Buchungen.GroupBy(b => b.VorgangId).Reverse().Take(10).ToList();
            if (vorgaenge.Count == 0)
                feld.Children.Add(Ui.Block("Sobald du eine Spule als leer meldest oder einen Druck buchst, steht das hier.", "Leise"));
            foreach (var v in vorgaenge)
            {
                var b = v.First();
                string id = v.Key;
                var zeile = new DockPanel { Height = 46 };
                var datum = Ui.Block(Text.Zeitpunkt(b.Zeit), "Leise");
                datum.Width = 140;
                datum.VerticalAlignment = VerticalAlignment.Center;
                zeile.Children.Add(datum);
                var ende = new Border { Width = 130 };
                DockPanel.SetDock(ende, Dock.Right);
                if (id == lager.LetzterVorgang)
                {
                    var k = Ui.Knopf("Rückgängig", "KnopfUmriss", (s, e) => Rueckgaengig(id));
                    k.Height = 30;
                    k.HorizontalAlignment = HorizontalAlignment.Right;
                    ende.Child = k;
                }
                zeile.Children.Add(ende);
                var menge = new TextBlock { Text = Text.Gewicht(v.Sum(x => x.Gramm)), FontSize = 13.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(menge, Dock.Right);
                zeile.Children.Add(menge);
                var punkte = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) };
                foreach (var x in v)
                {
                    var punkt = Ui.Punkt(x.Farbe, 14);
                    punkt.Margin = new Thickness(0, 0, 3, 0);
                    punkte.Children.Add(punkt);
                }
                zeile.Children.Add(punkte);
                string text = b.Art == BuchungsArt.SpuleLeer ? Sprache.T(b.Gramm > 0 ? "Spule leer: {0}" : "Spule leer: {0} (schon komplett über Drucke gebucht)", b.FilamentName)
                    : Sprache.T("{0} × {1} gedruckt", b.Stueck, b.Produkt);
                zeile.Children.Add(new TextBlock { Text = text, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 10, 0) });
                feld.Children.Add(new Border { BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(0, 1, 0, 0), Child = zeile });
            }
        }
    }
}
