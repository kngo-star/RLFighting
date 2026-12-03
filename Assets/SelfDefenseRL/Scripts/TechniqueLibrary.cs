using System;
using System.Collections.Generic;

namespace SelfDefenseRL
{
    /// <summary>In welcher Lage eine Technik ausführbar ist.</summary>
    [Flags]
    public enum Context
    {
        None = 0,
        StandingFree = 1 << 0,
        Wrist = 1 << 1,
        FrontPin = 1 << 2,
        BearHug = 1 << 3,
        Choke = 1 << 4,
        GroundMount = 1 << 5,
        GroundFree = 1 << 6,

        AllStandingHeld = Wrist | FrontPin | BearHug | Choke,
        AllStanding = StandingFree | AllStandingHeld,
        All = AllStanding | GroundMount | GroundFree
    }

    /// <summary>Getroffene Körperzone (für Schadensanzeige und Treffer-Reaktion).</summary>
    public enum HitZone { Head = 0, Body = 1, Legs = 2, Groin = 3, Arms = 4 }

    /// <summary>
    /// Welche Muskulatur eine Technik vor allem braucht. Wichtig für den kalibrierten Modus:
    /// Der Kraftunterschied ist im Oberkörper deutlich grösser als in den Beinen (Miller et al. 1993).
    /// </summary>
    public enum BodyRegion { Upper = 0, Lower = 1, Whole = 2 }

    /// <summary>Körperteil für Schadensanzeige (grün = unverletzt, rot = schwer verletzt).</summary>
    public enum BodyPart { Head = 0, Torso = 1, Groin = 2, ArmL = 3, ArmR = 4, LegL = 5, LegR = 6 }

    /// <summary>
    /// Abstrakte Technik. ALLE Zahlen sind Modellannahmen und sollten im Bericht
    /// begründet und per Sensitivitätsanalyse geprüft werden (siehe docs/MODELL.md).
    /// </summary>
    public class Technique
    {
        public string Name;
        public string Description;    // kurze Erklärung (Deutsch)
        public int Styles;            // Bitmaske über Style mit dem vollen Technik-Katalog (StyleTable + StyleTableExtended)
        public int StylesClassic;     // Bitmaske über Style nur mit dem ursprünglichen Katalog (StyleTable)
        public bool IsExtended;       // gehört zum erweiterten Katalog (Dezember 2026), nicht zum ursprünglichen
        public Context Contexts;      // wo die Technik möglich ist
        public float MaxRange = 1.2f; // nur relevant im Kontext StandingFree (Meter)
        public float MinRange = 0f;

        public float Duration = 0.4f; // Sekunden, in denen die Verteidigerin "busy" ist
        public float Accuracy = 1f;   // Trefferwahrscheinlichkeit (Basis)

        public float Damage;          // Schaden am Angreifer (0..1 Skala)
        public float MassScaling;     // 0 = unabhängig von Masse, 1 = proportional zu (1/massRatio)
        public float StunFactor;      // Benommenheit: Sekunden = StunFactor × Schaden × 6

        public float GripBreak;       // Basiswahrscheinlichkeit, den Griff zu lösen
        public float StrengthScaling; // 0 = Hebel/Technik, 1 = reine Kraft gegen Kraft

        public float Balance;         // Gleichgewichtsverlust beim Angreifer
        public float Push;            // erzeugter Abstand (Meter), falls frei
        public float Exposure;        // zusätzliches Risiko, getroffen zu werden
        public float StaminaCost = 0.05f;

        public bool IsGuard;          // Deckung: reduziert erlittenen Schaden
        public bool IsStandUp;        // Aufstehen aus Bodenlage
        public bool RemovesMount;     // kann die Mount-Position auflösen (Bridge & Roll)
        public bool TurnsOffWall;     // dreht die Position: danach steht der Angreifer an der Wand (Underhook)
        public HitZone Target = HitZone.Body; // wo die Technik trifft
        public BodyRegion Region = BodyRegion.Upper; // welche Muskulatur vor allem arbeitet (kalibrierter Modus)
        public bool IsDirty;          // "schmutziger" Strassen-Trick (beissen, Augen, Hoden, Kopfstoss)
        public float SelfDamage;      // Schaden an sich selbst (z. B. Kopfstoss)
    }

    public static class TechniqueLibrary
    {
        /// <summary>Techniken, die jeder Mensch ohne Training hat (gehören zu jedem Stil).</summary>
        public static readonly string[] Universal = { "None", "Guard", "PushOff", "StandUp" };

        /// <summary>Strassen-Tricks. Mit dirty_tricks = 1 bekommt sie JEDER Stil zusätzlich.</summary>
        public static readonly string[] DirtyTricks = { "Bite", "EyePoke", "GroinKick", "Headbutt" };

