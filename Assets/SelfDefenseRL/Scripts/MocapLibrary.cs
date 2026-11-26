using System;
using System.Collections.Generic;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// Ein Motion-Capture-Ausschnitt (ein Schlag oder Tritt eines echten Menschen, CMU-Datenbank).
    /// Pro Bild gespeichert: Richtung jedes Knochens im Körper-Koordinatensystem (x rechts, y oben, z zum Ziel)
    /// und die Lage des Beckens. Erzeugt von tools/kalibrierung/mocap_clips.py.
    /// </summary>
    public class MocapClip
    {
        public string Name, Source;
        public float Fps, Onset, Impact, End;
        public int FrameCount;
        float[] data;
        int perFrame;
        Vector3 footRestL, footRestR; // Fussrichtung im Stand (Knöchel → Zehen zeigt leicht nach unten)

        // Reihenfolge der Knochen (wie im Python-Skript)
        public const int PelR = 0, PelU = 1, ChR = 2, ChU = 3, Head = 4, UaL = 5, FaL = 6, UaR = 7, FaR = 8,
                         ThL = 9, ShL = 10, FtL = 11, ThR = 12, ShR = 13, FtR = 14, Bones = 15;

        public MocapClip(string name, string source, float fps, float onset, float impact, float end, float[] frames, int perFrame)
        {
            Name = name; Source = source; Fps = fps; Onset = onset; Impact = impact; End = end;
            data = frames; this.perFrame = perFrame;
            FrameCount = frames.Length / perFrame;
            footRestL = Bone(Mathf.FloorToInt(onset), FtL);
            footRestR = Bone(Mathf.FloorToInt(onset), FtR);
        }

        Vector3 Bone(int f, int b)
        {
            f = Mathf.Clamp(f, 0, FrameCount - 1);
            int i = f * perFrame + b * 3;
            return new Vector3(data[i], data[i + 1], data[i + 2]);
        }

        Vector3 Hips(int f)
        {
            f = Mathf.Clamp(f, 0, FrameCount - 1);
            int i = f * perFrame + Bones * 3;
            return new Vector3(data[i], data[i + 1], data[i + 2]);
        }

        /// <summary>Clip-Zeit wie bei den Schlüsselbildern: 0 → 1 Beginn bis Treffer, 1 → 2 Treffer bis zurück.</summary>
        public float FrameAt(float t)
        {
            if (t <= 1f) return Mathf.Lerp(Onset, Impact, Mathf.Max(0f, t));
            return Mathf.Lerp(Impact, End, Mathf.Min(1f, t - 1f));
        }

        /// <summary>Knochenrichtungen und Becken zum Zeitpunkt t (zwischen zwei Bildern interpoliert).</summary>
        public void Sample(float t, Vector3[] bones, out Vector3 hips)
        {
            float f = FrameAt(t);
            int f0 = Mathf.FloorToInt(f);
            float u = f - f0;
            for (int b = 0; b < Bones; b++)
            {
                Vector3 v = Vector3.Lerp(Bone(f0, b), Bone(f0 + 1, b), u);
                bones[b] = v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.up;
            }
            // Fuss: Neigung im Stand abziehen, damit der Fuss der Figur flach auf dem Boden steht
            bones[FtL] = Flatten(bones[FtL], footRestL);
            bones[FtR] = Flatten(bones[FtR], footRestR);
            hips = Vector3.Lerp(Hips(f0), Hips(f0 + 1), u);
        }

        static Vector3 Flatten(Vector3 foot, Vector3 rest)
        {
            var flat = new Vector3(rest.x, 0f, rest.z);
            if (flat.sqrMagnitude < 1e-4f) return foot;
            return Quaternion.FromToRotation(rest, flat.normalized) * foot;
        }
    }

    /// <summary>Lädt die Motion-Capture-Clips (Resources/Mocap/clips.json) und ordnet sie den Techniken zu.</summary>
    public static class MocapLibrary
    {
        [Serializable] class ClipData { public string name, source; public float fps, onset, impact, end; public float[] frames; }
        [Serializable] class FileData { public int perFrame; public ClipData[] clips; }

        static Dictionary<string, MocapClip> clips;

        public static int Count { get { Load(); return clips.Count; } }

        static void Load()
        {
            if (clips != null) return;
            clips = new Dictionary<string, MocapClip>();
            var asset = Resources.Load<TextAsset>("Mocap/clips");
            if (asset == null) { Debug.LogWarning("[SelfDefenseRL] Mocap/clips.json fehlt – Animationen nur aus Schlüsselbildern."); return; }
            var file = JsonUtility.FromJson<FileData>(asset.text);
            if (file == null || file.clips == null) return;
            foreach (var c in file.clips)
                clips[c.name] = new MocapClip(c.name, c.source, c.fps, c.onset, c.impact, c.end, c.frames, file.perFrame);
        }

        public static MocapClip Get(string name)
        {
            Load();
            return name != null && clips.TryGetValue(name, out var c) ? c : null;
        }

        /// <summary>
        /// Clip für eine Technik der kleineren Person (im Stand). null = es gibt keine passende Aufnahme,
        /// dann laufen die Schlüsselbilder aus TechniqueAnimations.
        /// </summary>
        public static MocapClip ForDefender(string technique, Style style)
        {
            switch (technique)
            {
                case "JabCross":
                case "ReversePunch": return Get("Punch_R");
                case "PalmStrike":
                case "FaceStrike": return Get("Punch_R2");
                case "EyePoke": return Get("Punch_L");
                case "FrontKick": return Get(style == Style.MuayThai ? "FrontKick_L" : "FrontKick_R"); // Teep mit dem Führbein
                case "SideKick": return Get("SideKick_R");
                // Low Kick und Tritt in die Leiste: Die freien Aufnahmen treten auf Brust-/Kopfhöhe → Schlüsselbilder.
                // Ellbogen, Knie, Würfe, Befreiungen, Boden: keine freie Aufnahme vorhanden → Schlüsselbilder.
                default: return null;
            }
        }

        /// <summary>Clip für einen Schlag der grösseren Person (Boxer-Aufnahmen). Im Griff oder im Mount: null.</summary>
        public static MocapClip ForAttacker(string clipName)
        {
            switch (clipName)
            {
                case "Att_Jab": return Get("Att_Jab");
                case "Att_Cross": return Get("Att_Cross");
                case "Att_Uppercut": return Get("Att_Cross2");
                case "Att_Haymaker": return Get("Att_Hook");
                default: return null;
            }
        }
    }
}
