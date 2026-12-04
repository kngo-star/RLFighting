using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SelfDefenseRL
{
    /// <summary>
    /// Wie wirksam ist jede einzelne Technik eines Stils? Reines C# (läuft ohne Unity, z. B. über tools/SimCheck.cs).
    ///
    /// Methode (pro Stil, Technik und Szenario, gleiche Zufallszahlen für alle Varianten):
    ///   - Basis:   die kleinere Person flieht nur (weg vom Angreifer, an der Wand seitlich, am Boden aufstehen)
    ///              und setzt keine Technik ein.
    ///   - Technik: genau wie Basis, aber in jeder Lage, in der die Technik erlaubt ist, wird sie eingesetzt.
    ///   Nutzen = Fluchtquote(Technik) − Fluchtquote(Basis) in Prozentpunkten, gemittelt über die Szenarien,
    ///   in denen die Technik überhaupt eingesetzt wurde.
    /// So sieht man den Beitrag jeder Technik für sich allein, unabhängig davon, was ein trainierter Agent
    /// gerade bevorzugt. Die Rangliste des trainierten Agenten (Spalte "entscheidend" im StatsHUD) ergänzt das.
    /// </summary>
    public static class TechniqueRanking
    {
        public class Row
        {
            public int Technique;
            public float Gain;            // Prozentpunkte, Mittel über die Szenarien, in denen die Technik benutzt wurde
            public float BestGain;        // grösster Nutzen in einem einzelnen Szenario
            public Scenario BestScenario;
            public float HitRate;         // Anteil Einsätze mit Treffer bzw. Wirkung
            public float ReleaseRate;     // Anteil Einsätze, die einen Griff gelöst haben
            public int UsedScenarios;
        }

        public class StyleResult
        {
            public Style Style;
            public float[] BaseRate = new float[EnumCounts.Scenarios];
            public List<Row> Rows = new List<Row>();
        }

        const float Dt = 0.02f;

        /// <summary>Rechnet die Rangliste für alle Stile (ohne Mixed) und gibt sie als Markdown zurück.</summary>
        public static string Run(float massRatio, int episodesPerCell, bool extended, bool skills = true, int sensitivityDraws = 12)
        {
            var results = RunAll(massRatio, episodesPerCell, extended, skills);
            string report = Report(results, massRatio, episodesPerCell, extended, skills);
            if (sensitivityDraws > 0)
                report += Sensitivity(results, massRatio, Math.Max(100, episodesPerCell / 2), extended, skills, sensitivityDraws);
            return report;
        }

        public static List<StyleResult> RunAll(float massRatio, int episodesPerCell, bool extended, bool skills)
        {
            var results = new List<StyleResult>();
            for (int st = 0; st < EnumCounts.Styles; st++)
            {
                if ((Style)st == Style.Mixed) continue;
                results.Add(RunStyle((Style)st, massRatio, episodesPerCell, extended, skills));
            }
            return results;
        }

        public static StyleResult RunStyle(Style style, float massRatio, int episodesPerCell, bool extended, bool skills = true)
        {
            float strength = (float)Math.Pow(massRatio, 1.3) * 1.1f; // wie SimCheck / Unity-Standard
            var res = new StyleResult { Style = style };
            for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                res.BaseRate[sc] = Simulate(style, (Scenario)sc, 0, massRatio, strength, episodesPerCell, extended, skills, out _, out _, out _);

            foreach (int tech in TechniqueLibrary.TechniquesOf(style, extended))
            {
                var t = TechniqueLibrary.All[tech];
                if (t.IsGuard || t.IsStandUp) continue; // Deckung und Aufstehen sind Grundlagen, keine Befreiung
                var row = new Row { Technique = tech, BestGain = float.MinValue };
                float gainSum = 0f; long uses = 0, hits = 0, releases = 0;
                for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                {
                    float rate = Simulate(style, (Scenario)sc, tech, massRatio, strength, episodesPerCell, extended, skills, out int u, out int h, out int r);
                    if (u == 0) continue; // Technik kommt in diesem Szenario gar nicht zum Einsatz
                    float gain = 100f * (rate - res.BaseRate[sc]);
                    gainSum += gain; row.UsedScenarios++;
                    uses += u; hits += h; releases += r;
                    if (gain > row.BestGain) { row.BestGain = gain; row.BestScenario = (Scenario)sc; }
                }
                if (row.UsedScenarios == 0) continue;
                row.Gain = gainSum / row.UsedScenarios;
                row.HitRate = uses > 0 ? (float)hits / uses : 0f;
                row.ReleaseRate = uses > 0 ? (float)releases / uses : 0f;
                res.Rows.Add(row);
            }
            res.Rows = res.Rows.OrderByDescending(r => r.Gain).ToList();
            return res;
        }

        /// <summary>Fluchtquote einer Politik "nur diese Technik, sonst fliehen" (tech = 0: nur fliehen).</summary>
        static float Simulate(Style style, Scenario sc, int tech, float mass, float strength, int episodes, bool extended, bool skills,
                              out int uses, out int hits, out int releases)
        {
            // gleicher Seed für alle Techniken eines Szenarios → faire Vergleiche (gemeinsame Zufallszahlen)
            var sim = new CombatSimulation(1000 + 37 * (int)sc + 7919 * (int)style);
            sim.S.ExtendedTechniques = extended;
            sim.S.StyleSkills = skills;
            var rng = new Random(17 + (int)sc);
            int standUp = TechniqueLibrary.IndexOf("StandUp");
            int wins = 0; uses = 0; hits = 0; releases = 0;
            for (int ep = 0; ep < episodes; ep++)
            {
                sim.Reset(sc, style, mass, strength);
                var side = rng.NextDouble() < 0.5 ? MoveAction.StrafeLeft : MoveAction.StrafeRight;
                while (!sim.Done)
                {
                    int choice = 0;
                    if (tech > 0 && sim.IsTechniqueAvailable(tech)) choice = tech;
                    else if (sim.DefGrounded && sim.Grip == GripType.None && sim.IsTechniqueAvailable(standUp)) choice = standUp;
                    var move = sim.SpaceBehind() < 0.5f ? side : MoveAction.AwayFromAttacker;
                    sim.ApplyDecision(move, choice, Dt);
                    for (int k = 0; k < 5 && !sim.Done; k++) sim.Tick(Dt);
                }
                if (sim.Success) wins++;
                if (tech > 0)
                {
                    uses += sim.TechniqueUses[tech];
                    hits += sim.TechniqueHits[tech];
                    releases += sim.TechniqueReleases[tech];
                }
            }
            return (float)wins / episodes;
        }

        // ------------------------------------------------------------------ Sensitivitätsanalyse
        /// <summary>
        /// Wie stabil ist die Rangliste, wenn die Annahmen nicht stimmen? Jede Ziehung verändert alle Kennzahlen jeder
        /// Technik (Trefferquote, Schaden, Betäubung, Griff lösen, Gleichgewicht, Abstand) zufällig um bis zu ±20 % und die
        /// Stärken/Verteidigung pro Stil um bis zu ±50 %, dann wird die Rangliste neu gerechnet.
        /// Gemessen: Wie oft bleibt die beste Technik dieselbe (bzw. unter den ersten zwei)? Rangkorrelation (Spearman).
        /// </summary>
        public static string Sensitivity(List<StyleResult> baseResults, float mass, int episodes, bool extended, bool skills, int draws)
        {
            var all = TechniqueLibrary.All;
            var saved = all.Select(t => new[] { t.Accuracy, t.Damage, t.StunFactor, t.GripBreak, t.Balance, t.Push }).ToList();
            float savedAcc = StyleSkills.AccuracyLogitPerLevel, savedEff = StyleSkills.EffectPerLevel, savedDef = StyleSkills.DefenseScale;
            var savedForce = new Dictionary<string, float>(Realism.ForceRatio);
            float savedForceSkill = Realism.ForceSkillAtLevel2, savedStressBase = Realism.StressBase,
                  savedStressC = Realism.StressPerComplexity, savedExpPen = Realism.ExperiencePenaltyPerComplexity;
            var def = new CombatSimulation.Settings();
            int nStyles = baseResults.Count;
            var top1Same = new int[nStyles]; var top2 = new int[nStyles]; var rho = new double[nStyles];
            var winners = new List<Dictionary<int, int>>();
            for (int i = 0; i < nStyles; i++) winners.Add(new Dictionary<int, int>());
            var rng = new Random(2026);
            Func<float> f20 = () => 0.8f + 0.4f * (float)rng.NextDouble();
            Func<float> f50 = () => 0.5f + 1.0f * (float)rng.NextDouble();
            try
            {
                for (int d = 0; d < draws; d++)
                {
                    foreach (var t in all)
                    {
                        t.Accuracy = Math.Min(0.95f, t.Accuracy * f20()); t.Damage *= f20(); t.StunFactor *= f20();
                        t.GripBreak = Math.Min(0.95f, t.GripBreak * f20()); t.Balance *= f20(); t.Push *= f20();
                    }
                    if (skills)
                    {
                        StyleSkills.AccuracyLogitPerLevel = savedAcc * f50();
                        StyleSkills.EffectPerLevel = savedEff * f50();
                        StyleSkills.DefenseScale = savedDef * f50();
                    }
                    // Realismus-Annahmen (nur wenn eingeschaltet): Kraftverhältnisse ±20 %, Annahmen zu Training/Stress ±50 %
                    if (def.ForceData)
                    {
                        foreach (var kv in savedForce) Realism.ForceRatio[kv.Key] = kv.Value * f20();
                        if (skills) Realism.ForceSkillAtLevel2 = 1f + (savedForceSkill - 1f) * f50();
                    }
                    if (def.Stress) { Realism.StressBase = savedStressBase * f50(); Realism.StressPerComplexity = savedStressC * f50(); }
                    if (def.Experience != Experience.Experte) Realism.ExperiencePenaltyPerComplexity = savedExpPen * f50();
                    var res = RunAll(mass, episodes, extended, skills);
                    for (int i = 0; i < nStyles; i++)
                    {
                        var b = baseResults[i].Rows; var r = res[i].Rows;
                        if (b.Count == 0 || r.Count == 0) continue;
                        if (r[0].Technique == b[0].Technique) top1Same[i]++;
                        if (r.Take(2).Any(x => x.Technique == b[0].Technique)) top2[i]++;
                        winners[i][r[0].Technique] = winners[i].TryGetValue(r[0].Technique, out int w) ? w + 1 : 1;
                        rho[i] += Spearman(b.Select(x => x.Technique).ToList(), r.Select(x => x.Technique).ToList());
                    }
                    // zurücksetzen für die nächste Ziehung
                    for (int k = 0; k < all.Count; k++)
                    {
                        var v = saved[k]; var t = all[k];
                        t.Accuracy = v[0]; t.Damage = v[1]; t.StunFactor = v[2]; t.GripBreak = v[3]; t.Balance = v[4]; t.Push = v[5];
                    }
                }
            }
            finally
            {
                for (int k = 0; k < all.Count; k++)
                {
                    var v = saved[k]; var t = all[k];
                    t.Accuracy = v[0]; t.Damage = v[1]; t.StunFactor = v[2]; t.GripBreak = v[3]; t.Balance = v[4]; t.Push = v[5];
                }
                StyleSkills.AccuracyLogitPerLevel = savedAcc; StyleSkills.EffectPerLevel = savedEff; StyleSkills.DefenseScale = savedDef;
                foreach (var kv in savedForce) Realism.ForceRatio[kv.Key] = kv.Value;
                Realism.ForceSkillAtLevel2 = savedForceSkill; Realism.StressBase = savedStressBase;
                Realism.StressPerComplexity = savedStressC; Realism.ExperiencePenaltyPerComplexity = savedExpPen;
            }

            var sb = new StringBuilder();
            sb.AppendLine("## Robustheit (Sensitivitätsanalyse)");
            sb.AppendLine();
            sb.AppendLine($"{draws} Ziehungen, in jeder werden alle Kennzahlen jeder Technik (Trefferquote, Schaden, Betäubung, Griff lösen, " +
                          "Gleichgewicht, Abstand) zufällig um bis zu ±20 % verändert" + (skills ? " und die Stärken/Verteidigung pro Stil um bis zu ±50 %" : "") +
                          (def.ForceData ? ", die gemessenen Kraftverhältnisse um ±20 %" : "") +
                          (def.Stress ? ", die Stress-Annahmen um ±50 %" : "") +
                          $". {episodes} Episoden pro Zelle. **Gleiche beste Technik** = wie oft die Nummer 1 dieselbe bleibt, " +
                          "**unter den ersten zwei** = wie oft sie mindestens Platz 2 bleibt, **Rangkorrelation** = Spearman zwischen der Rangliste oben " +
                          "und der gestörten (1 = identische Reihenfolge).");
            sb.AppendLine();
            sb.AppendLine("| Stil | beste Technik (oben) | gleiche beste Technik | unter den ersten zwei | Rangkorrelation | andere Sieger |");
            sb.AppendLine("|---|---|---:|---:|---:|---|");
            for (int i = 0; i < nStyles; i++)
            {
                var b = baseResults[i];
                if (b.Rows.Count == 0) continue;
                string others = string.Join(", ", winners[i].Where(kv => kv.Key != b.Rows[0].Technique).OrderByDescending(kv => kv.Value)
                                                         .Select(kv => TechniqueLibrary.All[kv.Key].Name + " (" + kv.Value + "×)"));
                sb.AppendLine($"| {StyleName(b.Style)} | `{TechniqueLibrary.All[b.Rows[0].Technique].Name}` | {Pct(100f * top1Same[i] / draws)} | " +
                              $"{Pct(100f * top2[i] / draws)} | {(rho[i] / draws).ToString("0.00", CultureInfo.InvariantCulture)} | {(others.Length > 0 ? others : "–")} |");
            }
            sb.AppendLine();
            sb.AppendLine("**Lesart:** Bleibt die beste Technik in den meisten Ziehungen dieselbe und ist die Rangkorrelation hoch (über 0.8), " +
                          "hängt das Ergebnis nicht an den genauen Zahlen, sondern an der Art der Technik. Wo die Sieger wechseln, liegen " +
                          "mehrere Techniken praktisch gleichauf und die Reihenfolge zwischen ihnen ist nicht belastbar.");
            sb.AppendLine();
            return sb.ToString();
        }

        /// <summary>Spearman-Rangkorrelation zweier Ranglisten (nur Techniken, die in beiden vorkommen).</summary>
        static double Spearman(List<int> a, List<int> b)
        {
            var common = a.Where(b.Contains).ToList();
            int n = common.Count;
            if (n < 3) return 1.0;
            var orderA = common.OrderBy(x => a.IndexOf(x)).ToList();
            var orderB = common.OrderBy(x => b.IndexOf(x)).ToList();
            double d2 = 0;
            foreach (int x in common) { int d = orderA.IndexOf(x) - orderB.IndexOf(x); d2 += d * d; }
            return 1.0 - 6.0 * d2 / (n * (double)(n * n - 1));
        }

        // ------------------------------------------------------------------ Bericht
        static readonly string[] ScenarioDe = { "Handgelenk", "Wand", "Umklammerung", "Würgen", "Boden (Mount)", "Ecke (Schläge)" };

        public static string ScenarioName(Scenario s) => (int)s < ScenarioDe.Length ? ScenarioDe[(int)s] : s.ToString();

        static string Pct(float v) => v.ToString("0", CultureInfo.InvariantCulture) + " %";
        static string Pp(float v) => (v >= 0 ? "+" : "−") + Math.Abs(v).ToString("0.0", CultureInfo.InvariantCulture);

        public static string Report(List<StyleResult> results, float mass, int episodes, bool extended, bool skills = true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Wirksamkeit der Techniken pro Kampfstil");
            sb.AppendLine();
            sb.AppendLine("*Automatisch erzeugt mit `mono simcheck.exe techniques " + mass.ToString("0.0#", CultureInfo.InvariantCulture) + " " + episodes +
                          " docs/TECHNIKEN.md` (TechniqueRanking.cs). Nicht von Hand ändern.*");
            sb.AppendLine();
            sb.AppendLine("Die grössere Person ist " + mass.ToString("0.0#", CultureInfo.InvariantCulture) + "-mal so schwer. " +
                          episodes + " Episoden pro Stil, Technik und Szenario, Modell = Standard (nicht kalibriert), Technik-Katalog = " +
                          (extended ? "voll" : "ursprünglich") + ", Stärken und Verteidigung pro Stil = " + (skills ? "an" : "aus") + ".");
            sb.AppendLine();
            sb.AppendLine("**So ist es gerechnet:** Die kleinere Person setzt in jeder Lage, in der es geht, *nur diese eine Technik* ein " +
                          "und flieht sonst. Verglichen wird mit reinem Fliehen ohne Technik (gleiche Zufallszahlen). " +
                          "**Nutzen** = Unterschied der Fluchtquote in Prozentpunkten, gemittelt über die Szenarien, in denen die Technik zum Einsatz kam. " +
                          "So zeigt sich der Beitrag jeder Technik für sich allein. Kombinationen, wie sie der trainierte Agent lernt, " +
                          "sind meist noch besser. Seine Rangliste steht im StatsHUD (Tab «Techniken», Spalte «entscheidend»).");
            sb.AppendLine();
            sb.AppendLine("**Wichtig:** Alle Kennzahlen der Techniken sind Modellannahmen (docs/MODELL.md). Die Rangliste zeigt, was *im Modell* wirkt, " +
                          "und ist kein Beweis für die echte Welt.");
            sb.AppendLine();

            // Welche Realismus-Schalter galten (docs/MODELL.md 3c)
            var cfg = new CombatSimulation.Settings();
            var on = new List<string>();
            if (cfg.ForceData) on.Add("Schaden aus Kraftmessungen");
            if (cfg.Stress) on.Add("Stress");
            if (cfg.AttackerTypes) on.Add("Angreifer-Typen und Anpassung an wiederholte Techniken");
            if (cfg.Injuries) on.Add("Verletzungen");
            if (cfg.EnvironmentVariation) on.Add("enge Gänge und Kleidungsgriffe");
            sb.AppendLine("Realismus (docs/MODELL.md 3c): " + (on.Count == 0 ? "aus" : string.Join(", ", on)) +
                          "; Erfahrung der kleineren Person: " + cfg.Experience + ".");
            sb.AppendLine();

            // Übersicht: beste Technik pro Stil
            sb.AppendLine("## Beste Technik pro Stil");
            sb.AppendLine();
            sb.AppendLine("| Stil | beste Technik | Nutzen | stärkstes Szenario | zweitbeste |");
            sb.AppendLine("|---|---|---:|---|---|");
            foreach (var r in results)
            {
                if (r.Rows.Count == 0) continue;
                var b = r.Rows[0];
                string second = r.Rows.Count > 1 ? Name(r.Rows[1].Technique, r.Style) + " (" + Pp(r.Rows[1].Gain) + ")" : "–";
                sb.AppendLine($"| {StyleName(r.Style)} | {Name(b.Technique, r.Style)} | {Pp(b.Gain)} | {ScenarioName(b.BestScenario)} ({Pp(b.BestGain)}) | {second} |");
            }
            sb.AppendLine();

            if (skills)
            {
                sb.AppendLine("## Stärken und Verteidigung pro Stil (Annahmen, docs/MODELL.md 3b)");
                sb.AppendLine();
                sb.AppendLine("Stufe 0 = kein Schwerpunkt, 1 = trainiert, 2 = Kernkompetenz. Pro Stufe +" +
                              StyleSkills.AccuracyLogitPerLevel.ToString("0.00", CultureInfo.InvariantCulture) + " Logit Trefferquote und +" +
                              (100f * StyleSkills.EffectPerLevel).ToString("0", CultureInfo.InvariantCulture) + " % Wirkung. " +
                              "Verteidigung: weniger Treffer des Angreifers (Prozentpunkte), seltener zu Boden gebracht / gepackt (Prozent).");
                sb.AppendLine();
                sb.Append("| Stil |");
                for (int c = 1; c <= 8; c++) sb.Append(" " + StyleSkills.ClassName((TechniqueClass)c) + " |");
                sb.AppendLine(" Schläge abwehren | am Boden | Takedown-Abwehr | Griff-Abwehr |");
                sb.Append("|---|"); for (int c = 1; c <= 8; c++) sb.Append(":---:|"); sb.AppendLine("---:|---:|---:|---:|");
                foreach (var r in results)
                {
                    sb.Append("| " + StyleName(r.Style) + " |");
                    for (int c = 1; c <= 8; c++) { int lv = StyleSkills.Level(r.Style, (TechniqueClass)c); sb.Append(" " + (lv == 0 ? "·" : lv.ToString()) + " |"); }
                    var d = StyleSkills.DefenseOf(r.Style);
                    sb.AppendLine($" {Pct(100f * d.Strike)} | {Pct(100f * d.Ground)} | {Pct(100f * d.Takedown)} | {Pct(100f * d.Grab)} |");
                }
                sb.AppendLine();
            }

            // Details pro Stil
            foreach (var r in results)
            {
                sb.AppendLine("## " + StyleName(r.Style));
                sb.AppendLine();
                sb.Append("Nur fliehen (Basis): ");
                sb.AppendLine(string.Join(" · ", Enumerable.Range(0, EnumCounts.Scenarios).Select(sc => ScenarioName((Scenario)sc) + " " + Pct(100f * r.BaseRate[sc]))));
                sb.AppendLine();
                sb.AppendLine("| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |");
                sb.AppendLine("|---:|---|---:|---|---:|---:|:---:|");
                int i = 1;
                foreach (var row in r.Rows)
                {
                    var t = TechniqueLibrary.All[row.Technique];
                    sb.AppendLine($"| {i++} | {Name(row.Technique, r.Style)} | {Pp(row.Gain)} | {ScenarioName(row.BestScenario)} ({Pp(row.BestGain)}) | " +
                                  $"{Pct(100f * row.HitRate)} | {Pct(100f * row.ReleaseRate)} | {(t.IsExtended ? "✓" : "")} |");
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        static readonly string[] StyleDe =
        {
            "Untrainiert", "Boxen", "Kickboxen", "Muay Thai", "Karate", "Taekwondo", "BJJ", "Ju-Jutsu",
            "Judo", "Ringen", "Aikido", "Krav Maga", "Wing Tsun", "MMA", "Alle Techniken"
        };

        public static string StyleName(Style s) => (int)s < StyleDe.Length ? StyleDe[(int)s] : s.ToString();

        /// <summary>Name ohne Unity-Abhängigkeit: Beschreibung aus der Bibliothek (TechniqueAnimations hat die Anzeigenamen, braucht aber Unity).</summary>
        static string Name(int tech, Style s)
        {
            var t = TechniqueLibrary.All[tech];
            return t.Description.Length > 0 ? Capitalize(t.Description) + " (`" + t.Name + "`)" : t.Name;
        }

        static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