        /// <summary>
        /// Welcher Kampfstil welche Techniken trainiert. Das ist die zentrale Tabelle für den Stil-Vergleich:
        /// Jeder Stil bekommt die Universal-Techniken plus die hier genannten.
        /// </summary>
        public static readonly Dictionary<Style, string[]> StyleTable = new Dictionary<Style, string[]>
        {
            { Style.Untrained,  new[] { "HammerFist" } },
            { Style.Boxing,     new[] { "JabCross", "Frame" } },
            { Style.Kickboxing, new[] { "JabCross", "FrontKick", "RoundKickThigh", "KneeGroin", "KickKnee" } },
            { Style.MuayThai,   new[] { "JabCross", "Elbow", "KneeGroin", "RoundKickThigh", "FrontKick", "Frame", "Underhook" } },
            { Style.Karate,     new[] { "ReversePunch", "PalmStrike", "HammerFist", "Elbow", "FrontKick", "SideKick", "KickKnee" } },
            { Style.Taekwondo,  new[] { "ReversePunch", "FrontKick", "SideKick", "RoundKickThigh", "KickKnee" } },
            { Style.BJJ,        new[] { "Frame", "Underhook", "GripReleaseThumb", "ChokeDefense", "DropWeight", "HipThrow", "BridgeRoll", "HipEscape" } },
            { Style.JuJutsu,    new[] { "WristLock", "GripReleaseThumb", "ChokeDefense", "DropWeight", "HipThrow", "PalmStrike", "Elbow", "KneeGroin", "KickKnee", "BridgeRoll", "GroinKick", "EyePoke" } },
            { Style.Judo,       new[] { "HipThrow", "Underhook", "GripReleaseThumb", "ChokeDefense", "DropWeight", "Frame", "BridgeRoll" } },
            { Style.Wrestling,  new[] { "Underhook", "DropWeight", "Frame", "GripReleaseThumb", "HipThrow", "BridgeRoll", "HipEscape" } },
            { Style.Aikido,     new[] { "WristLock", "GripReleaseThumb", "HipThrow" } },
            { Style.KravMaga,   new[] { "PalmStrike", "JabCross", "HammerFist", "Elbow", "KneeGroin", "FaceStrike", "KickKnee", "FrontKick", "GripReleaseThumb", "ChokeDefense", "DropWeight", "EyePoke", "GroinKick", "Headbutt" } },
            { Style.WingTsun,   new[] { "PalmStrike", "JabCross", "Elbow", "FaceStrike", "KickKnee", "GripReleaseThumb", "EyePoke", "GroinKick" } },
            { Style.MMA,        new[] { "JabCross", "Elbow", "RoundKickThigh", "FrontKick", "KickKnee", "Frame", "Underhook", "DropWeight", "HipThrow", "BridgeRoll", "HipEscape", "GripReleaseThumb", "ChokeDefense" } },
            // Style.Mixed = alle Techniken (wird automatisch gesetzt)
        };

        /// <summary>
        /// Erweiterter Katalog: weitere Kerntechniken, die der jeweilige Stil im Training wirklich unterrichtet
        /// (Quellen und Begründung pro Technik in docs/MODELL.md, Abschnitt "Erweiterter Technik-Katalog").
        /// Gilt zusätzlich zu StyleTable, wenn Settings.ExtendedTechniques an ist (Standard).
        /// Mit extended_techniques = 0 rechnet die Simulation Zahl für Zahl wie vorher.
        /// </summary>
        public static readonly Dictionary<Style, string[]> StyleTableExtended = new Dictionary<Style, string[]>
        {
            // Untrainiert: bewusst unverändert (Vergleichsbasis). Ein Schwinger ohne Training ist im Modell nicht
            // von einem Boxer-Haken zu unterscheiden und würde die Basis unrealistisch stark machen.
            { Style.Boxing,     new[] { "Hook", "Uppercut", "BodyHook" } },
            { Style.Kickboxing, new[] { "Hook", "Uppercut", "BodyHook", "RoundKickHead" } },
            { Style.MuayThai,   new[] { "Hook", "Uppercut", "BodyHook", "ClinchKnee", "RoundKickHead", "ClinchSweep" } },
            { Style.Karate,     new[] { "KnifeHand", "RoundKickHead", "SpinningBackKick", "FootSweep" } },
            { Style.Taekwondo,  new[] { "RoundKickHead", "SpinningBackKick" } },
            { Style.BJJ,        new[] { "DoubleLeg", "ArmDrag", "KimuraBearHug", "FingerPeel", "UpKick", "ElbowKneeEscape" } },
            { Style.JuJutsu,    new[] { "KnifeHand", "ThroatStrike", "OsotoGari", "SeoiNage", "IkkyoArm", "ShihoNage", "FingerPeel", "UpKick" } },
            { Style.Judo,       new[] { "OsotoGari", "OuchiGari", "SeoiNage", "FootSweep", "ArmDrag", "ElbowKneeEscape" } },
            { Style.Wrestling,  new[] { "DoubleLeg", "ArmDrag", "StandingSwitch", "ElbowKneeEscape" } },
            { Style.Aikido,     new[] { "IkkyoArm", "IriminNage", "ShihoNage", "KnifeHand" } },
            { Style.KravMaga,   new[] { "Hook", "Uppercut", "ThroatStrike", "FingerPeel", "ChokeSpinOut", "UpKick" } },
            { Style.WingTsun,   new[] { "KnifeHand", "ThroatStrike", "ChiSaoTrap" } },
            { Style.MMA,        new[] { "Hook", "Uppercut", "BodyHook", "ClinchKnee", "DoubleLeg", "ArmDrag", "OsotoGari", "StandingSwitch", "KimuraBearHug", "UpKick", "ElbowKneeEscape" } },
        };

