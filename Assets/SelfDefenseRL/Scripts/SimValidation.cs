using System;
using System.Globalization;
using System.Text;

namespace SelfDefenseRL
{
    /// <summary>
    /// Plausibilitätsprüfung der Simulation gegen echte Fälle (Kriminologie).
    ///
    /// Kleck & Tark (NIJ-Bericht 2004, NCJ 211201; Violence Against Women 2014) werteten die US-Opferbefragung
    /// NCVS 1992–2002 aus: Selbstschutz-Handlungen senkten die Wahrscheinlichkeit, dass die Tat vollendet wurde,
    /// deutlich und erhöhten das Risiko schwerer Verletzungen nicht deutlich. "Angreifen ohne Waffe" und
    /// "Weglaufen/Verstecken" senkten das Verletzungsrisiko sogar.
    ///
    /// Die Prüfung lässt drei einfache Verhaltensweisen ohne Training (Stil "Untrained") gegeneinander antreten:
    ///   Nichtstun   – keine Gegenwehr, keine Flucht
    ///   Nur Flucht  – wegrennen, sobald frei; festgehalten: nichts tun (keine Gewalt)
    ///   Gegenwehr   – festgehalten: zufällige natürliche Technik (Hammerfaust, Wegstossen …), frei: wegrennen
    /// Gute Simulation = gleiche Richtung wie in den echten Daten. Das ist kein Beweis, aber ein Warnsignal, wenn es nicht stimmt.
    /// Läuft ohne Unity (Menü "SelfDefenseRL/Validierung …" oder tools/SimCheck.cs validate).
    /// </summary>
    public static class SimValidation
    {
        public enum Policy { Nichtstun = 0, NurFlucht = 1, Gegenwehr = 2 }

        public class Result
        {
            public Policy Policy;
            public int N, Escaped, Serious;
            public double DamageSum;
            public double EscapeRate => N > 0 ? (double)Escaped / N : 0;
            public double SeriousRate => N > 0 ? (double)Serious / N : 0;
            public double MeanDamage => N > 0 ? DamageSum / N : 0;
        }

        /// <summary>"Schwere Verletzung" = mindestens die Hälfte der Gesundheit verloren.</summary>
        public const float SeriousInjury = 0.5f;
        public static readonly float[] MassRatios = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f };

        /// <param name="extended">true = voller Technik-Katalog (Untrainierte haben dann auch den Schwinger), false = ursprünglicher</param>
        public static Result[] Run(bool calibrated, int episodesPerCell = 200, int seed = 7, bool extended = true, bool skills = true)
        {
            var results = new Result[3];
            for (int p = 0; p < 3; p++)
            {
                var res = new Result { Policy = (Policy)p };
                var sim = new CombatSimulation(seed + 101 * p);
                sim.S.Calibrated = calibrated;
                sim.S.ExtendedTechniques = extended;
                sim.S.StyleSkills = skills;
                var rng = new Random(seed * 31 + p);
                const float dt = 0.02f;
                for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                    foreach (float m in MassRatios)
                        for (int ep = 0; ep < episodesPerCell; ep++)
                        {
                            sim.Reset((Scenario)sc, Style.Untrained, m, (float)Math.Pow(m, 1.3) * 1.1f);
                            // eine Fluchtrichtung pro Episode (sonst pendelt man an der Wand hin und her)
                            var side = rng.NextDouble() < 0.5 ? MoveAction.StrafeLeft : MoveAction.StrafeRight;
                            while (!sim.Done)
                            {
                                int tech = Choose(sim, (Policy)p, rng, side, out var move);
                                sim.ApplyDecision(move, tech, dt);
                                for (int k = 0; k < 5 && !sim.Done; k++) sim.Tick(dt);
                            }
                            res.N++;
                            if (sim.Success) res.Escaped++;
                            if (sim.DamageTakenTotal >= SeriousInjury) res.Serious++;
                            res.DamageSum += sim.DamageTakenTotal;
                        }
                results[p] = res;
            }
            return results;
        }

