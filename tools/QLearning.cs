// Tabellarisches Q-Learning auf dem Kampfmodell – OHNE Unity (läuft mit Mono/.NET).
// Bezug zum Kurs: gleiche Update-Regel wie in der FrozenLake-Übung
//     Q(s,a) ← Q(s,a) + α · [ r + γ^τ · max Q(s',a') − Q(s,a) ]      (τ = Dauer der Aktion in 0.1 s)
// mit ε-greedy Exploration, optimistischen Startwerten und Lernrate 1/√Besuche. Pro Kampfstil wird eine eigene Q-Tabelle gelernt.
//
//   mcs -out:qlearn.exe tools/QLearning.cs Assets/SelfDefenseRL/Scripts/Enums.cs \
//       Assets/SelfDefenseRL/Scripts/TechniqueLibrary.cs Assets/SelfDefenseRL/Scripts/CombatSimulation.cs
//   mono qlearn.exe <ausgabe-ordner> [episoden=40000] [dirty|x] [floor=0] [seed=1]
//
// Ausgabe:
//   learning_curve.csv   Erfolgsrate und Reward pro 1000 Trainings-Episoden und Stil
//   qlearning_eval.csv   Auswertung der gelernten (greedy) Policy, gleiches Format wie Unity/SimCheck
//                        → python analysis/analyze_episodes.py <ordner>/qlearning_eval.csv
//   policy_<Stil>.txt    die gelernte Policy in lesbarer Form (beste Aktion pro Zustand)
//
// Zustand (diskretisiert, 756 Zustände):
//   Lage (7: frei stehend, Handgelenk, Clinch/Wand, Umklammerung, Würgen, Mount, frei am Boden)
//   × Angreifer (3: normal, benommen, am Boden) × Distanz (3) × Wand im Rücken (2) × Grössenklasse (3) × eigene Gesundheit (2)
// Aktionen (32): 28 Technik-Aktionen (0 = "nur weglaufen") + 4 reine Bewegungen (stehen, hin, links, rechts)
using System;
using System.Globalization;
using System.IO;
using System.Text;
using SelfDefenseRL;

