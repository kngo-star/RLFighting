// Schneller Plausibilitäts-Check des Kampfmodells OHNE Unity (läuft mit Mono/.NET).
//   mcs -out:simcheck.exe tools/SimCheck.cs Assets/SelfDefenseRL/Scripts/Enums.cs \
//       Assets/SelfDefenseRL/Scripts/TechniqueLibrary.cs Assets/SelfDefenseRL/Scripts/CombatSimulation.cs \
//       Assets/SelfDefenseRL/Scripts/TechniqueRanking.cs
//   mono simcheck.exe [massRatio] [random|flee] [baseline.csv|-] [massScalingFloor] [dirty] [calibrated]
//   mono simcheck.exe validate [episoden]      → Gegenwehr vs. Nichtstun (altes + kalibriertes Modell), schreibt docs/VALIDIERUNG.md
//   Zusatz-Argument "classic" (irgendwo): ursprünglicher Technik-Katalog und keine Stärken pro Stil → muss genau wie
//   vor Dezember 2026 rechnen (Prüfung nach CLAUDE.md). Ohne "classic": voller Katalog mit Stärken (Standard).
//   Zusatz-Argument "noskills": voller Katalog, aber ohne Stärken/Verteidigung pro Stil.
//   Realismus-Schalter (Standard alle an, "classic" schaltet alle aus):
//     "norealism" = alle aus; "off=force,stress,attacker,injuries,env" = einzelne aus;
//     "kurs" / "fortgeschritten" / "experte" = Erfahrung der kleineren Person (Standard experte).
//   "massfloor=0.5" = jede Technik verliert mindestens so viel Wirkung mit der Grösse wie MassScaling 0.5 (auch Augen, Leiste)
//   mono simcheck.exe massfloor [episoden] [datei.md] → Test: hängen die Stil-Ranglisten an Augen/Leiste/Kehlkopf? (docs/EMPFINDLICHE_ZIELE.md)
//   "sensitive=0.5" = Schaden und Betäubung dieser Techniken × 0.5; "stuncap=0.6" = Betäubung jeder Technik höchstens 0.6
//   mono simcheck.exe techniques [massRatio] [episoden] → Wirksamkeit jeder Technik pro Stil (docs/TECHNIKEN.md)
//   (dafür zusätzlich Calibration.cs, CalibrationData.*.cs und SimValidation.cs mitkompilieren)
//   Mit CSV-Pfad: schreibt Baseline-Episoden (alle Grössen 1.0–1.8) im selben Format wie Unity → analysis/analyze_episodes.py
// Gibt die Erfolgsrate einer einfachen Politik pro Szenario x Stil aus:
//   random = zufällige erlaubte Technik
//   flee   = zufällige Technik nur solange festgehalten/am Boden, sonst sofort wegrennen
// Ziel: weder 0 % noch 100 % überall – sonst gibt es für RL nichts zu lernen.
using System;
using System.Collections.Generic;
using SelfDefenseRL;

