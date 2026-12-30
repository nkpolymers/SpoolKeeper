using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Filamentbestand
{
    public static class Ui
    {
        public static readonly DependencyProperty PlatzhalterProperty = DependencyProperty.RegisterAttached(
            "Platzhalter", typeof(string), typeof(Ui), new PropertyMetadata(""));
        public static string GetPlatzhalter(DependencyObject o) { return (string)o.GetValue(PlatzhalterProperty); }
        public static void SetPlatzhalter(DependencyObject o, string v) { Uebersetze(o, PlatzhalterProperty, v); }

        public static Binding Bindung(string deutsch) { return new Binding("Text") { Source = Sprache.Eintrag(deutsch), Mode = BindingMode.OneWay }; }

        /// <summary>Setzt einen Text. Feste Texte der Oberfläche folgen danach der Sprache, zusammengesetzte bleiben, wie sie sind.</summary>
        public static void Uebersetze(DependencyObject o, DependencyProperty eigenschaft, string text)
        {
            if (Sprache.Kennt(text)) BindingOperations.SetBinding(o, eigenschaft, Bindung(text));
            else o.SetValue(eigenschaft, text);
        }

        /// <summary>Name für Bildschirmleser.</summary>
        public static void Nenne(DependencyObject o, string name) { Uebersetze(o, AutomationProperties.NameProperty, name); }

        public static object LadeXaml(string name)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                return XamlReader.Load(s);
        }

        public static T Teil<T>(FrameworkElement wurzel, string name) where T : class
        {
            var t = wurzel.FindName(name) as T;
            if (t == null) throw new InvalidOperationException("Element fehlt: " + name);
            return t;
        }

        public static Brush Pinsel(string schluessel) { return (Brush)Application.Current.Resources[schluessel]; }
        public static Style Stil(string schluessel) { return (Style)Application.Current.Resources[schluessel]; }

        public static Brush FarbPinsel(string hex)
        {
            hex = Farben.Normal(hex);
            if (hex == null) return Brushes.Transparent;
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static TextBlock Block(string text, string stil)
        {
            var b = new TextBlock { Style = stil == null ? null : Stil(stil) };
            Uebersetze(b, TextBlock.TextProperty, text);
            return b;
        }

        public static Brush AmpelPinsel(Ampel stufe)
        {
            return Pinsel(stufe == Ampel.Rot ? "AmpelRot" : stufe == Ampel.Gruen ? "AmpelGruen" : "Warnung");
        }

        public static Ellipse AmpelPunkt(Ampel stufe)
        {
            return new Ellipse { Width = 8, Height = 8, Fill = AmpelPinsel(stufe), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) };
        }

        public static Ellipse Punkt(string hex, double groesse)
        {
            return new Ellipse
            {
                Width = groesse, Height = groesse, Fill = FarbPinsel(hex), StrokeThickness = 1,
                Stroke = Pinsel("PunktRand"), VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static Button Knopf(string text, string stil, RoutedEventHandler klick)
        {
            var b = new Button { Style = Stil(stil) };
            Uebersetze(b, ContentControl.ContentProperty, text);
            b.Click += klick;
            return b;
        }

        public static Button SymbolKnopf(string art, string name, RoutedEventHandler klick)
        {
            var b = new Button { Content = new Symbol { Art = art, Width = 16, Height = 16 }, Style = Stil("KnopfSymbol") };
            Uebersetze(b, FrameworkElement.ToolTipProperty, name);
            Nenne(b, name);
            if (klick != null) b.Click += klick;
            return b;
        }

        /// <summary>Editierbare Dropdowns öffnen sich schon beim Klick ins Feld, nicht nur am Pfeil.</summary>
        public static void KlickOeffnet(ComboBox c)
        {
            c.IsEditable = true;
            c.IsTextSearchEnabled = false;
            c.StaysOpenOnEdit = true;
            c.PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (e.OriginalSource is Visual && !c.IsDropDownOpen && c.Items.Count > 0 && ImTextfeld((Visual)e.OriginalSource, c))
                    c.IsDropDownOpen = true;
            };
        }

        static bool ImTextfeld(DependencyObject o, ComboBox grenze)
        {
            for (; o != null && o != grenze; o = VisualTreeHelper.GetParent(o))
                if (o is TextBox) return true;
            return false;
        }

        /// <summary>Übernimmt die Schreibweise eines vorhandenen Eintrags ("bambu lab" wird "Bambu Lab").</summary>
        public static string Eintrag(ComboBox c)
        {
            string t = (c.Text ?? "").Trim();
            return c.Items.OfType<string>().FirstOrDefault(i => string.Equals(i, t, StringComparison.CurrentCultureIgnoreCase)) ?? t;
        }

        /// <summary>Bild, das in der EXE steckt.</summary>
        public static BitmapSource LadeEingebettet(string name)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                var bild = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                bild.Freeze();
                return bild;
            }
        }

        public static BitmapSource LadeBild(string pfad)
        {
            // Vollständig einlesen, damit die Datei danach nicht gesperrt bleibt.
            using (var s = new MemoryStream(File.ReadAllBytes(pfad)))
            {
                var bild = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                bild.Freeze();
                return bild;
            }
        }

        /// <summary>Verkleinert auf höchstens 640 Pixel und richtet Handyfotos nach ihrer EXIF-Angabe aus.</summary>
        public static BitmapSource Vorschaubild(string pfad)
        {
            var bild = LadeBild(pfad);
            double winkel = 0;
            try
            {
                var meta = bild.Metadata as BitmapMetadata;
                object o = meta == null ? null : meta.GetQuery("/app1/ifd/{ushort=274}");
                if (o is ushort) winkel = (ushort)o == 6 ? 90 : (ushort)o == 3 ? 180 : (ushort)o == 8 ? 270 : 0;
            }
            catch (NotSupportedException) { }
            double faktor = Math.Min(1, 640.0 / Math.Max(bild.PixelWidth, bild.PixelHeight));
            var t = new TransformGroup();
            t.Children.Add(new ScaleTransform(faktor, faktor));
            t.Children.Add(new RotateTransform(winkel));
            var klein = new TransformedBitmap(bild, t);
            // In den Speicher kopieren, sonst hinge das Ergebnis am großen Original.
            var fertig = BitmapFrame.Create(new WriteableBitmap(klein));
            fertig.Freeze();
            return fertig;
        }

        public static void SpeichereBild(BitmapSource bild, string pfad)
        {
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bild));
            using (var s = File.Create(pfad)) enc.Save(s);
        }
    }

    /// <summary>In XAML: Text="{f:T 'Deutscher Text'}" folgt der gewählten Sprache.</summary>
    public class TExtension : MarkupExtension
    {
        readonly string deutsch;

        public TExtension(string deutsch) { this.deutsch = deutsch; }

        public override object ProvideValue(IServiceProvider dienste)
        {
            if (!Sprache.Kennt(deutsch)) throw new InvalidOperationException("Übersetzung fehlt: " + deutsch);
            return Ui.Bindung(deutsch).ProvideValue(dienste);
        }
    }

    /// <summary>Liniensymbole im Stil von Lucide; die Farbe folgt der Schriftfarbe.</summary>
    public class Symbol : FrameworkElement
    {
        static readonly Dictionary<string, Geometry> Formen = new Dictionary<string, string>
        {
            { "plus", "M5 12h14 M12 5v14" },
            { "minus", "M5 12h14" },
            { "runter", "M6 9l6 6 6-6" },
            { "hoch", "M6 15l6-6 6 6" },
            { "links", "M15 18l-6-6 6-6" },
            { "rechts", "M9 18l6-6-6-6" },
            { "haken", "M20 6L9 17l-5-5" },
            { "kreuz", "M18 6L6 18 M6 6l12 12" },
            { "stift", "M12 20h9 M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4z" },
            { "korb", "M3 6h18 M19 6v14a2 2 0 0 1 -2 2H7a2 2 0 0 1 -2 -2V6 M8 6V4a2 2 0 0 1 2 -2h4a2 2 0 0 1 2 2v2 M10 11v6 M14 11v6" },
            { "suche", "M19 11a8 8 0 1 1 -16 0a8 8 0 0 1 16 0z M21 21l-4.3-4.3" },
            { "warnung", "M21.73 18l-8-14a2 2 0 0 0 -3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73 -3z M12 9v4 M12 17v0.01" },
            { "spule", "M22 12a10 10 0 1 1 -20 0a10 10 0 0 1 20 0z M15 12a3 3 0 1 1 -6 0a3 3 0 0 1 6 0z M12 5.5a6.5 6.5 0 0 1 6.5 6.5 M12 18.5a6.5 6.5 0 0 1 -6.5 -6.5" },
            { "bild", "M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2H5a2 2 0 0 1 -2 -2V5a2 2 0 0 1 2 -2z M11 9a2 2 0 1 1 -4 0a2 2 0 0 1 4 0z M21 15l-3.1-3.1a2 2 0 0 0 -2.8 0L6 21" },
            { "wuerfel", "M21 8a2 2 0 0 0 -1 -1.73l-7-4a2 2 0 0 0 -2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z M3.3 7l8.7 5 8.7-5 M12 22V12" },
            { "zurueck", "M9 14L4 9l5-5 M4 9h10.5a5.5 5.5 0 0 1 0 11H11" },
            { "glocke", "M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3 -2 3 -9 M10.3 21a1.94 1.94 0 0 0 3.4 0" },
            { "regler", "M21 4h-7 M10 4H3 M21 12h-9 M8 12H3 M21 20h-5 M12 20H3 M14 2v4 M8 10v4 M16 18v4" },
            { "mond", "M12 3a6 6 0 0 0 9 9a9 9 0 1 1 -9 -9z" },
            { "sonne", "M16 12a4 4 0 1 1 -8 0a4 4 0 0 1 8 0z M12 2v2 M12 20v2 M4.93 4.93l1.41 1.41 M17.66 17.66l1.41 1.41 M2 12h2 M20 12h2 M6.34 17.66l-1.41 1.41 M19.07 4.93l-1.41 1.41" },
            { "klein", "M21 9V6a2 2 0 0 0 -2 -2H4a2 2 0 0 0 -2 2v10a2 2 0 0 0 2 2h4 M14 13h6a2 2 0 0 1 2 2v3a2 2 0 0 1 -2 2h-6a2 2 0 0 1 -2 -2v-3a2 2 0 0 1 2 -2z" },
            { "person", "M20 21v-2a4 4 0 0 0 -4 -4H8a4 4 0 0 0 -4 4v2 M16 7a4 4 0 1 1 -8 0a4 4 0 0 1 8 0z" },
            { "brief", "M4 4h16a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2H4a2 2 0 0 1 -2 -2V6a2 2 0 0 1 2 -2z M22 7l-10 6.5L2 7" },
            { "code", "M16 18l6-6-6-6 M8 6l-6 6 6 6" },
            { "github", "M15 22v-4a4.8 4.8 0 0 0 -1 -3.5c3 0 6 -2 6 -5.5 0.08 -1.25 -0.27 -2.48 -1 -3.5 0.28 -1.15 0.28 -2.35 0 -3.5 0 0 -1 0 -3 1.5 -2.64 -0.5 -5.36 -0.5 -8 0C6 2 5 2 5 2c-0.3 1.15 -0.3 2.35 0 3.5A5.4 5.4 0 0 0 4 9c0 3.5 3 5.5 6 5.5 -0.39 0.49 -0.68 1.05 -0.85 1.65 -0.17 0.6 -0.22 1.23 -0.15 1.85v4 M9 18c-4.51 2 -5 -2 -7 -2" },
            { "ordner", "M20 20a2 2 0 0 0 2 -2V8a2 2 0 0 0 -2 -2h-7.9a2 2 0 0 1 -1.69 -0.9L9.6 3.9A2 2 0 0 0 7.93 3H4a2 2 0 0 0 -2 2v13a2 2 0 0 0 2 2z" },
            { "tausch", "M8 3L4 7l4 4 M4 7h16 M16 21l4 -4l-4 -4 M20 17H4" },
            { "drucker", "M6 18H4a2 2 0 0 1 -2 -2v-5a2 2 0 0 1 2 -2h16a2 2 0 0 1 2 2v5a2 2 0 0 1 -2 2h-2 M6 9V3h12v6 M6 14h12v7H6z" }
        }.ToDictionary(p => p.Key, p => { var g = Geometry.Parse(p.Value); g.Freeze(); return g; });

        public static readonly DependencyProperty ArtProperty = DependencyProperty.Register(
            "Art", typeof(string), typeof(Symbol), new FrameworkPropertyMetadata("plus", FrameworkPropertyMetadataOptions.AffectsRender));
        public string Art { get { return (string)GetValue(ArtProperty); } set { SetValue(ArtProperty, value); } }

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(Symbol), new FrameworkPropertyMetadata(Brushes.Black,
                FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));
        public Brush Foreground { get { return (Brush)GetValue(ForegroundProperty); } set { SetValue(ForegroundProperty, value); } }

        protected override void OnRender(DrawingContext dc)
        {
            double f = Math.Min(ActualWidth, ActualHeight) / 24;
            var stift = new Pen(Foreground, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            dc.PushTransform(new ScaleTransform(f, f));
            dc.DrawGeometry(null, stift, Formen[Art]);
            dc.Pop();
        }
    }

    /// <summary>Ganzzahlfeld mit Minus- und Plusknopf.</summary>
    public class ZahlFeld : UserControl
    {
        public static readonly DependencyProperty WertProperty = DependencyProperty.Register("Wert", typeof(int), typeof(ZahlFeld),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((ZahlFeld)d).Zeige()));
        public int Wert { get { return (int)GetValue(WertProperty); } set { SetValue(WertProperty, value); } }

        public int Minimum { get; set; }
        public int Maximum { get; set; }

        readonly TextBox text;
        readonly Button weniger, mehr;

        public ZahlFeld()
        {
            Maximum = 999;
            Focusable = false;
            text = new TextBox { Style = Ui.Stil("TextNackt"), TextAlignment = TextAlignment.Center, MaxLength = 3 };
            weniger = Ui.SymbolKnopf("minus", "Verringern", (s, e) => { Uebernehmen(); Setze(Wert - 1); });
            mehr = Ui.SymbolKnopf("plus", "Erhöhen", (s, e) => { Uebernehmen(); Setze(Wert + 1); });
            foreach (var b in new[] { weniger, mehr })
            {
                b.Width = b.Height = 28;
                b.Margin = new Thickness(2);
                ((Symbol)b.Content).Width = ((Symbol)b.Content).Height = 13;
            }
            var d = new DockPanel();
            DockPanel.SetDock(weniger, Dock.Left);
            DockPanel.SetDock(mehr, Dock.Right);
            d.Children.Add(weniger);
            d.Children.Add(mehr);
            d.Children.Add(text);
            Content = new Border { Background = Ui.Pinsel("Eingabe"), CornerRadius = new CornerRadius(17), Child = d };
            text.LostKeyboardFocus += (s, e) => Uebernehmen();
            text.GotKeyboardFocus += (s, e) => text.SelectAll();
            text.PreviewTextInput += (s, e) => e.Handled = !e.Text.All(char.IsDigit);
            text.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) Uebernehmen();
                else if (e.Key == Key.Up) { Uebernehmen(); Setze(Wert + 1); e.Handled = true; }
                else if (e.Key == Key.Down) { Uebernehmen(); Setze(Wert - 1); e.Handled = true; }
            };
            Zeige();
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != AutomationProperties.NameProperty) return;
            string n = (string)e.NewValue;
            Ui.Nenne(text, n);
            Ui.Nenne(weniger, Sprache.T("{0} verringern", n));
            Ui.Nenne(mehr, Sprache.T("{0} erhöhen", n));
        }

        public void Uebernehmen()
        {
            int z;
            if (int.TryParse(text.Text, out z)) Setze(z); else Zeige();
        }

        void Setze(int z)
        {
            SetCurrentValue(WertProperty, Math.Max(Minimum, Math.Min(Maximum, z)));
            Zeige();
        }

        void Zeige()
        {
            text.Text = Wert.ToString();
            weniger.IsEnabled = Wert > Minimum;
            mehr.IsEnabled = Wert < Maximum;
        }
    }

    /// <summary>Farbauswahl: feste Palette, eigene Farben, freies Farbfeld und Hex-Eingabe.</summary>
    public class FarbWahl : UserControl
    {
        string farbe;
        readonly ToggleButton knopf;
        readonly Popup popup;
        readonly Ellipse punkt;
        readonly TextBlock name;
        readonly TextBox hex, neuerName;
        readonly TextBlock fehler;
        readonly List<Button> felder = new List<Button>();
        readonly StackPanel eigene;
        readonly UniformGrid eigenesRaster = new UniformGrid { Columns = 8, Width = 256, HorizontalAlignment = HorizontalAlignment.Left };
        Lager lager;
        bool intern;

        /// <summary>Hier liegen die eigenen Farben; neu setzen, wenn sie sich geändert haben könnten.</summary>
        public Lager Lager { set { lager = value; ZeigeEigene(); } }

        public string Farbe
        {
            get { return farbe; }
            set
            {
                farbe = Farben.Normal(value);
                punkt.Fill = Ui.FarbPinsel(farbe);
                name.Text = farbe == null ? Sprache.T("Farbe wählen") : Farben.Name(farbe);
                name.Foreground = Ui.Pinsel(farbe == null ? "SchriftLeise" : "Schrift");
                foreach (var f in felder.Concat(eigenesRaster.Children.Cast<Button>())) ((UIElement)f.Content).Visibility = (string)f.Tag == farbe ? Visibility.Visible : Visibility.Hidden;
                fehler.Text = "";
                if (!hex.IsKeyboardFocused) { intern = true; hex.Text = farbe ?? ""; intern = false; }
            }
        }

        public FarbWahl()
        {
            Focusable = false;
            punkt = Ui.Punkt(null, 18);
            punkt.Margin = new Thickness(0, 0, 8, 0);
            name = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var pfeil = new Symbol { Art = "runter", Width = 16, Height = 16, Foreground = Ui.Pinsel("SchriftLeise") };
            DockPanel.SetDock(pfeil, Dock.Right);
            var inhalt = new DockPanel();
            inhalt.Children.Add(pfeil);
            inhalt.Children.Add(punkt);
            inhalt.Children.Add(name);
            knopf = new ToggleButton
            {
                Style = Ui.Stil("KnopfUmriss"), Background = Ui.Pinsel("Eingabe"), BorderBrush = Brushes.Transparent, Content = inhalt,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 0, 9, 0)
            };
            Ui.Nenne(knopf, "Farbe wählen");

            var raster = new UniformGrid { Columns = 8 };
            foreach (var f in Farben.Palette)
            {
                var b = Feld(f.Hex);
                Ui.Uebersetze(b, ToolTipProperty, f.Name);
                Ui.Nenne(b, f.Name);
                felder.Add(b);
                raster.Children.Add(b);
            }

            hex = new TextBox { MaxLength = 7, Width = 104 };
            Ui.SetPlatzhalter(hex, "#RRGGBB");
            Ui.Nenne(hex, "Farbcode");
            hex.TextChanged += (s, e) =>
            {
                string n = Farben.Normal(hex.Text);
                if (!intern && n != null) Farbe = n;
            };
            hex.KeyDown += (s, e) => { if (e.Key == Key.Enter) { Schliesse(); e.Handled = true; } };

            var stapel = new StackPanel { Width = 256 };
            stapel.Children.Add(raster);

            var stift = Ui.SymbolKnopf("stift", "Eigene Farben bearbeiten", (s, e) => Verwalte());
            stift.Width = stift.Height = 28;
            DockPanel.SetDock(stift, Dock.Right);
            var eigenerTitel = Ui.Block("Eigene Farben", "Feldname");
            eigenerTitel.Margin = new Thickness(2, 0, 0, 0);
            eigenerTitel.VerticalAlignment = VerticalAlignment.Center;
            eigene = new StackPanel
            {
                Margin = new Thickness(0, 8, 0, 0),
                Children =
                {
                    new DockPanel { Margin = new Thickness(0, 0, 2, 2), Children = { stift, eigenerTitel } },
                    new ScrollViewer { Content = eigenesRaster, MaxHeight = 96, Margin = new Thickness(0, 0, -9, 0), VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
                }
            };
            stapel.Children.Add(eigene);
            var titel = Ui.Block("Andere Farbe", "Feldname");
            titel.Margin = new Thickness(2, 10, 0, 6);
            stapel.Children.Add(titel);
            stapel.Children.Add(FreiesFeld());
            var zeile = new DockPanel { Margin = new Thickness(2, 8, 2, 0) };
            var fertig = Ui.Knopf("Übernehmen", "Knopf", (s, e) => Schliesse());
            DockPanel.SetDock(fertig, Dock.Right);
            zeile.Children.Add(fertig);
            hex.HorizontalAlignment = HorizontalAlignment.Left;
            zeile.Children.Add(hex);
            stapel.Children.Add(zeile);

            var neuTitel = Ui.Block("Zur Palette hinzufügen", "Feldname");
            neuTitel.Margin = new Thickness(2, 12, 0, 6);
            stapel.Children.Add(neuTitel);
            neuerName = new TextBox { MaxLength = BenannteFarbe.MaxName };
            Ui.SetPlatzhalter(neuerName, "Eigener Name");
            Ui.Nenne(neuerName, "Name der Farbe");
            neuerName.TextChanged += (s, e) => fehler.Text = "";
            neuerName.KeyDown += (s, e) => { if (e.Key == Key.Enter) { FuegeHinzu(); e.Handled = true; } };
            var hinzu = Ui.Knopf("Hinzufügen", "KnopfUmriss", (s, e) => FuegeHinzu());
            hinzu.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(hinzu, Dock.Right);
            stapel.Children.Add(new DockPanel { Margin = new Thickness(2, 0, 2, 0), Children = { hinzu, neuerName } });
            fehler = Ui.Block("", "FehlerText");
            fehler.Margin = new Thickness(2, 8, 2, 0);
            fehler.TextWrapping = TextWrapping.Wrap;
            stapel.Children.Add(fehler);

            var karte = new ContentControl { Style = Ui.Stil("KarteStil"), Padding = new Thickness(12), Content = stapel, Margin = new Thickness(10, 6, 10, 14) };
            popup = new Popup
            {
                PlacementTarget = knopf, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true,
                PopupAnimation = PopupAnimation.Fade, HorizontalOffset = -10, Child = karte
            };
            knopf.Checked += (s, e) => { neuerName.Text = ""; ZeigeEigene(); popup.IsOpen = true; };
            popup.Closed += (s, e) =>
            {
                // Klick auf den Knopf selbst soll schließen und nicht sofort wieder öffnen.
                if (knopf.IsMouseOver && Mouse.LeftButton == MouseButtonState.Pressed) knopf.IsHitTestVisible = false;
                knopf.IsChecked = false;
                Dispatcher.BeginInvoke(new Action(() => knopf.IsHitTestVisible = true), System.Windows.Threading.DispatcherPriority.Background);
            };
            karte.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { Schliesse(); e.Handled = true; } };

            var g = new Grid();
            g.Children.Add(knopf);
            g.Children.Add(popup);
            Content = g;
            ZeigeEigene();
        }

        void Schliesse()
        {
            popup.IsOpen = false;
            knopf.Focus();
        }

        Button Feld(string wert)
        {
            var c = (Color)ColorConverter.ConvertFromString(wert);
            bool hell = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B > 150;
            var b = new Button
            {
                Style = Ui.Stil("KnopfSymbol"), Width = 28, Height = 28, Margin = new Thickness(2), Tag = wert,
                Background = Ui.FarbPinsel(wert), BorderBrush = Ui.Pinsel("PunktRand"),
                Content = new Symbol { Art = "haken", Width = 14, Height = 14, Foreground = hell ? Brushes.Black : Brushes.White }
            };
            b.Click += (s, e) => { Farbe = wert; Schliesse(); };
            return b;
        }

        /// <summary>Baut die eigenen Farben neu auf und zeigt danach auch den Namen der gewählten Farbe neu an.</summary>
        void ZeigeEigene()
        {
            eigenesRaster.Children.Clear();
            if (lager != null)
                foreach (var f in lager.Daten.EigeneFarben)
                {
                    var b = Feld(f.Hex);
                    b.ToolTip = f.Name; // selbst vergeben, also nicht übersetzen
                    AutomationProperties.SetName(b, f.Name);
                    eigenesRaster.Children.Add(b);
                }
            eigene.Visibility = eigenesRaster.Children.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            Farbe = farbe;
        }

        void FuegeHinzu()
        {
            string meldung = lager.FarbFehler(neuerName.Text, farbe, null);
            fehler.Text = meldung;
            if (meldung != "") { neuerName.Focus(); return; }
            Schliesse();
            lager.NeueFarbe(neuerName.Text, farbe);
            ZeigeEigene();
        }

        void Verwalte()
        {
            Schliesse();
            var fenster = Window.GetWindow(this);
            var dialog = new FarbenDialog(fenster, lager);
            var haupt = fenster as Hauptfenster;
            if (haupt != null) haupt.MitAbdunklung(dialog.Zeigen);
            else dialog.Zeigen();
            ZeigeEigene();
        }

        UIElement FreiesFeld()
        {
            var bunt = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            for (int i = 0; i <= 6; i++) bunt.GradientStops.Add(new GradientStop(AusFeld(i / 6.0, 0.5), i / 6.0));
            var hell = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            hell.GradientStops.Add(new GradientStop(Colors.White, 0));
            hell.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.5));
            hell.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.5));
            hell.GradientStops.Add(new GradientStop(Colors.Black, 1));
            var feld = new Border
            {
                Height = 96, Margin = new Thickness(2, 0, 2, 0), CornerRadius = new CornerRadius(10), Background = bunt, Cursor = Cursors.Cross,
                Child = new Border { CornerRadius = new CornerRadius(10), Background = hell }
            };
            Action<Point> waehle = p =>
            {
                double x = Math.Max(0, Math.Min(1, p.X / feld.ActualWidth)), y = Math.Max(0, Math.Min(1, p.Y / feld.ActualHeight));
                var c = AusFeld(x, y);
                Farbe = string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
            };
            feld.MouseLeftButtonDown += (s, e) => { feld.CaptureMouse(); waehle(e.GetPosition(feld)); e.Handled = true; };
            feld.MouseMove += (s, e) => { if (feld.IsMouseCaptured) waehle(e.GetPosition(feld)); };
            // Die Maus direkt an das Popup zurueckgeben: Ein einfaches Loslassen wuerde es schliessen.
            feld.MouseLeftButtonUp += (s, e) =>
            {
                var quelle = PresentationSource.FromVisual(feld);
                if (feld.IsMouseCaptured && quelle != null) Mouse.Capture((IInputElement)quelle.RootVisual, CaptureMode.SubTree);
            };
            return feld;
        }

        /// <summary>x = Farbton, y = von Weiß über die volle Farbe zu Schwarz.</summary>
        static Color AusFeld(double x, double y)
        {
            double h = x * 6;
            Func<double, double> kanal = v => Math.Max(0, Math.Min(1, Math.Abs((h + v) % 6 - 3) - 1));
            var rgb = new[] { kanal(0), kanal(4), kanal(2) };
            var b = rgb.Select(c => (byte)Math.Round(255 * (y < 0.5 ? 1 - (1 - c) * y * 2 : c * (1 - y) * 2))).ToArray();
            return Color.FromRgb(b[0], b[1], b[2]);
        }
    }

    /// <summary>Anzeigedaten eines Filaments für Tabelle und Dropdowns.</summary>
    public class FilamentZeile : INotifyPropertyChanged
    {
        public readonly Filament F;
        readonly Action<FilamentZeile> geaendert;

        public FilamentZeile(Filament f, Action<FilamentZeile> geaendert) { F = f; this.geaendert = geaendert; }

        public event PropertyChangedEventHandler PropertyChanged;
        public void Aktualisieren()
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(string.Empty));
        }

        public string Id { get { return F.Id; } }
        public string Name { get { return F.Name; } }
        public string Detail { get { return F.Material + " · " + Farben.Name(F.Farbe) + " · " + Text.Gewicht(F.SpulengewichtG); } }
        /// <summary>Namen der Gruppen, durch Komma getrennt; leer, wenn das Filament in keiner ist.</summary>
        public string Gruppen = "";
        /// <summary>Das Filament, das dieses ersetzen kann, mit Farbe; leer, wenn keines eingetragen ist.</summary>
        public string Original = "";
        /// <summary>Filamente, die dieses ersetzen können, durch Komma getrennt.</summary>
        public string Ersatz = "";
        public bool IstAlternative { get { return Original != ""; } }
        public string AlternativZeile { get { return Sprache.T("Alternative für {0}", Original); } }
        public string Zweitzeile { get { return F.Material + " · " + Farben.Name(F.Farbe) + (Gruppen == "" ? "" : " · " + Gruppen); } }
        public string Gewicht { get { return Text.Gewicht(F.SpulengewichtG); } }
        public Brush Pinsel { get { return Ui.FarbPinsel(F.Farbe); } }
        public string Kurzinfo { get { return Name + "\n" + Detail + "\n" + Sprache.T("Noch etwa {0}", Text.Gewicht(F.VerfuegbarG)) + (Gruppen == "" ? "" : "\n" + Sprache.T("Gruppen: {0}", Gruppen))
            + (IstAlternative ? "\n" + AlternativZeile : "") + (Ersatz == "" ? "" : "\n" + Sprache.T("Alternativen: {0}", Ersatz)); } }

        public int Ist { get { return F.Ist; } }
        public string IstName { get { return Sprache.T("Ist-Menge {0}", F.Ist); } }

        public int Soll
        {
            get { return F.Soll; }
            set { if (F.Soll != value) { F.Soll = value; geaendert(this); } }
        }

        /// <summary>Der dringendste aktuelle Hinweis zu diesem Filament.</summary>
        public Ampel Stufe;
        public bool HatHinweis { get { return Stufe != Ampel.Keine; } }
        public Brush StufenPinsel { get { return Ui.AmpelPinsel(Stufe); } }
        public string Status
        {
            get
            {
                return Stufe == Ampel.Rot ? Text.Anzahl(F.Fehlend, "{0} fehlt", "{0} fehlen")
                    : Sprache.T(Stufe == Ampel.Gelb ? "Bald leer" : Stufe == Ampel.Gruen ? "Gedeckt" : "Im Soll");
            }
        }
        public string StatusInfo
        {
            get
            {
                return Stufe == Ampel.Keine ? null : Sprache.T(Stufe == Ampel.Rot ? "Unter Soll" : Stufe == Ampel.Gelb
                    ? "Beim aktuellen Verbrauch bald leer" : "Unter Soll, aber zusammen mit den Alternativen reicht es");
            }
        }

        public override string ToString() { return Name + " " + Detail; }
    }

    /// <summary>Grundgerüst aller Dialoge: abgerundete Karte über dem abgedunkelten Hauptfenster.</summary>
    public class Dialog : Window
    {
        protected readonly StackPanel Inhalt = new StackPanel();
        protected readonly StackPanel Knoepfe = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        protected readonly TextBlock Titel, Beschreibung;
        public static int Offen { get; private set; }

        public Dialog(Window besitzer, string titel, string beschreibung, double breite)
        {
            Owner = besitzer;
            Ui.Uebersetze(this, TitleProperty, titel);
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = breite + 48;
            MaxHeight = SystemParameters.WorkArea.Height - 20;
            // Über der schmalen Small-Mode-Leiste am Bildschirmrand zentriert, läge der Dialog halb im Aus.
            WindowStartupLocation = besitzer is Kleinleiste || besitzer.Owner is Kleinleiste ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            Topmost = besitzer.Topmost;
            UseLayoutRounding = true;
            FontFamily = (FontFamily)Application.Current.Resources["SchriftArt"];
            Foreground = Ui.Pinsel("Schrift");

            var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 16), Background = Brushes.Transparent };
            var zu = Ui.SymbolKnopf("kreuz", "Schließen", (s, e) => Close());
            zu.IsCancel = true;
            zu.VerticalAlignment = VerticalAlignment.Top;
            zu.Margin = new Thickness(8, -6, -6, 0);
            KeyboardNavigation.SetTabIndex(zu, 1000);
            DockPanel.SetDock(zu, Dock.Right);
            kopf.Children.Add(zu);
            var texte = new StackPanel();
            Titel = Ui.Block(titel, "H1");
            Titel.TextWrapping = TextWrapping.Wrap;
            texte.Children.Add(Titel);
            if (beschreibung != null)
            {
                Beschreibung = Ui.Block(beschreibung, "Leise");
                Beschreibung.Margin = new Thickness(0, 4, 0, 0);
                texte.Children.Add(Beschreibung);
            }
            kopf.Children.Add(texte);
            kopf.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };

            var aussen = new DockPanel();
            DockPanel.SetDock(kopf, Dock.Top);
            DockPanel.SetDock(Knoepfe, Dock.Bottom);
            aussen.Children.Add(kopf);
            aussen.Children.Add(Knoepfe);
            aussen.Children.Add(new ScrollViewer { Content = Inhalt, Margin = new Thickness(-4, 0, -10, 0), Padding = new Thickness(4, 0, 10, 0) });

            var grund = new Grid { Margin = new Thickness(24) };
            grund.Children.Add(new Border
            {
                Background = Ui.Pinsel("Karte"), CornerRadius = new CornerRadius(22),
                Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Direction = 270, Opacity = 0.22 }
            });
            grund.Children.Add(new Border
            {
                Background = Ui.Pinsel("Karte"), BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(22), Padding = new Thickness(24), Child = aussen
            });
            Content = grund;
        }

        public bool Zeigen()
        {
            Offen++;
            try { return ShowDialog() == true; }
            finally { Offen--; }
        }

        protected Button FuegeKnopf(string text, string stil, Action klick)
        {
            var b = Ui.Knopf(text, stil, (s, e) => { if (klick != null) klick(); });
            b.Margin = new Thickness(8, 0, 0, 0);
            b.MinWidth = 90;
            Knoepfe.Children.Add(b);
            return b;
        }

        public static bool Frage(Window besitzer, string titel, string text, string ja, bool gefaehrlich)
        {
            var d = new Dialog(besitzer, titel, text, 420);
            d.FuegeKnopf("Abbrechen", "KnopfUmriss", d.Close);
            var k = d.FuegeKnopf(ja, gefaehrlich ? "KnopfRot" : "Knopf", () => d.DialogResult = true);
            if (!gefaehrlich) k.IsDefault = true;
            return d.Zeigen();
        }

        public static void Hinweis(Window besitzer, string titel, string text)
        {
            var d = new Dialog(besitzer, titel, text, 420);
            d.FuegeKnopf("OK", "Knopf", d.Close).IsDefault = true;
            d.Zeigen();
        }
    }
}
