using System;

namespace SelfDefenseRL
{
    /// <summary>
    /// Reines C#-Kampfmodell ohne Unity-Abhängigkeit (testbar, schnell, deterministisch per Seed).
    /// Unity-Komponenten (Environment, Agent) spiegeln nur den Zustand auf GameObjects.
    ///
    /// Koordinaten: Ebene x/z, Arena = Quadrat [-ArenaHalfSize, +ArenaHalfSize].
    /// Alle Zahlen sind Modellannahmen – siehe docs/MODELL.md.
    /// </summary>
    public class CombatSimulation
    {
        // ------------------------------------------------------------------ Parameter
        public class Settings
        {
            public float ArenaHalfSize = 4f;
            public float EscapeDistance = 3f;   // Abstand, ab dem die Flucht gelungen ist
            public float MaxEpisodeTime = 30f;  // Sekunden
            public float DefenderSpeed = 3.5f;  // m/s
            public float AttackerSpeed = 3.0f;  // m/s (grösser = schwerfälliger beim Antritt)
            public float ReleaseRecovery = 0.6f; // s, die der Angreifer nach einem gelösten Griff braucht
            public float GrabReach = 1.0f;
            public float AttackerStrikeDamage = 0.07f;
            public float AttackerBaseHitChance = 0.55f;
            public float ChokeDamagePerSecond = 0.035f;
            public float TakedownChance = 0.12f;
            // Sensitivitätsanalyse: Untergrenzen für MassScaling/StrengthScaling aller Techniken.
            // 0 = Werte wie in TechniqueLibrary. 0.6 = "keine Technik ist unabhängig von Kraft".
            public float MassScalingFloor = Defaults.MassScalingFloor;
            public float StrengthScalingFloor = 0f;
            /// <summary>true = jeder Stil darf zusätzlich beissen, Augen stechen, in die Hoden treten, Kopfstoss.</summary>
            public bool DirtyTricksForAll = false;
            public float WallDriveSpeed = 0.6f; // m/s, mit der der Angreifer im Clinch zur Wand drückt
            /// <summary>
            /// true = Zahlen aus echten Daten (Kraft aus Studien, Trefferquoten aus UFC, Dauer aus Motion Capture).
            /// false = ursprüngliches Modell (ältere trainierte Modelle bleiben damit gültig). Siehe Calibration.cs.
            /// </summary>
            public bool Calibrated = false;
            /// <summary>Nur kalibriert: 1 = typischer Körperbau-Unterschied kleinere/grössere Person (Daten: Miller 1993), 0 = nur Grössenunterschied.</summary>
            public float StrengthComposition = 1f;
            /// <summary>
            /// true = voller Technik-Katalog pro Stil (TechniqueLibrary.StyleTableExtended, Standard seit Dezember 2026).
            /// false = nur der ursprüngliche Katalog; dann rechnet die Simulation Zahl für Zahl wie vorher (SimCheck "classic").
            /// </summary>
            public bool ExtendedTechniques = true;
            /// <summary>
            /// true = Stärken und Verteidigung pro Stil (StyleSkills, Standard seit Dezember 2026): ein Boxer schlägt besser,
            /// ein Ringer wird seltener zu Boden gebracht usw. false = jede Technik wirkt bei jedem Stil gleich (wie vorher).
            /// </summary>
            public bool StyleSkills = true;

            /// <summary>
            /// Startwerte der Realismus-Schalter für neu erzeugte Simulationen (für Werkzeuge wie SimCheck, Rangliste,
            /// Validierung). Im Training setzt DefenderAgent alle Schalter aus den Umgebungsparametern.
            /// </summary>
            public static class Defaults
            {
                public static bool ForceData = true, Stress = true, AttackerTypes = true, Injuries = true, EnvironmentVariation = true;
                public static Experience Experience = Experience.Experte;
                /// <summary>Realismus 2 (7.12.2026): Schrecksekunde, harter Boden, Streuung unsicherer Annahmen. Standard aus.</summary>
                public static bool Freeze = false, HardGround = false;
                public static float ParameterNoise = 0f;
                /// <summary>Startwert für MassScalingFloor (Sensitivitätsanalyse «kraftunabhängige Techniken», Standard 0).</summary>
                public static float MassScalingFloor = 0f;
                public static void AllOff()
                {
                    ForceData = Stress = AttackerTypes = Injuries = EnvironmentVariation = false;
                    Freeze = HardGround = false; ParameterNoise = 0f;
                    Experience = Experience.Experte;
                }
            }

            // ---- Realismus-Erweiterungen (Dezember 2026), Details in Realism (TechniqueLibrary.cs) und docs/MODELL.md 3c.
            //      Alle aus (bzw. Experience = Experte) = Rechnung wie vorher.
            /// <summary>Schaden aus gemessenen Kraftverhältnissen der Techniken; Stil-Stärke bei Schlägen/Tritten aus trainiert vs. Anfänger.</summary>
            public bool ForceData = Defaults.ForceData;
            /// <summary>Angst/Adrenalin: Trefferquote und Ausführung sinken, bei komplexen Techniken stärker, bei Erfahrenen weniger.</summary>
            public bool Stress = Defaults.Stress;
            /// <summary>Erfahrung der kleineren Person. Experte = Stil-Stärken voll (wie vorher), Kurs = nur einfache Techniken sicher.</summary>
            public Experience Experience = Defaults.Experience;
            /// <summary>Angreifer pro Episode untrainiert, betrunken oder kampferfahren; passt sich an wiederholte Techniken an.</summary>
            public bool AttackerTypes = Defaults.AttackerTypes;
            /// <summary>Verletzte Arme/Beine der kleineren Person schwächen passende Techniken und das Tempo.</summary>
            public bool Injuries = Defaults.Injuries;
            /// <summary>Wechselnde Umgebung: manchmal enger Gang, manchmal Griff in die Kleidung.</summary>
            public bool EnvironmentVariation = Defaults.EnvironmentVariation;