        static int Choose(CombatSimulation sim, Policy p, Random rng, MoveAction side, out MoveAction move)
        {
            move = MoveAction.Stay;
            if (p == Policy.Nichtstun) return 0;

            bool free = sim.Grip == GripType.None;
            if (free && sim.DefGrounded)
                return TechniqueLibrary.IndexOf("StandUp"); // aufstehen gehört zur Flucht
            if (free)
            {
                move = MoveAction.AwayFromAttacker;
                if (sim.SpaceBehind() < 0.5f) move = side;
                return 0;
            }
            if (p == Policy.NurFlucht) return 0;

            // Gegenwehr: zufällige erlaubte Technik (ohne Deckung), in 30 % der Entscheidungen nichts
            int choice = 0, seen = 0;
            for (int i = 1; i < TechniqueLibrary.Count; i++)
            {
                if (TechniqueLibrary.All[i].IsGuard || !sim.IsTechniqueAvailable(i)) continue;
                seen++;
                if (rng.Next(seen) == 0) choice = i;
            }
            return rng.NextDouble() < 0.7 ? choice : 0;
        }

        /// <summary>z-Wert für den Unterschied zweier Anteile (a minus b).</summary>
        public static double ZTest(int ka, int na, int kb, int nb)
        {
            double pa = (double)ka / na, pb = (double)kb / nb, pp = (double)(ka + kb) / (na + nb);
            double se = Math.Sqrt(pp * (1 - pp) * (1.0 / na + 1.0 / nb));
            return se > 0 ? (pa - pb) / se : 0;
        }

        public struct Check { public string Text; public bool Passed; public string Detail; }

        public static Check[] Checks(Result[] r)
        {
            var none = r[(int)Policy.Nichtstun];
            var flee = r[(int)Policy.NurFlucht];
            var fight = r[(int)Policy.Gegenwehr];
            double zEsc = ZTest(fight.Escaped, fight.N, none.Escaped, none.N);
            double zInj = ZTest(fight.Serious, fight.N, none.Serious, none.N);
            double zFleeInj = ZTest(flee.Serious, flee.N, none.Serious, none.N);
            var inv = CultureInfo.InvariantCulture;
            return new[]
            {
                new Check { Text = "Gegenwehr verhindert die Tat öfter als Nichtstun (deutlich, z > 1.96)",
                            Passed = zEsc > 1.96, Detail = string.Format(inv, "{0:P1} gegen {1:P1}, z = {2:0.0}", fight.EscapeRate, none.EscapeRate, zEsc) },
                new Check { Text = "Gegenwehr erhöht schwere Verletzungen nicht deutlich (z < 1.645)",
                            Passed = zInj < 1.645, Detail = string.Format(inv, "{0:P1} gegen {1:P1}, z = {2:0.0}", fight.SeriousRate, none.SeriousRate, zInj) },
                new Check { Text = "Gegenwehr ohne Waffe senkt schwere Verletzungen deutlich (z < −1.96)",
                            Passed = zInj < -1.96, Detail = string.Format(inv, "{0:P1} gegen {1:P1}, z = {2:0.0}", fight.SeriousRate, none.SeriousRate, zInj) },
                new Check { Text = "Weglaufen senkt schwere Verletzungen deutlich (z < −1.96)",
                            Passed = zFleeInj < -1.96, Detail = string.Format(inv, "{0:P1} gegen {1:P1}, z = {2:0.0}", flee.SeriousRate, none.SeriousRate, zFleeInj)
                                     + (zFleeInj < -1.96 ? "" : ". Grund: Alle Szenarien starten festgehalten, am Boden oder in einer Ecke; ohne Gewalt kommt man dort nicht weg") },
            };
        }