public static class SimCheck
{
    static bool skills = true; // Stärken und Verteidigung pro Stil (Standard)
    public static void Main(string[] args)
    {
        bool classic = Array.IndexOf(args, "classic") >= 0;
        bool noSkills = classic || Array.IndexOf(args, "noskills") >= 0;
        if (classic || Array.IndexOf(args, "norealism") >= 0) CombatSimulation.Settings.Defaults.AllOff();
        foreach (var a in args)
        {
            if (a == "kurs") CombatSimulation.Settings.Defaults.Experience = Experience.Kurs;
            if (a == "fortgeschritten") CombatSimulation.Settings.Defaults.Experience = Experience.Fortgeschritten;
            if (a == "experte") CombatSimulation.Settings.Defaults.Experience = Experience.Experte;
            if (a.StartsWith("sensitive=")) ScaleSensitive(float.Parse(a.Substring(10), System.Globalization.CultureInfo.InvariantCulture));
            if (a.StartsWith("stuncap=")) CapStun(float.Parse(a.Substring(8), System.Globalization.CultureInfo.InvariantCulture));
            if (a.StartsWith("massfloor="))
                CombatSimulation.Settings.Defaults.MassScalingFloor = float.Parse(a.Substring(10), System.Globalization.CultureInfo.InvariantCulture);
            if (!a.StartsWith("off=")) continue;
            foreach (var f in a.Substring(4).Split(','))
            {
                if (f == "force") CombatSimulation.Settings.Defaults.ForceData = false;
                if (f == "stress") CombatSimulation.Settings.Defaults.Stress = false;
                if (f == "attacker") CombatSimulation.Settings.Defaults.AttackerTypes = false;
                if (f == "injuries") CombatSimulation.Settings.Defaults.Injuries = false;
                if (f == "env") CombatSimulation.Settings.Defaults.EnvironmentVariation = false;
            }
        }
        args = Array.FindAll(args, a => a != "classic" && a != "noskills" && a != "norealism" && a != "kurs"
                                        && a != "fortgeschritten" && a != "experte" && !a.StartsWith("off=") && !a.StartsWith("massfloor=") && !a.StartsWith("sensitive=") && !a.StartsWith("stuncap="));
        skills = !noSkills;
        if (args.Length > 0 && args[0] == "techniques")
        {
            float m = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 1.5f;
            int eps = args.Length > 2 ? int.Parse(args[2]) : 300;
            string md = TechniqueRanking.Run(m, eps, !classic, skills);
            Console.WriteLine(md);
            if (args.Length > 3) System.IO.File.WriteAllText(args[3], md);
            return;
        }
        if (args.Length > 0 && args[0] == "massfloor")
        {
            int n = args.Length > 1 ? int.Parse(args[1]) : 400;
            string md = MassFloorReport(n, !classic);
            Console.WriteLine(md);
            if (args.Length > 2) System.IO.File.WriteAllText(args[2], md);
            return;
        }
        if (args.Length > 0 && args[0] == "validate")
        {
            int n = args.Length > 1 ? int.Parse(args[1]) : 200;
            var legacy = SimValidation.Run(false, n, 7, !classic, skills);
            var calibrated = SimValidation.Run(true, n, 7, !classic, skills);
            string report = SimValidation.Report(legacy, calibrated, n);
            Console.WriteLine(report);
            System.IO.File.WriteAllText(args.Length > 2 ? args[2] : "docs/VALIDIERUNG.md", report);
            return;
        }
        bool calibratedMode = Array.IndexOf(args, "calibrated") >= 0;
        float mass = args.Length > 0 ? float.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 1.5f;
        float strength = (float)Math.Pow(mass, 1.3) * 1.1f;
        int episodes = 1000;
        bool dirty = args.Length > 4 && args[4] == "dirty";
        float floor = args.Length > 3 ? float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 0f;
        if (args.Length > 2 && args[2] != "-") { WriteCsv(args[2], args.Length > 1 && args[1] == "flee", floor, dirty, Array.IndexOf(args, "calibrated") >= 0, !classic); return; }
        bool flee = args.Length > 1 && args[1] == "flee";
        var rng = new Random(1);
        var sim = new CombatSimulation(42);
        sim.S.MassScalingFloor = floor; sim.S.StrengthScalingFloor = floor;
        sim.S.Calibrated = calibratedMode;
        sim.S.ExtendedTechniques = !classic;
        sim.S.StyleSkills = skills;
        const float dt = 0.02f;

        Console.WriteLine($"Politik={(flee ? "flee" : "random")}, massRatio={mass:0.00}, strengthRatio={strength:0.00}, {episodes} Episoden je Zelle, Modell={(calibratedMode ? "kalibriert" : "alt")}{(classic ? ", Katalog=ursprünglich" : "")}{(!classic && !skills ? ", ohne Stärken pro Stil" : "")}\n");
        Console.Write("{0,-16}", "Szenario");
        for (int st = 0; st < EnumCounts.Styles; st++) Console.Write("{0,11}", ((Style)st).ToString());
        Console.WriteLine();

        for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
        {
            Console.Write("{0,-16}", ((Scenario)sc).ToString());
            for (int st = 0; st < EnumCounts.Styles; st++)
            {
                int wins = 0;
                for (int ep = 0; ep < episodes; ep++)
                {
                    sim.Reset((Scenario)sc, (Style)st, mass, strength);
                    while (!sim.Done)
                    {
                        // zufällige erlaubte Technik (70 %), sonst nichts; Bewegung: weg, bei Wand seitlich
                        int choice = 0, seen = 0;
                        for (int i = 1; i < TechniqueLibrary.Count; i++)
                            if (sim.IsTechniqueAvailable(i)) { seen++; if (rng.Next(seen) == 0) choice = i; }
                        if (rng.NextDouble() > 0.7) choice = 0;
                        if (flee && sim.Grip == GripType.None && !sim.DefGrounded) choice = 0;
                        if (flee && sim.DefGrounded && sim.Grip == GripType.None) choice = TechniqueLibrary.IndexOf("StandUp");
                        var move = MoveAction.AwayFromAttacker;
                        if (sim.SpaceBehind() < 0.5f) move = rng.NextDouble() < 0.5 ? MoveAction.StrafeLeft : MoveAction.StrafeRight;
                        sim.ApplyDecision(move, choice, dt);
                        for (int k = 0; k < 5 && !sim.Done; k++) sim.Tick(dt);
                    }
                    if (sim.Success) wins++;
                }
                Console.Write("{0,10:0}%", 100.0 * wins / episodes);
            }
            Console.WriteLine();
        }
    }

