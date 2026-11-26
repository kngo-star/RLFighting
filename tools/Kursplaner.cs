// =====================================================================================
//  KURSPLANER – die Business-Anwendung unseres RL-Agenten
// =====================================================================================
//  Frage eines Arbeitgebers (z. B. Spital, Verkehrsbetrieb, Sicherheitsfirma):
//    "Unser Personal hat nur einen Kurstag Selbstschutz. Welche wenigen Techniken sollen wir trainieren,
//     damit sich die Leute in den Notlagen, die bei uns wirklich vorkommen, am ehesten befreien können?"
//
//  Vorgehen:
//    1. Berufsgruppe = wie oft welche Notlage vorkommt (Gewichte unten; ANNAHMEN, im echten Einsatz aus der
//       Vorfallstatistik des Kunden).
//    2. Stil-Empfehlung: Q-Learning pro Kampfstil, Erfolgsrate gewichtet nach den Notlagen der Berufsgruppe.
//    3. Kurs zusammenstellen: Start mit den Grundtechniken, die jeder kann (Deckung, Wegstossen, Aufstehen).
//       Dann Schritt für Schritt die Technik dazunehmen, mit der der RL-Agent am häufigsten entkommt.
//       Für jede Kandidaten-Technik wird der Agent neu trainiert (Q-Learning aus QLearningEinfach.cs).
//    4. Ergebnis: Kurs mit k Techniken im Vergleich zu "alle Techniken" und "untrainiert".
//
//  Ethik eingebaut: Augen stechen, Beissen und Kopfstoss sind ausgeschlossen (Verhältnismässigkeit,
//  bleibende Verletzungen). Weitere Techniken lassen sich ausschliessen, z. B. um zu prüfen,
//  wie stark das Ergebnis von einer einzelnen Technik abhängt (Sensitivität).
//
//  Kompilieren und starten (im Projektordner RLFighting):
//    S=Assets/SelfDefenseRL/Scripts
//    mcs -main:Kursplaner -out:kursplaner.exe tools/Kursplaner.cs tools/QLearningEinfach.cs $S/Enums.cs \
//        $S/TechniqueLibrary.cs $S/CombatSimulation.cs $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs
//    mono kursplaner.exe                 # alle Berufsgruppen, Kurs mit 5 Techniken (ca. 10 Min.)
//    mono kursplaner.exe Pflege 4        # nur eine Berufsgruppe, 4 Techniken
//    mono kursplaner.exe alle 5 FaceStrike   # FaceStrike ausschliessen (Sensitivität)
//
//  Ergebnis: analysis/kursplan/kursplan.md und kursplan.csv
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SelfDefenseRL;

public static class Kursplaner
{
    // Anteil der 6 Notlagen pro Berufsgruppe, Reihenfolge wie im Enum Scenario:
    //                                     Handgelenk  Wand   Umklammerung  Würgen  Boden  Ecke/Schläge
    static readonly Dictionary<string, double[]> Berufsgruppen = new Dictionary<string, double[]>
    {
        { "Pflege",       new[] { 0.40,       0.15,  0.10,         0.10,    0.05,  0.20 } }, // Patienten packen zu, verwirrt/aggressiv
        { "OeV",          new[] { 0.25,       0.20,  0.10,         0.10,    0.05,  0.30 } }, // Billettkontrolle, Pöbeleien im Zug
        { "Security",     new[] { 0.15,       0.20,  0.15,         0.15,    0.15,  0.20 } }, // Eingangskontrolle, Rangeleien, auch am Boden
        { "Detailhandel", new[] { 0.35,       0.15,  0.05,         0.10,    0.05,  0.30 } }, // Kasse, Ladendiebstahl, Schalter
    };

    static readonly string[] Grundtechniken = { "Guard", "PushOff", "StandUp" };       // kann jeder ohne Training
    static readonly string[] Unverhaeltnismaessig = { "EyePoke", "Bite", "Headbutt" }; // immer ausgeschlossen

    const int Episodes = 5000;      // Training pro Kandidat (Q-Learning)
    const int TestProNotlage = 150; // Test pro Notlage bei der Auswahl, am Schluss 300