public static class QLearning
{
    const float Dt = 0.02f;
    const double Gamma = 0.98;      // Diskont pro 0.1 s Simulationszeit (nicht pro Entscheidung, siehe Step)
    const double AlphaMin = 0.03;   // Lernrate = max(AlphaMin, 1/√Besuche) pro Zustand-Aktions-Paar
    const double QInit = 1.0;       // optimistische Startwerte: jede Aktion wird mindestens ausprobiert
    const int NStates = 7 * 3 * 3 * 2 * 3 * 2;
    static readonly int NTech = TechniqueLibrary.Count;
    static readonly int NActions = TechniqueLibrary.Count + 4;
    static readonly float[] Masses = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f };

    // gleiche Rewards wie DefenderAgent.cs
    const float REscape = 1f, RGrip = 0.2f, RKnock = 0.1f, RIncap = 0.3f, RImproved = 0.1f,
                PDamage = 0.5f, PWorse = 0.3f, PFail = 1f, PStep = 0.002f;

    static int ContextIndex(Context c)
    {
        switch (c)
        {
            case Context.Wrist: return 1;
            case Context.FrontPin: return 2;
            case Context.BearHug: return 3;
            case Context.Choke: return 4;
            case Context.GroundMount: return 5;
            case Context.GroundFree: return 6;
            default: return 0;
        }
    }
    static readonly string[] ContextNames = { "frei", "Handgelenk", "Clinch", "Umklammerung", "Würgen", "Mount", "Boden frei" };
    static readonly string[] AttNames = { "normal", "benommen", "am Boden" };

    static int State(CombatSimulation s)
    {
        int ctx = ContextIndex(s.CurrentContext());
        int att = s.AttDown > 0f ? 2 : (s.AttStun > 0f ? 1 : 0);
        float d = s.Distance;
        int dist = d < 1.0f ? 0 : (d < 2.0f ? 1 : 2);
        int wall = s.SpaceBehind() < 0.6f ? 1 : 0;
        int mass = s.MassRatio < 1.27f ? 0 : (s.MassRatio < 1.53f ? 1 : 2);
        int hp = s.DefHealth < 0.5f ? 1 : 0;
        return ((((ctx * 3 + att) * 3 + dist) * 2 + wall) * 3 + mass) * 2 + hp;
    }

    static bool Allowed(CombatSimulation s, int a)
    {
        if (a < NTech) return s.IsTechniqueAvailable(a);
        return s.CanMove; // reine Bewegungen nur, wenn man sich bewegen kann
    }

    static string ActionName(int a)
    {
        if (a == 0) return "weglaufen";
        if (a < NTech) return TechniqueLibrary.All[a].Name;
        return new[] { "stehen bleiben", "auf Angreifer zu", "seitlich links", "seitlich rechts" }[a - NTech];
    }

    /// <summary>
    /// Führt eine Aktion aus und gibt den Reward bis zum nächsten Entscheidungspunkt zurück.
    /// units = verstrichene Zeit in Einheiten von 0.1 s. Eine Technik dauert länger als ein Schritt,
    /// deshalb wird nach ZEIT diskontiert und bestraft (Semi-MDP), nicht pro Entscheidung.
    /// </summary>
    static double Step(CombatSimulation s, int a, out double units)
    {
        float t0 = s.Time;
        MoveAction mv; int tech;
        if (a < NTech) { tech = a; mv = MoveAction.AwayFromAttacker; }
        else { tech = 0; mv = new[] { MoveAction.Stay, MoveAction.TowardAttacker, MoveAction.StrafeLeft, MoveAction.StrafeRight }[a - NTech]; }
        s.ApplyDecision(mv, tech, Dt);
        for (int k = 0; k < 5 && !s.Done; k++) s.Tick(Dt);
        while (!s.Done && s.DefBusy > 0f) s.Tick(Dt); // warten, bis die Technik fertig ist
        var e = s.ConsumeEvents();
        units = Math.Max(1.0, (s.Time - t0) / 0.1);
        double r = -PStep * units - PDamage * e.DamageTaken + RGrip * e.GripsReleased + RKnock * e.Knockdowns
                   - PWorse * e.PositionWorsened + RImproved * e.PositionImproved;
        if (e.Incapacitated) r += RIncap;
        if (e.Success) r += REscape;
        if (e.Failed) r -= PFail;
        return r;
    }

    static int Greedy(double[,] q, CombatSimulation s, int state, Random rng)
    {
        int best = -1; double bv = double.NegativeInfinity;
        for (int a = 0; a < NActions; a++)
        {
            if (!Allowed(s, a)) continue;
            double v = q[state, a] + rng.NextDouble() * 1e-9; // Gleichstand zufällig auflösen
            if (v > bv) { bv = v; best = a; }
        }
        return best < 0 ? 0 : best;
    }

    static int RandomAllowed(CombatSimulation s, Random rng)
    {
        int choice = 0, seen = 0;
        for (int a = 0; a < NActions; a++)
            if (Allowed(s, a)) { seen++; if (rng.Next(seen) == 0) choice = a; }
        return choice;
    }

    static double MaxQ(double[,] q, CombatSimulation s, int state)
    {
        double bv = double.NegativeInfinity;
        for (int a = 0; a < NActions; a++)
            if (Allowed(s, a) && q[state, a] > bv) bv = q[state, a];
        return double.IsNegativeInfinity(bv) ? 0.0 : bv;
    }

    public static void Main(string[] args)
    {
        var inv = CultureInfo.InvariantCulture;
        string outDir = args.Length > 0 ? args[0] : "qlearning_out";
        int episodes = args.Length > 1 ? int.Parse(args[1]) : 40000;
        bool dirty = args.Length > 2 && args[2] == "dirty";
        float floor = args.Length > 3 ? float.Parse(args[3], inv) : 0f;
        int seed = args.Length > 4 ? int.Parse(args[4]) : 1;
        Directory.CreateDirectory(outDir);

        var curve = new StringBuilder("style,episode,success_rate,avg_reward,epsilon\n");
        var eval = new StringBuilder();
        eval.Append("scenario,style,mass_ratio,strength_ratio,success,end_reason,time,health_left,attacker_damage,damage_taken,times_grabbed,takedowns,time_pinned_wall,first_release_time,decisive_technique,dirty_tricks");
        foreach (var pre in new[] { "uses_", "hits_", "releases_", "knockdowns_", "wallturns_" })
            for (int i = 1; i < NTech; i++) eval.Append(',').Append(pre).Append(TechniqueLibrary.All[i].Name);
        eval.Append('\n');

        Console.WriteLine($"Q-Learning: {episodes} Episoden pro Stil, α=max({AlphaMin}, 1/√n), γ={Gamma} pro 0.1 s, seed={seed}, {NStates} Zustände × {NActions} Aktionen, dirty={dirty}, floor={floor}");
        Console.WriteLine("{0,-11}{1,10}{2,10}{3,10}", "Stil", "Start", "Ende", "Greedy");

        string only = Environment.GetEnvironmentVariable("QL_STYLE");   // optional: nur diesen Stil trainieren
        bool trace = Environment.GetEnvironmentVariable("QL_TRACE") == "1"; // optional: erste gescheiterte Auswertungs-Episode ausgeben
        for (int st = 0; st < EnumCounts.Styles; st++)
        {
            var style = (Style)st;
            if (!string.IsNullOrEmpty(only) && style.ToString() != only) continue;
            var rng = new Random(100 * seed + st);
            var sim = new CombatSimulation(1000 * seed + st);
            sim.S.DirtyTricksForAll = dirty; sim.S.MassScalingFloor = floor; sim.S.StrengthScalingFloor = floor;
            var q = new double[NStates, NActions];
            var visits = new int[NStates, NActions];
            for (int i = 0; i < NStates; i++) for (int j = 0; j < NActions; j++) q[i, j] = QInit;

            int wins = 0; double rewardSum = 0; double first = -1, last = 0;
            for (int ep = 1; ep <= episodes; ep++)
            {
                // ε fällt linear von 1.0 auf 0.05 über die ersten 70 % des Trainings
                double eps = Math.Max(0.05, 1.0 - 0.95 * ep / (0.7 * episodes));
                float m = 1.0f + 0.8f * (float)rng.NextDouble();
                sim.Reset((Scenario)rng.Next(EnumCounts.Scenarios), style, m, (float)Math.Pow(m, 1.3) * 1.1f);
                sim.ConsumeEvents();
                int s = State(sim);
                while (!sim.Done)
                {
                    int a = rng.NextDouble() < eps ? RandomAllowed(sim, rng) : Greedy(q, sim, s, rng);
                    double r = Step(sim, a, out double units);
                    rewardSum += r;
                    int s2 = State(sim);
                    double target = sim.Done ? r : r + Math.Pow(Gamma, units) * MaxQ(q, sim, s2);
                    double alpha = Math.Max(AlphaMin, 1.0 / Math.Sqrt(++visits[s, a]));
                    q[s, a] += alpha * (target - q[s, a]);
                    s = s2;
                }
                if (sim.Success) wins++;
                if (ep % 1000 == 0)
                {
                    double rate = wins / 1000.0;
                    curve.Append(style).Append(',').Append(ep).Append(',').Append(rate.ToString("0.###", inv)).Append(',')
                         .Append((rewardSum / 1000.0).ToString("0.###", inv)).Append(',').Append(eps.ToString("0.###", inv)).Append('\n');
                    if (first < 0) first = rate;
                    last = rate;
                    wins = 0; rewardSum = 0;
                }
            }

            // ---- Auswertung der gelernten Policy (greedy, kein Lernen, keine Exploration)
            int evalWins = 0, evalN = 0;
            foreach (var m in Masses)
                for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                    for (int ep = 0; ep < 200; ep++)
                    {
                        float str = (float)Math.Pow(m, 1.3) * 1.1f;
                        sim.Reset((Scenario)sc, style, m, str);
                        sim.ConsumeEvents();
                        var log = trace ? new StringBuilder() : null;
                        while (!sim.Done)
                        {
                            int sIdx0 = State(sim), act = Greedy(q, sim, sIdx0, rng);
                            if (log != null && log.Length < 6000)
                                log.AppendLine($"  t={sim.Time:0.0} {ContextNames[ContextIndex(sim.CurrentContext())],-12} att={(sim.AttDown > 0f ? "Boden" : sim.AttStun > 0f ? "benommen" : "normal"),-8} d={sim.Distance:0.0} wand={sim.SpaceBehind():0.0} dmgA={sim.AttDamage:0.00} → {ActionName(act)} (Q={q[sIdx0, act]:0.00})");
                            Step(sim, act, out _);
                        }
                        if (trace && !sim.Success) { Console.WriteLine($"--- gescheitert: {style} {sim.Scenario} m={m} ({sim.EndReason})"); Console.WriteLine(log); trace = false; }
                        evalN++; if (sim.Success) evalWins++;
                        eval.Append(sim.Scenario).Append(',').Append(sim.Style).Append(',')
                            .Append(m.ToString("0.###", inv)).Append(',').Append(str.ToString("0.###", inv)).Append(',')
                            .Append(sim.Success ? 1 : 0).Append(',').Append(sim.EndReason).Append(',')
                            .Append(sim.Time.ToString("0.##", inv)).Append(',').Append(Math.Max(0f, sim.DefHealth).ToString("0.###", inv)).Append(',')
                            .Append(sim.AttDamage.ToString("0.###", inv)).Append(',').Append(sim.DamageTakenTotal.ToString("0.###", inv)).Append(',')
                            .Append(sim.TimesGrabbed).Append(',').Append(sim.Takedowns).Append(',')
                            .Append(sim.TimePinnedToWall.ToString("0.##", inv)).Append(',').Append(sim.FirstReleaseTime.ToString("0.##", inv)).Append(',')
                            .Append(sim.Success ? TechniqueLibrary.All[sim.DecisiveTechnique].Name : "").Append(',').Append(dirty ? 1 : 0);
                        foreach (var arr in new[] { sim.TechniqueUses, sim.TechniqueHits, sim.TechniqueReleases, sim.TechniqueKnockdowns, sim.TechniqueWallTurns })
                            for (int i = 1; i < NTech; i++) eval.Append(',').Append(arr[i]);
                        eval.Append('\n');
                    }
            Console.WriteLine("{0,-11}{1,9:0}%{2,9:0}%{3,9:0}%", style, first * 100, last * 100, 100.0 * evalWins / evalN);

            // ---- Policy lesbar ausgeben (mittlere Grösse, gesund, Angreifer normal, keine Wand)
            var pol = new StringBuilder();
            pol.AppendLine($"Gelernte Policy für {style} (beste Aktion pro Zustand; nur besuchte Zustände, Grössenklasse mittel, gesund)");
            for (int ctx = 0; ctx < 7; ctx++)
                for (int att = 0; att < 3; att++)
                    for (int dist = 0; dist < 3; dist++)
                    {
                        int sIdx = ((((ctx * 3 + att) * 3 + dist) * 2 + 0) * 3 + 1) * 2 + 0;
                        int best = -1; double bv = 0; bool visited = false;
                        for (int a = 0; a < NActions; a++)
                            if (visits[sIdx, a] > 0) { visited = true; if (best < 0 || q[sIdx, a] > bv) { bv = q[sIdx, a]; best = a; } }
                        if (!visited) continue;
                        pol.AppendLine($"  {ContextNames[ctx],-13} Angreifer {AttNames[att],-9} Distanz {new[] { "<1m", "1-2m", ">2m" }[dist],-5} → {ActionName(best),-18} (Q = {bv.ToString("0.00", inv)})");
                    }
            File.WriteAllText(Path.Combine(outDir, $"policy_{style}.txt"), pol.ToString());
        }

        File.WriteAllText(Path.Combine(outDir, "learning_curve.csv"), curve.ToString());
        File.WriteAllText(Path.Combine(outDir, "qlearning_eval.csv"), eval.ToString());
        Console.WriteLine("geschrieben nach: " + outDir);
    }
}