    /// <summary>Techniken gegen empfindliche Ziele (Augen, Leiste, Kehlkopf, Gesicht, Biss): fast kraftunabhängig im Modell.</summary>
    public static bool IsSensitiveTarget(Technique t) => t.Damage > 0f && t.MassScaling < 0.2f;

    /// <summary>Test: Schaden und Betäubung der Techniken gegen empfindliche Ziele × f.</summary>
    static void ScaleSensitive(float f)
    {
        foreach (var t in TechniqueLibrary.All)
            if (t != null && IsSensitiveTarget(t)) { t.Damage *= f; t.StunFactor *= f; }
    }

    /// <summary>Test: Betäubung jeder Technik höchstens c (vorher bis 1.6).</summary>
    static void CapStun(float c)
    {
        foreach (var t in TechniqueLibrary.All) if (t != null) t.StunFactor = Math.Min(t.StunFactor, c);
    }

    /// <summary>Ø Fluchtquote (Politik flee) pro Stil über alle Szenarien.</summary>
    static double[] StyleRates(float mass, float massFloor, float strengthFloor, int episodes, bool extended)
    {
        var res = new double[EnumCounts.Styles];
        float strength = (float)Math.Pow(mass, 1.3) * 1.1f;
        for (int st = 0; st < EnumCounts.Styles; st++)
        {
            var rng = new Random(1 + st);
            var sim = new CombatSimulation(42 + 13 * st);
            sim.S.MassScalingFloor = massFloor; sim.S.StrengthScalingFloor = strengthFloor;
            sim.S.ExtendedTechniques = extended;
            sim.S.StyleSkills = skills;
            int wins = 0, total = 0;
            for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                for (int ep = 0; ep < episodes; ep++)
                {
                    sim.Reset((Scenario)sc, (Style)st, mass, strength);
                    while (!sim.Done)
                    {
                        int choice = Policy(sim, rng, true, out var move);
                        sim.ApplyDecision(move, choice, 0.02f);
                        for (int k = 0; k < 5 && !sim.Done; k++) sim.Tick(0.02f);
                    }
                    if (sim.Success) wins++;
                    total++;
                }
            res[st] = 100.0 * wins / total;
        }
        return res;
    }

