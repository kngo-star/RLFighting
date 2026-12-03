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
        public static string Run(float massRatio, int episodesPerCell, bool extended)
        {
            var results = new List<StyleResult>();
            for (int st = 0; st < EnumCounts.Styles; st++)
            {
                if ((Style)st == Style.Mixed) continue;
                results.Add(RunStyle((Style)st, massRatio, episodesPerCell, extended));
            }
            return Report(results, massRatio, episodesPerCell, extended);
        }

        public static StyleResult RunStyle(Style style, float massRatio, int episodesPerCell, bool extended)
        {
            float strength = (float)Math.Pow(massRatio, 1.3) * 1.1f; // wie SimCheck / Unity-Standard
            var res = new StyleResult { Style = style };
            for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                res.BaseRate[sc] = Simulate(style, (Scenario)sc, 0, massRatio, strength, episodesPerCell, extended, out _, out _, out _);

            foreach (int tech in TechniqueLibrary.TechniquesOf(style, extended))
            {
                var t = TechniqueLibrary.All[tech];
                if (t.IsGuard || t.IsStandUp) continue; // Deckung und Aufstehen sind Grundlagen, keine Befreiung
                var row = new Row { Technique = tech, BestGain = float.MinValue };
                float gainSum = 0f; long uses = 0, hits = 0, releases = 0;
                for (int sc = 0; sc < EnumCounts.Scenarios; sc++)
                {
                    float rate = Simulate(style, (Scenario)sc, tech, massRatio, strength, episodesPerCell, extended, out int u, out int h, out int r);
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
        static float Simulate(Style style, Scenario sc, int tech, float mass, float strength, int episodes, bool extended,
                              out int uses, out int hits, out int releases)
        {
            // gleicher Seed für alle Techniken eines Szenarios → faire Vergleiche (gemeinsame Zufallszahlen)
            var sim = new CombatSimulation(1000 + 37 * (int)sc + 7919 * (int)style);
            sim.S.ExtendedTechniques = extended;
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

        // ------------------------------------------------------------------ Bericht
        static readonly string[] ScenarioDe = { "Handgelenk", "Wand", "Umklammerung", "Würgen", "Boden (Mount)", "Ecke (Schläge)" };

        public static string ScenarioName(Scenario s) => (int)s < ScenarioDe.Length ? ScenarioDe[(int)s] : s.ToString();

        static string Pct(float v) => v.ToString("0", CultureInfo.InvariantCulture) + " %";
        static string Pp(float v) => (v >= 0 ? "+" : "−") + Math.Abs(v).ToString("0.0", CultureInfo.InvariantCulture);

        public static string Report(List<StyleResult> results, float mass, int episodes, bool extended)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Wirksamkeit der Techniken pro Kampfstil");
            sb.AppendLine();
            sb.AppendLine("*Automatisch erzeugt mit `mono simcheck.exe techniques " + mass.ToString("0.0#", CultureInfo.InvariantCulture) + " " + episodes +
                          " docs/TECHNIKEN.md` (TechniqueRanking.cs). Nicht von Hand ändern.*");
            sb.AppendLine();
            sb.AppendLine("Die grössere Person ist " + mass.ToString("0.0#", CultureInfo.InvariantCulture) + "-mal so schwer. " +
                          episodes + " Episoden pro Stil, Technik und Szenario, Modell = Standard (nicht kalibriert), Technik-Katalog = " +
                          (extended ? "voll" : "ursprünglich") + ".");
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
