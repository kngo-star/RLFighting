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
        static List<string> competition;

        /// <summary>
        /// Bewegungen aus Wettkampfvideos verwenden (Resources/Mocap/clips_wettkampf.json, erzeugt von
        /// tools/kalibrierung/video_clips.py). Die Datei gibt es nur lokal, sie ist nicht im Repo.
        /// </summary>
        public static bool UseCompetitionClips = true;

        public static int Count { get { Load(); return clips.Count; } }

        /// <summary>Namen der lokal geladenen Wettkampf-Clips (Video_…), leer, wenn es die Datei nicht gibt.</summary>
        public static IList<string> CompetitionClips { get { Load(); return competition; } }

        static void Load()
        {
            if (clips != null) return;
            clips = new Dictionary<string, MocapClip>();
            competition = new List<string>();
            var asset = Resources.Load<TextAsset>("Mocap/clips");
            if (asset == null) Debug.LogWarning("[SelfDefenseRL] Mocap/clips.json fehlt – Animationen nur aus Schlüsselbildern.");
            else AddFile(asset.text, null);

            // Nur lokal: Bewegungen aus Wettkampfvideos (nicht im Repo, siehe docs/KALIBRIERUNG.md)
            var local = Resources.Load<TextAsset>("Mocap/clips_wettkampf");
            if (local != null)
            {
                AddFile(local.text, competition);
                Debug.Log($"[SelfDefenseRL] {competition.Count} Bewegungen aus Wettkampfvideos geladen (Mocap/clips_wettkampf.json, nur lokal).");
            }
        }

        static void AddFile(string json, List<string> names)
        {
            var file = JsonUtility.FromJson<FileData>(json);
            if (file == null || file.clips == null) return;
            if (names != null && file.perFrame != (MocapClip.Bones + 1) * 3)
            {
                Debug.LogWarning("[SelfDefenseRL] Mocap/clips_wettkampf.json hat ein anderes Format – nicht geladen.");
                return;
            }
            foreach (var c in file.clips)
            {
                if (c.frames == null || c.frames.Length < file.perFrame) continue;
                clips[c.name] = new MocapClip(c.name, c.source, c.fps, c.onset, c.impact, c.end, c.frames, file.perFrame);
                if (names != null && !names.Contains(c.name)) names.Add(c.name);
            }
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
            // Wettkampfvideo (nur lokal): zuerst die Aufnahme für genau diesen Stil, sonst die für alle Stile
            if (UseCompetitionClips)
            {
                var video = First(Get("Video_" + technique + "_" + style), Get("Video_" + technique));
                if (video != null) return video;
            }
            bool karate = style == Style.Karate || style == Style.Taekwondo;
            switch (technique)
            {
                case "JabCross": return Get("Punch_R");
                // Gyaku-Zuki eines Kyokushin-Karateka (Szczęsna et al. 2021), ohne Aufnahme: CMU-Schlag
                case "ReversePunch": return First(Get("Karate_GyakuZuki_R"), Get("Punch_R"));
                case "PalmStrike":
                case "FaceStrike":
                case "ThroatStrike": return Get("Punch_R2");
                case "EyePoke": return Get("Punch_L");
                case "FrontKick":
                    if (style == Style.MuayThai) return Get("FrontKick_L");               // Teep mit dem Führbein
                    return First(karate ? Get("Karate_MaeGeri_R") : null, Get("FrontKick_R"));
                case "SideKick": return Get("SideKick_R");
                // Low Kick: Kyokushin Mawashi-Geri gedan (Muay Thai behält den eigenen Schlüsselbild-Tritt mit Armschwung)
                case "RoundKickThigh": return style == Style.MuayThai ? null : Get("Karate_MawashiGedan_R");
                case "RoundKickHead": return Get("Karate_MawashiJodan_R");
                case "SpinningBackKick": return Get("Karate_UshiroMawashi_R");
                // Tritt in die Leiste: die freien Aufnahmen treten zu hoch → Schlüsselbilder.
                // Haken, Ellbogen, Knie, Würfe, Befreiungen, Boden: keine freie Aufnahme vorhanden → Schlüsselbilder.
                default: return null;
            }
        }

        static MocapClip First(MocapClip a, MocapClip b) => a != null ? a : b;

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