    static string MassFloorReport(int episodes, bool extended)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# Test: Wie sehr hängen die Ergebnisse an Augen, Leiste und Kehlkopf?");
        sb.AppendLine();
        sb.AppendLine($"*Automatisch erzeugt mit `mono simcheck.exe massfloor {episodes} docs/EMPFINDLICHE_ZIELE.md` (SimCheck.cs). Nicht von Hand ändern.*");
        sb.AppendLine();
        sb.AppendLine("Krav Maga und Wing Tsun liegen in allen Auswertungen vorne. Beide haben viele Techniken gegen empfindliche Ziele. " +
                      "Im Modell gelten für diese Techniken zwei Annahmen: (1) Sie wirken fast unabhängig von der Grösse des Angreifers " +
                      "(`MassScaling` unter 0.2) und (2) sie betäuben stark (`StunFactor` 1.2–1.6, eine Gerade 0.4). " +
                      "Hier wird jede Annahme einzeln abgeschwächt. Politik *flee*: zufällige erlaubte Technik, solange festgehalten, sonst wegrennen " +
                      $"({episodes} Episoden je Szenario und Stil, Ø über alle 6 Szenarien). Alle Realismus-Erweiterungen (MODELL.md 3c) sind an. Rang in Klammern.");
        sb.AppendLine();
        sb.Append("Betroffene Techniken:");
        foreach (var t in TechniqueLibrary.All)
            if (t != null && IsSensitiveTarget(t))
                sb.Append($" `{t.Name}` (MassScaling {t.MassScaling.ToString("0.00", inv)}, StunFactor {t.StunFactor.ToString("0.0", inv)}),");
        sb.Length--; sb.AppendLine(".");
        sb.AppendLine();

        // Teil A: Kraftabhängigkeit
        var a = new List<KeyValuePair<string, double[]>>();
        foreach (float f in new[] { 0f, 0.5f, 1f })
            a.Add(new KeyValuePair<string, double[]>(f == 0f ? "wie im Modell" : (f == 1f ? "alle voll kraftabhängig" : "mind. 0.5"), StyleRates(1.5f, f, f, episodes, extended)));
        sb.AppendLine("## A. Annahme 1: kraftunabhängig");
        sb.AppendLine();
        sb.AppendLine("Jede Technik verliert mit der Grösse des Angreifers mindestens so viel Wirkung wie mit `MassScaling` (und `StrengthScaling`) = x. " +
                      "«alle voll kraftabhängig» = auch ein Stoss in die Augen wirkt gegen einen 1.5-mal so schweren Angreifer nur noch zu 2/3. Grösse 1.5×.");
        sb.AppendLine();
        Table(sb, a, inv);