        /// <summary>Anzahl Techniken des ursprünglichen Katalogs (Indizes 0 .. ClassicCount-1 sind unverändert).</summary>
        public static int ClassicCount { get; private set; }

        // Muss NACH StyleTable stehen (statische Felder werden in Reihenfolge initialisiert)
        public static readonly List<Technique> All = Build();
        public static int Count => All.Count;

        static List<Technique> Build()
        {
            var t = new List<Technique>();

            // 0 – Nichts tun (immer erlaubt, damit die Maske nie leer ist)
            t.Add(new Technique { Name = "None", Description = "nichts tun", Contexts = Context.All, Duration = 0f, StaminaCost = 0f });

            // ---- Schläge ----
            t.Add(new Technique
            {
                Name = "PalmStrike", Target = HitZone.Head, Description = "Handballenstoss ins Gesicht",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke,
                Duration = 0.35f, Accuracy = 0.7f, Damage = 0.12f, MassScaling = 0.8f, StunFactor = 0.5f,
                Push = 0.2f, Exposure = 0.2f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "JabCross", Target = HitZone.Head, Description = "Gerade Schläge (Jab, Cross)",
                Contexts = Context.StandingFree | Context.FrontPin | Context.Choke,
                Duration = 0.25f, Accuracy = 0.7f, Damage = 0.10f, MassScaling = 0.9f, StunFactor = 0.4f,
                Exposure = 0.15f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "ReversePunch", Region = BodyRegion.Whole, Target = HitZone.Body, Description = "Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke,
                Duration = 0.3f, Accuracy = 0.7f, Damage = 0.12f, MassScaling = 0.85f, StunFactor = 0.45f,
                Exposure = 0.15f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "HammerFist", Target = HitZone.Head, Description = "Hammerfaust, auch von unten",
                Contexts = Context.AllStanding | Context.GroundMount,
                Duration = 0.3f, Accuracy = 0.7f, Damage = 0.08f, MassScaling = 0.7f, StunFactor = 0.3f,
                Exposure = 0.15f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "Elbow", Target = HitZone.Head, Description = "Ellbogenschlag (auch nach hinten)",
                Contexts = Context.Wrist | Context.FrontPin | Context.Choke | Context.BearHug,
                Duration = 0.3f, Accuracy = 0.75f, Damage = 0.15f, MassScaling = 0.7f, StunFactor = 0.6f,
                GripBreak = 0.05f, StrengthScaling = 0.5f, Exposure = 0.1f, StaminaCost = 0.05f
            });

            // ---- Ziele mit hoher Wirkung (wenig abhängig von der eigenen Masse) ----
            t.Add(new Technique
            {
                Name = "KneeGroin", Region = BodyRegion.Lower, Target = HitZone.Groin, Description = "Kniestoss in Leiste/Körper",
                Contexts = Context.Wrist | Context.FrontPin | Context.Choke,
                Duration = 0.4f, Accuracy = 0.55f, Damage = 0.30f, MassScaling = 0.15f, StunFactor = 1.5f,
                GripBreak = 0.10f, StrengthScaling = 0.3f, Exposure = 0.15f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "FaceStrike", Target = HitZone.Head, Description = "Schlag auf Nase/Gesicht",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke | Context.GroundMount,
                Duration = 0.3f, Accuracy = 0.45f, Damage = 0.25f, MassScaling = 0f, StunFactor = 1.2f,
                GripBreak = 0.15f, StrengthScaling = 0.2f, Exposure = 0.25f, StaminaCost = 0.04f
            });

            // ---- Tritte ----
            t.Add(new Technique
            {
                Name = "KickKnee", Region = BodyRegion.Lower, Target = HitZone.Legs, Description = "Tritt gegen Knie/Schienbein, Fussstampfer",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.BearHug | Context.Choke,
                MinRange = 0.4f, MaxRange = 1.4f,
                Duration = 0.4f, Accuracy = 0.6f, Damage = 0.15f, MassScaling = 0.4f, StunFactor = 0.6f,
                Balance = 0.2f, Exposure = 0.2f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "FrontKick", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Frontaltritt / Teep (stösst weg)",
                Contexts = Context.StandingFree | Context.Wrist, MinRange = 0.7f, MaxRange = 1.5f,
                Duration = 0.4f, Accuracy = 0.65f, Damage = 0.10f, MassScaling = 0.6f, StunFactor = 0.4f,
                Push = 0.9f, Exposure = 0.25f, StaminaCost = 0.06f
            });
            t.Add(new Technique
            {
                Name = "SideKick", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Seitwärtstritt (Yop Chagi / Yoko-Geri)",
                Contexts = Context.StandingFree, MinRange = 0.9f, MaxRange = 1.8f,
                Duration = 0.5f, Accuracy = 0.55f, Damage = 0.14f, MassScaling = 0.6f, StunFactor = 0.5f,
                Push = 1.1f, Balance = 0.2f, Exposure = 0.35f, StaminaCost = 0.08f
            });
            t.Add(new Technique
            {
                Name = "RoundKickThigh", Region = BodyRegion.Lower, Target = HitZone.Legs, Description = "Halbkreistritt auf den Oberschenkel (Low Kick)",
                Contexts = Context.StandingFree, MinRange = 0.9f, MaxRange = 1.8f,
                Duration = 0.5f, Accuracy = 0.6f, Damage = 0.15f, MassScaling = 0.7f, StunFactor = 0.4f,
                Balance = 0.15f, Exposure = 0.35f, StaminaCost = 0.07f
            });

            // ---- Befreiungen und Hebel ----
            t.Add(new Technique
            {
                Name = "GripReleaseThumb", Description = "Griff am Daumen lösen",
                Contexts = Context.Wrist,
                Duration = 0.4f, GripBreak = 0.55f, StrengthScaling = 0.3f, Exposure = 0.1f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "WristLock", Target = HitZone.Body, Description = "Handgelenkhebel mit Wurf (Kote-Gaeshi)",
                Contexts = Context.Wrist | Context.FrontPin | Context.Choke,
                Duration = 0.5f, Accuracy = 0.6f, GripBreak = 0.5f, StrengthScaling = 0.2f,
                Balance = 0.35f, MassScaling = 0.3f, Exposure = 0.15f, StaminaCost = 0.06f
            });
            t.Add(new Technique
            {
                Name = "ChokeDefense", Description = "Würgegriff aufreissen und wegdrehen",
                Contexts = Context.Choke,
                Duration = 0.45f, GripBreak = 0.45f, StrengthScaling = 0.5f, Exposure = 0.1f, StaminaCost = 0.06f
            });
            t.Add(new Technique
            {
                Name = "DropWeight", Region = BodyRegion.Lower, Description = "Gewicht senken, Hüfte raus",
                Contexts = Context.BearHug,
                Duration = 0.5f, GripBreak = 0.35f, StrengthScaling = 0.35f, Balance = 0.1f, StaminaCost = 0.06f
            });

            // ---- Clinch, Rahmen und Distanz ----
            t.Add(new Technique
            {
                Name = "Underhook", Region = BodyRegion.Whole, Description = "Unterhaken und von der Wand wegdrehen",
                Contexts = Context.FrontPin | Context.Choke,
                Duration = 0.6f, Accuracy = 0.55f, GripBreak = 0.15f, StrengthScaling = 0.5f,
                Exposure = 0.1f, StaminaCost = 0.08f, TurnsOffWall = true
            });
            t.Add(new Technique
            {
                Name = "Frame", Description = "Unterarm-Rahmen gegen Hals/Schulter",
                Contexts = Context.StandingFree | Context.FrontPin | Context.Choke | Context.GroundMount,
                Duration = 0.4f, GripBreak = 0.2f, StrengthScaling = 0.6f, Push = 0.6f, MassScaling = 0.5f,
                Exposure = 0.05f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "PushOff", Region = BodyRegion.Whole, Description = "Wegstossen (ohne Training)",
                Contexts = Context.StandingFree | Context.FrontPin | Context.Wrist,
                Duration = 0.4f, GripBreak = 0.25f, StrengthScaling = 0.8f, Push = 1.2f, MassScaling = 0.8f,
                Exposure = 0.15f, StaminaCost = 0.06f
            });

            // ---- Würfe ----
            t.Add(new Technique
            {
                Name = "HipThrow", Region = BodyRegion.Whole, Target = HitZone.Body, Description = "Hüftwurf (O-Goshi)",
                Contexts = Context.FrontPin | Context.Wrist | Context.StandingFree, MaxRange = 0.9f,
                Duration = 0.7f, Accuracy = 0.5f, Balance = 1.2f, MassScaling = 0.5f,
                Exposure = 0.4f, StaminaCost = 0.12f
            });

            // ---- Boden ----
            t.Add(new Technique
            {
                Name = "BridgeRoll", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Brücke und Rolle aus dem Mount (Upa)",
                Contexts = Context.GroundMount,
                Duration = 0.8f, Accuracy = 0.6f, Balance = 1.3f, MassScaling = 0.45f,
                Exposure = 0.2f, StaminaCost = 0.12f, RemovesMount = true
            });
            t.Add(new Technique
            {
                Name = "HipEscape", Region = BodyRegion.Lower, Description = "Hüftflucht (Shrimp)",
                Contexts = Context.GroundMount | Context.GroundFree,
                Duration = 0.7f, GripBreak = 0.35f, StrengthScaling = 0.4f, Push = 0.5f, MassScaling = 0.3f,
                StaminaCost = 0.1f
            });
            t.Add(new Technique
            {
                Name = "StandUp", Region = BodyRegion.Lower, Description = "Technisch aufstehen", Contexts = Context.GroundFree,
                Duration = 0.8f, Exposure = 0.3f, StaminaCost = 0.08f, IsStandUp = true
            });

            // ---- Strassen-Tricks ("dirty") ----
            t.Add(new Technique
            {
                Name = "Bite", Target = HitZone.Arms, IsDirty = true, Description = "Beissen in Arm/Hand, die festhält",
                Contexts = Context.Wrist | Context.BearHug | Context.Choke | Context.FrontPin | Context.GroundMount,
                Duration = 0.4f, Accuracy = 0.6f, Damage = 0.06f, MassScaling = 0f, StunFactor = 1.2f,
                GripBreak = 0.3f, StrengthScaling = 0.15f, Exposure = 0.1f, StaminaCost = 0.03f
            });
            t.Add(new Technique
            {
                Name = "EyePoke", Target = HitZone.Head, IsDirty = true, Description = "Finger in die Augen",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke | Context.GroundMount,
                Duration = 0.25f, Accuracy = 0.35f, Damage = 0.2f, MassScaling = 0f, StunFactor = 1.6f,
                GripBreak = 0.2f, StrengthScaling = 0.1f, Exposure = 0.2f, StaminaCost = 0.03f
            });
            t.Add(new Technique
            {
                Name = "GroinKick", Region = BodyRegion.Lower, Target = HitZone.Groin, IsDirty = true, Description = "Tritt in die Hoden",
                Contexts = Context.StandingFree | Context.Wrist | Context.Choke, MinRange = 0.5f, MaxRange = 1.3f,
                Duration = 0.35f, Accuracy = 0.5f, Damage = 0.3f, MassScaling = 0.1f, StunFactor = 1.6f,
                GripBreak = 0.15f, StrengthScaling = 0.3f, Exposure = 0.25f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "Headbutt", Region = BodyRegion.Whole, Target = HitZone.Head, IsDirty = true, Description = "Kopfstoss (nach vorne oder hinten)",
                Contexts = Context.FrontPin | Context.Choke | Context.BearHug,
                Duration = 0.3f, Accuracy = 0.6f, Damage = 0.15f, MassScaling = 0.5f, StunFactor = 0.9f,
                GripBreak = 0.1f, StrengthScaling = 0.5f, Exposure = 0.1f, StaminaCost = 0.04f, SelfDamage = 0.02f
            });

            // ---- Deckung ----
            t.Add(new Technique
            {
                Name = "Guard", Description = "Deckung, Kopf schützen", Contexts = Context.All,
                Duration = 0.5f, StaminaCost = 0.01f, IsGuard = true
            });

            ClassicCount = t.Count;
            AddExtended(t);
            for (int i = ClassicCount; i < t.Count; i++) t[i].IsExtended = true;

            AssignStyles(t);
            return t;
        }

