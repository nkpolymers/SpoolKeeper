using System;
using System.IO;
using System.Linq;
using Filamentbestand;

static class LogikTests
{
    static int fehler, anzahl;

    static void Pruefe(string was, object erwartet, object ist)
    {
        anzahl++;
        if (Equals(erwartet, ist)) return;
        fehler++;
        Console.WriteLine("FEHLER  " + was + ": erwartet <" + erwartet + ">, war <" + ist + ">");
    }

    static Filament Fil(string name, int ist, int soll)
    {
        return new Filament { Hersteller = "Test", Material = "PLA", Bezeichnung = name, SpulengewichtG = 1000, Farbe = "#FF0000", Ist = ist, Soll = soll };
    }

    static int Main(string[] args)
    {
        var tag = new DateTime(2026, 12, 22, 10, 0, 0);

        // Spule leer
        var lager = new Lager(new Datenbestand());
        var a = Fil("A", 2, 2);
        lager.Daten.Filamente.Add(a);
        Pruefe("nicht unter Soll", 0, lager.UnterSoll().Count);
        string v = lager.SpuleLeer(a, tag);
        Pruefe("Ist nach leer", 1, a.Ist);
        Pruefe("unter Soll", 1, lager.UnterSoll().Count);
        Pruefe("Verbrauch ganze Spule", 1000.0, lager.Daten.Buchungen.Sum(b => b.Gramm));
        Pruefe("rueckgaengig", true, lager.Rueckgaengig(v));
        Pruefe("Ist zurueck", 2, a.Ist);
        Pruefe("Buchung weg", 0, lager.Daten.Buchungen.Count);
        a.Ist = 0;
        bool geworfen = false;
        try { lager.SpuleLeer(a, tag); } catch (InvalidOperationException) { geworfen = true; }
        Pruefe("keine negative Menge", true, geworfen);

        // Druck und Spule leer zaehlen nicht doppelt
        a.Ist = 3;
        var p = new Produkt { Name = "Vase" };
        p.Materialien.Add(new ProduktMaterial { FilamentId = a.Id, Bauteil = "Bodenplatte", Gramm = 100 });
        p.Materialien.Add(new ProduktMaterial { FilamentId = a.Id, Bauteil = "Koerper", Gramm = 200 });
        lager.Daten.Produkte.Add(p);
        Pruefe("reicht fuer", 10, lager.ReichtFuer(p));
        lager.DruckBuchen(p, 1, tag);
        Pruefe("reicht danach", 9, lager.ReichtFuer(p));
        Pruefe("Ist unveraendert", 3, a.Ist);
        lager.SpuleLeer(a, tag);
        Pruefe("Summe = 1 Spule", 1000.0, lager.Daten.Buchungen.Sum(b => b.Gramm));
        lager.DruckBuchen(p, 5, tag);            // 1500 g, mehr als eine Spule
        lager.SpuleLeer(a, tag);
        Pruefe("Uebertrag", 500.0, a.GebuchtG);
        string letzte = lager.SpuleLeer(a, tag);
        Pruefe("Summe = 3 Spulen", 3000.0, lager.Daten.Buchungen.Sum(b => b.Gramm));
        string alt = lager.Daten.Buchungen[0].VorgangId;
        Pruefe("nur letzter Vorgang", false, lager.Rueckgaengig(alt));
        while (lager.LetzterVorgang != null) lager.Rueckgaengig(lager.LetzterVorgang);
        Pruefe("alles zurueck Ist", 3, a.Ist);
        Pruefe("alles zurueck Gebucht", 0.0, a.GebuchtG);

        // Loeschen: Statistik bleibt, Produkt verliert nur die Zuordnung
        lager.SpuleLeer(a, tag);
        lager.Loesche(a);
        Pruefe("Material bleibt", 2, p.Materialien.Count);
        Pruefe("Zuordnung leer", null, p.Materialien[0].FilamentId);
        Pruefe("reicht unbekannt", null, lager.ReichtFuer(p));
        Pruefe("Druck ohne Filament", null, lager.DruckBuchen(p, 1, tag));
        Pruefe("Verbrauch bleibt", 1000.0, lager.Daten.Buchungen.Sum(b => b.Gramm));

        // Hinweise: Verlauf
        var hl = new Lager(new Datenbestand());
        var hf = Fil("H", 2, 2);
        hl.Daten.Filamente.Add(hf);
        Pruefe("nichts zu melden", false, hl.PflegeHinweise(tag));
        hf.Ist = 1;
        Pruefe("neuer Hinweis", true, hl.PflegeHinweise(tag));
        Pruefe("unveraendert", false, hl.PflegeHinweise(tag.AddHours(1)));
        hf.Ist = 0;
        hl.PflegeHinweise(tag.AddHours(2));
        Pruefe("ein Hinweis, aktueller Stand", "1/0", hl.Daten.Hinweise.Count + "/" + hl.Daten.Hinweise[0].Ist);
        Pruefe("Beginn bleibt", tag, hl.Daten.Hinweise[0].Seit);
        hf.Ist = 3;
        hl.PflegeHinweise(tag.AddDays(1));
        Pruefe("abgelaufen", tag.AddDays(1), hl.Daten.Hinweise[0].Bis);
        Pruefe("aufgefuellt", HinweisEnde.Aufgefuellt, hl.Daten.Hinweise[0].Ende);
        Pruefe("was fehlte", 2, hl.Daten.Hinweise[0].Fehlend);
        hf.Ist = 1;
        hl.PflegeHinweise(tag.AddDays(1).AddSeconds(20));
        Pruefe("gleich wieder unter Soll: neuer Hinweis, alter bleibt abgelaufen", "2/True/True", hl.Daten.Hinweise.Count + "/" + (hl.Daten.Hinweise[0].Bis != null) + "/" + (hl.Daten.Hinweise[1].Bis == null));
        hf.Soll = 1;
        hl.PflegeHinweise(tag.AddDays(2));
        Pruefe("Soll gesenkt", HinweisEnde.SollGesenkt, hl.Daten.Hinweise[1].Ende);
        hf.Soll = 5;
        hl.PflegeHinweise(tag.AddDays(3));
        Pruefe("spaeter neuer Hinweis", 3, hl.Daten.Hinweise.Count);
        hf.Soll = 1;
        hl.PflegeHinweise(tag.AddDays(3).AddSeconds(30));
        Pruefe("auch ganz kurzer Hinweis bleibt", "3/True", hl.Daten.Hinweise.Count + "/" + (hl.Daten.Hinweise[2].Bis != null));
        hf.Soll = 5;
        hl.PflegeHinweise(tag.AddDays(4));
        hl.Loesche(hf);
        hl.PflegeHinweise(tag.AddDays(5));
        Pruefe("Filament geloescht", HinweisEnde.FilamentGeloescht, hl.Daten.Hinweise[3].Ende);
        Pruefe("Name bleibt", "Test H", hl.Daten.Hinweise[3].Name);
        for (int i = 0; i < 600; i++) hl.Daten.Hinweise.Add(new SollHinweis { FilamentId = "x", Seit = tag, Bis = tag.AddMinutes(i) });
        hl.PflegeHinweise(tag.AddDays(6));
        Pruefe("Verlauf begrenzt", 500, hl.Daten.Hinweise.Count);
        Pruefe("neueste bleiben", true, hl.Daten.Hinweise.Any(x => x.Name == "Test H"));

        // Prognose
        var pl = new Lager(new Datenbestand());
        Pruefe("Vorgabe: Warnung unter 7 Tagen", 7, pl.WarnTage);
        pl.WarnTage = 10; // die Beispiele unten rechnen mit 10 Tagen
        var pf = Fil("P", 5, 0);
        pl.Daten.Filamente.Add(pf);
        Pruefe("ohne Buchung keine Prognose", null, pl.Berechne(pf, tag));
        pl.SpuleLeer(pf, tag);
        Pruefe("erste leere Spule sagt nichts ueber das Tempo", null, pl.Berechne(pf, tag));
        pl.SpuleLeer(pf, tag.AddDays(10));
        Pruefe("Tempo seit der ersten Spule", 100.0, pl.Berechne(pf, tag.AddDays(10)).ProTagG);
        Pruefe("3 Spulen reichen 30 Tage", 30.0, pl.Berechne(pf, tag.AddDays(10)).Tage);
        Pruefe("noch keine Warnung", 0, pl.Warnungen(tag.AddDays(10)).Count);
        pl.SpuleLeer(pf, tag.AddDays(20));
        pl.SpuleLeer(pf, tag.AddDays(30));
        var am30 = tag.AddDays(30);
        Pruefe("genau 10 Tage: keine Warnung", "10/0", pl.Berechne(pf, am30).Tage + "/" + pl.Warnungen(am30).Count);
        pl.WarnTage = 11;
        Pruefe("Grenze 11: Warnung", 1, pl.Warnungen(am30).Count);
        pl.WarnTage = 0;
        Pruefe("Grenze 0: aus", 0, pl.Warnungen(am30).Count);
        pl.WarnTage = 10;
        var pp = new Produkt { Name = "Box" };
        pp.Materialien.Add(new ProduktMaterial { FilamentId = pf.Id, Gramm = 300 });
        string druck = pl.DruckBuchen(pp, 1, am30);
        Pruefe("Druck zaehlt zum Tempo und mindert den Rest", "110/700/6", Math.Round(pl.Berechne(pf, am30).ProTagG) + "/" + pl.Berechne(pf, am30).RestG + "/" + pl.Berechne(pf, am30).GanzeTage);
        Pruefe("Druck loest Warnung aus", true, pl.Warnungen(am30).Single().Leerlauf != null);
        pl.PflegeHinweise(am30);
        Pruefe("Leerlauf offen", "1/6/", pl.Daten.Leerlauf.Count + "/" + pl.Daten.Leerlauf[0].Tage + "/" + pl.Daten.Leerlauf[0].Bis);
        Pruefe("Leerlauf unveraendert", false, pl.PflegeHinweise(am30));
        pl.Rueckgaengig(druck);
        pl.PflegeHinweise(am30);
        Pruefe("nach Rueckgaengig", LeerlaufEnde.ReichtWieder, pl.Daten.Leerlauf[0].Ende);
        pl.DruckBuchen(pp, 1, am30);
        pl.PflegeHinweise(am30);
        pf.Ist = 2;
        pl.PflegeHinweise(am30);
        Pruefe("Leerlauf aufgefuellt", "2/Aufgefuellt", pl.Daten.Leerlauf.Count + "/" + pl.Daten.Leerlauf[1].Ende);
        pf.Ist = 1;
        pl.PflegeHinweise(am30);
        pl.SpuleLeer(pf, am30);
        pl.PflegeHinweise(am30);
        Pruefe("letzte Spule leer", "Aufgebraucht/0", pl.Daten.Leerlauf[2].Ende + "/" + pl.Warnungen(am30).Count);
        pf.Ist = 1;
        pl.PflegeHinweise(am30);
        Pruefe("ohne Verbrauch wird das Tempo langsamer", true, pl.Berechne(pf, am30.AddDays(20)).Tage > pl.Berechne(pf, am30).Tage);
        Pruefe("lange kein Verbrauch: keine Prognose", null, pl.Berechne(pf, am30.AddDays(40)));
        pl.TempoTage = 7;
        Pruefe("kuerzerer Zeitraum, hoeheres Tempo", Math.Round(2000 / 7.0, 6), Math.Round(pl.Berechne(pf, am30).ProTagG, 6));
        pl.TempoTage = 30;
        pl.Loesche(pf);
        pl.PflegeHinweise(am30);
        Pruefe("Leerlauf: Filament geloescht", LeerlaufEnde.FilamentGeloescht, pl.Daten.Leerlauf[3].Ende);
        var gross = Fil("Q", 1, 2);
        pl.Daten.Filamente.Add(gross);
        var pq = new Produkt { Name = "Riese" };
        pq.Materialien.Add(new ProduktMaterial { FilamentId = gross.Id, Gramm = 700 });
        pl.DruckBuchen(pq, 1, am30);
        Pruefe("erster Druck: mindestens 7 Tage angesetzt", "100/3", pl.Berechne(gross, am30).ProTagG + "/" + pl.Berechne(gross, am30).GanzeTage);
        Pruefe("beide Hinweise zum selben Filament", "2/2", pl.Warnungen(am30).Count + "/" + pl.Warnungen(am30).Select(x => x.Schluessel).Distinct().Count());
        pl.DruckBuchen(pq, 1, am30);
        Pruefe("mehr gebucht als da", "0/Laut Buchung leer", pl.Berechne(gross, am30).GanzeTage + "/" + Filamentbestand.Text.Reicht(0, pl.Berechne(gross, am30).RestG, false));
        Pruefe("Text Tage", "Reicht noch 1 Tag|Reicht noch 6 Tage|Reicht keinen Tag mehr", Filamentbestand.Text.Reicht(1, 9, false) + "|" + Filamentbestand.Text.Reicht(6, 9, false) + "|" + Filamentbestand.Text.Reicht(0, 9, false));

        // Doppelte erkennen
        var c = Fil("C", 1, 1);
        lager.Daten.Filamente.Add(c);
        var gleich = Fil("c", 1, 1);
        Pruefe("Dublette", c, lager.FindeGleiches(gleich));
        gleich.Farbe = "#00FF00";
        Pruefe("andere Farbe", null, lager.FindeGleiches(gleich));

        // Gruppen: mehrere je Filament, überstehen Speichern und Laden
        var gl = new Lager(new Datenbestand());
        var g1 = Fil("G1", 1, 1);
        var g2 = Fil("G2", 2, 1);
        gl.Daten.Filamente.Add(g1);
        gl.Daten.Filamente.Add(g2);
        var regal = new Gruppe { Name = "Regal 1" };
        var kunden = new Gruppe { Name = "kunden" };
        gl.Daten.Gruppen.Add(regal);
        gl.Daten.Gruppen.Add(kunden);
        Func<Lager, Filament, string> gruppenVon = (l, x) => string.Join("|", l.GruppenVon(x).Select(y => y.Name));
        gl.SetzeGruppen(g1, new[] { regal.Id, kunden.Id, "gibt es nicht" });
        gl.SetzeGruppen(g2, new[] { regal.Id });
        Pruefe("in zwei Gruppen, sortiert", "kunden|Regal 1", gruppenVon(gl, g1));
        gl.SetzeGruppen(g1, new[] { regal.Id });
        gl.SetzeGruppen(g1, new[] { regal.Id });
        Pruefe("Gruppe verlassen, nichts doppelt", "Regal 1/2", gruppenVon(gl, g1) + "/" + regal.FilamentIds.Count);
        Pruefe("Gruppenname vergeben", true, gl.GruppeGibtEs("REGAL 1", null));
        Pruefe("eigener Name bleibt erlaubt", false, gl.GruppeGibtEs("Regal 1", regal));
        var gsp = new Speicher(Path.Combine(args[0], "gruppentest-" + Guid.NewGuid().ToString("N")));
        gsp.Speichern(gl.Daten);
        var gneu = new Lager(gsp.Laden());
        Pruefe("Gruppen geladen", "2/Regal 1", gneu.Daten.Gruppen.Count + "/" + gruppenVon(gneu, gneu.Finde(g2.Id)));
        string gxml = File.ReadAllText(gsp.Datei);
        int von = gxml.IndexOf("<Gruppen>"), bis = gxml.IndexOf("</Gruppen>") + "</Gruppen>".Length;
        File.WriteAllText(gsp.Datei, gxml.Remove(von, bis - von));
        Pruefe("Datei ohne Gruppen lesbar", "0/2", gsp.Laden().Gruppen.Count + "/" + gsp.Laden().Filamente.Count);
        Directory.Delete(gsp.Ordner, true);
        gl.Loesche(g1);
        Pruefe("gelöschtes Filament verlässt die Gruppe", 1, regal.FilamentIds.Count);
        gl.Leeren();
        Pruefe("Zurücksetzen löscht Gruppen", 0, gl.Daten.Gruppen.Count);

        // Alternativen: Verweis, Hinweise, Speichern und Löschen
        var al = new Lager(new Datenbestand());
        var a1 = Fil("A1", 0, 1);
        var a2 = Fil("A2", 2, 1);
        var a3 = Fil("A3", 0, 0);
        al.Daten.Filamente.AddRange(new[] { a1, a2, a3 });
        Pruefe("ohne Alternative", 0, al.AlternativenZu(a1).Count);
        a2.AlternativeFuerId = a1.Id;
        a3.AlternativeFuerId = a1.Id;
        Pruefe("zwei Alternativen", 2, al.AlternativenZu(a1).Count);
        Pruefe("Verweis gilt nur in eine Richtung", 0, al.AlternativenZu(a2).Count);
        var aw = al.Warnungen(new DateTime(2026, 6, 1));
        Pruefe("Hinweis bleibt trotz Alternative", 1, aw.Count);
        Pruefe("Hinweis nennt nur Alternativen im Bestand", a2.Id, string.Join(",", aw[0].Alternativen.Select(x => x.Id)));
        // Ampel: rot unter Soll, gelb bald leer, grün mit Alternativen gedeckt
        Func<string> ampel = () => string.Join(",", al.Warnungen(new DateTime(2026, 6, 1)).Select(x => x.F.Bezeichnung + ":" + x.Stufe));
        Pruefe("Ampel: Alternative deckt genau", "A1:Gruen", ampel());
        var gruen = al.Warnungen(new DateTime(2026, 6, 1))[0].Schluessel;
        a1.Soll = 2;
        Pruefe("Ampel: Summe zählt", "A1:Gruen", ampel());
        a1.Soll = 3;
        Pruefe("Ampel: Alternative reicht nicht", "A1:Rot", ampel());
        var rot = al.Warnungen(new DateTime(2026, 6, 1))[0];
        Pruefe("Ampel: Grün zu Rot wird neu gemeldet, Rot zu Grün nicht", "True/True", (rot.Schluessel != gruen) + "/" + rot.Bekannt.Contains(gruen));
        a1.Ist = 1;
        Pruefe("Ampel: eigener Bestand zählt mit", "A1:Gruen", ampel());
        a1.Ist = 0;
        a1.Soll = 1;
        a2.Soll = 3;
        Pruefe("Ampel: Rot vor Grün", "A2:Rot,A1:Gruen", ampel());
        a2.Soll = 1;
        Pruefe("Ampel: Prognose ist gelb", Ampel.Gelb, new Warnung { F = a1, Leerlauf = new Prognose { RestG = 100, ProTagG = 50 } }.Stufe);
        var asp = new Speicher(Path.Combine(args[0], "alternativtest-" + Guid.NewGuid().ToString("N")));
        asp.Speichern(al.Daten);
        var aneu = new Lager(asp.Laden());
        Pruefe("Alternativen geladen", 2, aneu.AlternativenZu(aneu.Finde(a1.Id)).Count);
        Pruefe("ohne Verweis steht nichts in der Datei", 2, File.ReadAllText(asp.Datei).Split(new[] { "<AlternativeFuerId" }, StringSplitOptions.None).Length - 1);
        Directory.Delete(asp.Ordner, true);
        al.Loesche(a1);
        Pruefe("Löschen entfernt den Verweis", true, a2.AlternativeFuerId == null && a3.AlternativeFuerId == null);

        // Kalenderwochen an Jahresgrenzen
        int jahr;
        Pruefe("KW 1.1.2027", 53, Statistik.Kalenderwoche(new DateTime(2027, 1, 1), out jahr));
        Pruefe("KW-Jahr 1.1.2027", 2026, jahr);
        Pruefe("KW 30.12.2024", 1, Statistik.Kalenderwoche(new DateTime(2024, 12, 30), out jahr));
        Pruefe("KW-Jahr 30.12.2024", 2025, jahr);
        Pruefe("KW 22.12.2026", 52, Statistik.Kalenderwoche(tag, out jahr));
        Pruefe("Sonntag gehoert zur Woche", new DateTime(2026, 12, 21), Statistik.Anfang(Zeitraum.Woche, new DateTime(2026, 12, 27, 23, 59, 0)));

        // Jede Buchung landet in genau einer Periode
        var viele = Enumerable.Range(0, 800).Select(i => new Buchung { Zeit = tag.AddDays(-i), Gramm = 1, Material = "PLA", FilamentId = "x" }).ToList();
        foreach (Zeitraum z in Enum.GetValues(typeof(Zeitraum)))
            Pruefe("Summe " + z, 800, Statistik.Fenster(z, tag, 130, 0).Sum(q => Statistik.In(viele, q, null).Count()));
        Pruefe("Monate", "Jan", Statistik.Fenster(Zeitraum.Monat, tag, 12, 0)[0].Kurz);
        Pruefe("Materialfilter", 0, Statistik.In(viele, Statistik.Hole(Zeitraum.Jahr, tag), "PETG").Count());

            // Top 5: nur die letzten 30 Tage, je Filament zusammengezählt, meistverbrauchtes zuerst
            Func<string, int, double, Buchung> verbrauch = (id, vorTagen, menge) => new Buchung { FilamentId = id, FilamentName = "F" + id, Material = "PLA", Farbe = "#111111", Zeit = tag.AddDays(-vorTagen), Gramm = menge };
            var fuerTop = new[]
            {
                verbrauch("1", 1, 10), verbrauch("2", 2, 50), verbrauch("3", 3, 30), verbrauch("4", 4, 20), verbrauch("5", 5, 60), verbrauch("6", 6, 5),
                verbrauch("1", 29, 35), verbrauch("6", 30, 900), verbrauch("7", 45, 900), verbrauch("8", 1, 0)
            };
            Pruefe("Top 5", "F5 60|F2 50|F1 45|F3 30|F4 20", string.Join("|", Statistik.Top(fuerTop, tag, 30, 5).Select(x => x.Name + " " + x.Gramm)));
            Pruefe("Top 5 leer", 0, Statistik.Top(new Buchung[0], tag, 30, 5).Count);

        // Zahlen
        double g;
        Pruefe("1 kg", true, Text.LiesGewicht("1 kg", out g)); Pruefe("= 1000", 1000.0, g);
        Text.LiesGewicht("0,75kg", out g); Pruefe("0,75kg", 750.0, g);
        Text.LiesGewicht("1.000 g", out g); Pruefe("1.000 g", 1000.0, g);
        Text.LiesGewicht("750", out g); Pruefe("750", 750.0, g);
        Text.LiesGewicht("1", out g); Pruefe("1", 1000.0, g);
        Pruefe("Unsinn", false, Text.LiesGewicht("abc", out g));
        Text.LiesZahl("12,5", out g); Pruefe("12,5", 12.5, g);
        Text.LiesZahl("12.5", out g); Pruefe("12.5", 12.5, g);
        Text.LiesZahl("0.125", out g); Pruefe("0.125", 0.125, g);
        Pruefe("negativ", false, Text.LiesZahl("-3", out g));
        foreach (var t in Katalog.Gewichte(lager.Daten)) Pruefe("Gewicht lesbar " + t, true, Text.LiesGewicht(t, out g) && Text.Gewicht(g) == t);

        // Farben
        Pruefe("Palette 48", 48, Farben.Palette.Length);
        foreach (var f in Farben.Palette) Pruefe("Farbname", f.Name, Farben.Name(f.Hex));
        Pruefe("Farbfilter: aehnliche zusammen, Reihenfolge der Palette", "Rot,Blau",
            string.Join(",", Farben.Vorhandene(new[] { "#1D4ED8", "#1E4FD6", "#D01717", null, "xyz" }).Select(f => f.Name)));
        Pruefe("Farbfilter: leer", 0, Farben.Vorhandene(new string[0]).Count);
        Pruefe("Farbfilter: ohne Farbe", true, Farben.Naechste(null) == null && Farben.Naechste("") == null);
        Pruefe("kurz", "#FF0000", Farben.Normal("f00"));
        Pruefe("ungueltig", null, Farben.Normal("xyz"));

        // Sortieren nach Spalten
        var sortLager = new Lager(new Datenbestand());
        foreach (var t in new[] { new { N = "C", G = 750, I = 2, S = 1 }, new { N = "A", G = 1000, I = 1, S = 4 }, new { N = "D", G = 1000, I = 0, S = 1 }, new { N = "B", G = 250, I = 1, S = 1 } })
            sortLager.Daten.Filamente.Add(new Filament { Hersteller = t.N, Material = "PLA", Bezeichnung = "PLA", SpulengewichtG = t.G, Ist = t.I, Soll = t.S });
        Func<Filament, Ampel> sortStufe = f => f.Fehlend > 0 ? Ampel.Rot : f.Hersteller == "B" ? Ampel.Gelb : Ampel.Keine;
        Func<Spalte, bool, string> folge = (sp1, ab) => string.Join("", sortLager.Sortiert(sp1, ab, sortStufe).Select(f => f.Hersteller));
        Pruefe("Sortieren Filament", "ABCD|DCBA", folge(Spalte.Filament, false) + "|" + folge(Spalte.Filament, true));
        Pruefe("Sortieren Spule", "BCAD|ADCB", folge(Spalte.Spule, false) + "|" + folge(Spalte.Spule, true));
        Pruefe("Sortieren Ist", "DABC|CABD", folge(Spalte.Ist, false) + "|" + folge(Spalte.Ist, true));
        Pruefe("Sortieren Soll", "BCDA|ABCD", folge(Spalte.Soll, false) + "|" + folge(Spalte.Soll, true));
        Pruefe("Sortieren Status", "CBDA|ADBC", folge(Spalte.Status, false) + "|" + folge(Spalte.Status, true));

        // Eigene Farben
        var farbLager = new Lager(new Datenbestand());
        int farbMeldungen = 0;
        farbLager.FarbenGeaendert += () => farbMeldungen++;
        Pruefe("Farbe ohne Farbton", "Bitte zuerst oben eine Farbe wählen.", farbLager.FarbFehler("Galaxy", null, null));
        Pruefe("Farbe ohne Namen", "Bitte einen Namen für die Farbe eingeben.", farbLager.FarbFehler("  ", "#1D4ED9", null));
        Pruefe("Farbe schon in der Palette", "Diese Farbe gibt es schon als \"Blau\".", farbLager.FarbFehler("Galaxy", "1d4ed8", null));
        Pruefe("Farbname aus der Palette", "Eine Farbe mit diesem Namen gibt es schon.", farbLager.FarbFehler("blau", "#1D4ED9", null));
        Pruefe("Farbe passt", "", farbLager.FarbFehler("Galaxy", "#1D4ED9", null));
        farbLager.NeueFarbe(" Galaxy ", "1d4ed9");
        var galaxy = farbLager.Daten.EigeneFarben[0];
        Pruefe("eigener Farbname", "Galaxy|Blau", Farben.Name("#1D4ED9") + "|" + Farben.Name("#1D4EDA"));
        Pruefe("eigene Farbe doppelt", "Diese Farbe gibt es schon als \"Galaxy\".", farbLager.FarbFehler("Anders", "#1D4ED9", null));
        Pruefe("eigener Name doppelt", "Eine Farbe mit diesem Namen gibt es schon.", farbLager.FarbFehler("galaxy", "#1D4EDA", null));
        Pruefe("eigener Name bleibt", "", farbLager.FarbFehler("galaxy", galaxy.Hex, galaxy));
        Pruefe("Farbfilter: eigene getrennt und hinten", "Blau,Weinrot,Galaxy", string.Join(",", Farben.Vorhandene(new[] { "#1D4ED9", "#5E1224", "#1D4ED8" }).OrderBy(f => f.Fest ? 0 : 1).ThenBy(f => f.Name).Select(f => f.Anzeige)));
        Pruefe("Farbfilter: eigene zuletzt", "Galaxy", Farben.Vorhandene(new[] { "#1D4ED9", "#5E1224" }).Last().Anzeige);
        string farbOrdner = Path.Combine(args[0], "farbtest-" + Guid.NewGuid().ToString("N"));
        new Speicher(farbOrdner).Speichern(farbLager.Daten);
        var farbGeladen = new Lager(new Speicher(farbOrdner).Laden());
        Pruefe("eigene Farbe geladen", "Galaxy #1D4ED9 False", farbGeladen.Daten.EigeneFarben[0].Name + " " + farbGeladen.Daten.EigeneFarben[0].Hex + " " + farbGeladen.Daten.EigeneFarben[0].Fest);
        string farbDatei = Path.Combine(farbOrdner, "filaments.xml");
        File.WriteAllText(farbDatei, File.ReadAllText(farbDatei).Replace("#1D4ED9", "kaputt"));
        Pruefe("ungueltige eigene Farbe faellt weg", 0, new Speicher(farbOrdner).Laden().EigeneFarben.Count);
        Directory.Delete(farbOrdner, true);
        farbLager = new Lager(farbLager.Daten);
        farbLager.FarbenGeaendert += () => farbMeldungen++;
        farbLager.BenenneFarbe(galaxy, "Rot wie Wein ");
        Pruefe("umbenannt", "Rot wie Wein", Farben.Name("#1D4ED9"));
        farbLager.LoescheFarbe(galaxy);
        Pruefe("geloescht, wieder Standardname", "Blau", Farben.Name("#1D4ED9"));
        Pruefe("Farbmeldungen", 3, farbMeldungen);
        farbLager.NeueFarbe("Rest", "#123456");
        farbLager.Leeren();
        Pruefe("nach Zuruecksetzen keine eigenen Farben", 0, Farben.Eigene.Count);

        // Sprache: jeder Eintrag vollstaendig und mit denselben Platzhaltern
        Func<string, string> platz = x => string.Join("", System.Text.RegularExpressions.Regex.Matches(x, @"\{\d\}").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).Distinct().OrderBy(x2 => x2));
        foreach (var e in Sprache.Tafel) Pruefe("Platzhalter " + e.Key, platz(e.Key), e.Value.Trim() == "" ? "leer" : platz(e.Value));
        foreach (var f in Farben.Palette) Pruefe("Farbe uebersetzt " + f.Name, true, Sprache.Kennt(f.Name));
        var kopf = Sprache.Eintrag("Bestand");
        string gemeldet = null;
        kopf.PropertyChanged += (s, e) => gemeldet = kopf.Text;
        Sprache.Setze(true);
        Pruefe("Umschalten gemeldet", "Stock", gemeldet);
        Pruefe("engl. Spulen", "1 spool|3 spools", Text.Spulen(1) + "|" + Text.Spulen(3));
        Pruefe("engl. Gewicht", "2.3 kg|12.5 g", Text.Gewicht(2300) + "|" + Text.Gewicht(12.5));
        Pruefe("engl. Zeit", "22 Dec 2026, 10:00", Text.Zeitpunkt(tag));
        Pruefe("engl. Woche", "W52|Week 52, 2026 (21 Dec to 27 Dec)", Statistik.Hole(Zeitraum.Woche, tag).Kurz + "|" + Statistik.Hole(Zeitraum.Woche, tag).Lang);
        Pruefe("engl. Monat", "December 2026", Statistik.Hole(Zeitraum.Monat, tag).Lang);
        Pruefe("engl. Farbe", "Red", Farben.Name("#D01717"));
        Pruefe("engl. Prognose", "1 day left|6 days left|Had 6 days left", Text.Reicht(1, 9, false) + "|" + Text.Reicht(6, 9, false) + "|" + Text.Reicht(6, 9, true));
        Text.LiesZahl("12.5", out g); Pruefe("engl. 12.5", 12.5, g);
        Text.LiesZahl("0,75", out g); Pruefe("engl. 0,75", 0.75, g);
        Text.LiesGewicht("1,000 g", out g); Pruefe("engl. 1,000 g", 1000.0, g);
        Text.LiesGewicht("1.000 kg", out g); Pruefe("engl. 1.000 kg", 1000.0, g);
        Pruefe("engl. Unsinn", false, Text.LiesZahl("1,2,3", out g));
        foreach (var t in Katalog.Gewichte(lager.Daten)) Pruefe("engl. Gewicht lesbar " + t, true, Text.LiesGewicht(t, out g) && Text.Gewicht(g) == t);
        Pruefe("Bauteile englisch, eigene bleiben", true, Katalog.Bauteile(lager.Daten).Contains("Base plate") && Katalog.Bauteile(lager.Daten).Contains("Koerper"));
        Sprache.Setze(false);
        Pruefe("zurueck", "Bestand/2,3 kg", kopf.Text + "/" + Text.Gewicht(2300));
        // Speichern, Laden, Sicherung
        string ordner = Path.Combine(args[0], "speichertest-" + Guid.NewGuid().ToString("N"));
        var sp = new Speicher(ordner);
        Pruefe("leer", 0, sp.Laden().Filamente.Count);
        sp.Speichern(lager.Daten);
        c.Ist = 7;
        sp.Speichern(lager.Daten);
        var geladen = sp.Laden();
        Pruefe("geladen Ist", 7, geladen.Filamente[0].Ist);
        Pruefe("geladen Bauteil", "Bodenplatte", geladen.Produkte[0].Materialien[0].Bauteil);
        Pruefe("geladen Zeit", tag, geladen.Buchungen[0].Zeit);
        Pruefe("kein Hinweis", null, sp.Hinweis);
        File.WriteAllText(sp.Datei, "<Datenbestand><kaputt");
        geladen = sp.Laden();
        Pruefe("Sicherung geladen", 1, geladen.Filamente[0].Ist);
        Pruefe("Hinweis da", true, sp.Hinweis != null);
        Pruefe("Defekte Datei aufgehoben", 1, Directory.GetFiles(ordner, "*damaged*").Length);
        sp.Speichern(geladen);
        File.WriteAllText(sp.Datei, "");
        Pruefe("Sicherung weiter gut", 1, sp.Laden().Filamente.Count);