            // ---- Realismus 2 (7.12.2026), Details in Realism (TechniqueLibrary.cs) und docs/MODELL.md 3e. Alle aus = Rechnung wie vorher.
            /// <summary>Schreck und Reaktion: Schrecksekunde am Anfang (Erstarren), unter Stress dauern Techniken länger.</summary>
            public bool Freeze = Defaults.Freeze;
            /// <summary>Harter Boden (Strasse statt Matte) in einem Teil der Episoden: Takedowns und Schläge am Boden verletzen stärker.</summary>
            public bool HardGround = Defaults.HardGround;
            /// <summary>Streuung unsicherer Annahmen pro Episode: 0 = aus, 0.3 = Stress, Treffer und Takedowns des Angreifers ±30 %,
            /// empfindliche Ziele (Augen, Leiste, Kehlkopf) wirken mit zufälliger Kraftabhängigkeit 0 bis 0.6 und nur 40 bis 100 % betäubend.</summary>
            public float ParameterNoise = Defaults.ParameterNoise;
        }

        public Settings S = new Settings();

        // ------------------------------------------------------------------ Episode-Setup
        public Scenario Scenario { get; private set; }
        /// <summary>Art des Angreifers in dieser Episode (ohne attacker_types immer Untrainiert).</summary>
        public AttackerKind Attacker { get; private set; }
        /// <summary>Restliche Schrecksekunde (s): so lange kann die kleinere Person weder handeln noch sich bewegen (Realismus 2).</summary>
        public float FreezeLeft { get; private set; }
        /// <summary>Harter Boden in dieser Episode (Realismus 2).</summary>
        public bool HardSurface { get; private set; }
        /// <summary>Gezogene Faktoren der Streuung in dieser Episode (1 = Modellwert; SensitiveFloor 0 = wie Modell).</summary>
        public float NoiseStress { get; private set; } = 1f;
        public float NoiseAttackerHit { get; private set; } = 1f;
        public float NoiseTakedown { get; private set; } = 1f;
        public float SensitiveFloor { get; private set; }
        /// <summary>Betäubende Wirkung von Treffern an Augen, Leiste, Kehlkopf in dieser Episode (1 = Modellwert, Streuung: 1 − 2u bis 1).</summary>
        public float SensitiveEffect { get; private set; } = 1f;
        /// <summary>Enger Gang in dieser Episode (Breite 2 × HalfX).</summary>
        public bool Corridor { get; private set; }
        /// <summary>Griff in die Kleidung (Kragen, Ärmel) statt an der Haut: schwerer zu lösen.</summary>
        public bool ClothingGrip { get; private set; }
        /// <summary>Halbe Breite (x) und halbe Länge (z) des Raums. Ohne enge Gänge beide = ArenaHalfSize.</summary>
        public float HalfX { get; private set; } = 4f;
        public float HalfZ { get; private set; } = 4f;
        Realism.AttackerProfile ap = Realism.Profile(AttackerKind.Untrainiert);
        public Style Style { get; private set; }
        public float MassRatio { get; private set; }     // Angreifer / kleinere Person (>= 1)
        public float StrengthRatio { get; private set; } // Angreifer / kleinere Person (>= 1); kalibriert = Oberkörper
        public float StrengthUpper { get; private set; } // Oberkörper (Arme, Griffe, Schläge)
        public float StrengthLower { get; private set; } // Beine und Hüfte (Tritte, Gewicht senken, Brücke)

        /// <summary>Kraftverhältnis für eine Körperregion. Im alten Modus überall gleich.</summary>
        public float StrengthFor(BodyRegion r) =>
            r == BodyRegion.Upper ? StrengthUpper : r == BodyRegion.Lower ? StrengthLower
            : (float)Math.Sqrt(StrengthUpper * StrengthLower);
        public float Time { get; private set; }

        // ------------------------------------------------------------------ kleinere Person
        public float DX, DZ;
        public float DefHealth;      // 1 = unverletzt, 0 = verloren
        public float DefStamina;     // 0..1
        public bool DefGrounded;
        public float DefBusy;        // Restzeit der laufenden Technik
        public int DefTechnique;     // laufende Technik (0 = keine)
        public float DefGuard;       // Restzeit Deckung

        // ------------------------------------------------------------------ Angreifer
        public float AX, AZ;
        public GripType Grip;
        public float GripStrength;   // 0..1
        public float AttStun;        // Sekunden
        public float AttBalance;     // 0..1 (1 = stabil)
        public float AttDown;        // Sekunden am Boden
        public float AttDamage;      // 0..1
        public bool AttIncapacitated;
        float attDecisionTimer;

        // Für die Darstellung: wann zuletzt etwas passiert ist
        public float LastAttackerStrikeTime = -10f;
        public int LastDefTechnique;
        public float LastDefTechniqueTime = -10f;

        // ------------------------------------------------------------------ Ergebnis
        public bool Done { get; private set; }
        public bool Success { get; private set; }
        public string EndReason { get; private set; }
        public int[] TechniqueUses = new int[TechniqueLibrary.Count];
        public int[] TechniqueHits = new int[TechniqueLibrary.Count];
        public int[] TechniqueReleases = new int[TechniqueLibrary.Count];   // wie oft diese Technik einen Griff gelöst hat
        public int[] TechniqueKnockdowns = new int[TechniqueLibrary.Count]; // wie oft sie den Angreifer zu Boden gebracht hat
        public int[] TechniqueWallTurns = new int[TechniqueLibrary.Count];  // wie oft sie die Position an der Wand gedreht hat

        // Auswertung pro Episode
        // Für die Darstellung: Treffer nur zeigen, wenn wirklich getroffen wurde
        public float PendingHitRoll = 1f;      // Zufallszahl für den Treffer der laufenden Technik (beim Start gezogen)
        public bool LastDefWasAttack;           // letzte ausgewertete Technik war ein Angriff (Schlag/Tritt/Wurf)
        public bool LastDefHit;                 // ... und hat getroffen
        public bool LastAttackerStrikeHit;      // letzter Schlag des Angreifers hat getroffen

        public int DecisiveTechnique;      // letzte wirksame Technik vor der Flucht (0 = nur Bewegung)
        public float DamageTakenTotal;
        public int TimesGrabbed;
        public int Takedowns;
        public float TimePinnedToWall;     // Sekunden mit Rücken an der Wand, während festgehalten
        public float FirstReleaseTime = -1f;