        /// <summary>
        /// Erweiterter Katalog (hinten angehängt, damit die Indizes der ursprünglichen Techniken gleich bleiben).
        /// Gleiche Skala wie oben; alle Zahlen sind Modellannahmen (Begründung in docs/MODELL.md).
        /// </summary>
        static void AddExtended(List<Technique> t)
        {
            // ---- Schläge (Boxen, Kickboxen, Muay Thai, MMA, Krav Maga) ----
            t.Add(new Technique
            {
                Name = "Hook", Region = BodyRegion.Whole, Target = HitZone.Head, Description = "Haken zum Kopf",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke, MinRange = 0.3f, MaxRange = 1.0f,
                Duration = 0.3f, Accuracy = 0.55f, Damage = 0.14f, MassScaling = 0.85f, StunFactor = 0.6f,
                Exposure = 0.2f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "Uppercut", Target = HitZone.Head, Description = "Aufwärtshaken ans Kinn, auch auf kurze Distanz",
                Contexts = Context.StandingFree | Context.FrontPin | Context.Choke, MaxRange = 0.75f,
                Duration = 0.3f, Accuracy = 0.5f, Damage = 0.15f, MassScaling = 0.8f, StunFactor = 0.7f,
                Exposure = 0.2f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "BodyHook", Region = BodyRegion.Whole, Target = HitZone.Body, Description = "Leberhaken (lähmt kurz, auch bei grösseren Gegnern)",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke, MaxRange = 0.85f,
                Duration = 0.3f, Accuracy = 0.6f, Damage = 0.11f, MassScaling = 0.75f, StunFactor = 0.8f,
                Exposure = 0.2f, StaminaCost = 0.05f
            });

            // ---- Offene Hand und empfindliche Ziele (Karate, Ju-Jutsu, Aikido, Wing Tsun, Krav Maga) ----
            t.Add(new Technique
            {
                Name = "KnifeHand", Target = HitZone.Head, Description = "Handkantenschlag an Hals/Schläfe (Shuto-Uchi)",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke, MaxRange = 0.95f,
                Duration = 0.3f, Accuracy = 0.6f, Damage = 0.13f, MassScaling = 0.5f, StunFactor = 0.9f,
                Exposure = 0.2f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "ThroatStrike", Target = HitZone.Head, Description = "Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen)",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke, MaxRange = 0.9f,
                Duration = 0.25f, Accuracy = 0.4f, Damage = 0.2f, MassScaling = 0.1f, StunFactor = 1.4f,
                GripBreak = 0.1f, StrengthScaling = 0.2f, Exposure = 0.2f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "ChiSaoTrap", Description = "Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao)",
                Contexts = Context.Wrist | Context.FrontPin | Context.Choke,
                Duration = 0.35f, GripBreak = 0.4f, StrengthScaling = 0.25f, Exposure = 0.1f, StaminaCost = 0.04f
            });

            // ---- Knie und Tritte ----
            t.Add(new Technique
            {
                Name = "ClinchKnee", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Knie aus dem Thai-Clinch (Kopf runterziehen)",
                Contexts = Context.FrontPin | Context.Choke,
                Duration = 0.4f, Accuracy = 0.65f, Damage = 0.2f, MassScaling = 0.35f, StunFactor = 1.0f,
                GripBreak = 0.08f, StrengthScaling = 0.4f, Exposure = 0.15f, StaminaCost = 0.06f
            });
            t.Add(new Technique
            {
                Name = "RoundKickHead", Region = BodyRegion.Lower, Target = HitZone.Head, Description = "Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan)",
                Contexts = Context.StandingFree, MinRange = 0.9f, MaxRange = 1.9f,
                Duration = 0.55f, Accuracy = 0.4f, Damage = 0.26f, MassScaling = 0.55f, StunFactor = 1.1f,
                Exposure = 0.45f, StaminaCost = 0.09f
            });
            t.Add(new Technique
            {
                Name = "SpinningBackKick", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi)",
                Contexts = Context.StandingFree, MinRange = 0.9f, MaxRange = 1.8f,
                Duration = 0.6f, Accuracy = 0.4f, Damage = 0.2f, MassScaling = 0.5f, StunFactor = 0.8f,
                Push = 1.1f, Balance = 0.15f, Exposure = 0.45f, StaminaCost = 0.1f
            });
            t.Add(new Technique
            {
                Name = "UpKick", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Tritt aus der Rückenlage gegen den stehenden Gegner",
                Contexts = Context.GroundFree,
                Duration = 0.4f, Accuracy = 0.6f, Damage = 0.14f, MassScaling = 0.5f, StunFactor = 0.6f,
                Push = 0.8f, Exposure = 0.15f, StaminaCost = 0.06f
            });

