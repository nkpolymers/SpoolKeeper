using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Filamentbestand
{
    /// <summary>Die fünf Merkmale plus Ist und Soll; auf der Hauptseite und im Bearbeiten-Dialog verwendet.</summary>
    public class FilamentFormular : UserControl
    {
        /// <summary>Vorgabe beim Anlegen, weil die meisten Spulen 1 kg haben.</summary>
        const double StandardGewichtG = 1000;

        readonly ComboBox hersteller, material, bezeichnung, gewicht;
        readonly FarbWahl farbe;
        readonly ZahlFeld ist, soll;
        readonly TextBlock fehler;
        readonly FrameworkElement gruppenFeld;
        readonly Panel gruppen;
        readonly HashSet<string> gewaehlteGruppen = new HashSet<string>();
        readonly FrameworkElement alternativFeld;
        readonly CheckBox istAlternative;
        readonly ComboBox original;
        Datenbestand daten;

        public FilamentFormular()
        {
            Focusable = false;
            var w = (FrameworkElement)Ui.LadeXaml("FilamentFormular.xaml");
            Content = w;
            hersteller = Ui.Teil<ComboBox>(w, "Hersteller");
            material = Ui.Teil<ComboBox>(w, "Material");
            bezeichnung = Ui.Teil<ComboBox>(w, "Bezeichnung");
            gewicht = Ui.Teil<ComboBox>(w, "Gewicht");
            farbe = Ui.Teil<FarbWahl>(w, "Farbe");
            ist = Ui.Teil<ZahlFeld>(w, "Ist");
            soll = Ui.Teil<ZahlFeld>(w, "Soll");
            fehler = Ui.Teil<TextBlock>(w, "Fehler");
            gruppenFeld = Ui.Teil<FrameworkElement>(w, "GruppenFeld");
            gruppen = Ui.Teil<Panel>(w, "Gruppen");
            alternativFeld = Ui.Teil<FrameworkElement>(w, "AlternativFeld");
            istAlternative = Ui.Teil<CheckBox>(w, "IstAlternative");
            original = Ui.Teil<ComboBox>(w, "Original");
            istAlternative.Checked += (s, e) => original.Visibility = Visibility.Visible;
            istAlternative.Unchecked += (s, e) => original.Visibility = Visibility.Collapsed;
            foreach (var c in new[] { hersteller, material, bezeichnung, gewicht }) Ui.KlickOeffnet(c);
            foreach (var c in new[] { hersteller, material })
                c.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((s, e) => FuelleBezeichnungen()));
            gewicht.Text = Text.Gewicht(StandardGewichtG);
        }

        /// <param name="selbst">Das bearbeitete Filament; es kann nicht seine eigene Alternative sein.</param>
        public void Vorschlaege(Lager lager, Filament selbst = null)
        {
            var d = lager.Daten;
            daten = d;
            farbe.Lager = lager;
            Fuelle(hersteller, Katalog.Hersteller(d));
            Fuelle(material, Katalog.Materialien(d));
            Fuelle(gewicht, Katalog.Gewichte(d));
            FuelleBezeichnungen();
            gewaehlteGruppen.IntersectWith(d.Gruppen.Select(g => g.Id));
            ZeigeGruppen();
            string vorher = GewaehltesOriginal;
            original.ItemsSource = lager.Sortiert().Where(f => f != selbst).Select(f => new FilamentZeile(f, null)).ToList();
            alternativFeld.Visibility = original.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (vorher != null) WaehleOriginal(vorher);
            else if (original.Items.Count == 0) istAlternative.IsChecked = false;
        }

        string GewaehltesOriginal
        {
            get
            {
                var z = original.SelectedItem as FilamentZeile;
                return istAlternative.IsChecked == true && z != null ? z.Id : null;
            }
        }

        /// <summary>Setzt Haken und Auswahl; null oder ein gelöschtes Filament nimmt den Haken weg.</summary>
        void WaehleOriginal(string id)
        {
            original.SelectedItem = original.Items.Cast<FilamentZeile>().FirstOrDefault(z => z.Id == id);
            istAlternative.IsChecked = original.SelectedItem != null;
        }

        /// <summary>Ids der angekreuzten Gruppen.</summary>
        public IEnumerable<string> GewaehlteGruppen { get { return gewaehlteGruppen; } }

        public void WaehleGruppen(IEnumerable<string> ids)
        {
            gewaehlteGruppen.Clear();
            gewaehlteGruppen.UnionWith(ids);
            ZeigeGruppen();
        }

        void ZeigeGruppen()
        {
            gruppen.Children.Clear();
            foreach (var g in daten.Gruppen.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                string id = g.Id;
                var chip = new ToggleButton
                {
                    Style = Ui.Stil("Chip"), IsChecked = gewaehlteGruppen.Contains(id), Margin = new Thickness(0, 0, 6, 6), MaxWidth = 280, ToolTip = g.Name,
                    Content = new TextBlock { Text = g.Name, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis }
                };
                System.Windows.Automation.AutomationProperties.SetName(chip, g.Name);
                chip.Checked += (s, e) => gewaehlteGruppen.Add(id);
                chip.Unchecked += (s, e) => gewaehlteGruppen.Remove(id);
                gruppen.Children.Add(chip);
            }
            gruppenFeld.Visibility = daten.Gruppen.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        void FuelleBezeichnungen()
        {
            if (daten != null) Fuelle(bezeichnung, Katalog.BezeichnungenFuer(daten, hersteller.Text, material.Text));
        }

        static void Fuelle(ComboBox c, List<string> neu)
        {
            var alt = c.ItemsSource as List<string>;
            if (alt != null && alt.SequenceEqual(neu)) return;
            string text = c.Text;
            c.ItemsSource = neu;
            c.Text = text;
        }

        public void Zeige(Filament f)
        {
            hersteller.Text = f.Hersteller;
            material.Text = f.Material;
            bezeichnung.Text = f.Bezeichnung;
            gewicht.Text = Text.Gewicht(f.SpulengewichtG);
            farbe.Farbe = f.Farbe;
            ist.Wert = f.Ist;
            soll.Wert = f.Soll;
            WaehleOriginal(f.AlternativeFuerId);
        }

        /// <summary>Behält Hersteller, Material und Gruppen, damit sich mehrere Farben schnell nacheinander anlegen lassen.</summary>
        public void NachHinzufuegen(Filament f)
        {
            Zeige(f);
            farbe.Farbe = null;
            ist.Wert = 1;
            soll.Wert = 1;
            WaehleOriginal(null);
        }

        public void Leeren()
        {
            foreach (var c in new[] { hersteller, material, bezeichnung }) c.Text = "";
            gewicht.Text = Text.Gewicht(StandardGewichtG);
            farbe.Farbe = null;
            ist.Wert = 1;
            soll.Wert = 1;
            fehler.Text = "";
            WaehleOriginal(null);
            WaehleGruppen(new string[0]);
        }

        /// <summary>Liest die Eingaben in ein neues Filament oder zeigt den Fehler an und gibt null zurück.</summary>
        public Filament Lies()
        {
            ist.Uebernehmen();
            soll.Uebernehmen();
            var f = new Filament
            {
                Hersteller = Ui.Eintrag(hersteller), Material = Ui.Eintrag(material), Bezeichnung = Ui.Eintrag(bezeichnung),
                Farbe = farbe.Farbe, Ist = ist.Wert, Soll = soll.Wert, AlternativeFuerId = GewaehltesOriginal
            };
            double g;
            string meldung = "";
            if (f.Hersteller == "") meldung = "Bitte einen Hersteller wählen oder eintippen.";
            else if (f.Material == "") meldung = "Bitte einen Materialtyp wählen oder eintippen.";
            else if (f.Bezeichnung == "") meldung = "Bitte eine Herstellerbezeichnung wählen oder eintippen.";
            else if (!Text.LiesGewicht(gewicht.Text, out g) || g < 10 || g > 50000) meldung = "Bitte ein Spulengewicht zwischen 10 g und 50 kg angeben, z. B. \"750 g\" oder \"1 kg\".";
            else if (f.Farbe == null) meldung = "Bitte eine Farbe wählen.";
            else if (istAlternative.IsChecked == true && f.AlternativeFuerId == null) meldung = "Bitte das Filament wählen, für das dieses eine Alternative ist.";
            else f.SpulengewichtG = g;
            ZeigeFehler(meldung);
            return meldung == "" ? f : null;
        }

        public void ZeigeFehler(string text) { fehler.Text = Sprache.T(text); }

        /// <summary>Was nicht gebunden ist, holt das Formular hier nach; die Vorschläge kommen über <see cref="Vorschlaege"/>.</summary>
        public void SpracheGeaendert()
        {
            farbe.Farbe = farbe.Farbe;
            fehler.Text = "";
        }
    }

    public class FilamentDialog : Dialog
    {
        public Filament Ergebnis { get; private set; }
        public List<string> Gruppen { get; private set; }

        public FilamentDialog(Window besitzer, Lager lager, Filament f)
            : base(besitzer, "Filament bearbeiten", "Änderungen gelten auch für Produkte, die dieses Filament verwenden.", 400)
        {
            var form = new FilamentFormular();
            form.Vorschlaege(lager, f);
            form.Zeige(f);
            form.WaehleGruppen(lager.GruppenVon(f).Select(g => g.Id));
            Inhalt.Children.Add(form);
            FuegeKnopf("Abbrechen", "KnopfUmriss", Close);
            FuegeKnopf("Speichern", "Knopf", () =>
            {
                var neu = form.Lies();
                if (neu == null) return;
                neu.Id = f.Id;
                if (lager.FindeGleiches(neu) != null) { form.ZeigeFehler("Genau dieses Filament gibt es im Bestand schon."); return; }
                Ergebnis = neu;
                Gruppen = form.GewaehlteGruppen.ToList();
                DialogResult = true;
            }).IsDefault = true;
            SizeChanged += (s, e) => Platz.HalteImBild(this);
        }
    }

    /// <summary>Automatische Warnung, wenn Soll-Mengen unterschritten sind oder ein Filament bald leer ist.</summary>
    public class WarnDialog : Dialog
    {
        /// <summary>Kurztext wie "2 unter Soll"; bei gemischten Hinweisen nur die Anzahl.</summary>
        public static string Kurz(List<Warnung> liste)
        {
            int leer = liste.Count(x => x.Leerlauf != null);
            return Sprache.T(liste.Count > 0 && liste.All(x => x.Stufe == Ampel.Gruen) ? "{0} gedeckt" : leer == 0 ? "{0} unter Soll" : leer == liste.Count ? "{0} bald leer" : "{0} Hinweise", liste.Count);
        }

        static string Erklaerung(List<Warnung> liste, int warnTage)
        {
            int leer = liste.Count(x => x.Leerlauf != null);
            if (liste.All(x => x.Stufe == Ampel.Gruen)) return Sprache.T("Es ist weniger da als gewünscht, aber zusammen mit den Alternativen reicht es.");
            if (leer == 0) return Text.Anzahl(liste.Count, "Von diesem Filament ist weniger da als gewünscht.", "Von diesen {0} Filamenten ist weniger da als gewünscht.");
            if (leer == liste.Count) return Sprache.T(leer == 1 ? "Beim aktuellen Verbrauch reicht dieses Filament weniger als {0}." : "Beim aktuellen Verbrauch reichen diese Filamente weniger als {0}.",
                Text.Anzahl(warnTage, "{0} Tag", "{0} Tage"));
            return Text.Anzahl(warnTage, "Unter Soll oder beim aktuellen Verbrauch in weniger als 1 Tag leer.", "Unter Soll oder beim aktuellen Verbrauch in weniger als {0} Tagen leer.");
        }

        public WarnDialog(Window besitzer, List<Warnung> liste, int warnTage)
            : base(besitzer, liste.All(x => x.Stufe == Ampel.Gruen) ? "Mit Alternativen gedeckt" : liste.All(x => x.Leerlauf == null) ? "Sollmenge unterschritten" : liste.All(x => x.Leerlauf != null) ? "Bald leer" : "Filament wird knapp",
                Erklaerung(liste, warnTage), 460)
        {
            Fuelle(Inhalt, liste);
            var ok = FuegeKnopf("Verstanden", "Knopf", Close);
            ok.IsDefault = true;
            Loaded += (s, e) => ok.Focus();
        }

        public static void Fuelle(StackPanel ziel, List<Warnung> liste)
        {
            for (int i = 0; i < liste.Count; i++)
            {
                var f = liste[i].F;
                var p = liste[i].Leerlauf;
                var zeile = new DockPanel { Margin = new Thickness(0, 10, 0, 10) };
                var punkt = Ui.Punkt(f.Farbe, 26);
                punkt.Margin = new Thickness(0, 0, 12, 0);
                zeile.Children.Add(punkt);
                var menge = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
                DockPanel.SetDock(menge, Dock.Right);
                string stand = p != null ? Text.Reicht(p.GanzeTage, p.RestG, false) : liste[i].Stufe == Ampel.Gruen ? Sprache.T("Gedeckt") : Text.Anzahl(f.Fehlend, "{0} Spule fehlt", "{0} Spulen fehlen");
                menge.Children.Add(new StackPanel
                {
                    Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { Ui.AmpelPunkt(liste[i].Stufe), new TextBlock { Text = stand, FontSize = 13.5, FontWeight = FontWeights.SemiBold } }
                });
                menge.Children.Add(new TextBlock { Text = p != null ? Text.Verbrauch(p.RestG, p.ProTagG) : Sprache.T("Ist {0} · Soll {1}", f.Ist, f.Soll), Style = Ui.Stil("Leise"), TextAlignment = TextAlignment.Right });
                zeile.Children.Add(menge);
                var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                name.Children.Add(new TextBlock { Text = f.Name, FontSize = 14, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                name.Children.Add(new TextBlock { Text = f.Material + " · " + Farben.Name(f.Farbe) + " · " + Text.Gewicht(f.SpulengewichtG), Style = Ui.Stil("Leise") });
                zeile.Children.Add(name);
                var block = new StackPanel { Children = { zeile } };
                foreach (var a in liste[i].Alternativen)
                    block.Children.Add(new TextBlock
                    {
                        Text = Sprache.T("Alternative im Bestand: {0}, {1}", Text.MitFarbe(a), Text.Spulen(a.Ist)),
                        FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(38, -4, 0, 10)
                    });
                ziel.Children.Add(new Border { BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(0, 1, 0, i == liste.Count - 1 ? 1 : 0), Child = block });
            }
        }
    }

    public class EinstellungsDialog : Dialog
    {
        /// <param name="zuruecksetzen">Fragt nach und löscht; true, wenn wirklich gelöscht wurde.</param>
        public EinstellungsDialog(Window besitzer, Einstellungen werte, Autostart autostart, Action speichern, Func<Window, bool> zuruecksetzen)
            : base(besitzer, "Einstellungen", null, 440)
        {
            var deutsch = new RadioButton { Style = Ui.Stil("Umschalter"), Content = "Deutsch", IsChecked = !werte.Englisch };
            var englisch = new RadioButton { Style = Ui.Stil("Umschalter"), Content = "English", IsChecked = werte.Englisch };
            deutsch.Checked += (s, e) => { werte.Englisch = false; speichern(); };
            englisch.Checked += (s, e) => { werte.Englisch = true; speichern(); };
            Zeile("Sprache", "Gilt sofort im ganzen Programm.", new Border
            {
                Style = Ui.Stil("UmschalterRahmen"), VerticalAlignment = VerticalAlignment.Center,
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { deutsch, englisch } }
            });
            Zeile("Dark Mode", "Dunkle Farben im ganzen Programm.", werte.Dunkel, an => { werte.Dunkel = an; speichern(); });
            Zeile("Im Small Mode starten", "Beim Programmstart erscheint nur die kleine Leiste statt des großen Fensters.", werte.KleinStarten, an => { werte.KleinStarten = an; speichern(); });
            Zeile("Small Mode im Vordergrund", "Die kleine Leiste liegt immer über anderen Programmen.", !werte.KleinVerdeckbar, an => { werte.KleinVerdeckbar = !an; speichern(); });
            Zeile("Mit Windows starten", "SpoolKeeper öffnet sich, sobald du dich am PC anmeldest.", autostart.An, an =>
            {
                try { autostart.An = an; }
                catch (Exception ex)
                {
                    if (!Autostart.Verweigert(ex)) throw;
                    Hinweis(this, "Autostart nicht geändert", Sprache.T("Windows hat die Änderung nicht zugelassen: {0}", ex.Message));
                }
            });
            var warnTage = Tage("Warnen, wenn bald leer", "Wenn ein Filament beim aktuellen Verbrauch weniger als so viele Tage reicht. 0 schaltet die Warnung aus.", 0, werte.WarnTage);
            var tempoTage = Tage("Verbrauch berechnen aus", "So viele zurückliegende Tage bestimmen das Verbrauchstempo.", Lager.MinTempoTage, werte.TempoTage);
            Closing += (s, e) =>
            {
                // Erst zum Schluss, damit Zwischenschritte beim Klicken keine Hinweise auslösen; der Aufrufer speichert.
                warnTage.Uebernehmen();
                tempoTage.Uebernehmen();
                werte.WarnTage = warnTage.Wert;
                werte.TempoTage = tempoTage.Wert;
            };
            var einfuehrung = Ui.Knopf("Ansehen", "KnopfUmriss", (s, e) => new Einfuehrung(this, null).Zeigen());
            einfuehrung.VerticalAlignment = VerticalAlignment.Center;
            Zeile("Einführung", "Erklärt noch einmal kurz die wichtigsten Funktionen.", einfuehrung);
            var ueber = Ui.Knopf("Ansehen", "KnopfUmriss", (s, e) => new UeberDialog(this).Zeigen());
            ueber.VerticalAlignment = VerticalAlignment.Center;
            Ui.Nenne(ueber, "Über SpoolKeeper");
            Zeile("Über SpoolKeeper", "Version, Kontakt und Quellcode auf GitHub.", ueber);
            var weg = Ui.Knopf("Zurücksetzen", "KnopfRot", (s, e) => { if (zuruecksetzen(this)) Close(); });
            weg.VerticalAlignment = VerticalAlignment.Center;
            Zeile("Alle Daten löschen", "Leert Bestand, Gruppen, eigene Farben, Produkte, Statistik und Hinweise.", weg);
            FuegeKnopf("Fertig", "Knopf", Close).IsDefault = true;
        }

        ZahlFeld Tage(string titel, string text, int minimum, int wert)
        {
            var feld = new ZahlFeld { Minimum = minimum, Maximum = Einstellungen.MaxTage, Wert = wert, Width = 112, Height = 34, VerticalAlignment = VerticalAlignment.Center };
            Ui.Nenne(feld, titel);
            var einheit = Ui.Block("Tage", "Leise");
            einheit.VerticalAlignment = VerticalAlignment.Center;
            einheit.Margin = new Thickness(8, 0, 0, 0);
            Zeile(titel, text, new StackPanel { Orientation = Orientation.Horizontal, Children = { feld, einheit } });
            return feld;
        }

        void Zeile(string titel, string text, bool wert, Action<bool> setze)
        {
            var schalter = new CheckBox { Style = Ui.Stil("Schalter"), IsChecked = wert, VerticalAlignment = VerticalAlignment.Center };
            Ui.Nenne(schalter, titel);
            schalter.Checked += (s, e) => setze(true);
            schalter.Unchecked += (s, e) => setze(false);
            Zeile(titel, text, schalter);
        }

        void Zeile(string titel, string text, UIElement rechts)
        {
            var texte = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            var kopf = new TextBlock { FontSize = 14, FontWeight = FontWeights.SemiBold };
            Ui.Uebersetze(kopf, TextBlock.TextProperty, titel);
            texte.Children.Add(kopf);
            texte.Children.Add(Ui.Block(text, "Leise"));
            DockPanel.SetDock(rechts, Dock.Right);
            Inhalt.Children.Add(new DockPanel { Margin = new Thickness(0, Inhalt.Children.Count == 0 ? 0 : 18, 0, 0), Children = { rechts, texte } });
        }
    }

    public class DruckDialog : Dialog
    {
        public int Stueck { get; private set; }

        public DruckDialog(Window besitzer, Lager lager, Produkt p)
            : base(besitzer, "Druck buchen", Sprache.T("Der Verbrauch für \"{0}\" geht in die Statistik. Die Spulenzahl ändert sich erst, wenn du eine Spule als leer meldest.", p.Name), 440)
        {
            var zeile = new DockPanel();
            var feld = new ZahlFeld { Minimum = 1, Wert = 1, Width = 120, Height = 34 };
            Ui.Nenne(feld, "Stückzahl");
            DockPanel.SetDock(feld, Dock.Right);
            zeile.Children.Add(feld);
            var titel = Ui.Block("Wie oft gedruckt?", "Feldname");
            titel.Margin = new Thickness(0);
            titel.VerticalAlignment = VerticalAlignment.Center;
            zeile.Children.Add(titel);
            Inhalt.Children.Add(zeile);

            var liste = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            Inhalt.Children.Add(liste);
            Action zeige = () =>
            {
                liste.Children.Clear();
                foreach (var g in p.Materialien.Where(m => m.Gramm > 0).GroupBy(m => m.FilamentId))
                {
                    var f = lager.Finde(g.Key);
                    double menge = g.Sum(m => m.Gramm) * feld.Wert;
                    var z = new DockPanel { Margin = new Thickness(0, 5, 0, 5) };
                    var punkt = Ui.Punkt(f == null ? null : f.Farbe, 16);
                    punkt.Margin = new Thickness(0, 0, 9, 0);
                    z.Children.Add(punkt);
                    var rechts = Ui.Block(Text.Gewicht(menge), null);
                    rechts.FontSize = 13.5;
                    rechts.FontWeight = FontWeights.SemiBold;
                    DockPanel.SetDock(rechts, Dock.Right);
                    z.Children.Add(rechts);
                    string text = f == null ? Sprache.T("Kein Filament zugeordnet, wird nicht gebucht")
                        : menge > f.VerfuegbarG + 0.05 ? Sprache.T("{0} (nur noch etwa {1} da)", f.Name, Text.Gewicht(f.VerfuegbarG)) : f.Name;
                    z.Children.Add(new TextBlock { Text = text, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 10, 0), ToolTip = text });
                    liste.Children.Add(z);
                }
            };
            System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ZahlFeld.WertProperty, typeof(ZahlFeld)).AddValueChanged(feld, (s, e) => zeige());
            zeige();

            FuegeKnopf("Abbrechen", "KnopfUmriss", Close);
            FuegeKnopf("Verbrauch buchen", "Knopf", () => { feld.Uebernehmen(); Stueck = feld.Wert; DialogResult = true; }).IsDefault = true;
        }
    }

    public class ProduktDialog : Dialog
    {
        class Zeile
        {
            public Grid Element;
            public ComboBox Filament, Bauteil;
            public TextBox Gramm;
        }

        readonly Lager lager;
        readonly TextBox name;
        readonly StackPanel zeilenFeld = new StackPanel();
        readonly List<Zeile> zeilen = new List<Zeile>();
        readonly List<FilamentZeile> filamente;
        readonly Button mehr, bildWeg;
        readonly TextBlock anzahl, fehler;
        readonly Border vorschau;
        readonly StackPanel ohneBild;

        public string ProduktName { get; private set; }
        public List<ProduktMaterial> Materialien { get; private set; }
        /// <summary>Neu gewähltes Bild; null, wenn unverändert oder entfernt.</summary>
        public BitmapSource NeuesBild { get; private set; }
        public bool BildEntfernt { get; private set; }

        public ProduktDialog(Window besitzer, Lager lager, Produkt p, BitmapSource bild)
            : base(besitzer, p == null ? "Neues Produkt" : "Produkt bearbeiten", "Ordne dem Modell bis zu zwölf Filamente zu, jeweils mit Bauteil und Gramm.", 700)
        {
            this.lager = lager;
            filamente = lager.Sortiert().Select(f => new FilamentZeile(f, null)).ToList();

            // Kopf: Bild links, Name rechts
            var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
            ohneBild = new StackPanel { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            ohneBild.Children.Add(new Symbol { Art = "bild", Width = 24, Height = 24, Foreground = Ui.Pinsel("SchriftLeise") });
            var hin = Ui.Block("Hierher ziehen", "Spalte");
            hin.Margin = new Thickness(0, 6, 0, 0);
            hin.HorizontalAlignment = HorizontalAlignment.Center;
            ohneBild.Children.Add(hin);
            vorschau = new Border { CornerRadius = new CornerRadius(15) };
            var rahmen = new Border
            {
                Width = 148, Height = 110, CornerRadius = new CornerRadius(16), Background = Ui.Pinsel("Gedaempft"), BorderBrush = Ui.Pinsel("Rand"),
                BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 18, 0), AllowDrop = true,
                Child = new Grid { Children = { ohneBild, vorschau } }
            };
            rahmen.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
            rahmen.Drop += (s, e) =>
            {
                var d = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (d != null && d.Length > 0) NimmBild(d[0]);
            };
            kopf.Children.Add(rahmen);

            var rechts = new StackPanel();
            rechts.Children.Add(Ui.Block("Name des Modells", "Feldname"));
            name = new TextBox { MaxLength = 80, Text = p == null ? "" : p.Name };
            Ui.SetPlatzhalter(name, "z. B. Tischlampe Mond");
            Ui.Nenne(name, "Name des Modells");
            rechts.Children.Add(name);
            var bildKnoepfe = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            bildKnoepfe.Children.Add(Ui.Knopf("Bild auswählen", "KnopfUmriss", (s, e) => WaehleBild()));
            bildWeg = Ui.Knopf("Bild entfernen", "KnopfUmriss", (s, e) => { NeuesBild = null; BildEntfernt = true; ZeigeBild(null); });
            bildWeg.Margin = new Thickness(8, 0, 0, 0);
            bildKnoepfe.Children.Add(bildWeg);
            rechts.Children.Add(bildKnoepfe);
            kopf.Children.Add(rechts);
            Inhalt.Children.Add(kopf);

            // Materialien
            var spalten = Spalten();
            spalten.Margin = new Thickness(0, 0, 0, 2);
            string[] titel = { "Filament", "Bauteil", "Menge" };
            for (int i = 0; i < 3; i++)
            {
                var t = Ui.Block(titel[i], "Feldname");
                Grid.SetColumn(t, i * 2);
                spalten.Children.Add(t);
            }
            Inhalt.Children.Add(spalten);
            Inhalt.Children.Add(zeilenFeld);
            var fuss = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            mehr = Ui.Knopf("Material hinzufügen", "KnopfUmriss", (s, e) => { NeueZeile(null).Filament.Focus(); });
            fuss.Children.Add(mehr);
            anzahl = Ui.Block("", "Leise");
            anzahl.VerticalAlignment = VerticalAlignment.Center;
            anzahl.Margin = new Thickness(12, 0, 0, 0);
            fuss.Children.Add(anzahl);
            Inhalt.Children.Add(fuss);
            fehler = Ui.Block("", "FehlerText");
            fehler.Margin = new Thickness(0, 12, 0, 0);
            Inhalt.Children.Add(fehler);

            if (p != null) foreach (var m in p.Materialien) NeueZeile(m);
            if (zeilen.Count == 0) NeueZeile(null);
            ZeigeBild(bild);

            FuegeKnopf("Abbrechen", "KnopfUmriss", Close);
            FuegeKnopf("Speichern", "Knopf", Speichern).IsDefault = true;
            Loaded += (s, e) => { if (p == null) name.Focus(); };
            // Mit jeder Zeile wächst der Dialog nach unten; bei vielen lägen die Knöpfe sonst unter dem Bildschirmrand.
            SizeChanged += (s, e) => Platz.HalteImBild(this);
        }

        static Grid Spalten()
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            foreach (var b in new[] { new GridLength(1, GridUnitType.Star), new GridLength(8), new GridLength(180), new GridLength(8), new GridLength(100), new GridLength(4), new GridLength(32) })
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = b });
            return g;
        }

        Zeile NeueZeile(ProduktMaterial m)
        {
            var z = new Zeile { Element = Spalten() };
            z.Filament = new ComboBox
            {
                ItemsSource = filamente, ItemTemplate = (DataTemplate)Application.Current.Resources["FilamentVorlage"],
                SelectedItem = m == null ? null : filamente.FirstOrDefault(f => f.Id == m.FilamentId)
            };
            Ui.SetPlatzhalter(z.Filament, m != null && m.FilamentId == null ? "Gelöscht, bitte neu wählen" : filamente.Count == 0 ? "Erst Filament anlegen" : "Filament wählen");
            Ui.Nenne(z.Filament, "Filament");
            z.Bauteil = new ComboBox { ItemsSource = Katalog.Bauteile(lager.Daten) };
            Ui.KlickOeffnet(z.Bauteil);
            z.Bauteil.Text = m == null ? "" : m.Bauteil;
            Ui.SetPlatzhalter(z.Bauteil, "z. B. Bodenplatte");
            Ui.Nenne(z.Bauteil, "Bauteil");
            z.Gramm = new TextBox { Text = m == null ? "" : Text.Zahl(m.Gramm), MaxLength = 8, Padding = new Thickness(10, 0, 26, 0) };
            Ui.Nenne(z.Gramm, "Gramm");
            var g = Ui.Block("g", "Leise");
            g.HorizontalAlignment = HorizontalAlignment.Right;
            g.VerticalAlignment = VerticalAlignment.Center;
            g.Margin = new Thickness(0, 0, 13, 0);
            g.IsHitTestVisible = false;
            var weg = Ui.SymbolKnopf("kreuz", "Material entfernen", (s, e) =>
            {
                zeilen.Remove(z);
                zeilenFeld.Children.Remove(z.Element);
                Zaehle();
            });
            Grid.SetColumn(z.Bauteil, 2);
            Grid.SetColumn(z.Gramm, 4);
            Grid.SetColumn(g, 4);
            Grid.SetColumn(weg, 6);
            foreach (UIElement e in new UIElement[] { z.Filament, z.Bauteil, z.Gramm, g, weg }) z.Element.Children.Add(e);
            zeilen.Add(z);
            zeilenFeld.Children.Add(z.Element);
            Zaehle();
            return z;
        }

        void Zaehle()
        {
            anzahl.Text = Sprache.T("{0} von {1}", zeilen.Count, Produkt.MaxMaterialien);
            mehr.IsEnabled = zeilen.Count < Produkt.MaxMaterialien;
        }

        void WaehleBild()
        {
            var d = new OpenFileDialog { Title = Sprache.T("Bild vom Modell auswählen"), Filter = Sprache.T("Bilder") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp;*.tif;*.tiff|" + Sprache.T("Alle Dateien") + "|*.*" };
            if (d.ShowDialog(this) == true) NimmBild(d.FileName);
        }

        void NimmBild(string pfad)
        {
            try
            {
                NeuesBild = Ui.Vorschaubild(pfad);
                BildEntfernt = false;
                fehler.Text = "";
                ZeigeBild(NeuesBild);
            }
            catch (Exception ex)
            {
                // WPF meldet unlesbare Bilder je nach Format mit ganz verschiedenen Ausnahmen.
                if (ex is OutOfMemoryException) throw;
                fehler.Text = Sprache.T("Das Bild \"{0}\" lässt sich nicht lesen. Am besten klappt PNG oder JPG.", Path.GetFileName(pfad));
            }
        }

        void ZeigeBild(BitmapSource bild)
        {
            vorschau.Background = bild == null ? null : new ImageBrush(bild) { Stretch = Stretch.UniformToFill };
            ohneBild.Visibility = bild == null ? Visibility.Visible : Visibility.Collapsed;
            bildWeg.Visibility = bild == null ? Visibility.Collapsed : Visibility.Visible;
        }

        void Speichern()
        {
            string n = name.Text.Trim();
            if (n == "") { fehler.Text = Sprache.T("Bitte einen Namen für das Modell eingeben."); name.Focus(); return; }
            var liste = new List<ProduktMaterial>();
            for (int i = 0; i < zeilen.Count; i++)
            {
                var z = zeilen[i];
                var f = z.Filament.SelectedItem as FilamentZeile;
                string teil = Ui.Eintrag(z.Bauteil);
                if (f == null && teil == "" && z.Gramm.Text.Trim() == "") continue;
                double g;
                if (f == null) { fehler.Text = Sprache.T("Zeile {0}: Bitte ein Filament wählen.", i + 1); z.Filament.Focus(); return; }
                if (!Text.LiesZahl(z.Gramm.Text, out g) || g <= 0) { fehler.Text = Sprache.T("Zeile {0}: Bitte die Menge in Gramm angeben, z. B. 12,5.", i + 1); z.Gramm.Focus(); return; }
                liste.Add(new ProduktMaterial { FilamentId = f.Id, Bauteil = teil, Gramm = g });
            }
            ProduktName = n;
            Materialien = liste;
            DialogResult = true;
        }
    }
}
