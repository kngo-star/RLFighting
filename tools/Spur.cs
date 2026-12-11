// Spur einer Episode in C#, Schritt für Schritt (für den Abgleich mit Python: python/abgleich_spur.py).
// Gleiche Politik wie TechniqueRanking.cs: nur diese eine Technik, sonst fliehen; Grösse 1.5.
// Kompilieren (im Ordner RLFighting, S=Assets/SelfDefenseRL/Scripts):
//   mcs -out:spur.exe tools/Spur.cs $S/Enums.cs $S/TechniqueLibrary.cs $S/CombatSimulation.cs \
//       $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs
// Aufruf: mono spur.exe <Stil> <Notlage> <Technik> <Episoden>, z. B. mono spur.exe Boxing CorneredStrikes BodyHook 40
using System;
using System.Globalization;
using SelfDefenseRL;
public static class Spur {
    public static void Main(string[] a) {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        var style = (Style)Enum.Parse(typeof(Style), a[0]);
        var sc = (Scenario)Enum.Parse(typeof(Scenario), a[1]);
        int tech = TechniqueLibrary.IndexOf(a[2]);
        int episodes = int.Parse(a[3]);
        float mass = 1.5f, strength = (float)Math.Pow(mass, 1.3) * 1.1f;
        const float Dt = 0.02f;
        var sim = new CombatSimulation(1000 + 37 * (int)sc + 7919 * (int)style);
        var rng = new Random(17 + (int)sc);
        int standUp = TechniqueLibrary.IndexOf("StandUp");
        for (int ep = 0; ep < episodes; ep++) {
            sim.Reset(sc, style, mass, strength);
            var side = rng.NextDouble() < 0.5 ? MoveAction.StrafeLeft : MoveAction.StrafeRight;
            int step = 0;
            while (!sim.Done) {
                int choice = 0;
                if (tech > 0 && sim.IsTechniqueAvailable(tech)) choice = tech;
                else if (sim.DefGrounded && sim.Grip == GripType.None && sim.IsTechniqueAvailable(standUp)) choice = standUp;
                var move = sim.SpaceBehind() < 0.5f ? side : MoveAction.AwayFromAttacker;
                Console.WriteLine($"{ep} {step} t={sim.Time:F2} d={sim.Distance:F3} g={(int)sim.Grip} gs={sim.GripStrength:F3} dh={sim.DefHealth:F3} ds={sim.DefStamina:F3} dg={(sim.DefGrounded?1:0)} as={sim.AttStun:F3} ab={sim.AttBalance:F3} ad={sim.AttDown:F3} adm={sim.AttDamage:F3} ai={(sim.AttIncapacitated?1:0)} c={choice} m={(int)move}");
                sim.ApplyDecision(move, choice, Dt);
                for (int k = 0; k < 5 && !sim.Done; k++) sim.Tick(Dt);
                step++;
            }
            Console.WriteLine($"{ep} END success={(sim.Success?1:0)} t={sim.Time:F2}");
        }
    }
}
