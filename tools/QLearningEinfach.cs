// =====================================================================================
//  EINFACHE Q-Learning-Version – ohne Unity, so wie im Unterricht (FrozenLake)
//  (ausführliche Version mit 3 Seeds und Rangliste: tools/QLearning.cs)
// =====================================================================================
//  Kompilieren und starten (im Projektordner RLFighting):
//
//    S=Assets/SelfDefenseRL/Scripts
//    mcs -out:qlearn_einfach.exe tools/QLearningEinfach.cs $S/Enums.cs $S/TechniqueLibrary.cs $S/CombatSimulation.cs \
//        $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs
//    mono qlearn_einfach.exe                       # 20000 Episoden pro Stil, epsilon-greedy
//    mono qlearn_einfach.exe 20000 softmax         # andere Exploration (Woche 11)
//    mono qlearn_einfach.exe 20000 ucb             # andere Exploration (Woche 11)
//    mono qlearn_einfach.exe 20000 epsilon kalibriert   # mit dem kalibrierten Modell (echte Daten)
//
//  Was aus dem Unterricht drinsteckt:
//    Woche 1   Agent, Umwelt, Reward, Diskontfaktor gamma
//    Woche 6   MDP: Zustand s, Aktion a, Übergang (= Simulation), Reward r
//    Woche 6/7 Q-Learning (Temporal Difference): Q(s,a) <- Q(s,a) + alpha * [r + gamma * max Q(s',a') - Q(s,a)]
//    Woche 6/7 Exploration vs. Exploitation: epsilon-greedy, epsilon sinkt von 1.0 auf 0.05
//    Woche 7   Erfolgsrate über viele Episoden, Training und Test getrennt
//    Woche 11  andere Exploration: Softmax und UCB
//    Woche 10  Episode endet bei Flucht/K.o. (terminated) oder nach 30 s (truncated)
//
//  Ergebnis: analysis/qlearning/<exploration>/lernkurve.csv und ergebnisse.csv
//            Grafik: python3 analysis/plot_qlearning.py analysis/qlearning/epsilon
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using SelfDefenseRL;

public static class QLearningEinfach
{
    // ---------------- Hyperparameter (Woche 7) ----------------
    const double Alpha = 0.1;    // Lernrate: wie stark ein neuer Wert den alten überschreibt
    const double Gamma = 0.99;   // Diskontfaktor: späte Rewards zählen weniger (gleich wie PPO in Unity)
    public static int TestEpisodes = 300; // Test pro Stil und Szenario, mit anderen Zufallszahlen als im Training

    static Random rng = new Random(1);
    public static void Seed(int seed) => rng = new Random(seed); // gleiche Zufallszahlen für faire Vergleiche

    // Optional: nur diese Techniken erlauben (z. B. die Techniken eines Firmenkurses, siehe tools/Kursplaner.cs).
    // null = alle Techniken des Stils.
    public static HashSet<int> Kurs = null;

    public static void Main(string[] args)
    {
        int episodes = args.Length > 0 ? int.Parse(args[0]) : 20000;
        string exploration = args.Length > 1 ? args[1] : "epsilon";        // epsilon | softmax | ucb
        bool calibrated = args.Length > 2 && args[2] == "kalibriert";

        string folder = Path.Combine("analysis", "qlearning", exploration + (calibrated ? "_kalibriert" : ""));
        Directory.CreateDirectory(folder);
        var curve = new StreamWriter(Path.Combine(folder, "lernkurve.csv"));
        var results = new StreamWriter(Path.Combine(folder, "ergebnisse.csv"));
        curve.WriteLine("style,episode,success_rate");
        results.WriteLine("style,scenario,random,qlearning");

        Console.WriteLine($"Q-Learning: {episodes} Episoden pro Stil, Exploration = {exploration}, Modell = {(calibrated ? "kalibriert" : "alt")}\n");
        Console.WriteLine("Stil          Zufall   Q-Learning");

        // Für jeden Kampfstil eine eigene Q-Tabelle lernen und danach vergleichen
        for (int st = 0; st < EnumCounts.Styles; st++)
        {
            var style = (Style)st;
            var sim = new CombatSimulation(seed: 100 + st);
            sim.S.Calibrated = calibrated;

            var Q = Train(sim, style, episodes, exploration, curve);

            // ---------------- Test: Zufall vs. gelernte Policy (ohne Exploration) ----------------
            var testSim = new CombatSimulation(seed: 9999 + st);               // andere Zufallszahlen als im Training
            testSim.S.Calibrated = calibrated;
            double randomTotal = 0, learnedTotal = 0;
            for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
            {
                double random = Test(testSim, style, (Scenario)sc, null);
                double learned = Test(testSim, style, (Scenario)sc, Q);
                results.WriteLine($"{style},{(Scenario)sc},{Num(random)},{Num(learned)}");
                randomTotal += random; learnedTotal += learned;
            }
            Console.WriteLine($"{style,-12} {randomTotal / 6,6:P0}   {learnedTotal / 6,6:P0}");
        }

        curve.Close(); results.Close();
        Console.WriteLine($"\nGespeichert in {folder}/");
    }