            // ---- Würfe und Feger (Judo, Ju-Jutsu, Ringen, Muay Thai, Karate, MMA) ----
            t.Add(new Technique
            {
                Name = "OsotoGari", Region = BodyRegion.Whole, Target = HitZone.Body, Description = "Grosse Aussensichel (O-Soto-Gari)",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke, MaxRange = 0.8f,
                Duration = 0.6f, Accuracy = 0.5f, Balance = 1.1f, MassScaling = 0.5f, Exposure = 0.35f, StaminaCost = 0.11f
            });
            t.Add(new Technique
            {
                Name = "OuchiGari", Region = BodyRegion.Lower, Target = HitZone.Body, Description = "Grosse Innensichel (O-Uchi-Gari)",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke, MaxRange = 0.8f,
                Duration = 0.5f, Accuracy = 0.55f, Balance = 0.9f, MassScaling = 0.4f, Exposure = 0.25f, StaminaCost = 0.09f
            });
            t.Add(new Technique
            {
                Name = "SeoiNage", Region = BodyRegion.Whole, Target = HitZone.Body, Description = "Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners",
                Contexts = Context.Wrist | Context.FrontPin | Context.Choke,
                Duration = 0.75f, Accuracy = 0.45f, Balance = 1.35f, MassScaling = 0.35f, Exposure = 0.45f, StaminaCost = 0.13f
            });
            t.Add(new Technique
            {
                Name = "FootSweep", Region = BodyRegion.Lower, Target = HitZone.Legs, Description = "Fussfeger im richtigen Moment (De-Ashi-Barai)",
                Contexts = Context.StandingFree | Context.Wrist | Context.FrontPin, MaxRange = 0.9f,
                Duration = 0.35f, Accuracy = 0.45f, Balance = 0.8f, MassScaling = 0.3f, Exposure = 0.2f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "DoubleLeg", Region = BodyRegion.Lower, Target = HitZone.Legs, Description = "Beinangriff mit beiden Armen (Double-Leg-Takedown)",
                Contexts = Context.StandingFree | Context.FrontPin, MinRange = 0.5f, MaxRange = 1.6f,
                Duration = 0.6f, Accuracy = 0.5f, Balance = 1.2f, MassScaling = 0.6f, Exposure = 0.35f, StaminaCost = 0.12f
            });
            t.Add(new Technique
            {
                Name = "ClinchSweep", Region = BodyRegion.Lower, Target = HitZone.Legs, Description = "Feger aus dem Clinch (Muay-Thai-Dump)",
                Contexts = Context.FrontPin | Context.Choke,
                Duration = 0.5f, Accuracy = 0.5f, Balance = 0.95f, MassScaling = 0.4f, Exposure = 0.25f, StaminaCost = 0.08f
            });

