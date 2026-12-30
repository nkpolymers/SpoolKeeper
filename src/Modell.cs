using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Xml;

namespace Filamentbestand
{
    [DataContract(Namespace = "")]
    public class Filament
    {
        [DataMember(Order = 1)] public string Id { get; set; }
        [DataMember(Order = 2)] public string Hersteller { get; set; }
        [DataMember(Order = 3)] public string Material { get; set; }
        [DataMember(Order = 4)] public string Bezeichnung { get; set; }
        [DataMember(Order = 5)] public double SpulengewichtG { get; set; }
        [DataMember(Order = 6)] public string Farbe { get; set; }
        /// <summary>Vorhandene Spulen.</summary>
        [DataMember(Order = 7)] public int Ist { get; set; }
        /// <summary>Gewünschter Mindestbestand in Spulen.</summary>
        [DataMember(Order = 8)] public int Soll { get; set; }
        /// <summary>
        /// Gramm, die über Drucke bereits als Verbrauch gebucht sind, deren Spule aber noch
        /// nicht als leer gemeldet wurde. Verhindert, dass Verbrauch doppelt gezählt wird.
        /// </summary>
        [DataMember(Order = 9)] public double GebuchtG { get; set; }
        /// <summary>Id des Filaments, das dieses ersetzen kann; sonst null. Mengen werden trotzdem getrennt gezählt.</summary>
        [DataMember(Order = 10, EmitDefaultValue = false)] public string AlternativeFuerId { get; set; }

        public Filament()
        {
            Id = Guid.NewGuid().ToString("N");
        }

        public string Name
        {
            get
            {
                string b = string.IsNullOrEmpty(Bezeichnung) ? Material : Bezeichnung;
                // "Prusament PLA" trägt den Hersteller schon im Namen.
                return (b + " ").StartsWith(Hersteller + " ", StringComparison.CurrentCultureIgnoreCase) ? b : Hersteller + " " + b;
            }
        }

        public int Fehlend { get { return Math.Max(0, Soll - Ist); } }

        public double VerfuegbarG { get { return Math.Max(0, Ist * SpulengewichtG - GebuchtG); } }
    }

    /// <summary>Frei benannte Gruppe. Ein Filament kann in beliebig vielen Gruppen sein.</summary>
    [DataContract(Namespace = "")]
    public class Gruppe
    {
        public const int MaxName = 40;

        [DataMember(Order = 1)] public string Id { get; set; }
        [DataMember(Order = 2)] public string Name { get; set; }
        [DataMember(Order = 3)] public List<string> FilamentIds { get; set; }

        public Gruppe()
        {
            Id = Guid.NewGuid().ToString("N");
            FilamentIds = new List<string>();
        }

        [OnDeserialized]
        void NachLaden(StreamingContext c)
        {
            if (FilamentIds == null) FilamentIds = new List<string>();
        }
    }

    [DataContract(Namespace = "")]
    public class ProduktMaterial
    {
        [DataMember(Order = 1)] public string FilamentId { get; set; }
        [DataMember(Order = 2)] public string Bauteil { get; set; }
        [DataMember(Order = 3)] public double Gramm { get; set; }
    }

    [DataContract(Namespace = "")]
    public class Produkt
    {
        public const int MaxMaterialien = 12;

        [DataMember(Order = 1)] public string Id { get; set; }
        [DataMember(Order = 2)] public string Name { get; set; }
        /// <summary>Dateiname im Bilder-Ordner oder null.</summary>
        [DataMember(Order = 3)] public string Bild { get; set; }
        [DataMember(Order = 4)] public List<ProduktMaterial> Materialien { get; set; }

        public Produkt()
        {
            Id = Guid.NewGuid().ToString("N");
            Materialien = new List<ProduktMaterial>();
        }

        [OnDeserialized]
        void NachLaden(StreamingContext c)
        {
            if (Materialien == null) Materialien = new List<ProduktMaterial>();
        }

        public double GesamtG { get { return Materialien.Sum(m => m.Gramm); } }
    }

    [DataContract(Namespace = "")]
    public enum BuchungsArt
    {
        [EnumMember] SpuleLeer,
        [EnumMember] Druck
    }

    /// <summary>Ein Verbrauch. Die Filamentdaten sind kopiert, damit die Statistik Löschungen übersteht.</summary>
    [DataContract(Namespace = "")]
    public class Buchung
    {
        [DataMember(Order = 1)] public string VorgangId { get; set; }
        [DataMember(Order = 2)] public DateTime Zeit { get; set; }
        [DataMember(Order = 3)] public BuchungsArt Art { get; set; }
        [DataMember(Order = 4)] public string FilamentId { get; set; }
        [DataMember(Order = 5)] public string FilamentName { get; set; }
        [DataMember(Order = 6)] public string Material { get; set; }
        [DataMember(Order = 7)] public string Farbe { get; set; }
        [DataMember(Order = 8)] public double Gramm { get; set; }
        [DataMember(Order = 9)] public string Produkt { get; set; }
        [DataMember(Order = 10)] public int Stueck { get; set; }
        /// <summary>Wert, der beim Rückgängigmachen wieder auf Filament.GebuchtG addiert wird.</summary>
        [DataMember(Order = 11)] public double GebuchtRueckG { get; set; }
    }

    [DataContract(Namespace = "")]
    public enum HinweisEnde
    {
        [EnumMember] Offen,
        [EnumMember] Aufgefuellt,
        [EnumMember] SollGesenkt,
        [EnumMember] FilamentGeloescht
    }

    /// <summary>Ein Zeitraum, in dem ein Filament unter Soll lag. Die Filamentdaten sind kopiert, damit der Verlauf Löschungen übersteht.</summary>
    [DataContract(Namespace = "")]
    public class SollHinweis
    {
        [DataMember(Order = 1)] public string FilamentId { get; set; }
        [DataMember(Order = 2)] public string Name { get; set; }
        [DataMember(Order = 3)] public string Material { get; set; }
        [DataMember(Order = 4)] public string Farbe { get; set; }
        /// <summary>Letzter Stand, solange der Hinweis offen war.</summary>
        [DataMember(Order = 5)] public int Ist { get; set; }
        [DataMember(Order = 6)] public int Soll { get; set; }
        [DataMember(Order = 7)] public DateTime Seit { get; set; }
        [DataMember(Order = 8)] public DateTime? Bis { get; set; }
        [DataMember(Order = 9)] public HinweisEnde Ende { get; set; }

        public int Fehlend { get { return Math.Max(0, Soll - Ist); } }
    }

    [DataContract(Namespace = "")]
    public enum LeerlaufEnde
    {
        [EnumMember] Offen,
        [EnumMember] Aufgefuellt,
        [EnumMember] ReichtWieder,
        [EnumMember] Aufgebraucht,
        [EnumMember] FilamentGeloescht
    }