        // Einstellungen
        Pruefe("Vorgabe: gross starten", false, sp.LadeEinstellungen().KleinStarten);
        Pruefe("Vorgabe: kein Platz", null, sp.LadeEinstellungen().KleinX);
        sp.Speichern(new Einstellungen { KleinStarten = true });
        sp.Speichern(new Einstellungen { KleinStarten = true, KleinX = -120, KleinY = 640, Dunkel = true });
        Pruefe("klein starten", true, sp.LadeEinstellungen().KleinStarten);
        Pruefe("Platz X", -120, sp.LadeEinstellungen().KleinX);
        Pruefe("Platz Y", 640, sp.LadeEinstellungen().KleinY);
        Pruefe("dunkel", true, sp.LadeEinstellungen().Dunkel);
        Pruefe("Vorgabe deutsch", false, sp.LadeEinstellungen().Englisch);
        sp.Speichern(new Einstellungen { Englisch = true });
        Pruefe("englisch gespeichert", true, sp.LadeEinstellungen().Englisch);
        // Datei einer aelteren Programmversion ohne die neue Angabe
        File.WriteAllText(sp.EinstellungsDatei, "<Einstellungen><KleinStarten>true</KleinStarten><KleinX>5</KleinX></Einstellungen>");
        Pruefe("alte Datei: klein", true, sp.LadeEinstellungen().KleinStarten);
        Pruefe("alte Datei: hell", false, sp.LadeEinstellungen().Dunkel);
        Pruefe("alte Datei: Leiste nicht im Vordergrund", true, sp.LadeEinstellungen().KleinVerdeckbar);
        Pruefe("Vorgabe: Leiste nicht im Vordergrund", true, new Einstellungen().KleinVerdeckbar);
        sp.Speichern(new Einstellungen { KleinVerdeckbar = false });
        Pruefe("eingeschaltet bleibt eingeschaltet", false, sp.LadeEinstellungen().KleinVerdeckbar);
        File.WriteAllText(sp.EinstellungsDatei, "<Einstellungen><KleinStarten>true</KleinStarten></Einstellungen>");
        Pruefe("alte Datei: Vorgaben 7 und 30 Tage", "7/30", sp.LadeEinstellungen().WarnTage + "/" + sp.LadeEinstellungen().TempoTage);
        sp.Speichern(new Einstellungen { WarnTage = 0, TempoTage = 60 });
        Pruefe("Grenzen gespeichert", "0/60", sp.LadeEinstellungen().WarnTage + "/" + sp.LadeEinstellungen().TempoTage);
        Pruefe("Bestand unberuehrt", 1, sp.Laden().Filamente.Count);
        File.WriteAllText(sp.EinstellungsDatei, "<kaputt");
        Pruefe("kaputte Einstellungen", false, sp.LadeEinstellungen().KleinStarten);
        File.WriteAllText(sp.EinstellungsDatei, "");
        Pruefe("leere Einstellungen", false, sp.LadeEinstellungen().KleinStarten);