        /// <summary>Treffer für die Darstellung (Kopf fliegt zurück usw.). Wird von ArenaView abgeholt.</summary>
        public struct HitEvent
        {
            public bool OnDefender;   // true = kleinere Person wurde getroffen, false = Angreifer
            public BodyPart Part;
            public float Strength;    // ~0..1
            public float DirX, DirZ;  // Richtung der Kraft (Welt, x/z)
            public bool Knockdown;
        }
        public readonly System.Collections.Generic.List<HitEvent> Hits = new System.Collections.Generic.List<HitEvent>();

        /// <summary>Verletzung pro Körperteil (BodyPart) für die Anzeige, 0 = unverletzt, 1 = schwer verletzt.</summary>
        public const int PartCount = 7;
        public readonly float[] DefPartDamage = new float[PartCount];
        public readonly float[] AttPartDamage = new float[PartCount];

        int resolvingTechnique;            // Technik, die gerade ausgewertet wird
        StyleSkills.Defense defense;       // Verteidigung des Stils in dieser Episode (leer, wenn StyleSkills aus)
        int lastEffectiveTechnique;
        float gripDirX, gripDirZ = 1f;     // Richtung kleinere Person → Angreifer beim Greifen

        // Körpermasse → Platzbedarf (Meter)
        public float DefRadius => 0.28f;
        public float AttRadius => 0.3f * (float)Math.Pow(MassRatio, 0.6);
        const float LyingMargin = 1.0f;

        /// <summary>Ereignisse seit dem letzten Abholen (für Rewards).</summary>
        public struct Events
        {
            public float DamageTaken;
            public int GripsReleased;
            public int Knockdowns;
            public bool Incapacitated;
            public int PositionWorsened;
            public int PositionImproved;
            public bool Success;
            public bool Failed;
        }
        Events ev;

        readonly Random rng;

        public CombatSimulation(int seed = 0)
        {
            rng = seed == 0 ? new Random() : new Random(seed);
        }

        float R() => (float)rng.NextDouble();
        float R(float a, float b) => a + (b - a) * R();

        public Events ConsumeEvents()
        {
            var e = ev;
            ev = new Events();
            return e;
        }

        // ================================================================== Reset
        public void Reset(Scenario scenario, Style style, float massRatio, float strengthRatio)
        {
            Scenario = scenario;
            Style = style;
            MassRatio = Math.Max(1f, massRatio);
            if (S.Calibrated)
            {
                StrengthUpper = Calibration.StrengthRatio(MassRatio, BodyRegion.Upper, S.StrengthComposition);
                StrengthLower = Calibration.StrengthRatio(MassRatio, BodyRegion.Lower, S.StrengthComposition);
                StrengthRatio = StrengthUpper;
            }
            else
            {
                StrengthRatio = Math.Max(1f, strengthRatio);
                StrengthUpper = StrengthLower = StrengthRatio;
            }
            Time = 0f;
            Done = false;
            Success = false;
            EndReason = "";
            ev = new Events();
            Array.Clear(TechniqueUses, 0, TechniqueUses.Length);
            Array.Clear(TechniqueHits, 0, TechniqueHits.Length);
            Array.Clear(TechniqueReleases, 0, TechniqueReleases.Length);
            Array.Clear(TechniqueKnockdowns, 0, TechniqueKnockdowns.Length);
            Array.Clear(TechniqueWallTurns, 0, TechniqueWallTurns.Length);
            DecisiveTechnique = 0; DamageTakenTotal = 0f; TimesGrabbed = 0; Takedowns = 0;
            TimePinnedToWall = 0f; FirstReleaseTime = -1f;
            Hits.Clear(); Array.Clear(DefPartDamage, 0, PartCount); Array.Clear(AttPartDamage, 0, PartCount);
            resolvingTechnique = 0; lastEffectiveTechnique = 0;
            defense = S.StyleSkills ? StyleSkills.DefenseOf(style, Realism.SkillScale(S.Experience)) : default(StyleSkills.Defense);

            DefHealth = 1f; DefStamina = 1f; DefGrounded = false;
            DefBusy = 0f; DefTechnique = 0; DefGuard = 0f;

            Grip = GripType.None; GripStrength = 0f;
            AttStun = 0f; AttBalance = 1f; AttDown = 0f; AttDamage = 0f; AttIncapacitated = false;
            attDecisionTimer = R(0.3f, 0.7f);
            LastAttackerStrikeTime = -10f; LastDefTechnique = 0; LastDefTechniqueTime = -10f;
            PendingHitRoll = 1f; LastDefWasAttack = false; LastDefHit = false; LastAttackerStrikeHit = false;

            // Angreifer-Typ und Umgebung (nur ziehen, wenn eingeschaltet → sonst gleiche Zufallsfolge wie vorher)
            Attacker = S.AttackerTypes ? Realism.Draw(R()) : AttackerKind.Untrainiert;
            ap = Realism.Profile(Attacker);
            Corridor = S.EnvironmentVariation && R() < Realism.CorridorChance;
            ClothingGrip = S.EnvironmentVariation && R() < Realism.ClothingChance;
            // Realismus 2 (nur ziehen, wenn eingeschaltet → sonst gleiche Zufallsfolge wie vorher)
            FreezeLeft = S.Freeze ? R(0f, Realism.FreezeMax(S.Experience)) : 0f;
            HardSurface = S.HardGround && R() < Realism.HardGroundChance;
            if (S.ParameterNoise > 0f)
            {
                float u = S.ParameterNoise;
                NoiseStress = R(1f - u, 1f + u);
                NoiseAttackerHit = R(1f - u, 1f + u);
                NoiseTakedown = R(1f - u, 1f + u);
                SensitiveFloor = R(0f, 2f * u);
                SensitiveEffect = R(Math.Max(0f, 1f - 2f * u), 1f);
            }
            else { NoiseStress = NoiseAttackerHit = NoiseTakedown = SensitiveEffect = 1f; SensitiveFloor = 0f; }
            HalfZ = S.ArenaHalfSize;
            HalfX = Corridor ? Math.Min(S.ArenaHalfSize, Realism.CorridorHalfWidth) : S.ArenaHalfSize;

            float h = S.ArenaHalfSize, hx = HalfX;
            float jx = R(-1f, 1f), jz = R(-1f, 1f);

            switch (scenario)
            {
                case Scenario.WristGrab:
                    DX = jx; DZ = jz; AX = DX; AZ = DZ + 0.8f;
                    SetGrip(GripType.Wrist, R(0.75f, 0.95f));
                    break;
                case Scenario.PinnedToWall:
                    DX = jx; DZ = -h + 0.3f; AX = DX; AZ = DZ + 0.6f;
                    SetGrip(GripType.FrontPin, R(0.8f, 1f));
                    break;
                case Scenario.BearHugBehind:
                    DX = jx; DZ = jz; AX = DX; AZ = DZ - 0.4f;
                    SetGrip(GripType.BearHug, R(0.8f, 1f));
                    break;
                case Scenario.ChokeFront:
                    DX = jx; DZ = jz; AX = DX; AZ = DZ + 0.6f;
                    SetGrip(GripType.Choke, R(0.75f, 0.95f));
                    break;
                case Scenario.GroundMount:
                    DX = jx; DZ = jz; AX = DX; AZ = DZ;
                    DefGrounded = true;
                    SetGrip(GripType.Mount, R(0.8f, 1f));
                    break;
                case Scenario.CorneredStrikes:
                default:
                    DX = -hx + 0.4f; DZ = -h + 0.4f;
                    AX = DX + 1.0f + R(0f, 0.3f); AZ = DZ + 1.0f + R(0f, 0.3f);
                    break;
            }
            if (Corridor)
            {
                ClampToArena(ref DX, ref DZ, DefGrounded ? LyingMargin : DefRadius);
                ClampToArena(ref AX, ref AZ, AttRadius);
            }
        }