    /// <summary>Ein Zeitraum, in dem ein Filament beim aktuellen Verbrauch bald leer war; eigene Liste, damit ältere Versionen die Datei noch lesen.</summary>
    [DataContract(Namespace = "")]
    public class LeerlaufHinweis
    {
        [DataMember(Order = 1)] public string FilamentId { get; set; }
        [DataMember(Order = 2)] public string Name { get; set; }
        [DataMember(Order = 3)] public string Material { get; set; }
        [DataMember(Order = 4)] public string Farbe { get; set; }
        /// <summary>Letzter Stand, solange der Hinweis offen war; ebenso Rest, Verbrauch und Tage.</summary>
        [DataMember(Order = 5)] public int Ist { get; set; }
        [DataMember(Order = 6)] public double RestG { get; set; }
        [DataMember(Order = 7)] public double ProTagG { get; set; }
        [DataMember(Order = 8)] public int Tage { get; set; }
        [DataMember(Order = 9)] public DateTime Seit { get; set; }
        [DataMember(Order = 10)] public DateTime? Bis { get; set; }
        [DataMember(Order = 11)] public LeerlaufEnde Ende { get; set; }
    }

    /// <summary>Wie lange ein Filament beim aktuellen Verbrauch noch reicht.</summary>
    public class Prognose
    {
        public double RestG, ProTagG;
        public double Tage { get { return RestG / ProTagG; } }
        /// <summary>Angefangene Tage zählen nicht mit.</summary>
        public int GanzeTage { get { return (int)Math.Min(99999, Math.Floor(Tage + 1e-9)); } }
    }

    /// <summary>Dringlichkeit eines Hinweises; je größer, desto dringender.</summary>
    public enum Ampel
    {
        Keine,
        /// <summary>Unter Soll, aber zusammen mit den Alternativen reicht es.</summary>
        Gruen,
        /// <summary>Bald leer.</summary>
        Gelb,
        /// <summary>Unter Soll.</summary>
        Rot
    }

    /// <summary>Ein aktueller Hinweis zu einem Filament: unter Soll oder, mit Prognose, bald leer.</summary>
    public class Warnung
    {
        public Filament F;
        public Prognose Leerlauf;
        /// <summary>Filamente im Bestand, die als Ersatz eingetragen sind.</summary>
        public List<Filament> Alternativen = new List<Filament>();
        public Ampel Stufe
        {
            get { return Leerlauf != null ? Ampel.Gelb : F.Ist + Alternativen.Sum(a => a.Ist) >= F.Soll ? Ampel.Gruen : Ampel.Rot; }
        }

        /// <summary>Grün hat einen eigenen Schlüssel, damit es neu gemeldet wird, wenn die Alternative nicht mehr reicht.</summary>
        public string Schluessel { get { return F.Id + (Leerlauf != null ? "|leer" : Stufe == Ampel.Gruen ? GruenEndung : ""); } }

        /// <summary>Alles, was mit diesem Hinweis als gemeldet gilt. Wer Rot kennt, muss die Besserung auf Grün nicht gemeldet bekommen.</summary>
        public IEnumerable<string> Bekannt { get { return Stufe == Ampel.Rot ? new[] { Schluessel, Schluessel + GruenEndung } : new[] { Schluessel }; } }

        const string GruenEndung = "|gedeckt";
    }

    [DataContract(Namespace = "")]
    public class Datenbestand
    {
        [DataMember(Order = 1)] public int Version { get; set; }
        [DataMember(Order = 2)] public List<Filament> Filamente { get; set; }
        [DataMember(Order = 3)] public List<Produkt> Produkte { get; set; }
        [DataMember(Order = 4)] public List<Buchung> Buchungen { get; set; }
        [DataMember(Order = 5)] public List<SollHinweis> Hinweise { get; set; }
        [DataMember(Order = 6)] public List<LeerlaufHinweis> Leerlauf { get; set; }
        [DataMember(Order = 7)] public List<Gruppe> Gruppen { get; set; }
        /// <summary>Selbst benannte Farben, in der Reihenfolge des Anlegens.</summary>
        [DataMember(Order = 8)] public List<BenannteFarbe> EigeneFarben { get; set; }

        public Datenbestand()
        {
            Version = 1;
            Auffuellen();
        }

        [OnDeserialized]
        void NachLaden(StreamingContext c) { Auffuellen(); }

        void Auffuellen()
        {
            if (Filamente == null) Filamente = new List<Filament>();
            if (Produkte == null) Produkte = new List<Produkt>();
            if (Buchungen == null) Buchungen = new List<Buchung>();
            if (Hinweise == null) Hinweise = new List<SollHinweis>();
            if (Leerlauf == null) Leerlauf = new List<LeerlaufHinweis>();
            if (Gruppen == null) Gruppen = new List<Gruppe>();
            if (EigeneFarben == null) EigeneFarben = new List<BenannteFarbe>();
            foreach (var f in EigeneFarben) f.Hex = Farben.Normal(f.Hex);
            EigeneFarben.RemoveAll(f => f.Hex == null || string.IsNullOrWhiteSpace(f.Name));
        }
    }

    /// <summary>Programmeinstellungen; bewusst getrennt vom Bestand und dessen Sicherung.</summary>
    [DataContract(Namespace = "")]
    public class Einstellungen
    {
        [DataMember(Order = 1)] public bool KleinStarten { get; set; }
        /// <summary>Letzter Platz der Small-Mode-Leiste in Bildschirmpixeln; null = noch nie verschoben.</summary>
        [DataMember(Order = 2)] public int? KleinX { get; set; }
        [DataMember(Order = 3)] public int? KleinY { get; set; }
        [DataMember(Order = 4)] public bool Dunkel { get; set; }
        /// <summary>False = Leiste immer im Vordergrund. Vorgabe ist true, also nicht im Vordergrund.</summary>
        [DataMember(Order = 5)] public bool KleinVerdeckbar { get; set; }
        /// <summary>Warnen, wenn ein Filament weniger als so viele Tage reicht; 0 = nie.</summary>
        [DataMember(Order = 6)] public int WarnTage { get; set; }
        /// <summary>Aus so vielen zurückliegenden Tagen wird das Verbrauchstempo berechnet.</summary>
        [DataMember(Order = 7)] public int TempoTage { get; set; }
        [DataMember(Order = 8)] public bool Englisch { get; set; }

        public Einstellungen() { Vorgaben(new StreamingContext()); }

        [OnDeserializing]
        void Vorgaben(StreamingContext c)
        {
            KleinVerdeckbar = true;
            WarnTage = StandardWarnTage;
            TempoTage = 30;
        }

        [OnDeserialized]
        void NachLaden(StreamingContext c)
        {
            WarnTage = Math.Max(0, Math.Min(MaxTage, WarnTage));
            TempoTage = Math.Max(Lager.MinTempoTage, Math.Min(MaxTage, TempoTage));
        }

        public const int MaxTage = 365, StandardWarnTage = 7;
    }

    /// <summary>Spalten der Bestandsliste, nach denen sich sortieren lässt.</summary>
    public enum Spalte { Filament, Spule, Ist, Soll, Status }

    /// <summary>Alle Regeln rund um Bestand und Verbrauch, ohne Oberfläche.</summary>
    public class Lager
    {
        public Datenbestand Daten { get; private set; }

        /// <summary>Kürzere Zeiträume ergäben nach einem einzigen großen Druck ein viel zu hohes Tempo.</summary>
        public const int MinTempoTage = 7;