            // ---- Hebel und Würfe aus dem Aikido / Ju-Jutsu ----
            t.Add(new Technique
            {
                Name = "IkkyoArm", Region = BodyRegion.Whole, Target = HitZone.Arms, Description = "Arm über den Ellbogen nach unten führen (Ikkyo)",
                Contexts = Context.Wrist | Context.FrontPin,
                Duration = 0.55f, Accuracy = 0.55f, GripBreak = 0.45f, StrengthScaling = 0.15f,
                Balance = 0.5f, MassScaling = 0.25f, Exposure = 0.15f, StaminaCost = 0.06f
            });
            t.Add(new Technique
            {
                Name = "IriminNage", Region = BodyRegion.Whole, Target = HitZone.Body, Description = "Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage)",
                Contexts = Context.StandingFree | Context.Wrist, MaxRange = 0.9f,
                Duration = 0.6f, Accuracy = 0.45f, Balance = 0.9f, MassScaling = 0.35f, Exposure = 0.3f, StaminaCost = 0.08f
            });
            t.Add(new Technique
            {
                Name = "ShihoNage", Region = BodyRegion.Whole, Target = HitZone.Arms, Description = "Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage)",
                Contexts = Context.Wrist,
                Duration = 0.6f, Accuracy = 0.5f, GripBreak = 0.4f, StrengthScaling = 0.2f,
                Balance = 0.9f, MassScaling = 0.35f, Exposure = 0.2f, StaminaCost = 0.08f
            });