    public static void Main(string[] args)
    {
        string nur = args.Length > 0 ? args[0] : "alle";
        int k = args.Length > 1 ? int.Parse(args[1]) : 5;
        var ausgeschlossen = new List<string>(Unverhaeltnismaessig);
        if (args.Length > 2) ausgeschlossen.AddRange(args[2].Split(','));
        string suffix = args.Length > 2 ? "_ohne_" + args[2].Replace(',', '_') : "";

        string folder = Path.Combine("analysis", "kursplan");
        Directory.CreateDirectory(folder);
        var md = new StreamWriter(Path.Combine(folder, $"kursplan{suffix}.md"));
        var csv = new StreamWriter(Path.Combine(folder, $"kursplan{suffix}.csv"));
        csv.WriteLine("berufsgruppe,schritt,technik,erfolgsrate");

        md.WriteLine("# Kursplan: Selbstschutz-Training pro Berufsgruppe\n");
        md.WriteLine($"Erzeugt mit `tools/Kursplaner.cs`. Kurs mit {k} Techniken plus Grundtechniken ({string.Join(", ", Grundtechniken)}). " +
                     $"Ausgeschlossen: {string.Join(", ", ausgeschlossen)}.\n");
        md.WriteLine("Die Anteile der Notlagen sind Annahmen. Im echten Einsatz kommen sie aus der Vorfallstatistik des Kunden.\n");

        // ---------------- 2. Erfolgsrate jedes Stils pro Notlage (einmal für alle Berufsgruppen) ----------------
        Console.WriteLine("Schritt 1: Q-Learning für alle 15 Stile ...");
        var stilProNotlage = new Dictionary<Style, double[]>();
        for (int st = 0; st < EnumCounts.Styles; st++)
            stilProNotlage[(Style)st] = ErfolgProNotlage((Style)st, null, 300, seeds: new[] { 1, 2 });

        foreach (var beruf in Berufsgruppen.Where(b => nur == "alle" || b.Key == nur))
        {
            double[] w = beruf.Value;
            Console.WriteLine($"\n=== {beruf.Key} ===");
            md.WriteLine($"## {beruf.Key}\n");
            md.WriteLine("Anteil der Notlagen: " + string.Join(", ",
                Enumerable.Range(0, 6).Select(i => $"{(Scenario)i} {w[i]:P0}")) + "\n");

            // Stil-Rangliste, gewichtet nach den Notlagen dieser Berufsgruppe
            var rangliste = stilProNotlage.Select(x => (stil: x.Key, rate: Gewichtet(x.Value, w)))
                                          .OrderByDescending(x => x.rate).ToList();
            md.WriteLine("**Passendste Kampfstile** (gewichtete Fluchtquote des trainierten Agenten):\n");
            md.WriteLine("| Rang | Stil | Fluchtquote |\n|---:|---|---:|");
            for (int i = 0; i < 5; i++) md.WriteLine($"| {i + 1} | {rangliste[i].stil} | {rangliste[i].rate:P0} |");
            md.WriteLine();

            // ---------------- 3. Kurs Schritt für Schritt zusammenstellen ----------------
            var kurs = new HashSet<int>(Grundtechniken.Select(TechniqueLibrary.IndexOf));
            var kandidaten = Enumerable.Range(1, TechniqueLibrary.Count - 1)
                .Where(i => !kurs.Contains(i))
                .Where(i => !ausgeschlossen.Contains(TechniqueLibrary.All[i].Name)).ToList();

            double basis = Gewichtet(ErfolgProNotlage(Style.Mixed, kurs, TestProNotlage, seeds: new[] { 1, 2 }), w);
            Console.WriteLine($"  nur Grundtechniken: {basis:P0}");
            csv.WriteLine($"{beruf.Key},0,Grundtechniken,{QLearningEinfach.Num(basis)}");
            md.WriteLine("**Kurs Schritt für Schritt** (jedes Mal die Technik, die am meisten bringt):\n");
            md.WriteLine("| Schritt | neue Technik | Fluchtquote mit Kurs |\n|---:|---|---:|");
            md.WriteLine($"| 0 | nur Grundtechniken | {basis:P0} |");

            for (int schritt = 1; schritt <= k; schritt++)
            {
                int beste = -1; double besteRate = -1;
                foreach (int t in kandidaten)
                {
                    var test = new HashSet<int>(kurs) { t };
                    double rate = Gewichtet(ErfolgProNotlage(Style.Mixed, test, TestProNotlage, seeds: new[] { 1, 2 }), w);
                    if (rate > besteRate) { besteRate = rate; beste = t; }
                }
                kurs.Add(beste); kandidaten.Remove(beste);
                string name = TechniqueLibrary.All[beste].Name;
                Console.WriteLine($"  + {name,-18} {besteRate:P0}");
                csv.WriteLine($"{beruf.Key},{schritt},{name},{QLearningEinfach.Num(besteRate)}");
                md.WriteLine($"| {schritt} | {name} ({TechniqueLibrary.All[beste].Description}) | {besteRate:P0} |");
            }

            // ---------------- 4. Vergleich mit neuen Zufallszahlen ----------------
            var alle = new HashSet<int>(Enumerable.Range(1, TechniqueLibrary.Count - 1)
                .Where(i => !ausgeschlossen.Contains(TechniqueLibrary.All[i].Name)));
            double mitKurs = Gewichtet(ErfolgProNotlage(Style.Mixed, kurs, 300, seeds: new[] { 3, 4, 5 }), w);
            double mitAllen = Gewichtet(ErfolgProNotlage(Style.Mixed, alle, 300, seeds: new[] { 3, 4, 5 }), w);
            double untrainiert = Gewichtet(stilProNotlage[Style.Untrained], w);
            md.WriteLine($"\n**Ergebnis:** Mit {k} Techniken entkommt der Agent in **{mitKurs:P0}** der Fälle. " +
                         $"Mit allen {alle.Count} erlaubten Techniken sind es {mitAllen:P0}, untrainiert {untrainiert:P0} " +
                         "(Test mit neuen Zufallszahlen, Mittel aus 3 Trainingsläufen).\n");
            Console.WriteLine($"  Kurs {mitKurs:P0} | alle Techniken {mitAllen:P0} | untrainiert {untrainiert:P0}");
            csv.WriteLine($"{beruf.Key},kurs,Kurs mit {k} Techniken,{QLearningEinfach.Num(mitKurs)}");
            csv.WriteLine($"{beruf.Key},alle,alle Techniken,{QLearningEinfach.Num(mitAllen)}");
            csv.WriteLine($"{beruf.Key},untrainiert,untrainiert,{QLearningEinfach.Num(untrainiert)}");
        }

        md.WriteLine("## Grenzen\n");
        md.WriteLine("- Ergebnis eines Simulationsmodells, keine Garantie für echte Situationen.");
        md.WriteLine("- Deeskalation und Flucht kommen in der Praxis zuerst. Der Kurs ergänzt sie nur für den Notfall.");
        md.WriteLine("- Die Auswahl hat Zufallsschwankungen von einigen Prozentpunkten. Nahe beieinander liegende Techniken sind gleichwertig.");
        md.Close(); csv.Close();
        Console.WriteLine($"\nGespeichert in {folder}/kursplan.md und kursplan.csv");
    }