        void SetGrip(GripType g, float strength)
        {
            if (Grip == GripType.None && g != GripType.None)
            {
                float vx = AX - DX, vz = AZ - DZ;
                float len = (float)Math.Sqrt(vx * vx + vz * vz);
                if (len > 1e-3f) { gripDirX = vx / len; gripDirZ = vz / len; }
                else { gripDirX = 0f; gripDirZ = 1f; }
            }
            Grip = g;
            GripStrength = g == GripType.None ? 0f : Clamp01(strength);
        }

        // ================================================================== Abfragen
        public float Distance => (float)Math.Sqrt((AX - DX) * (AX - DX) + (AZ - DZ) * (AZ - DZ));

        public Context CurrentContext()
        {
            if (DefGrounded) return Grip == GripType.Mount ? Context.GroundMount : Context.GroundFree;
            switch (Grip)
            {
                case GripType.Wrist: return Context.Wrist;
                case GripType.FrontPin: return Context.FrontPin;
                case GripType.BearHug: return Context.BearHug;
                case GripType.Choke: return Context.Choke;
                case GripType.Mount: return Context.GroundMount;
                default: return Context.StandingFree;
            }
        }

        public bool CanMove => !Done && Grip == GripType.None && !DefGrounded && DefBusy <= 0f && FreezeLeft <= 0f;

        public bool IsTechniqueAvailable(int index)
        {
            if (index == 0) return true;
            if (Done || DefBusy > 0f || FreezeLeft > 0f) return false;
            var t = TechniqueLibrary.All[index];
            if (!TechniqueLibrary.Allowed(t, Style, S.DirtyTricksForAll, S.ExtendedTechniques)) return false;
            var ctx = CurrentContext();
            if ((t.Contexts & ctx) == 0) return false;
            if (ctx == Context.StandingFree)
            {
                float d = Distance;
                bool needsRange = t.Damage > 0f || t.Balance > 0f || t.Push > 0f;
                if (needsRange && (d > t.MaxRange || d < t.MinRange)) return false;
            }
            if (DefStamina < t.StaminaCost * 0.5f) return false;
            return true;
        }

        /// <summary>Wie viel Platz hinter der kleineren Person (weg vom Angreifer) bis zur Wand ist.</summary>
        public float SpaceBehind()
        {
            float vx = DX - AX, vz = DZ - AZ;
            float len = (float)Math.Sqrt(vx * vx + vz * vz);
            if (len < 1e-4f) return HalfZ;
            vx /= len; vz /= len;
            float hx = HalfX, h = HalfZ, best = 2f * h;
            if (vx > 1e-4f) best = Math.Min(best, (hx - DX) / vx);
            if (vx < -1e-4f) best = Math.Min(best, (-hx - DX) / vx);
            if (vz > 1e-4f) best = Math.Min(best, (h - DZ) / vz);
            if (vz < -1e-4f) best = Math.Min(best, (-h - DZ) / vz);
            return Math.Max(0f, best);
        }

        // ================================================================== Entscheidung der kleineren Person
        public void ApplyDecision(MoveAction move, int technique, float dt)
        {
            if (Done) return;

            if (technique > 0 && IsTechniqueAvailable(technique))
            {
                var t = TechniqueLibrary.All[technique];
                DefTechnique = technique;
                DefBusy = DurationOf(technique);
                DefStamina = Clamp01(DefStamina - t.StaminaCost);
                TechniqueUses[technique]++;
                PendingHitRoll = R(); // Treffer wird schon jetzt ausgelost, damit die Darstellung ihn vorhersehen kann
                if (t.IsGuard) DefGuard = t.Duration + 0.3f;
            }

            pendingMove = CanMove ? move : MoveAction.Stay;
        }

        MoveAction pendingMove = MoveAction.Stay;

        /// <summary>Dauer einer Technik bis zur Wirkung (kalibriert: aus Motion Capture, sonst Modellannahme).</summary>
        public float DurationOf(int index)
        {
            var t = TechniqueLibrary.All[index];
            float d = S.Calibrated ? Calibration.Duration(t) : t.Duration;
            if (S.Freeze && S.Stress) d *= Realism.StressSlowdown(S.Experience);   // unter Stress langsamer (Realismus 2)
            return Math.Max(0.05f, d);
        }

        /// <summary>Basis-Trefferquote einer Technik in der aktuellen Lage (kalibriert: aus UFC-Daten).</summary>
        public float BaseAccuracy(Technique t) =>
            S.Calibrated ? Calibration.Accuracy(t, CurrentContext(), MassRatio) : t.Accuracy;