            // ---- Befreiungen (Ringen, BJJ, Judo, Krav Maga, Ju-Jutsu) ----
            t.Add(new Technique
            {
                Name = "ArmDrag", Region = BodyRegion.Whole, Description = "Arm wegziehen und seitlich am Gegner vorbei (Arm Drag)",
                Contexts = Context.Wrist | Context.FrontPin,
                Duration = 0.4f, GripBreak = 0.4f, StrengthScaling = 0.35f, Exposure = 0.1f, StaminaCost = 0.05f
            });
            t.Add(new Technique
            {
                Name = "StandingSwitch", Region = BodyRegion.Lower, Description = "Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch)",
                Contexts = Context.BearHug,
                Duration = 0.6f, GripBreak = 0.4f, StrengthScaling = 0.35f, Exposure = 0.1f, StaminaCost = 0.08f
            });
            t.Add(new Technique
            {
                Name = "FingerPeel", Description = "Einzelne Finger aufhebeln, bis der Griff aufgeht",
                Contexts = Context.Wrist | Context.BearHug | Context.Choke,
                Duration = 0.45f, GripBreak = 0.4f, StrengthScaling = 0.15f, Exposure = 0.1f, StaminaCost = 0.04f
            });
            t.Add(new Technique
            {
                Name = "KimuraBearHug", Region = BodyRegion.Whole, Description = "Kimura-Griff an der Hand gegen die Umklammerung",
                Contexts = Context.BearHug,
                Duration = 0.6f, GripBreak = 0.45f, StrengthScaling = 0.3f, Exposure = 0.1f, StaminaCost = 0.07f
            });
            t.Add(new Technique
            {
                Name = "ChokeSpinOut", Region = BodyRegion.Whole, Description = "Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung)",
                Contexts = Context.Choke,
                Duration = 0.45f, GripBreak = 0.5f, StrengthScaling = 0.3f, Exposure = 0.1f, StaminaCost = 0.06f
            });

