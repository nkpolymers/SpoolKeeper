using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Filamentbestand
{
    public class Balken
    {
        public string Kurz;
        public string Lang;
        public double Gramm;
    }

    /// <summary>Säulendiagramm mit anklickbaren Säulen; die gewählte Säule ist hervorgehoben.</summary>
    public class Diagramm : UserControl
    {
        const double Links = 52, Unten = 26, Oben = 22;

        readonly Canvas flaeche = new Canvas { ClipToBounds = false };
        List<Balken> balken = new List<Balken>();
        int gewaehlt = -1;

        public event Action<int> Ausgewaehlt;

        public Diagramm()
        {
            Focusable = false;
            Content = flaeche;
            SizeChanged += (s, e) => Zeichne();
        }

        public void Setze(List<Balken> neu, int auswahl)
        {
            balken = neu;
            gewaehlt = auswahl;
            Zeichne();
        }

        static double Schritt(double max)
        {
            double roh = Math.Max(max, 1) / 4;
            double zehner = Math.Pow(10, Math.Floor(Math.Log10(roh)));
            foreach (double m in new[] { 1, 2, 2.5, 5, 10 })
                if (m * zehner >= roh - 1e-9) return m * zehner;
            return 10 * zehner;
        }

        void Zeichne()
        {
            flaeche.Children.Clear();
            double b = ActualWidth - Links, h = ActualHeight - Unten - Oben;
            if (b < 50 || h < 50 || balken.Count == 0) return;

            double max = balken.Max(x => x.Gramm);
            if (max <= 0)
            {
                flaeche.Children.Add(new Line { X1 = 0, X2 = ActualWidth, Y1 = Oben + h, Y2 = Oben + h, Stroke = Ui.Pinsel("Rand") });
                var leer = Ui.Block("In diesem Zeitraum wurde nichts verbraucht.", "Leise");
                leer.Width = ActualWidth;
                leer.TextAlignment = TextAlignment.Center;
                Setze(leer, 0, Oben + h / 2 - 10);
            }
            else
            {
                double schritt = Schritt(max), ende = Math.Ceiling(max / schritt - 1e-9) * schritt;
                bool kg = ende >= 1000;
                for (double v = 0; v <= ende + schritt / 2; v += schritt)
                {
                    double y = Oben + h - h * v / ende;
                    flaeche.Children.Add(new Line { X1 = Links, X2 = ActualWidth, Y1 = y, Y2 = y, Stroke = Ui.Pinsel("Rand"), StrokeThickness = 1, SnapsToDevicePixels = true });
                    var t = Ui.Block(v == 0 ? "0" : kg ? Text.Zahl(v / 1000) + " kg" : Text.Zahl(v) + " g", "Spalte");
                    t.Width = Links - 10;
                    t.TextAlignment = TextAlignment.Right;
                    Setze(t, 0, y - 8);
                }
                max = ende;
            }

            double platz = b / balken.Count, breite = Math.Min(52, platz * 0.7);
            for (int i = 0; i < balken.Count; i++)
            {
                int index = i;
                var x = balken[i];
                double hoehe = max > 0 && x.Gramm > 0 ? Math.Max(3, h * x.Gramm / max) : 0;
                var saeule = new Border
                {
                    Width = breite, Height = hoehe, VerticalAlignment = VerticalAlignment.Bottom,
                    CornerRadius = new CornerRadius(Math.Min(8, hoehe / 2), Math.Min(8, hoehe / 2), 0, 0),
                    Background = i == gewaehlt ? Ui.Pinsel("Primaer") : Ui.Pinsel("Saeule")
                };
                // Die ganze Spalte ist klickbar, damit auch kleine Werte gut zu treffen sind.
                var knopf = new Button
                {
                    Style = Ui.Stil("SpaltenKnopf"), Width = platz, Height = h, Content = saeule,
                    ToolTip = x.Lang + "\n" + Text.Gewicht(x.Gramm)
                };
                ToolTipService.SetInitialShowDelay(knopf, 100);
                Ui.Nenne(knopf, x.Lang + ": " + Text.Gewicht(x.Gramm));
                knopf.Click += (s, e) => { if (Ausgewaehlt != null) Ausgewaehlt(index); };
                Setze(knopf, Links + i * platz, Oben);

                var name = Ui.Block(x.Kurz, "Spalte");
                name.Width = platz;
                name.TextAlignment = TextAlignment.Center;
                if (i == gewaehlt) { name.Foreground = Ui.Pinsel("Schrift"); name.FontWeight = FontWeights.SemiBold; }
                Setze(name, Links + i * platz, Oben + h + 8);

                if (i == gewaehlt && x.Gramm > 0)
                {
                    var wert = Ui.Block(Text.Gewicht(x.Gramm), null);
                    wert.FontSize = 12.5;
                    wert.FontWeight = FontWeights.SemiBold;
                    wert.Width = 90;
                    wert.TextAlignment = TextAlignment.Center;
                    wert.IsHitTestVisible = false;
                    Setze(wert, Links + (i + 0.5) * platz - 45, Oben + h - hoehe - 20);
                }
            }
        }

        void Setze(UIElement e, double x, double y)
        {
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);
            flaeche.Children.Add(e);
        }
    }
}
