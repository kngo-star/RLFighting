using System;

namespace SelfDefenseRL
{
    /// <summary>
    /// Kalibrierter Modus: ersetzt frei angenommene Zahlen durch Werte aus echten Daten.
    /// Ohne Unity-Abhängigkeit (läuft auch im Test mit Mono). Alle Quellen: docs/KALIBRIERUNG.md.
    ///
    ///  * Kraft:          Ober- und Unterkörper getrennt (Miller et al. 1993), Grösse über Masse^0.67 (Jaric 2002)
    ///  * Trefferquoten:  UFC-Statistik nach Ziel und Lage (CalibrationData.Ufc.cs, erzeugt per Skript)
    ///  * Dauer:          Motion Capture CMU, Zeit vom Bewegungsbeginn bis zur Streckung (CalibrationData.Mocap.cs)
    ///
    /// Eingeschaltet über den Environment-Parameter "calibrated: 1" (Config) oder den Knopf im Dashboard.
    /// Im alten Modus (Standard) rechnet die Simulation genau wie vorher, damit ältere Modelle gültig bleiben.
    /// </summary>
    public static class Calibration
    {
        // ------------------------------------------------------------------ Kraft (Literatur)
        /// <summary>Frauen ≈ 52 % der Oberkörperkraft von Männern (Miller et al. 1993, Eur J Appl Physiol 66:254–262).</summary>
        public const float UpperStrengthSmallerToLarger = 0.52f;
        /// <summary>Frauen ≈ 66 % der Unterkörperkraft von Männern (Miller et al. 1993).</summary>
        public const float LowerStrengthSmallerToLarger = 0.66f;
        /// <summary>Kraft wächst mit Körpermasse^0.67 (allometrische Skalierung, Jaric 2002, Sports Med 32:615–631).</summary>
        public const float AllometricExponent = 0.67f;
        /// <summary>
        /// Gewichtsverhältnis Mann/Frau, zu dem die Werte von Miller gehören: Mikrozensus Deutschland 2025,
        /// Männer 86,5 kg, Frauen 69,7 kg (Destatis). Daraus wird der reine Körperbau-Anteil herausgerechnet.
        /// </summary>
        public const float ReferenceMassRatio = 86.5f / 69.7f;

        /// <summary>
        /// Kraftunterschied, der NICHT von der Masse kommt (weniger Muskeln pro kg, v. a. im Oberkörper).
        /// Oberkörper ≈ 1.66, Beine ≈ 1.31. Gegenprobe: pro kg Körpergewicht ergibt das 64 % (Oberkörper),
        /// passend zu den 60–70 %, die Bishop (1983) relativ zum Körpergewicht angibt.
        /// </summary>
        public static float CompositionFactor(BodyRegion r)
        {
            float size = (float)Math.Pow(ReferenceMassRatio, AllometricExponent);
            switch (r)
            {
                case BodyRegion.Upper: return 1f / UpperStrengthSmallerToLarger / size;
                case BodyRegion.Lower: return 1f / LowerStrengthSmallerToLarger / size;
                default: return (float)Math.Sqrt(CompositionFactor(BodyRegion.Upper) * CompositionFactor(BodyRegion.Lower));
            }
        }

        /// <summary>
        /// Kraftverhältnis grössere / kleinere Person für eine Körperregion.
        /// composition = 1: typischer Körperbau-Unterschied zwischen kleinerer und grösserer Person, 0: nur der Grössenunterschied zählt.
        /// </summary>
        public static float StrengthRatio(float massRatio, BodyRegion region, float composition)
        {
            float size = (float)Math.Pow(Math.Max(1f, massRatio), AllometricExponent);
            float c = (float)Math.Pow(CompositionFactor(region), Clamp01(composition));
            return Math.Max(1f, c * size);
        }

