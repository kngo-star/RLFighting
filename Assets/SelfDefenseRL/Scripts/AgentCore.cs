using System;
using System.Globalization;
using System.Text;

namespace SelfDefenseRL
{
    /// <summary>
    /// Kern des RL-Problems in reinem C# (ohne Unity): Observations, Action-Maske, Reward und CSV-Zeile.
    /// Wird von <see cref="DefenderAgent"/> (Unity + ML-Agents) UND vom Trainings-Server ohne Unity
    /// (tools/EnvServer.cs) benutzt. So ist garantiert, dass beide exakt dasselbe MDP trainieren.
    /// </summary>
    public static class AgentCore
    {
        public const int ObservationSize = 47;
        public static int MaskSize => EnumCounts.MoveActions + TechniqueLibrary.Count;

        /// <summary>Gewichte der Belohnungsfunktion (Reward).</summary>
        public struct RewardWeights
        {
            public float Escape, GripReleased, Knockdown, Incapacitated, DamagePerUnit,
                         PositionWorsened, PositionImproved, Fail, PerDecision;

            public static RewardWeights Default => new RewardWeights
            {
                Escape = 1.0f, GripReleased = 0.2f, Knockdown = 0.1f, Incapacitated = 0.3f,
                DamagePerUnit = 0.5f, PositionWorsened = 0.3f, PositionImproved = 0.1f,
                Fail = 1.0f, PerDecision = 0.001f
            };
        }

        /// <summary>
        /// Annahme: Kraftunterschied wächst schneller als der Masseunterschied
        /// (Oberkörperkraft deutlich höher als das Gewichtsverhältnis). Per Sensitivitätsanalyse variieren!
        /// </summary>
        public static float DefaultStrengthRatio(float massRatio) => (float)Math.Pow(massRatio, 1.3) * 1.1f;

        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        /// <summary>Schreibt die 47 Observations in <paramref name="o"/> (ab <paramref name="offset"/>).</summary>
        public static void WriteObservations(CombatSimulation s, float[] o, int offset = 0)
        {
            float h = s.S.ArenaHalfSize;
            int k = offset;

            for (int i = 0; i < EnumCounts.Scenarios; i++) o[k++] = (int)s.Scenario == i ? 1f : 0f;   // 6
            for (int i = 0; i < EnumCounts.Styles; i++) o[k++] = (int)s.Style == i ? 1f : 0f;         // 15

            o[k++] = s.MassRatio - 1f;
            o[k++] = (s.StrengthRatio - 1f) / 1.5f;

            o[k++] = s.DefHealth;
            o[k++] = s.DefStamina;
            o[k++] = s.DefGrounded ? 1f : 0f;
            o[k++] = Clamp01(s.DefBusy);
            o[k++] = s.DefGuard > 0f ? 1f : 0f;

            for (int i = 0; i < EnumCounts.GripTypes; i++) o[k++] = (int)s.Grip == i ? 1f : 0f;       // 6

            o[k++] = s.GripStrength;
            o[k++] = Clamp01(s.AttStun / 3f);
            o[k++] = Clamp01(s.AttBalance);
            o[k++] = Clamp01(s.AttDown / 3f);
            o[k++] = s.AttDamage;

            o[k++] = (s.AX - s.DX) / (2f * h);
            o[k++] = (s.AZ - s.DZ) / (2f * h);
            o[k++] = Clamp01(s.Distance / s.S.EscapeDistance);

            o[k++] = s.DX / h;
            o[k++] = s.DZ / h;
            o[k++] = Clamp01(s.SpaceBehind() / (2f * h));

            o[k++] = Clamp01(s.Time / s.S.MaxEpisodeTime);
            o[k++] = s.S.DirtyTricksForAll ? 1f : 0f;
            // Summe: 6 + 15 + 26 = 47
        }

        /// <summary>
        /// Action-Maske: 1 = erlaubt, 0 = gesperrt. Zuerst die 5 Bewegungen, dann alle Techniken.
        /// Technik 0 ("None") und Bewegung 0 ("Stay") sind immer erlaubt.
        /// </summary>
        public static void WriteMask(CombatSimulation s, float[] m, int offset = 0)
        {
            bool canMove = s.CanMove;
            m[offset] = 1f;
            for (int i = 1; i < EnumCounts.MoveActions; i++) m[offset + i] = canMove ? 1f : 0f;
            int t0 = offset + EnumCounts.MoveActions;
            m[t0] = 1f;
            for (int i = 1; i < TechniqueLibrary.Count; i++) m[t0 + i] = s.IsTechniqueAvailable(i) ? 1f : 0f;
        }

        /// <summary>Belohnung für einen Entscheidungsschritt aus den Ereignissen der Simulation.</summary>
        public static float Reward(CombatSimulation.Events e, RewardWeights w)
        {
            float r = -w.PerDecision;
            r -= w.DamagePerUnit * e.DamageTaken;
            r += w.GripReleased * e.GripsReleased;
            r += w.Knockdown * e.Knockdowns;
            if (e.Incapacitated) r += w.Incapacitated;
            r -= w.PositionWorsened * e.PositionWorsened;
            r += w.PositionImproved * e.PositionImproved;
            if (e.Success) r += w.Escape;
            if (e.Failed) r -= w.Fail;
            return r;
        }

        // ================================================================== CSV (eine Zeile pro Episode)
        public static string CsvHeader()
        {
            var sb = new StringBuilder();
            sb.Append("scenario,style,mass_ratio,strength_ratio,success,end_reason,time,health_left,attacker_damage,damage_taken,times_grabbed,takedowns,time_pinned_wall,first_release_time,decisive_technique,dirty_tricks");
            foreach (var pre in new[] { ",uses_", ",hits_", ",releases_", ",knockdowns_", ",wallturns_" })
                for (int i = 1; i < TechniqueLibrary.Count; i++) sb.Append(pre).Append(TechniqueLibrary.All[i].Name);
            return sb.ToString();
        }

        public static string CsvRow(CombatSimulation sim)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(sim.Scenario).Append(',')
              .Append(sim.Style).Append(',')
              .Append(sim.MassRatio.ToString("0.###", inv)).Append(',')
              .Append(sim.StrengthRatio.ToString("0.###", inv)).Append(',')
              .Append(sim.Success ? 1 : 0).Append(',')
              .Append(sim.EndReason.Replace(',', ' ')).Append(',')
              .Append(sim.Time.ToString("0.##", inv)).Append(',')
              .Append(Math.Max(0f, sim.DefHealth).ToString("0.###", inv)).Append(',')
              .Append(sim.AttDamage.ToString("0.###", inv)).Append(',')
              .Append(sim.DamageTakenTotal.ToString("0.###", inv)).Append(',')
              .Append(sim.TimesGrabbed).Append(',')
              .Append(sim.Takedowns).Append(',')
              .Append(sim.TimePinnedToWall.ToString("0.##", inv)).Append(',')
              .Append(sim.FirstReleaseTime.ToString("0.##", inv)).Append(',')
              .Append(sim.Success ? TechniqueLibrary.All[sim.DecisiveTechnique].Name : "").Append(',')
              .Append(sim.S.DirtyTricksForAll ? 1 : 0);
            foreach (var arr in new[] { sim.TechniqueUses, sim.TechniqueHits, sim.TechniqueReleases, sim.TechniqueKnockdowns, sim.TechniqueWallTurns })
                for (int i = 1; i < TechniqueLibrary.Count; i++) sb.Append(',').Append(arr[i]);
            return sb.ToString();
        }
    }
}