    // Agent mit erlaubten Techniken trainieren (Q-Learning) und Fluchtquote pro Notlage messen.
    // Mittel über mehrere Trainingsläufe (Seeds), weil ein einzelner Lauf zufällig gut oder schlecht sein kann.
    static double[] ErfolgProNotlage(Style style, HashSet<int> kurs, int testEpisoden, int[] seeds)
    {
        var rates = new double[EnumCounts.Scenarios];
        foreach (int seed in seeds)
        {
            QLearningEinfach.Kurs = kurs;
            QLearningEinfach.Seed(seed);               // gleiche Zufallszahlen für alle Kandidaten = fairer Vergleich
            var Q = QLearningEinfach.Train(new CombatSimulation(seed: 100 + seed), style, Episodes, "epsilon");
            QLearningEinfach.TestEpisodes = testEpisoden;
            QLearningEinfach.Seed(1000 + seed);
            var testSim = new CombatSimulation(seed: 9999 + seed);
            for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                rates[sc] += QLearningEinfach.Test(testSim, style, (Scenario)sc, Q) / seeds.Length;
        }
        QLearningEinfach.Kurs = null;
        return rates;
    }

    static double Gewichtet(double[] rates, double[] w) => Enumerable.Range(0, rates.Length).Sum(i => rates[i] * w[i]);
}