        // ------------------------------------------------------------------ Trefferquoten (UFC)
        /// <summary>Basis-Trefferquote der "normalen" Schläge in TechniqueLibrary. Abweichungen davon bleiben als Modellannahme erhalten.</summary>
        public const float ModelStandardStrikeAccuracy = 0.7f;
        /// <summary>Hüftwurf ist die Referenz für Würfe (Accuracy 0.5 in TechniqueLibrary).</summary>
        public const float ModelStandardThrowAccuracy = 0.5f;

        /// <summary>Lage aus Sicht der UFC-Statistik: Distanz, Clinch (festgehalten) oder Boden.</summary>
        public static float PositionAccuracy(Context ctx)
        {
            if ((ctx & (Context.GroundMount | Context.GroundFree)) != 0) return CalibrationData.StrikeAccGround;
            if (ctx == Context.StandingFree) return CalibrationData.StrikeAccDistance;
            return CalibrationData.StrikeAccClinch;
        }

        static float TargetAccuracy(HitZone z)
        {
            switch (z)
            {
                case HitZone.Head: return CalibrationData.StrikeAccHead;
                case HitZone.Legs: return CalibrationData.StrikeAccLegs;
                default: return CalibrationData.StrikeAccBody; // Körper; Leiste ohne eigene Daten → wie Körper
            }
        }

        /// <summary>true, wenn die Trefferquote dieser Technik aus Daten kommt (sonst bleibt die Modellannahme).</summary>
        public static bool AccuracyFromData(Technique t)
        {
            if (t.Damage > 0f && t.Target != HitZone.Arms) return true;              // Schläge, Tritte, Knie, Ellbogen
            if (t.Balance >= 0.3f && t.Damage <= 0f && !t.RemovesMount) return true;  // Würfe und Hebel mit Wurf (nicht: Gewicht senken)
            return false;
        }

        /// <summary>
        /// Trefferquote im kalibrierten Modus. Rechnung auf der Logit-Skala:
        ///   Schläge: logit(UFC Ziel) + [logit(UFC Lage) − logit(UFC alle)] + [logit(Modell) − logit(0.7)]
        ///   Würfe:   logit(UFC Takedown) + [logit(Modell) − logit(0.5)]
        /// Das Niveau kommt also aus den Daten, die Unterschiede zwischen ähnlichen Techniken (z. B. Augen
        /// sind schwerer zu treffen als der Kopf allgemein) bleiben Modellannahme.
        /// Reichweite: in den UFC-Daten kein praktisch relevanter Einfluss (siehe ReachLogitPerPercent).
        /// </summary>
        public static float Accuracy(Technique t, Context ctx, float massRatio)
        {
            if (!AccuracyFromData(t)) return t.Accuracy;
            float model = Logit(t.Accuracy);
            float x;
            if (t.Damage > 0f)
            {
                x = Logit(TargetAccuracy(t.Target)) + Logit(PositionAccuracy(ctx)) - Logit(CalibrationData.StrikeAccAll)
                    + model - Logit(ModelStandardStrikeAccuracy);
                if (ctx == Context.StandingFree)
                    x += CalibrationData.ReachLogitPerPercent * ReachAdvantagePercent(massRatio, defender: true);
            }
            else
            {
                x = Logit(CalibrationData.TakedownAcc) + model - Logit(ModelStandardThrowAccuracy)
                    + CalibrationData.HeightLogitPerPercentTakedown * ReachAdvantagePercent(massRatio, defender: true);
            }
            return Sigmoid(x);
        }

        /// <summary>Trefferchance der grösseren Person: UFC-Quote der Lage (Distanz, Clinch, Boden).</summary>
        public static float AttackerHitChance(GripType grip, bool defenderGrounded, float massRatio)
        {
            if (grip == GripType.Mount || defenderGrounded) return CalibrationData.StrikeAccGround;
            if (grip != GripType.None) return CalibrationData.StrikeAccClinch;
            float x = Logit(CalibrationData.StrikeAccDistance)
                      + CalibrationData.ReachLogitPerPercent * ReachAdvantagePercent(massRatio, defender: false);
            return Sigmoid(x);
        }

