using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Filamentbestand
{
    /// <summary>Übersicht der selbst benannten Farben; Änderungen gelten sofort. Angelegt werden sie in der Farbauswahl.</summary>
    public class FarbenDialog : Dialog
    {
        readonly Lager lager;

        public FarbenDialog(Window besitzer, Lager lager)
            : base(besitzer, "Eigene Farben", "Diese Farben stehen dir in der Farbauswahl zusätzlich zur Verfügung.", 400)
        {
            this.lager = lager;
            FuegeKnopf("Fertig", "Knopf", Close).IsDefault = true;
            SizeChanged += (s, e) => Platz.HalteImBild(this);
            Zeige();
        }

        void Zeige()
        {
            Inhalt.Children.Clear();
            if (lager.Daten.EigeneFarben.Count == 0) Inhalt.Children.Add(Ui.Block("Noch keine eigenen Farben angelegt.", "Leise"));
            foreach (var f in lager.Daten.EigeneFarben)
            {
                var farbe = f;
                int anzahl = lager.Daten.Filamente.Count(x => Farben.Normal(x.Farbe) == farbe.Hex);
                var knoepfe = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                knoepfe.Children.Add(Ui.SymbolKnopf("stift", "Farbe umbenennen", (s, e) => { if (new FarbeDialog(this, lager, farbe).Zeigen()) Zeige(); }));
                knoepfe.Children.Add(Ui.SymbolKnopf("korb", "Farbe löschen", (s, e) => Loesche(farbe)));
                DockPanel.SetDock(knoepfe, Dock.Right);
                var punkt = Ui.Punkt(farbe.Hex, 28);
                punkt.Margin = new Thickness(0, 0, 12, 0);
                // Den Namen direkt setzen: Ui.Block würde ihn übersetzen, wenn er zufällig wie ein Text der Oberfläche lautet.
                var texte = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = farbe.Name, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = farbe.Name },
                        new TextBlock { Text = farbe.Hex + " · " + Text.Anzahl(anzahl, "{0} Filament", "{0} Filamente"), Style = Ui.Stil("Leise") }
                    }
                };
                Inhalt.Children.Add(new Border
                {
                    BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 9, 0, 9),
                    Child = new DockPanel { Children = { knoepfe, punkt, texte } }
                });
            }
        }

        void Loesche(BenannteFarbe f)
        {
            if (!Frage(this, "Farbe löschen?", Sprache.T("\"{0}\" wird aus der Palette entfernt. Filamente behalten ihren Farbton, heißen dann aber nach der ähnlichsten Standardfarbe.", f.Name), "Löschen", true)) return;
            lager.LoescheFarbe(f);
            Zeige();
        }
    }

    /// <summary>Neuer Name für eine eigene Farbe.</summary>
    public class FarbeDialog : Dialog
    {
        public FarbeDialog(Window besitzer, Lager lager, BenannteFarbe f) : base(besitzer, "Farbe umbenennen", null, 360)
        {
            var name = new TextBox { MaxLength = BenannteFarbe.MaxName, Text = f.Name };
            Ui.Nenne(name, "Name der Farbe");
            var fehler = Ui.Block("", "FehlerText");
            fehler.Margin = new Thickness(0, 12, 0, 0);
            name.TextChanged += (s, e) => fehler.Text = "";
            Inhalt.Children.Add(Ui.Block("Name der Farbe", "Feldname"));
            Inhalt.Children.Add(name);
            Inhalt.Children.Add(fehler);
            FuegeKnopf("Abbrechen", "KnopfUmriss", Close);
            FuegeKnopf("Speichern", "Knopf", () =>
            {
                fehler.Text = lager.FarbFehler(name.Text, f.Hex, f);
                if (fehler.Text != "") { name.Focus(); return; }
                lager.BenenneFarbe(f, name.Text);
                DialogResult = true;
            }).IsDefault = true;
            Loaded += (s, e) => { name.Focus(); name.SelectAll(); };
        }
    }
}