        /// <summary>Trefferquote inklusive Stärke des Stils (StyleSkills). Ohne StyleSkills = BaseAccuracy.</summary>
        /// Dazu (wenn eingeschaltet): Erfahrung und Stress (Abzug auf der Logit-Skala), Verletzungen, Anpassung des Angreifers.
        public float SkilledAccuracy(Technique t)
        {
            float p = S.StyleSkills ? StyleSkills.Accuracy(BaseAccuracy(t), Style, t, Realism.SkillScale(S.Experience)) : BaseAccuracy(t);
            float pen = Realism.AccuracyPenalty(t, S.Experience, S.Stress, NoiseStress);
            if (pen > 0f) p = Logistic(Logit(p) - pen);
            if (S.Injuries) p *= InjuryFactor(t);
            if (S.AttackerTypes) p *= Realism.Predictability(UsesOf(t));
            return p;
        }

        /// <summary>Faktor auf Gleichgewicht, Griff lösen und Unterhaken durch die Stärke des Stils (1 = keine).</summary>
        public float SkillEffect(Technique t) => S.StyleSkills ? StyleSkills.Effect(Style, t, Realism.SkillScale(S.Experience)) : 1f;

        /// <summary>
        /// Faktor auf den Schaden. Mit force_data bei Schlägen, Tritten und Knien aus Kraftmessungen trainiert vs. Anfänger
        /// (Realism.ForceSkillFactor), sonst wie SkillEffect.
        /// </summary>
        public float DamageSkill(Technique t)
        {
            if (S.StyleSkills && S.ForceData && Realism.IsStrikeClass(StyleSkills.ClassOf(t)))
                return Realism.ForceSkillFactor(StyleSkills.Level(Style, t) * Realism.SkillScale(S.Experience));
            return SkillEffect(t);
        }

        /// <summary>Grundschaden der Technik: gemessenes Kraftverhältnis (force_data) oder Modellwert.</summary>
        public float BaseDamage(Technique t) => S.ForceData ? Realism.ForceDamage(t) : t.Damage;

        /// <summary>Verletzte Arme schwächen Handtechniken, verletzte Beine Tritte und Würfe (1 = unverletzt).</summary>
        public float InjuryFactor(Technique t)
        {
            float arms = 0.5f * (DefPartDamage[(int)BodyPart.ArmL] + DefPartDamage[(int)BodyPart.ArmR]);
            float legs = 0.5f * (DefPartDamage[(int)BodyPart.LegL] + DefPartDamage[(int)BodyPart.LegR]);
            float injury;
            switch (StyleSkills.ClassOf(t))
            {
                case TechniqueClass.Kick: injury = legs; break;
                case TechniqueClass.Throw: case TechniqueClass.Ground: injury = 0.5f * (arms + legs); break;
                case TechniqueClass.None: injury = 0f; break;
                default: injury = arms; break;
            }
            return 1f - Realism.InjuryEffect * injury;
        }

        /// <summary>Ausführungsqualität für Techniken ohne Trefferwurf (Lösen, Unterhaken): Stress und Erfahrung.</summary>
        float Execution(Technique t)
        {
            float pen = Realism.AccuracyPenalty(t, S.Experience, S.Stress, NoiseStress);
            float q = pen > 0f ? Logistic(Logit(0.8f) - pen) / 0.8f : 1f;
            if (S.Injuries) q *= InjuryFactor(t);
            return q;
        }

        int UsesOf(Technique t)
        {
            int i = TechniqueLibrary.All.IndexOf(t);
            return i >= 0 ? TechniqueUses[i] : 0;
        }

        static float Logit(float p) { p = Math.Min(0.99f, Math.Max(0.01f, p)); return (float)Math.Log(p / (1f - p)); }
        static float Logistic(float x) => (float)(1.0 / (1.0 + Math.Exp(-x)));

        /// <summary>
        /// Für die Darstellung: trifft die laufende Technik voraussichtlich? (gleiche Rechnung wie bei der Auswertung,
        /// mit dem schon gezogenen Zufallswert). So kann der Angreifer bei einem Fehlschlag rechtzeitig ausweichen.
        /// </summary>
        public bool PredictDefenderHit()
        {
            if (DefTechnique <= 0) return false;
            var t = TechniqueLibrary.All[DefTechnique];
            if (!(t.Damage > 0f || t.Balance > 0f)) return true;
            float eff = 0.5f + 0.5f * DefStamina;
            bool stunned = AttStun > 0f || AttDown > 0f;
            float acc = SkilledAccuracy(t) * eff * (stunned ? 1.3f : 1f);
            return PendingHitRoll < Math.Min(0.95f, acc);
        }

        public bool IsAttackTechnique(int index)
        {
            if (index <= 0 || index >= TechniqueLibrary.Count) return false;
            var t = TechniqueLibrary.All[index];
            return t.Damage > 0f || t.Balance > 0f;
        }

        // ================================================================== Simulationsschritt
        public void Tick(float dt)
        {
            if (Done) return;
            Time += dt;
            if (FreezeLeft > 0f) FreezeLeft = Math.Max(0f, FreezeLeft - dt);

            // --- Kleinere Person: Bewegung
            if (CanMove && pendingMove != MoveAction.Stay) MoveDefender(pendingMove, dt);

            // --- Kleinere Person: laufende Technik abschliessen
            if (DefBusy > 0f)
            {
                DefBusy -= dt;
                if (DefBusy <= 0f)
                {
                    DefBusy = 0f;
                    LastDefTechnique = DefTechnique;
                    LastDefTechniqueTime = Time;
                    ResolveTechnique(DefTechnique);
                    DefTechnique = 0;
                }
            }
            if (DefGuard > 0f) DefGuard -= dt;
            DefStamina = Clamp01(DefStamina + 0.05f * dt);

            // --- Angreifer
            UpdateAttacker(dt);

            // --- Ende prüfen
            if (DefHealth <= 0f) { End(false, "kleinere Person kampfunfähig"); return; }
            if (Grip == GripType.None && !DefGrounded && Distance >= S.EscapeDistance)
            {
                End(true, "Flucht gelungen");
                return;
            }
            if (Time >= S.MaxEpisodeTime) End(false, "Zeit abgelaufen");
        }

        void End(bool success, string reason)
        {
            if (success) DecisiveTechnique = lastEffectiveTechnique;
            Done = true;
            Success = success;
            EndReason = reason;
            if (success) ev.Success = true; else ev.Failed = true;
        }