        // Zuruecksetzen: alles weg, Einstellungen und fremde Dateien bleiben
        sp.Speichern(new Einstellungen { Dunkel = true });
        string bild = Path.Combine(sp.Bilder, Guid.NewGuid().ToString("N") + ".png"), fremd = Path.Combine(sp.Bilder, "Urlaub.png");
        File.WriteAllText(bild, "x");
        File.WriteAllText(fremd, "x");
        sp.Speichern(lager.Daten);
        sp.Speichern(lager.Daten);
        using (File.Open(bild, FileMode.Open, FileAccess.Read, FileShare.None))
            Pruefe("gesperrtes Bild gemeldet", Path.GetFileName(bild), string.Join("|", sp.Zuruecksetzen()));
        Pruefe("beim zweiten Mal alles weg", 0, sp.Zuruecksetzen().Count);
        Pruefe("Bestand leer", 0, sp.Laden().Filamente.Count + sp.Laden().Produkte.Count + sp.Laden().Buchungen.Count);
        Pruefe("Sicherung weg", false, File.Exists(sp.Sicherung));
        Pruefe("defekte Kopien weg", 0, Directory.GetFiles(ordner, "*damaged*").Length);
        Pruefe("Bild weg", false, File.Exists(bild));
        Pruefe("fremde Datei bleibt", true, File.Exists(fremd));
        Pruefe("Einstellungen bleiben", true, sp.LadeEinstellungen().Dunkel);
        lager.Leeren();
        Pruefe("Lager leer", 0, lager.Daten.Filamente.Count);
        Directory.Delete(ordner, true);