            // ---- Boden ----
            t.Add(new Technique
            {
                Name = "ElbowKneeEscape", Region = BodyRegion.Lower, Description = "Ellbogen-Knie-Flucht aus dem Mount in die Guard",
                Contexts = Context.GroundMount,
                Duration = 0.8f, GripBreak = 0.4f, StrengthScaling = 0.3f, Push = 0.4f, MassScaling = 0.3f, StaminaCost = 0.1f
            });
        }

        static void AssignStyles(List<Technique> list)
        {
            var byName = new Dictionary<string, Technique>();
            foreach (var tech in list) byName[tech.Name] = tech;

            for (int s = 0; s < EnumCounts.Styles; s++)
                foreach (var name in Universal) byName[name].StylesClassic |= 1 << s;

            foreach (var kv in StyleTable)
                foreach (var name in kv.Value)
                {
                    if (!byName.TryGetValue(name, out var tech))
                        throw new ArgumentException($"StyleTable: unbekannte Technik '{name}' bei {kv.Key}");
                    if (tech.IsExtended)
                        throw new ArgumentException($"StyleTable: '{name}' gehört zum erweiterten Katalog (StyleTableExtended)");
                    tech.StylesClassic |= 1 << (int)kv.Key;
                }

            // Mixed = alle Techniken des jeweiligen Katalogs
            foreach (var tech in list)
                if (!tech.IsExtended) tech.StylesClassic |= 1 << (int)Style.Mixed;

            foreach (var tech in list) tech.Styles = tech.StylesClassic;
            foreach (var kv in StyleTableExtended)
                foreach (var name in kv.Value)
                {
                    if (!byName.TryGetValue(name, out var tech))
                        throw new ArgumentException($"StyleTableExtended: unbekannte Technik '{name}' bei {kv.Key}");
                    tech.Styles |= 1 << (int)kv.Key;
                }
            foreach (var tech in list) tech.Styles |= 1 << (int)Style.Mixed;
        }

        /// <summary>Gehört die Technik zum Stil? extended = voller Katalog (Standard), sonst nur der ursprüngliche.</summary>
        public static bool StyleAllows(Technique t, Style s, bool extended = true) =>
            ((extended ? t.Styles : t.StylesClassic) & (1 << (int)s)) != 0;

        /// <summary>Wie StyleAllows, aber mit dirty_tricks: dann darf jeder Stil die Strassen-Tricks.</summary>
        public static bool Allowed(Technique t, Style s, bool dirtyForAll, bool extended = true) =>
            StyleAllows(t, s, extended) || (dirtyForAll && t.IsDirty);

        /// <summary>Alle Techniken eines Stils (ohne "None"), in Katalog-Reihenfolge.</summary>
        public static List<int> TechniquesOf(Style s, bool extended = true, bool dirtyForAll = false)
        {
            var list = new List<int>();
            for (int i = 1; i < All.Count; i++)
                if (Allowed(All[i], s, dirtyForAll, extended)) list.Add(i);
            return list;
        }

        public static int IndexOf(string name)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Name == name) return i;
            return -1;
        }
    }
}
