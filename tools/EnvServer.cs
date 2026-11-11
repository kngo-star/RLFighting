// Trainings-Server OHNE Unity: stellt N parallele Kampf-Umgebungen über stdin/stdout bereit (Binärprotokoll).
// Benutzt dieselben Klassen wie Unity (CombatSimulation, TechniqueLibrary, AgentCore) → identisches MDP.
//
// Bauen:  mcs -out:envserver.exe tools/EnvServer.cs Assets/SelfDefenseRL/Scripts/{Enums,TechniqueLibrary,CombatSimulation,AgentCore}.cs
// Start:  mono envserver.exe --envs 256 --seed 1 [--scenario -1] [--style -1] [--mass -1] [--massmax 1.8]
//                            [--dirty 0|1|-1(zufällig)] [--floor 0] [--sweep E] [--csv datei.csv]
//
// Protokoll (little endian): Client sendet 1 Byte Kommando.
//   0 = Reset aller Umgebungen  → Antwort: Zustand
//   1 = Step, danach N×2 int32 (Bewegung, Technik) → Antwort: Zustand
//   2 = Ende
// Zustand = pro Umgebung float32[ obs(47) | maske(5+T) | reward | done | success | scenario | style | mass | active ]
//   done/success/scenario/style/mass beschreiben die GERADE BEENDETE Episode (danach wird automatisch neu gestartet).
//   active = 0: Umgebung ist im Sweep-Modus fertig (alle E Episoden wurden gestartet).
using System;
using System.Globalization;
using System.IO;
using SelfDefenseRL;

