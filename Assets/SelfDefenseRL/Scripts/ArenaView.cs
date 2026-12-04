using System.Collections.Generic;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// Zeigt den Zustand der Simulation mit zwei menschlichen Figuren an (nur Darstellung, keine Logik).
    /// Blau = kleinere Person, Rot = Angreifer (grösser und breiter je nach Masseverhältnis).
    /// </summary>
    public class ArenaView : MonoBehaviour
    {
        public DefenderAgent agent;

        /// <summary>Starker Treffer (für Kamera-Wackeln).</summary>
        public static event System.Action<ArenaView, float> StrongHit;
        public HumanoidFigure defender;
        public HumanoidFigure attacker;
        public TextMesh label;
        public LineRenderer gripLine;
        public float smoothing = 12f;
        [Tooltip("So lange (Sekunden Simulationszeit) bleibt eine Schlag-/Technik-Pose sichtbar")]
        public float poseHold = 0.3f;
        [Tooltip("Grösse der kleineren Person relativ zur Standardfigur (1.75 m)")]
        public float defenderScale = 0.92f;
        [Tooltip("Arme, Beine und Rumpf der kleineren Person schmaler als beim Angreifer (wirkt schwächer)")]
        public float defenderThickness = 0.82f;
        [Tooltip("Ausholzeit des Angreifers (s): so lange nach dem Entschluss trifft die Faust")]
        public float attackerWindup = 0.22f;
        [Tooltip("Zeiten aus Motion Capture verwenden (Ausholen/Zurückziehen, CMU-Aufnahmen, docs/KALIBRIERUNG.md). Aus = Werte oben.")]
        public bool mocapTiming = true;

        float AttackerWindup => mocapTiming ? CalibrationData.AttackerPunchToImpact : attackerWindup;
        float AttackerRecoil => mocapTiming ? CalibrationData.AttackerPunchRecoil : 0.33f;

        static readonly Color AttackerColor = new Color(0.8f, 0.18f, 0.18f);
        static readonly Color StunColor = new Color(0.85f, 0.3f, 1f);   // violett = benommen
        static readonly Color DownColor = new Color(0.45f, 0.45f, 0.45f);
        static readonly Color DefenderColor = new Color(0.2f, 0.45f, 0.95f);
        static readonly Color SuccessColor = new Color(0.3f, 0.9f, 1f); // türkis = geflohen

        float defenderYaw, attackerYaw;

        void Awake()
        {
        }

        // ------------------------------------------------------------------ Ergebnis am Ende einer Episode (nur Optik)
        [Tooltip("Tempo der Flucht-Animation am Ende einer Episode (m/s)")]
        public float fleeSpeed = 3f;
        bool fleeStarted;
        Vector3 fleeDir = Vector3.forward;
        TextMesh resultText;

        /// <summary>Wie weit die Figur in Fluchtrichtung rennen kann, bis eine Wand kommt (Raum aus der Simulation).</summary>
        static float FleeRoom(CombatSimulation s, Vector3 from, Vector3 dir)
        {
            const float margin = 0.35f;
            float best = 6f;
            if (dir.x > 1e-3f) best = Mathf.Min(best, (s.HalfX - margin - from.x) / dir.x);
            if (dir.x < -1e-3f) best = Mathf.Min(best, (-s.HalfX + margin - from.x) / dir.x);
            if (dir.z > 1e-3f) best = Mathf.Min(best, (s.HalfZ - margin - from.z) / dir.z);
            if (dir.z < -1e-3f) best = Mathf.Min(best, (-s.HalfZ + margin - from.z) / dir.z);
            return Mathf.Max(0f, best);
        }

        /// <summary>Grosse Schrift über der Arena: «Flucht geschafft!» oder «Nicht entkommen», solange die Demo-Pause läuft.</summary>
        void UpdateResultBanner(CombatSimulation s)
        {
            bool show = agent.EndPauseElapsed >= 0f && s.Done;
            if (resultText == null)
            {
                if (!show) return;
                var go = new GameObject("Ergebnis");
                go.transform.SetParent(transform, false);
                resultText = go.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null)
                {
                    resultText.font = font;
                    go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                }
                resultText.fontSize = 96;
                resultText.characterSize = 0.045f;
                resultText.anchor = TextAnchor.MiddleCenter;
                resultText.alignment = TextAlignment.Center;
                resultText.fontStyle = FontStyle.Bold;
            }
            if (resultText.gameObject.activeSelf != show) resultText.gameObject.SetActive(show);
            if (!show) return;

            resultText.text = ResultHeadline(s) + "\n<size=48>" + ResultDetail(s) + "</size>";
            resultText.color = s.Success ? new Color(0.35f, 0.95f, 0.5f) : new Color(1f, 0.42f, 0.38f);
            // kurz grösser werden lassen, dann ruhig stehen
            float pop = 1f + 0.25f * Mathf.Exp(-6f * agent.EndPauseElapsed);
            resultText.transform.localScale = Vector3.one * pop;
            resultText.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            var cam = Camera.main;
            if (cam) resultText.transform.rotation = Quaternion.LookRotation(resultText.transform.position - cam.transform.position);
        }

        /// <summary>Überschrift für das Ergebnis (auch vom StatsHUD verwendet).</summary>
        public static string ResultHeadline(CombatSimulation s) => s.Success ? "Flucht geschafft!" : "Nicht entkommen";

        public static string ResultDetail(CombatSimulation s)
        {
            if (s.Success)
            {
                string d = $"nach {s.Time:0.0} s";
                if (s.DecisiveTechnique > 0 && s.DecisiveTechnique < TechniqueLibrary.Count)
                    d += "  ·  entscheidend: " + TechniqueAnimations.DisplayName(TechniqueLibrary.All[s.DecisiveTechnique].Name, s.Style);
                return d;
            }
            if (s.EndReason == "Zeit abgelaufen") return $"nach {s.S.MaxEpisodeTime:0} s noch nicht frei";
            if (s.DefHealth <= 0f) return $"die kleinere Person ist nach {s.Time:0.0} s kampfunfähig";
            return string.IsNullOrEmpty(s.EndReason) ? $"nach {s.Time:0.0} s" : s.EndReason;
        }

        // ------------------------------------------------------------------ Enger Gang (nur Optik)
        GameObject[] corridorWalls;

        /// <summary>Zeigt zwei zusätzliche Wände, wenn die Episode in einem engen Gang spielt (Simulation: HalfX).</summary>
        void UpdateCorridorWalls(CombatSimulation s)
        {
            var parent = defender.transform.parent;
            if (corridorWalls == null)
            {
                Material mat = null;
                if (parent != null)
                    foreach (Transform child in parent)
                        if (child.name == "Wall")
                        {
                            var rend = child.GetComponent<Renderer>();
                            if (rend != null) { mat = rend.sharedMaterial; break; }
                        }
                corridorWalls = new GameObject[2];
                for (int i = 0; i < 2; i++)
                {
                    var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    w.name = "CorridorWall";
                    var col = w.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    if (mat != null) w.GetComponent<Renderer>().sharedMaterial = mat;
                    w.transform.SetParent(parent, false);
                    w.SetActive(false);
                    corridorWalls[i] = w;
                }
            }
            float len = 2f * s.HalfZ + 0.4f;
            for (int i = 0; i < 2; i++)
            {
                var w = corridorWalls[i];
                if (w == null) continue;
                if (w.activeSelf != s.Corridor) w.SetActive(s.Corridor);
                if (!s.Corridor) continue;
                float side = i == 0 ? -1f : 1f;
                // Block füllt den Raum ausserhalb des Gangs bis zur Aussenwand → sieht wie ein Gang aus, nicht wie zwei lose Wände
                float thick = Mathf.Max(0.2f, s.S.ArenaHalfSize - s.HalfX + 0.2f);
                w.transform.localPosition = new Vector3(side * (s.HalfX + thick * 0.5f), 0.5f, 0f);
                w.transform.localScale = new Vector3(thick, 1f, len);
            }
        }

        void LateUpdate()
        {
            if (agent == null || agent.Sim == null || defender == null || attacker == null) return;
            var s = agent.Sim;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);

            UpdateCorridorWalls(s);
            var dPos = new Vector3(s.DX, 0f, s.DZ);
            var aPos = new Vector3(s.AX, 0f, s.AZ);

            // --- Blickrichtungen
            Vector3 toAtt = aPos - dPos;
            if (toAtt.sqrMagnitude > 0.0004f)
            {
                float yaw = Mathf.Atan2(toAtt.x, toAtt.z) * Mathf.Rad2Deg;
                if (!s.DefGrounded)
                    defenderYaw = s.Grip == GripType.BearHug ? yaw + 180f : yaw; // Umklammerung von hinten
                if (s.Grip != GripType.Mount && s.AttDown <= 0f)
                    attackerYaw = yaw + 180f;
            }
            if (s.Grip == GripType.Mount) attackerYaw = defenderYaw + 180f;

            // --- Flucht am Ende (Demo-Pause des Agenten): die kleinere Person rennt sichtbar weg
            bool fleeing = agent.EndPauseElapsed >= 0f && s.Done && s.Success;
            float fleeRun = 0f, fleeMax = 0f;
            if (fleeing)
            {
                if (!fleeStarted)
                {
                    Vector3 away = dPos - aPos; away.y = 0f;
                    fleeDir = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward;
                    fleeStarted = true;
                }
                fleeMax = FleeRoom(s, dPos, fleeDir);
                fleeRun = Mathf.Min(fleeSpeed * agent.EndPauseElapsed, fleeMax);
                dPos += fleeDir * fleeRun;
                defenderYaw = Mathf.Atan2(fleeDir.x, fleeDir.z) * Mathf.Rad2Deg;
            }
            else fleeStarted = false;

            // --- kleinere Person
            Vector3 dForward = Quaternion.Euler(0f, defenderYaw, 0f) * Vector3.forward;
            defender.transform.localPosition = Vector3.Lerp(defender.transform.localPosition, dPos, k);
            defender.transform.localRotation = Quaternion.Slerp(defender.transform.localRotation, Quaternion.Euler(0f, defenderYaw, 0f), k);
            var stance = TechniqueAnimations.GetStance(s.Style);
            defender.SetStance(stance.A, stance.Drop, stance.Bounce);
            if (fleeing)
            {
                // rennen, bis die Wand kommt, dann stehen bleiben
                if (fleeRun < fleeMax - 0.01f) defender.PlayClip(TechniqueAnimations.RunCycle, (agent.EndPauseElapsed * 3.2f) % 2f);
                else defender.SetPose(Pose.Idle);
                defender.SetMocap(null, 0f);
                defender.SetExtraLunge(0f);
            }
            else
            {
                var dClip = DefenderClip(s, out float dT);
                if (dClip != null) defender.PlayClip(dClip, dT);
                else defender.SetPose(DefenderPose(s));
                defender.SetMocap(DefenderMocap(s, dClip), dT); // echte Bewegung, falls es eine Aufnahme gibt
                defender.SetExtraLunge(DefenderStrikeContact(s));
            }
            DetectAttackerStrike(s);

            // --- Grössen: kleinere Person kleiner, Angreifer grösser und deutlich breiter
            defender.transform.localScale = new Vector3(defenderScale, defenderScale, defenderScale);
            float height = Mathf.Pow(s.MassRatio, 0.25f);
            float width = Mathf.Pow(s.MassRatio, 0.6f);
            attacker.transform.localScale = new Vector3(width, height, width);
            defender.SetThickness(defenderThickness);
            // Haut und Kleidung: kleinere Person helles Blau, grössere Person dunkles Rot
            defender.SetClothing(new Color(0.94f, 0.78f, 0.65f), new Color(0.24f, 0.45f, 0.84f), new Color(0.17f, 0.19f, 0.25f));
            attacker.SetClothing(new Color(0.80f, 0.61f, 0.48f), new Color(0.55f, 0.14f, 0.13f), new Color(0.23f, 0.23f, 0.25f));
            defender.massFactor = 1f;
            attacker.massFactor = s.MassRatio; // schwerer Körper bewegt sich träger
            if (s.Grip == GripType.Mount) aPos = dPos - dForward * 0.2f * defenderScale; // sitzt breitbeinig auf dem Bauch
            attacker.transform.localPosition = Vector3.Lerp(attacker.transform.localPosition, aPos, k);
            attacker.transform.localRotation = Quaternion.Slerp(attacker.transform.localRotation, Quaternion.Euler(0f, attackerYaw, 0f), k);
            var aStance = TechniqueAnimations.AttackerStance;
            attacker.SetStance(aStance.A, aStance.Drop, aStance.Bounce);
            var aClip = AttackerClip(s, out float aT);
            if (aClip != null) attacker.PlayClip(aClip, aT);
            else attacker.SetPose(AttackerPose(s));
            attacker.SetMocap(aClip != null ? MocapLibrary.ForAttacker(aClip.Name) : null, aT);

            // --- Farben
            bool down = s.AttDown > 0f;
            // Teamfarbe (Stirnband, Armbänder, Bodenring): blau/rot, gelb = benommen, grau = am Boden, grün = geflohen
            attacker.SetTeamColor(down ? DownColor : (s.AttStun > 0f ? StunColor : AttackerColor));
            defender.SetTeamColor(s.Done && s.Success ? SuccessColor : DefenderColor);
            // Verletzung pro Körperteil: grün = unverletzt, gelb = angeschlagen, rot = schwer verletzt
            defender.SetDamage(s.DefPartDamage);
            attacker.SetDamage(s.AttPartDamage);

            // --- Treffer-Reaktionen (Kopf fliegt zurück, Rumpf klappt ein, Knie geben nach)
            // Reaktion skaliert mit der Masse: der schwerere Angreifer wird von der leichteren, kleineren Person
            // weniger bewegt, umgekehrt wirft ein Treffer des Angreifers die kleinere Person stärker.
            // Schläge des Angreifers wirken erst, wenn seine Faust nach dem Ausholen wirklich ankommt.
            if (s.Time < lastSimTime) pending.Clear(); // neue Episode
            lastSimTime = s.Time;
            for (int i = 0; i < s.Hits.Count; i++)
            {
                var h = s.Hits[i];
                var dir = transform.TransformDirection(new Vector3(h.DirX, 0f, h.DirZ));
                float strength = h.OnDefender ? h.Strength * Mathf.Pow(s.MassRatio, 0.35f)
                                              : h.Strength / Mathf.Pow(s.MassRatio, 0.8f);
                bool fromStrike = h.OnDefender && !h.Knockdown && s.Time - s.LastAttackerStrikeTime < 0.15f;
                if (fromStrike)
                    pending.Add(new PendingFx { due = s.LastAttackerStrikeTime + AttackerWindup, hit = true, part = h.Part, strength = strength, dir = dir });
                else
                {
                    (h.OnDefender ? defender : attacker).ApplyHit(h.Part, strength, dir);
                    if (h.Strength > 0.45f) StrongHit?.Invoke(this, h.Strength);
                }
            }
            s.Hits.Clear();
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i];
                if (s.Time < p.due) continue;
                if (p.hit)
                {
                    defender.ApplyHit(p.part, p.strength, p.dir);
                    if (p.strength > 0.45f) StrongHit?.Invoke(this, p.strength);
                }
                else defender.Evade(p.dir, p.side, p.block);
                pending.RemoveAt(i);
            }

            // --- Griff-Linie
            if (gripLine)
            {
                gripLine.enabled = s.Grip != GripType.None;
                if (gripLine.enabled)
                {
                    gripLine.SetPosition(0, defender.ChestPosition);
                    gripLine.SetPosition(1, attacker.ChestPosition);
                }
            }

            UpdateResultBanner(s);

            // --- Text
            if (label)
            {
                label.text = agent.StatusText() + $"\nAngreifer {Mathf.Max(0f, 1f - s.AttDamage):0.00}";
                label.transform.position = defender.transform.position + Vector3.up * 2.1f;
                var cam = Camera.main;
                if (cam) label.transform.rotation = Quaternion.LookRotation(label.transform.position - cam.transform.position);
            }
        }

        // ------------------------------------------------------------------ Technik-Animationen
        [Tooltip("So lange (Sekunden Simulationszeit) zieht die Figur nach dem Treffer zurück in die Stellung")]
        public float recoilTime = 0.35f;
        float lastAttStrike = -99f;
        string attStrikeClip = "Att_Cross";

        /// <summary>
        /// Animation der kleineren Person: während die Technik läuft 0 → 1 (Ausholen bis Treffer),
        /// danach 1 → 2 (zurück in die Kampfstellung). null = alte, feste Pose verwenden.
        /// </summary>
        TechClip DefenderClip(CombatSimulation s, out float t)
        {
            t = 0f;
            int tech;
            if (s.DefTechnique > 0)
            {
                tech = s.DefTechnique;
                float dur = s.DurationOf(tech); // kalibriert: Dauer aus Motion Capture
                t = Mathf.Clamp01(1f - s.DefBusy / dur);
            }
            else
            {
                float e = s.Time - s.LastDefTechniqueTime;
                if (s.LastDefTechnique <= 0) return null;
                float recoil = mocapTiming ? Calibration.Recoil(TechniqueLibrary.All[s.LastDefTechnique]) : recoilTime;
                if (e < 0f || e > recoil) return null;
                tech = s.LastDefTechnique;
                t = 1f + e / recoil;
            }
            string name = TechniqueLibrary.All[tech].Name;
            var c = TechniqueAnimations.Get(name, s.Style);
            if (c != null && c.Base == ClipBase.Lying)
            {
                bool standUpDone = name == "StandUp" && t > 1f;
                if (standUpDone == s.DefGrounded) return null; // Aufstehen misslungen bzw. gar nicht am Boden
                return c;
            }
            // am Boden liegend: dieselbe Technik in der Variante von unten (Schlag nach oben, Rahmen, Knie …)
            if (s.DefGrounded) return TechniqueAnimations.GetGround(name);
            return c;
        }

        /// <summary>Motion-Capture-Clip der kleineren Person: nur im Stand und nur für Techniken mit Aufnahme.</summary>
        MocapClip DefenderMocap(CombatSimulation s, TechClip c)
        {
            if (c == null || c.Base != ClipBase.Stance || s.DefGrounded) return null;
            int tech = s.DefTechnique > 0 ? s.DefTechnique : s.LastDefTechnique;
            if (tech <= 0) return null;
            return MocapLibrary.ForDefender(TechniqueLibrary.All[tech].Name, s.Style);
        }

        /// <summary>Schläge des Angreifers: frei abwechselnd Jab, Cross, Uppercut, Schwinger; im Griff mit einer Hand; im Mount von oben.</summary>
        TechClip AttackerClip(CombatSimulation s, out float t)
        {
            t = 0f;
            if (s.AttDown > 0f || s.AttStun > 0f) return null;
            float e = s.Time - s.LastAttackerStrikeTime;
            float recoil = AttackerRecoil, windup = AttackerWindup;
            if (e < 0f || e > windup + recoil) return null;
            string name;
            switch (s.Grip)
            {
                case GripType.None: name = attStrikeClip; break;
                case GripType.Wrist:
                case GripType.FrontPin: name = "Att_PunchHold"; break;
                case GripType.Mount: name = "Att_GroundPound"; break;
                default: return null;
            }
            // ausholen (0 → 1, Faust kommt an) und zurückziehen (1 → 2)
            t = e < windup ? e / windup : 1f + (e - windup) / recoil;
            return TechniqueAnimations.Get(name);
        }

        // ------------------------------------------------------------------ Kontakt nur bei echtem Treffer
        struct PendingFx { public float due; public bool hit; public BodyPart part; public float strength; public Vector3 dir; public float side; public bool block; }
        readonly List<PendingFx> pending = new List<PendingFx>();
        float lastSimTime = -1f, lastResolveTime = -99f;
        bool defBusyBefore, attackerEvaded;

        Vector3 DefToAttDir(CombatSimulation s)
        {
            var d = transform.TransformDirection(new Vector3(s.AX - s.DX, 0f, s.AZ - s.DZ));
            return d.sqrMagnitude > 1e-6f ? d.normalized : defender.transform.forward;
        }

        /// <summary>
        /// Neuer Schlag des Angreifers: Variante wählen. Verfehlt er (laut Simulation), weicht die kleinere Person
        /// aus oder blockt – kurz bevor die Faust ankommt –, statt getroffen zu werden.
        /// </summary>
        void DetectAttackerStrike(CombatSimulation s)
        {
            if (Mathf.Approximately(s.LastAttackerStrikeTime, lastAttStrike)) return;
            lastAttStrike = s.LastAttackerStrikeTime;
            if (s.LastAttackerStrikeTime < 0f) return;
            var free = TechniqueAnimations.AttackerFreeStrikes;
            attStrikeClip = free[Random.Range(0, free.Length)];
            if (!s.LastAttackerStrikeHit)
                pending.Add(new PendingFx
                {
                    due = s.LastAttackerStrikeTime + AttackerWindup * 0.55f, hit = false,
                    dir = -DefToAttDir(s), side = Random.value < 0.5f ? -1f : 1f, block = s.DefGuard > 0f
                });
        }

        /// <summary>
        /// Schläge und Tritte der kleineren Person: Trifft die Technik (laut Simulation), wird der Ausfallschritt so
        /// angepasst, dass Faust oder Fuss den Angreifer wirklich erreichen. Verfehlt sie, weicht der Angreifer
        /// rechtzeitig aus, der Schlag geht ins Leere und die kleinere Person kommt kurz aus dem Gleichgewicht.
        /// Rückgabe: zusätzlicher Ausfallschritt in Metern (lokal).
        /// </summary>
        float DefenderStrikeContact(CombatSimulation s)
        {
            bool busy = s.DefTechnique > 0;
            if (busy && !defBusyBefore) attackerEvaded = false; // neue Technik
            defBusyBefore = busy;

            float extra = 0f;
            if (busy && s.IsAttackTechnique(s.DefTechnique))
            {
                var tech = TechniqueLibrary.All[s.DefTechnique];
                float t = Mathf.Clamp01(1f - s.DefBusy / s.DurationOf(s.DefTechnique));
                bool willHit = s.PredictDefenderHit();
                if (!willHit && t >= 0.45f && !attackerEvaded)
                {
                    attackerEvaded = true;
                    attacker.Evade(DefToAttDir(s), Random.value < 0.5f ? -1f : 1f, false);
                }
                extra = ReachAssist(s, tech.Name, t, willHit);
            }
            else if (s.LastDefTechnique > 0 && s.IsAttackTechnique(s.LastDefTechnique))
            {
                float e = s.Time - s.LastDefTechniqueTime;
                if (e >= 0f && e < recoilTime)
                    extra = ReachAssist(s, TechniqueLibrary.All[s.LastDefTechnique].Name, 1f + e / recoilTime, s.LastDefHit);
            }

            // gerade ausgewertet: daneben → Angreifer weicht aus (falls noch nicht), kleinere Person überzieht
            if (!Mathf.Approximately(s.LastDefTechniqueTime, lastResolveTime))
            {
                lastResolveTime = s.LastDefTechniqueTime;
                if (s.LastDefTechniqueTime >= 0f && s.LastDefWasAttack && !s.LastDefHit)
                {
                    if (!attackerEvaded) attacker.Evade(DefToAttDir(s), Random.value < 0.5f ? -1f : 1f, false);
                    attackerEvaded = true;
                    defender.Overreach(0.6f);
                }
            }
            return extra;
        }

        float ReachAssist(CombatSimulation s, string technique, float t, bool hits)
        {
            float reach = TechniqueAnimations.Reach(technique) * defenderScale;
            if (reach <= 0f || s.DefGrounded || s.Grip == GripType.BearHug) return 0f;
            float contact = s.Distance - s.AttRadius * 0.6f;          // bis zur Körperoberfläche des Angreifers
            float need = Mathf.Clamp(contact - reach, -0.25f, 0.6f);  // fehlt noch (+) oder zu nah (−)
            if (!hits && need > 0f) need *= 0.6f;                      // Fehlschlag: bleibt eher kurz
            float w = t <= 1f ? Smooth(Mathf.InverseLerp(0.2f, 1f, t)) : 1f - Smooth(Mathf.InverseLerp(1.2f, 2f, t));
            return need * w / Mathf.Max(0.1f, defenderScale);
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);

        // ------------------------------------------------------------------ Posen
        Pose DefenderPose(CombatSimulation s)
        {
            int tech = s.DefTechnique;
            if (tech == 0 && s.Time - s.LastDefTechniqueTime < poseHold) tech = s.LastDefTechnique;

            if (s.DefGrounded)
            {
                if (tech > 0)
                {
                    string n = TechniqueLibrary.All[tech].Name;
                    if (n == "BridgeRoll") return Pose.Bridge;
                    if (n == "HipEscape") return Pose.HipEscape;
                    if (n == "StandUp") return Pose.StandUp;
                }
                return Pose.LyingBack;
            }

            if (tech > 0) return TechniquePose(TechniqueLibrary.All[tech].Name);
            if (s.DefGuard > 0f) return Pose.Guard;
            return s.Grip == GripType.None ? Pose.Guard : Pose.Idle;
        }

        Pose AttackerPose(CombatSimulation s)
        {
            if (s.AttDown > 0f) return Pose.LyingBack;
            if (s.AttStun > 0f) return Pose.Stunned;
            switch (s.Grip)
            {
                case GripType.Mount: return Pose.Kneel;
                case GripType.Choke: return Pose.Choke;
                case GripType.Wrist:
                case GripType.FrontPin:
                case GripType.BearHug:
                    return s.Time - s.LastAttackerStrikeTime < poseHold ? Pose.Punch : Pose.Grab;
            }
            return s.Time - s.LastAttackerStrikeTime < poseHold ? Pose.Punch : Pose.Guard;
        }

        static Pose TechniquePose(string name)
        {
            switch (name)
            {
                case "PalmStrike":
                case "Bite": return Pose.Bite;
                case "Headbutt": return Pose.Headbutt;
                case "EyePoke": return Pose.Poke;
                case "GroinKick": return Pose.GroinKick;
                case "JabCross":
                case "ReversePunch":
                case "FaceStrike":
                case "HammerFist": return Pose.Punch;
                case "Elbow": return Pose.Elbow;
                case "KneeGroin": return Pose.Knee;
                case "KickKnee":
                case "RoundKickThigh":
                case "FrontKick":
                case "SideKick": return Pose.Kick;
                case "Frame":
                case "PushOff": return Pose.Push;
                case "GripReleaseThumb":
                case "ChokeDefense":
                case "WristLock": return Pose.Release;
                case "Underhook": return Pose.Throw;
                case "DropWeight": return Pose.DropWeight;
                case "HipThrow": return Pose.Throw;
                case "Guard": return Pose.Guard;
                default: return Pose.Idle;
            }
        }
    }
}