        void MoveDefender(MoveAction m, float dt)
        {
            float vx = DX - AX, vz = DZ - AZ;
            float len = (float)Math.Sqrt(vx * vx + vz * vz);
            if (len < 1e-4f) { vx = 0f; vz = 1f; } else { vx /= len; vz /= len; }

            float mx = 0f, mz = 0f;
            switch (m)
            {
                case MoveAction.AwayFromAttacker: mx = vx; mz = vz; break;
                case MoveAction.TowardAttacker: mx = -vx; mz = -vz; break;
                case MoveAction.StrafeLeft: mx = -vz; mz = vx; break;
                case MoveAction.StrafeRight: mx = vz; mz = -vx; break;
            }
            float speed = S.DefenderSpeed * (0.7f + 0.3f * DefStamina) * (0.6f + 0.4f * DefHealth);
            if (S.Injuries) speed *= 1f - Realism.InjurySpeed * 0.5f * (DefPartDamage[(int)BodyPart.LegL] + DefPartDamage[(int)BodyPart.LegR]);
            DX += mx * speed * dt;
            DZ += mz * speed * dt;
            ClampToArena(ref DX, ref DZ, DefRadius);
        }

        // ================================================================== Technik auflösen
        void ResolveTechnique(int index)
        {
            var t = TechniqueLibrary.All[index];
            var ctx = CurrentContext();
            LastDefWasAttack = false; LastDefHit = false;
            if ((t.Contexts & ctx) == 0) return; // Lage hat sich geändert → verpufft

            float eff = 0.5f + 0.5f * DefStamina;
            float scaling = Math.Max(t.MassScaling, S.MassScalingFloor);
            if (SensitiveFloor > 0f && Realism.IsSensitive(t)) scaling = Math.Max(scaling, SensitiveFloor);   // Streuung (Realismus 2)
            float power = (float)Math.Pow(1.0 / MassRatio, scaling);
            bool stunned = AttStun > 0f || AttDown > 0f;
            float skill = SkillEffect(t); // Stärke des Stils (1 = keine)
            float exec = (S.Stress || S.Injuries || S.Experience != Experience.Experte) ? Execution(t) : 1f;

            if (t.IsStandUp) { DefGrounded = false; return; }
            if (t.IsGuard) return;
            resolvingTechnique = index;

            bool isAttack = t.Damage > 0f || t.Balance > 0f;
            bool hit = true;
            if (isAttack)
            {
                float acc = SkilledAccuracy(t) * eff * (stunned ? 1.3f : 1f);
                hit = PendingHitRoll < Math.Min(0.95f, acc);
                LastDefWasAttack = true;
                LastDefHit = hit;
                if (hit)
                {
                    TechniqueHits[index]++;
                    float groundPenalty = DefGrounded ? 0.6f : 1f;

                    if (t.Damage > 0f)
                    {
                        float dmg = BaseDamage(t) * DamageSkill(t) * power * eff * groundPenalty * R(0.7f, 1.2f);
                        AttDamage = Clamp01(AttDamage + dmg);
                        var part = ToPart(t.Target);
                        AttPartDamage[(int)part] = Clamp01(AttPartDamage[(int)part] + dmg * 2.5f);
                        AddHit(false, part, dmg * 5f, AX - DX, AZ - DZ, false);
                        if (t.SelfDamage > 0f) { Hurt(t.SelfDamage); DefPartDamage[0] = Clamp01(DefPartDamage[0] + t.SelfDamage * 2f); }
                        float stun = t.StunFactor * dmg * 6f * ap.Stun; // betrunken: weniger schmerzempfindlich
                        if (SensitiveEffect < 1f && Realism.IsSensitive(t)) stun *= SensitiveEffect;   // Streuung (Realismus 2)
                        AttStun = Math.Max(AttStun, stun);
                        if (stun > 0.5f) lastEffectiveTechnique = index;
                        GripStrength = Clamp01(GripStrength - dmg * 1.5f);
                        if (Grip != GripType.None && stun > 1.2f && R() < 0.6f) ReleaseGrip();
                    }
                    if (t.Balance > 0f)
                    {
                        AttBalance -= t.Balance * skill * power * eff * R(0.7f, 1.2f) * ap.BalanceLoss;
                        if (AttBalance <= 0f) { KnockDownAttacker(); AddHit(false, BodyPart.Torso, 0.8f, AX - DX, AZ - DZ, true); }
                    }
                    if (!AttIncapacitated && AttDamage >= 0.9f)
                    {
                        AttIncapacitated = true;
                        ev.Incapacitated = true;
                        if (Grip != GripType.None) ReleaseGrip();
                        AttDown = Math.Max(AttDown, 8f);
                    }
                }
            }
            else
            {
                TechniqueHits[index]++;
            }

            // Griff lösen (bei Schlägen nur nach Treffer)
            if (hit && t.GripBreak > 0f && Grip != GripType.None)
            {
                float chance = t.GripBreak * skill
                               * (float)Math.Pow(1.0 / StrengthFor(t.Region), Math.Max(t.StrengthScaling, S.StrengthScalingFloor))
                               * (1.5f - GripStrength) * eff * (stunned ? 1.8f : 1f) * exec;
                if (ClothingGrip && (Grip == GripType.Wrist || Grip == GripType.FrontPin)) chance *= Realism.ClothingReleaseFactor;
                if (R() < Math.Min(0.95f, chance)) ReleaseGrip();
            }

            // Unterhaken: Position drehen, danach steht der Angreifer an der Wand
            if (t.TurnsOffWall && (Grip == GripType.FrontPin || Grip == GripType.Choke))
            {
                float chance = t.Accuracy * skill * (float)Math.Pow(1.0 / StrengthFor(BodyRegion.Whole), 0.5) * eff * (1.3f - 0.5f * GripStrength) * exec;
                if (R() < Math.Min(0.9f, chance)) TurnOffWall(index);
            }

            // Mount auflösen
            if (hit && t.RemovesMount && Grip == GripType.Mount && AttDown > 0f) ReleaseGrip();

            // Abstand schaffen
            if (t.Push > 0f && Grip == GripType.None)
                PushAttacker(t.Push * power * eff);
            resolvingTechnique = 0;
        }

        void ReleaseGrip()
        {
            if (Grip == GripType.None) return;
            bool wasMount = Grip == GripType.Mount;
            Grip = GripType.None;
            GripStrength = 0f;
            ev.GripsReleased++;
            if (resolvingTechnique > 0)
            {
                TechniqueReleases[resolvingTechnique]++;
                lastEffectiveTechnique = resolvingTechnique;
            }
            if (FirstReleaseTime < 0f) FirstReleaseTime = Time;
            AttStun = Math.Max(AttStun, S.ReleaseRecovery); // kurz aus dem Gleichgewicht
            // Angreifer kommt nicht direkt auf der kleineren Person zu stehen
            if (Distance < 0.6f || wasMount) PushAttacker(0.7f);
        }

