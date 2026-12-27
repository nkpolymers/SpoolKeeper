using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Filamentbestand
{
    /// <summary>Über das Programm: Version, Autor, Kontakt, Quellcode und Trinkgeld.</summary>
    public class UeberDialog : Dialog
    {
        const string GitHub = "https://github.com/nkpolymers/SpoolKeeper", Mail = "info@nkpolymers.de";

        public UeberDialog(Window besitzer) : base(besitzer, "Über SpoolKeeper", null, 460)
        {
            var version = new TextBlock { Text = Sprache.T("Version") + " " + Ausgabe.Nummer, Style = Ui.Stil("Leise") };
            var zeichen = new Border
            {
                Width = 52, Height = 52, CornerRadius = new CornerRadius(15), Background = Ui.Pinsel("Primaer"), Margin = new Thickness(0, 0, 14, 0),
                Child = new Symbol { Art = "spule", Width = 28, Height = 28, Foreground = Ui.Pinsel("PrimaerSchrift") }
            };
            Inhalt.Children.Add(new DockPanel
            {
                Margin = new Thickness(0, 0, 0, 6),
                Children = { zeichen, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = "SpoolKeeper", Style = Ui.Stil("H1") }, version } } }
            });
            Zeile("person", "Autor", "Nils T.", null, null);
            Zeile("github", "Quellcode auf GitHub", GitHub.Substring("https://".Length), "Öffnen", () => Oeffne(GitHub));
            Zeile("brief", "Fehler oder Wünsche melden", Mail, "E-Mail schreiben", () => Oeffne("mailto:" + Mail + "?subject=" + Uri.EscapeDataString("SpoolKeeper " + Ausgabe.Nummer)));
            Zeile("code", "Programmiert mit Claude", null, null, null);
            Inhalt.Children.Add(Unterstuetzen());
            FuegeKnopf("Schließen", "Knopf", Close).IsDefault = true;
        }

        /// <summary>Nur der Code, kein Knopf: Am PC leitet PayPal die Adresse bloß auf Werbung für die App um.</summary>
        UIElement Unterstuetzen()
        {
            var code = new Image { Source = Ui.LadeEingebettet("paypal-qr.png"), Width = 176, Height = 176 };
            RenderOptions.SetBitmapScalingMode(code, BitmapScalingMode.HighQuality);
            Ui.Nenne(code, "QR-Code für ein Trinkgeld über PayPal");
            // Auch im Dark Mode auf Weiß, sonst erkennen viele Kameras den Code nicht.
            var tafel = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(14), Padding = new Thickness(8), Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center, Child = code };
            var titel = Ui.Block("Meine Arbeit unterstützen", null);
            titel.FontSize = 14;
            titel.FontWeight = FontWeights.SemiBold;
            var text = Ui.Block("Dir gefällt SpoolKeeper und du möchtest meine Arbeit unterstützen? Dann freue ich mich über ein Trinkgeld. Scanne einfach den Code mit der PayPal-App.", "Leise");
            text.Margin = new Thickness(0, 4, 0, 0);
            return new Border
            {
                Background = Ui.Pinsel("Gedaempft"), CornerRadius = new CornerRadius(16), Padding = new Thickness(14), Margin = new Thickness(0, 20, 0, 0),
                Child = new DockPanel { Children = { tafel, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { titel, text } } } }
            };
        }

        void Zeile(string art, string titel, string text, string knopf, Action klick)
        {
            var zeile = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
            zeile.Children.Add(new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(11), Background = Ui.Pinsel("Gedaempft"), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new Symbol { Art = art, Width = 17, Height = 17 }
            });
            if (knopf != null)
            {
                var b = Ui.Knopf(knopf, "KnopfUmriss", (s, e) => klick());
                b.VerticalAlignment = VerticalAlignment.Center;
                b.Margin = new Thickness(12, 0, 0, 0);
                DockPanel.SetDock(b, Dock.Right);
                zeile.Children.Add(b);
            }
            var kopf = Ui.Block(titel, null);
            kopf.FontSize = 14;
            kopf.FontWeight = FontWeights.SemiBold;
            kopf.TextWrapping = TextWrapping.Wrap;
            var texte = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { kopf } };
            if (text != null) texte.Children.Add(new TextBlock { Text = text, Style = Ui.Stil("Leise") });
            zeile.Children.Add(texte);
            Inhalt.Children.Add(zeile);
        }

        /// <summary>Öffnet Browser oder Mailprogramm; gibt es keins, steht die Adresse zum Abschreiben in der Meldung.</summary>
        void Oeffne(string ziel)
        {
            try { using (Process.Start(new ProcessStartInfo(ziel) { UseShellExecute = true })) { } }
            catch (Win32Exception) { Hinweis(this, "Lässt sich nicht öffnen", Sprache.T("Windows hat dafür kein passendes Programm gefunden. Die Adresse lautet: {0}", ziel == GitHub ? GitHub : Mail)); }
        }
    }
}