    // =====================================================================================
    //  TRAINING: die Schleife aus Woche 7 (FrozenLake), eine Q-Tabelle pro Stil
    // =====================================================================================
    public static double[,] Train(CombatSimulation sim, Style style, int episodes, string exploration, StreamWriter curve = null)
    {
        // ---------------- 1. Q-Tabelle mit 0 initialisieren ----------------
        var Q = new double[NumStates, TechniqueLibrary.Count];
        var visits = new int[NumStates, TechniqueLibrary.Count]; // nur für UCB

        int wins = 0;
        for (int ep = 1; ep <= episodes; ep++)
        {
            // Exploration langsam abbauen: am Anfang viel ausprobieren, am Ende das Gelernte nutzen
            double epsilon = Math.Max(0.05, 1.0 - ep / (0.8 * episodes));

            StartEpisode(sim, style, (Scenario)rng.Next(EnumCounts.Scenarios));
            int s = GetState(sim);                                         // 2. Zustand beobachten

            while (!sim.Done)
            {
                List<int> allowed = AllowedActions(sim);
                int a;                                                     // 3. Aktion wählen
                if (exploration == "softmax") a = ChooseSoftmax(Q, s, allowed, temperature: epsilon);
                else if (exploration == "ucb") a = ChooseUcb(Q, visits, s, allowed);
                else a = ChooseEpsilonGreedy(Q, s, allowed, epsilon);

                double r = DoAction(sim, a);                               // 4. ausführen + Reward
                int s2 = GetState(sim);

                // 5. Q-Wert aktualisieren (Temporal Difference)
                double future = sim.Done ? 0 : MaxQ(Q, s2, AllowedActions(sim));
                Q[s, a] = Q[s, a] + Alpha * (r + Gamma * future - Q[s, a]);
                visits[s, a]++;

                s = s2;
            }
            if (sim.Success) wins++;

            if (ep % 500 == 0)                                             // Lernkurve: Erfolgsrate pro 500 Episoden
            {
                curve?.WriteLine($"{style},{ep},{Num(wins / 500.0)}");
                wins = 0;
            }
        }
        return Q;
    }

    // =====================================================================================
    //  ZUSTAND (Woche 6): Die 47 Werte aus Unity sind für eine Tabelle zu viele.
    //  Deshalb teilen wir die wichtigsten in wenige Stufen ein (Feature Engineering):
    //  Griff (6) x Abstand (3) x Gesundheit (3) x Angreifer (3) x Rücken an der Wand (2) x am Boden (2) = 648 Zustände
    // =====================================================================================
    const int NumStates = 6 * 3 * 3 * 3 * 2 * 2;

    static int GetState(CombatSimulation sim)
    {
        int grip = (int)sim.Grip;                                                 // kein Griff, Handgelenk, Wand, hinten, Würgen, Mount
        int distance = sim.Distance < 1 ? 0 : sim.Distance < 2 ? 1 : 2;         // nah, mittel, fast frei
        int health = sim.DefHealth > 0.66 ? 0 : sim.DefHealth > 0.33 ? 1 : 2;   // hoch, mittel, kritisch
        int attacker = sim.AttDown > 0 ? 2 : sim.AttStun > 0 ? 1 : 0;           // normal, benommen, am Boden
        int wall = sim.SpaceBehind() < 0.5 ? 1 : 0;
        int grounded = sim.DefGrounded ? 1 : 0;
        return ((((grip * 3 + distance) * 3 + health) * 3 + attacker) * 2 + wall) * 2 + grounded;
    }

    // =====================================================================================
    //  UMWELT: Episode starten, Aktion ausführen, Reward berechnen
    // =====================================================================================
    public static void StartEpisode(CombatSimulation sim, Style style, Scenario scenario)
    {
        float mass = 1.0f + 0.8f * (float)rng.NextDouble();         // Angreifer 1.0- bis 1.8-mal so schwer
        float strength = (float)Math.Pow(mass, 1.3) * 1.1f;          // gleiche Annahme wie in Unity
        sim.Reset(scenario, style, mass, strength);
        sim.ConsumeEvents();
    }

    // Aktion = Technik (0 = keine Technik). Die Bewegung macht eine feste Regel: weg vom Angreifer,
    // an der Wand seitlich ausweichen. So bleibt die Tabelle klein. (PPO in Unity lernt beides.)
    // Ein Schritt dauert so lange, bis die Technik fertig ist (mindestens 0.1 s wie in Unity).
    // Erst dann darf der Agent wieder entscheiden, deshalb lernt er nur aus echten Entscheidungen.
    static double DoAction(CombatSimulation sim, int technique)
    {
        double r = 0;
        do
        {
            var move = sim.SpaceBehind() < 0.5 ? MoveAction.StrafeLeft : MoveAction.AwayFromAttacker;
            sim.ApplyDecision(move, technique, 0.02f);
            technique = 0;                                           // weitere Teilschritte: Technik läuft noch
            for (int i = 0; i < 5 && !sim.Done; i++) sim.Tick(0.02f); // 5 x 0.02 s = 0.1 s
            r += Reward(sim.ConsumeEvents());
        } while (!sim.Done && sim.DefBusy > 0);
        return r;
    }

