using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// Legt eine realistische MakeHuman-Figur (Humanoid-FBX) über eine <see cref="HumanoidFigure"/>.
    /// Die Klötzchen-Figur bewegt sich weiter wie bisher (Posen, Techniken, Mocap, Treffer-Physik),
    /// wird aber ausgeblendet; die MakeHuman-Knochen übernehmen jedes Frame ihre Gelenk-Drehungen.
    /// Wird über das Menü "SelfDefenseRL > MakeHuman" eingerichtet.
    /// </summary>
    [DefaultExecutionOrder(1000)] // nach HumanoidFigure.Update und ArenaView.LateUpdate
    [RequireComponent(typeof(HumanoidFigure))]
    public class MakeHumanSkin : MonoBehaviour
    {
        [Tooltip("Wurzel der eingesetzten MakeHuman-Figur")]
        public Transform model;

        [Header("Knochen der MakeHuman-Figur (werden automatisch zugewiesen)")]
        public Transform hips;
        public Transform spine, neck, head;
        public Transform upperArmL, lowerArmL, handL, upperArmR, lowerArmR, handR;
        public Transform upperLegL, lowerLegL, footL, upperLegR, lowerLegR, footR;

        [Header("Darstellung")]
        [Tooltip("Farbigen Teamring am Boden weiter anzeigen")]
        public bool showTeamRing = true;

        // Grundhaltung der MakeHuman-Figur, wie sie importiert wurde (vom Editor-Menü gespeichert)
        [SerializeField, HideInInspector] Transform[] bindBones;
        [SerializeField, HideInInspector] Vector3[] bindPositions;
        [SerializeField, HideInInspector] Quaternion[] bindRotations;

        HumanoidFigure figure;
        Transform[] skinBones;
        Transform[] figureJoints;
        Quaternion[] offsets;
        Vector3 hipsInPelvis;
        bool ready;

        public bool IsReady => ready;

        void Start()
        {
            Init();
        }

        void LateUpdate()
        {
            if (ready) ApplyPose();
        }

        /// <summary>Überträgt die aktuelle Haltung der Klötzchen-Figur auf die MakeHuman-Knochen.</summary>
        public void ApplyPose()
        {
            if (!ready) return;
            hips.position = figure.pelvis.TransformPoint(hipsInPelvis);
            for (int i = 0; i < skinBones.Length; i++)
                skinBones[i].rotation = figureJoints[i].rotation * offsets[i];
        }

        /// <summary>
        /// Richtet die Zuordnung ein: beide Figuren in dieselbe Grundhaltung bringen (aufrecht, Arme hängen)
        /// und pro Knochen den Drehungs-Unterschied merken.
        /// </summary>
        public bool Init()
        {
            ready = false;
            figure = GetComponent<HumanoidFigure>();
            if (figure == null || figure.pelvis == null || model == null || hips == null)
                return false;

            BuildPairs();
            RestoreBindPose();

            // Klötzchen-Figur kurz in die Grundhaltung (alle Gelenke gerade) stellen
            var all = FigureJoints();
            var savedRot = new Quaternion[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                savedRot[i] = all[i].localRotation;
                all[i].localRotation = Quaternion.identity;
            }

            AlignToRest();

            offsets = new Quaternion[skinBones.Length];
            for (int i = 0; i < skinBones.Length; i++)
                offsets[i] = Quaternion.Inverse(figureJoints[i].rotation) * skinBones[i].rotation;
            hipsInPelvis = figure.pelvis.InverseTransformPoint(hips.position);

            for (int i = 0; i < all.Length; i++)
                if (all[i] != null) all[i].localRotation = savedRot[i];

            SetFigureVisible(false);
            ready = true;
            return true;
        }

        /// <summary>Speichert die aktuelle Haltung der MakeHuman-Figur als Grundhaltung (vom Editor-Menü).</summary>
        public void CaptureBindPose()
        {
            if (model == null) return;
            bindBones = model.GetComponentsInChildren<Transform>(true);
            bindPositions = new Vector3[bindBones.Length];
            bindRotations = new Quaternion[bindBones.Length];
            for (int i = 0; i < bindBones.Length; i++)
            {
                bindPositions[i] = bindBones[i].localPosition;
                bindRotations[i] = bindBones[i].localRotation;
            }
        }

        void RestoreBindPose()
        {
            if (bindBones == null) return;
            for (int i = 0; i < bindBones.Length; i++)
            {
                if (bindBones[i] == null) continue;
                bindBones[i].localPosition = bindPositions[i];
                bindBones[i].localRotation = bindRotations[i];
            }
        }

        /// <summary>Klötzchen-Körper ein- oder ausblenden (Teamring bleibt auf Wunsch sichtbar).</summary>
        public void SetFigureVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (model != null && r.transform.IsChildOf(model)) continue;
                if (r.gameObject.name == "TeamRing") { r.enabled = visible || showTeamRing; continue; }
                r.enabled = visible;
            }
        }

        // Paare MakeHuman-Knochen ↔ Gelenk der Klötzchen-Figur, Eltern vor Kindern
        void BuildPairs()
        {
            var f = figure;
            var bones = new[] { hips, spine, neck, head,
                                upperArmL, lowerArmL, handL, upperArmR, lowerArmR, handR,
                                upperLegL, lowerLegL, footL, upperLegR, lowerLegR, footR };
            var joints = new[] { f.pelvis, f.spine, f.neck, f.head,
                                 f.shoulderL, f.elbowL, f.wristL, f.shoulderR, f.elbowR, f.wristR,
                                 f.hipL, f.kneeL, f.ankleL, f.hipR, f.kneeR, f.ankleR };
            int n = 0;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null && joints[i] != null) n++;
            skinBones = new Transform[n];
            figureJoints = new Transform[n];
            n = 0;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null || joints[i] == null) continue;
                skinBones[n] = bones[i];
                figureJoints[n] = joints[i];
                n++;
            }
        }

        Transform[] FigureJoints()
        {
            var f = figure;
            return new[] { f.pelvis, f.spine, f.neck, f.head, f.shoulderL, f.elbowL, f.wristL, f.shoulderR, f.elbowR, f.wristR,
                           f.hipL, f.kneeL, f.ankleL, f.hipR, f.kneeR, f.ankleR };
        }

        /// <summary>MakeHuman-Figur über die Klötzchen-Figur schieben und Arme/Beine in deren Richtung drehen (T-/A-Pose → Arme hängen).</summary>
        void AlignToRest()
        {
            var f = figure;
            if (upperLegL != null && upperLegR != null && f.hipL != null && f.hipR != null)
            {
                Vector3 skinMid = (upperLegL.position + upperLegR.position) * 0.5f;
                Vector3 figMid = (f.hipL.position + f.hipR.position) * 0.5f;
                model.position += figMid - skinMid;
            }
            Aim(upperArmL, lowerArmL, f.shoulderL, f.elbowL);
            Aim(lowerArmL, handL, f.elbowL, f.wristL);
            Aim(upperArmR, lowerArmR, f.shoulderR, f.elbowR);
            Aim(lowerArmR, handR, f.elbowR, f.wristR);
            Aim(upperLegL, lowerLegL, f.hipL, f.kneeL);
            Aim(lowerLegL, footL, f.kneeL, f.ankleL);
            Aim(upperLegR, lowerLegR, f.hipR, f.kneeR);
            Aim(lowerLegR, footR, f.kneeR, f.ankleR);
        }

        static void Aim(Transform bone, Transform child, Transform joint, Transform jointChild)
        {
            if (bone == null || child == null || joint == null || jointChild == null) return;
            Vector3 from = child.position - bone.position;
            Vector3 to = jointChild.position - joint.position;
            if (from.sqrMagnitude < 1e-8f || to.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
        }
    }
}
