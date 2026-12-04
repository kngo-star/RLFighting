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
//   mono simcheck.exe techniques [massRatio] [episoden] → Wirksamkeit jeder Technik pro Stil (docs/TECHNIKEN.md)
//   (dafür zusätzlich Calibration.cs, CalibrationData.*.cs und SimValidation.cs mitkompilieren)
//   Mit CSV-Pfad: schreibt Baseline-Episoden (alle Grössen 1.0–1.8) im selben Format wie Unity → analysis/analyze_episodes.py
// Gibt die Erfolgsrate einer einfachen Politik pro Szenario x Stil aus:
//   random = zufällige erlaubte Technik
//   flee   = zufällige Technik nur solange festgehalten/am Boden, sonst sofort wegrennen
// Ziel: weder 0 % noch 100 % überall – sonst gibt es für RL nichts zu lernen.
using System;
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
                                        && a != "fortgeschritten" && a != "experte" && !a.StartsWith("off="));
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