public static class EnvServer
{
    const float Dt = 0.02f;
    const int TicksPerDecision = 5;
    public static readonly float[] SweepMassRatios = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f };

    public static int Main(string[] args)
    {
        int n = 64, seed = 1, scenario = -1, style = -1, dirty = 0;
        float mass = -1f, massMax = 1.8f, floor = 0f;
        long sweep = 0;
        string csv = null;
        for (int i = 0; i + 1 < args.Length; i += 2)
        {
            string v = args[i + 1];
            switch (args[i])
            {
                case "--envs": n = int.Parse(v); break;
                case "--seed": seed = int.Parse(v); break;
                case "--scenario": scenario = int.Parse(v); break;
                case "--style": style = int.Parse(v); break;
                case "--mass": mass = float.Parse(v, CultureInfo.InvariantCulture); break;
                case "--massmax": massMax = float.Parse(v, CultureInfo.InvariantCulture); break;
                case "--dirty": dirty = int.Parse(v); break;
                case "--floor": floor = float.Parse(v, CultureInfo.InvariantCulture); break;
                case "--sweep": sweep = long.Parse(v); break;
                case "--csv": csv = v; break;
                default: Console.Error.WriteLine("unbekannt: " + args[i]); return 2;
            }
        }

        int obsSize = AgentCore.ObservationSize, maskSize = AgentCore.MaskSize;
        int stride = obsSize + maskSize + 7;
        var rng = new Random(seed);
        var sims = new CombatSimulation[n];
        var active = new bool[n];
        for (int i = 0; i < n; i++)
        {
            sims[i] = new CombatSimulation(seed * 1000 + i + 1);
            sims[i].S.MassScalingFloor = floor;
            sims[i].S.StrengthScalingFloor = floor;
        }
        long started = 0;
        var weights = AgentCore.RewardWeights.Default;
        StreamWriter csvOut = null;
        if (csv != null) { csvOut = new StreamWriter(csv, false); csvOut.WriteLine(AgentCore.CsvHeader()); }

        // Neue Episode starten. false = Sweep ist fertig, Umgebung bleibt inaktiv.
        Func<int, bool> begin = i =>
        {
            var sim = sims[i];
            sim.S.DirtyTricksForAll = dirty < 0 ? rng.NextDouble() < 0.5 : dirty == 1;
            if (sweep > 0)
            {
                if (started >= sweep) return false;
                long cell = started;
                int sc = scenario >= 0 ? scenario : (int)(cell % EnumCounts.Scenarios);
                long rest = scenario >= 0 ? cell : cell / EnumCounts.Scenarios;
                int st = style >= 0 ? style : (int)(rest % EnumCounts.Styles);
                rest = style >= 0 ? rest : rest / EnumCounts.Styles;
                float m = mass > 0f ? mass : SweepMassRatios[(int)(rest % SweepMassRatios.Length)];
                sim.Reset((Scenario)sc, (Style)st, m, AgentCore.DefaultStrengthRatio(m));
            }
            else
            {
                int sc = scenario >= 0 ? scenario : rng.Next(EnumCounts.Scenarios);
                int st = style >= 0 ? style : rng.Next(EnumCounts.Styles);
                float m = mass > 0f ? mass : 1f + (float)rng.NextDouble() * (massMax - 1f);
                sim.Reset((Scenario)sc, (Style)st, m, AgentCore.DefaultStrengthRatio(m));
            }
            sim.ConsumeEvents();
            started++;
            return true;
        };

        var stdin = new BinaryReader(new BufferedStream(Console.OpenStandardInput(), 1 << 16));
        var stdout = new BufferedStream(Console.OpenStandardOutput(), 1 << 20);
        var state = new float[n * stride];
        var bytes = new byte[state.Length * 4];
        var actionBytes = new byte[n * 8];
        var actions = new int[n * 2];

        Action<int> writeObs = i =>
        {
            int o = i * stride;
            if (active[i])
            {
                AgentCore.WriteObservations(sims[i], state, o);
                AgentCore.WriteMask(sims[i], state, o + obsSize);
            }
            else
            {
                Array.Clear(state, o, obsSize + maskSize);
                state[o + obsSize] = 1f;                              // nur "Stay"
                state[o + obsSize + EnumCounts.MoveActions] = 1f;     // nur "None"
            }
            state[o + stride - 1] = active[i] ? 1f : 0f;
        };

        while (true)
        {
            int cmd;
            try { cmd = stdin.ReadByte(); } catch (EndOfStreamException) { break; }
            if (cmd == 2) break;

            if (cmd == 0)
            {
                started = 0;
                Array.Clear(state, 0, state.Length);
                for (int i = 0; i < n; i++) { active[i] = begin(i); writeObs(i); }
            }
            else if (cmd == 1)
            {
                int got = 0;
                while (got < actionBytes.Length)
                {
                    int r = stdin.Read(actionBytes, got, actionBytes.Length - got);
                    if (r <= 0) return 1;
                    got += r;
                }
                Buffer.BlockCopy(actionBytes, 0, actions, 0, actionBytes.Length);

                for (int i = 0; i < n; i++)
                {
                    int o = i * stride, x = o + obsSize + maskSize;
                    for (int k = 0; k < 6; k++) state[x + k] = 0f;
                    if (!active[i]) { writeObs(i); continue; }

                    var sim = sims[i];
                    int move = actions[2 * i], tech = actions[2 * i + 1];
                    if (move < 0 || move >= EnumCounts.MoveActions) move = 0;
                    if (tech < 0 || tech >= TechniqueLibrary.Count) tech = 0;
                    sim.ApplyDecision((MoveAction)move, tech, Dt);
                    for (int k = 0; k < TicksPerDecision && !sim.Done; k++) sim.Tick(Dt);

                    state[x] = AgentCore.Reward(sim.ConsumeEvents(), weights);
                    if (sim.Done)
                    {
                        state[x + 1] = 1f;
                        state[x + 2] = sim.Success ? 1f : 0f;
                        state[x + 3] = (int)sim.Scenario;
                        state[x + 4] = (int)sim.Style;
                        state[x + 5] = sim.MassRatio;
                        if (csvOut != null) csvOut.WriteLine(AgentCore.CsvRow(sim));
                        active[i] = begin(i);
                    }
                    writeObs(i);
                }
            }
            else return 3;

            Buffer.BlockCopy(state, 0, bytes, 0, bytes.Length);
            stdout.Write(bytes, 0, bytes.Length);
            stdout.Flush();
        }
        if (csvOut != null) csvOut.Dispose();
        return 0;
    }
}