        void TurnOffWall(int index)
        {
            float tx = DX, tz = DZ;
            DX = AX; DZ = AZ;
            AX = tx; AZ = tz;
            gripDirX = -gripDirX; gripDirZ = -gripDirZ;
            ClampToArena(ref DX, ref DZ, DefRadius);
            ClampToArena(ref AX, ref AZ, AttRadius);
            SetGrip(GripType.Wrist, GripStrength * 0.7f); // Kontrolle nur noch am Arm
            TechniqueWallTurns[index]++;
            lastEffectiveTechnique = index;
            ev.PositionImproved++;
        }

        void KnockDownAttacker()
        {
            AttDown = Math.Max(AttDown, 1.5f + AttDamage * 2f);
            ev.Knockdowns++;
            if (resolvingTechnique > 0)
            {
                TechniqueKnockdowns[resolvingTechnique]++;
                lastEffectiveTechnique = resolvingTechnique;
            }
            // liegender Angreifer braucht Platz
            ClampToArena(ref AX, ref AZ, LyingMargin * (float)Math.Pow(MassRatio, 0.25));
            if (Grip != GripType.None) ReleaseGrip();
        }

        void PushAttacker(float amount)
        {
            float vx = AX - DX, vz = AZ - DZ;
            float len = (float)Math.Sqrt(vx * vx + vz * vz);
            if (len < 1e-4f) { vx = R(-1f, 1f); vz = R(-1f, 1f); len = (float)Math.Sqrt(vx * vx + vz * vz) + 1e-4f; }
            AX += vx / len * amount;
            AZ += vz / len * amount;
            ClampToArena(ref AX, ref AZ, AttRadius);
        }

        // ================================================================== Angreifer (Skript)
        void UpdateAttacker(float dt)
        {
            AttBalance = Math.Min(1f, AttBalance + 0.25f * dt * ap.BalanceRecovery);

            if (AttDown > 0f)
            {
                AttDown -= dt;
                if (AttDown <= 0f) { AttDown = 0f; AttBalance = 0.7f; }
                return;
            }
            if (AttStun > 0f)
            {
                AttStun -= dt;
                GripStrength = Clamp01(GripStrength - 0.4f * dt);
                if (Grip != GripType.None && GripStrength <= 0f) ReleaseGrip();
                return;
            }

            float maxGrip = 1f - 0.6f * AttDamage;
            if (Grip != GripType.None) GripStrength = Math.Min(maxGrip, GripStrength + 0.05f * dt);

            // Würgen = kontinuierlicher Schaden
            if (Grip == GripType.Choke)
            {
                float c = S.ChokeDamagePerSecond * (float)Math.Sqrt(StrengthFor(BodyRegion.Upper)) * GripStrength * dt;
                Hurt(c);
                DefPartDamage[0] = Clamp01(DefPartDamage[0] + c * 1.5f); // Hals/Kopf
            }

            // Griff → Angreifer klebt an der kleineren Person
            if (Grip != GripType.None) FollowDefender(dt);
            else if (Distance > 0.8f)
            {
                float speed = S.AttackerSpeed * (1f - 0.5f * AttDamage) * ap.Speed;
                float vx = DX - AX, vz = DZ - AZ, len = Distance;
                AX += vx / len * speed * dt;
                AZ += vz / len * speed * dt;
                ClampToArena(ref AX, ref AZ, AttRadius);
            }

            attDecisionTimer -= dt;
            if (attDecisionTimer > 0f) return;
            attDecisionTimer = R(0.4f, 0.8f);
            AttackerDecide();
        }

        /// <summary>Takedown-Wahrscheinlichkeit pro Entscheidung im Clinch (kalibriert: Versuchsrate × UFC-Erfolgsquote).</summary>
        float TakedownChance => (S.Calibrated ? Calibration.TakedownChance(MassRatio) : S.TakedownChance) * NoiseTakedown;

        void AttackerDecide()
        {
            float r = R();
            float tdKeep = 1f - defense.Takedown; // Takedown-Abwehr des Stils (1 = keine)
            float td = TakedownChance * tdKeep * ap.Takedown;
            switch (Grip)
            {
                case GripType.Mount:
                    if (r < 0.6f) AttackerStrike(1.3f, 0.15f);
                    else GripStrength = Math.Min(1f, GripStrength + 0.1f);
                    break;
                case GripType.Choke:
                    GripStrength = Math.Min(1f, GripStrength + 0.08f);
                    if (r < (S.Calibrated ? td * (0.1f / 0.12f) : 0.1f * tdKeep * ap.Takedown)) Takedown();
                    break;
                case GripType.BearHug:
                    if (r < td * 1.3f) Takedown();
                    else GripStrength = Math.Min(1f, GripStrength + 0.08f);
                    break;
                case GripType.Wrist:
                    if (r < 0.25f) SetGrip(GripType.FrontPin, GripStrength);
                    else if (r < 0.65f) AttackerStrike(1f, 0f);
                    break;
                case GripType.FrontPin:
                    if (r < td) Takedown();
                    else if (r < 0.6f) AttackerStrike(1f, 0.05f);
                    break;
                default: // frei
                    if (Distance > S.GrabReach) break;
                    if (DefGrounded)
                    {
                        if (r < 0.4f) { SetGrip(GripType.Mount, 0.8f); ev.PositionWorsened++; }
                        else AttackerStrike(1.2f, 0.1f);
                        break;
                    }
                    if (r < 0.5f) TryGrab();
                    else AttackerStrike(1f, 0f);
                    break;
            }
        }

        void TryGrab()
        {
            float chance = (0.55f * AttBalance + (DefBusy > 0f ? 0.15f : 0f)) * (1f - defense.Grab) * ap.Grab;
            if (R() >= chance) return;

            bool nearWall = DistanceToWall(DX, DZ) < 0.8f;
            float r = R();
            GripType g;
            if (nearWall) g = r < 0.7f ? GripType.FrontPin : GripType.Choke;
            else if (r < 0.45f) g = GripType.Wrist;
            else if (r < 0.75f) g = GripType.FrontPin;
            else if (r < 0.9f) g = GripType.Choke;
            else g = GripType.BearHug;

            SetGrip(g, R(0.7f, 0.9f) * (1f - 0.6f * AttDamage));
            TimesGrabbed++;
            ev.PositionWorsened++;
        }

