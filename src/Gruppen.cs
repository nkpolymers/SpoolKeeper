using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Filamentbestand
{
    /// <summary>Übersicht aller Gruppen; Änderungen gelten sofort.</summary>
    public class GruppenDialog : Dialog
    {
        readonly Lager lager;
        readonly Action geaendert;

        /// <param name="geaendert">Speichert und zeigt den neuen Stand im Hauptfenster.</param>
        public GruppenDialog(Window besitzer, Lager lager, Action geaendert)
            : base(besitzer, "Gruppen", "Ordne deine Filamente, wie du möchtest, z. B. nach Regal oder Auftrag. Ein Filament kann in mehreren Gruppen sein.", 440)
        {
            this.lager = lager;
            this.geaendert = geaendert;
            FuegeKnopf("Neue Gruppe", "KnopfUmriss", () => Bearbeite(null));
            FuegeKnopf("Fertig", "Knopf", Close).IsDefault = true;
            SizeChanged += (s, e) => Platz.HalteImBild(this);
            Zeige();
        }

        void Zeige()
        {
            Inhalt.Children.Clear();
            var alle = lager.Gruppen();
            if (alle.Count == 0) Inhalt.Children.Add(Ui.Block("Noch keine Gruppen angelegt.", "Leise"));
            foreach (var g in alle)
            {
                var gruppe = g;
                var filamente = lager.Daten.Filamente.Where(f => gruppe.FilamentIds.Contains(f.Id)).ToList();
                var knoepfe = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                knoepfe.Children.Add(Ui.SymbolKnopf("stift", "Gruppe bearbeiten", (s, e) => Bearbeite(gruppe)));
                knoepfe.Children.Add(Ui.SymbolKnopf("korb", "Gruppe löschen", (s, e) => Loesche(gruppe)));
                DockPanel.SetDock(knoepfe, Dock.Right);
                // Den Namen direkt setzen: Ui.Block würde ihn übersetzen, wenn er zufällig wie ein Text der Oberfläche lautet.
                var texte = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = gruppe.Name, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = gruppe.Name },
                        new TextBlock { Text = Text.Anzahl(filamente.Count, "{0} Filament", "{0} Filamente") + " · " + Text.Spulen(filamente.Sum(f => f.Ist)), Style = Ui.Stil("Leise") }
                    }
                };
                Inhalt.Children.Add(new Border
                {
                    BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 9, 0, 9),
                    Child = new DockPanel { Children = { knoepfe, texte } }
                });
            }
        }

        void Bearbeite(Gruppe g)
        {
            var d = new GruppeDialog(this, lager, g);
            if (!d.Zeigen()) return;
            if (g == null) lager.Daten.Gruppen.Add(g = new Gruppe());
            g.Name = d.GruppenName;
            g.FilamentIds = d.FilamentIds;
            geaendert();
            Zeige();
        }

        void Loesche(Gruppe g)
        {
            if (!Frage(this, "Gruppe löschen?", Sprache.T("Die Gruppe \"{0}\" wird gelöscht. Die Filamente darin bleiben im Bestand.", g.Name), "Löschen", true)) return;
            lager.Daten.Gruppen.Remove(g);
            geaendert();
            Zeige();
        }
    }

    /// <summary>Name einer Gruppe und die Filamente darin.</summary>
    public class GruppeDialog : Dialog
    {
        public string GruppenName { get; private set; }
        public List<string> FilamentIds { get; private set; }

        public GruppeDialog(Window besitzer, Lager lager, Gruppe g)
            : base(besitzer, g == null ? "Neue Gruppe" : "Gruppe bearbeiten", null, 440)
        {
            var name = new TextBox { MaxLength = Gruppe.MaxName, Text = g == null ? "" : g.Name };
            Ui.SetPlatzhalter(name, "z. B. Regal 1");
            Ui.Nenne(name, "Name der Gruppe");
            Inhalt.Children.Add(Ui.Block("Name der Gruppe", "Feldname"));
            Inhalt.Children.Add(name);

            var titel = Ui.Block("Filamente in dieser Gruppe", "Feldname");
            titel.Margin = new Thickness(0, 16, 0, 6);
            Inhalt.Children.Add(titel);
            var wahl = new Dictionary<string, CheckBox>();
            var liste = new StackPanel();
            foreach (var f in lager.Sortiert())
            {
                var z = new FilamentZeile(f, null);
                var punkt = Ui.Punkt(f.Farbe, 22);
                punkt.Margin = new Thickness(0, 0, 11, 0);
                var feld = new CheckBox
                {
                    Style = Ui.Stil("ZeilenWahl"), IsChecked = g != null && g.FilamentIds.Contains(f.Id),
                    Content = new DockPanel
                    {
                        Children =
                        {
                            punkt,
                            new StackPanel
                            {
                                Children =
                                {
                                    new TextBlock { Text = z.Name, FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis },
                                    new TextBlock { Text = z.Detail, Style = Ui.Stil("Leise") }
                                }
                            }
                        }
                    }
                };
                System.Windows.Automation.AutomationProperties.SetName(feld, z.ToString());
                wahl[f.Id] = feld;
                liste.Children.Add(feld);
            }
            if (wahl.Count == 0) Inhalt.Children.Add(Ui.Block("Noch keine Filamente angelegt", "Leise"));
            else Inhalt.Children.Add(new ScrollViewer { Content = liste, MaxHeight = 330, Margin = new Thickness(-8, 0, -8, 0), Padding = new Thickness(0, 0, 8, 0) });

            var fehler = Ui.Block("", "FehlerText");
            fehler.Margin = new Thickness(0, 12, 0, 0);
            Inhalt.Children.Add(fehler);
            name.TextChanged += (s, e) => fehler.Text = "";

            FuegeKnopf("Abbrechen", "KnopfUmriss", Close);
            FuegeKnopf("Speichern", "Knopf", () =>
            {
                string n = name.Text.Trim();
                fehler.Text = n == "" ? Sprache.T("Bitte einen Namen für die Gruppe eingeben.") : lager.GruppeGibtEs(n, g) ? Sprache.T("Eine Gruppe mit diesem Namen gibt es schon.") : "";
                if (fehler.Text != "") { name.Focus(); return; }
                GruppenName = n;
                FilamentIds = wahl.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToList();
                DialogResult = true;
            }).IsDefault = true;
            Loaded += (s, e) => { if (g == null) name.Focus(); };
        }
    }
}