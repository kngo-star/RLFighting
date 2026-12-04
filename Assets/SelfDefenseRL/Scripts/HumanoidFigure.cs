using System.Collections.Generic;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>Körperhaltungen, die eine Figur einnehmen kann.</summary>
    public enum Pose
    {
        Idle, Guard, Punch, Elbow, Knee, Kick, Push, Release, DropWeight, Throw,
        Grab, Choke, Kneel, Stunned, LyingBack, Bridge, HipEscape, StandUp,
        Poke, Bite, Headbutt, GroinKick
    }

    /// <summary>
    /// Menschliche Figur aus Grundkörpern mit sichtbaren Gelenken (Nacken, Schultern, Ellbogen, Handgelenke,
    /// Hüften, Knie, Knöchel). Wird vom SceneBuilder erzeugt und von <see cref="ArenaView"/> gesteuert.
    ///  - Posen pro Technik (weich überblendet)
    ///  - Treffer-Physik: gedämpfte Federn pro Gelenk + Becken (Kopf schnappt zurück, Rumpf klappt ein …)
    ///  - Beinarbeit: Schritte aus der Bewegung
    ///  - Verletzungsanzeige pro Körperteil: grün = unverletzt, gelb = angeschlagen, rot = schwer verletzt
    /// Pivot zwischen den Füssen auf dem Boden, Blickrichtung +Z.
    /// </summary>
    public class HumanoidFigure : MonoBehaviour
    {
        // Gelenke (Reihenfolge der Pose-Tabellen: spine, head, shL, elL, shR, elR, hipL, knL, hipR, knR, pelvis)
        public Transform pelvis, spine, head, shoulderL, elbowL, shoulderR, elbowR, hipL, kneeL, hipR, kneeR;
        public Transform neck, wristL, wristR, ankleL, ankleR;
        public float poseSpeed = 12f;
        [Tooltip("Teamfarbe (Stirnband, Armbänder, Bodenring)")]
        public Material bodyMaterial;
        public Material jointMaterial;

        const float PelvisHeight = 0.95f;

        Pose currentPose = Pose.Idle;
        bool poseInitialized;
        Transform[] joints;
        Quaternion[] target, current;

        public Pose CurrentPose => currentPose;
        public Vector3 ChestPosition => spine != null ? spine.position + spine.up * 0.35f : transform.position + Vector3.up * 1.3f;
        public Vector3 HeadPosition => head != null ? head.position + head.up * 0.12f : transform.position + Vector3.up * 1.7f;

        // Körperteil-Renderer (Index = BodyPart) und Team-Renderer
        [SerializeField] List<Renderer> partHead = new List<Renderer>(), partTorso = new List<Renderer>(), partGroin = new List<Renderer>(),
                                        partArmL = new List<Renderer>(), partArmR = new List<Renderer>(),
                                        partLegL = new List<Renderer>(), partLegR = new List<Renderer>(), teamParts = new List<Renderer>();

        // ================================================================== Aufbau
        /// <summary>Erzeugt den Körper als Kinder dieses Objekts (im Editor oder zur Laufzeit).</summary>
        public void Build(Material teamMaterial, Material skinMaterial, Material jointMat = null)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);
            bodyMaterial = teamMaterial;
            jointMaterial = jointMat != null ? jointMat : skinMaterial;
            foreach (var l in AllPartLists()) l.Clear();
            teamParts.Clear();

            // Becken / Leiste
            pelvis = Joint("Pelvis", transform, new Vector3(0f, PelvisHeight, 0f));
            Part(PrimitiveType.Cube, pelvis, V3(0f, -0.02f, 0f), V3(0.33f, 0.18f, 0.21f), skinMaterial, partGroin);

            // Rumpf
            spine = Joint("Spine", pelvis, V3(0f, 0.08f, 0f));
            Part(PrimitiveType.Capsule, spine, V3(0f, 0.15f, 0f), V3(0.3f, 0.16f, 0.2f), skinMaterial, partTorso);   // Bauch
            Part(PrimitiveType.Capsule, spine, V3(0f, 0.36f, 0f), V3(0.4f, 0.18f, 0.24f), skinMaterial, partTorso);  // Brust

            // Nacken + Kopf
            neck = Joint("Neck", spine, V3(0f, 0.52f, 0f));
            Ball(neck, 0.1f);
            Part(PrimitiveType.Cylinder, neck, V3(0f, 0.04f, 0f), V3(0.09f, 0.05f, 0.09f), skinMaterial, partTorso);
            head = Joint("Head", neck, V3(0f, 0.08f, 0f));
            Part(PrimitiveType.Sphere, head, V3(0f, 0.12f, 0f), V3(0.22f, 0.26f, 0.24f), skinMaterial, partHead);
            Part(PrimitiveType.Cube, head, V3(0f, 0.12f, 0.12f), V3(0.05f, 0.05f, 0.05f), skinMaterial, partHead);  // Nase
            Part(PrimitiveType.Sphere, head, V3(-0.05f, 0.16f, 0.105f), V3(0.035f, 0.035f, 0.02f), jointMaterial, null); // Augen
            Part(PrimitiveType.Sphere, head, V3(0.05f, 0.16f, 0.105f), V3(0.035f, 0.035f, 0.02f), jointMaterial, null);
            Part(PrimitiveType.Cylinder, head, V3(0f, 0.2f, 0f), V3(0.235f, 0.025f, 0.25f), teamMaterial, teamParts); // Stirnband

            // Arme
            BuildArm(-1f, skinMaterial, teamMaterial, out shoulderL, out elbowL, out wristL, partArmL);
            BuildArm(1f, skinMaterial, teamMaterial, out shoulderR, out elbowR, out wristR, partArmR);

            // Beine
            BuildLeg(-1f, skinMaterial, out hipL, out kneeL, out ankleL, partLegL);
            BuildLeg(1f, skinMaterial, out hipR, out kneeR, out ankleR, partLegR);

            // Teamring am Boden
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TeamRing";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = V3(0f, 0.01f, 0f);
            ring.transform.localScale = V3(0.75f, 0.005f, 0.75f);
            DestroyImmediate(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().sharedMaterial = teamMaterial;
            teamParts.Add(ring.GetComponent<Renderer>());

            CacheJoints();
            SetPose(Pose.Idle, true);
        }

        void BuildArm(float side, Material skin, Material team, out Transform sh, out Transform el, out Transform wr, List<Renderer> list)
        {
            string s = side < 0 ? "L" : "R";
            sh = Joint("Shoulder" + s, spine, V3(0.23f * side, 0.47f, 0f));
            Ball(sh, 0.12f);
            Part(PrimitiveType.Capsule, sh, V3(0f, -0.15f, 0f), V3(0.1f, 0.15f, 0.1f), skin, list);
            el = Joint("Elbow" + s, sh, V3(0f, -0.3f, 0f));
            Ball(el, 0.095f);
            Part(PrimitiveType.Capsule, el, V3(0f, -0.13f, 0f), V3(0.085f, 0.13f, 0.085f), skin, list);
            wr = Joint("Wrist" + s, el, V3(0f, -0.27f, 0f));
            Part(PrimitiveType.Cylinder, wr, V3(0f, 0.02f, 0f), V3(0.095f, 0.025f, 0.095f), team, teamParts); // Armband
            Part(PrimitiveType.Cube, wr, V3(0f, -0.06f, 0.01f), V3(0.07f, 0.11f, 0.04f), skin, list);          // Hand
        }

        void BuildLeg(float side, Material skin, out Transform hip, out Transform kn, out Transform an, List<Renderer> list)
        {
            string s = side < 0 ? "L" : "R";
            hip = Joint("Hip" + s, pelvis, V3(0.1f * side, -0.08f, 0f));
            Ball(hip, 0.13f);
            Part(PrimitiveType.Capsule, hip, V3(0f, -0.21f, 0f), V3(0.14f, 0.21f, 0.14f), skin, list);
            kn = Joint("Knee" + s, hip, V3(0f, -0.42f, 0f));
            Ball(kn, 0.115f);
            Part(PrimitiveType.Capsule, kn, V3(0f, -0.2f, 0f), V3(0.11f, 0.2f, 0.11f), skin, list);
            an = Joint("Ankle" + s, kn, V3(0f, -0.4f, 0f));
            Ball(an, 0.08f);
            Part(PrimitiveType.Cube, an, V3(0f, -0.04f, 0.06f), V3(0.1f, 0.06f, 0.24f), skin, list);  // Fuss
        }

        IEnumerable<List<Renderer>> AllPartLists()
        {
            yield return partHead; yield return partTorso; yield return partGroin;
            yield return partArmL; yield return partArmR; yield return partLegL; yield return partLegR;
        }

        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Joint(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        void Ball(Transform parent, float size) => Part(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(size, size, size), jointMaterial, null);

        static void Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, List<Renderer> list)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            if (list != null) list.Add(r);
        }

        void CacheJoints()
        {
            joints = new[] { spine, head, shoulderL, elbowL, shoulderR, elbowR, hipL, kneeL, hipR, kneeR, pelvis, neck, wristL, wristR, ankleL, ankleR };
            target = new Quaternion[joints.Length];
            current = new Quaternion[joints.Length];
            reactAngle = new Vector3[joints.Length];
            reactVel = new Vector3[joints.Length];
            tgtE = new Vector3[joints.Length];
            curE = new Vector3[joints.Length];
            velE = new Vector3[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                target[i] = Quaternion.identity;
                current[i] = joints[i] != null ? joints[i].localRotation : Quaternion.identity;
                curE[i] = joints[i] != null ? Signed(joints[i].localEulerAngles) : Vector3.zero;
            }
            idlePhase = Random.value * 10f;
            paintList = null;
        }

        static Vector3 Signed(Vector3 e) => new Vector3(Mathf.DeltaAngle(0f, e.x), Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.z));

        // ================================================================== Posen
        // Reihenfolge: spine, head, shoulderL, elbowL, shoulderR, elbowR, hipL, kneeL, hipR, kneeR, pelvis
        // Schulter/Hüfte x = -90 → Arm/Bein zeigt nach vorne. Ellbogen x < 0 beugt nach vorne, Knie x > 0 nach hinten.
        static Vector3[] Angles(Pose p)
        {
            Vector3 z = Vector3.zero;
            switch (p)
            {
                case Pose.Guard:
                    return new[] { V(8), z, V(-115, 0, 10), V(-110), V(-115, 0, -10), V(-110), V(-15), V(20), V(10), V(10), z };
                case Pose.Punch:
                    return new[] { new Vector3(5, -25, 0), z, V(-115, 0, 10), V(-110), V(-92), V(-3), V(-20), V(20), V(15), V(5), z };
                case Pose.Poke:
                    return new[] { new Vector3(10, -20, 0), V(5), V(-115, 0, 10), V(-110), V(-105), V(0), V(-20), V(20), V(15), V(5), z };
                case Pose.Elbow:
                    return new[] { new Vector3(5, -35, 0), z, V(-115, 0, 10), V(-110), V(-85, 0, 30), V(-140), V(-10), V(10), V(10), V(5), z };
                case Pose.Knee:
                    return new[] { V(15), z, V(-70), V(-30), V(-70), V(-30), V(5), V(5), V(-100), V(100), z };
                case Pose.Kick:
                    return new[] { V(-12), z, V(-60, 0, 20), V(-90), V(-40), V(-60), V(5), V(10), V(-80), V(5), z };
                case Pose.GroinKick:
                    return new[] { V(-5), V(10), V(-60, 0, 20), V(-90), V(-50), V(-60), V(5), V(10), V(-60), V(10), z };
                case Pose.Push:
                    return new[] { V(15), z, V(-85), V(-10), V(-85), V(-10), V(-25), V(20), V(20), V(5), z };
                case Pose.Release:
                    return new[] { V(25), V(10), V(-45), V(-70), V(-45, 0, -15), V(-80), V(-20), V(30), V(-10), V(25), z };
                case Pose.DropWeight:
                    return new[] { V(30), V(10), V(-30, 0, 25), V(-60), V(-30, 0, -25), V(-60), V(-60), V(85), V(-60), V(85), z };
                case Pose.Throw:
                    return new[] { new Vector3(40, 60, 0), z, V(-80), V(-40), V(-90), V(-20), V(-30), V(40), V(-40), V(30), z };
                case Pose.Bite:
                    return new[] { V(35), V(35), V(-60), V(-60), V(-60), V(-60), V(-20), V(25), V(-10), V(15), z };
                case Pose.Headbutt:
                    return new[] { V(30), V(30), V(-50, 0, 20), V(-70), V(-50, 0, -20), V(-70), V(-20), V(20), V(10), V(10), z };
                case Pose.Grab:
                    return new[] { V(10), z, V(-85, 0, 10), V(-20), V(-85, 0, -10), V(-20), V(-10), V(10), V(15), V(5), z };
                case Pose.Choke:
                    return new[] { V(10), z, V(-100, 0, 15), V(-25), V(-100, 0, -15), V(-25), V(-10), V(10), V(15), V(5), z };
                case Pose.Kneel: // Mount: sitzt breitbeinig auf dem Bauch, Hände drücken auf Brust/Arme
                    return new[] { V(22), V(25), V(-55, 0, 12), V(-25), V(-55, 0, -12), V(-25), V(-35, 0, -30), V(120), V(-35, 0, 30), V(120), z };
                case Pose.Stunned:
                    return new[] { V(25), V(35), V(-5, 0, 15), V(-20), V(-5, 0, -15), V(-20), V(-15), V(30), V(10), V(25), z };
                case Pose.LyingBack:
                    return new[] { z, V(-15), V(-70, 0, 15), V(-100), V(-70, 0, -15), V(-100), V(-35), V(70), V(-5), V(10), V(-90) };
                case Pose.Bridge:
                    return new[] { V(10), V(-25), V(-90, 0, 10), V(-30), V(-90, 0, -10), V(-30), V(-50), V(90), V(-50), V(90), V(-70) };
                case Pose.HipEscape:
                    return new[] { new Vector3(0, 0, 25), V(-15), V(-80), V(-20), V(-80), V(-20), V(-30), V(40), V(-80), V(110), new Vector3(-90, 0, 30) };
                case Pose.StandUp:
                    return new[] { V(30), V(10), V(-40), V(-20), V(0, 0, 20), V(-10), V(-90), V(90), V(-10), V(100), V(-20) };
                default: // Idle
                    return new[] { V(3), z, V(0, 0, 8), V(-20), V(0, 0, -8), V(-20), V(0), V(3), V(0), V(3), z };
            }
        }

        static Vector3 V(float x, float y = 0f, float zz = 0f) => new Vector3(x, y, zz);

        public void SetPose(Pose pose, bool instant = false)
        {
            if (joints == null || joints[0] == null) CacheJoints();
            clip = null; // feste Pose beendet eine laufende Technik-Animation
            if (!instant && pose == currentPose && poseInitialized) return;
            poseInitialized = true;
            currentPose = pose;
            poseAngles = CachedAngles(pose);
            if (instant)
            {
                ApplyTargets(pose == Pose.Guard && stance != null ? stance : poseAngles, true);
                UpdatePelvisHeight(1f, PoseHeight(pose), 0f);
            }
        }

        // ================================================================== Kampfstellung + Technik-Animationen
        Vector3[] poseAngles;
        Vector3[] stance;            // Kampfstellung des Stils (ersetzt die Pose "Guard")
        float stanceDrop, stanceBounce;
        TechClip clip;               // laufende Technik-Animation (null = keine)
        float clipTime;
        readonly Vector3[] sampled = new Vector3[11];
        [Tooltip("Wie schnell die Figur einer Technik-Animation folgt (höher = zackiger)")]
        public float techniqueSpeed = 30f;

        static readonly Dictionary<Pose, Vector3[]> angleCache = new Dictionary<Pose, Vector3[]>();
        static Vector3[] CachedAngles(Pose p)
        {
            if (!angleCache.TryGetValue(p, out var a)) { a = Angles(p); angleCache[p] = a; }
            return a;
        }

        /// <summary>Kampfstellung setzen (pro Kampfstil verschieden). Wird statt der Pose "Guard" benutzt.</summary>
        public void SetStance(Vector3[] angles, float drop, float bounce)
        {
            stance = angles; stanceDrop = drop; stanceBounce = bounce;
        }

        /// <summary>
        /// Technik-Animation abspielen. t: 0 → 1 Ausholen bis Treffer, 1 → 2 zurück in die Stellung.
        /// Jedes Frame aufrufen, solange die Technik läuft; SetPose beendet sie.
        /// </summary>
        public void PlayClip(TechClip c, float t)
        {
            if (joints == null || joints[0] == null) CacheJoints();
            clip = c;
            clipTime = Mathf.Clamp(t, 0f, 2f);
            poseInitialized = false; // danach SetPose sicher wieder übernehmen
            currentPose = c.Base == ClipBase.Lying ? Pose.LyingBack : c.Base == ClipBase.Kneel ? Pose.Kneel : Pose.Guard;
        }

        public bool IsPlayingClip => clip != null;

        static float PoseHeight(Pose p)
        {
            switch (p)
            {
                case Pose.LyingBack:
                case Pose.HipEscape: return 0.15f;
                case Pose.Bridge: return 0.35f;
                case Pose.Kneel: return 0.42f;
                case Pose.StandUp: return 0.55f;
                case Pose.DropWeight: return 0.7f;
                case Pose.Stunned: return 0.88f;
                default: return PelvisHeight;
            }
        }

        /// <summary>Schlüsselbilder interpolieren (weich: Smoothstep). Fehlende Gelenke kommen aus der Ausgangslage.</summary>
        Vector3[] SampleClip(out float height, out float lunge)
        {
            Vector3[] baseA;
            float baseH;
            switch (clip.Base)
            {
                case ClipBase.Lying: baseA = CachedAngles(Pose.LyingBack); baseH = 0.15f; break;
                case ClipBase.Kneel: baseA = CachedAngles(Pose.Kneel); baseH = 0.42f; break;
                default:
                    baseA = stance ?? CachedAngles(Pose.Guard);
                    baseH = PelvisHeight - (stance != null ? stanceDrop : 0f);
                    break;
            }
            // Kinetische Kette: Becken und Hüfte gehen voraus, Rumpf folgt, Schultern, dann Ellbogen
            // (jedes Gelenk liest die Animation zu einem leicht anderen Zeitpunkt) → Bewegung "rollt" durch den Körper
            var lead = ChainLead;
            for (int j = 0; j < sampled.Length; j++)
                sampled[j] = SampleJoint(j, Mathf.Clamp(clipTime + lead[j], 0f, 2f), baseA);
            Segment(clipTime, out var k0, out var k1, out float u);
            height = baseH - Mathf.Lerp(k0.Drop, k1.Drop, u);
            lunge = Mathf.Lerp(k0.Lunge, k1.Lunge, u);
            return sampled;
        }

        // Vorlauf pro Gelenk (in Clip-Zeit): spine, head, shL, elL, shR, elR, hipL, knL, hipR, knR, pelvis
        static readonly float[] ChainLeadModel = { 0.03f, -0.03f, 0f, -0.04f, 0f, -0.04f, 0.05f, 0.03f, 0.05f, 0.03f, 0.06f };

        /// <summary>
        /// Kinetische Kette aus Motion Capture (CMU 144, gerade Schläge; tools/kalibrierung/mocap_timing.py):
        /// Das Becken dreht am schnellsten etwa 28 % der Schlagdauer vor der Hand, die Schulterachse etwa 21 % davor.
        /// Ellbogen und Knie (Hand bzw. Fuss) bleiben der Bezug und kommen genau beim Treffer an.
        /// </summary>
        static readonly float[] ChainLeadMocap = BuildMocapChain();
        static float[] BuildMocapChain()
        {
            const float end = -0.04f;                         // Ellbogen/Knie wie bisher: kommen zuletzt
            float hip = CalibrationData.HipLeadFraction;      // Becken vor Hand
            float sh = CalibrationData.ShoulderLeadFraction;  // Schulterachse vor Hand
            return new[] { end + sh, -0.03f, end + 0.5f * sh, end, end + 0.5f * sh, end,
                           end + 0.5f * hip, end, end + 0.5f * hip, end, end + hip };
        }

        [Tooltip("Kinetische Kette nach Motion-Capture-Messung (Becken → Rumpf → Schulter → Hand). Aus = alte Werte.")]
        public bool mocapChain = true;
        float[] ChainLead => mocapChain ? ChainLeadMocap : ChainLeadModel;

        void Segment(float t, out ClipKey k0, out ClipKey k1, out float u)
        {
            var keys = clip.Keys;
            int i = 0;
            while (i < keys.Length - 2 && t > keys[i + 1].T) i++;
            k0 = keys[i];
            k1 = keys[Mathf.Min(i + 1, keys.Length - 1)];
            float span = k1.T - k0.T;
            u = span > 1e-4f ? Mathf.Clamp01((t - k0.T) / span) : 1f;
            u = u * u * (3f - 2f * u); // weich anfahren und abbremsen
        }

        Vector3 SampleJoint(int j, float t, Vector3[] baseA)
        {
            Segment(t, out var k0, out var k1, out float u);
            Vector3 a0 = (k0.A != null && j < k0.A.Length && k0.A[j].HasValue) ? k0.A[j].Value : baseA[j];
            Vector3 a1 = (k1.A != null && j < k1.A.Length && k1.A[j].HasValue) ? k1.A[j].Value : baseA[j];
            return Vector3.Lerp(a0, a1, u);
        }

        /// <summary>Zielwinkel setzen. Knöchel gleichen die Kniebeugung aus, damit die Füsse flach bleiben.</summary>
        void ApplyTargets(Vector3[] a, bool instant)
        {
            for (int i = 0; i < joints.Length; i++)
            {
                Vector3 e = i < a.Length ? a[i] : Vector3.zero;
                if (i == 14) e = new Vector3(-(a[6].x + a[7].x) * 0.5f, 0f, 0f);
                if (i == 15) e = new Vector3(-(a[8].x + a[9].x) * 0.5f, 0f, 0f);
                // Kopf dreht gegen Becken- und Rumpfdrehung, damit der Blick auf dem Gegner bleibt
                if (i == 1 && IsStandingPose && Mathf.Abs(e.y) < 1f) e.y -= 0.45f * (a[0].y + a[10].y);
                target[i] = Quaternion.Euler(e);
                tgtE[i] = e;
                if (instant)
                {
                    current[i] = target[i]; curE[i] = e; velE[i] = Vector3.zero;
                    if (joints[i] != null) joints[i].localRotation = target[i];
                }
            }
        }

        // ================================================================== Treffer-Physik (Feder-Dämpfer)
        [Header("Treffer-Physik")]
        public float springStiffness = 110f;
        public float springDamping = 8f;
        [Tooltip("Stärke aller Treffer-Reaktionen")]
        public float hitScale = 1.4f;

        Vector3[] reactAngle, reactVel;
        Vector3 pelvisShift, pelvisShiftVel;

        const int J_SPINE = 0, J_HEAD = 1, J_SHL = 2, J_ELL = 3, J_SHR = 4, J_ELR = 5, J_HIPL = 6, J_KNL = 7, J_HIPR = 8, J_KNR = 9,
                  J_PELVIS = 10, J_NECK = 11;

        /// <summary>Treffer anwenden. worldDir = Richtung der Kraft (vom Schlagenden zum Getroffenen).</summary>
        public void ApplyHit(BodyPart part, float strength, Vector3 worldDir)
        {
            if (joints == null) CacheJoints();
            strength = Mathf.Clamp(strength, 0.15f, 1.3f) * hitScale;
            Vector3 d = transform.InverseTransformDirection(worldDir.normalized);
            float back = -d.z;   // > 0: Kraft kommt von vorne
            float side = d.x;    // > 0: Kraft drückt nach rechts
            bool lying = !IsStandingPose;

            switch (part)
            {
                case BodyPart.Head:
                    // Kopf schnappt in Kraftrichtung, Nacken und Rumpf folgen, Schritt zurück
                    reactVel[J_HEAD] += new Vector3(-back * 1100f, side * 400f, -side * 900f) * strength;
                    reactVel[J_NECK] += new Vector3(-back * 600f, 0f, -side * 500f) * strength;
                    reactVel[J_SPINE] += new Vector3(-back * 350f, side * 150f, -side * 300f) * strength;
                    reactVel[J_SHL] += new Vector3(-150f, 0f, -200f) * strength;   // Arme fliegen leicht weg
                    reactVel[J_SHR] += new Vector3(-150f, 0f, 200f) * strength;
                    if (!lying) pelvisShiftVel += new Vector3(side, 0f, -back) * 1.6f * strength;
                    break;
                case BodyPart.Torso:
                    reactVel[J_SPINE] += new Vector3(450f + back * 150f, 0f, -side * 250f) * strength;
                    reactVel[J_HEAD] += new Vector3(300f, 0f, 0f) * strength;
                    reactVel[J_SHL] += new Vector3(300f, 0f, 0f) * strength;
                    reactVel[J_SHR] += new Vector3(300f, 0f, 0f) * strength;
                    if (!lying) pelvisShiftVel += new Vector3(side, -0.5f, -back) * 1.3f * strength;
                    break;
                case BodyPart.Groin:
                    // klappt komplett zusammen, Knie geben nach
                    reactVel[J_SPINE] += new Vector3(800f, 0f, 0f) * strength;
                    reactVel[J_HEAD] += new Vector3(400f, 0f, 0f) * strength;
                    reactVel[J_HIPL] += new Vector3(-300f, 0f, 150f) * strength;
                    reactVel[J_HIPR] += new Vector3(-300f, 0f, -150f) * strength;
                    reactVel[J_KNL] += new Vector3(500f, 0f, 0f) * strength;
                    reactVel[J_KNR] += new Vector3(500f, 0f, 0f) * strength;
                    reactVel[J_ELL] += new Vector3(-400f, 0f, 0f) * strength;
                    reactVel[J_ELR] += new Vector3(-400f, 0f, 0f) * strength;
                    if (!lying) pelvisShiftVel += new Vector3(0f, -2.2f, -back * 0.8f) * strength;
                    break;
                case BodyPart.ArmL:
                case BodyPart.ArmR:
                    int sh = part == BodyPart.ArmL ? J_SHL : J_SHR, el = part == BodyPart.ArmL ? J_ELL : J_ELR;
                    reactVel[sh] += new Vector3(back * 500f, 0f, (part == BodyPart.ArmL ? -1f : 1f) * 400f) * strength;
                    reactVel[el] += new Vector3(-300f, 0f, 0f) * strength;
                    reactVel[J_SPINE] += new Vector3(-back * 150f, (part == BodyPart.ArmL ? 1f : -1f) * 250f, 0f) * strength;
                    if (!lying) pelvisShiftVel += new Vector3(side, 0f, -back) * 0.7f * strength;
                    break;
                case BodyPart.LegL:
                case BodyPart.LegR:
                    int hip = part == BodyPart.LegL ? J_HIPL : J_HIPR, knee = part == BodyPart.LegL ? J_KNL : J_KNR;
                    reactVel[hip] += new Vector3(-300f, 0f, (part == BodyPart.LegL ? -1f : 1f) * 250f) * strength;
                    reactVel[knee] += new Vector3(800f, 0f, 0f) * strength;
                    reactVel[J_SPINE] += new Vector3(100f, 0f, (part == BodyPart.LegL ? 1f : -1f) * 350f) * strength;
                    if (!lying) pelvisShiftVel += new Vector3((part == BodyPart.LegL ? -0.8f : 0.8f), -1.6f, -back * 0.4f) * strength;
                    break;
            }
            flash[(int)part] = 1f;
        }

        void UpdateSprings(float dt)
        {
            for (int i = 0; i < reactAngle.Length; i++)
            {
                reactVel[i] += (-springStiffness * reactAngle[i] - springDamping * reactVel[i]) * dt;
                reactAngle[i] += reactVel[i] * dt;
                reactAngle[i] = Vector3.ClampMagnitude(reactAngle[i], 80f);
            }
            pelvisShiftVel += (-springStiffness * 0.5f * pelvisShift - springDamping * pelvisShiftVel) * dt;
            pelvisShift += pelvisShiftVel * dt;
            pelvisShift = Vector3.ClampMagnitude(pelvisShift, 0.45f);
        }

        // ================================================================== Beinarbeit
        float stepPhase, stepAmount;
        Vector3 lastRootPos;
        bool hasLastRoot;

        bool IsStandingPose => currentPose != Pose.LyingBack && currentPose != Pose.Bridge && currentPose != Pose.HipEscape
                               && currentPose != Pose.Kneel && currentPose != Pose.StandUp;

        void UpdateLocomotion(float dt)
        {
            Vector3 pos = transform.position;
            Vector3 vel = hasLastRoot && dt > 0f ? (pos - lastRootPos) / dt : Vector3.zero;
            lastRootPos = pos; hasLastRoot = true;
            Vector3 local = transform.InverseTransformDirection(vel);
            float speed = new Vector2(local.x, local.z).magnitude;
            float wanted = IsStandingPose ? Mathf.Clamp01(speed / 2.5f) : 0f;
            stepAmount = Mathf.Lerp(stepAmount, wanted, 1f - Mathf.Exp(-10f * dt));
            stepPhase += dt * (6f + 6f * stepAmount) * (local.z >= -0.2f ? 1f : -1f);
        }

        Vector3 StepOffset(int joint)
        {
            if (stepAmount < 0.01f) return Vector3.zero;
            float sL = Mathf.Sin(stepPhase), sR = Mathf.Sin(stepPhase + Mathf.PI);
            float a = 35f * stepAmount;
            switch (joint)
            {
                case J_HIPL: return new Vector3(-sL * a, 0f, 0f);
                case J_HIPR: return new Vector3(-sR * a, 0f, 0f);
                case J_KNL: return new Vector3(Mathf.Max(0f, sL) * a * 1.4f, 0f, 0f);
                case J_KNR: return new Vector3(Mathf.Max(0f, sR) * a * 1.4f, 0f, 0f);
                case J_SHL: return new Vector3(sR * a * 0.3f, 0f, 0f);
                case J_SHR: return new Vector3(sL * a * 0.3f, 0f, 0f);
                default: return Vector3.zero;
            }
        }

        // ================================================================== Verletzungsanzeige
        [Header("Verletzungsanzeige (grün → gelb → rot)")]
        public Color healthyColor = new Color(0.2f, 0.78f, 0.3f);
        public Color hurtColor = new Color(0.98f, 0.82f, 0.15f);
        public Color badlyHurtColor = new Color(0.9f, 0.08f, 0.08f);
        public Color flashColor = Color.white;

        readonly float[] partDamage = new float[CombatSimulation.PartCount];
        readonly float[] flash = new float[CombatSimulation.PartCount];
        Color teamColor = Color.blue;
        MaterialPropertyBlock mpb;

        public void SetTeamColor(Color c) => teamColor = c;

        /// <summary>Verletzung pro Körperteil (Index = BodyPart), 0 = unverletzt, 1 = schwer verletzt.</summary>
        public void SetDamage(float[] damage)
        {
            for (int i = 0; i < partDamage.Length && i < damage.Length; i++) partDamage[i] = damage[i];
        }

        public static Color HealthColor(float damage, Color ok, Color mid, Color bad)
        {
            damage = Mathf.Clamp01(damage);
            return damage < 0.5f ? Color.Lerp(ok, mid, damage * 2f) : Color.Lerp(mid, bad, (damage - 0.5f) * 2f);
        }

        void UpdateColors(float dt)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            for (int i = 0; i < flash.Length; i++) flash[i] = Mathf.Max(0f, flash[i] - dt * 7f);

            if (naturalLook)
            {
                // Haut, Shirt, Hose, Schuhe; Verletzungen färben die betroffene Stelle gelb bis rot
                EnsurePaintList();
                foreach (var e in paintList)
                {
                    Color c = e.part >= 0 ? Injured(e.baseColor, partDamage[e.part]) : e.baseColor;
                    if (e.part >= 0) c = Color.Lerp(c, flashColor, flash[e.part]);
                    Paint(e.r, c);
                }
            }
            else
            {
                int p = 0;
                foreach (var list in AllPartLists())
                {
                    Color c = Color.Lerp(HealthColor(partDamage[p], healthyColor, hurtColor, badlyHurtColor), flashColor, flash[p]);
                    foreach (var r in list) Paint(r, c);
                    p++;
                }
            }
            foreach (var r in teamParts) Paint(r, teamColor);
        }

        // ================================================================== Natürliches Aussehen
        [Header("Aussehen")]
        [Tooltip("An: Haut, Kleidung, Verletzungen als gelbe/rote Stellen. Aus: ganze Körperteile grün/gelb/rot.")]
        public bool naturalLook = true;
        public Color skinColor = new Color(0.93f, 0.76f, 0.62f);
        public Color shirtColor = new Color(0.25f, 0.45f, 0.85f);
        public Color pantsColor = new Color(0.17f, 0.19f, 0.24f);
        public Color shoeColor = new Color(0.1f, 0.1f, 0.11f);

        struct PaintEntry { public Renderer r; public int part; public Color baseColor; }
        List<PaintEntry> paintList;

        /// <summary>Haut- und Kleidungsfarben setzen (von ArenaView).</summary>
        public void SetClothing(Color skin, Color shirt, Color pants)
        {
            if (skin == skinColor && shirt == shirtColor && pants == pantsColor) return;
            skinColor = skin; shirtColor = shirt; pantsColor = pants;
            paintList = null;
        }

        Color Injured(Color baseColor, float damage)
        {
            damage = Mathf.Clamp01(damage);
            if (damage < 0.08f) return baseColor;
            // nur einfärben, nicht übermalen: Haut/Kleidung bleibt erkennbar
            Color hurt = Color.Lerp(baseColor, hurtColor, 0.45f);
            Color bad = Color.Lerp(baseColor, badlyHurtColor, 0.6f);
            return damage < 0.5f ? Color.Lerp(baseColor, hurt, (damage - 0.08f) / 0.42f)
                                 : Color.Lerp(hurt, bad, (damage - 0.5f) * 2f);
        }

        void EnsurePaintList()
        {
            if (paintList != null) return;
            paintList = new List<PaintEntry>();
            int p = 0;
            foreach (var list in AllPartLists())
            {
                foreach (var r in list)
                    if (r != null) paintList.Add(new PaintEntry { r = r, part = p, baseColor = BaseColorFor(r, p) });
                p++;
            }
            // Gelenkkugeln (sonst dunkle "Roboter-Gelenke") in der Farbe der Stelle, an der sie sitzen
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || jointMaterial == null || r.sharedMaterial != jointMaterial) continue;
                if (r.transform.localScale.x < 0.06f) continue; // Augen bleiben dunkel
                string n = r.transform.parent != null ? r.transform.parent.name : "";
                int part; Color c;
                if (n.StartsWith("Shoulder")) { part = n.EndsWith("L") ? (int)BodyPart.ArmL : (int)BodyPart.ArmR; c = shirtColor; }
                else if (n.StartsWith("Elbow") || n.StartsWith("Wrist")) { part = n.EndsWith("L") ? (int)BodyPart.ArmL : (int)BodyPart.ArmR; c = skinColor; }
                else if (n.StartsWith("Hip") || n.StartsWith("Knee")) { part = n.EndsWith("L") ? (int)BodyPart.LegL : (int)BodyPart.LegR; c = pantsColor; }
                else if (n.StartsWith("Ankle")) { part = -1; c = shoeColor; }
                else { part = (int)BodyPart.Torso; c = skinColor; } // Nacken
                paintList.Add(new PaintEntry { r = r, part = part, baseColor = c });
            }
        }

        Color BaseColorFor(Renderer r, int part)
        {
            string parent = r.transform.parent != null ? r.transform.parent.name : "";
            switch ((BodyPart)part)
            {
                case BodyPart.Torso: return parent == "Neck" ? skinColor : shirtColor;
                case BodyPart.Groin: return pantsColor;
                case BodyPart.LegL:
                case BodyPart.LegR: return parent.StartsWith("Ankle") ? shoeColor : pantsColor;
                default: return skinColor; // Kopf, Arme, Hände
            }
        }

        void Paint(Renderer r, Color c)
        {
            if (r == null) return;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c); // URP
            mpb.SetColor("_Color", c);     // Built-in
            r.SetPropertyBlock(mpb);
        }

        // ================================================================== Frame-Update
        float basePelvisY = PelvisHeight;

        void Update()
        {
            if (joints == null || target == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // Ziel bestimmen: Technik-Animation > Kampfstellung > feste Pose
            float height, lunge = 0f, speed = poseSpeed;
            if (clip != null)
            {
                ApplyTargets(SampleClip(out height, out lunge), false);
                speed = techniqueSpeed;
            }
            else if (currentPose == Pose.Guard && stance != null)
            {
                ApplyTargets(stance, false);
                height = PelvisHeight - stanceDrop - Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.025f * stanceBounce;
            }
            else
            {
                ApplyTargets(poseAngles ?? CachedAngles(currentPose), false);
                height = PoseHeight(currentPose);
            }
            // Schwerere Körper bewegen sich träger (Masse), leichtere schneller
            float omega = speed * Mathf.Pow(Mathf.Max(0.5f, massFactor), -0.35f);
            float k = 1f - Mathf.Exp(-omega * 0.8f * dt);

            UpdateSprings(dt);
            UpdateLocomotion(dt);
            UpdateJointDynamics(dt, omega);

            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] == null) continue;
                current[i] = Quaternion.Euler(curE[i]);
                joints[i].localRotation = Quaternion.Euler(curE[i] + reactAngle[i] + StepOffset(i) + IdleOffset(i));
            }
            UpdatePelvisHeight(k, height, lunge + extraLunge);
            ApplyMocap(dt);
            UpdateColors(dt);
        }

        // ================================================================== Motion Capture
        [Header("Motion Capture")]
        [Tooltip("Schläge und Tritte mit echten Bewegungen (CMU-Aufnahmen) statt Schlüsselbildern, wo vorhanden")]
        public bool useMocap = true;
        [Tooltip("Beinlänge der Figur (Hüfte bis Knöchel) für die Beckenbewegung aus der Aufnahme")]
        public float mocapLegLength = 0.82f;

        MocapClip mocap, mocapLast;
        float mocapT, mocapLastT, mocapWeight;
        readonly Vector3[] mocapBones = new Vector3[MocapClip.Bones];

        /// <summary>
        /// Motion-Capture-Clip abspielen (jedes Frame aufrufen, null = keiner). t wie bei PlayClip:
        /// 0 → 1 Beginn bis Treffer, 1 → 2 zurück. Die Bewegung wird weich über die Schlüsselbilder geblendet.
        /// </summary>
        public void SetMocap(MocapClip c, float t)
        {
            mocap = useMocap ? c : null;
            mocapT = t;
            if (mocap != null) { mocapLast = mocap; mocapLastT = t; }
        }

        public bool IsPlayingMocap => mocapWeight > 0.01f;

        static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void ApplyMocap(float dt)
        {
            // Gewicht: einblenden am Anfang, ausblenden beim Zurückziehen; bricht die Technik ab, kurz ausblenden
            float want = 0f;
            if (mocap != null)
                want = Smooth01(mocapT / 0.18f) * (1f - Smooth01((mocapT - 1.45f) / 0.55f));
            float rate = mocap != null ? 30f : 7f;
            mocapWeight = Mathf.MoveTowards(mocapWeight, want, rate * dt);
            if (mocapWeight <= 0.001f || mocapLast == null || joints == null) return;

            mocapLast.Sample(mocap != null ? mocapT : mocapLastT, mocapBones, out Vector3 hips);
            var b = mocapBones;
            float w = mocapWeight;

            Quaternion pelvisQ = Basis(b[MocapClip.PelR], b[MocapClip.PelU]);
            Quaternion chestQ = Basis(b[MocapClip.ChR], b[MocapClip.ChU]);
            Quaternion spineL = Quaternion.Inverse(pelvisQ) * chestQ;
            Quaternion headL = Quaternion.FromToRotation(Vector3.up, Quaternion.Inverse(chestQ) * b[MocapClip.Head]);

            Quaternion shL = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(chestQ) * b[MocapClip.UaL]);
            Quaternion elL = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(chestQ * shL) * b[MocapClip.FaL]);
            Quaternion shR = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(chestQ) * b[MocapClip.UaR]);
            Quaternion elR = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(chestQ * shR) * b[MocapClip.FaR]);

            Quaternion hipLq = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(pelvisQ) * b[MocapClip.ThL]);
            Quaternion knLq = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(pelvisQ * hipLq) * b[MocapClip.ShL]);
            Quaternion anLq = Quaternion.FromToRotation(Vector3.forward, Quaternion.Inverse(pelvisQ * hipLq * knLq) * b[MocapClip.FtL]);
            Quaternion hipRq = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(pelvisQ) * b[MocapClip.ThR]);
            Quaternion knRq = Quaternion.FromToRotation(Vector3.down, Quaternion.Inverse(pelvisQ * hipRq) * b[MocapClip.ShR]);
            Quaternion anRq = Quaternion.FromToRotation(Vector3.forward, Quaternion.Inverse(pelvisQ * hipRq * knRq) * b[MocapClip.FtR]);

            Blend(J_PELVIS, pelvisQ, w); Blend(J_SPINE, spineL, w); Blend(J_NECK, Quaternion.identity, w); Blend(J_HEAD, headL, w);
            Blend(J_SHL, shL, w); Blend(J_ELL, elL, w); Blend(J_SHR, shR, w); Blend(J_ELR, elR, w);
            Blend(12, Quaternion.identity, w); Blend(13, Quaternion.identity, w);
            Blend(J_HIPL, hipLq, w); Blend(J_KNL, knLq, w); Blend(14, anLq, w);
            Blend(J_HIPR, hipRq, w); Blend(J_KNR, knRq, w); Blend(15, anRq, w);

            // Becken: Höhe relativ zur Stellung, Schritt vor/zur Seite aus der Aufnahme (plus Treffer-Reaktion)
            if (pelvis != null)
            {
                var p = new Vector3(hips.x * mocapLegLength + pelvisShift.x,
                                    basePelvisY * hips.y + Mathf.Min(0f, pelvisShift.y),
                                    hips.z * mocapLegLength + pelvisShift.z + 0.5f * smoothedLunge);
                pelvis.localPosition = Vector3.Lerp(pelvis.localPosition, p, w);
            }
        }

        /// <summary>Drehung aus "rechts"- und "oben"-Richtung (x und y der Körperachse).</summary>
        static Quaternion Basis(Vector3 right, Vector3 up)
        {
            up.Normalize();
            right = Vector3.ProjectOnPlane(right, up);
            if (right.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.LookRotation(Vector3.Cross(right.normalized, up), up);
        }

        void Blend(int i, Quaternion mocapLocal, float w)
        {
            if (i >= joints.Length || joints[i] == null) return;
            // Treffer-Reaktion bleibt auch während der Aufnahme sichtbar
            var withReaction = mocapLocal * Quaternion.Euler(reactAngle[i]);
            joints[i].localRotation = Quaternion.Slerp(joints[i].localRotation, withReaction, w);
        }

        // ================================================================== Organische Bewegung
        [Header("Organische Bewegung")]
        [Tooltip("Dämpfung der Gelenkfedern (1 = kein Überschwingen, kleiner = mehr Nachschwingen)")]
        [Range(0.4f, 1f)] public float jointDamping = 0.72f;
        [Tooltip("Masse relativ zur kleineren Person (wird von ArenaView gesetzt): schwerer = träger")]
        public float massFactor = 1f;

        Vector3[] tgtE, curE, velE;
        float idlePhase, extraLunge, smoothedLunge, weightShift;

        // Steifigkeit pro Gelenk: Rumpf und Becken schwer und träge, Unterarme und Unterschenkel schnell
        // spine, head, shL, elL, shR, elR, hipL, knL, hipR, knR, pelvis, neck, wristL, wristR, ankleL, ankleR
        static readonly float[] JointFreq = { 0.8f, 0.7f, 1f, 1.15f, 1f, 1.15f, 0.95f, 1.05f, 0.95f, 1.05f, 0.75f, 0.7f, 1.1f, 1.1f, 1f, 1f };

        /// <summary>
        /// Jedes Gelenk folgt seinem Ziel wie ein gedämpfter Muskel (Feder-Dämpfer 2. Ordnung):
        /// es beschleunigt, bremst ab und schwingt leicht nach – statt linear und steif hinüberzugleiten.
        /// </summary>
        void UpdateJointDynamics(float dt, float omega)
        {
            if (tgtE == null) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(omega * 1.2f * dt / 0.25f), 1, 8);
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
                for (int i = 0; i < joints.Length; i++)
                {
                    float w = omega * JointFreq[i];
                    Vector3 err = new Vector3(Mathf.DeltaAngle(curE[i].x, tgtE[i].x), Mathf.DeltaAngle(curE[i].y, tgtE[i].y), Mathf.DeltaAngle(curE[i].z, tgtE[i].z));
                    velE[i] += (w * w * err - 2f * jointDamping * w * velE[i]) * h;
                    curE[i] += velE[i] * h;
                }
        }

        /// <summary>Atmung und leichtes Wippen im Stand – ein Mensch steht nie ganz still.</summary>
        Vector3 IdleOffset(int i)
        {
            float t = Time.time + idlePhase;
            float breath = Mathf.Sin(t * 1.7f);
            switch (i)
            {
                case J_SPINE: return new Vector3(breath * 1.2f, Mathf.Sin(t * 0.7f) * 1.5f, 0f);
                case J_HEAD: return new Vector3(-breath * 0.8f, Mathf.Sin(t * 0.5f) * 2f, 0f);
                case J_SHL: return new Vector3(0f, 0f, breath * 1f);
                case J_SHR: return new Vector3(0f, 0f, -breath * 1f);
                default: return Vector3.zero;
            }
        }

        /// <summary>Zusätzlicher Ausfallschritt (m), damit ein Schlag/Tritt den Gegner wirklich erreicht (von ArenaView).</summary>
        public void SetExtraLunge(float meters) => extraLunge = meters;

        /// <summary>Gliedmassen und Rumpf dünner (&lt; 1) oder kräftiger (&gt; 1) machen, ohne die Figur zu verzerren.</summary>
        public void SetThickness(float factor)
        {
            if (Mathf.Approximately(factor, thickness)) return;
            thickness = factor;
            foreach (var list in new[] { partArmL, partArmR, partLegL, partLegR, partTorso })
                foreach (var r in list)
                {
                    if (r == null) continue;
                    var tr = r.transform;
                    if (!baseScales.TryGetValue(tr, out var b)) { b = tr.localScale; baseScales[tr] = b; }
                    tr.localScale = new Vector3(b.x * factor, b.y, b.z * factor);
                }
        }
        float thickness = 1f;
        readonly Dictionary<Transform, Vector3> baseScales = new Dictionary<Transform, Vector3>();

        /// <summary>
        /// Ausweichen: Kopf und Oberkörper rollen seitlich bzw. nach hinten weg, kleiner Schritt zurück.
        /// worldDir = Richtung des Angriffs (vom Angreifer zum Ziel). block = Arme fangen ab statt ausweichen.
        /// </summary>
        public void Evade(Vector3 worldDir, float side, bool block)
        {
            if (joints == null) CacheJoints();
            Vector3 d = transform.InverseTransformDirection(worldDir.normalized);
            float back = -d.z;
            if (block)
            {
                reactVel[J_SHL] += new Vector3(-350f, 0f, 120f);
                reactVel[J_SHR] += new Vector3(-350f, 0f, -120f);
                reactVel[J_ELL] += new Vector3(-250f, 0f, 0f);
                reactVel[J_ELR] += new Vector3(-250f, 0f, 0f);
                reactVel[J_HEAD] += new Vector3(250f, 0f, 0f);
                reactVel[J_SPINE] += new Vector3(120f, 0f, 0f);
                pelvisShiftVel += new Vector3(0f, -0.4f, -back * 0.4f);
                return;
            }
            // Slip: Oberkörper und Kopf seitlich weg, Knie beugen leicht, Gewicht nach hinten
            reactVel[J_SPINE] += new Vector3(-back * 200f, side * 150f, side * 420f);
            reactVel[J_HEAD] += new Vector3(-back * 150f, 0f, side * 300f);
            reactVel[J_KNL] += new Vector3(250f, 0f, 0f);
            reactVel[J_KNR] += new Vector3(250f, 0f, 0f);
            pelvisShiftVel += new Vector3(-side * 0.6f, -0.6f, -back * 0.9f);
        }

        /// <summary>Daneben geschlagen: der Schwung zieht nach vorne, kurz aus dem Gleichgewicht.</summary>
        public void Overreach(float amount)
        {
            if (joints == null) CacheJoints();
            reactVel[J_SPINE] += new Vector3(260f, 0f, 0f) * amount;
            reactVel[J_HEAD] += new Vector3(120f, 0f, 0f) * amount;
            pelvisShiftVel += new Vector3(0f, -0.3f, 1.1f) * amount;
        }

        void UpdatePelvisHeight(float k, float h, float lunge)
        {
            if (pelvis == null) return;
            basePelvisY = Mathf.Lerp(basePelvisY, h, k);
            smoothedLunge = Mathf.Lerp(smoothedLunge, lunge, k);

            // Gewichtsverlagerung: hebt ein Bein ab (Tritt, Knie), wandert das Becken über den Standfuss
            float shift = 0f;
            if (IsStandingPose && curE != null)
            {
                float liftL = Mathf.Clamp01((Mathf.Max(-curE[J_HIPL].x, Mathf.Abs(curE[J_HIPL].z)) - 35f) / 55f);
                float liftR = Mathf.Clamp01((Mathf.Max(-curE[J_HIPR].x, Mathf.Abs(curE[J_HIPR].z)) - 35f) / 55f);
                shift = (liftL - liftR) * 0.075f;
            }
            weightShift = Mathf.Lerp(weightShift, shift, k);

            float bob = IsStandingPose ? -Mathf.Abs(Mathf.Sin(stepPhase)) * 0.04f * stepAmount : 0f;
            float sway = IsStandingPose ? Mathf.Sin((Time.time + idlePhase) * 0.9f) * 0.008f : 0f;
            pelvis.localPosition = new Vector3(pelvisShift.x + weightShift + sway,
                                               basePelvisY + Mathf.Min(0f, pelvisShift.y) + bob,
                                               pelvisShift.z + smoothedLunge);
        }

        void Awake()
        {
            // Szene wurde mit einer älteren Version gebaut → Körper neu aufbauen (mehr Gelenke, Körperteile)
            if (Application.isPlaying && pelvis != null && neck == null && bodyMaterial != null)
            {
                var joint = new Material(bodyMaterial); joint.color = new Color(0.15f, 0.15f, 0.18f);
                Build(bodyMaterial, new Material(bodyMaterial), joint);
            }
            if (pelvis != null) CacheJoints();
            if (joints != null) SetPose(Pose.Idle, true);
        }
    }
}