        /// <summary>Annahme: so oft versucht die grössere Person im Clinch einen Takedown (pro Entscheidung).</summary>
        public const float TakedownAttemptRate = 0.3f;
        /// <summary>Wahrscheinlichkeit pro Entscheidung im Clinch: Versuchsrate (Annahme) × Erfolgsquote (UFC).</summary>
        public static float TakedownChance(float massRatio)
        {
            float x = Logit(CalibrationData.TakedownAcc)
                      + CalibrationData.HeightLogitPerPercentTakedown * ReachAdvantagePercent(massRatio, defender: false);
            return TakedownAttemptRate * Sigmoid(x);
        }

        /// <summary>
        /// Reichweiten- bzw. Grössenvorteil in Prozent (100·ln). Körpergrösse ~ Masse^0.35
        /// (Mikrozensus 2025: 1.79/1.66 m bei 86.5/69.7 kg), Reichweite ≈ Körpergrösse.
        /// </summary>
        public static float ReachAdvantagePercent(float massRatio, bool defender)
        {
            float b = (float)(Math.Log(1.79 / 1.66) / Math.Log(86.5 / 69.7));
            float pct = 100f * b * (float)Math.Log(Math.Max(1f, massRatio));
            return defender ? -pct : pct;
        }

        // ------------------------------------------------------------------ Dauer (Motion Capture)
        /// <summary>Messwerte mit weniger Bewegungen werden nicht verwendet (zu unsicher).</summary>
        public static readonly int MinMocapSamples = 10;

        /// <summary>
        /// Zeit vom Bewegungsbeginn bis zum Treffer. In der Simulation wirkt die Technik am Ende dieser Zeit.
        /// Ohne genügend Messungen bleibt die Modellannahme aus TechniqueLibrary.
        /// </summary>
        public static float Duration(Technique t)
        {
            switch (t.Name)
            {
                case "JabCross":
                case "PalmStrike":
                case "ReversePunch":
                case "FaceStrike":
                case "EyePoke":
                // erweiterter Katalog: gleiche Bewegungsklasse (Hand zum Ziel)
                case "Hook":
                case "Uppercut":
                case "BodyHook":
                case "KnifeHand":
                case "ThroatStrike":
                case "SlipCounter":
                    return CalibrationData.PunchSamples >= MinMocapSamples ? CalibrationData.PunchToImpact : t.Duration;
                case "FrontKick":
                case "KickKnee":
                case "GroinKick":
                    return CalibrationData.FrontKickSamples >= MinMocapSamples ? CalibrationData.FrontKickToImpact : t.Duration;
                case "RoundKickThigh":
                case "RoundKickHead":
                    return CalibrationData.RoundKickSamples >= MinMocapSamples ? CalibrationData.RoundKickToImpact : t.Duration;
                case "SideKick":
                    return CalibrationData.SideKickSamples >= MinMocapSamples ? CalibrationData.SideKickToImpact : t.Duration;
                default:
                    return t.Duration;
            }
        }

        public static bool DurationFromData(Technique t) => Math.Abs(Duration(t) - t.Duration) > 1e-4f;

        /// <summary>Rückweg in die Stellung nach dem Treffer (nur Darstellung).</summary>
        public static float Recoil(Technique t)
        {
            bool kick = t.Region == BodyRegion.Lower && t.Damage > 0f;
            return kick ? CalibrationData.KickRecoil : CalibrationData.PunchRecoil;
        }

        // ------------------------------------------------------------------ Hilfen
        static float Logit(float p)
        {
            p = Math.Min(0.99f, Math.Max(0.01f, p));
            return (float)Math.Log(p / (1f - p));
        }

        static float Sigmoid(float x) => Math.Min(0.95f, Math.Max(0.02f, 1f / (1f + (float)Math.Exp(-x))));
        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
