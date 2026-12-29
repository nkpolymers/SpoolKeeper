using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace Filamentbestand
{
    public enum LeistenKarte { Hinzufuegen, SpuleLeer, Meldungen }

    /// <summary>
    /// Fensterplätze in Bildschirmpixeln. Mit WPF-Einheiten ginge die Rechnung schief,
    /// sobald zwei Monitore verschieden skaliert sind.
    /// </summary>
    static class Platz
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Rechteck { public int Links, Oben, Rechts, Unten; }

        [StructLayout(LayoutKind.Sequential)]
        struct Monitor { public int Groesse; public Rechteck Ganz, Arbeit; public int Art; }

        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr fenster, out Rechteck r);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref Rechteck r, int art);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr monitor, ref Monitor m);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr fenster, IntPtr nach, int x, int y, int b, int h, int art);

        static IntPtr Griff(Window f) { return new WindowInteropHelper(f).Handle; }

        static Int32Rect Aus(Rechteck r) { return new Int32Rect(r.Links, r.Oben, r.Rechts - r.Links, r.Unten - r.Oben); }

        public static Int32Rect Fenster(Window f)
        {
            Rechteck r;
            GetWindowRect(Griff(f), out r);
            return Aus(r);
        }

        /// <summary>Bildschirm ohne Taskleiste; liegt die Fläche nirgends, zählt der nächste Bildschirm.</summary>
        public static Int32Rect Arbeitsbereich(Int32Rect lage)
        {
            var m = new Monitor { Groesse = Marshal.SizeOf(typeof(Monitor)) };
            var r = new Rechteck { Links = lage.X, Oben = lage.Y, Rechts = lage.X + lage.Width, Unten = lage.Y + lage.Height };
            GetMonitorInfo(MonitorFromRect(ref r, 2), ref m);
            return Aus(m.Arbeit);
        }

        public static double Skala(Window f)
        {
            return PresentationSource.FromVisual(f).CompositionTarget.TransformToDevice.M11;
        }

        public static void Setze(Window f, double x, double y)
        {
            SetWindowPos(Griff(f), IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, 0x0001 | 0x0004 | 0x0010); // Größe, Ebene und Fokus bleiben
        }

        /// <summary>Schiebt ein gewachsenes Fenster so weit nach oben, dass es unten nicht aus dem Bild ragt.</summary>
        public static void HalteImBild(Window f)
        {
            if (!f.IsVisible) return;
            var r = Fenster(f);
            var m = Arbeitsbereich(r);
            double y = Math.Max(m.Y, Math.Min(r.Y, m.Y + m.Height - f.ActualHeight * Skala(f))); // Windows kennt hier noch die alte Höhe
            if ((int)Math.Round(y) != r.Y) Setze(f, r.X, y);
        }

        /// <summary>Windows macht Fenster sonst mindestens rund 136 Pixel breit, die Leiste ist aber schmaler.</summary>
        public static void OhneMindestbreite(Window f)
        {
            f.SourceInitialized += (s, e) =>
            {
                HwndSource.FromHwnd(Griff(f)).AddHook(delegate(IntPtr h, int nachricht, IntPtr w, IntPtr l, ref bool erledigt)
                {
                    // MINMAXINFO.ptMinTrackSize; nicht als erledigt melden, damit WPF den neuen Wert übernimmt.
                    if (nachricht == 0x0024) { Marshal.WriteInt32(l, 24, 1); Marshal.WriteInt32(l, 28, 1); }
                    return IntPtr.Zero;
                });
                SetWindowPos(Griff(f), IntPtr.Zero, 0, 0, 1, 1, 0x0002 | 0x0004 | 0x0010); // fragt die Grenzen neu ab
                f.InvalidateMeasure();
            };
        }

        /// <summary>Lässt Klicks auf den durchsichtigen Schattenrand zum Fenster darunter durch.</summary>
        public static void RandDurchlaessig(Window f, double rand)
        {
            f.SourceInitialized += (s, e) => HwndSource.FromHwnd(Griff(f)).AddHook(delegate(IntPtr h, int nachricht, IntPtr w, IntPtr l, ref bool erledigt)
            {
                if (nachricht != 0x0084) return IntPtr.Zero; // WM_NCHITTEST
                int xy = unchecked((int)l.ToInt64());
                var p = f.PointFromScreen(new Point((short)(xy & 0xFFFF), (short)(xy >> 16)));
                if (p.X >= rand && p.Y >= rand && p.X < f.ActualWidth - rand && p.Y < f.ActualHeight - rand) return IntPtr.Zero;
                erledigt = true;
                return new IntPtr(-1); // HTTRANSPARENT
            });
        }
    }

    /// <summary>Der Small Mode: eine kleine Knopfleiste, die auf Wunsch immer im Vordergrund bleibt.</summary>
    public class Kleinleiste : Window
    {
        const double Rand = 10, KartenRand = 24, Abstand = 8;

        readonly Einstellungen einstellungen;
        readonly Action speichern;
        readonly Func<LeistenKarte, Dialog> baue;
        readonly Dictionary<LeistenKarte, Button> knoepfe = new Dictionary<LeistenKarte, Button>();
        readonly Grid glocke;
        readonly TextBlock anzahl;
        readonly Border abzeichen;
        readonly Benachrichtigung blase;
        Dialog karte;
        Point gedrueckt;
        bool kannZiehen, amPlatz;

        public event Action Gross, EinstellungenOeffnen;
        public event Action<string> Rueckgaengig;

        public Kleinleiste(Einstellungen einstellungen, Action speichern, Func<LeistenKarte, Dialog> baue)
        {
            this.einstellungen = einstellungen;
            this.speichern = speichern;
            this.baue = baue;

            Title = "SpoolKeeper";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = null;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false; // dafür gibt es das Symbol neben der Uhr
            SizeToContent = SizeToContent.WidthAndHeight;
            Left = Top = 0;
            UseLayoutRounding = true;
            FontFamily = (FontFamily)Application.Current.Resources["SchriftArt"];

            Platz.OhneMindestbreite(this);

            var stapel = new StackPanel { Margin = new Thickness(Rand) };
            var gross = Knopf("spule", "Großes Fenster öffnen", () => Gross());
            gross.SetValue(Border.CornerRadiusProperty, new CornerRadius(12)); // wie das Zeichen in der Kopfzeile
            gross.Margin = new Thickness(0);
            stapel.Children.Add(gross);
            stapel.Children.Add(KartenKnopf("plus", "Filament hinzufügen", LeistenKarte.Hinzufuegen));
            stapel.Children.Add(KartenKnopf("minus", "Spule leer", LeistenKarte.SpuleLeer));

            anzahl = new TextBlock { FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Ui.Pinsel("LeisteAktivSchrift"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            glocke = new Grid { Visibility = Visibility.Collapsed };
            glocke.Children.Add(KartenKnopf("glocke", "Meldungen", LeistenKarte.Meldungen));
            glocke.Children.Add(abzeichen = new Border
            {
                CornerRadius = new CornerRadius(8.5), Height = 17, MinWidth = 17, Padding = new Thickness(4, 0, 4, 0),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, -4, 0),
                IsHitTestVisible = false, Child = anzahl
            });
            stapel.Children.Add(glocke);
            Content = stapel;

            ContextMenu = BaueMenue();
            var tray = new TraySymbol(this, BaueMenue(), () => Gross());
            IsVisibleChanged += (s, e) => tray.Sichtbar = IsVisible;
            Closed += (s, e) => tray.Dispose();

            blase = new Benachrichtigung();
            UebernimmEbene();
            blase.Rueckgaengig += v => Rueckgaengig(v);
            blase.Details += () => Schalte(LeistenKarte.Meldungen);
            blase.SizeChanged += (s, e) => Folge();

            PreviewMouseLeftButtonDown += (s, e) => { gedrueckt = e.GetPosition(this); kannZiehen = true; };
            PreviewMouseMove += Ziehe;
            Loaded += (s, e) => NimmPlatz();
            SizeChanged += (s, e) => Einpassen();
            LocationChanged += (s, e) => Folge();
            SystemParameters.StaticPropertyChanged += (s, e) =>
            {
                // Taskleiste verschoben, Auflösung geändert oder Monitor abgezogen
                if (e.PropertyName == "WorkArea") Dispatcher.BeginInvoke(new Action(Einpassen), DispatcherPriority.Background);
            };
        }

        /// <summary>Legt Leiste und Benachrichtigung über alle Programme oder ordnet sie normal ein; Karten folgen der Leiste.</summary>
        public void UebernimmEbene() { Topmost = blase.Topmost = !einstellungen.KleinVerdeckbar; }

        /// <summary>Das vorderste Fenster des Small Mode, über dem eine Rückfrage liegen muss.</summary>
        public Window Vorderes { get { return karte ?? (Window)this; } }

        static Button Knopf(string art, string name, Action klick)
        {
            var b = new Button { Style = Ui.Stil("LeistenKnopf"), Content = new Symbol { Art = art, Width = 18, Height = 18 }, Margin = new Thickness(0, Abstand, 0, 0) };
            Ui.Uebersetze(b, ToolTipProperty, name);
            Ui.Nenne(b, name);
            b.Click += (s, e) => klick();
            return b;
        }

        Button KartenKnopf(string art, string name, LeistenKarte k)
        {
            return knoepfe[k] = Knopf(art, name, () => Schalte(k));
        }

        ContextMenu BaueMenue()
        {
            var menue = new ContextMenu();
            menue.Items.Add(Eintrag("Großes Fenster öffnen", () => Gross()));
            menue.Items.Add(Eintrag("Einstellungen", () => EinstellungenOeffnen()));
            menue.Items.Add(Eintrag("Beenden", Close));
            return menue;
        }

        static MenuItem Eintrag(string text, Action klick)
        {
            var m = new MenuItem();
            Ui.Uebersetze(m, HeaderedItemsControl.HeaderProperty, text);
            m.Click += (s, e) => klick();
            return m;
        }

        // ---------- Platz auf dem Bildschirm ----------

        void Ziehe(object sender, MouseEventArgs e)
        {
            if (!kannZiehen || e.LeftButton != MouseButtonState.Pressed) return;
            var weg = e.GetPosition(this) - gedrueckt;
            if (Math.Abs(weg.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(weg.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            kannZiehen = false;
            e.Handled = true;
            Mouse.Capture(null); // sonst gälte das Loslassen als Klick auf den Knopf
            DragMove();
            var hier = Platz.Fenster(this);
            bool neu = einstellungen.KleinX != hier.X || einstellungen.KleinY != hier.Y;
            einstellungen.KleinX = hier.X;
            einstellungen.KleinY = hier.Y;
            Einpassen();
            if (neu) speichern();
        }

        void NimmPlatz()
        {
            amPlatz = true;
            Einpassen();
        }

        /// <summary>
        /// Lage eines Fensters. Die Größe kommt von WPF: Windows legt die Leiste beim ersten Anzeigen kurz zu breit an
        /// und kennt bei SizeChanged noch die alte Höhe, sodass eine gewachsene Karte unten aus dem Bild ragen würde.
        /// </summary>
        static Int32Rect Lage(Window f)
        {
            var r = Platz.Fenster(f);
            double s = Platz.Skala(f);
            r.Width = (int)Math.Round(f.ActualWidth * s);
            r.Height = (int)Math.Round(f.ActualHeight * s);
            return r;
        }

        static double Begrenze(double wert, double von, double bis) { return Math.Max(von, Math.Min(bis, wert)); }

        /// <summary>
        /// Setzt die Leiste an ihren gemerkten Platz, aber immer ganz auf den Bildschirm. Ausgangspunkt ist nie die
        /// augenblickliche Lage: Beim ersten Anzeigen ist die Leiste kurz zu breit und rutschte sonst dauerhaft weg.
        /// </summary>
        void Einpassen()
        {
            if (!amPlatz || !IsVisible) return;
            var f = Lage(this);
            bool gemerkt = einstellungen.KleinX != null && einstellungen.KleinY != null;
            double x = gemerkt ? einstellungen.KleinX.Value : f.X, y = gemerkt ? einstellungen.KleinY.Value : f.Y;
            var m = Platz.Arbeitsbereich(new Int32Rect((int)x, (int)y, f.Width, f.Height));
            if (!gemerkt)
            {
                // Noch nie verschoben: rechts unten, mit Platz für die Glocke, damit beim Einblenden nichts springt.
                double s = Platz.Skala(this);
                x = m.X + m.Width - f.Width - 10 * s;
                y = m.Y + m.Height - 264 * s;
            }
            x = Math.Round(Begrenze(x, m.X, m.X + m.Width - f.Width));
            y = Math.Round(Begrenze(y, m.Y, m.Y + m.Height - f.Height));
            if (x != f.X || y != f.Y) Platz.Setze(this, x, y);
            Folge();
        }

        void Folge()
        {
            Daneben(karte, KartenRand);
            Daneben(blase, Benachrichtigung.Rand);
        }

        /// <summary>Setzt eine Karte auf die Seite der Leiste, auf der mehr Platz ist.</summary>
        void Daneben(Window f, double rand)
        {
            if (f == null || !f.IsVisible || !IsVisible || PresentationSource.FromVisual(f) == null) return;
            var l = Lage(this);
            var k = Lage(f);
            var m = Platz.Arbeitsbereich(l);
            double s = Platz.Skala(this);
            double ueberlappung = (Rand + rand - Abstand) * s; // die durchsichtigen Ränder liegen übereinander
            bool links = l.X + l.Width / 2 > m.X + m.Width / 2;
            double x = links ? l.X - k.Width + ueberlappung : l.X + l.Width - ueberlappung;
            double y = Begrenze(l.Y + (Rand - rand) * s, m.Y - rand * s / 2, m.Y + m.Height - k.Height + rand * s / 2);
            if ((int)Math.Round(x) != k.X || (int)Math.Round(y) != k.Y) Platz.Setze(f, x, y);
        }

        // ---------- Karten neben der Leiste ----------

        void Schalte(LeistenKarte art)
        {
            bool warOffen = knoepfe[art].Tag != null;
            RaeumeAuf();
            if (warOffen) return;
            var d = baue(art);
            karte = d;
            knoepfe[art].Tag = "aktiv";
            d.WindowStartupLocation = WindowStartupLocation.Manual;
            Platz.RandDurchlaessig(d, KartenRand);
            d.Loaded += (s, e) => Folge();
            d.SizeChanged += (s, e) => Folge();
            d.Closed += (s, e) => { if (karte == d) Vergiss(); };
            d.Show();
        }

        void Vergiss()
        {
            karte = null;
            foreach (var b in knoepfe.Values) b.Tag = null;
        }

        /// <summary>Schließt die offene Karte und die Benachrichtigung.</summary>
        public void RaeumeAuf()
        {
            blase.Hide();
            var d = karte;
            if (d == null) return;
            Vergiss();
            d.Close();
        }

        // ---------- Meldungen ----------

        public void ZeigeAnzahl(int n, string text, Ampel stufe)
        {
            abzeichen.Background = Ui.AmpelPinsel(stufe);
            anzahl.Foreground = Ui.Pinsel(stufe == Ampel.Rot ? "LeisteSchrift" : "LeisteAktivSchrift");
            glocke.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            anzahl.Text = n > 99 ? "99+" : n.ToString();
            knoepfe[LeistenKarte.Meldungen].ToolTip = text;
            Ui.Nenne(knoepfe[LeistenKarte.Meldungen], text);
        }

        public void Melde(string text, string vorgang)
        {
            RaeumeAuf();
            blase.Setze(text, vorgang);
            ZeigeBlase();
        }

        /// <summary>Ergänzt eine noch sichtbare Meldung um die Warnung.</summary>
        public void Warne(List<Warnung> liste)
        {
            if (karte != null) return; // die Zahl an der Glocke genügt, solange jemand etwas eingibt
            if (!blase.IsVisible) blase.Setze(null, null);
            blase.SetzeWarnung(liste);
            ZeigeBlase();
        }

        void ZeigeBlase()
        {
            blase.Owner = this;
            blase.Zeige();
            Folge();
        }
    }

    /// <summary>Kurze Benachrichtigung neben der Leiste; verschwindet von selbst und nimmt nie den Fokus.</summary>
    public class Benachrichtigung : Window
    {
        public const double Rand = 16;

        readonly DispatcherTimer uhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        readonly DockPanel meldung;
        readonly TextBlock text, warnTitel, warnText;
        readonly System.Windows.Shapes.Ellipse punkt;
        readonly Button zurueck, warnung;
        string vorgang;

        public event Action<string> Rueckgaengig;
        public event Action Details;

        public Benachrichtigung()
        {
            Ui.Uebersetze(this, TitleProperty, "Benachrichtigung");
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = null;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Width = 300 + 2 * Rand;
            SizeToContent = SizeToContent.Height;
            UseLayoutRounding = true;
            FontFamily = (FontFamily)Application.Current.Resources["SchriftArt"];
            Foreground = Ui.Pinsel("Schrift");
            Platz.RandDurchlaessig(this, Rand);

            text = new TextBlock { FontSize = 13.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            zurueck = Ui.Knopf("Rückgängig", "KnopfUmriss", (s, e) => { Hide(); Rueckgaengig(vorgang); });
            zurueck.Height = 30;
            zurueck.Margin = new Thickness(10, 0, 0, 0);
            DockPanel.SetDock(zurueck, Dock.Right);
            meldung = new DockPanel { Margin = new Thickness(12, 9, 8, 9), Children = { zurueck, text } };

            warnTitel = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            warnText = Ui.Block("", "Leise");
            punkt = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 6, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            var pfeil = new Symbol { Art = "rechts", Width = 16, Height = 16, Foreground = Ui.Pinsel("SchriftLeise"), Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(pfeil, Dock.Right);
            warnung = new Button
            {
                Style = Ui.Stil("ZeilenKnopf"),
                Content = new DockPanel { Children = { punkt, pfeil, new StackPanel { Children = { warnTitel, warnText } } } }
            };
            Ui.Nenne(warnung, "Meldungen anzeigen");
            warnung.Click += (s, e) => { Hide(); Details(); };

            Content = new Grid
            {
                Margin = new Thickness(Rand),
                Children =
                {
                    new Border { Background = Ui.Pinsel("Karte"), CornerRadius = new CornerRadius(20), Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Direction = 270, Opacity = 0.22 } },
                    new Border
                    {
                        Background = Ui.Pinsel("Karte"), BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20),
                        Padding = new Thickness(3), Child = new StackPanel { Children = { meldung, warnung } }
                    }
                }
            };

            uhr.Tick += (s, e) => { if (!IsMouseOver) Hide(); };
            IsVisibleChanged += (s, e) => { if (!IsVisible) uhr.Stop(); };
        }

        public void Setze(string neuerText, string neuerVorgang)
        {
            vorgang = neuerVorgang;
            text.Text = neuerText ?? "";
            meldung.Visibility = neuerText == null ? Visibility.Collapsed : Visibility.Visible;
            zurueck.Visibility = neuerVorgang == null ? Visibility.Collapsed : Visibility.Visible;
            warnung.Visibility = Visibility.Collapsed;
        }

        public void SetzeWarnung(List<Warnung> liste)
        {
            var f = liste[0].F;
            punkt.Fill = Ui.AmpelPinsel(liste.Max(x => x.Stufe));
            var namen = liste.Select(x => x.F).Distinct().Select(x => x.Name).ToList();
            var leer = liste.Select(x => x.Leerlauf).FirstOrDefault(x => x != null);
            if (namen.Count == 1)
            {
                // Beide Hinweise zum selben Filament passen in eine Meldung.
                warnTitel.Text = f.Name;
                warnText.Text = Farben.Name(f.Farbe) + (liste.Any(x => x.Leerlauf == null) ? " · " + Sprache.T("Ist {0} · Soll {1}", f.Ist, f.Soll) : "")
                    + (liste.Any(x => x.Stufe == Ampel.Gruen) ? " · " + Sprache.T("Gedeckt") : "")
                    + (leer == null ? "" : " · " + Text.Reicht(leer.GanzeTage, leer.RestG, false));
            }
            else
            {
                warnTitel.Text = Sprache.T(leer == null ? "{0} Filamente unter Soll" : liste.All(x => x.Leerlauf != null) ? "{0} Filamente bald leer" : "{0} Filamente werden knapp", namen.Count);
                string erste = string.Join(", ", namen.Take(2));
                warnText.Text = namen.Count > 2 ? Sprache.T("{0} und {1} mehr", erste, namen.Count - 2) : erste;
            }
            warnung.Visibility = Visibility.Visible;
        }

        public void Zeige()
        {
            uhr.Stop();
            Show();
            uhr.Start();
        }
    }

    public class SpuleLeerKarte : Dialog
    {
        public SpuleLeerKarte(Window besitzer, Lager lager, Action<Filament> leer)
            : base(besitzer, "Spule leer", null, 340)
        {
            var auswahl = KartenTeile.Auswahl(lager.Sortiert().Where(f => f.Ist > 0), "Leere Spule: Filament");
            var info = Ui.Block("", "Leise");
            info.Margin = new Thickness(2, 8, 0, 0);
            Inhalt.Children.Add(auswahl);
            Inhalt.Children.Add(info);
            var ok = FuegeKnopf("Spule entfernen", "Knopf", () => leer(((FilamentZeile)auswahl.SelectedItem).F));
            ok.IsDefault = true;
            Action zeige = () =>
            {
                var z = auswahl.SelectedItem as FilamentZeile;
                ok.IsEnabled = z != null;
                info.Text = z != null ? Sprache.T("Im Bestand: {0}, danach {1}. Soll: {2}.", z.F.Ist, z.F.Ist - 1, z.F.Soll)
                    : Sprache.T(auswahl.Items.Count == 0 ? "Zurzeit ist keine Spule im Bestand." : "Welche Spule ist leer?");
            };
            auswahl.SelectionChanged += (s, e) => zeige();
            zeige();
            ContentRendered += (s, e) => auswahl.Focus();
        }
    }

    /// <summary>Neue Spulen eines vorhandenen Filaments dazuzählen oder ein neues Filament anlegen.</summary>
    public class HinzufuegenKarte : Dialog
    {
        public HinzufuegenKarte(Window besitzer, Lager lager, Action<FilamentFormular> anlegen, Action<Filament, int> auffuellen)
            : base(besitzer, "Filament hinzufügen", null, 356)
        {
            // Vorhandenes Filament
            var auswahl = KartenTeile.Auswahl(lager.Sortiert(), "Vorhandenes Filament");
            var spulen = new ZahlFeld { Minimum = 1, Wert = 1, Width = 120, Height = 34 };
            Ui.Nenne(spulen, "Neue Spulen");
            DockPanel.SetDock(spulen, Dock.Right);
            var titel = Ui.Block("Neue Spulen", "Feldname");
            titel.Margin = new Thickness(2, 0, 0, 0);
            titel.VerticalAlignment = VerticalAlignment.Center;
            var vorhanden = new StackPanel { Children = { auswahl, new DockPanel { Margin = new Thickness(0, 12, 0, 0), Children = { spulen, titel } } } };

            // Neues Filament
            var formular = new FilamentFormular();
            formular.Vorschlaege(lager);

            var ok = FuegeKnopf("Hinzufügen", "Knopf", null);
            ok.IsDefault = true;
            var alt = new RadioButton { Style = Ui.Stil("Umschalter"), Content = Sprache.T("Vorhandenes") };
            var neu = new RadioButton { Style = Ui.Stil("Umschalter"), Content = Sprache.T("Neues") };
            Action zeige = () =>
            {
                bool istNeu = neu.IsChecked == true;
                vorhanden.Visibility = istNeu ? Visibility.Collapsed : Visibility.Visible;
                formular.Visibility = istNeu ? Visibility.Visible : Visibility.Collapsed;
                ok.IsEnabled = istNeu || auswahl.SelectedItem != null;
            };
            alt.Checked += (s, e) => zeige();
            neu.Checked += (s, e) => zeige();
            auswahl.SelectionChanged += (s, e) => zeige();
            ok.Click += (s, e) =>
            {
                if (neu.IsChecked == true) { anlegen(formular); return; }
                spulen.Uebernehmen();
                auffuellen(((FilamentZeile)auswahl.SelectedItem).F, spulen.Wert);
            };

            bool leer = lager.Daten.Filamente.Count == 0;
            if (!leer)
                Inhalt.Children.Add(new Border
                {
                    Style = Ui.Stil("UmschalterRahmen"), Margin = new Thickness(0, 0, 0, 14),
                    Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { alt, neu } }
                });
            Inhalt.Children.Add(vorhanden);
            Inhalt.Children.Add(formular);
            (leer ? neu : alt).IsChecked = true;
            ContentRendered += (s, e) => { if (alt.IsChecked == true) auswahl.Focus(); };
        }
    }

    public class MeldungsKarte : Dialog
    {
        public MeldungsKarte(Window besitzer, List<Warnung> liste)
            : base(besitzer, liste.All(x => x.Stufe == Ampel.Gruen) ? "Mit Alternativen gedeckt" : liste.All(x => x.Leerlauf == null) ? "Unter Soll" : liste.All(x => x.Leerlauf != null) ? "Bald leer" : "Hinweise", null, 380)
        {
            WarnDialog.Fuelle(Inhalt, liste);
            Knoepfe.Visibility = Visibility.Collapsed;
        }
    }

    static class KartenTeile
    {
        public static ComboBox Auswahl(IEnumerable<Filament> filamente, string name)
        {
            var c = new ComboBox
            {
                ItemsSource = filamente.Select(f => new FilamentZeile(f, null)).ToList(),
                ItemTemplate = (DataTemplate)Application.Current.Resources["FilamentVorlage"]
            };
            Ui.SetPlatzhalter(c, "Filament wählen");
            Ui.Nenne(c, name);
            return c;
        }
    }
}