        void Takedown()
        {
            DefGrounded = true;
            Takedowns++;
            ClampToArena(ref DX, ref DZ, LyingMargin); // liegend braucht man Platz (Kopf nicht in der Wand)
            SetGrip(GripType.Mount, Math.Max(GripStrength, 0.7f));
            DefBusy = 0f; DefTechnique = 0;
            Hurt(0.05f);
            if (HardSurface) Hurt(Realism.HardGroundTakedownDamage);   // Sturz auf harten Boden (Realismus 2)
            AddHit(true, BodyPart.Torso, 0.7f, DX - AX, DZ - AZ, true);
            ev.PositionWorsened++;
        }

        void AttackerStrike(float damageMult, float hitBonus)
        {
            float exposure = DefBusy > 0f ? TechniqueLibrary.All[DefTechnique].Exposure : 0f;
            float guard = DefGuard > 0f ? 0.25f : 0f;
            LastAttackerStrikeTime = Time;
            LastAttackerStrikeHit = false;
            float baseChance = (S.Calibrated ? Calibration.AttackerHitChance(Grip, DefGrounded, MassRatio)
                                             : S.AttackerBaseHitChance + hitBonus) * NoiseAttackerHit;
            float evade = (DefGrounded || Grip == GripType.Mount) ? defense.Ground : defense.Strike; // Verteidigung des Stils
            float hitChance = baseChance + exposure - guard - evade + ap.HitBonus;
            if (R() >= hitChance) return;
            LastAttackerStrikeHit = true;
            float dmg = S.AttackerStrikeDamage * damageMult * (float)Math.Sqrt(StrengthFor(BodyRegion.Upper))
                        * (1f - 0.5f * AttDamage) * (DefGuard > 0f ? 0.4f : 1f) * R(0.7f, 1.3f);
            if (HardSurface && DefGrounded) dmg *= Realism.HardGroundStrikeFactor;   // Kopf schlägt auf harten Boden (Realismus 2)
            Hurt(dmg);
            // Deckung: Schlag landet auf den Armen statt am Kopf
            var part = DefGuard > 0f ? ToPart(HitZone.Arms)
                     : (DefGrounded ? (R() < 0.7f ? BodyPart.Head : BodyPart.Torso)
                     : (R() < 0.6f ? BodyPart.Head : (R() < 0.75f ? BodyPart.Torso : ToPart(HitZone.Legs))));
            DefPartDamage[(int)part] = Clamp01(DefPartDamage[(int)part] + dmg * 3f);
            AddHit(true, part, dmg * 6f, DX - AX, DZ - AZ, false);
        }

        void Hurt(float amount)
        {
            DefHealth -= amount;
            DamageTakenTotal += amount;
            ev.DamageTaken += amount;
        }

        /// <summary>
        /// Angreifer hält fest: er bleibt auf der Seite, von der er gegriffen hat, und drückt die
        /// kleinere Person bei Clinch/Würgen rückwärts gegen die Wand. Wände sind fest.
        /// </summary>
        void FollowDefender(float dt)
        {
            float off;
            switch (Grip)
            {
                case GripType.Wrist: off = 0.8f; break;
                case GripType.BearHug: off = 0.35f; break;
                case GripType.Mount: off = 0f; break;
                default: off = 0.25f + AttRadius; break; // FrontPin, Choke: Brust an Brust
            }

            // Zur Wand drücken (nur stehend, Clinch oder Würgen)
            if (!DefGrounded && (Grip == GripType.FrontPin || Grip == GripType.Choke))
            {
                float drive = S.WallDriveSpeed * (float)Math.Sqrt(StrengthFor(BodyRegion.Whole)) * GripStrength * dt;
                DX -= gripDirX * drive;
                DZ -= gripDirZ * drive;
            }

            float margin = DefGrounded ? LyingMargin : DefRadius;
            ClampToArena(ref DX, ref DZ, margin);
            AX = DX + gripDirX * off;
            AZ = DZ + gripDirZ * off;

            // Angreifer passt nicht mehr hin (Wand hinter ihm) → beide verschieben
            float ax = AX, az = AZ;
            ClampToArena(ref AX, ref AZ, AttRadius);
            if (Math.Abs(ax - AX) > 1e-4f || Math.Abs(az - AZ) > 1e-4f)
            {
                DX = AX - gripDirX * off;
                DZ = AZ - gripDirZ * off;
                ClampToArena(ref DX, ref DZ, margin);
            }

            if (!DefGrounded && SpaceBehind() < DefRadius + 0.15f) TimePinnedToWall += dt;
        }

        // ================================================================== Hilfen
        BodyPart ToPart(HitZone z)
        {
            switch (z)
            {
                case HitZone.Head: return BodyPart.Head;
                case HitZone.Groin: return BodyPart.Groin;
                case HitZone.Arms: return R() < 0.5f ? BodyPart.ArmL : BodyPart.ArmR;
                case HitZone.Legs: return R() < 0.5f ? BodyPart.LegL : BodyPart.LegR;
                default: return BodyPart.Torso;
            }
        }

        void AddHit(bool onDefender, BodyPart part, float strength, float dx, float dz, bool knockdown)
        {
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-4f) { dx = 0f; dz = 1f; len = 1f; }
            if (Hits.Count < 64)
                Hits.Add(new HitEvent { OnDefender = onDefender, Part = part, Strength = Math.Min(1.2f, strength),
                                        DirX = dx / len, DirZ = dz / len, Knockdown = knockdown });
        }

        float DistanceToWall(float x, float z)
        {
            float hx = HalfX, h = HalfZ;
            return Math.Min(Math.Min(hx - x, x + hx), Math.Min(h - z, z + h));
        }

        void ClampToArena(ref float x, ref float z, float margin)
        {
            float hx = Math.Max(0f, HalfX - margin), h = HalfZ - margin;
            x = Math.Max(-hx, Math.Min(hx, x));
            z = Math.Max(-h, Math.Min(h, z));
        }

        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