        // Umzug des Datenordners vom frueheren Programmnamen
        string dok = Path.Combine(args[0], "umzugtest-" + Guid.NewGuid().ToString("N"));
        string alterOrdner = Path.Combine(dok, "Filamentbestand"), neuerOrdner = Path.Combine(dok, "SpoolKeeper");
        Directory.CreateDirectory(dok);
        Pruefe("Umzug: ganz neu", neuerOrdner, Speicher.Finde(dok, true));
        Pruefe("Umzug: legt nichts an", 0, Directory.GetFileSystemEntries(dok).Length);
        var u1 = new Speicher(alterOrdner);
        var bestand1 = new Datenbestand();
        bestand1.Filamente.Add(Fil("Umzug", 5, 1));
        u1.Speichern(bestand1);
        u1.Speichern(bestand1);
        u1.Speichern(new Einstellungen { Dunkel = true });
        File.WriteAllText(Path.Combine(u1.Bilder, "a.png"), "bild");
        Pruefe("Umzug: anderes Programm offen", alterOrdner, Speicher.Finde(dok, false));
        Pruefe("Umzug: dann unveraendert", true, File.Exists(u1.Datei) && !Directory.Exists(neuerOrdner));
        using (File.Open(u1.Datei, FileMode.Open, FileAccess.Read, FileShare.None))
            Pruefe("Umzug: Datei gesperrt", alterOrdner, Speicher.Finde(dok, true));
        Pruefe("Umzug: danach alles da", 5, new Speicher(alterOrdner).Laden().Filamente[0].Ist);
        Directory.CreateDirectory(neuerOrdner);
        File.WriteAllText(Path.Combine(neuerOrdner, "Notiz.txt"), "x");
        Pruefe("Umzug: fremder Ordner gleichen Namens", alterOrdner, Speicher.Finde(dok, true));
        Pruefe("Umzug: fremde Datei bleibt", true, File.Exists(Path.Combine(neuerOrdner, "Notiz.txt")) && File.Exists(u1.Datei));
        File.Delete(Path.Combine(neuerOrdner, "Notiz.txt"));
        Pruefe("Umzug: klappt", neuerOrdner, Speicher.Finde(dok, true));
        var u2 = new Speicher(neuerOrdner);
        Pruefe("Umzug: Inhalt", "5/True/bild/True/False", u2.Laden().Filamente[0].Ist + "/" + u2.LadeEinstellungen().Dunkel + "/" + File.ReadAllText(Path.Combine(u2.Bilder, "a.png")) + "/" + File.Exists(u2.Sicherung) + "/" + Directory.Exists(alterOrdner));
        Pruefe("Umzug: zweiter Start", neuerOrdner, Speicher.Finde(dok, true));
        new Speicher(alterOrdner).Speichern(new Datenbestand()); // eine alte Programmversion hat wieder leer angefangen
        Pruefe("Umzug: neuer Ordner hat Vorrang", 5, new Speicher(Speicher.Finde(dok, true)).Laden().Filamente[0].Ist);
        Directory.Delete(dok, true);