    // REWARD (Woche 1): gleiche Werte wie in DefenderAgent.cs
    static double Reward(CombatSimulation.Events e)
    {
        double r = -0.001;                        // kleine Strafe pro Entscheidung -> schnell fliehen
        r -= 0.5 * e.DamageTaken;                 // Schaden ist schlecht
        r += 0.2 * e.GripsReleased;               // Griff gelöst
        r += 0.1 * e.Knockdowns;                  // Angreifer zu Boden
        if (e.Incapacitated) r += 0.3;            // Angreifer kampfunfähig
        r -= 0.3 * e.PositionWorsened;            // gepackt oder zu Boden gebracht
        r += 0.1 * e.PositionImproved;            // von der Wand weggedreht
        if (e.Success) r += 1.0;                  // ZIEL: Flucht gelungen
        if (e.Failed) r -= 1.0;                   // verloren oder Zeit abgelaufen
        return r;
    }

    // Nur Techniken, die zum Stil gehören und in dieser Lage möglich sind (wie Action Masking in Unity)
    static List<int> AllowedActions(CombatSimulation sim)
    {
        var list = new List<int>();
        for (int i = 0; i < TechniqueLibrary.Count; i++)
            if (sim.IsTechniqueAvailable(i) && (i == 0 || Kurs == null || Kurs.Contains(i))) list.Add(i);
        return list;
    }

    // =====================================================================================
    //  AKTION WÄHLEN: Exploration vs. Exploitation (Woche 6/7 und 11)
    // =====================================================================================

    // epsilon-greedy: mit Wahrscheinlichkeit epsilon zufällig, sonst die beste bekannte Aktion
    static int ChooseEpsilonGreedy(double[,] Q, int s, List<int> allowed, double epsilon)
    {
        if (rng.NextDouble() < epsilon) return allowed[rng.Next(allowed.Count)];
        return BestAction(Q, s, allowed);
    }

    // Softmax: gute Aktionen werden öfter gewählt, aber nicht immer (Temperatur sinkt mit der Zeit)
    static int ChooseSoftmax(double[,] Q, int s, List<int> allowed, double temperature)
    {
        var weights = new double[allowed.Count];
        double sum = 0, max = MaxQ(Q, s, allowed);
        for (int i = 0; i < allowed.Count; i++) { weights[i] = Math.Exp((Q[s, allowed[i]] - max) / temperature); sum += weights[i]; }
        double pick = rng.NextDouble() * sum;
        for (int i = 0; i < allowed.Count; i++) { pick -= weights[i]; if (pick <= 0) return allowed[i]; }
        return allowed[allowed.Count - 1];
    }

    // UCB: Aktionen, die selten ausprobiert wurden, bekommen einen Bonus ("Optimismus bei Unsicherheit")
    static int ChooseUcb(double[,] Q, int[,] visits, int s, List<int> allowed)
    {
        int total = 1;
        foreach (int a in allowed) total += visits[s, a];
        int best = allowed[0]; double bestValue = double.NegativeInfinity;
        foreach (int a in allowed)
        {
            if (visits[s, a] == 0) return a;                          // noch nie probiert -> zuerst probieren
            double value = Q[s, a] + 0.5 * Math.Sqrt(Math.Log(total) / visits[s, a]);
            if (value > bestValue) { bestValue = value; best = a; }
        }
        return best;
    }

    static int BestAction(double[,] Q, int s, List<int> allowed)
    {
        int best = allowed[0], ties = 1;
        foreach (int a in allowed)
        {
            if (Q[s, a] > Q[s, best]) { best = a; ties = 1; }
            else if (a != best && Q[s, a] == Q[s, best] && rng.Next(++ties) == 0) best = a; // Gleichstand zufällig
        }
        return best;
    }

    static double MaxQ(double[,] Q, int s, List<int> allowed) => Q[s, BestAction(Q, s, allowed)];

    // =====================================================================================
    //  TEST: Erfolgsrate ohne Exploration. Q = null bedeutet: zufällige erlaubte Technik (Vergleich)
    // =====================================================================================
    public static double Test(CombatSimulation sim, Style style, Scenario scenario, double[,] Q)
    {
        int wins = 0;
        for (int ep = 0; ep < TestEpisodes; ep++)
        {
            StartEpisode(sim, style, scenario);
            while (!sim.Done)
            {
                var allowed = AllowedActions(sim);
                int a = Q == null ? allowed[rng.Next(allowed.Count)] : BestAction(Q, GetState(sim), allowed);
                DoAction(sim, a);
            }
            if (sim.Success) wins++;
        }
        return (double)wins / TestEpisodes;
    }

    public static string Num(double x) => x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
}