        public int WarnTage = Einstellungen.StandardWarnTage, TempoTage = 30;

        public Lager(Datenbestand daten) { Setze(daten); }

        public void Leeren() { Setze(new Datenbestand()); }

        void Setze(Datenbestand daten)
        {
            Daten = daten;
            Farben.Eigene = daten.EigeneFarben; // Farbnamen werden überall ohne Lager gebraucht
        }

        public Filament Finde(string id)
        {
            return id == null ? null : Daten.Filamente.FirstOrDefault(f => f.Id == id);
        }

        public Filament FindeGleiches(Filament muster)
        {
            return Daten.Filamente.FirstOrDefault(f => f.Id != muster.Id
                && Gleich(f.Hersteller, muster.Hersteller)
                && Gleich(f.Material, muster.Material)
                && Gleich(f.Bezeichnung, muster.Bezeichnung)
                && Gleich(f.Farbe, muster.Farbe)
                && Math.Abs(f.SpulengewichtG - muster.SpulengewichtG) < 0.5);
        }

        static bool Gleich(string a, string b)
        {
            return string.Equals(a ?? "", b ?? "", StringComparison.CurrentCultureIgnoreCase);
        }

        public List<Filament> UnterSoll()
        {
            return Sortiert().Where(f => f.Fehlend > 0).ToList();
        }

        /// <summary>Null, wenn keine Spule da ist oder das Tempo noch nicht bekannt ist.</summary>
        public Prognose Berechne(Filament f, DateTime jetzt)
        {
            if (f.Ist <= 0) return null;
            var buchungen = Daten.Buchungen.Where(b => b.FilamentId == f.Id && b.Gramm > 0).OrderBy(b => b.Zeit).ToList();
            if (buchungen.Count == 0) return null;
            var erste = buchungen[0];
            // Die erste leere Spule wurde vor Beginn der Aufzeichnung verbraucht, über welche Zeit ist unbekannt.
            double g = buchungen.Skip(erste.Art == BuchungsArt.SpuleLeer ? 1 : 0).Where(b => b.Zeit > jetzt.AddDays(-TempoTage)).Sum(b => b.Gramm);
            if (g <= 0) return null;
            return new Prognose { RestG = f.VerfuegbarG, ProTagG = g / Math.Min(TempoTage, Math.Max(MinTempoTage, (jetzt - erste.Zeit).TotalDays)) };
        }

        List<Warnung> BaldLeer(DateTime jetzt)
        {
            return Sortiert().Select(f => new Warnung { F = f, Leerlauf = Berechne(f, jetzt) })
                .Where(x => x.Leerlauf != null && x.Leerlauf.Tage < WarnTage).OrderBy(x => x.Leerlauf.Tage).ToList();
        }

        /// <summary>Alle aktuellen Hinweise, der dringendste zuerst. Ein Filament kann zugleich unter Soll und bald leer sein.</summary>
        public List<Warnung> Warnungen(DateTime jetzt)
        {
            var alle = UnterSoll().Select(f => new Warnung { F = f }).Concat(BaldLeer(jetzt)).ToList();
            foreach (var w in alle) w.Alternativen = AlternativenZu(w.F).Where(f => f.Ist > 0).ToList();
            return alle.OrderByDescending(w => w.Stufe).ToList();
        }

        /// <summary>Alle Filamente, die als Alternative für dieses eingetragen sind.</summary>
        public List<Filament> AlternativenZu(Filament f)
        {
            return Sortiere(Daten.Filamente.Where(x => x.AlternativeFuerId == f.Id && x != f));
        }

        const int MaxAbgelaufen = 500;

        /// <summary>Gleicht den Verlauf mit dem Bestand ab: neue Hinweise öffnen, erledigte schließen. True, wenn sich etwas geändert hat.</summary>
        public bool PflegeHinweise(DateTime jetzt)
        {
            bool geaendert = PflegeLeerlauf(jetzt);
            foreach (var h in Daten.Hinweise.Where(x => x.Bis == null).ToList())
            {
                var f = Finde(h.FilamentId);
                if (f != null && f.Fehlend > 0) continue;
                geaendert = true;
                h.Bis = jetzt;
                h.Ende = f == null ? HinweisEnde.FilamentGeloescht : f.Ist > h.Ist ? HinweisEnde.Aufgefuellt : HinweisEnde.SollGesenkt;
            }
            foreach (var f in UnterSoll())
            {
                var h = Daten.Hinweise.FirstOrDefault(x => x.Bis == null && x.FilamentId == f.Id);
                if (h == null)
                {
                    h = new SollHinweis { FilamentId = f.Id, Seit = jetzt };
                    Daten.Hinweise.Add(h);
                    geaendert = true;
                }
                if (h.Ist != f.Ist || h.Soll != f.Soll || h.Name != f.Name || h.Material != f.Material || h.Farbe != f.Farbe) geaendert = true;
                h.Ist = f.Ist;
                h.Soll = f.Soll;
                h.Name = f.Name;
                h.Material = f.Material;
                h.Farbe = f.Farbe;
            }
            foreach (var h in Daten.Hinweise.Where(x => x.Bis != null).OrderByDescending(x => x.Bis).Skip(MaxAbgelaufen).ToList()) Daten.Hinweise.Remove(h);
            return geaendert;
        }

        bool PflegeLeerlauf(DateTime jetzt)
        {
            bool geaendert = false;
            var knapp = BaldLeer(jetzt);
            foreach (var h in Daten.Leerlauf.Where(x => x.Bis == null && knapp.All(k => k.F.Id != x.FilamentId)))
            {
                var f = Finde(h.FilamentId);
                h.Bis = jetzt;
                h.Ende = f == null ? LeerlaufEnde.FilamentGeloescht : f.Ist == 0 ? LeerlaufEnde.Aufgebraucht : f.Ist > h.Ist ? LeerlaufEnde.Aufgefuellt : LeerlaufEnde.ReichtWieder;
                geaendert = true;
            }
            foreach (var k in knapp)
            {
                var f = k.F;
                double rest = Math.Round(k.Leerlauf.RestG, 1), proTag = Math.Round(k.Leerlauf.ProTagG, 1);
                int tage = k.Leerlauf.GanzeTage;
                var h = Daten.Leerlauf.FirstOrDefault(x => x.Bis == null && x.FilamentId == f.Id);
                if (h == null)
                {
                    h = new LeerlaufHinweis { FilamentId = f.Id, Seit = jetzt };
                    Daten.Leerlauf.Add(h);
                    geaendert = true;
                }
                if (h.Ist != f.Ist || h.RestG != rest || h.ProTagG != proTag || h.Tage != tage || h.Name != f.Name || h.Material != f.Material || h.Farbe != f.Farbe) geaendert = true;
                h.Ist = f.Ist;
                h.RestG = rest;
                h.ProTagG = proTag;
                h.Tage = tage;
                h.Name = f.Name;
                h.Material = f.Material;
                h.Farbe = f.Farbe;
            }
            foreach (var h in Daten.Leerlauf.Where(x => x.Bis != null).OrderByDescending(x => x.Bis).Skip(MaxAbgelaufen).ToList()) Daten.Leerlauf.Remove(h);
            return geaendert;
        }