        // Englische Dateinamen: Fassungen frueherer Versionen werden umbenannt
        string no = Path.Combine(dok, "namen");
        Func<string, string> pfad = x => Path.Combine(no, x);
        Func<Speicher> frisch = () => new Speicher(no, true);
        Func<string> namen = () => string.Join(" ", Directory.GetFileSystemEntries(no).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal));
        const string alleNeu = "filaments.backup.xml filaments.xml pictures settings.xml";
        var n1 = frisch();
        Pruefe("Namen: ganz neu", "pictures", namen());
        Pruefe("Erster Start: leerer Ordner", true, frisch().ErsterStart);
        bestand1.Filamente[0].Ist = 5;
        n1.Speichern(bestand1);
        bestand1.Filamente[0].Ist = 6;
        n1.Speichern(bestand1);
        n1.Speichern(new Einstellungen { Englisch = true });
        File.WriteAllText(Path.Combine(n1.Bilder, "a.png"), "bild");
        Pruefe("Namen: alle englisch", alleNeu, namen());
        Pruefe("Erster Start: danach nicht mehr", false, frisch().ErsterStart);
        Func<Speicher, string> inhalt = x => x.Laden().Filamente[0].Ist + "/" + x.LadeEinstellungen().Englisch + "/" + File.ReadAllText(Path.Combine(x.Bilder, "a.png")) + "/" + (x.Hinweis == null);
        foreach (var fassung in new[] { "filamentbestand.xml|filamentbestand.sicherung.xml", "filaments.xml|filaments.sicherung.xml" })
        {
            string dn = fassung.Split('|')[0], sn = fassung.Split('|')[1];
            string alleAlt = string.Join(" ", new[] { "Bilder", "einstellungen.xml", sn, dn }.OrderBy(x => x, StringComparer.Ordinal));
            if (dn != "filaments.xml") File.Move(pfad("filaments.xml"), pfad(dn));
            File.Move(pfad("filaments.backup.xml"), pfad(sn));
            File.Move(pfad("settings.xml"), pfad("einstellungen.xml"));
            Directory.Move(pfad("pictures"), pfad("Bilder"));
            Pruefe("Namen: ohne Umbenennen lesbar " + dn, "6/True/bild/True", inhalt(new Speicher(no)));
            Pruefe("Namen: dabei nichts geaendert " + dn, alleAlt, namen());
            using (File.Open(pfad(sn), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (File.Open(pfad("einstellungen.xml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (File.Open(Path.Combine(pfad("Bilder"), "a.png"), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (dn == "filaments.xml" ? null : File.Open(pfad(dn), FileMode.Open, FileAccess.Read, FileShare.Read))
                Pruefe("Namen: alles gesperrt, geht trotzdem " + dn, "6/True/bild/True", inhalt(frisch()));
            Pruefe("Namen: gesperrt bleibt alt " + dn, alleAlt, namen());
            Speicher weiter;
            using (File.Open(pfad(sn), FileMode.Open, FileAccess.Read, FileShare.Read)) weiter = frisch();
            weiter.Speichern(bestand1);
            Pruefe("Namen: keine doppelte Sicherung " + dn, "filaments.xml pictures settings.xml|" + sn, string.Join(" ", namen().Split(' ').Where(x => x != sn)) + "|" + Path.GetFileName(weiter.Sicherung));
            Pruefe("Namen: Inhalt danach " + dn, "6/True/bild/True", inhalt(frisch()));
            Pruefe("Namen: alles umbenannt " + dn, alleNeu, namen());
        }
        Directory.Move(pfad("pictures"), pfad("Bilder"));
        Directory.CreateDirectory(pfad("pictures"));
        Pruefe("Namen: leerer neuer Bilderordner stoert nicht", "6/True/bild/True", inhalt(frisch()));
        Pruefe("Namen: danach nur einer", alleNeu, namen());
        File.Move(pfad("filaments.backup.xml"), pfad("filamentbestand.sicherung.xml"));
        File.Delete(pfad("filaments.xml"));
        Pruefe("Erster Start: nicht bei alter Sicherung", false, new Speicher(no).ErsterStart);
        Pruefe("Namen: nur alte Sicherung da", 1, frisch().Laden().Filamente.Count);
        Pruefe("Namen: daraus wiederhergestellt", alleNeu, namen());
        File.WriteAllText(pfad("filamentbestand.xml"), "alt");
        File.WriteAllText(pfad("filaments.sicherung.xml"), "alt");
        File.WriteAllText(pfad("filamentbestand.defekt-1.xml"), "alt");
        Pruefe("Namen: neue Datei hat Vorrang", 1, frisch().Laden().Filamente.Count);
        Pruefe("Namen: Zuruecksetzen raeumt auch alte weg", "0 filaments.xml pictures settings.xml", frisch().Zuruecksetzen().Count + " " + namen());
        Directory.CreateDirectory(alterOrdner);
        File.WriteAllText(Path.Combine(alterOrdner, "filamentbestand.xml"), "x");
        Pruefe("Namen: Ordnerumzug mit alten Dateinamen", neuerOrdner, Speicher.Finde(dok, true));
        Pruefe("Namen: Ordner mit alten Dateinamen wird erkannt", neuerOrdner, Speicher.Finde(dok, false));
        Directory.Delete(dok, true);

        Console.WriteLine(anzahl + " Pruefungen, " + fehler + " Fehler");
        return fehler == 0 ? 0 : 1;
    }
}
