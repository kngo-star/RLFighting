using System.Collections.Generic;
using System.Text;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// RL-Agent «kleinere Person». Entscheidet auf hoher Ebene (Bewegung + Technik),
    /// die eigentliche Kampflogik steckt in <see cref="CombatSimulation"/>.
    ///
    /// Actions (diskret):
    ///   Branch 0: Bewegung (5)          – siehe MoveAction
    ///   Branch 1: Technik (TechniqueLibrary.Count) – per Action Masking auf Stil + Lage begrenzt
    /// Observations: 47 Floats (siehe CollectObservations)
    /// </summary>
    public class DefenderAgent : Agent
    {
        public const int ObservationSize = 47;

        [Header("Episode-Setup (-1 = aus Trainings-Config bzw. zufällig)")]
        [Tooltip("-1 = zufällig / Config, sonst Index aus Scenario")]
        public int fixedScenario = -1;
        [Tooltip("-1 = zufällig / Config, sonst Index aus Style")]
        public int fixedStyle = -1;
        [Tooltip("-1 = zufällig 1.0–1.8 / Config")]
        public float fixedMassRatio = -1f;
        [Tooltip("-1 = aus Masse abgeleitet / Config")]
        public float fixedStrengthRatio = -1f;

        [Header("Simulation")]
        [Tooltip("Muss zum DecisionRequester.DecisionPeriod passen")]
        public int ticksPerDecision = 5;
        public int seed = 0;

        [Header("Auswertung")]
        public bool logEpisodesToCsv = false;
        [Tooltip("Geht systematisch alle Kombinationen Szenario × Stil × Grösse durch (für faire Auswertung)")]
        public bool evaluationSweep = false;

        [Tooltip("Nur Demo (ohne Trainer): so viele Sekunden bleibt das Ende einer Episode stehen, damit man die Flucht " +
                 "bzw. das Scheitern sieht. Im Training (mit Trainer) und im Auswertungs-Durchlauf immer aus.")]
        public float endPauseSeconds = 3f;
        /// <summary>Für die Darstellung: Sekunden seit Ende der Episode während der Demo-Pause, sonst −1.</summary>
        [System.NonSerialized] public float EndPauseElapsed = -1f;
        float endPauseStart;
        bool ShowEndPause => endPauseSeconds > 0f && !evaluationSweep && !Academy.Instance.IsCommunicatorOn;

        /// <summary>Wird nach jeder Episode aufgerufen (für Live-Statistik im StatsHUD).</summary>
        public static event System.Action<CombatSimulation> EpisodeFinished;

        public static readonly float[] SweepMassRatios = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f };
        static int sweepCounter;

        /// <summary>-1 = aus Config (dirty_tricks), 0 = aus, 1 = an. Wird vom StatsHUD-Knopf gesetzt.</summary>
        public static int DirtyTricksOverride = -1;

        /// <summary>-1 = aus Config (calibrated), 0 = altes Modell, 1 = mit echten Daten kalibriert. Knopf im StatsHUD.</summary>
        public static int CalibratedOverride = -1;

        [Header("Rewards")]
        public float rewardEscape = 1.0f;
        public float rewardGripReleased = 0.2f;
        public float rewardKnockdown = 0.1f;
        public float rewardIncapacitated = 0.3f;
        public float penaltyDamagePerUnit = 0.5f;
        public float penaltyPositionWorsened = 0.3f;
        public float rewardPositionImproved = 0.1f;
        public float penaltyFail = 1.0f;
        public float penaltyPerDecision = 0.001f;

        public CombatSimulation Sim { get; private set; }

        // ================================================================== Für die Anzeige (RL live im Dashboard)
        /// <summary>Reward einer Episode, aufgeteilt nach Bestandteilen (Reward Engineering).</summary>
        public struct RewardParts
        {
            public float Escape, GripReleased, Knockdown, Incapacitated, Damage, Position, Fail, Time;
            public float Total => Escape + GripReleased + Knockdown + Incapacitated + Damage + Position + Fail + Time;
        }

        /// <summary>Wird nach jeder Entscheidung aufgerufen: (Bewegung, Technik). Für die Exploration-Anzeige.</summary>
        public static event System.Action<int, int> DecisionTaken;
        /// <summary>Wird am Episodenende aufgerufen: (Agent, Return = Summe aller Rewards der Episode).</summary>
        public static event System.Action<DefenderAgent, float> EpisodeReturnFinished;

        [System.NonSerialized] public RewardParts EpisodeParts;            // laufende Episode
        [System.NonSerialized] public RewardParts LastEpisodeParts;        // letzte abgeschlossene Episode
        public readonly List<float> StepRewards = new List<float>();   // r_t der laufenden Episode
        public float[] LastEpisodeStepRewards = new float[0];          // r_t der letzten Episode
        public int LastMove, LastTechnique, DecisionCount;
        public float LastReward;
        public float LastDecisionTime { get; private set; }

        /// <summary>
        /// Passt Behavior Parameters automatisch an, falls die Szene mit einer älteren Version gebaut wurde
        /// (z. B. weniger Techniken). Muss vor der Initialisierung von ML-Agents passieren.
        /// </summary>
        protected override void Awake()
        {
            var bp = GetComponent<BehaviorParameters>();
            if (bp != null)
            {
                var brain = bp.BrainParameters;
                if (brain.VectorObservationSize != ObservationSize)
                {
                    Debug.LogWarning($"[SelfDefenseRL] Observation-Grösse {brain.VectorObservationSize} → {ObservationSize} korrigiert. Bitte Szene neu erstellen.");
                    brain.VectorObservationSize = ObservationSize;
                }
                var spec = brain.ActionSpec;
                bool ok = spec.NumDiscreteActions == 2 && spec.BranchSizes[0] == EnumCounts.MoveActions
                          && spec.BranchSizes[1] == TechniqueLibrary.Count && spec.NumContinuousActions == 0;
                if (!ok)
                {
                    Debug.LogWarning($"[SelfDefenseRL] Aktionen korrigiert auf ({EnumCounts.MoveActions}, {TechniqueLibrary.Count}). Bitte Szene neu erstellen.");
                    brain.ActionSpec = ActionSpec.MakeDiscrete(EnumCounts.MoveActions, TechniqueLibrary.Count);
                }
            }
            base.Awake();
        }

        public override void Initialize()
        {
            Sim = new CombatSimulation(seed);
        }

        // ================================================================== Episode
        public override void OnEpisodeBegin()
        {
            EndPauseElapsed = -1f;
            var p = Academy.Instance.EnvironmentParameters;
            Sim.S.MassScalingFloor = p.GetWithDefault("mass_scaling_floor", 0f);
            Sim.S.StrengthScalingFloor = p.GetWithDefault("strength_scaling_floor", 0f);
            EpisodeParts = default;
            StepRewards.Clear();
            DecisionCount = 0; LastReward = 0f; LastMove = 0; LastTechnique = 0;
            Sim.S.DirtyTricksForAll = DirtyTricksOverride >= 0 ? DirtyTricksOverride == 1 : p.GetWithDefault("dirty_tricks", 0f) > 0.5f;
            // Kalibrierter Modus (docs/KALIBRIERUNG.md): Kraft, Trefferquoten und Dauer aus echten Daten
            Sim.S.Calibrated = CalibratedOverride >= 0 ? CalibratedOverride == 1 : p.GetWithDefault("calibrated", 0f) > 0.5f;
            Sim.S.StrengthComposition = p.GetWithDefault("strength_composition", 1f);
            // Voller Technik-Katalog pro Stil (Standard). 0 = ursprünglicher Katalog (Vergleich mit älteren Läufen).
            Sim.S.ExtendedTechniques = p.GetWithDefault("extended_techniques", 1f) > 0.5f;
            // Stärken und Verteidigung pro Stil (Standard). 0 = jede Technik wirkt bei jedem Stil gleich (wie vorher).
            Sim.S.StyleSkills = p.GetWithDefault("style_skills", 1f) > 0.5f;
            // Realismus (docs/MODELL.md 3c): alle 0 und experience 2 = Rechnung wie vorher.
            Sim.S.ForceData = p.GetWithDefault("force_data", 1f) > 0.5f;
            Sim.S.Stress = p.GetWithDefault("stress", 1f) > 0.5f;
            // experience -1 = pro Episode zufällig Kurs / Fortgeschritten / Experte (Realismus 2); der Agent sieht die Stufe nicht
            int exp = Mathf.RoundToInt(p.GetWithDefault("experience", 2f));
            Sim.S.Experience = exp < 0 ? (Experience)Random.Range(0, 3) : (Experience)Mathf.Clamp(exp, 0, 2);
            Sim.S.AttackerTypes = p.GetWithDefault("attacker_types", 1f) > 0.5f;
            Sim.S.Injuries = p.GetWithDefault("injuries", 1f) > 0.5f;
            Sim.S.EnvironmentVariation = p.GetWithDefault("environment_variation", 1f) > 0.5f;
            // Realismus 2 (docs/MODELL.md 3e): Standard aus = Rechnung wie vorher
            Sim.S.Freeze = p.GetWithDefault("freeze", 0f) > 0.5f;
            Sim.S.HardGround = p.GetWithDefault("hard_ground", 0f) > 0.5f;
            Sim.S.ParameterNoise = Mathf.Clamp(p.GetWithDefault("parameter_noise", 0f), 0f, 0.9f);

            if (evaluationSweep)
            {
                int cell = sweepCounter++;
                int sc = cell % EnumCounts.Scenarios;
                int stIdx = fixedStyle >= 0 ? fixedStyle : (cell / EnumCounts.Scenarios) % EnumCounts.Styles;
                int stCount = fixedStyle >= 0 ? 1 : EnumCounts.Styles;
                float m = SweepMassRatios[(cell / (EnumCounts.Scenarios * stCount)) % SweepMassRatios.Length];
                Sim.Reset((Scenario)sc, (Style)stIdx, m, DefaultStrengthRatio(m));
                Sim.ConsumeEvents();
                return;
            }

            int scenario = fixedScenario >= 0 ? fixedScenario : (int)p.GetWithDefault("scenario", -1f);
            if (scenario < 0 || scenario >= EnumCounts.Scenarios) scenario = Random.Range(0, EnumCounts.Scenarios);

            int style = fixedStyle >= 0 ? fixedStyle : (int)p.GetWithDefault("style", -1f);
            if (style < 0 || style >= EnumCounts.Styles) style = Random.Range(0, EnumCounts.Styles);

            float mass = fixedMassRatio > 0f ? fixedMassRatio : p.GetWithDefault("mass_ratio", -1f);
            if (mass <= 0f)
            {
                float maxMass = p.GetWithDefault("mass_ratio_max", 1.8f);
                mass = Random.Range(1.0f, maxMass);
            }

            float strength = fixedStrengthRatio > 0f ? fixedStrengthRatio : p.GetWithDefault("strength_ratio", -1f);
            if (strength <= 0f) strength = DefaultStrengthRatio(mass);

            Sim.Reset((Scenario)scenario, (Style)style, mass, strength);
            Sim.ConsumeEvents();
        }

        /// <summary>
        /// Annahme: Kraftunterschied wächst schneller als der Masseunterschied
        /// (die Oberkörperkraft der grösseren Person ist meist deutlich höher, als das Gewicht allein erwarten lässt).
        /// Im Bericht begründen und per Sensitivitätsanalyse variieren!
        /// </summary>
        public static float DefaultStrengthRatio(float massRatio) => Mathf.Pow(massRatio, 1.3f) * 1.1f;

        // ================================================================== Observations
        public override void CollectObservations(VectorSensor sensor)
        {
            var s = Sim;
            float h = s.S.ArenaHalfSize;

            sensor.AddOneHotObservation((int)s.Scenario, EnumCounts.Scenarios);          // 6
            sensor.AddOneHotObservation((int)s.Style, EnumCounts.Styles);                // 15

            sensor.AddObservation(s.MassRatio - 1f);                                     // 1
            sensor.AddObservation((s.StrengthRatio - 1f) / 1.5f);                         // 1

            sensor.AddObservation(s.DefHealth);                                          // 1
            sensor.AddObservation(s.DefStamina);                                         // 1
            sensor.AddObservation(s.DefGrounded);                                        // 1
            sensor.AddObservation(Mathf.Clamp01(s.DefBusy));                              // 1
            sensor.AddObservation(s.DefGuard > 0f);                                      // 1

            sensor.AddOneHotObservation((int)s.Grip, EnumCounts.GripTypes);              // 6

            sensor.AddObservation(s.GripStrength);                                       // 1
            sensor.AddObservation(Mathf.Clamp01(s.AttStun / 3f));                         // 1
            sensor.AddObservation(Mathf.Clamp01(s.AttBalance));                           // 1
            sensor.AddObservation(Mathf.Clamp01(s.AttDown / 3f));                         // 1
            sensor.AddObservation(s.AttDamage);                                          // 1

            sensor.AddObservation((s.AX - s.DX) / (2f * h));                              // 1
            sensor.AddObservation((s.AZ - s.DZ) / (2f * h));                              // 1
            sensor.AddObservation(Mathf.Clamp01(s.Distance / s.S.EscapeDistance));        // 1

            sensor.AddObservation(s.DX / h);                                             // 1
            sensor.AddObservation(s.DZ / h);                                             // 1
            sensor.AddObservation(Mathf.Clamp01(s.SpaceBehind() / (2f * h)));             // 1

            sensor.AddObservation(Mathf.Clamp01(s.Time / s.S.MaxEpisodeTime));            // 1
            sensor.AddObservation(Sim.S.DirtyTricksForAll);                              // 1
            // Summe: 6 + 15 + 26 = 47
            // Realismus 2: Erfahrung und harter Boden sind bewusst NICHT in der Beobachtung. So bleibt die Grösse 47
            // (ältere Modelle wie offen_v1 laufen weiter), und der Agent lernt eine Strategie, die für alle Stufen trägt.
        }

        // ================================================================== Action Masking
        public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
        {
            if (!Sim.CanMove)
                for (int m = 1; m < EnumCounts.MoveActions; m++)
                    actionMask.SetActionEnabled(0, m, false);

            for (int i = 1; i < TechniqueLibrary.Count; i++)
                if (!Sim.IsTechniqueAvailable(i))
                    actionMask.SetActionEnabled(1, i, false);
        }

        // ================================================================== Actions + Rewards
        public override void OnActionReceived(ActionBuffers actions)
        {
            // Demo-Pause nach dem Ende: Simulation steht, nur die Darstellung zeigt das Ergebnis (kein Reward, keine Statistik)
            if (EndPauseElapsed >= 0f)
            {
                EndPauseElapsed = Time.time - endPauseStart;
                if (EndPauseElapsed < endPauseSeconds) return;
                EndPauseElapsed = -1f;
                EndEpisode();
                return;
            }

            var move = (MoveAction)actions.DiscreteActions[0];
            int tech = actions.DiscreteActions[1];

            float dt = Time.fixedDeltaTime;
            bool couldChooseTechnique = !Sim.Done && Sim.DefBusy <= 0f; // nur echte Wahlmöglichkeiten zählen für die Anzeige
            Sim.ApplyDecision(move, tech, dt);
            for (int i = 0; i < ticksPerDecision && !Sim.Done; i++) Sim.Tick(dt);
            LastDecisionTime = Time.time;

            var e = Sim.ConsumeEvents();
            float r = -penaltyPerDecision;
            r -= penaltyDamagePerUnit * e.DamageTaken;
            r += rewardGripReleased * e.GripsReleased;
            r += rewardKnockdown * e.Knockdowns;
            if (e.Incapacitated) r += rewardIncapacitated;
            r -= penaltyPositionWorsened * e.PositionWorsened;
            r += rewardPositionImproved * e.PositionImproved;
            if (e.Success) r += rewardEscape;
            if (e.Failed) r -= penaltyFail;
            AddReward(r);

            // nur für die Anzeige: dieselben Bestandteile einzeln mitschreiben (ändert den Reward nicht)
            EpisodeParts.Time -= penaltyPerDecision;
            EpisodeParts.Damage -= penaltyDamagePerUnit * e.DamageTaken;
            EpisodeParts.GripReleased += rewardGripReleased * e.GripsReleased;
            EpisodeParts.Knockdown += rewardKnockdown * e.Knockdowns;
            if (e.Incapacitated) EpisodeParts.Incapacitated += rewardIncapacitated;
            EpisodeParts.Position += rewardPositionImproved * e.PositionImproved - penaltyPositionWorsened * e.PositionWorsened;
            if (e.Success) EpisodeParts.Escape += rewardEscape;
            if (e.Failed) EpisodeParts.Fail -= penaltyFail;
            StepRewards.Add(r);
            LastReward = r; LastMove = (int)move; LastTechnique = tech; DecisionCount++;
            if (couldChooseTechnique) DecisionTaken?.Invoke((int)move, tech);

            if (Sim.Done)
            {
                RecordStats();
                if (ShowEndPause) { endPauseStart = Time.time; EndPauseElapsed = 0f; }
                else EndEpisode();
            }
        }

        // ================================================================== Baseline-Heuristik
        /// <summary>
        /// Regelbasierte Baseline (Behavior Type = Heuristic Only): wählt eine zufällige erlaubte Technik,
        /// bewegt sich weg, wenn frei. Dient als Vergleich zum gelernten Agenten.
        /// </summary>
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var d = actionsOut.DiscreteActions;
            d[0] = Sim.CanMove ? (int)MoveAction.AwayFromAttacker : 0;
            if (Sim.CanMove && Sim.SpaceBehind() < 0.5f)
                d[0] = Random.value < 0.5f ? (int)MoveAction.StrafeLeft : (int)MoveAction.StrafeRight;

            int choice = 0, seen = 0;
            for (int i = 1; i < TechniqueLibrary.Count; i++)
            {
                if (!Sim.IsTechniqueAvailable(i)) continue;
                seen++;
                if (Random.Range(0, seen) == 0) choice = i; // Reservoir-Sampling
            }
            d[1] = Random.value < 0.7f ? choice : 0;
        }

        // ================================================================== Statistik
        void RecordStats()
        {
            var stats = Academy.Instance.StatsRecorder;
            float success = Sim.Success ? 1f : 0f;
            string sc = Sim.Scenario.ToString();
            string st = Sim.Style.ToString();

            stats.Add("SelfDefense/Success", success);
            stats.Add($"SelfDefense/Success_{sc}", success);
            stats.Add($"SelfDefense/SuccessStyle_{st}", success);
            stats.Add("SelfDefense/EpisodeTime", Sim.Time);
            stats.Add("SelfDefense/HealthLeft", Mathf.Max(0f, Sim.DefHealth));
            if (Sim.Success) stats.Add("SelfDefense/TimeToEscape", Sim.Time);

            for (int i = 1; i < TechniqueLibrary.Count; i++)
                stats.Add($"SelfDefense/Uses_{TechniqueLibrary.All[i].Name}", Sim.TechniqueUses[i]);

            if (Sim.Success) stats.Add($"SelfDefense/Decisive_{TechniqueLibrary.All[Sim.DecisiveTechnique].Name}", 1f, StatAggregationMethod.Sum);
            stats.Add("SelfDefense/TimePinnedToWall", Sim.TimePinnedToWall);

            if (logEpisodesToCsv) EpisodeCsvLogger.Log(Sim);
            EpisodeFinished?.Invoke(Sim);
            LastEpisodeParts = EpisodeParts;
            LastEpisodeStepRewards = StepRewards.ToArray();
            EpisodeReturnFinished?.Invoke(this, GetCumulativeReward());
        }

        /// <summary>Kurzbeschreibung für die Anzeige über der Figur.</summary>
        public string StatusText()
        {
            var sb = new StringBuilder();
            sb.Append(Sim.Style).Append(" | ").Append(Sim.Scenario).Append('\n');
            if (Sim.DefTechnique > 0) sb.Append(TechniqueLibrary.All[Sim.DefTechnique].Name);
            else sb.Append(Sim.Grip == GripType.None ? (Sim.DefGrounded ? "am Boden" : "frei") : Sim.Grip.ToString());
            sb.Append($"  HP {Sim.DefHealth:0.00}");
            return sb.ToString();
        }
    }
}