        public List<Filament> Sortiert() { return Sortiere(Daten.Filamente); }

        /// <summary>Sortiert nach einer Spalte; bei gleichen Werten bleibt es bei der Reihenfolge von <see cref="Sortiert"/>.</summary>
        /// <param name="absteigend">Beim Status heißt das: das Dringendste zuerst.</param>
        public List<Filament> Sortiert(Spalte spalte, bool absteigend, Func<Filament, Ampel> stufe)
        {
            var alle = Sortiert();
            if (spalte == Spalte.Filament)
            {
                if (absteigend) alle.Reverse();
                return alle;
            }
            Func<Filament, double> wert = f => spalte == Spalte.Spule ? f.SpulengewichtG : spalte == Spalte.Ist ? f.Ist : spalte == Spalte.Soll ? f.Soll
                : (int)stufe(f) * 1000.0 + f.Fehlend; // Mengen gehen nur bis 999
            return (absteigend ? alle.OrderByDescending(wert) : alle.OrderBy(wert)).ToList();
        }

        static List<Filament> Sortiere(IEnumerable<Filament> filamente)
        {
            return filamente
                .OrderBy(f => f.Hersteller, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(f => f.Material, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(f => f.Bezeichnung, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(f => Farben.Name(f.Farbe), StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public List<Produkt> ProdukteMit(Filament f)
        {
            return Daten.Produkte.Where(p => p.Materialien.Any(m => m.FilamentId == f.Id)).ToList();
        }

        public List<Gruppe> Gruppen()
        {
            return Daten.Gruppen.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public List<Gruppe> GruppenVon(Filament f)
        {
            return Gruppen().Where(g => g.FilamentIds.Contains(f.Id)).ToList();
        }

        /// <summary>Danach ist das Filament genau in den angegebenen Gruppen.</summary>
        public void SetzeGruppen(Filament f, IEnumerable<string> gruppenIds)
        {
            var ids = new HashSet<string>(gruppenIds);
            foreach (var g in Daten.Gruppen)
            {
                g.FilamentIds.Remove(f.Id);
                if (ids.Contains(g.Id)) g.FilamentIds.Add(f.Id);
            }
        }

        public bool GruppeGibtEs(string name, Gruppe ausser)
        {
            return Daten.Gruppen.Any(g => g != ausser && Gleich(g.Name, name));
        }

        /// <summary>Eine eigene Farbe kam dazu, heißt anders oder ist weg.</summary>
        public event Action FarbenGeaendert;

        /// <summary>Warum sich die Farbe so nicht in die Palette aufnehmen lässt; leer, wenn alles passt.</summary>
        /// <param name="selbst">Die eigene Farbe, die gerade umbenannt wird.</param>
        public string FarbFehler(string name, string hex, BenannteFarbe selbst)
        {
            hex = Farben.Normal(hex);
            name = (name ?? "").Trim();
            if (hex == null) return Sprache.T("Bitte zuerst oben eine Farbe wählen.");
            var alle = Farben.Palette.Concat(Daten.EigeneFarben).Where(f => f != selbst).ToList();
            var gleiche = alle.FirstOrDefault(f => f.Hex == hex);
            if (gleiche != null) return Sprache.T("Diese Farbe gibt es schon als \"{0}\".", gleiche.Anzeige);
            if (name == "") return Sprache.T("Bitte einen Namen für die Farbe eingeben.");
            return alle.Any(f => Gleich(f.Anzeige, name)) ? Sprache.T("Eine Farbe mit diesem Namen gibt es schon.") : "";
        }

        public void NeueFarbe(string name, string hex)
        {
            Daten.EigeneFarben.Add(new BenannteFarbe { Name = name.Trim(), Hex = Farben.Normal(hex) });
            MeldeFarben();
        }

        public void BenenneFarbe(BenannteFarbe f, string name)
        {
            f.Name = name.Trim();
            MeldeFarben();
        }

        /// <summary>Filamente behalten den Farbton und heißen wieder nach der ähnlichsten Farbe der Palette.</summary>
        public void LoescheFarbe(BenannteFarbe f)
        {
            Daten.EigeneFarben.Remove(f);
            MeldeFarben();
        }

        void MeldeFarben() { if (FarbenGeaendert != null) FarbenGeaendert(); }

        public void Loesche(Filament f)
        {
            Daten.Filamente.Remove(f);
            foreach (var g in Daten.Gruppen) g.FilamentIds.Remove(f.Id);
            foreach (var a in Daten.Filamente.Where(x => x.AlternativeFuerId == f.Id)) a.AlternativeFuerId = null;
            foreach (var m in Daten.Produkte.SelectMany(p => p.Materialien))
                if (m.FilamentId == f.Id) m.FilamentId = null;
        }

        /// <summary>
        /// Nimmt eine Spule aus dem Bestand. Als Verbrauch zählt nur, was nicht schon über
        /// Drucke gebucht wurde; zusammen ergibt das immer genau ein Spulengewicht.
        /// </summary>
        public string SpuleLeer(Filament f, DateTime zeit)
        {
            if (f.Ist <= 0) throw new InvalidOperationException("Von diesem Filament ist keine Spule im Bestand.");
            double vorher = f.GebuchtG;
            double nachher = Math.Max(0, vorher - f.SpulengewichtG);
            f.Ist--;
            f.GebuchtG = nachher;
            var b = NeueBuchung(f, zeit, BuchungsArt.SpuleLeer, Guid.NewGuid().ToString("N"));
            b.Gramm = Math.Max(0, f.SpulengewichtG - vorher);
            b.GebuchtRueckG = vorher - nachher;
            Daten.Buchungen.Add(b);
            return b.VorgangId;
        }

        /// <summary>Bucht den Verbrauch für gedruckte Produkte. Gibt null zurück, wenn nichts zu buchen war.</summary>
        public string DruckBuchen(Produkt p, int stueck, DateTime zeit)
        {
            if (stueck < 1) throw new ArgumentOutOfRangeException("stueck");
            string vorgang = Guid.NewGuid().ToString("N");
            bool etwas = false;
            foreach (var gruppe in p.Materialien.Where(m => m.Gramm > 0).GroupBy(m => m.FilamentId))
            {
                var f = Finde(gruppe.Key);
                if (f == null) continue;
                double g = gruppe.Sum(m => m.Gramm) * stueck;
                f.GebuchtG += g;
                var b = NeueBuchung(f, zeit, BuchungsArt.Druck, vorgang);
                b.Gramm = g;
                b.GebuchtRueckG = -g;
                b.Produkt = p.Name;
                b.Stueck = stueck;
                Daten.Buchungen.Add(b);
                etwas = true;
            }
            return etwas ? vorgang : null;
        }

        static Buchung NeueBuchung(Filament f, DateTime zeit, BuchungsArt art, string vorgang)
        {
            return new Buchung
            {
                VorgangId = vorgang, Zeit = zeit, Art = art, FilamentId = f.Id,
                FilamentName = f.Name, Material = f.Material, Farbe = f.Farbe
            };
        }

        public string LetzterVorgang
        {
            get { return Daten.Buchungen.Count == 0 ? null : Daten.Buchungen[Daten.Buchungen.Count - 1].VorgangId; }
        }

        /// <summary>Macht den angegebenen Vorgang rückgängig. Nur der jeweils letzte ist erlaubt.</summary>
        public bool Rueckgaengig(string vorgang)
        {
            if (vorgang == null || vorgang != LetzterVorgang) return false;
            foreach (var b in Daten.Buchungen.Where(x => x.VorgangId == vorgang))
            {
                var f = Finde(b.FilamentId);
                if (f == null) continue;
                f.GebuchtG = Math.Max(0, f.GebuchtG + b.GebuchtRueckG);
                if (b.Art == BuchungsArt.SpuleLeer) f.Ist++;
            }
            Daten.Buchungen.RemoveAll(x => x.VorgangId == vorgang);
            return true;
        }

        /// <summary>Wie oft sich das Produkt mit dem Bestand drucken lässt; null, wenn nicht berechenbar.</summary>
        public int? ReichtFuer(Produkt p)
        {
            var bedarf = p.Materialien.Where(m => m.Gramm > 0).GroupBy(m => m.FilamentId).ToList();
            if (bedarf.Count == 0) return null;
            double min = double.MaxValue;
            foreach (var g in bedarf)
            {
                var f = Finde(g.Key);
                if (f == null) return null;
                min = Math.Min(min, f.VerfuegbarG / g.Sum(m => m.Gramm));
            }
            return (int)Math.Min(99999, Math.Floor(min + 1e-9));
        }
    }

    /// <summary>Speichert den Datenbestand als XML; der vorige Stand bleibt als Sicherung erhalten.</summary>
    public class Speicher
    {
        public string Ordner { get; private set; }

        // Heutiger Name zuerst, dahinter die Namen früherer Versionen, neuere vor älteren.
        static readonly string[] DateiNamen = { "filaments.xml", "filamentbestand.xml" };
        static readonly string[] SicherungNamen = { "filaments.backup.xml", "filaments.sicherung.xml", "filamentbestand.sicherung.xml" };
        static readonly string[] EinstellungNamen = { "settings.xml", "einstellungen.xml" };
        static readonly string[] BilderNamen = { "pictures", "Bilder" };
        static readonly string[] DefektMuster = { "filaments.damaged-*.xml", "filaments.defekt-*.xml", "filamentbestand.defekt-*.xml" };
        public const string FehlerDatei = "error.log";

        public string Datei { get; private set; }
        public string Sicherung { get; private set; }
        public string Bilder { get; private set; }
        public string EinstellungsDatei { get; private set; }
        /// <summary>Der Ordner enthielt beim Öffnen weder Bestand noch Einstellungen, das Programm läuft also zum ersten Mal.</summary>
        public bool ErsterStart { get; private set; }
        /// <summary>Hinweis für den Benutzer, falls beim Laden etwas repariert werden musste.</summary>
        public string Hinweis { get; private set; }

        public const string OrdnerName = "SpoolKeeper", AlterOrdnerName = "Filamentbestand";

        /// <summary>
        /// Der Datenordner unter Dokumente. Liegen die Daten noch im Ordner mit dem früheren Programmnamen, wird er
        /// einmalig umbenannt. Geht das nicht, etwa weil eine Datei darin offen ist, bleibt es beim alten Ordner
        /// und der nächste Start versucht es wieder. Es wird nie etwas zusammengeführt oder überschrieben.
        /// </summary>
        public static string Finde(string dokumente, bool umziehen)
        {
            string neu = Path.Combine(dokumente, OrdnerName), alt = Path.Combine(dokumente, AlterOrdnerName);
            if (HatBestand(neu) || !Directory.Exists(alt)) return neu;
            if (!umziehen) return alt;
            try
            {
                if (Directory.Exists(neu)) Directory.Delete(neu); // gelingt nur, wenn er leer ist
                Directory.Move(alt, neu);
                return neu;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return alt;
        }

        static bool HatBestand(string ordner) { return DateiNamen.Concat(SicherungNamen).Any(n => File.Exists(Path.Combine(ordner, n))); }

        /// <param name="umbenennen">Dateien früherer Versionen auf die heutigen Namen bringen; nur, wenn kein anderes SpoolKeeper offen ist.</param>
        public Speicher(string ordner, bool umbenennen = false)
        {
            Ordner = Path.GetFullPath(ordner);
            Directory.CreateDirectory(Ordner);
            // Der Bestand vor der Sicherung: So gilt auch nach einem Abbruch dazwischen der neueste Stand.
            Datei = Waehle(DateiNamen, umbenennen);
            Sicherung = Waehle(SicherungNamen, umbenennen);
            EinstellungsDatei = Waehle(EinstellungNamen, umbenennen);
            Bilder = Waehle(BilderNamen, umbenennen);
            Directory.CreateDirectory(Bilder);
            ErsterStart = !File.Exists(Datei) && !File.Exists(Sicherung) && !File.Exists(EinstellungsDatei);
        }

        /// <summary>
        /// Der heutige Pfad, außer es gibt nur eine Fassung mit altem Namen und die lässt sich nicht umbenennen: Dann
        /// arbeitet das Programm mit ihr weiter, und der nächste Start versucht es wieder.
        /// </summary>
        string Waehle(string[] namen, bool umbenennen)
        {
            string neu = Path.Combine(Ordner, namen[0]);
            string alt = namen.Skip(1).Select(n => Path.Combine(Ordner, n)).FirstOrDefault(p => File.Exists(p) || Directory.Exists(p));
            if (alt == null || File.Exists(neu)) return neu;
            if (Directory.Exists(neu))
            {
                if (Directory.EnumerateFileSystemEntries(neu).Any()) return neu;
                if (umbenennen) Versuche(() => Directory.Delete(neu)); // leer, also dem Ordner mit den Bildern Platz machen
            }
            return umbenennen && Versuche(() => Directory.Move(alt, neu)) ? neu : alt; // Move kann Dateien und Ordner
        }

        static bool Versuche(Action aktion)
        {
            try { aktion(); return true; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }

        public Datenbestand Laden()
        {
            Hinweis = null;
            if (!File.Exists(Datei) && !File.Exists(Sicherung)) return new Datenbestand();
            if (File.Exists(Datei))
            {
                try { return Lesen(Datei); }
                catch (SerializationException) { }
                catch (XmlException) { }
                string defekt = Path.Combine(Ordner, "filaments.damaged-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".xml");
                File.Copy(Datei, defekt, true);
                Hinweis = Sprache.T("Die Datendatei war beschädigt und wurde als {0} aufgehoben.", Path.GetFileName(defekt)) + " ";
            }
            if (File.Exists(Sicherung))
            {
                try
                {
                    var d = Lesen(Sicherung);
                    Hinweis += Sprache.T("Geladen wurde die letzte Sicherung. Bitte prüfe, ob die letzte Änderung fehlt.");
                    // Die defekte Datei darf beim nächsten Speichern nicht die gute Sicherung ersetzen.
                    File.Copy(Sicherung, Datei, true);
                    return d;
                }
                catch (SerializationException) { }
                catch (XmlException) { }
            }
            Hinweis += Sprache.T("Es gibt keine lesbare Sicherung, deshalb startet das Programm mit leerem Bestand.");
            return new Datenbestand();
        }

        /// <summary>Fehlende oder unlesbare Einstellungen sind kein Problem: Dann gelten die Vorgaben.</summary>
        public Einstellungen LadeEinstellungen()
        {
            try { return File.Exists(EinstellungsDatei) ? Lesen<Einstellungen>(EinstellungsDatei) : new Einstellungen(); }
            catch (SerializationException) { }
            catch (XmlException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return new Einstellungen();
        }

        static Datenbestand Lesen(string pfad) { return Lesen<Datenbestand>(pfad); }

        static T Lesen<T>(string pfad) where T : class
        {
            using (var s = File.OpenRead(pfad))
            {
                var d = (T)new DataContractSerializer(typeof(T)).ReadObject(s);
                if (d == null) throw new SerializationException("Leere Datei");
                return d;
            }
        }

        public void Speichern(Datenbestand daten) { Schreiben(daten, Datei, Sicherung); }

        public void Speichern(Einstellungen e) { Schreiben(e, EinstellungsDatei, null); }

        /// <summary>
        /// Löscht Bestand, Sicherungen und Produktbilder endgültig; die Einstellungen bleiben. Angefasst werden nur
        /// Dateien, die das Programm selbst angelegt hat. Gibt zurück, was sich nicht löschen ließ. Scheitert schon
        /// das Speichern des leeren Bestands, wird die Ausnahme geworfen und nichts ist gelöscht.
        /// </summary>
        public List<string> Zuruecksetzen()
        {
            Speichern(new Datenbestand());
            var uebrig = new List<string>();
            // Auch Reste mit früheren Namen, sonst wären nicht wirklich alle Daten weg.
            var weg = DateiNamen.Concat(SicherungNamen).Select(n => Path.Combine(Ordner, n)).Where(p => p != Datei)
                .Concat(DefektMuster.SelectMany(m => Directory.GetFiles(Ordner, m)))
                .Concat(BilderNamen.Select(n => Path.Combine(Ordner, n)).Where(Directory.Exists).SelectMany(o => Directory.GetFiles(o, "*.png")).Where(b => Regex.IsMatch(Path.GetFileName(b), @"^[0-9a-f]{32}\.png$")));
            foreach (string datei in weg.ToList())
            {
                try { File.Delete(datei); }
                catch (IOException) { uebrig.Add(Path.GetFileName(datei)); }
                catch (UnauthorizedAccessException) { uebrig.Add(Path.GetFileName(datei)); }
            }
            return uebrig;
        }

        static void Schreiben<T>(T inhalt, string datei, string sicherung)
        {
            string neu = datei + ".neu";
            using (var s = new FileStream(neu, FileMode.Create, FileAccess.Write))
            {
                using (var w = XmlWriter.Create(s, new XmlWriterSettings { Indent = true, CloseOutput = false }))
                    new DataContractSerializer(typeof(T)).WriteObject(w, inhalt);
                s.Flush(true);
            }
            if (File.Exists(datei)) File.Replace(neu, datei, sicherung, true);
            else File.Move(neu, datei);
        }
    }

    public enum Zeitraum { Woche, Monat, Jahr }

    public class Periode
    {
        public DateTime Start;
        public DateTime Ende;
        public string Kurz;
        public string Lang;
    }

    public class Posten
    {
        public string Schluessel { get; set; }
        public string Name { get; set; }
        public string Material { get; set; }
        public string Farbe { get; set; }
        public double Gramm { get; set; }
    }

    public static class Statistik
    {
        public static DateTime Anfang(Zeitraum z, DateTime tag)
        {
            tag = tag.Date;
            if (z == Zeitraum.Woche) return tag.AddDays(-(((int)tag.DayOfWeek + 6) % 7));
            if (z == Zeitraum.Monat) return new DateTime(tag.Year, tag.Month, 1);
            return new DateTime(tag.Year, 1, 1);
        }

        public static DateTime Weiter(Zeitraum z, DateTime anfang, int n)
        {
            if (z == Zeitraum.Woche) return anfang.AddDays(7 * n);
            if (z == Zeitraum.Monat) return anfang.AddMonths(n);
            return anfang.AddYears(n);
        }

        /// <summary>ISO-Kalenderwoche: Der Donnerstag bestimmt, zu welchem Jahr die Woche gehört.</summary>
        public static int Kalenderwoche(DateTime tag, out int jahr)
        {
            DateTime donnerstag = Anfang(Zeitraum.Woche, tag).AddDays(3);
            jahr = donnerstag.Year;
            return (donnerstag.DayOfYear - 1) / 7 + 1;
        }

        public static Periode Hole(Zeitraum z, DateTime tag)
        {
            var p = new Periode { Start = Anfang(z, tag) };
            p.Ende = Weiter(z, p.Start, 1);
            if (z == Zeitraum.Woche)
            {
                int jahr;
                int kw = Kalenderwoche(p.Start, out jahr);
                p.Kurz = Sprache.T("KW {0}", kw);
                p.Lang = Sprache.T("KW {0} {1} ({2} bis {3})", kw, jahr, Text.TagMonat(p.Start), Text.TagMonat(p.Ende.AddDays(-1)));
            }
            else if (z == Zeitraum.Monat)
            {
                p.Kurz = p.Start.ToString("MMM", Sprache.Kultur).TrimEnd('.');
                p.Lang = p.Start.ToString("MMMM yyyy", Sprache.Kultur);
            }
            else p.Kurz = p.Lang = p.Start.Year.ToString();
            return p;
        }

        /// <summary>Aufeinanderfolgende Perioden, die letzte liegt <paramref name="zurueck"/> Perioden vor heute.</summary>
        public static List<Periode> Fenster(Zeitraum z, DateTime heute, int anzahl, int zurueck)
        {
            var letzte = Weiter(z, Anfang(z, heute), -zurueck);
            return Enumerable.Range(0, anzahl).Select(i => Hole(z, Weiter(z, letzte, i - anzahl + 1))).ToList();
        }

        public static IEnumerable<Buchung> In(IEnumerable<Buchung> alle, Periode p, string material)
        {
            return alle.Where(b => b.Zeit >= p.Start && b.Zeit < p.Ende
                && (material == null || string.Equals(b.Material, material, StringComparison.CurrentCultureIgnoreCase)));
        }

        public static List<Posten> Aufteilen(IEnumerable<Buchung> buchungen, bool nachFilament)
        {
            return buchungen.Where(b => b.Gramm > 0)
                .GroupBy(b => nachFilament ? b.FilamentId : (b.Material ?? "").ToUpperInvariant())
                .Select(g => new Posten
                {
                    Schluessel = g.Key,
                    Name = nachFilament ? g.Last().FilamentName : g.Last().Material,
                    Material = g.Last().Material,
                    Farbe = nachFilament ? g.Last().Farbe : null,
                    Gramm = g.Sum(b => b.Gramm)
                })
                .OrderByDescending(p => p.Gramm).ThenBy(p => p.Name).ToList();
        }

        /// <summary>Die meistverbrauchten Filamente der letzten <paramref name="tage"/> Tage.</summary>
        public static List<Posten> Top(IEnumerable<Buchung> alle, DateTime jetzt, int tage, int anzahl)
        {
            return Aufteilen(alle.Where(b => b.Zeit > jetzt.AddDays(-tage)), true).Take(anzahl).ToList();
        }
    }

    /// <summary>Zahlen, Gewichte und Zeiten in der Schreibweise der gewählten Sprache.</summary>
    public static class Text
    {
        public static string TagMonat(DateTime d) { return d.ToString(Sprache.Englisch ? "d MMM" : "dd.MM.", Sprache.Kultur); }

        public static string Datum(DateTime d) { return d.ToString(Sprache.Englisch ? "d MMM yyyy" : "dd.MM.yyyy", Sprache.Kultur); }

        public static string Zeitpunkt(DateTime d) { return Datum(d) + d.ToString(", HH:mm", Sprache.Kultur); }

        public static string MitFarbe(Filament f) { return f.Name + " (" + Farben.Name(f.Farbe) + ")"; }

        public static string Gewicht(double g)
        {
            if (Math.Round(g, 1) >= 1000) return (g / 1000).ToString("#,0.##", Sprache.Kultur) + " kg";
            return g.ToString("0.#", Sprache.Kultur) + " g";
        }

        public static string Zahl(double z) { return z.ToString("0.##", Sprache.Kultur); }

        public static string Anzahl(int n, string eins, string viele) { return Sprache.T(n == 1 ? eins : viele, n); }

        public static string Spulen(int n) { return Anzahl(n, "{0} Spule", "{0} Spulen"); }

        public static string Reicht(int tage, double restG, bool vorbei)
        {
            if (restG < 0.05) return Sprache.T(vorbei ? "War laut Buchung leer" : "Laut Buchung leer");
            if (tage < 1) return Sprache.T(vorbei ? "Reichte keinen Tag mehr" : "Reicht keinen Tag mehr");
            if (tage == 1) return Sprache.T(vorbei ? "Reichte noch 1 Tag" : "Reicht noch 1 Tag");
            return Sprache.T(vorbei ? "Reichte noch {0} Tage" : "Reicht noch {0} Tage", tage);
        }

        public static string Verbrauch(double restG, double proTagG) { return Sprache.T("Rest {0} · {1}/Tag", Gewicht(Math.Round(restG)), Gewicht(Math.Max(1, Math.Round(proTagG)))); }

        public static bool LiesZahl(string s, out double wert)
        {
            wert = 0;
            s = (s ?? "").Replace(" ", "").Replace("\u00A0", "");
            if (Sprache.Englisch)
            {
                if (Regex.IsMatch(s, @"^[1-9]\d{0,2}(,\d{3})+(\.\d+)?$")) s = s.Replace(",", "");
                else if (!s.Contains(".")) s = s.Replace(',', '.'); // "0,75" ist auch hier eindeutig
            }
            else if (s.Contains(",")) s = s.Replace(".", "").Replace(',', '.');
            else if (Regex.IsMatch(s, @"^[1-9]\d{0,2}(\.\d{3})+$")) s = s.Replace(".", "");
            return Regex.IsMatch(s, @"^\d+(\.\d+)?$|^\.\d+$")
                && double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out wert);
        }

        /// <summary>Versteht "1 kg", "750 g", "0,8kg" (englisch "0.8kg") und "1000". Ohne Einheit gelten Werte bis 10 als kg.</summary>
        public static bool LiesGewicht(string s, out double gramm)
        {
            gramm = 0;
            var m = Regex.Match((s ?? "").Trim(), @"^([\d.,\s]+)(kg|g)?$", RegexOptions.IgnoreCase);
            double z;
            if (!m.Success || !LiesZahl(m.Groups[1].Value, out z)) return false;
            string einheit = m.Groups[2].Value.ToLowerInvariant();
            gramm = einheit == "kg" || (einheit == "" && z <= 10) ? z * 1000 : z;
            return true;
        }
    }

    [DataContract(Namespace = "")]
    public class BenannteFarbe
    {
        public const int MaxName = 30;

        /// <summary>Bei der festen Palette der deutsche Name, zugleich Schlüssel für die Übersetzung.</summary>
        [DataMember(Order = 1)] public string Name { get; set; }
        [DataMember(Order = 2)] public string Hex { get; set; }
        /// <summary>Gehört zur festen Palette. Selbst vergebene Namen werden nie übersetzt.</summary>
        public bool Fest { get; set; }

        public string Anzeige { get { return Fest ? Sprache.T(Name) : Name; } }
    }

    public static class Farben
    {
        public static readonly BenannteFarbe[] Palette = Lies(
            "Weiß FFFFFF|Naturweiß F3EBDD|Hellgrau D4D4D4|Silber A8A9AD|Grau 7F7F7F|Dunkelgrau 525252|Anthrazit 303236|Schwarz 111111|" +
            "Rosa F9B4C8|Pink EC4899|Magenta BE185D|Koralle FF6F5E|Hellrot EF4444|Rot D01717|Dunkelrot 8B1A1A|Weinrot 5E1224|" +
            "Pfirsich FFC9A3|Apricot FDAE61|Orange F97316|Dunkelorange C2410C|Zitronengelb FFF04D|Gelb FACC15|Gold C9A227|Senfgelb A67C00|" +
            "Beige E3D0AE|Sand CDB58B|Holz B88655|Bronze 9C6B30|Kupfer B5653A|Braun 7A4A2A|Schokobraun 4A2C1C|Khaki 8C8454|" +
            "Mint A7EBCB|Hellgrün 86D96B|Neongrün 5CFF3B|Limette B5E61D|Grün 22A045|Jade 00A884|Dunkelgrün 14532D|Oliv 5F6B2A|" +
            "Hellblau A5D8FF|Himmelblau 38BDF8|Türkis 14B8B0|Blau 1D4ED8|Marineblau 172554|Flieder C4B5FD|Violett 7C3AED|Dunkelviolett 4C1D95");

        static BenannteFarbe[] Lies(string s)
        {
            return s.Split('|').Select(t => t.Split(' ')).Select(t => new BenannteFarbe { Name = t[0], Hex = "#" + t[1], Fest = true }).ToArray();
        }

        /// <summary>Die selbst benannten Farben des geöffneten Bestands.</summary>
        public static List<BenannteFarbe> Eigene = new List<BenannteFarbe>();

        /// <summary>Bringt Eingaben wie "f00" oder "ff0000" in die Form "#FF0000"; sonst null.</summary>
        public static string Normal(string hex)
        {
            hex = (hex ?? "").Trim().TrimStart('#').ToUpperInvariant();
            if (Regex.IsMatch(hex, "^[0-9A-F]{3}$")) hex = string.Concat(hex.Select(c => new string(c, 2)));
            return Regex.IsMatch(hex, "^[0-9A-F]{6}$") ? "#" + hex : null;
        }

        /// <summary>Selbst vergebener Name oder der Name der ähnlichsten Palettenfarbe.</summary>
        public static string Name(string hex)
        {
            var p = Naechste(hex);
            return p == null ? Sprache.T("Ohne Farbe") : p.Anzeige;
        }

        /// <summary>
        /// Ähnlichste Palettenfarbe; null, wenn keine Farbe angegeben ist. Eigene Farben zählen nur bei genau
        /// demselben Farbton, sonst hießen ähnliche Filamente nach dem Anlegen einer Farbe plötzlich anders.
        /// </summary>
        public static BenannteFarbe Naechste(string hex)
        {
            hex = Normal(hex);
            if (hex == null) return null;
            var eigene = Eigene.FirstOrDefault(f => f.Hex == hex);
            if (eigene != null) return eigene;
            double[] ziel = Lab(hex);
            return Palette.OrderBy(p => Abstand(Lab(p.Hex), ziel)).First();
        }

        /// <summary>Die benannten Farben, die unter den angegebenen vorkommen: erst die feste Palette, dann die eigenen.</summary>
        public static List<BenannteFarbe> Vorhandene(IEnumerable<string> farben)
        {
            var da = new HashSet<BenannteFarbe>(farben.Distinct().Select(Naechste));
            return Palette.Concat(Eigene).Where(da.Contains).ToList();
        }

        static double Abstand(double[] a, double[] b)
        {
            return Math.Pow(a[0] - b[0], 2) + Math.Pow(a[1] - b[1], 2) + Math.Pow(a[2] - b[2], 2);
        }

        // OKLab, damit "ähnlich" dem Farbeindruck entspricht.
        static double[] Lab(string hex)
        {
            Func<int, double> k = i =>
            {
                double c = Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0;
                return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            };
            double r = k(1), g = k(3), b = k(5);
            double l = Math.Pow(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b, 1 / 3.0);
            double m = Math.Pow(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b, 1 / 3.0);
            double s = Math.Pow(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b, 1 / 3.0);
            return new[]
            {
                0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s
            };
        }
    }

    /// <summary>Vorschläge für die Dropdowns. Eigene Einträge kommen aus dem Bestand dazu.</summary>
    public static class Katalog
    {
        static readonly string[] HerstellerListe =
        {
            "AzureFilm", "Bambu Lab", "BASF Forward AM", "ColorFabb", "Creality", "Das Filament", "Elegoo", "Eryone", "eSUN",
            "Extrudr", "Fiberlogy", "FormFutura", "Geeetech", "GEMBIRD", "Jayo", "Material4Print", "Overture", "Polymaker",
            "Prusament", "Recreus", "Sunlu", "Verbatim"
        };

        static readonly string[] MaterialListe =
        {
            "PLA", "PLA+", "PLA-CF", "PETG", "PETG-CF", "PETG-HF", "ABS", "ASA", "TPU", "PA (Nylon)", "PA-CF", "PC", "PET-CF", "PVA", "HIPS", "PP"
        };

        static readonly Dictionary<string, string[]> Bezeichnungen = new Dictionary<string, string[]>(StringComparer.CurrentCultureIgnoreCase)
        {
            { "Bambu Lab|PLA", new[] { "PLA Basic", "PLA Matte", "PLA Silk+", "PLA Tough+", "PLA Metal", "PLA Marble", "PLA Galaxy", "PLA Glow", "PLA Wood", "PLA Translucent" } },
            { "Bambu Lab|PETG", new[] { "PETG HF", "PETG Translucent", "PETG Basic" } },
            { "Bambu Lab|TPU", new[] { "TPU 95A HF", "TPU for AMS" } },
            { "Prusament|PLA", new[] { "Prusament PLA", "Prusament PLA Blend" } },
            { "Prusament|PETG", new[] { "Prusament PETG" } },
            { "Polymaker|PLA", new[] { "PolyTerra PLA", "PolyLite PLA", "PolySonic PLA", "Panchroma Matte", "Panchroma Silk" } },
            { "Polymaker|PETG", new[] { "PolyLite PETG" } },
            { "Polymaker|ASA", new[] { "PolyLite ASA" } },
            { "eSUN|PLA+", new[] { "PLA+", "ePLA+HS" } },
            { "eSUN|PLA", new[] { "ePLA-Matte", "eSilk-PLA", "ePLA-HS" } },
            { "Sunlu|PLA", new[] { "PLA", "PLA Meta", "PLA Matte", "PLA Silk", "High Speed PLA" } },
            { "Elegoo|PLA", new[] { "PLA", "Rapid PLA+", "PLA Matte", "PLA Silk" } },
            { "Elegoo|PETG", new[] { "PETG", "Rapid PETG", "PETG Pro" } },
            { "Extrudr|PLA", new[] { "PLA NX2", "GreenTEC Pro" } },
            { "Creality|PLA", new[] { "Hyper PLA", "Ender PLA", "CR-PLA" } }
        };

        static readonly string[] BauteilListe =
        {
            "Bodenplatte", "Gehäuse", "Deckel", "Hauptkörper", "Rahmen", "Schrift", "Logo", "Griff", "Fuß", "Halterung", "Details", "Stützstruktur", "Einlage"
        };

        static List<string> Mische(IEnumerable<string> fest, IEnumerable<string> eigene, bool sortieren)
        {
            var alle = fest.Concat(eigene).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.CurrentCultureIgnoreCase);
            return (sortieren ? alle.OrderBy(s => s, StringComparer.CurrentCultureIgnoreCase) : alle).ToList();
        }

        public static List<string> Hersteller(Datenbestand d)
        {
            return Mische(HerstellerListe, d.Filamente.Select(f => f.Hersteller), true);
        }

        public static List<string> Materialien(Datenbestand d)
        {
            return Mische(MaterialListe, d.Filamente.Select(f => f.Material), false);
        }

        public static List<string> BezeichnungenFuer(Datenbestand d, string hersteller, string material)
        {
            hersteller = (hersteller ?? "").Trim();
            material = (material ?? "").Trim();
            string[] fest;
            if (!Bezeichnungen.TryGetValue(hersteller + "|" + material, out fest)) fest = new string[0];
            var eigene = d.Filamente.Where(f =>
                    string.Equals(f.Hersteller, hersteller, StringComparison.CurrentCultureIgnoreCase)
                    && string.Equals(f.Material, material, StringComparison.CurrentCultureIgnoreCase))
                .Select(f => f.Bezeichnung);
            var liste = Mische(fest, eigene, true);
            if (liste.Count == 0 && material != "") liste.Add(material);
            return liste;
        }

        public static List<string> Gewichte(Datenbestand d)
        {
            return new double[] { 250, 500, 750, 800, 1000, 2000, 2300, 3000, 5000 }
                .Concat(d.Filamente.Select(f => f.SpulengewichtG)).Distinct().OrderBy(g => g).Select(Text.Gewicht).ToList();
        }

        public static List<string> Bauteile(Datenbestand d)
        {
            return Mische(BauteilListe.Select(b => Sprache.T(b)), d.Produkte.SelectMany(p => p.Materialien).Select(m => m.Bauteil), true);
        }
    }
}