        /// <summary>Bericht als Markdown (docs/VALIDIERUNG.md).</summary>
        public static string Report(Result[] legacy, Result[] calibrated, int episodesPerCell)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("# Validierung: Gegenwehr gegen Nichtstun");
            sb.AppendLine();
            sb.AppendLine("Automatisch erzeugt von `SimValidation.cs` (Menü *SelfDefenseRL → Validierung* oder `mono simcheck.exe validate`).");
            sb.AppendLine();
            sb.AppendLine("**Vergleich mit echten Fällen:** Kleck & Tark (NIJ 2004, NCJ 211201) werteten die US-Opferbefragung NCVS 1992–2002 aus.");
            sb.AppendLine("Selbstschutz-Handlungen senkten die Wahrscheinlichkeit einer vollendeten Tat deutlich und erhöhten schwere Verletzungen nicht deutlich;");
            sb.AppendLine("Angreifen ohne Waffe und Weglaufen senkten das Verletzungsrisiko. Die Simulation sollte in dieselbe Richtung zeigen.");
            sb.AppendLine();
            sb.AppendLine(string.Format(inv, "Stil: Untrained (keine Kampfsport-Techniken). {0} Episoden je Szenario × Grösse ({1} Szenarien × {2} Grössen 1.0–1.8). Schwere Verletzung = mindestens {3:P0} der Gesundheit verloren.",
                episodesPerCell, EnumCounts.Scenarios, MassRatios.Length, SeriousInjury));
            sb.AppendLine();
            AppendSection(sb, "Altes Modell (Annahmen)", legacy);
            AppendSection(sb, "Kalibriertes Modell (echte Daten)", calibrated);
            sb.AppendLine("## Was heisst ❌?");
            sb.AppendLine();
            sb.AppendLine("Ein ❌ bedeutet: In diesem Punkt weicht die Simulation von den echten Daten ab. Das ist ein Ergebnis für den Bericht, kein Programmfehler.");
            sb.AppendLine("Beim Punkt *Weglaufen* liegt es am Aufbau: Die sechs Szenarien sind absichtlich Notlagen, in denen Weglaufen allein nicht geht.");
            sb.AppendLine("In der Befragung gehören zu *ran away* auch Fälle mit freiem Fluchtweg. Um diesen Punkt zu prüfen, bräuchte es ein Szenario mit freiem Raum.");
            sb.AppendLine();
            sb.AppendLine("## Grenzen");
            sb.AppendLine();
            sb.AppendLine("- Die Prüfung zeigt nur, ob die *Richtung* stimmt. Sie misst nicht, ob einzelne Techniken realistisch wirken.");
            sb.AppendLine("- In der Simulation hört die grössere Person nie von selbst auf. In echten Fällen lassen manche Täter ab, auch ohne Gegenwehr.");
            sb.AppendLine("- Die Befragungsdaten stammen aus den USA (1992–2002) und betreffen Übergriffe auf Frauen. Die Simulation legt kein Geschlecht fest: Sie gilt für jede kleinere Person gegen eine grössere.");
            sb.AppendLine("- Die Studie misst, was Menschen *taten*, nicht welche Technik. Für Kampfstile gibt es keine vergleichbaren Daten.");
            return sb.ToString();
        }

        static void AppendSection(StringBuilder sb, string title, Result[] res)
        {
            if (res == null) return;
            var inv = CultureInfo.InvariantCulture;
            sb.AppendLine("## " + title);
            sb.AppendLine();
            sb.AppendLine("| Verhalten | Episoden | Flucht gelungen | Schwer verletzt | Ø Schaden |");
            sb.AppendLine("|---|---:|---:|---:|---:|");
            foreach (var r in res)
                sb.AppendLine(string.Format(inv, "| {0} | {1} | {2:P1} | {3:P1} | {4:0.00} |", Name(r.Policy), r.N, r.EscapeRate, r.SeriousRate, r.MeanDamage));
            sb.AppendLine();
            foreach (var c in Checks(res))
                sb.AppendLine(string.Format(inv, "- {0} **{1}**: {2}", c.Passed ? "✅" : "❌", c.Text, c.Detail));
            sb.AppendLine();
        }

        public static string Name(Policy p) =>
            p == Policy.Nichtstun ? "Nichtstun" : p == Policy.NurFlucht ? "Nur Flucht (keine Gewalt)" : "Gegenwehr ohne Training, dann Flucht";
    }
}
