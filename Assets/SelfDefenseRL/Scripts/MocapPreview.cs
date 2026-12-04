using System.Collections.Generic;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// Mocap-Vorschau (Knopf "Mocap" bzw. Taste M im Dashboard): zeigt alle Motion-Capture-Bewegungen nacheinander
    /// an Kopien der beiden Figuren, ohne Simulation. Gut für die Präsentation und zum Prüfen der Animationen.
    /// Die echten Figuren der Arena werden solange ausgeblendet; die Simulation läuft im Hintergrund weiter.
    /// </summary>
    public class MocapPreview : MonoBehaviour
    {
        struct Item { public string clip, label; public bool attacker; }

        static readonly Item[] Items =
        {
            new Item { clip = "Punch_R",     label = "Kleinere Person: gerader Schlag, hintere Hand (CMU 144, Frau)" },
            new Item { clip = "Punch_L",     label = "Kleinere Person: gerader Schlag, Führhand (CMU 144, Frau)" },
            new Item { clip = "Punch_R2",    label = "Kleinere Person: Handballen / Schlag ins Gesicht (CMU 144, Frau)" },
            new Item { clip = "FrontKick_R", label = "Kleinere Person: Frontaltritt (CMU 144, Frau)" },
            new Item { clip = "FrontKick_L", label = "Kleinere Person: Teep mit dem Führbein (CMU 144, Frau)" },
            new Item { clip = "SideKick_R",  label = "Kleinere Person: Seitwärtstritt Yoko-Geri (CMU 135, Karate)" },
            new Item { clip = "Karate_GyakuZuki_R",     label = "Kleinere Person: Gyaku-Zuki (Kyokushin-Karate, Szczęsna et al. 2021)" },
            new Item { clip = "Karate_MaeGeri_R",       label = "Kleinere Person: Mae-Geri (Kyokushin-Karate)" },
            new Item { clip = "Karate_MawashiGedan_R",  label = "Kleinere Person: Mawashi-Geri gedan / Low Kick (Kyokushin-Karate)" },
            new Item { clip = "Karate_MawashiJodan_R",  label = "Kleinere Person: Mawashi-Geri jodan / High Kick (Kyokushin-Karate)" },
            new Item { clip = "Karate_UshiroMawashi_R", label = "Kleinere Person: Ushiro-Mawashi-Geri / Drehtritt (Kyokushin-Karate)" },
            new Item { clip = "Att_Jab",     label = "Grössere Person: Jab (CMU 14, Boxer)", attacker = true },
            new Item { clip = "Att_Cross",   label = "Grössere Person: Cross (CMU 14, Boxer)", attacker = true },
            new Item { clip = "Att_Hook",    label = "Grössere Person: Schlag rechts (CMU 13, Boxer)", attacker = true },
        };

        public static MocapPreview Active { get; private set; }
        public static float Speed = 0.35f;   // Zeitlupe

        Item[] items = Items;   // feste Liste plus lokale Wettkampf-Clips (siehe BuildItems)
        ArenaView view;
        HumanoidFigure def, att, origDef, origAtt;
        int index;
        float t, pause;
        readonly List<GameObject> hidden = new List<GameObject>();

        /// <summary>Feste Liste plus Bewegungen aus Wettkampfvideos, falls lokal vorhanden (MocapLibrary.CompetitionClips).</summary>
        static Item[] BuildItems()
        {
            var list = new List<Item>(Items);
            foreach (var name in MocapLibrary.CompetitionClips)
                list.Add(new Item { clip = name, label = "Kleinere Person: " + name + " (Wettkampfvideo, nur lokal)" });
            return list.ToArray();
        }

        /// <summary>Vorschau für die gewählte Arena ein- oder ausschalten.</summary>
        public static void Toggle(ArenaView v)
        {
            if (Active != null) { Destroy(Active.gameObject); return; }
            if (v == null || v.defender == null || v.attacker == null) return;
            var go = new GameObject("MocapPreview");
            var p = go.AddComponent<MocapPreview>();
            p.Setup(v);
        }

        void Setup(ArenaView v)
        {
            Active = this;
            view = v;
            items = BuildItems();
            def = Clone(v.defender, new Vector3(0f, 0f, -0.75f), 0f);
            att = Clone(v.attacker, new Vector3(0f, 0f, 0.75f), 180f);
            att.transform.localScale = new Vector3(1.12f, 1.07f, 1.12f);
            origDef = v.defender; origAtt = v.attacker;
            foreach (var f in new[] { v.defender, v.attacker })
            {
                hidden.Add(f.gameObject);
                f.gameObject.SetActive(false);
            }
            // Arena-Darstellung anhalten; die Kamera folgt jetzt den Kopien
            v.enabled = false;
            v.defender = def; v.attacker = att;
        }

        HumanoidFigure Clone(HumanoidFigure src, Vector3 offset, float yaw)
        {
            var go = Instantiate(src.gameObject, src.transform.parent);
            go.name = src.name + " (Mocap-Vorschau)";
            go.transform.localPosition = offset;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = src.transform.localScale;
            var f = go.GetComponent<HumanoidFigure>();
            f.SetDamage(new float[CombatSimulation.PartCount]);
            return f;
        }

        void Update()
        {
            if (def == null || att == null) { Destroy(gameObject); return; }
            var item = items[index];
            var clip = MocapLibrary.Get(item.clip);
            float dur = clip != null ? Mathf.Max(0.1f, (clip.End - clip.Onset) / Mathf.Max(1f, clip.Fps)) : 1f;
            float dt = Time.unscaledDeltaTime * Speed;

            if (pause > 0f) pause -= Time.unscaledDeltaTime;
            else
            {
                t += 2f * dt / dur;
                if (t > 2.2f) { t = 0f; pause = 0.6f; index = (index + 1) % items.Length; }
            }

            var stance = TechniqueAnimations.GetStance(Style.Kickboxing);
            def.SetStance(stance.A, stance.Drop, stance.Bounce);
            def.SetPose(Pose.Guard);
            var aStance = TechniqueAnimations.AttackerStance;
            att.SetStance(aStance.A, aStance.Drop, aStance.Bounce);
            att.SetPose(Pose.Guard);
            float tt = pause > 0f ? 0f : t;
            def.SetMocap(item.attacker ? null : clip, tt);
            att.SetMocap(item.attacker ? clip : null, tt);
        }

        void OnGUI()
        {
            if (def == null) return;
            var item = items[index];
            var clip = MocapLibrary.Get(item.clip);
            string phase = pause > 0f ? "" : (t < 1f ? "Ausholen → Treffer" : "zurück in die Stellung");
            var r = new Rect(Screen.width * 0.5f - 300f, Screen.height - 86f, 600f, 70f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, wordWrap = true };
            GUI.Label(r, $"Mocap-Vorschau {index + 1}/{items.Length}: {item.label}\n" +
                         $"{phase}   ·   Zeitlupe {Speed:0.##}x   ·   {(clip != null ? clip.Source : "Clip fehlt")}\n" +
                         "Taste M oder Knopf „Mocap“ = beenden", st);
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
            foreach (var g in hidden) if (g != null) g.SetActive(true);
            if (view != null)
            {
                view.defender = origDef; view.attacker = origAtt;
                view.enabled = true;
            }
            if (def != null) Destroy(def.gameObject);
            if (att != null) Destroy(att.gameObject);
        }
    }
}