        // Teil B: Wirkung
        var b = new List<KeyValuePair<string, double[]>>();
        foreach (float f in new[] { 1f, 0.5f, 0.33f, 0.25f })
        {
            var saved = new List<float[]>();
            foreach (var t in TechniqueLibrary.All) saved.Add(t == null ? null : new[] { t.Damage, t.StunFactor });
            ScaleSensitive(f);
            b.Add(new KeyValuePair<string, double[]>(f == 1f ? "wie im Modell" : $"Wirkung × {f.ToString("0.##", inv)}", StyleRates(1.5f, 0f, 0f, episodes, extended)));
            for (int i = 0; i < saved.Count; i++) if (saved[i] != null) { TechniqueLibrary.All[i].Damage = saved[i][0]; TechniqueLibrary.All[i].StunFactor = saved[i][1]; }
        }
        sb.AppendLine("## B. Annahme 2: starke Wirkung");
        sb.AppendLine();
        sb.AppendLine("Schaden und Betäubung dieser Techniken werden verkleinert (× 0.5 = halb so wirksam wie angenommen). Grösse 1.5×.");
        sb.AppendLine();
        Table(sb, b, inv);
        return sb.ToString();
    }

    static void Table(System.Text.StringBuilder sb, List<KeyValuePair<string, double[]>> cols, System.Globalization.CultureInfo inv)
    {
        sb.Append("| Stil |"); foreach (var c in cols) sb.Append(" " + c.Key + " |"); sb.AppendLine();
        sb.Append("|---|"); foreach (var c in cols) sb.Append("---:|"); sb.AppendLine();
        var order = new int[EnumCounts.Styles];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        var first = cols[0].Value;
        Array.Sort(order, (x, y) => first[y].CompareTo(first[x]));
        foreach (int st in order)
        {
            sb.Append($"| {TechniqueRanking.StyleName((Style)st)} |");
            foreach (var c in cols)
            {
                int rank = 1;
                for (int o = 0; o < EnumCounts.Styles; o++) if (c.Value[o] > c.Value[st]) rank++;
                sb.Append($" {c.Value[st].ToString("0", inv)} % ({rank}) |");
            }
            sb.AppendLine();
        }
        sb.AppendLine();
    }

    static int Policy(CombatSimulation sim, Random rng, bool flee, out MoveAction move)
    {
        int choice = 0, seen = 0;
        for (int i = 1; i < TechniqueLibrary.Count; i++)
            if (sim.IsTechniqueAvailable(i)) { seen++; if (rng.Next(seen) == 0) choice = i; }
        if (rng.NextDouble() > 0.7) choice = 0;
        if (flee && sim.Grip == GripType.None && !sim.DefGrounded) choice = 0;
        if (flee && sim.DefGrounded && sim.Grip == GripType.None) choice = TechniqueLibrary.IndexOf("StandUp");
        move = MoveAction.AwayFromAttacker;
        if (sim.SpaceBehind() < 0.5f) move = rng.NextDouble() < 0.5 ? MoveAction.StrafeLeft : MoveAction.StrafeRight;
        return choice;
    }

    static void WriteCsv(string path, bool flee, float floor, bool dirty, bool calibrated, bool extended)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var rng = new Random(7); var sim = new CombatSimulation(11);
        sim.S.MassScalingFloor = floor; sim.S.StrengthScalingFloor = floor; sim.S.DirtyTricksForAll = dirty;
        sim.S.ExtendedTechniques = extended;
        sim.S.StyleSkills = skills;
        sim.S.Calibrated = calibrated;
        var sb = new System.Text.StringBuilder();
        sb.Append("scenario,style,mass_ratio,strength_ratio,success,end_reason,time,health_left,attacker_damage,damage_taken,times_grabbed,takedowns,time_pinned_wall,first_release_time,decisive_technique,dirty_tricks");
        foreach (var pre in new[] { "uses_", "hits_", "releases_", "knockdowns_", "wallturns_" })
            for (int i = 1; i < TechniqueLibrary.Count; i++) sb.Append(',').Append(pre).Append(TechniqueLibrary.All[i].Name);
        sb.Append(",calibrated\n");
        float[] masses = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f };
        foreach (var m in masses)
            for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                for (int st = 0; st < EnumCounts.Styles; st++)
                    for (int ep = 0; ep < 200; ep++)
                    {
                        float str = (float)Math.Pow(m, 1.3) * 1.1f;
                        sim.Reset((Scenario)sc, (Style)st, m, str);
                        while (!sim.Done)
                        {
                            int c = Policy(sim, rng, flee, out var mv);
                            sim.ApplyDecision(mv, c, 0.02f);
                            for (int k = 0; k < 5 && !sim.Done; k++) sim.Tick(0.02f);
                        }
                        sb.Append(sim.Scenario).Append(',').Append(sim.Style).Append(',')
                          .Append(m.ToString("0.###", inv)).Append(',').Append(sim.StrengthRatio.ToString("0.###", inv)).Append(',')
                          .Append(sim.Success ? 1 : 0).Append(',').Append(sim.EndReason).Append(',')
                          .Append(sim.Time.ToString("0.##", inv)).Append(',').Append(Math.Max(0f, sim.DefHealth).ToString("0.###", inv)).Append(',')
                          .Append(sim.AttDamage.ToString("0.###", inv)).Append(',').Append(sim.DamageTakenTotal.ToString("0.###", inv)).Append(',')
                          .Append(sim.TimesGrabbed).Append(',').Append(sim.Takedowns).Append(',')
                          .Append(sim.TimePinnedToWall.ToString("0.##", inv)).Append(',').Append(sim.FirstReleaseTime.ToString("0.##", inv)).Append(',')
                          .Append(sim.Success ? TechniqueLibrary.All[sim.DecisiveTechnique].Name : "").Append(',').Append(sim.S.DirtyTricksForAll ? 1 : 0);
                        foreach (var arr in new[] { sim.TechniqueUses, sim.TechniqueHits, sim.TechniqueReleases, sim.TechniqueKnockdowns, sim.TechniqueWallTurns })
                            for (int i = 1; i < TechniqueLibrary.Count; i++) sb.Append(',').Append(arr[i]);
                        sb.Append(',').Append(calibrated ? 1 : 0).Append('\n');
                    }
        System.IO.File.WriteAllText(path, sb.ToString());
        Console.WriteLine("geschrieben: " + path);
    }
}
