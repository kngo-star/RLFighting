using System.Collections.Generic;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>Ausgangslage einer Animation: stehend (Kampfstellung des Stils), am Boden liegend oder kniend.</summary>
    public enum ClipBase { Stance, Lying, Kneel }

    /// <summary>
    /// Ein Schlüsselbild. A = Winkel pro Gelenk (null = Wert aus der Ausgangslage übernehmen),
    /// Reihenfolge: spine, head, shoulderL, elbowL, shoulderR, elbowR, hipL, kneeL, hipR, kneeR, pelvis.
    /// Drop = Becken tiefer (m), Lunge = Becken nach vorne (m).
    /// </summary>
    public struct ClipKey
    {
        public float T;
        public Vector3?[] A;
        public float Drop, Lunge;
    }

    /// <summary>
    /// Animation einer Technik. Zeitachse 0..2:
    ///   0 → 1  Ausholen bis Treffer (läuft während die Technik ausgeführt wird)
    ///   1      Treffer / volle Streckung (in dem Moment wertet die Simulation die Technik aus)
    ///   1 → 2  Zurückziehen in die Kampfstellung
    /// </summary>
    public class TechClip
    {
        public string Name;
        public ClipBase Base;
        public ClipKey[] Keys;
    }

    /// <summary>
    /// Alle Technik-Animationen, Kampfstellungen pro Stil und deutsche Anzeigenamen.
    /// Winkel-Konvention (Grad, lokal): Schulter x = -90 → Arm zeigt nach vorne, x &gt; 0 → nach hinten.
    /// Ellbogen x &lt; 0 beugt nach vorne. Hüfte x &lt; 0 → Bein nach vorne/oben, Knie x &gt; 0 beugt.
    /// Rumpf x &gt; 0 → nach vorne geneigt, Rumpf y &lt; 0 → rechte Schulter dreht nach vorne (Schlag rechts).
    /// Linke Seite = Führhand/Führbein (Rechtsausleger-Grundstellung "orthodox").
    /// </summary>
    public static class TechniqueAnimations
    {
        static Vector3 V(float x, float y = 0f, float z = 0f) => new Vector3(x, y, z);

        static ClipKey K(float t, Vector3? sp = null, Vector3? hd = null, Vector3? shL = null, Vector3? elL = null,
                         Vector3? shR = null, Vector3? elR = null, Vector3? hipL = null, Vector3? knL = null,
                         Vector3? hipR = null, Vector3? knR = null, Vector3? pel = null, float drop = 0f, float lunge = 0f)
            => new ClipKey { T = t, A = new[] { sp, hd, shL, elL, shR, elR, hipL, knL, hipR, knR, pel }, Drop = drop, Lunge = lunge };

        /// <summary>Gleiches Schlüsselbild zu einer anderen Zeit (Treffer kurz halten).</summary>
        static ClipKey H(ClipKey k, float t) => new ClipKey { T = t, A = k.A, Drop = k.Drop, Lunge = k.Lunge };

        static TechClip C(string name, params ClipKey[] keys) => new TechClip { Name = name, Base = ClipBase.Stance, Keys = keys };

        /// <summary>
        /// Rennen (nur Darstellung, z. B. die Flucht am Ende einer Episode). Ein ganzer Doppelschritt auf der Zeitachse 0..2:
        /// 0 = linkes Bein vorne, 1 = rechtes Bein vorne, 2 = wie 0. Zum Wiederholen t = Phase mod 2 abspielen.
        /// </summary>
        public static readonly TechClip RunCycle = C("Run",
            K(0f, sp: V(18f), hd: V(-10f), shL: V(35f), elL: V(-95f), shR: V(-55f), elR: V(-80f),
              hipL: V(-45f), knL: V(25f), hipR: V(25f), knR: V(80f), drop: 0.04f, lunge: 0.05f),
            K(0.5f, sp: V(18f), hd: V(-10f), shL: V(-10f), elL: V(-90f), shR: V(-10f), elR: V(-90f),
              hipL: V(-5f), knL: V(70f), hipR: V(-5f), knR: V(30f), drop: -0.03f, lunge: 0.05f),
            K(1f, sp: V(18f), hd: V(-10f), shL: V(-55f), elL: V(-80f), shR: V(35f), elR: V(-95f),
              hipL: V(25f), knL: V(80f), hipR: V(-45f), knR: V(25f), drop: 0.04f, lunge: 0.05f),
            K(1.5f, sp: V(18f), hd: V(-10f), shL: V(-10f), elL: V(-90f), shR: V(-10f), elR: V(-90f),
              hipL: V(-5f), knL: V(30f), hipR: V(-5f), knR: V(70f), drop: -0.03f, lunge: 0.05f),
            K(2f, sp: V(18f), hd: V(-10f), shL: V(35f), elL: V(-95f), shR: V(-55f), elR: V(-80f),
              hipL: V(-45f), knL: V(25f), hipR: V(25f), knR: V(80f), drop: 0.04f, lunge: 0.05f));
        static TechClip Ground(string name, params ClipKey[] keys) => new TechClip { Name = name, Base = ClipBase.Lying, Keys = keys };
        static TechClip Kneeling(string name, params ClipKey[] keys) => new TechClip { Name = name, Base = ClipBase.Kneel, Keys = keys };

        static readonly ClipKey Start = K(0f), End = K(2f);

        // ================================================================== Kampfstellungen
        public struct Stance { public Vector3[] A; public float Drop, Bounce; }

        static Stance St(float drop, float bounce, params Vector3[] a) => new Stance { A = a, Drop = drop, Bounce = bounce };

        static readonly Dictionary<Style, Stance> Stances = new Dictionary<Style, Stance>
        {
            // Untrainiert: Hände unsicher vor der Brust, aufrecht, angespannt
            { Style.Untrained,  St(0.00f, 0f,   V(12), V(10), V(-70, 0, 15), V(-100), V(-70, 0, -15), V(-100), V(-5), V(10), V(5), V(10), V(0)) },
            // Boxen: seitlich, Kinn unten, Hände hoch, Schlaghand am Kinn
            { Style.Boxing,     St(0.06f, 0.6f, V(14, 15), V(14), V(-120, 0, 12), V(-105), V(-125, 0, -15), V(-125), V(-20), V(25), V(15), V(20), V(0)) },
            // Kickboxen: wie Boxen, etwas aufrechter, federnd
            { Style.Kickboxing, St(0.04f, 0.8f, V(9, 10), V(10), V(-122, 0, 12), V(-105), V(-125, 0, -14), V(-120), V(-18), V(20), V(12), V(15), V(0)) },
            // Muay Thai: frontal, aufrecht, Hände hoch und weit vorne, Führbein leicht
            { Style.MuayThai,   St(0.00f, 0.7f, V(2), V(6), V(-132, 0, 15), V(-98), V(-132, 0, -15), V(-98), V(-12), V(8), V(5), V(8), V(0)) },
            // Karate (Kamae): tiefe Vorwärtsstellung, Führhand vorne, Faust der hinteren Hand an der Hüfte (Hikite)
            { Style.Karate,     St(0.10f, 0f,   V(5, 20), V(0), V(-80, 0, 5), V(-40), V(20), V(-110), V(-30), V(35), V(25), V(5), V(0)) },
            // Taekwondo: seitlich, Hände tief, federnd auf den Ballen
            { Style.Taekwondo,  St(0.02f, 1.2f, V(0, 40), V(0, -25), V(-60, 0, 10), V(-80), V(-50, 0, -10), V(-100), V(-15), V(15), V(15), V(15), V(0)) },
            // BJJ: gebückt, Hände offen vorne zum Greifen
            { Style.BJJ,        St(0.15f, 0f,   V(22), V(-10), V(-75, 0, 8), V(-60), V(-75, 0, -8), V(-60), V(-35), V(45), V(0), V(35), V(0)) },
            // Ju-Jutsu: halb aufrecht, offene Hände, schlag- und griffbereit
            { Style.JuJutsu,    St(0.07f, 0f,   V(10, 15), V(5), V(-90, 0, 10), V(-50), V(-80, 0, -10), V(-80), V(-25), V(25), V(15), V(15), V(0)) },
            // Judo: aufrecht, Hände vorne zum Revers-Griff
            { Style.Judo,       St(0.05f, 0f,   V(10), V(0), V(-60, 0, 5), V(-70), V(-60, 0, -5), V(-70), V(-15), V(20), V(10), V(15), V(0)) },
            // Ringen: tief, Kopf hoch, Hände vorne
            { Style.Wrestling,  St(0.25f, 0f,   V(35), V(-20), V(-70, 0, 10), V(-50), V(-70, 0, -10), V(-50), V(-55), V(75), V(-10), V(55), V(0)) },
            // Aikido (Hanmi): aufrecht, Führhand offen auf Mittellinie
            { Style.Aikido,     St(0.04f, 0f,   V(3, 25), V(0), V(-85), V(-25), V(-60, 0, -5), V(-40), V(-25), V(25), V(20), V(10), V(0)) },
            // Krav Maga: "Zaun"-Stellung, offene Hände vor dem Körper
            { Style.KravMaga,   St(0.05f, 0.3f, V(10, 10), V(5), V(-95, 0, 10), V(-60), V(-95, 0, -10), V(-70), V(-20), V(20), V(15), V(15), V(0)) },
            // Wing Tsun: frontal, Führhand auf Mittellinie (Man Sau), hintere Hand schützt (Wu Sau), Knie nach innen
            { Style.WingTsun,   St(0.10f, 0f,   V(0), V(0), V(-85, 0, 8), V(-45), V(-75, 0, -12), V(-95), V(-10), V(30), V(-10), V(30), V(0)) },
            // MMA: tiefer als Boxen, Hände mittelhoch, bereit für Takedowns
            { Style.MMA,        St(0.10f, 0.5f, V(15, 10), V(8), V(-110, 0, 12), V(-90), V(-115, 0, -12), V(-115), V(-25), V(30), V(15), V(25), V(0)) },
        };

        /// <summary>Angreifer: grobe Schläger-Haltung, frontal, Hände halbhoch.</summary>
        public static readonly Stance AttackerStance = St(0.03f, 0f,
            V(10), V(5), V(-100, 0, 12), V(-100), V(-95, 0, -12), V(-110), V(-15), V(15), V(10), V(10), V(0));

        public static Stance GetStance(Style style) => Stances.TryGetValue(style, out var s) ? s : Stances[Style.MMA];

        // ================================================================== Techniken der kleineren Person
        static readonly Dictionary<string, TechClip> Clips = new Dictionary<string, TechClip>();

        static void Add(TechClip c, params Style[] styles)
        {
            if (styles.Length == 0) Clips[c.Name] = c;
            else foreach (var s in styles) Clips[c.Name + "@" + s] = c;
        }

        static TechniqueAnimations()
        {
            // ---------- Schläge
            // Becken/Rumpf-Drehung nach Motion Capture (CMU, gerade Schläge, docs/KALIBRIERUNG.md): Schulterachse
            // dreht ~52–61°, davon das Becken ~31–39°. Vorher drehte fast nur der Rumpf (Becken 12°).
            var jab = K(0.35f, sp: V(6, 18), shL: V(-93, 0, 5), elL: V(-2), lunge: 0.08f);
            var cross = K(1f, sp: V(6, -20), shL: V(-120, 0, 12), elL: V(-110), shR: V(-93, 0, -5), elR: V(-2), pel: V(0, -24), hipR: V(15), knR: V(5), lunge: 0.14f);
            Add(C("JabCross", Start, jab, K(0.55f, shL: V(-118, 0, 12), elL: V(-100), lunge: 0.04f), cross, H(cross, 1.35f), End));

            var gyakuChamber = K(0.5f, sp: V(5, 15), shL: V(-85), elL: V(-20), shR: V(25), elR: V(-115));
            var gyaku = K(1f, sp: V(5, -20), shL: V(20, 0, 5), elL: V(-115), shR: V(-88, 0, -5), elR: V(-2), pel: V(0, -30),
                          hipL: V(-40), knL: V(45), hipR: V(30), knR: V(0), drop: 0.1f, lunge: 0.25f);
            Add(C("ReversePunch", Start, gyakuChamber, gyaku, H(gyaku, 1.4f), End));

            var palmChamber = K(0.45f, sp: V(5, 12), shR: V(-60), elR: V(-120));
            var palm = K(1f, sp: V(8, -19), shR: V(-100, 0, -5), elR: V(-5), pel: V(0, -18), hipL: V(-28), knL: V(25), lunge: 0.15f);
            Add(C("PalmStrike", Start, palmChamber, palm, H(palm, 1.35f), End));

            var hammerUp = K(0.5f, sp: V(-8, -10), shR: V(-175, 0, -10), elR: V(-70));
            var hammer = K(1f, sp: V(22, -20), hd: V(15), shR: V(-60, 0, -10), elR: V(-25), drop: 0.06f, lunge: 0.05f);
            Add(C("HammerFist", Start, hammerUp, hammer, H(hammer, 1.35f), End));

            var elbowChamber = K(0.45f, sp: V(5, 20), shR: V(-70), elR: V(-120));
            var elbow = K(1f, sp: V(8, -45), shR: V(-88, 0, 32), elR: V(-150), pel: V(0, -15), lunge: 0.1f);
            Add(C("Elbow", Start, elbowChamber, elbow, H(elbow, 1.35f), End));
            // Muay Thai: Ellbogen schräg von oben nach unten (Sok Tad)
            var sokUp = K(0.5f, sp: V(-5, 15), shR: V(-160, 0, 20), elR: V(-150), drop: -0.03f);
            var sok = K(1f, sp: V(25, -40), shR: V(-70, 0, 30), elR: V(-150), drop: 0.1f, lunge: 0.12f);
            Add(C("Elbow", Start, sokUp, sok, H(sok, 1.35f), End), Style.MuayThai);

            // Kettenfauststösse / Schlagserie ins Gesicht
            var cL = K(0.2f, sp: V(5, 8), shL: V(-90, 0, 3), elL: V(-2), shR: V(-75, 0, -10), elR: V(-95), lunge: 0.05f);
            var cR = K(0.4f, sp: V(5, -8), shR: V(-90, 0, -3), elR: V(-2), shL: V(-75, 0, 10), elL: V(-95), lunge: 0.1f);
            var cL2 = K(0.6f, sp: V(5, 8), shL: V(-90, 0, 3), elL: V(-2), shR: V(-75, 0, -10), elR: V(-95), lunge: 0.15f);
            var cR2 = K(0.8f, sp: V(5, -8), shR: V(-90, 0, -3), elR: V(-2), shL: V(-75, 0, 10), elL: V(-95), lunge: 0.2f);
            var cL3 = K(1f, sp: V(5, 8), shL: V(-90, 0, 3), elL: V(-2), shR: V(-75, 0, -10), elR: V(-95), lunge: 0.25f);
            Add(C("FaceStrike", Start, cL, cR, cL2, cR2, cL3, H(cL3, 1.3f), End));

            var pokeChamber = K(0.4f, shR: V(-70), elR: V(-100));
            var poke = K(1f, sp: V(5, -20), hd: V(5), shR: V(-108, 0, -5), elR: V(0), lunge: 0.1f);
            Add(C("EyePoke", Start, pokeChamber, poke, H(poke, 1.3f), End));

            // ---------- Tritte und Knie
            // Ausholen nach Motion Capture (27 Frontaltritte): Oberschenkel ~131° angehoben, Knie ~84° gebeugt
            var frontChamber = K(0.5f, sp: V(-5), hipR: V(-115), knR: V(95), knL: V(15));
            var front = K(1f, sp: V(-12), hipR: V(-85), knR: V(5), knL: V(10), lunge: 0.1f);
            Add(C("FrontKick", Start, frontChamber, front, H(front, 1.3f), K(1.6f, hipR: V(-95), knR: V(100)), End));
            // Muay Thai: Teep mit dem Führbein, Oberkörper weit zurück, Hüfte schiebt
            var teepChamber = K(0.5f, sp: V(-8), hipL: V(-95), knL: V(100), hipR: V(5), knR: V(15));
            var teep = K(1f, sp: V(-22), hd: V(10), hipL: V(-80), knL: V(0), hipR: V(10), knR: V(10), shL: V(-125, 0, 15), shR: V(-130, 0, -15), lunge: 0.18f);
            Add(C("FrontKick", Start, teepChamber, teep, H(teep, 1.3f), K(1.6f, hipL: V(-95), knL: V(100)), End), Style.MuayThai);

            var sideChamber = K(0.5f, sp: V(-5, 0, 20), hd: V(0, 50), pel: V(0, -70), hipR: V(-70, 0, 50), knR: V(120), knL: V(15));
            var side = K(1f, sp: V(-5, 0, 35), hd: V(0, 60), pel: V(0, -75), hipR: V(0, 0, 80), knR: V(0), knL: V(10), lunge: 0.1f);
            Add(C("SideKick", Start, sideChamber, side, H(side, 1.3f), K(1.6f, pel: V(0, -60), hipR: V(-70, 0, 50), knR: V(120)), End));
            // Taekwondo: höherer Seitwärtstritt (Yop Chagi), stärker gekippt
            var yopChamber = K(0.5f, sp: V(-5, 0, 30), hd: V(0, 60), pel: V(0, -80), hipR: V(-80, 0, 60), knR: V(130), knL: V(10));
            var yop = K(1f, sp: V(-5, 0, 50), hd: V(0, 70), pel: V(0, -85), hipR: V(0, 0, 100), knR: V(0), knL: V(5), lunge: 0.12f);
            Add(C("SideKick", Start, yopChamber, yop, H(yop, 1.3f), K(1.6f, pel: V(0, -70), hipR: V(-80, 0, 60), knR: V(130)), End), Style.Taekwondo);

            var lowChamber = K(0.5f, sp: V(-5, 0, 10), pel: V(0, -25), hipR: V(-60, 0, 45), knR: V(100));
            var low = K(1f, sp: V(-10, 0, 20), pel: V(0, -50), hipR: V(-40, 0, 50), knR: V(10), shR: V(-110, 0, -15), elR: V(-110), lunge: 0.08f);
            Add(C("RoundKickThigh", Start, lowChamber, low, H(low, 1.3f), End));
            // Muay Thai: ganzer Körper dreht durch, Arm schwingt nach hinten unten, Schienbein trifft
            var thaiChamber = K(0.5f, sp: V(-5, 0, 10), pel: V(0, -35), hipR: V(-50, 0, 40), knR: V(60), shR: V(-60, 0, -10), elR: V(-30));
            var thai = K(1f, sp: V(-15, 0, 28), pel: V(0, -75), hipR: V(-45, 0, 60), knR: V(5), shR: V(35, 0, -20), elR: V(-10), lunge: 0.1f);
            Add(C("RoundKickThigh", Start, thaiChamber, thai, H(thai, 1.3f), K(1.6f, pel: V(0, -30)), End), Style.MuayThai);

            var stompChamber = K(0.5f, hipR: V(-75, 0, 15), knR: V(95));
            var stomp = K(1f, sp: V(-8), hipR: V(-35, 0, 20), knR: V(0), lunge: 0.12f);
            Add(C("KickKnee", Start, stompChamber, stomp, H(stomp, 1.3f), End));

            var snapChamber = K(0.5f, hipR: V(-60), knR: V(100));
            var snap = K(1f, sp: V(-5), hipR: V(-55), knR: V(10), lunge: 0.08f);
            Add(C("GroinKick", Start, snapChamber, snap, H(snap, 1.25f), K(1.5f, hipR: V(-60), knR: V(100)), End));

            var clinch = K(0.45f, sp: V(10), shL: V(-100), elL: V(-40), shR: V(-100), elR: V(-40), lunge: 0.05f);
            var knee = K(1f, sp: V(15), shL: V(-45), elL: V(-70), shR: V(-45), elR: V(-70), hipR: V(-105), knR: V(125), knL: V(0), drop: -0.03f, lunge: 0.12f);
            Add(C("KneeGroin", Start, clinch, knee, H(knee, 1.35f), End));

            // ---------- Befreiungen und Griffe
            var thumbPull = K(0.5f, sp: V(5, 20), shR: V(-40), elR: V(-95), shL: V(-60), elL: V(-90));
            var thumbRip = K(1f, sp: V(-5, -25), shR: V(-130, 0, -10), elR: V(-130), shL: V(-100), elL: V(-120), drop: -0.02f);
            Add(C("GripReleaseThumb", Start, thumbPull, thumbRip, H(thumbRip, 1.3f), End));

            var koteGrip = K(0.4f, sp: V(10), shL: V(-65), elL: V(-70), shR: V(-65), elR: V(-70));
            var kote = K(1f, sp: V(25, 30), pel: V(0, 70), shL: V(-45, 0, 30), elL: V(-50), shR: V(-45, 0, -10), elR: V(-60),
                         hipL: V(-40), knL: V(50), hipR: V(20), knR: V(30), drop: 0.18f);
            Add(C("WristLock", Start, koteGrip, kote, H(kote, 1.4f), End));
            // Aikido: grosse, kreisförmige Drehung
            var aikiGrip = K(0.35f, sp: V(5, -20), pel: V(0, -20), shL: V(-70), elL: V(-60), shR: V(-70), elR: V(-60));
            var aiki = K(1f, sp: V(30, 40), pel: V(0, 110), shL: V(-35, 0, 40), elL: V(-40), shR: V(-40, 0, -10), elR: V(-50),
                         hipL: V(-50), knL: V(60), hipR: V(25), knR: V(30), drop: 0.22f);
            Add(C("WristLock", Start, aikiGrip, aiki, H(aiki, 1.45f), End), Style.Aikido);

            var pluck = K(0.45f, sp: V(10), hd: V(25), shL: V(-170, 0, 10), elL: V(-30), shR: V(-170, 0, -10), elR: V(-30));
            var turnOut = K(1f, sp: V(20, 60), hd: V(20), pel: V(0, 30), shL: V(-70, 0, 40), elL: V(-50), shR: V(-60, 0, -50), elR: V(-40), drop: 0.1f);
            Add(C("ChokeDefense", Start, pluck, turnOut, H(turnOut, 1.4f), End));

            var sink = K(1f, sp: V(30), hd: V(10), shL: V(-30, 0, 25), elL: V(-70), shR: V(-30, 0, -25), elR: V(-70),
                         hipL: V(-60), knL: V(85), hipR: V(-60), knR: V(85), drop: 0.25f);
            Add(C("DropWeight", Start, K(0.5f, sp: V(20), hipL: V(-40), knL: V(60), hipR: V(-40), knR: V(60), drop: 0.15f), sink, H(sink, 1.5f), End));

            var dive = K(0.4f, sp: V(20), shR: V(-50, 0, -10), elR: V(-60), drop: 0.12f);
            var underhook = K(1f, sp: V(15, -55), pel: V(0, -50), shR: V(-140, 0, -20), elR: V(-60), shL: V(-90), elL: V(-70), drop: 0.08f, lunge: 0.1f);
            Add(C("Underhook", Start, dive, underhook, H(underhook, 1.4f), End));
            var wDive = K(0.4f, sp: V(35), hd: V(-15), shR: V(-45, 0, -10), elR: V(-60), drop: 0.22f);
            var wHook = K(1f, sp: V(25, -60), hd: V(-10), pel: V(0, -60), shR: V(-145, 0, -20), elR: V(-55), shL: V(-80), elL: V(-60), drop: 0.18f, lunge: 0.15f);
            Add(C("Underhook", Start, wDive, wHook, H(wHook, 1.4f), End), Style.Wrestling);

            var frame = K(1f, sp: V(15), shR: V(-85, 0, -35), elR: V(-95), shL: V(-80, 0, 10), elL: V(-30), hipL: V(-25), knL: V(25), hipR: V(15), lunge: 0.1f);
            Add(C("Frame", Start, K(0.5f, shR: V(-70, 0, -25), elR: V(-110)), frame, H(frame, 1.4f), End));

            var pushChamber = K(0.4f, sp: V(5), shL: V(-70), elL: V(-120), shR: V(-70), elR: V(-120));
            var push = K(1f, sp: V(18), shL: V(-88), elL: V(-5), shR: V(-88), elR: V(-5), hipL: V(-35), knL: V(25), hipR: V(15), knR: V(0), lunge: 0.25f);
            Add(C("PushOff", Start, pushChamber, push, H(push, 1.3f), End));

            var entry = K(0.35f, sp: V(15), pel: V(0, 120), hipL: V(-40), knL: V(60), hipR: V(-40), knR: V(60),
                          shL: V(-80), elL: V(-40), shR: V(-90, 0, -30), elR: V(-70), drop: 0.25f, lunge: 0.15f);
            var lift = K(0.7f, sp: V(35), pel: V(0, 150), hipL: V(-25), knL: V(35), hipR: V(-25), knR: V(35),
                         shL: V(-60, 0, 10), elL: V(-50), shR: V(-70, 0, -35), elR: V(-80), drop: 0.15f, lunge: 0.15f);
            var hipThrow = K(1f, sp: V(60), hd: V(25), pel: V(0, 150), hipL: V(-10), knL: V(10), hipR: V(-10), knR: V(10),
                             shL: V(-20, 0, 20), elL: V(-60), shR: V(-40, 0, -40), elR: V(-80), drop: 0.05f, lunge: 0.15f);
            Add(C("HipThrow", Start, entry, lift, hipThrow, H(hipThrow, 1.4f), End));

            // ---------- Strassen-Tricks
            var biteHold = K(0.5f, sp: V(20), shL: V(-60), elL: V(-80), shR: V(-60), elR: V(-80));
            var bite = K(1f, sp: V(40), hd: V(40), shL: V(-55), elL: V(-90), shR: V(-55), elR: V(-90), drop: 0.1f);
            Add(C("Bite", Start, biteHold, bite, H(bite, 1.45f), End));

            var headBack = K(0.5f, sp: V(-12), hd: V(-25), shL: V(-80), elL: V(-60), shR: V(-80), elR: V(-60));
            var headbutt = K(1f, sp: V(30), hd: V(35), shL: V(-70), elL: V(-80), shR: V(-70), elR: V(-80), drop: 0.05f, lunge: 0.2f);
            Add(C("Headbutt", Start, headBack, headbutt, H(headbutt, 1.3f), End));

            // ---------- Deckung
            // Deckung: Unterarme senkrecht vor dem Gesicht, Ellbogen eng, Kinn unten (nicht Hände auf dem Kopf)
            var shell = K(0.3f, sp: V(18), hd: V(22), shL: V(-112, 0, 24), elL: V(-152), shR: V(-112, 0, -24), elR: V(-152), drop: 0.05f);
            Add(C("Guard", Start, shell, H(shell, 1f), H(shell, 1.4f), End));

            // ---------- Am Boden (Ausgangslage: auf dem Rücken liegend)
            var trap = K(0.4f, shL: V(-20, 0, 40), elL: V(-90), hipL: V(-50), knL: V(100), hipR: V(-50), knR: V(100));
            var bridge = K(0.8f, pel: V(-55), shL: V(-20, 0, 40), elL: V(-90), hipL: V(-30), knL: V(90), hipR: V(-30), knR: V(90), drop: -0.25f);
            var roll = K(1f, pel: V(-60, 0, 45), sp: V(0, 0, 25), shR: V(-130, 0, -40), elR: V(-30), hipL: V(-30), knL: V(80), hipR: V(-40), knR: V(90), drop: -0.22f);
            Add(Ground("BridgeRoll", Start, trap, bridge, roll, K(1.5f, pel: V(-75, 0, 75), sp: V(0, 0, 25), drop: -0.1f), End));

            var shrimp1 = K(0.5f, pel: V(-90, 0, 30), hipL: V(-30), knL: V(40), hipR: V(-80), knR: V(110), shL: V(-80), elL: V(-20), shR: V(-80), elR: V(-20));
            var shrimp2 = K(1f, pel: V(-90, 0, 35), hipL: V(-60), knL: V(90), hipR: V(-20), knR: V(30), shL: V(-80), elL: V(-10), shR: V(-80), elR: V(-10), lunge: -0.3f);
            Add(Ground("HipEscape", Start, shrimp1, shrimp2, H(shrimp2, 1.4f), End));

            var post = K(0.4f, pel: V(-45, 0, 20), sp: V(20), shL: V(20, 0, 30), elL: V(0), hipR: V(-90), knR: V(90), drop: -0.15f);
            var kneelUp = K(0.8f, pel: V(-20), sp: V(15), shL: V(10, 0, 20), elL: V(0), hipL: V(10), knL: V(100), hipR: V(-80), knR: V(90), drop: -0.45f);
            var standUp = K(1f, pel: V(0), sp: V(15), hd: V(0), shL: V(-110, 0, 12), elL: V(-100), shR: V(-110, 0, -12), elR: V(-110),
                            hipL: V(-20), knL: V(25), hipR: V(15), knR: V(20), drop: -0.75f);
            Add(Ground("StandUp", Start, post, kneelUp, standUp, H(standUp, 2f)));

            BuildExtendedClips();

            // ================================================================== Angreifer
            var aJab = K(1f, sp: V(8, 18), shL: V(-92, 0, 5), elL: V(-3), lunge: 0.08f);
            Clips["Att_Jab"] = C("Att_Jab", Start, K(0.6f), aJab, H(aJab, 1.25f), End);
            var aCross = K(1f, sp: V(10, -30), shR: V(-92, 0, -5), elR: V(-3), pel: V(0, -10), lunge: 0.12f);
            Clips["Att_Cross"] = C("Att_Cross", Start, K(0.6f, sp: V(5, 10), shR: V(-80), elR: V(-120)), aCross, H(aCross, 1.25f), End);
            var aUpper = K(1f, sp: V(-5, -25), shR: V(-125, 0, -10), elR: V(-100), drop: -0.03f, lunge: 0.08f);
            Clips["Att_Uppercut"] = C("Att_Uppercut", Start, K(0.6f, sp: V(15, 10), shR: V(-20), elR: V(-110), drop: 0.08f), aUpper, H(aUpper, 1.25f), End);
            var aHay = K(1f, sp: V(15, -40), shR: V(-95, 0, -15), elR: V(-15), pel: V(0, -15), lunge: 0.15f);
            Clips["Att_Haymaker"] = C("Att_Haymaker", Start, K(0.6f, sp: V(0, 25), shR: V(-120, 0, 30), elR: V(-60)), aHay, H(aHay, 1.25f), End);
            // hält mit links fest, schlägt mit rechts
            var aHold = K(1f, sp: V(10, -30), shL: V(-85), elL: V(-20), shR: V(-92, 0, -5), elR: V(-3), lunge: 0.05f);
            Clips["Att_PunchHold"] = C("Att_PunchHold", K(0f, shL: V(-85), elL: V(-20)), K(0.6f, shL: V(-85), elL: V(-20), shR: V(-75), elR: V(-120)), aHold, H(aHold, 1.25f), K(2f, shL: V(-85), elL: V(-20)));
            // sitzt oben (Mount) und schlägt nach unten
            var pound = K(1f, sp: V(40), shR: V(-60, 0, -5), elR: V(-10), shL: V(-60), elL: V(-30));
            Clips["Att_GroundPound"] = Kneeling("Att_GroundPound", Start, K(0.6f, sp: V(15), shR: V(-165), elR: V(-60)), pound, H(pound, 1.25f), End);
        }

        // ================================================================== Erweiterter Katalog
        // Konvention wie oben. Zusätzlich: Schulter z bei rechts &gt; 0 = Arm seitlich abgespreizt, bei links &lt; 0
        // (gespiegelt); Hüfte z genauso. Becken y &gt; 0 = linke Hüfte dreht nach vorne.
        static void BuildExtendedClips()
        {
            // ---------- Schläge
            // Haken mit der Führhand: Oberarm waagrecht abgespreizt, Ellbogen ~90°, Becken und Rumpf drehen durch
            var hookCh = K(0.45f, sp: V(6, -10), shL: V(-95, 0, -25), elL: V(-95), pel: V(0, -10));
            var hook = K(1f, sp: V(8, 32), pel: V(0, 26), shL: V(-92, 0, -78), elL: V(-95), hipL: V(-15), knL: V(22), lunge: 0.06f);
            Add(C("Hook", Start, hookCh, hook, H(hook, 1.35f), End));

            // Aufwärtshaken mit der hinteren Hand: in die Knie, Faust von unten nach oben
            var upCh = K(0.45f, sp: V(15, 12), shR: V(-20), elR: V(-110), drop: 0.08f);
            var upper = K(1f, sp: V(-5, -25), pel: V(0, -20), shR: V(-125, 0, -10), elR: V(-100), hipR: V(10), drop: -0.03f, lunge: 0.08f);
            Add(C("Uppercut", Start, upCh, upper, H(upper, 1.35f), End));

            // Leberhaken: tief abtauchen, Führhand-Haken auf die rechte Körperseite des Gegners
            var liverCh = K(0.45f, sp: V(12, -12), shL: V(-60, 0, -20), elL: V(-95), hipL: V(-25), knL: V(35), drop: 0.1f);
            var liver = K(1f, sp: V(22, 35), pel: V(0, 25), shL: V(-55, 0, -70), elL: V(-95), hipL: V(-35), knL: V(45), drop: 0.15f, lunge: 0.06f);
            Add(C("BodyHook", Start, liverCh, liver, H(liver, 1.35f), End));

            // Handkante: Hand am gegenüberliegenden Ohr, waagrecht nach aussen an den Hals
            var shutoCh = K(0.45f, sp: V(0, 28), shR: V(-95, 0, -40), elR: V(-130));
            var shuto = K(1f, sp: V(6, -30), pel: V(0, -20), shR: V(-90, 0, 35), elR: V(-10), hipL: V(-25), knL: V(25), lunge: 0.1f);
            Add(C("KnifeHand", Start, shutoCh, shuto, H(shuto, 1.35f), End));

            // Stoss zum Kehlkopf: gestreckte Finger / Handkante gerade nach vorne
            var throatCh = K(0.4f, shR: V(-70), elR: V(-110), sp: V(5, 10));
            var throat = K(1f, sp: V(8, -20), hd: V(5), pel: V(0, -15), shR: V(-95, 0, -5), elR: V(0), lunge: 0.15f);
            Add(C("ThroatStrike", Start, throatCh, throat, H(throat, 1.3f), End));

            // Pak Sao: Führhand schlägt den Arm des Gegners runter, gleichzeitig gerader Schlag
            var pak = K(0.4f, sp: V(5, 10), shL: V(-80, 0, 15), elL: V(-40), shR: V(-75, 0, -10), elR: V(-100));
            var pakDown = K(0.7f, shL: V(-60, 0, 20), elL: V(-20), shR: V(-80, 0, -8), elR: V(-80));
            var pakHit = K(1f, sp: V(5, -10), shL: V(-55, 0, 15), elL: V(-15), shR: V(-90, 0, -3), elR: V(-2), lunge: 0.12f);
            Add(C("ChiSaoTrap", Start, pak, pakDown, pakHit, H(pakHit, 1.3f), End));

            // ---------- Knie und Tritte
            // Thai-Clinch: Hände hinter dem Kopf des Gegners, runterziehen, Knie hoch
            var plum = K(0.45f, sp: V(5), shL: V(-125, 0, 15), elL: V(-95), shR: V(-125, 0, -15), elR: V(-95));
            var plumKnee = K(1f, sp: V(-5), shL: V(-80, 0, 10), elL: V(-115), shR: V(-80, 0, -10), elR: V(-115),
                             hipR: V(-100), knR: V(110), knL: V(5), drop: -0.03f, lunge: 0.1f);
            Add(C("ClinchKnee", Start, plum, plumKnee, H(plumKnee, 1.35f), End));

            // High Kick: wie der Low Kick, aber Hüfte stärker aufgedreht und Bein auf Kopfhöhe
            var highCh = K(0.5f, sp: V(-5, 0, 15), pel: V(0, -35), hipR: V(-70, 0, 60), knR: V(110), shR: V(-60, 0, -10), elR: V(-30));
            var high = K(1f, sp: V(-20, 0, 40), pel: V(0, -80), hipR: V(-60, 0, 95), knR: V(5), knL: V(10), shR: V(35, 0, -20), elR: V(-10), lunge: 0.08f);
            Add(C("RoundKickHead", Start, highCh, high, H(high, 1.3f), K(1.6f, pel: V(0, -35), hipR: V(-70, 0, 60), knR: V(110)), End));

            // Drehtritt rückwärts: Becken dreht 180°, Blick über die Schulter, Ferse gerade nach hinten zum Gegner
            var spin = K(0.35f, pel: V(0, 120), sp: V(5, 40), hd: V(0, -40));
            var spinCh = K(0.65f, pel: V(0, 170), sp: V(20), hd: V(-10, -30), hipR: V(-30), knR: V(115), knL: V(15));
            var spinKick = K(1f, pel: V(0, 180), sp: V(38), hd: V(-15, -20), hipR: V(45), knR: V(5), knL: V(10), lunge: 0.1f);
            Add(C("SpinningBackKick", Start, spin, spinCh, spinKick, H(spinKick, 1.3f), K(1.6f, pel: V(0, 120), hipR: V(-20), knR: V(90)), End));

            // ---------- Würfe und Feger
            // O-Soto-Gari: neben den Gegner treten, ihn nach hinten drücken, rechtes Bein fegt sein Standbein nach hinten
            var osotoIn = K(0.4f, sp: V(10, -10), shL: V(-80), elL: V(-60), shR: V(-70, 0, -20), elR: V(-70), hipL: V(-20), knL: V(20), lunge: 0.2f);
            var osotoLift = K(0.75f, sp: V(15), hipR: V(-60), knR: V(20), lunge: 0.22f);
            var osoto = K(1f, sp: V(55), hd: V(20), shL: V(-60), elL: V(-70), shR: V(-50, 0, -30), elR: V(-80),
                          hipR: V(70), knR: V(0), hipL: V(-10), knL: V(15), lunge: 0.25f);
            Add(C("OsotoGari", Start, osotoIn, osotoLift, osoto, H(osoto, 1.4f), End));

            // O-Uchi-Gari: nach vorne drücken, rechtes Bein hakt von innen das Bein des Gegners weg
            var ouchiIn = K(0.4f, sp: V(15), shL: V(-80), elL: V(-60), shR: V(-80), elR: V(-60), drop: 0.08f, lunge: 0.15f);
            var ouchi = K(1f, sp: V(25), shL: V(-90), elL: V(-30), shR: V(-90), elR: V(-30), hipR: V(-30, 0, -35), knR: V(15),
                          hipL: V(-20), knL: V(40), drop: 0.15f, lunge: 0.25f);
            Add(C("OuchiGari", Start, ouchiIn, ouchi, H(ouchi, 1.4f), End));

            // Seoi-Nage: eindrehen, tief gehen, Arm des Gegners über die Schulter, nach vorne werfen
            var seoiIn = K(0.4f, pel: V(0, 120), sp: V(15), shL: V(-80), elL: V(-50), shR: V(-130, 0, -40), elR: V(-130),
                           hipL: V(-45), knL: V(70), hipR: V(-45), knR: V(70), drop: 0.3f, lunge: 0.15f);
            var seoiLoad = K(0.7f, pel: V(0, 170), sp: V(30), shR: V(-150, 0, -40), elR: V(-140), shL: V(-60), elL: V(-70),
                             hipL: V(-55), knL: V(85), hipR: V(-55), knR: V(85), drop: 0.35f, lunge: 0.15f);
            var seoi = K(1f, pel: V(0, 175), sp: V(75), hd: V(30), shR: V(-60, 0, -30), elR: V(-120), shL: V(-20, 0, 20), elL: V(-60),
                         hipL: V(-20), knL: V(25), hipR: V(-20), knR: V(25), drop: 0.1f, lunge: 0.15f);
            Add(C("SeoiNage", Start, seoiIn, seoiLoad, seoi, H(seoi, 1.45f), End));

            // Fussfeger: Gegner am Arm ziehen, Fusssohle fegt seinen Fuss seitlich weg
            var sweepPull = K(0.4f, sp: V(5, 10), shL: V(-80), elL: V(-50), shR: V(-70), elR: V(-60));
            var sweep = K(1f, sp: V(-5, 0, -10), pel: V(0, 20), shL: V(-70, 0, 10), elL: V(-40), shR: V(-60, 0, -10), elR: V(-80),
                          hipL: V(-25, 0, 30), knL: V(0), knR: V(15), lunge: 0.05f);
            Add(C("FootSweep", Start, sweepPull, sweep, H(sweep, 1.3f), End));

            // Double-Leg: abtauchen, Schritt zwischen die Beine, beide Arme um die Oberschenkel, durchdrücken
            var shoot = K(0.4f, sp: V(40), hd: V(-20), shL: V(-60), elL: V(-60), shR: V(-60), elR: V(-60),
                          hipL: V(-70), knL: V(90), hipR: V(-20), knR: V(110), drop: 0.4f, lunge: 0.25f);
            var drive = K(1f, sp: V(45), hd: V(-25), shL: V(-75, 0, 25), elL: V(-80), shR: V(-75, 0, -25), elR: V(-80),
                          hipL: V(-40), knL: V(40), hipR: V(10), knR: V(30), drop: 0.3f, lunge: 0.45f);
            Add(C("DoubleLeg", Start, shoot, drive, H(drive, 1.4f), End));

            // Clinch-Feger: Kopf/Schultern halten, drehen und mit dem Bein das Standbein wegfegen
            var dumpHold = K(0.45f, sp: V(5), shL: V(-110, 0, 15), elL: V(-90), shR: V(-110, 0, -15), elR: V(-90));
            var dump = K(1f, sp: V(10, 40), pel: V(0, 35), shL: V(-80, 0, 30), elL: V(-70), shR: V(-100, 0, -10), elR: V(-110),
                         hipR: V(-25, 0, -40), knR: V(10), lunge: 0.05f);
            Add(C("ClinchSweep", Start, dumpHold, dump, H(dump, 1.4f), End));

            // ---------- Aikido / Ju-Jutsu
            // Ikkyo: Arm des Gegners am Ellbogen nach vorne unten führen, tiefer Vorwärtsschritt
            var ikkyoIn = K(0.4f, sp: V(5), shL: V(-80), elL: V(-60), shR: V(-90), elR: V(-70));
            var ikkyo = K(1f, sp: V(30), shL: V(-55), elL: V(-15), shR: V(-60), elR: V(-10), hipL: V(-45), knL: V(60), hipR: V(25), knR: V(20),
                          drop: 0.18f, lunge: 0.25f);
            Add(C("IkkyoArm", Start, ikkyoIn, ikkyo, H(ikkyo, 1.45f), End));

            // Irimi-Nage: neben/hinter den Gegner treten, Arm schwingt hoch und dann nach unten durch
            var irimiIn = K(0.4f, pel: V(0, 60), sp: V(10, 30), shR: V(-60), elR: V(-40), shL: V(-50, 0, 10), elL: V(-80), lunge: 0.2f);
            var irimiUp = K(0.75f, pel: V(0, 40), sp: V(-10, 10), shR: V(-150, 0, -20), elR: V(-20), hipL: V(-30), knL: V(40));
            var irimi = K(1f, pel: V(0, 20), sp: V(25, -10), shR: V(-80, 0, -10), elR: V(-10), hipL: V(-45), knL: V(60), hipR: V(25),
                          drop: 0.2f, lunge: 0.3f);
            Add(C("IriminNage", Start, irimiIn, irimiUp, irimi, H(irimi, 1.45f), End));

            // Shiho-Nage: gehaltenen Arm über den Kopf heben, darunter durchdrehen, nach unten werfen
            var shihoIn = K(0.4f, sp: V(5), shL: V(-90), elL: V(-60), shR: V(-90), elR: V(-60));
            var shihoTurn = K(0.7f, pel: V(0, 120), sp: V(-5, 30), shL: V(-170), elL: V(-40), shR: V(-170), elR: V(-40));
            var shiho = K(1f, pel: V(0, 180), sp: V(35), shL: V(-90), elL: V(-30), shR: V(-90), elR: V(-30), hipL: V(-50), knL: V(60), hipR: V(20),
                          drop: 0.22f, lunge: 0.15f);
            Add(C("ShihoNage", Start, shihoIn, shihoTurn, shiho, H(shiho, 1.45f), End));

            // ---------- Befreiungen
            // Arm Drag: Trizeps greifen, Arm quer am Körper vorbeiziehen, seitlich vorbeitreten
            var dragGrab = K(0.4f, sp: V(10, -15), shR: V(-80, 0, -20), elR: V(-40), shL: V(-60), elL: V(-90));
            var drag = K(1f, sp: V(20, 40), pel: V(0, 40), shR: V(-40, 0, 30), elR: V(-80), shL: V(-30), elL: V(-100),
                         hipL: V(-30), knL: V(40), drop: 0.12f, lunge: 0.15f);
            Add(C("ArmDrag", Start, dragGrab, drag, H(drag, 1.35f), End));

            // Switch aus der Umklammerung: tief setzen, Arm über den Arm des Gegners, Hüfte raus und hinter ihn
            var switchSink = K(0.45f, sp: V(30), shR: V(-20, 0, 40), elR: V(-30), hipL: V(-50), knL: V(70), hipR: V(-50), knR: V(70), drop: 0.2f);
            var switchOut = K(1f, pel: V(0, -60), sp: V(40, -40), shR: V(20, 0, 30), elR: V(-20), shL: V(-40), elL: V(-60),
                              hipL: V(-60), knL: V(85), hipR: V(-20), knR: V(60), drop: 0.25f, lunge: -0.15f);
            Add(C("StandingSwitch", Start, switchSink, switchOut, H(switchOut, 1.4f), End));

            // Finger aufhebeln: beide Hände an der Hand des Gegners, einzelne Finger nach aussen biegen
            var peelGrab = K(0.45f, sp: V(15), shL: V(-40, 0, 30), elL: V(-120), shR: V(-40, 0, -30), elR: V(-120));
            var peel = K(1f, sp: V(10, -15), hd: V(15), shL: V(-30, 0, 20), elL: V(-130), shR: V(-60, 0, 40), elR: V(-90));
            Add(C("FingerPeel", Start, peelGrab, peel, H(peel, 1.4f), End));

            // Kimura gegen die Umklammerung: Handgelenk greifen, Figur-Vier, Hüfte drehen
            var kimGrab = K(0.45f, sp: V(25), shL: V(-30, 0, 20), elL: V(-110), shR: V(-35, 0, -10), elR: V(-100), drop: 0.12f);
            var kimura = K(1f, pel: V(0, -45), sp: V(35, -35), shL: V(-20, 0, 30), elL: V(-120), shR: V(-20, 0, -30), elR: V(-90),
                           hipL: V(-45), knL: V(60), hipR: V(-25), knR: V(40), drop: 0.2f);
            Add(C("KimuraBearHug", Start, kimGrab, kimura, H(kimura, 1.4f), End));

            // 360°-Befreiung: Arm gerade hoch, Kinn runter, unter dem Griff wegdrehen, Ellbogen schlägt die Arme weg
            var spinUp = K(0.4f, shR: V(-178, 0, -5), elR: V(-5), sp: V(5), hd: V(20));
            var spinOut = K(1f, pel: V(0, -120), sp: V(25, -50), hd: V(15), shR: V(-60, 0, 40), elR: V(-60), shL: V(-80), elL: V(-90),
                            hipL: V(-35), knL: V(45), drop: 0.12f);
            Add(C("ChokeSpinOut", Start, spinUp, spinOut, H(spinOut, 1.4f), End));

            // ---------- Am Boden (Ausgangslage: auf dem Rücken)
            // Up-Kick: Knie zur Brust, Ferse gerade nach oben zum stehenden Gegner
            var upKickCh = K(0.45f, hipR: V(-110), knR: V(120), hipL: V(-45), knL: V(85), shL: V(-60, 0, 30), elL: V(-20));
            var upKick = K(1f, sp: V(10), hipR: V(-95), knR: V(5), hipL: V(-45), knL: V(85), shL: V(-60, 0, 30), elL: V(-20));
            Add(Ground("UpKick", Start, upKickCh, upKick, H(upKick, 1.3f), End));

            // Ellbogen-Knie-Flucht: auf die Seite drehen, Ellbogen und Knie schliessen die Lücke, Bein raus in die Guard
            var ekFrame = K(0.4f, pel: V(-90, 0, 25), shL: V(-60), elL: V(-110), hipL: V(-70), knL: V(110), hipR: V(-30), knR: V(60));
            var ekOut = K(1f, pel: V(-80, 0, 35), shL: V(-70), elL: V(-100), hipL: V(-100), knL: V(120), hipR: V(-50), knR: V(90), lunge: -0.25f);
            Add(Ground("ElbowKneeEscape", Start, ekFrame, ekOut, H(ekOut, 1.4f), End));

            // ---------- Zweite Ergänzung
            // Axttritt: gestrecktes Bein senkrecht hoch, dann Ferse gerade nach unten
            var axeUp = K(0.55f, sp: V(-15), hipR: V(-150, 0, 10), knR: V(5), knL: V(10), shR: V(-90, 0, -10), elR: V(-60));
            var axe = K(1f, sp: V(10), hipR: V(-75), knR: V(5), knL: V(15), drop: 0.04f, lunge: 0.12f);
            Add(C("AxeKick", Start, axeUp, axe, H(axe, 1.3f), End));

            // Slip & Counter: Kopf seitlich aus der Schlaglinie, gleichzeitig Gerade
            var slip = K(0.4f, sp: V(15, 10, 18), hd: V(10, 0, 10), hipL: V(-20), knL: V(30), knR: V(25), drop: 0.08f);
            var counter = K(1f, sp: V(12, -22, 12), hd: V(10, 0, 8), shR: V(-93, 0, -5), elR: V(-2), shL: V(-120, 0, 12), elL: V(-110),
                            pel: V(0, -20), knL: V(30), knR: V(20), drop: 0.08f, lunge: 0.1f);
            Add(C("SlipCounter", Start, slip, counter, H(counter, 1.35f), End));

            // Nikyo: Hand des Gegners an die eigene Schulter, Handgelenk nach innen beugen, Ellbogen drückt runter
            var nikyoGrip = K(0.4f, sp: V(5), shL: V(-60), elL: V(-120), shR: V(-70), elR: V(-80));
            var nikyo = K(1f, sp: V(25), shL: V(-45), elL: V(-110), shR: V(-50, 0, -20), elR: V(-50), hipL: V(-30), knL: V(45), drop: 0.15f, lunge: 0.1f);
            Add(C("Nikyo", Start, nikyoGrip, nikyo, H(nikyo, 1.45f), End));

            // Kokyu-Nage: mitgehen, Arm in weitem Bogen nach vorne unten führen
            var kokyuIn = K(0.45f, pel: V(0, 45), sp: V(5, 25), shR: V(-110, 0, -10), elR: V(-30), shL: V(-60), elL: V(-50), lunge: 0.15f);
            var kokyu = K(1f, pel: V(0, 10), sp: V(30, -15), shR: V(-50, 0, 10), elR: V(-15), shL: V(-40), elL: V(-40),
                          hipL: V(-50), knL: V(65), hipR: V(25), drop: 0.25f, lunge: 0.25f);
            Add(C("KokyuNage", Start, kokyuIn, kokyu, H(kokyu, 1.45f), End));

            // Uchi-Mata: eindrehen, Bein schwingt zwischen den Beinen des Gegners hoch nach hinten
            var uchiIn = K(0.4f, pel: V(0, 140), sp: V(20), shL: V(-80), elL: V(-50), shR: V(-110, 0, -30), elR: V(-110),
                           hipL: V(-30), knL: V(45), drop: 0.15f, lunge: 0.15f);
            var uchi = K(1f, pel: V(0, 170), sp: V(70), hd: V(25), shL: V(-30, 0, 20), elL: V(-60), shR: V(-60, 0, -30), elR: V(-110),
                         hipL: V(-15), knL: V(15), hipR: V(80), knR: V(0), drop: 0.05f, lunge: 0.15f);
            Add(C("UchiMata", Start, uchiIn, uchi, H(uchi, 1.45f), End));

            // Single-Leg: abtauchen, ein Bein des Gegners mit beiden Armen fassen und hochheben
            var singleShoot = K(0.4f, sp: V(40), hd: V(-15), shL: V(-55), elL: V(-70), shR: V(-55), elR: V(-70),
                                hipL: V(-70), knL: V(95), hipR: V(-10), knR: V(100), drop: 0.38f, lunge: 0.25f);
            var single = K(1f, sp: V(15, 30), hd: V(-5), pel: V(0, 30), shL: V(-60, 0, 15), elL: V(-110), shR: V(-60, 0, -15), elR: V(-110),
                           hipL: V(-40), knL: V(45), hipR: V(5), knR: V(25), drop: 0.15f, lunge: 0.3f);
            Add(C("SingleLeg", Start, singleShoot, single, H(single, 1.4f), End));
        }

        // ================================================================== Techniken von unten (am Boden liegend)
        static readonly Dictionary<string, TechClip> GroundClips = new Dictionary<string, TechClip>();
        static readonly Dictionary<string, string> GroundMap = new Dictionary<string, string>
        {
            { "JabCross", "G_Strike" }, { "ReversePunch", "G_Strike" }, { "PalmStrike", "G_Strike" }, { "HammerFist", "G_Strike" },
            { "Elbow", "G_Strike" }, { "FaceStrike", "G_Strike" }, { "EyePoke", "G_Strike" },
            { "Frame", "G_Frame" }, { "PushOff", "G_Frame" }, { "Underhook", "G_Frame" }, { "HipThrow", "G_Frame" },
            { "GripReleaseThumb", "G_Release" }, { "ChokeDefense", "G_Release" }, { "WristLock", "G_Release" }, { "DropWeight", "G_Release" },
            { "Bite", "G_Head" }, { "Headbutt", "G_Head" },
            { "KneeGroin", "G_Knee" }, { "GroinKick", "G_Knee" }, { "KickKnee", "G_Knee" }, { "FrontKick", "G_Knee" },
            { "SideKick", "G_Knee" }, { "RoundKickThigh", "G_Knee" },
            { "Guard", "G_Guard" },
            // erweiterter Katalog
            { "Hook", "G_Strike" }, { "Uppercut", "G_Strike" }, { "BodyHook", "G_Strike" }, { "KnifeHand", "G_Strike" }, { "ThroatStrike", "G_Strike" },
            { "ChiSaoTrap", "G_Release" }, { "FingerPeel", "G_Release" }, { "ArmDrag", "G_Release" }, { "KimuraBearHug", "G_Release" },
            { "ChokeSpinOut", "G_Release" }, { "StandingSwitch", "G_Release" }, { "IkkyoArm", "G_Release" }, { "ShihoNage", "G_Release" },
            { "ClinchKnee", "G_Knee" }, { "RoundKickHead", "G_Knee" }, { "SpinningBackKick", "G_Knee" },
            { "OsotoGari", "G_Frame" }, { "OuchiGari", "G_Frame" }, { "SeoiNage", "G_Frame" }, { "FootSweep", "G_Knee" },
            { "DoubleLeg", "G_Frame" }, { "ClinchSweep", "G_Frame" }, { "IriminNage", "G_Frame" },
            { "AxeKick", "G_Knee" }, { "SlipCounter", "G_Strike" }, { "Nikyo", "G_Release" }, { "KokyuNage", "G_Frame" },
            { "UchiMata", "G_Frame" }, { "SingleLeg", "G_Frame" },
        };

        static void BuildGroundClips()
        {
            // Ausgangslage: auf dem Rücken. Schulter x = -90 zeigt dann nach oben (zum Gegner über einem).
            var gPunchCh = K(0.5f, shR: V(-55), elR: V(-125), sp: V(0, 10));
            var gPunch = K(1f, shR: V(-98, 0, -8), elR: V(-5), sp: V(0, -18), hd: V(-5));
            GroundClips["G_Strike"] = Ground("G_Strike", Start, gPunchCh, gPunch, H(gPunch, 1.3f), End);

            var gFrame = K(1f, shL: V(-92, 0, 10), elL: V(-12), shR: V(-92, 0, -10), elR: V(-12), hipL: V(-45), knL: V(85), hipR: V(-45), knR: V(85));
            GroundClips["G_Frame"] = Ground("G_Frame", Start, K(0.5f, shL: V(-80), elL: V(-90), shR: V(-80), elR: V(-90), hipL: V(-40), knL: V(80), hipR: V(-40), knR: V(80)), gFrame, H(gFrame, 1.45f), End);

            var gPluck = K(0.45f, shL: V(-125), elL: V(-60), shR: V(-125), elR: V(-60), hd: V(10));
            var gRip = K(1f, shL: V(-60, 0, 40), elL: V(-40), shR: V(-60, 0, -40), elR: V(-40), sp: V(0, 0, 15), hd: V(10));
            GroundClips["G_Release"] = Ground("G_Release", Start, gPluck, gRip, H(gRip, 1.4f), End);

            var gHead = K(1f, sp: V(25), hd: V(35), shL: V(-80), elL: V(-70), shR: V(-80), elR: V(-70));
            GroundClips["G_Head"] = Ground("G_Head", Start, K(0.5f, sp: V(8), hd: V(10), shL: V(-80), elL: V(-70), shR: V(-80), elR: V(-70)), gHead, H(gHead, 1.35f), End);

            var gKnee = K(1f, hipR: V(-105), knR: V(70), hipL: V(-45), knL: V(85), shL: V(-85), elL: V(-60), shR: V(-85), elR: V(-60), sp: V(10));
            GroundClips["G_Knee"] = Ground("G_Knee", Start, K(0.5f, hipR: V(-50), knR: V(110), hipL: V(-45), knL: V(85)), gKnee, H(gKnee, 1.3f), End);

            var gCover = K(0.3f, shL: V(-120, 0, 25), elL: V(-152), shR: V(-120, 0, -25), elR: V(-152), hd: V(15));
            GroundClips["G_Guard"] = Ground("G_Guard", Start, gCover, H(gCover, 1f), H(gCover, 1.4f), End);
        }

        /// <summary>Variante einer Technik aus der Rückenlage. null = keine.</summary>
        public static TechClip GetGround(string technique)
        {
            if (string.IsNullOrEmpty(technique) || !GroundMap.TryGetValue(technique, out var key)) return null;
            if (GroundClips.Count == 0) BuildGroundClips();
            return GroundClips.TryGetValue(key, out var c) ? c : null;
        }

        public static readonly string[] AttackerFreeStrikes = { "Att_Jab", "Att_Cross", "Att_Uppercut", "Att_Haymaker" };

        /// <summary>Animation für eine Technik, bevorzugt die stil-spezifische Variante. null = keine eigene Animation.</summary>
        public static TechClip Get(string technique, Style style)
        {
            if (string.IsNullOrEmpty(technique)) return null;
            if (Clips.TryGetValue(technique + "@" + style, out var c)) return c;
            return Clips.TryGetValue(technique, out c) ? c : null;
        }

        public static TechClip Get(string name) => Clips.TryGetValue(name, out var c) ? c : null;

        // ================================================================== Reichweite
        /// <summary>
        /// Wie weit (m, Figur in Normalgrösse) Faust, Ellbogen, Knie oder Fuss im Treffermoment vor dem eigenen
        /// Standpunkt sind – inklusive des Ausfallschritts der Animation. Damit wird der Schritt so angepasst,
        /// dass ein Treffer wirklich Kontakt hat. 0 = Technik ohne Schlagkontakt (Griffe, Befreiungen).
        /// </summary>
        static readonly Dictionary<string, float> Reaches = new Dictionary<string, float>
        {
            { "JabCross", 0.95f }, { "ReversePunch", 1.0f }, { "PalmStrike", 0.9f }, { "HammerFist", 0.55f },
            { "Elbow", 0.45f }, { "FaceStrike", 0.95f }, { "EyePoke", 0.9f },
            { "FrontKick", 1.0f }, { "SideKick", 1.05f }, { "RoundKickThigh", 0.65f }, { "KickKnee", 0.65f },
            { "GroinKick", 0.7f }, { "KneeGroin", 0.45f }, { "Headbutt", 0.35f }, { "Bite", 0.3f },
            { "PushOff", 0.95f }, { "Frame", 0.55f },
            // erweiterter Katalog
            { "Hook", 0.7f }, { "Uppercut", 0.55f }, { "BodyHook", 0.6f }, { "KnifeHand", 0.8f }, { "ThroatStrike", 0.95f },
            { "ClinchKnee", 0.45f }, { "RoundKickHead", 0.9f }, { "SpinningBackKick", 1.05f },
            { "AxeKick", 0.85f }, { "SlipCounter", 0.95f },
        };

        public static float Reach(string technique) => technique != null && Reaches.TryGetValue(technique, out var r) ? r : 0f;

        // ================================================================== Anzeigenamen
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "JabCross", "Jab-Cross (Geraden)" }, { "JabCross@MMA", "Jab-Cross" },
            { "ReversePunch", "Fauststoss" }, { "ReversePunch@Karate", "Gyaku-Zuki (Fauststoss)" }, { "ReversePunch@Taekwondo", "Bandae Jireugi (Fauststoss)" },
            { "PalmStrike", "Handballenstoss" }, { "PalmStrike@Karate", "Shotei-Uchi (Handballen)" }, { "PalmStrike@JuJutsu", "Shotei-Uchi (Handballen)" },
            { "HammerFist", "Hammerfaust" }, { "HammerFist@Karate", "Tettsui-Uchi (Hammerfaust)" },
            { "Elbow", "Ellbogenschlag" }, { "Elbow@MuayThai", "Sok (Ellbogen von oben)" }, { "Elbow@Karate", "Empi-Uchi (Ellbogen)" },
            { "KneeGroin", "Kniestoss" }, { "KneeGroin@MuayThai", "Khao (Kniestoss)" },
            { "FaceStrike", "Schlagserie ins Gesicht" }, { "FaceStrike@WingTsun", "Kettenfauststösse" },
            { "KickKnee", "Tritt gegen das Knie" }, { "KickKnee@Karate", "Kansetsu-Geri (Knietritt)" }, { "KickKnee@KravMaga", "Stopptritt aufs Knie" },
            { "FrontKick", "Frontaltritt" }, { "FrontKick@MuayThai", "Teep (Fussstoss)" }, { "FrontKick@Karate", "Mae-Geri" }, { "FrontKick@Taekwondo", "Ap Chagi" },
            { "SideKick", "Seitwärtstritt" }, { "SideKick@Karate", "Yoko-Geri" }, { "SideKick@Taekwondo", "Yop Chagi" },
            { "RoundKickThigh", "Low Kick" }, { "RoundKickThigh@MuayThai", "Te Kha (Low Kick)" }, { "RoundKickThigh@Taekwondo", "Dollyo Chagi (tief)" },
            { "GripReleaseThumb", "Griff am Daumen lösen" },
            { "WristLock", "Handgelenkhebel" }, { "WristLock@Aikido", "Kote-Gaeshi" }, { "WristLock@JuJutsu", "Kote-Gaeshi" },
            { "ChokeDefense", "Würgegriff aufreissen" },
            { "DropWeight", "Gewicht senken" },
            { "Underhook", "Unterhaken & drehen" }, { "Underhook@Wrestling", "Underhook (Ringen)" },
            { "Frame", "Unterarm-Rahmen" },
            { "PushOff", "Wegstossen" },
            { "HipThrow", "Hüftwurf" }, { "HipThrow@Judo", "O-Goshi (Hüftwurf)" },
            { "BridgeRoll", "Brücke & Rolle" }, { "BridgeRoll@BJJ", "Upa (Brücke & Rolle)" },
            { "HipEscape", "Hüftflucht" }, { "HipEscape@BJJ", "Shrimp (Hüftflucht)" },
            { "StandUp", "Aufstehen" }, { "StandUp@BJJ", "Technisches Aufstehen" },
            { "Bite", "Beissen" }, { "EyePoke", "Augenstich" }, { "GroinKick", "Tritt in die Leiste" }, { "Headbutt", "Kopfstoss" },
            { "Guard", "Deckung" }, { "None", "–" },
            // erweiterter Katalog
            { "Hook", "Haken" }, { "Uppercut", "Aufwärtshaken" }, { "BodyHook", "Leberhaken" },
            { "KnifeHand", "Handkantenschlag" }, { "KnifeHand@Karate", "Shuto-Uchi (Handkante)" }, { "KnifeHand@JuJutsu", "Shuto-Uchi (Handkante)" },
            { "KnifeHand@Aikido", "Shuto (Handkante)" }, { "KnifeHand@WingTsun", "Fak Sau (Handkante)" },
            { "ThroatStrike", "Stoss zum Kehlkopf" }, { "ThroatStrike@WingTsun", "Biu Jee (Fingerstoss)" },
            { "ChiSaoTrap", "Pak Sao / Lap Sao" },
            { "ClinchKnee", "Knie aus dem Clinch" }, { "ClinchKnee@MuayThai", "Khao Khong (Clinch-Knie)" },
            { "RoundKickHead", "High Kick" }, { "RoundKickHead@Karate", "Mawashi-Geri jodan" }, { "RoundKickHead@Taekwondo", "Dollyo Chagi (hoch)" },
            { "RoundKickHead@MuayThai", "Te Kan Kor (High Kick)" },
            { "SpinningBackKick", "Drehtritt rückwärts" }, { "SpinningBackKick@Karate", "Ushiro-Mawashi-Geri" }, { "SpinningBackKick@Taekwondo", "Dwit Huryeo Chagi" },
            { "UpKick", "Up-Kick (von unten)" },
            { "OsotoGari", "O-Soto-Gari (Aussensichel)" }, { "OuchiGari", "O-Uchi-Gari (Innensichel)" }, { "SeoiNage", "Seoi-Nage (Schulterwurf)" },
            { "FootSweep", "Fussfeger" }, { "FootSweep@Judo", "De-Ashi-Barai (Fussfeger)" }, { "FootSweep@Karate", "Ashi-Barai (Fussfeger)" },
            { "DoubleLeg", "Double-Leg-Takedown" }, { "ClinchSweep", "Clinch-Feger" },
            { "IkkyoArm", "Ikkyo (Armkontrolle)" }, { "IriminNage", "Irimi-Nage" }, { "ShihoNage", "Shiho-Nage" },
            { "ArmDrag", "Arm Drag" }, { "StandingSwitch", "Switch (Umsteiger)" }, { "FingerPeel", "Finger aufhebeln" },
            { "KimuraBearHug", "Kimura gegen Umklammerung" }, { "ChokeSpinOut", "360°-Befreiung" },
            { "ElbowKneeEscape", "Ellbogen-Knie-Flucht" },
            { "AxeKick", "Axttritt" }, { "AxeKick@Taekwondo", "Naeryo Chagi (Axttritt)" }, { "AxeKick@Karate", "Kakato-Otoshi (Axttritt)" },
            { "SlipCounter", "Slip & Konter" }, { "Nikyo", "Nikyo (Handgelenkhebel)" }, { "KokyuNage", "Kokyu-Nage (Atemwurf)" },
            { "UchiMata", "Uchi-Mata (Innenschenkelwurf)" }, { "SingleLeg", "Single-Leg-Takedown" },
        };

        /// <summary>Deutscher Name der Technik, passend zum Kampfstil (z. B. FrontKick bei Muay Thai = "Teep").</summary>
        public static string DisplayName(string technique, Style style)
        {
            if (string.IsNullOrEmpty(technique)) return "";
            if (Names.TryGetValue(technique + "@" + style, out var n)) return n;
            return Names.TryGetValue(technique, out n) ? n : technique;
        }
    }
}
