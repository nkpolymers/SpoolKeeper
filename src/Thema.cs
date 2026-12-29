using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Media;

namespace Filamentbestand
{
    /// <summary>
    /// Farben für hell und dunkel. Die Pinsel in Theme.xaml sind an diese Werte gebunden,
    /// deshalb wechselt beim Umschalten alles sofort die Farbe, auch offene Fenster.
    /// </summary>
    public class Thema : INotifyPropertyChanged
    {
        public static readonly Thema Aktuell = new Thema();

        // Name, hell, dunkel; nach shadcn/ui "neutral"
        static readonly Dictionary<string, Color[]> Farbtafel = new[]
        {
            "Hintergrund F5F5F5 0A0A0A",
            "Karte FFFFFF 171717",
            "Rand E5E5E5 2E2E2E",
            "RandStark D4D4D4 454545",
            "Gedaempft F5F5F5 262626",
            "Eingabe F0F0F0 262626",
            "Schwebe EBEBEB 303030",
            "Schrift 0A0A0A FAFAFA",
            "SchriftLeise 6B6B6B A1A1A1",
            "SymbolFarbe 404040 D4D4D4",
            "Blass A3A3A3 5C5C5C",
            "Primaer 171717 E5E5E5",
            "PrimaerHell 363636 CFCFCF",
            "PrimaerSchrift FAFAFA 171717",
            "Fehler C81E1E F87171",
            "FehlerHell A81818 EF5F5F",
            "Warnung EAB308 EAB308",
            "AmpelRot DC2626 DC2626",
            "AmpelGruen 16A34A 22C55E",
            "Ring 8A8A8A 737373",
            "Markierung 737373 8A8A8A",
            "UmschalterGrund EBEBEB 262626",
            "UmschalterAktiv FFFFFF 404040",
            "Saeule B8B8B8 525252",
            "SpaltenSchwebe 0A000000 12FFFFFF",
            "PunktRand 33000000 52FFFFFF",
            // Die Small-Mode-Leiste liegt auf dem Desktop und sieht in beiden Modi gleich aus.
            "Leiste 171717 171717",
            "LeisteHell 363636 363636",
            "LeisteSchrift FAFAFA FAFAFA",
            "LeisteAktiv FFFFFF FFFFFF",
            "LeisteAktivSchrift 0A0A0A 0A0A0A"
        }.Select(z => z.Split(' ')).ToDictionary(z => z[0], z => z.Skip(1).Select(h => (Color)ColorConverter.ConvertFromString("#" + h)).ToArray());

        bool dunkel;

        public event PropertyChangedEventHandler PropertyChanged;

        public Color this[string name] { get { return Farbtafel[name][dunkel ? 1 : 0]; } }

        public bool Dunkel
        {
            get { return dunkel; }
            set
            {
                if (dunkel == value) return;
                dunkel = value;
                if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Item[]"));
            }
        }
    }
}