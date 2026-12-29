using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Filamentbestand
{
    /// <summary>
    /// Einführung beim ersten Start: erst die Sprache, dann je eine kurze Seite zu den Funktionen.
    /// Aus den Einstellungen lässt sie sich ohne die Sprachwahl noch einmal ansehen.
    /// </summary>
    public class Einfuehrung : Dialog
    {
        const double Breite = 540, BildHoehe = 168;

        class Seite
        {
            public string Titel, Text;
            public Func<UIElement> Inhalt;
        }

        readonly List<Seite> seiten = new List<Seite>();
        readonly StackPanel punkte = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly Button ueberspringen, zurueck, weiter;
        int nummer;

        /// <param name="setzeSprache">Bekommt true für Englisch und stellt sofort um; null lässt die Sprachwahl weg.</param>
        public Einfuehrung(Window besitzer, Action<bool> setzeSprache) : base(besitzer, "Willkommen bei SpoolKeeper", "", Breite)
        {
            if (setzeSprache != null) seiten.Add(new Seite { Titel = "Willkommen bei SpoolKeeper", Text = "Wähle deine Sprache · Choose your language", Inhalt = () => Sprachwahl(setzeSprache) });
            Neu("Grundfunktionen", "Im Reiter „Bestand“ siehst du, wie viele Spulen von jedem Filament da sind.", BildBestand,
                "plus", "Filament anlegen", "Rechts wählst du Hersteller, Material und Farbe. Neue Spulen eines vorhandenen Filaments trägst du genauso ein.",
                "haken", "Ist und Soll", "Ist sind die Spulen, die du hast. Soll ist die Menge, die du immer dahaben möchtest.",
                "minus", "Spule leer", "Ist eine Spule aufgebraucht, melde sie rechts als leer. So stimmen Bestand und Statistik.");
            Neu("Ordnung im Bestand", "So behältst du auch bei vielen Filamenten den Überblick.", BildOrdnung,
                "ordner", "Eigene Gruppen", "Über den Knopf „Gruppen“ sortierst du Filamente, wie du möchtest, z. B. nach Regal oder Auftrag.",
                "suche", "Suchen und filtern", "Filtere nach Hersteller, Material und Farbe. Sobald du Gruppen hast, geht es auch danach.",
                "tausch", "Alternativen", "Kann ein Filament ein anderes ersetzen? Dann setze beim Anlegen oder Bearbeiten den Haken „Alternative für“.");
            Neu("Fertige Produkte", "Hier hinterlegst du, welche Filamente in deinen Modellen stecken.", BildProdukt,
                "wuerfel", "Modell anlegen", "Mit Name, Bild und bis zu zwölf Filamenten, jeweils mit Bauteil und Gramm.",
                "drucker", "Druck buchen", "Gib an, wie oft du das Modell gedruckt hast. Der Verbrauch geht dann in die Statistik.",
                "spule", "Spulen zählen getrennt", "Die Spulenzahl ändert sich erst, wenn du eine Spule als leer meldest. Doppelt gezählt wird dabei nichts.");
            Neu("Statistik", "Hier siehst du, wie viel Filament du verbrauchst.", BildStatistik,
                "suche", "Zeitraum wählen", "Zeigt den Verbrauch nach Woche, Monat oder Jahr. Ein Klick auf eine Säule zeigt mehr dazu.",
                "spule", "Aufteilung ansehen", "Du siehst, was am meisten verbraucht wurde, auch nur für ein Material oder eine Gruppe. Darunter stehen die Top 5 der letzten 30 Tage.",
                "zurueck", "Rückgängig machen", "Vertippt? Unter „Letzte Buchungen“ nimmst du die jeweils neueste Buchung zurück.");
            Neu("Hinweise", "Aktuelle und erledigte Hinweise findest du im Reiter „Hinweise“.", BildHinweise,
                "Rot", "Unter Soll", "Es sind weniger Spulen da, als du haben möchtest.",
                "Gelb", "Bald leer", "Bei deinem aktuellen Verbrauch ist das Filament in wenigen Tagen aufgebraucht.",
                "Gruen", "Mit Alternativen gedeckt", "Es sind weniger Spulen da als gewünscht, aber zusammen mit den Alternativen reicht es.");
            Neu("Verbrauchsprognosen", "SpoolKeeper schätzt, wie lange ein Filament noch reicht.", BildPrognose,
                "spule", "So wird gerechnet", "Der Rest wird durch deinen Verbrauch pro Tag geteilt. Voreingestellt zählen dafür die letzten 30 Tage.",
                "drucker", "Regelmäßig buchen", "Die Schätzung entsteht aus gebuchten Drucken und leeren Spulen. Je vollständiger du buchst, desto genauer wird sie.",
                "regler", "Grenzen anpassen", "Voreingestellt warnt SpoolKeeper bei weniger als 7 Tagen. Diese Grenze und den Zeitraum änderst du in den Einstellungen.");
            Neu("Small Mode", "Schnell buchen und Hinweise sehen, während du etwas anderes machst.", BildKlein,
                "klein", "Ein- und ausklappen", "Der Knopf „Small Mode“ oben rechts klappt das Fenster ein. Die Spule oben in der Leiste öffnet es wieder.",
                "runter", "Symbol neben der Uhr", "Im Small Mode findest du SpoolKeeper dort statt in der Taskleiste.",
                "regler", "Einstellungen", "Dort findest du Dark Mode, Start mit Windows und auch diese Einführung wieder.");

            ueberspringen = Ui.Knopf("Überspringen", "KnopfUmriss", (s, e) => Close());
            ueberspringen.HorizontalAlignment = HorizontalAlignment.Left;
            zurueck = Ui.Knopf("Zurück", "KnopfUmriss", (s, e) => Zeige(nummer - 1));
            weiter = Ui.Knopf("Weiter", "Knopf", (s, e) => { if (nummer < seiten.Count - 1) Zeige(nummer + 1); else Close(); });
            weiter.MinWidth = 100;
            weiter.Margin = new Thickness(8, 0, 0, 0);
            weiter.IsDefault = true;
            foreach (var seite in seiten) punkte.Children.Add(new Ellipse { Width = 7, Height = 7, Margin = new Thickness(3, 0, 3, 0) });
            Knoepfe.Children.Add(new Grid
            {
                Width = Breite - 50, // ohne Rand und Innenabstand der Karte
                Children = { ueberspringen, punkte, new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { zurueck, weiter } } }
            });
            Inhalt.MinHeight = BildHoehe + 18 + 3 * 54 + 2 * 14; // alle Seiten gleich hoch, damit beim Blättern nichts springt
            Loaded += (s, e) => weiter.Focus();
            Zeige(0);
        }

        /// <param name="punkte">Je Punkt Symbol oder Ampelfarbe, Überschrift und Text.</param>
        void Neu(string titel, string text, Func<UIElement> bild, params string[] punkte)
        {
            seiten.Add(new Seite { Titel = titel, Text = text, Inhalt = () => Erklaerung(bild(), punkte) });
        }

        void Zeige(int neu)
        {
            nummer = neu;
            var s = seiten[neu];
            Ui.Uebersetze(this, TitleProperty, s.Titel);
            Ui.Uebersetze(Titel, TextBlock.TextProperty, s.Titel);
            Ui.Uebersetze(Beschreibung, TextBlock.TextProperty, s.Text);
            Inhalt.Children.Clear();
            Inhalt.Children.Add(s.Inhalt());
            for (int i = 0; i < seiten.Count; i++) ((Ellipse)punkte.Children[i]).Fill = Ui.Pinsel(i == neu ? "Primaer" : "RandStark");
            bool letzte = neu == seiten.Count - 1;
            zurueck.Visibility = neu == 0 ? Visibility.Collapsed : Visibility.Visible;
            ueberspringen.Visibility = letzte ? Visibility.Hidden : Visibility.Visible;
            Ui.Uebersetze(weiter, ContentControl.ContentProperty, letzte ? "Loslegen" : "Weiter");
            if (neu == 0 && zurueck.IsKeyboardFocused) weiter.Focus();
        }

        // ---------- Seiten ----------

        static UIElement Sprachwahl(Action<bool> setze)
        {
            var zeichen = new Border
            {
                Width = 84, Height = 84, CornerRadius = new CornerRadius(24), Background = Ui.Pinsel("Primaer"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Child = new Symbol { Art = "spule", Width = 44, Height = 44, Foreground = Ui.Pinsel("PrimaerSchrift") }
            };
            var feld = new UniformGrid { Columns = 2, Margin = new Thickness(-6, 18, -6, 0) };
            foreach (bool englisch in new[] { false, true })
            {
                bool wert = englisch;
                var wahl = new RadioButton { Style = Ui.Stil("WahlKarte"), Content = englisch ? "English" : "Deutsch", IsChecked = Sprache.Englisch == englisch, Margin = new Thickness(6, 0, 6, 0) };
                wahl.Checked += (s, e) => setze(wert);
                feld.Children.Add(wahl);
            }
            var text = Ui.Block("Danach folgen sieben kurze Seiten zu den wichtigsten Funktionen. Du kannst sie jederzeit überspringen.", "Leise");
            text.Margin = new Thickness(0, 16, 0, 0);
            return new StackPanel { Children = { Bildflaeche(zeichen), feld, text } };
        }

        static UIElement Erklaerung(UIElement bild, string[] punkte)
        {
            var alles = new StackPanel { Children = { Bildflaeche(bild) } };
            for (int i = 0; i < punkte.Length; i += 3)
            {
                Ampel stufe;
                bool ampel = Enum.TryParse(punkte[i], out stufe);
                var kachel = new Border
                {
                    Width = 34, Height = 34, CornerRadius = new CornerRadius(10), Background = Ui.Pinsel("Gedaempft"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 12, 0),
                    Child = ampel ? new Ellipse { Width = 13, Height = 13, Fill = Ui.AmpelPinsel(stufe) } : (UIElement)new Symbol { Art = punkte[i], Width = 17, Height = 17 }
                };
                var titel = Ui.Block(punkte[i + 1], null);
                titel.FontSize = 14;
                titel.FontWeight = FontWeights.SemiBold;
                var texte = new StackPanel { Children = { titel, Ui.Block(punkte[i + 2], "Leise") } };
                alles.Children.Add(new DockPanel { Margin = new Thickness(0, i == 0 ? 18 : 14, 0, 0), MinHeight = 54, Children = { kachel, texte } });
            }
            return alles;
        }

        // ---------- Beispielbilder ----------

        /// <summary>Nur zum Ansehen: nicht anklickbar und auch mit der Tabulatortaste nicht erreichbar.</summary>
        static Border Bildflaeche(UIElement bild)
        {
            var flaeche = new Border { Background = Ui.Pinsel("Gedaempft"), CornerRadius = new CornerRadius(16), Height = BildHoehe, Padding = new Thickness(20, 0, 20, 0), IsHitTestVisible = false, Child = bild };
            KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.None);
            return flaeche;
        }

        static Border Karte(UIElement inhalt)
        {
            return new Border
            {
                Background = Ui.Pinsel("Karte"), BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16, 12, 16, 12), VerticalAlignment = VerticalAlignment.Center, Child = inhalt
            };
        }

        static TextBlock Fett(string text, double groesse)
        {
            return new TextBlock { Text = text, FontSize = groesse, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        }

        static StackPanel Wert(string name, string wert)
        {
            var kopf = Ui.Block(name, "Leise");
            kopf.TextAlignment = TextAlignment.Center;
            var zahl = Fett(wert, 17);
            zahl.TextAlignment = TextAlignment.Center;
            return new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { kopf, zahl } };
        }

        static Filament Beispiel(string hersteller, string bezeichnung, string farbe, int ist, int soll)
        {
            return new Filament { Hersteller = hersteller, Material = "PLA", Bezeichnung = bezeichnung, Farbe = farbe, SpulengewichtG = 1000, Ist = ist, Soll = soll };
        }

        static UIElement BildBestand()
        {
            var f = Beispiel("Bambu Lab", "PLA Matte", "#F97316", 1, 2);
            var zeile = new DockPanel();
            var marke = new Border
            {
                CornerRadius = new CornerRadius(11), Height = 24, Padding = new Thickness(9, 0, 9, 0), BorderThickness = new Thickness(1), BorderBrush = Ui.Pinsel("Rand"), VerticalAlignment = VerticalAlignment.Center,
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center,
                    Children = { Ui.AmpelPunkt(Ampel.Rot), Fett(Text.Anzahl(1, "{0} fehlt", "{0} fehlen"), 12) }
                }
            };
            var soll = Wert("Soll", "2");
            soll.Margin = new Thickness(26, 0, 26, 0);
            foreach (var e in new FrameworkElement[] { marke, soll, Wert("Ist", "1") }) { DockPanel.SetDock(e, Dock.Right); zeile.Children.Add(e); }
            var punkt = Ui.Punkt(f.Farbe, 30);
            punkt.Margin = new Thickness(0, 0, 12, 0);
            zeile.Children.Add(punkt);
            zeile.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Fett(f.Name, 14), Ui.Block(Farben.Name(f.Farbe) + " · " + Text.Gewicht(f.SpulengewichtG), "Leise") } });
            return Karte(zeile);
        }

        static Border Pille(params UIElement[] inhalt)
        {
            var reihe = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (var e in inhalt) reihe.Children.Add(e);
            reihe.Children.Add(new Symbol { Art = "runter", Width = 14, Height = 14, Foreground = Ui.Pinsel("SchriftLeise"), Margin = new Thickness(8, 0, 0, 0) });
            return new Border
            {
                CornerRadius = new CornerRadius(15), Height = 30, Padding = new Thickness(12, 0, 10, 0), Margin = new Thickness(0, 0, 8, 0),
                Background = Ui.Pinsel("Karte"), BorderBrush = Ui.Pinsel("Rand"), BorderThickness = new Thickness(1), Child = reihe
            };
        }

        static UIElement BildOrdnung()
        {
            var original = Beispiel("Bambu Lab", "PLA Matte", "#F97316", 1, 2);
            var f = Beispiel("Sunlu", "PLA Meta", "#F97316", 2, 1);
            string gruppe = Sprache.T("Regal 1");
            var farbe = Ui.Punkt(f.Farbe, 13);
            farbe.Margin = new Thickness(0, 0, 7, 0);
            var filter = new StackPanel
            {
                Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10),
                Children = { Pille(Ui.Block("Alle Materialien", null)), Pille(farbe, Ui.Block(Farben.Name(f.Farbe), null)), Pille(Ui.Block(gruppe, null)) }
            };
            var punkt = Ui.Punkt(f.Farbe, 30);
            punkt.Margin = new Thickness(0, 0, 12, 0);
            var texte = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    Fett(f.Name, 14), Ui.Block(f.Material + " · " + Farben.Name(f.Farbe) + " · " + gruppe, "Leise"),
                    Ui.Block(Sprache.T("Alternative für {0}", Text.MitFarbe(original)), "Leise")
                }
            };
            return new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { filter, Karte(new DockPanel { Children = { punkt, texte } }) } };
        }

        static UIElement BildProdukt()
        {
            var knopf = new Border
            {
                CornerRadius = new CornerRadius(16), Height = 32, Padding = new Thickness(13, 0, 13, 0), BorderThickness = new Thickness(1), BorderBrush = Ui.Pinsel("Rand"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0),
                Child = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { new Symbol { Art = "drucker", Width = 15, Height = 15, Margin = new Thickness(0, 0, 7, 0) }, Fett(Sprache.T("Druck buchen"), 13) } }
            };
            DockPanel.SetDock(knopf, Dock.Right);
            var bild = new Border { Width = 92, Height = 92, CornerRadius = new CornerRadius(12), Background = Ui.Pinsel("Gedaempft"), Margin = new Thickness(0, 0, 16, 0), Child = new Symbol { Art = "wuerfel", Width = 34, Height = 34 } };
            var name = Fett(Sprache.T("Tischlampe Mond"), 14.5);
            name.Margin = new Thickness(0, 0, 0, 6);
            var texte = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { name } };
            foreach (var teil in new[] { new { Name = "Hauptkörper", Farbe = "#FFFFFF", G = 148 }, new { Name = "Bodenplatte", Farbe = "#1A1A1A", G = 56 } })
            {
                var punkt = Ui.Punkt(teil.Farbe, 14);
                punkt.Margin = new Thickness(0, 0, 8, 0);
                var gramm = Ui.Block(Text.Gewicht(teil.G), "Leise");
                DockPanel.SetDock(gramm, Dock.Right);
                texte.Children.Add(new DockPanel { Margin = new Thickness(0, 3, 0, 3), Children = { gramm, punkt, Ui.Block(teil.Name, null) } });
            }
            return Karte(new DockPanel { Children = { knopf, bild, texte } });
        }

        static UIElement BildStatistik()
        {
            var gramm = new double[] { 420, 910, 640, 1180, 760, 1420 };
            var diagramm = new Diagramm { Margin = new Thickness(0, 6, 0, 8) };
            diagramm.Setze(gramm.Select((g, i) =>
            {
                string monat = new DateTime(2026, i + 1, 1).ToString("MMM", Sprache.Kultur);
                return new Balken { Kurz = monat, Lang = monat, Gramm = g };
            }).ToList(), gramm.Length - 1);
            return diagramm;
        }

        static UIElement BildHinweise()
        {
            var liste = new StackPanel();
            WarnDialog.Fuelle(liste, new List<Warnung>
            {
                new Warnung { F = Beispiel("Bambu Lab", "PLA Matte", "#F97316", 1, 2) },
                new Warnung { F = Beispiel("Prusament", "PLA", "#2563EB", 1, 1), Leerlauf = new Prognose { RestG = 480, ProTagG = 80 } },
                new Warnung { F = Beispiel("eSUN", "PLA+", "#22A045", 1, 2), Alternativen = { Beispiel("Sunlu", "PLA", "#22A045", 2, 1) } }
            });
            // Die Karte hat schon einen Rand, oben und unten wären die Trennlinien doppelt.
            for (int i = 0; i < liste.Children.Count; i++) ((Border)liste.Children[i]).BorderThickness = new Thickness(0, i == 0 ? 0 : 1, 0, 0);
            var karte = Karte(liste);
            karte.Padding = new Thickness(16, 0, 16, 0);
            karte.LayoutTransform = new ScaleTransform(0.77, 0.77); // drei Zeilen passen sonst nicht in die Bildfläche
            return karte;
        }

        static UIElement BildPrognose()
        {
            var reihe = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            var teile = new[] { Wert("Rest", Text.Gewicht(480)), Wert("Verbrauch pro Tag", Text.Gewicht(80)), Wert("Reicht noch", Text.Anzahl(6, "{0} Tag", "{0} Tage")) };
            for (int i = 0; i < teile.Length; i++)
            {
                if (i > 0)
                {
                    var zeichen = Fett(i == 1 ? "÷" : "=", 18);
                    zeichen.Foreground = Ui.Pinsel("SchriftLeise");
                    zeichen.Margin = new Thickness(12, 0, 12, 0);
                    reihe.Children.Add(zeichen);
                }
                var karte = Karte(teile[i]);
                karte.MinWidth = 112;
                if (i == 2) karte.BorderBrush = Ui.Pinsel("Warnung");
                reihe.Children.Add(karte);
            }
            return reihe;
        }

        static UIElement BildKlein()
        {
            var leiste = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, LayoutTransform = new ScaleTransform(0.76, 0.76) };
            foreach (string art in new[] { "spule", "plus", "minus", "glocke" })
            {
                var knopf = new Button { Style = Ui.Stil("LeistenKnopf"), Content = new Symbol { Art = art, Width = 18, Height = 18 }, Margin = new Thickness(0, leiste.Children.Count == 0 ? 0 : 8, 0, 0) };
                if (art == "spule") knopf.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
                if (art != "glocke") { leiste.Children.Add(knopf); continue; }
                var zahl = new Border
                {
                    Background = Ui.AmpelPinsel(Ampel.Rot), CornerRadius = new CornerRadius(8.5), Height = 17, MinWidth = 17,
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, -4, 0),
                    Child = new TextBlock { Text = "2", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Ui.Pinsel("LeisteSchrift"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                leiste.Children.Add(new Grid { Children = { knopf, zahl } });
            }
            return leiste;
        }
    }
}