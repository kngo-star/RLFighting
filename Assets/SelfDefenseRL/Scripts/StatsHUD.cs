using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// Dashboard im Game-Fenster (Taste H blendet es ein/aus). Sammelt alle beendeten Episoden aller Arenen.
    ///  - Übersicht: Kennzahlen, Lernkurve, Erfolg pro Szenario und Grössenverhältnis, letzte Episoden
    ///  - Kampfstile: Rangliste mit Balken, Ø Fluchtzeit und wie stark der Stil gegen viel Grössere verliert
    ///  - Stil × Szenario / Stil × Grösse: Heatmap (rot = selten Flucht, grün = oft Flucht)
    ///  - Techniken: sortierbare Tabelle (Spaltenkopf anklicken)
    ///  - Live-Panel rechts: der aktuelle Kampf einer Arena (Lebensbalken, Griff, Abstand, Technik)
    ///  - Lebensbalken über den Figuren
    /// "Speichern" schreibt eine Text-Zusammenfassung und eine CSV-Heatmap (Pfad steht in der Konsole).
    /// </summary>
    public class StatsHUD : MonoBehaviour
    {
        [Tooltip("Dashboard sichtbar (Taste H)")]
        public bool visible = true;
        [Tooltip("Basis-Schriftgrösse")]
        public int fontSize = 13;
        [Tooltip("Zoom für das ganze Dashboard (zusätzlich zur automatischen Anpassung an die Fenstergrösse)")]
        [Range(0.5f, 2.5f)] public float uiZoom = 1f;
        [Tooltip("Lebensbalken über den Figuren")]
        public bool showNameTags = true;
        [Tooltip("Live-Panel rechts mit dem laufenden Kampf")]
        public bool showLivePanel = true;

        // ================================================================== Daten
        class Counter { public int n, wins; public float Rate => n == 0 ? 0f : (float)wins / n; }
        const int MassBins = 5;

        readonly Counter total = new Counter();
        readonly Counter[] byStyle = NewCounters(EnumCounts.Styles);
        readonly Counter[] byScenario = NewCounters(EnumCounts.Scenarios);
        readonly Counter[] byMass = NewCounters(MassBins);
        readonly Counter[,] byStyleScenario = NewCounters2(EnumCounts.Styles, EnumCounts.Scenarios);
        readonly Counter[,] byStyleMass = NewCounters2(EnumCounts.Styles, MassBins);
        readonly float[] styleEscapeTime = new float[EnumCounts.Styles];
        readonly long[] uses = new long[TechniqueLibrary.Count];
        readonly long[] hits = new long[TechniqueLibrary.Count];
        readonly long[] releases = new long[TechniqueLibrary.Count];
        readonly long[] knockdowns = new long[TechniqueLibrary.Count];
        readonly long[] decisive = new long[TechniqueLibrary.Count];
        readonly long[] wallTurns = new long[TechniqueLibrary.Count];
        // dasselbe pro Kampfstil (für die Rangliste pro Stil im Tab "Techniken")
        readonly long[,] usesS = new long[EnumCounts.Styles, TechniqueLibrary.Count];
        readonly long[,] hitsS = new long[EnumCounts.Styles, TechniqueLibrary.Count];
        readonly long[,] releasesS = new long[EnumCounts.Styles, TechniqueLibrary.Count];
        readonly long[,] knockdownsS = new long[EnumCounts.Styles, TechniqueLibrary.Count];
        readonly long[,] decisiveS = new long[EnumCounts.Styles, TechniqueLibrary.Count];
        readonly long[,] wallTurnsS = new long[EnumCounts.Styles, TechniqueLibrary.Count];
        int techStyle = -1; // Tab "Techniken": -1 = alle Stile zusammen, sonst nur dieser Stil
        float sumEscapeTime, sumPinned;

        // Lernkurve: Erfolgsrate je Block von bucketSize Episoden. Werden es zu viele Blöcke,
        // werden je zwei zusammengelegt (bucketSize verdoppelt sich) – so passt das ganze Training in den Graphen.
        readonly List<float> history = new List<float>();
        int bucketSize = 20, bucketN, bucketWins;
        const int MaxBuckets = 240;
        readonly Queue<bool> recent = new Queue<bool>();
        int recentWins;
        const int RecentWindow = 200;
        float RecentRate => recent.Count == 0 ? 0f : (float)recentWins / recent.Count;

        int epsSinceMark; float markTime; float episodesPerMinute;

        struct EpisodeInfo { public Style style; public Scenario scenario; public float mass, time; public bool success; public string reason; }
        readonly List<EpisodeInfo> feed = new List<EpisodeInfo>();
        readonly Dictionary<CombatSimulation, EpisodeInfo> lastBySim = new Dictionary<CombatSimulation, EpisodeInfo>();

        // ================================================================== Zustand der Oberfläche
        int tab;
        static readonly string[] Tabs = { "Übersicht", "Kampfstile", "Heatmap", "Techniken", "RL live" };
        Vector2 scroll;
        float contentHeight = 400f, livePanelHeight = 380f;
        int matrixMode;              // 0 = Stil × Szenario, 1 = Stil × Grösse
        int sortCol = 6; bool sortDesc = true;
        string hoverText;

        readonly List<ArenaView> views = new List<ArenaView>();
        int selected;
        float nextViewRefresh;
        bool labelsHidden;
        Vector3 camHomePos; Quaternion camHomeRot; bool camHomeSaved;

        // ================================================================== Farben
        static readonly Color CPanel = new Color(0.075f, 0.085f, 0.105f, 0.93f);
        static readonly Color CCard = new Color(0.14f, 0.155f, 0.185f, 1f);
        static readonly Color CCardHi = new Color(0.19f, 0.21f, 0.25f, 1f);
        static readonly Color CGrid = new Color(1f, 1f, 1f, 0.07f);
        static readonly Color CBarBg = new Color(1f, 1f, 1f, 0.08f);
        static readonly Color CText = new Color(0.93f, 0.94f, 0.96f);
        static readonly Color CDim = new Color(0.6f, 0.64f, 0.7f);
        static readonly Color CAccent = new Color(0.38f, 0.66f, 1f);
        static readonly Color CGood = new Color(0.3f, 0.8f, 0.45f);
        static readonly Color CWarn = new Color(0.98f, 0.78f, 0.25f);
        static readonly Color CBad = new Color(0.92f, 0.32f, 0.3f);
        static readonly Color CDirty = new Color(1f, 0.6f, 0.25f);
        static readonly Color CDefender = new Color(0.35f, 0.6f, 1f);
        static readonly Color CAttacker = new Color(1f, 0.38f, 0.35f);
        static readonly Color CInk = new Color(0.06f, 0.07f, 0.08f);

        GUIStyle sText, sBold, sSmall, sTiny, sTitle, sBig, sCenter, sCenterBold, sCenterSmall, sRight, sRightBold, sRightSmall, sWrap;
        int stylesFontSize = -1;

        // ================================================================== Texte (Deutsch)
        static readonly string[] StyleNames =
        {
            "Untrainiert", "Boxen", "Kickboxen", "Muay Thai", "Karate", "Taekwondo", "BJJ", "Ju-Jutsu",
            "Judo", "Ringen", "Aikido", "Krav Maga", "Wing Tsun", "MMA", "Alle Techniken"
        };
        static readonly string[] ScenarioNames =
        {
            "Handgelenk gepackt", "An die Wand gedrückt", "Umklammerung hinten",
            "Würgegriff vorne", "Am Boden (Mount)", "In der Ecke, Schläge"
        };
        static readonly string[] ScenarioShort = { "Hand", "Wand", "Hinten", "Würgen", "Boden", "Ecke" };
        static readonly string[] GripNames = { "kein Griff", "Handgelenk", "an Wand gedrückt", "Umklammerung", "Würgegriff", "Mount (sitzt oben)" };

        static string Neutral(string reason) => string.IsNullOrEmpty(reason) ? "" : reason.Replace("Verteidigerin", "kleinere Person").Replace("Angreifer", "grössere Person");
        static string StyleName(int i) => i >= 0 && i < StyleNames.Length ? StyleNames[i] : ((Style)i).ToString();
        static string ScenarioName(int i) => i >= 0 && i < ScenarioNames.Length ? ScenarioNames[i] : ((Scenario)i).ToString();
        static string ExperienceName(Experience e) =>
            e == Experience.Kurs ? "Selbstverteidigungskurs" : e == Experience.Fortgeschritten ? "Fortgeschritten (1–2 Jahre)" : "Experte (viele Jahre)";
        static string AttackerName(AttackerKind k) =>
            k == AttackerKind.Betrunken ? "betrunken" : k == AttackerKind.Kampferfahren ? "kampferfahren" : "untrainiert";
        static string GripName(GripType g) => (int)g < GripNames.Length ? GripNames[(int)g] : g.ToString();
        static string MassLabel(int b) => $"{1.0f + 0.2f * b:0.0}x";
        static int MassBin(float m) => Mathf.Clamp(Mathf.FloorToInt((m - 1.0f) / 0.2f + 0.5f), 0, MassBins - 1);

        static Counter[] NewCounters(int n) { var a = new Counter[n]; for (int i = 0; i < n; i++) a[i] = new Counter(); return a; }
        static Counter[,] NewCounters2(int a, int b)
        {
            var c = new Counter[a, b];
            for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) c[i, j] = new Counter();
            return c;
        }

        /// <summary>Ältere Szenen ohne Dashboard bekommen es automatisch.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            Application.runInBackground = true; // Simulation läuft weiter, auch wenn Unity nicht im Vordergrund ist
            if (FindFirstObjectByType<ArenaView>() == null) return;
            if (FindFirstObjectByType<StatsHUD>() != null) return;
            new GameObject("StatsHUD").AddComponent<StatsHUD>();
        }

        // ================================================================== Episoden sammeln
        void OnEnable()
        {
            DefenderAgent.EpisodeFinished += OnEpisode;
            DefenderAgent.DecisionTaken += OnDecision;
            DefenderAgent.EpisodeReturnFinished += OnEpisodeReturn;
            markTime = Time.unscaledTime;
        }
        void OnDisable()
        {
            DefenderAgent.EpisodeFinished -= OnEpisode;
            DefenderAgent.DecisionTaken -= OnDecision;
            DefenderAgent.EpisodeReturnFinished -= OnEpisodeReturn;
            SetLabelsHidden(false);
        }

        void OnEpisode(CombatSimulation s)
        {
            int w = s.Success ? 1 : 0;
            int st = (int)s.Style, sc = (int)s.Scenario, mb = MassBin(s.MassRatio);
            Add(total, w);
            Add(byStyle[st], w);
            Add(byScenario[sc], w);
            Add(byMass[mb], w);
            Add(byStyleScenario[st, sc], w);
            Add(byStyleMass[st, mb], w);
            for (int i = 1; i < TechniqueLibrary.Count; i++)
            {
                uses[i] += s.TechniqueUses[i];
                hits[i] += s.TechniqueHits[i];
                releases[i] += s.TechniqueReleases[i];
                knockdowns[i] += s.TechniqueKnockdowns[i];
                wallTurns[i] += s.TechniqueWallTurns[i];
                usesS[st, i] += s.TechniqueUses[i];
                hitsS[st, i] += s.TechniqueHits[i];
                releasesS[st, i] += s.TechniqueReleases[i];
                knockdownsS[st, i] += s.TechniqueKnockdowns[i];
                wallTurnsS[st, i] += s.TechniqueWallTurns[i];
            }
            if (s.Success)
            {
                if (s.DecisiveTechnique >= 0 && s.DecisiveTechnique < decisive.Length)
                {
                    decisive[s.DecisiveTechnique]++;
                    decisiveS[st, s.DecisiveTechnique]++;
                }
                sumEscapeTime += s.Time;
                styleEscapeTime[st] += s.Time;
            }
            sumPinned += s.TimePinnedToWall;

            // Lernkurve
            bucketN++; bucketWins += w;
            if (bucketN >= bucketSize)
            {
                history.Add((float)bucketWins / bucketN);
                bucketN = bucketWins = 0;
                if (history.Count >= MaxBuckets)
                {
                    var merged = new List<float>(MaxBuckets / 2);
                    for (int i = 0; i + 1 < history.Count; i += 2) merged.Add((history[i] + history[i + 1]) * 0.5f);
                    history.Clear(); history.AddRange(merged);
                    bucketSize *= 2;
                }
            }
            recent.Enqueue(s.Success); recentWins += w;
            while (recent.Count > RecentWindow) { if (recent.Dequeue()) recentWins--; }
            epsSinceMark++;

            var info = new EpisodeInfo { style = s.Style, scenario = s.Scenario, mass = s.MassRatio, time = s.Time, success = s.Success, reason = s.EndReason };
            feed.Insert(0, info);
            if (feed.Count > 8) feed.RemoveAt(feed.Count - 1);
            lastBySim[s] = info;
        }

        static void Add(Counter c, int win) { c.n++; c.wins += win; }

        void ResetStats()
        {
            total.n = total.wins = 0;
            foreach (var c in byStyle) c.n = c.wins = 0;
            foreach (var c in byScenario) c.n = c.wins = 0;
            foreach (var c in byMass) c.n = c.wins = 0;
            foreach (var c in byStyleScenario) c.n = c.wins = 0;
            foreach (var c in byStyleMass) c.n = c.wins = 0;
            System.Array.Clear(styleEscapeTime, 0, styleEscapeTime.Length);
            System.Array.Clear(uses, 0, uses.Length); System.Array.Clear(hits, 0, hits.Length);
            System.Array.Clear(releases, 0, releases.Length); System.Array.Clear(knockdowns, 0, knockdowns.Length);
            System.Array.Clear(decisive, 0, decisive.Length); System.Array.Clear(wallTurns, 0, wallTurns.Length);
            System.Array.Clear(usesS, 0, usesS.Length); System.Array.Clear(hitsS, 0, hitsS.Length);
            System.Array.Clear(releasesS, 0, releasesS.Length); System.Array.Clear(knockdownsS, 0, knockdownsS.Length);
            System.Array.Clear(decisiveS, 0, decisiveS.Length); System.Array.Clear(wallTurnsS, 0, wallTurnsS.Length);
            sumEscapeTime = sumPinned = 0f;
            history.Clear(); bucketSize = 20; bucketN = bucketWins = 0;
            recent.Clear(); recentWins = 0;
            feed.Clear(); lastBySim.Clear();
            returnHistory.Clear(); returnBucketSize = 20; returnBucketN = 0; returnBucketSum = 0f;
            sumReturn = 0f; nReturn = 0; lastReturn = 0f;
            recentTech.Clear(); System.Array.Clear(techCount, 0, techCount.Length);
            entropyHistory.Clear(); decisionsSinceEntropy = 0;
        }

        // ================================================================== Update
        void Update()
        {
            float now = Time.unscaledTime;
            if (now - markTime >= 5f)
            {
                episodesPerMinute = epsSinceMark * 60f / (now - markTime);
                epsSinceMark = 0; markTime = now;
            }
            if (now >= nextViewRefresh)
            {
                nextViewRefresh = now + 2f;
                views.Clear();
                views.AddRange(FindObjectsByType<ArenaView>(FindObjectsSortMode.None));
                views.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                if (selected >= views.Count) selected = 0;
                labelsHidden = !showNameTags; // erzwingt erneutes Setzen für neu gefundene Arenen
            }
            SetLabelsHidden(showNameTags);
        }

        /// <summary>Die alten 3D-Texte über den Figuren ausblenden, wenn die neuen Lebensbalken aktiv sind.</summary>
        void SetLabelsHidden(bool hide)
        {
            if (hide == labelsHidden) return;
            labelsHidden = hide;
            foreach (var v in views)
                if (v != null && v.label != null) v.label.gameObject.SetActive(!hide);
        }

        // ================================================================== Zeichnen: Grundlagen
        void EnsureStyles()
        {
            if (sText != null && stylesFontSize == fontSize) return;
            stylesFontSize = fontSize;
            int f = fontSize;
            sText = Mk(f, TextAnchor.MiddleLeft);
            sBold = Mk(f, TextAnchor.MiddleLeft, FontStyle.Bold);
            sSmall = Mk(f - 1, TextAnchor.MiddleLeft);
            sTiny = Mk(f - 3, TextAnchor.MiddleRight);
            sTitle = Mk(f + 3, TextAnchor.MiddleLeft, FontStyle.Bold);
            sBig = Mk(f + 9, TextAnchor.MiddleLeft, FontStyle.Bold);
            sCenter = Mk(f, TextAnchor.MiddleCenter);
            sCenterBold = Mk(f, TextAnchor.MiddleCenter, FontStyle.Bold);
            sCenterSmall = Mk(f - 2, TextAnchor.MiddleCenter);
            sRight = Mk(f, TextAnchor.MiddleRight);
            sRightBold = Mk(f, TextAnchor.MiddleRight, FontStyle.Bold);
            sRightSmall = Mk(f - 2, TextAnchor.MiddleRight);
            sWrap = Mk(f - 1, TextAnchor.UpperLeft);
            sWrap.wordWrap = true;
        }

        static GUIStyle Mk(int size, TextAnchor anchor, FontStyle fs = FontStyle.Normal)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, size), alignment = anchor, fontStyle = fs,
                wordWrap = false, richText = false, clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0)
            };
            s.normal.textColor = Color.white;
            s.hover.textColor = Color.white;
            return s;
        }

        static void Fill(Rect r, Color c, float radius = 0f)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0f || r.height <= 0f) return;
            radius = Mathf.Min(radius, r.width * 0.5f, r.height * 0.5f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }

        static void Txt(Rect r, string text, GUIStyle style, Color color)
        {
            var old = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(r, text, style);
            GUI.contentColor = old;
        }

        static void TxtShadow(Rect r, string text, GUIStyle style, Color color)
        {
            Txt(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style, new Color(0f, 0f, 0f, 0.8f));
            Txt(r, text, style, color);
        }

        bool FlatButton(Rect r, string text, bool active)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Fill(r, active ? CAccent : (hover ? CCardHi : CCard), 5f);
            Txt(r, text, active ? sCenterBold : sCenter, active ? CInk : CText);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>Farbe für eine Rate 0..1: rot → gelb → grün.</summary>
        static Color RateColor(float v)
        {
            v = Mathf.Clamp01(v);
            return v < 0.5f ? Color.Lerp(CBad, CWarn, v * 2f) : Color.Lerp(CWarn, CGood, (v - 0.5f) * 2f);
        }

        void Section(ref float y, float w, string title, string sub = null)
        {
            y += 10f;
            Txt(new Rect(0, y, w, 20), title, sBold, CText);
            if (sub != null) Txt(new Rect(0, y, w, 20), sub, sRightSmall, CDim);
            y += 22f;
            Fill(new Rect(0, y, w, 1), CGrid);
            y += 6f;
        }

        void BarRow(ref float y, float w, string label, Counter c, float labelW = 170f, Color? labelColor = null)
        {
            var row = new Rect(0, y, w, 22);
            if (row.Contains(Event.current.mousePosition) && c.n > 0)
                hoverText = $"{label}: {c.wins} von {c.n} Episoden mit Flucht ({c.Rate:P1})";
            Txt(new Rect(0, y, labelW - 6, 22), label, sText, labelColor ?? CText);
            var bar = new Rect(labelW, y + 6, w - labelW - 112, 10);
            Fill(bar, CBarBg, 4f);
            if (c.n > 0) Fill(new Rect(bar.x, bar.y, Mathf.Max(3f, bar.width * c.Rate), bar.height), RateColor(c.Rate), 4f);
            Txt(new Rect(bar.xMax + 6, y, 46, 22), c.n > 0 ? c.Rate.ToString("P0") : "–", sRightBold, c.n > 0 ? CText : CDim);
            Txt(new Rect(bar.xMax + 54, y, 58, 22), $"n={c.n:N0}", sRightSmall, CDim);
            y += 24f;
        }

        void Meter(ref float y, float x, float w, string label, float value, string valueText, Color color)
        {
            Txt(new Rect(x, y, 96, 18), label, sSmall, CDim);
            var bar = new Rect(x + 96, y + 5, w - 96 - 70, 8);
            Fill(bar, CBarBg, 4f);
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(value), bar.height), color, 4f);
            Txt(new Rect(bar.xMax + 4, y, 66, 18), valueText, sRightSmall, CText);
            y += 20f;
        }

        // ================================================================== OnGUI
        void OnGUI()
        {
            EnsureStyles();
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.H) { visible = !visible; e.Use(); }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.M) { ToggleMocapPreview(); e.Use(); }

            float scale = uiZoom * Mathf.Clamp(Screen.height / 900f, 0.75f, 2f);
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float sw = Screen.width / scale, sh = Screen.height / scale;
            hoverText = null;

            if (showNameTags) DrawNameTags(scale);
            DrawResultBanner(sw, visible);

            if (!visible)
            {
                if (FlatButton(new Rect(12, 12, 150, 28), "Statistik  (H)", false)) visible = true;
                if (FlatButton(new Rect(168, 12, 110, 28), "Mocap  (M)", MocapPreview.Active != null)) ToggleMocapPreview();
            }
            else
            {
                float liveW = showLivePanel && views.Count > 0 ? 300f : 0f;
                float w = Mathf.Min(660f, sw - 36f - liveW);
                if (w < 420f) { liveW = 0f; w = Mathf.Min(660f, sw - 24f); }
                DrawMainPanel(new Rect(12, 12, w, sh - 24));
                if (liveW > 0f) DrawLivePanel(sw - liveW - 12, 12, liveW);
            }
            GUI.matrix = oldMatrix;
        }

        // ================================================================== Ergebnis-Einblendung
        GUIStyle sBanner, sBannerSub;

        /// <summary>Grosses Banner oben in der Mitte, solange die gewählte Arena das Ende einer Episode zeigt.</summary>
        void DrawResultBanner(float sw, bool panelsOpen)
        {
            if (views.Count == 0) return;
            if (selected >= views.Count) selected = 0;
            var v = views[selected];
            if (v == null || v.agent == null || v.agent.Sim == null) return;
            var s = v.agent.Sim;
            float t = v.agent.EndPauseElapsed;
            if (t < 0f || !s.Done) return;

            if (sBanner == null)
            {
                sBanner = Mk(fontSize + 16, TextAnchor.MiddleCenter, FontStyle.Bold);
                sBannerSub = Mk(fontSize + 1, TextAnchor.MiddleCenter);
            }
            // freie Fläche zwischen den Tafeln
            float left = 12f, right = sw - 12f;
            if (panelsOpen)
            {
                float liveW = showLivePanel ? 300f : 0f;
                float w = Mathf.Min(660f, sw - 36f - liveW);
                left = 12f + w + 12f;
                right = sw - liveW - 24f;
            }
            float bw = Mathf.Min(460f, Mathf.Max(260f, right - left));
            float cx = right - left >= 260f ? (left + right) * 0.5f : sw * 0.5f;
            float a = Mathf.Clamp01(t * 4f); // einblenden
            var r = new Rect(cx - bw * 0.5f, 18f, bw, 78f);
            Color baseCol = s.Success ? CGood : CBad;
            Fill(r, new Color(CPanel.r, CPanel.g, CPanel.b, 0.93f * a), 12f);
            Fill(new Rect(r.x, r.y, r.width, 5f), new Color(baseCol.r, baseCol.g, baseCol.b, a), 2f);
            Txt(new Rect(r.x, r.y + 8f, r.width, 36f), ArenaView.ResultHeadline(s), sBanner, new Color(baseCol.r, baseCol.g, baseCol.b, a));
            Txt(new Rect(r.x + 10f, r.y + 46f, r.width - 20f, 24f), ArenaView.ResultDetail(s), sBannerSub, new Color(CText.r, CText.g, CText.b, a));
        }

        // ================================================================== Hauptpanel
        void DrawMainPanel(Rect r)
        {
            Fill(r, CPanel, 12f);
            float x = r.x + 14, w = r.width - 28, y = r.y + 12;

            Txt(new Rect(x, y, w, 24), "SelfDefenseRL  ·  Auswertung", sTitle, CText);
            // Mocap-Vorschau auch bei offener Tafel erreichbar (sonst nur eingeklappt bzw. mit Taste M)
            bool hasMocap = views.Count > 0;
            float tempoRight = hasMocap ? w - 34 - 106 : w - 34;
            Txt(new Rect(x, y, tempoRight, 24), $"Tempo {Time.timeScale:0.##}x", sRightSmall, CDim);
            if (hasMocap && FlatButton(new Rect(x + w - 26 - 106, y, 100, 24), "Mocap  (M)", MocapPreview.Active != null)) ToggleMocapPreview();
            if (FlatButton(new Rect(x + w - 26, y, 26, 24), "–", false)) visible = false;
            y += 32;

            // Tabs
            float tw = (w - (Tabs.Length - 1) * 6f) / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
                if (FlatButton(new Rect(x + i * (tw + 6f), y, tw, 30), Tabs[i], tab == i)) { tab = i; scroll = Vector2.zero; }
            y += 38;

            // Steuerung, Zeile 1: Zeitlupe, Speichern, Reset
            float cx = x;
            Txt(new Rect(cx, y, 52, 24), "Tempo", sSmall, CDim); cx += 52;
            foreach (var ts in new[] { 1f, 0.5f, 0.25f, 0.1f })
            {
                if (FlatButton(new Rect(cx, y, 44, 24), ts + "x", Mathf.Approximately(Time.timeScale, ts))) Time.timeScale = ts;
                cx += 48;
            }
            // Modell: Annahmen (alt) oder mit echten Daten kalibriert (docs/KALIBRIERUNG.md); gilt ab der nächsten Episode
            bool cal = CalibratedNow();
            if (FlatButton(new Rect(cx + 6, y, 140, 24), cal ? "Daten: echt (kalibr.)" : "Daten: Annahmen", cal))
            {
                DefenderAgent.CalibratedOverride = cal ? 0 : 1;
                ResetStats();
            }
            if (FlatButton(new Rect(x + w - 168, y, 90, 24), "Speichern", false)) Save();
            if (FlatButton(new Rect(x + w - 72, y, 72, 24), "Reset", false)) ResetStats();
            y += 30;

            // Zeile 2: Schalter
            cx = x;
            bool dirty = DefenderAgent.DirtyTricksOverride == 1;
            if (FlatButton(new Rect(cx, y, 150, 24), "Strassen-Tricks: " + (dirty ? "an" : "aus"), dirty))
            {
                DefenderAgent.DirtyTricksOverride = dirty ? 0 : 1;
                ResetStats();
            }
            cx += 156;
            if (FlatButton(new Rect(cx, y, 120, 24), "Fluchtradius", SceneLook.ShowEscapeRing)) SceneLook.ShowEscapeRing = !SceneLook.ShowEscapeRing;
            cx += 126;
            if (FlatButton(new Rect(cx, y, 120, 24), "Lebensbalken", showNameTags)) showNameTags = !showNameTags;
            cx += 126;
            if (views.Count > 0 && FlatButton(new Rect(cx, y, 110, 24), "Live-Panel", showLivePanel)) showLivePanel = !showLivePanel;
            y += 34;

            // Inhalt (scrollbar)
            var view = new Rect(x, y, w, r.yMax - 36 - y);
            float innerW = w - 16f;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, innerW, Mathf.Max(contentHeight, view.height - 1f)),
                                         false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            float cy = 0f;
            switch (tab)
            {
                case 0: DrawOverview(ref cy, innerW); break;
                case 1: DrawStyles(ref cy, innerW); break;
                case 2: DrawHeatmap(ref cy, innerW); break;
                case 3: DrawTechniques(ref cy, innerW); break;
                default: DrawRlLive(ref cy, innerW); break;
            }
            if (Event.current.type == EventType.Repaint) contentHeight = cy + 10f;
            GUI.EndScrollView();

            // Info-Leiste unten
            var strip = new Rect(x, r.yMax - 30, w, 22);
            Fill(strip, CCard, 5f);
            Txt(new Rect(strip.x + 8, strip.y, strip.width - 16, strip.height),
                hoverText ?? "Tipp: Maus über Balken, Zellen und Zeilen zeigt Details  ·  H = Dashboard ein/aus",
                sSmall, hoverText != null ? CText : CDim);
        }

        // ------------------------------------------------------------------ Tab: Übersicht
        void DrawOverview(ref float y, float w)
        {
            float cw = (w - 3 * 8f) / 4f;
            Kpi(new Rect(0, y, cw, 64), "Episoden", total.n.ToString("N0"), $"{episodesPerMinute:0} pro Minute", CText);
            Kpi(new Rect(cw + 8, y, cw, 64), "Erfolgsrate", total.n > 0 ? total.Rate.ToString("P0") : "–",
                recent.Count > 0 ? $"letzte {recent.Count}: {RecentRate:P0}" : "noch keine Daten",
                total.n > 0 ? RateColor(total.Rate) : CText);
            Kpi(new Rect(2 * (cw + 8), y, cw, 64), "Ø Zeit bis Flucht", total.wins > 0 ? $"{sumEscapeTime / total.wins:0.0} s" : "–", "wenn Flucht gelingt", CText);
            Kpi(new Rect(3 * (cw + 8), y, cw, 64), "Ø an Wand fixiert", total.n > 0 ? $"{sumPinned / total.n:0.0} s" : "–", "pro Episode", CText);
            y += 72;

            Section(ref y, w, "Lernkurve", $"Erfolgsrate je {bucketSize} Episoden  ·  links alt, rechts neu");
            DrawChart(new Rect(0, y, w, 130));
            y += 138;

            Section(ref y, w, "Erfolg pro Szenario");
            for (int i = 0; i < EnumCounts.Scenarios; i++) BarRow(ref y, w, ScenarioName(i), byScenario[i]);

            Section(ref y, w, "Erfolg pro Grössenverhältnis", "grössere Person schwerer als kleinere");
            for (int i = 0; i < MassBins; i++) BarRow(ref y, w, $"{MassLabel(i)} so schwer", byMass[i]);

            Section(ref y, w, "Letzte Episoden");
            if (feed.Count == 0) { Txt(new Rect(0, y, w, 22), "Noch keine Episode beendet …", sText, CDim); y += 24; }
            foreach (var f in feed)
            {
                Fill(new Rect(2, y + 7, 9, 9), f.success ? CGood : CBad, 4.5f);
                Txt(new Rect(18, y, w * 0.62f, 22), $"{StyleName((int)f.style)}  ·  {ScenarioName((int)f.scenario)}  ·  {f.mass:0.0}x", sText, CText);
                Txt(new Rect(0, y, w, 22), $"{(f.success ? "Flucht" : Neutral(f.reason))}  ·  {f.time:0.0} s", sRightSmall, f.success ? CGood : CDim);
                y += 23;
            }
        }

        void Kpi(Rect r, string label, string value, string sub, Color valueColor)
        {
            Fill(r, CCard, 8f);
            Txt(new Rect(r.x + 10, r.y + 6, r.width - 20, 16), label, sSmall, CDim);
            Txt(new Rect(r.x + 10, r.y + 20, r.width - 20, 26), value, sBig, valueColor);
            Txt(new Rect(r.x + 10, r.y + 45, r.width - 20, 15), sub, sSmall, CDim);
        }

        void DrawChart(Rect r)
        {
            Fill(r, CCard, 8f);
            var plot = new Rect(r.x + 40, r.y + 10, r.width - 52, r.height - 24);
            for (int g = 0; g <= 4; g++)
            {
                float v = g / 4f, gy = plot.yMax - v * plot.height;
                Fill(new Rect(plot.x, gy, plot.width, 1), CGrid);
                Txt(new Rect(r.x + 2, gy - 8, 34, 16), $"{v * 100:0}%", sTiny, CDim);
            }
            int n = history.Count + (bucketN > 0 ? 1 : 0);
            if (n == 0) { Txt(plot, "Noch keine Episoden – sobald das Training läuft, wächst hier die Kurve.", sCenterSmall, CDim); return; }

            int slots = Mathf.Max(n, 40);
            float cw = plot.width / slots;
            float gap = cw > 4f ? 1f : 0f;
            for (int i = 0; i < n; i++)
            {
                bool partial = i >= history.Count;
                float rate = partial ? (float)bucketWins / Mathf.Max(1, bucketN) : history[i];
                float h = Mathf.Max(1.5f, rate * plot.height);
                var c = RateColor(rate);
                if (partial) c.a = 0.4f;
                Fill(new Rect(plot.x + i * cw, plot.yMax - h, Mathf.Max(1f, cw - gap), h), c, cw > 6f ? 2f : 0f);
            }
            var mp = Event.current.mousePosition;
            if (plot.Contains(mp))
            {
                int i = Mathf.FloorToInt((mp.x - plot.x) / cw);
                if (i >= 0 && i < n)
                {
                    bool partial = i >= history.Count;
                    float rate = partial ? (float)bucketWins / Mathf.Max(1, bucketN) : history[i];
                    hoverText = partial
                        ? $"Laufender Block ({bucketN} von {bucketSize} Episoden): {rate:P0} Flucht"
                        : $"Episoden {i * bucketSize + 1:N0}–{(i + 1) * bucketSize:N0}: {rate:P0} Flucht";
                    Fill(new Rect(plot.x + i * cw, plot.y, Mathf.Max(1f, cw - gap), plot.height), new Color(1f, 1f, 1f, 0.08f));
                }
            }
        }

        // ------------------------------------------------------------------ Tab: Kampfstile
        void DrawStyles(ref float y, float w)
        {
            const float rankW = 28, nameW = 128, pctW = 48, nW = 62, timeW = 64, dropW = 84;
            float barW = w - rankW - nameW - pctW - nW - timeW - dropW - 12;
            float xBar = rankW + nameW, xPct = xBar + barW + 4, xN = xPct + pctW, xTime = xN + nW, xDrop = xTime + timeW;

            Txt(new Rect(0, y, w, 20), "Rangliste der Kampfstile", sBold, CText);
            y += 24;
            Txt(new Rect(0, y, rankW, 18), "#", sSmall, CDim);
            Txt(new Rect(rankW, y, nameW, 18), "Kampfstil", sSmall, CDim);
            Txt(new Rect(xBar, y, barW, 18), "Erfolgsrate (Flucht)", sSmall, CDim);
            Txt(new Rect(xN, y, nW, 18), "Episoden", sRightSmall, CDim);
            Txt(new Rect(xTime, y, timeW, 18), "Ø Flucht", sRightSmall, CDim);
            Txt(new Rect(xDrop, y, dropW, 18), "1.0x → 1.8x", sRightSmall, CDim);
            y += 22;

            var order = Enumerable.Range(0, EnumCounts.Styles).Where(i => byStyle[i].n > 0).OrderByDescending(i => byStyle[i].Rate).ToList();
            if (order.Count == 0) { Txt(new Rect(0, y, w, 24), "Noch keine Daten – Training oder Heuristik starten.", sText, CDim); y += 26; }
            int rank = 1;
            foreach (int s in order)
            {
                var c = byStyle[s];
                var row = new Rect(0, y, w, 26);
                bool baseline = s == (int)Style.Untrained;
                bool hover = row.Contains(Event.current.mousePosition);
                if (hover || baseline) Fill(row, hover ? CCardHi : new Color(1f, 1f, 1f, 0.035f), 5f);

                Txt(new Rect(4, y, rankW, 26), rank.ToString(), sBold, rank <= 3 ? CWarn : CDim);
                Txt(new Rect(rankW, y, nameW, 26), StyleName(s) + (baseline ? "  (Basis)" : ""), sText, baseline ? CDim : CText);
                var bar = new Rect(xBar, y + 8, barW, 10);
                Fill(bar, CBarBg, 5f);
                Fill(new Rect(bar.x, bar.y, Mathf.Max(3f, bar.width * c.Rate), bar.height), RateColor(c.Rate), 5f);
                Txt(new Rect(xPct, y, pctW, 26), c.Rate.ToString("P0"), sRightBold, CText);
                Txt(new Rect(xN, y, nW, 26), c.n.ToString("N0"), sRightSmall, CDim);
                Txt(new Rect(xTime, y, timeW, 26), c.wins > 0 ? $"{styleEscapeTime[s] / c.wins:0.0} s" : "–", sRightSmall, CText);

                var lo = byStyleMass[s, 0]; var hi = byStyleMass[s, MassBins - 1];
                if (lo.n >= 5 && hi.n >= 5)
                {
                    float d = (hi.Rate - lo.Rate) * 100f;
                    Color dc = d > -15f ? CGood : (d > -35f ? CWarn : CBad);
                    Txt(new Rect(xDrop, y, dropW, 26), $"{d:+0;-0;0} Pkt.", sRightBold, dc);
                }
                else Txt(new Rect(xDrop, y, dropW, 26), "zu wenig", sRightSmall, CDim);

                if (hover)
                    hoverText = $"{StyleName(s)}: {c.wins:N0} von {c.n:N0} Fluchten  ·  gegen 1.0x: {(lo.n > 0 ? lo.Rate.ToString("P0") : "–")}, gegen 1.8x: {(hi.n > 0 ? hi.Rate.ToString("P0") : "–")}";
                y += 28;
                rank++;
            }

            y += 8;
            Txt(new Rect(0, y, w, 64),
                "1.0x → 1.8x: um wie viele Prozentpunkte die Erfolgsrate sinkt, wenn die grössere Person statt gleich schwer " +
                "1.8-mal so schwer ist. Je näher an 0, desto weniger hängt der Stil von Kraft und Grösse ab. " +
                "\"Untrainiert\" ist die Vergleichsbasis.", sWrap, CDim);
            y += 66;
        }

        // ------------------------------------------------------------------ Tab: Heatmap
        void DrawHeatmap(ref float y, float w)
        {
            if (FlatButton(new Rect(0, y, 160, 26), "Stil × Szenario", matrixMode == 0)) matrixMode = 0;
            if (FlatButton(new Rect(166, y, 160, 26), "Stil × Grösse", matrixMode == 1)) matrixMode = 1;
            y += 36;

            int cols = matrixMode == 0 ? EnumCounts.Scenarios : MassBins;
            const float nameW = 120, totalW = 60, cellH = 26;
            float cellW = (w - nameW - totalW - 8) / cols;

            for (int c = 0; c < cols; c++)
                Txt(new Rect(nameW + c * cellW, y, cellW, 20), matrixMode == 0 ? ScenarioShort[c] : MassLabel(c), sCenterSmall, CDim);
            Txt(new Rect(w - totalW, y, totalW, 20), "Gesamt", sCenterSmall, CDim);
            y += 22;

            var order = Enumerable.Range(0, EnumCounts.Styles).Where(i => byStyle[i].n > 0).OrderByDescending(i => byStyle[i].Rate).ToList();
            if (order.Count == 0) { Txt(new Rect(0, y, w, 24), "Noch keine Daten.", sText, CDim); y += 26; }

            foreach (int s in order)
            {
                Txt(new Rect(0, y, nameW - 6, cellH), StyleName(s), sText, CText);
                for (int c = 0; c < cols; c++)
                {
                    var k = matrixMode == 0 ? byStyleScenario[s, c] : byStyleMass[s, c];
                    string colName = matrixMode == 0 ? ScenarioName(c) : MassLabel(c) + " so schwer";
                    HeatCell(new Rect(nameW + c * cellW, y, cellW, cellH), k, $"{StyleName(s)} · {colName}");
                }
                HeatCell(new Rect(w - totalW, y, totalW, cellH), byStyle[s], $"{StyleName(s)} · alle Lagen");
                y += cellH;
            }

            if (order.Count > 0)
            {
                y += 6;
                Txt(new Rect(0, y, nameW - 6, cellH), "Alle Stile", sBold, CText);
                for (int c = 0; c < cols; c++)
                {
                    var k = matrixMode == 0 ? byScenario[c] : byMass[c];
                    HeatCell(new Rect(nameW + c * cellW, y, cellW, cellH), k, "Alle Stile · " + (matrixMode == 0 ? ScenarioName(c) : MassLabel(c)));
                }
                HeatCell(new Rect(w - totalW, y, totalW, cellH), total, "Alle Episoden");
                y += cellH;
            }

            // Legende
            y += 14;
            Txt(new Rect(0, y, 120, 16), "Flucht gelingt:", sSmall, CDim);
            var lg = new Rect(120, y + 3, Mathf.Min(260f, w - 200f), 10);
            const int segs = 24;
            for (int i = 0; i < segs; i++)
                Fill(new Rect(lg.x + i * lg.width / segs, lg.y, lg.width / segs + 0.5f, lg.height), RateColor(i / (segs - 1f)));
            Txt(new Rect(lg.x - 4, y + 14, 40, 14), "0%", sSmall, CDim);
            Txt(new Rect(lg.xMax - 40, y + 14, 44, 14), "100%", sRightSmall, CDim);
            y += 34;

            if (matrixMode == 0)
            {
                Txt(new Rect(0, y, w, 48),
                    "Hand = Handgelenk gepackt · Wand = an die Wand gedrückt · Hinten = Umklammerung von hinten · " +
                    "Würgen = Würgegriff vorne · Boden = grössere Person sitzt oben · Ecke = in der Ecke mit Schlägen", sWrap, CDim);
                y += 50;
            }
            else
            {
                Txt(new Rect(0, y, w, 32), "Spalten: wie viel schwerer die grössere, kräftigere Person ist als die kleinere, schwächere.", sWrap, CDim);
                y += 34;
            }
        }

        void HeatCell(Rect r, Counter k, string name)
        {
            var inner = new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f);
            bool hover = r.Contains(Event.current.mousePosition);
            if (k.n == 0)
            {
                Fill(inner, CCard, 4f);
                Txt(inner, "–", sCenterSmall, CDim);
            }
            else
            {
                var c = RateColor(k.Rate);
                if (k.n < 10) c.a = 0.55f; // wenig Daten → blasser
                Fill(inner, c, 4f);
                Txt(inner, k.Rate.ToString("P0"), sCenterBold, CInk);
            }
            if (hover)
            {
                Fill(new Rect(inner.x, inner.yMax - 2, inner.width, 2), Color.white);
                hoverText = k.n == 0 ? $"{name}: noch keine Episoden" : $"{name}: {k.Rate:P1} Flucht  ({k.wins:N0} von {k.n:N0}){(k.n < 10 ? "  – noch wenig Daten" : "")}";
            }
        }

        // ------------------------------------------------------------------ Tab: Techniken
        static readonly string[] TechHeaders = { "Technik", "benutzt", "Treffer", "löst Griff", "wirft um", "dreht", "entscheidend" };

        static long[] Row(long[,] a, int style)
        {
            var r = new long[a.GetLength(1)];
            for (int i = 0; i < r.Length; i++) r[i] = a[style, i];
            return r;
        }

        void DrawTechniques(ref float y, float w)
        {
            // Stil-Auswahl: Rangliste aller Stile zusammen oder nur eines Stils (mit allen seinen Techniken)
            {
                float bx = 0f, bh = 24f;
                if (FlatButton(new Rect(bx, y, 64, bh), "Alle", techStyle < 0)) { techStyle = -1; scroll = Vector2.zero; }
                bx += 70f;
                for (int st = 0; st < EnumCounts.Styles; st++)
                {
                    if (byStyle[st].n == 0 && techStyle != st) continue;
                    string label = StyleNames[st];
                    float bw = Mathf.Max(56f, 10f + label.Length * 7.2f);
                    if (bx + bw > w) { bx = 0f; y += bh + 4f; }
                    if (FlatButton(new Rect(bx, y, bw, bh), label, techStyle == st)) { techStyle = st; scroll = Vector2.zero; }
                    bx += bw + 6f;
                }
                y += bh + 10f;
            }
            var uses = techStyle < 0 ? this.uses : Row(usesS, techStyle);
            var hits = techStyle < 0 ? this.hits : Row(hitsS, techStyle);
            var releases = techStyle < 0 ? this.releases : Row(releasesS, techStyle);
            var knockdowns = techStyle < 0 ? this.knockdowns : Row(knockdownsS, techStyle);
            var decisive = techStyle < 0 ? this.decisive : Row(decisiveS, techStyle);
            var wallTurns = techStyle < 0 ? this.wallTurns : Row(wallTurnsS, techStyle);
            Style selStyle = techStyle < 0 ? Style.Mixed : (Style)techStyle;

            float[] colW = { 136, 70, 62, 76, 66, 52, 0 };
            colW[6] = w - colW.Take(6).Sum();
            float[] colX = new float[colW.Length];
            for (int i = 1; i < colW.Length; i++) colX[i] = colX[i - 1] + colW[i - 1];

            // Kopfzeile (anklickbar zum Sortieren)
            for (int i = 0; i < TechHeaders.Length; i++)
            {
                var hr = new Rect(colX[i], y, colW[i], 24);
                bool active = sortCol == i;
                string arrow = active ? (sortDesc ? " ▼" : " ▲") : "";
                if (hr.Contains(Event.current.mousePosition)) Fill(hr, CCardHi, 4f);
                Txt(new Rect(hr.x + 4, hr.y, hr.width - 8, hr.height), TechHeaders[i] + arrow,
                    i == 0 ? sBold : sRightBold, active ? CAccent : CDim);
                if (GUI.Button(hr, GUIContent.none, GUIStyle.none))
                {
                    if (sortCol == i) sortDesc = !sortDesc; else { sortCol = i; sortDesc = i != 0; }
                }
            }
            y += 28;

            long decTotal = decisive.Sum();
            // pro Stil: alle Techniken des Stils (auch noch nie benutzte), sonst nur benutzte
            var rows = techStyle >= 0
                ? TechniqueLibrary.TechniquesOf(selStyle).Where(i => uses[i] > 0 || !(TechniqueLibrary.All[i].IsGuard || TechniqueLibrary.All[i].IsStandUp)).ToList()
                : Enumerable.Range(1, TechniqueLibrary.Count - 1).Where(i => uses[i] > 0).ToList();
            System.Func<long, long, float> rate = (a, b) => b > 0 ? (float)a / b : 0f;
            System.Func<int, float> key = i =>
            {
                switch (sortCol)
                {
                    case 1: return uses[i];
                    case 2: return rate(hits[i], uses[i]);
                    case 3: return rate(releases[i], uses[i]);
                    case 4: return knockdowns[i];
                    case 5: return wallTurns[i];
                    case 6: return decTotal == 0 ? 0f : (float)decisive[i] / decTotal;
                    default: return 0f;
                }
            };
            if (sortCol == 0)
                rows = (sortDesc ? rows.OrderByDescending(i => TechniqueLibrary.All[i].Name) : rows.OrderBy(i => TechniqueLibrary.All[i].Name)).ToList();
            else
                rows = (sortDesc ? rows.OrderByDescending(key).ThenByDescending(i => uses[i]) : rows.OrderBy(key).ThenBy(i => uses[i])).ToList();

            if (rows.Count == 0) { Txt(new Rect(0, y, w, 24), "Noch keine Techniken benutzt.", sText, CDim); y += 26; }

            long maxDec = rows.Count > 0 ? rows.Max(i => decisive[i]) : 0;
            int n = 0;
            foreach (int i in rows)
            {
                var t = TechniqueLibrary.All[i];
                var row = new Rect(0, y, w, 24);
                bool hover = row.Contains(Event.current.mousePosition);
                if (hover) Fill(row, CCardHi, 4f);
                else if (n % 2 == 1) Fill(row, new Color(1f, 1f, 1f, 0.03f), 4f);

                float hitRate = rate(hits[i], uses[i]);
                float relRate = rate(releases[i], uses[i]);
                float decRate = decTotal == 0 ? 0f : (float)decisive[i] / decTotal;

                string tName = techStyle >= 0 ? TechniqueAnimations.DisplayName(t.Name, selStyle) : t.Name;
                Txt(new Rect(colX[0] + 4, y, colW[0] - 4, 24), tName, sText, t.IsDirty ? CDirty : (uses[i] == 0 ? CDim : CText));
                Txt(new Rect(colX[1], y, colW[1] - 4, 24), uses[i].ToString("N0"), sRight, CText);
                Txt(new Rect(colX[2], y, colW[2] - 4, 24), hitRate.ToString("P0"), sRight, CText);
                Txt(new Rect(colX[3], y, colW[3] - 4, 24), relRate.ToString("P0"), sRight, relRate > 0.15f ? CGood : CText);
                Txt(new Rect(colX[4], y, colW[4] - 4, 24), knockdowns[i].ToString("N0"), sRight, CText);
                Txt(new Rect(colX[5], y, colW[5] - 4, 24), wallTurns[i].ToString("N0"), sRight, CText);

                var bar = new Rect(colX[6] + 10, y + 8, colW[6] - 60, 8);
                Fill(bar, CBarBg, 4f);
                if (maxDec > 0) Fill(new Rect(bar.x, bar.y, bar.width * decisive[i] / (float)maxDec, bar.height), CAccent, 4f);
                Txt(new Rect(bar.xMax, y, 46, 24), decRate.ToString("P0"), sRightBold, CText);

                if (hover) hoverText = $"{t.Name}: {t.Description}{(t.IsDirty ? "  (Strassen-Trick)" : "")}{(t.IsExtended ? "  (erweiterter Katalog)" : "")}";
                y += 25;
                n++;
            }
            if (decTotal > 0 && decisive[0] > 0)
            {
                Txt(new Rect(4, y, colW[0], 24), "(nur Bewegung)", sText, CDim);
                Txt(new Rect(colX[6], y, colW[6] - 4, 24), ((float)decisive[0] / decTotal).ToString("P0"), sRightBold, CDim);
                y += 25;
            }

            y += 10;
            Txt(new Rect(0, y, w, 110),
                "benutzt = wie oft eingesetzt · Treffer = Anteil Einsätze, die getroffen haben · " +
                "löst Griff = Anteil Einsätze, die einen Griff gelöst haben · wirft um = grössere Person zu Boden gebracht · " +
                "dreht = Position an der Wand umgedreht (Underhook) · entscheidend = Anteil der gelungenen Fluchten, bei denen " +
                "diese Technik die letzte wirksame Aktion war. Orange = Strassen-Trick. Spaltenkopf anklicken zum Sortieren. " +
                "Oben einen Stil wählen = Rangliste nur für diesen Stil (grau = noch nie benutzt). Rangliste ohne Training: docs/TECHNIKEN.md.",
                sWrap, CDim);
            y += 112;
        }

        // ================================================================== Tab: RL live (Begriffe aus den Kursfolien, live)
        readonly List<float> returnHistory = new List<float>();
        int returnBucketSize = 20, returnBucketN;
        float returnBucketSum, sumReturn, lastReturn;
        int nReturn;
        readonly Queue<int> recentTech = new Queue<int>();
        readonly int[] techCount = new int[TechniqueLibrary.Count];
        const int TechWindow = 600;
        readonly List<float> entropyHistory = new List<float>();
        int decisionsSinceEntropy;
        static readonly string[] MoveNames = { "stehen bleiben", "weg vom Gegner", "zum Gegner", "seitlich links", "seitlich rechts" };

        void OnDecision(int move, int tech)
        {
            if (tech < 0 || tech >= techCount.Length) return;
            recentTech.Enqueue(tech); techCount[tech]++;
            while (recentTech.Count > TechWindow) techCount[recentTech.Dequeue()]--;
            if (++decisionsSinceEntropy >= 200)
            {
                decisionsSinceEntropy = 0;
                entropyHistory.Add(TechEntropy());
                if (entropyHistory.Count >= MaxBuckets)
                {
                    var merged = new List<float>();
                    for (int i = 0; i + 1 < entropyHistory.Count; i += 2) merged.Add((entropyHistory[i] + entropyHistory[i + 1]) * 0.5f);
                    entropyHistory.Clear(); entropyHistory.AddRange(merged);
                }
            }
        }

        void OnEpisodeReturn(DefenderAgent agent, float g)
        {
            sumReturn += g; nReturn++; lastReturn = g;
            returnBucketSum += g; returnBucketN++;
            if (returnBucketN >= returnBucketSize)
            {
                returnHistory.Add(returnBucketSum / returnBucketN);
                returnBucketN = 0; returnBucketSum = 0f;
                if (returnHistory.Count >= MaxBuckets)
                {
                    var merged = new List<float>();
                    for (int i = 0; i + 1 < returnHistory.Count; i += 2) merged.Add((returnHistory[i] + returnHistory[i + 1]) * 0.5f);
                    returnHistory.Clear(); returnHistory.AddRange(merged);
                    returnBucketSize *= 2;
                }
            }
        }

        /// <summary>Vielfalt der gewählten Techniken (Shannon-Entropie, 0 = immer dieselbe, 1 = alle gleich oft).</summary>
        float TechEntropy()
        {
            int n = recentTech.Count;
            if (n == 0) return 0f;
            double h = 0;
            foreach (int c in techCount)
                if (c > 0) { double p = (double)c / n; h -= p * System.Math.Log(p); }
            return (float)(h / System.Math.Log(techCount.Length));
        }

        static void Wilson(int wins, int n, out float lo, out float hi)
        {
            if (n == 0) { lo = 0f; hi = 0f; return; }
            const double z = 1.96;
            double p = (double)wins / n, d = 1 + z * z / n;
            double c = (p + z * z / (2 * n)) / d, m = z * System.Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / d;
            lo = (float)System.Math.Max(0, c - m); hi = (float)System.Math.Min(1, c + m);
        }

        /// <summary>Mocap-Vorschau für die gewählte Arena ein-/ausschalten (alle echten Bewegungen nacheinander).</summary>
        void ToggleMocapPreview()
        {
            if (views.Count == 0) return;
            MocapPreview.Toggle(views[Mathf.Clamp(selected, 0, views.Count - 1)]);
            if (MocapPreview.Active != null) visible = false; // Dashboard einklappen, damit man die Figuren sieht
        }

        /// <summary>Läuft gerade das kalibrierte Modell? (Knopf hat Vorrang, sonst Config der gewählten Arena)</summary>
        bool CalibratedNow()
        {
            if (DefenderAgent.CalibratedOverride >= 0) return DefenderAgent.CalibratedOverride == 1;
            if (views.Count == 0 || selected >= views.Count) return false;
            var v = views[selected];
            return v != null && v.agent != null && v.agent.Sim != null && v.agent.Sim.S.Calibrated;
        }

        string ModeText(DefenderAgent a)
        {
            var bp = a.GetComponent<BehaviorParameters>();
            if (bp == null) return "–";
            string model = bp.Model != null ? bp.Model.name : null;
            switch (bp.BehaviorType)
            {
                case BehaviorType.HeuristicOnly: return "Heuristik: feste Regel, lernt nicht (Baseline)";
                case BehaviorType.InferenceOnly: return "Inference: Modell „" + (model ?? "–") + "“ wird angewendet, lernt nicht";
                default:
                    if (Academy.IsInitialized && Academy.Instance.IsCommunicatorOn) return "Training: mit Python (mlagents-learn) verbunden, PPO lernt";
                    return model != null ? "Inference: Modell „" + model + "“ (kein Trainer verbunden)" : "Heuristik (kein Trainer und kein Modell)";
            }
        }

        void KeyVal(ref float y, float w, string key, string val, Color? valColor = null)
        {
            Txt(new Rect(0, y, 150, 20), key, sSmall, CDim);
            float h = Mathf.Max(20f, sWrap.CalcHeight(new GUIContent(val), w - 150));
            Txt(new Rect(150, y + 2, w - 150, h), val, sWrap, valColor ?? CText);
            y += h + 4f;
        }

        static void ArrowH(float x1, float x2, float y, Color c)
        {
            float a = Mathf.Min(x1, x2), b = Mathf.Max(x1, x2);
            Fill(new Rect(a, y - 1, b - a, 2), c);
            bool right = x2 > x1;
            for (int k = 0; k < 6; k++)
            {
                float hx = right ? x2 - 7 + k : x2 + 6 - k;
                Fill(new Rect(hx, y - 6 + k, 1, 12 - 2 * k), c);
            }
        }

        void DrawRlLive(ref float y, float w)
        {
            if (views.Count == 0 || views[selected] == null || views[selected].agent == null || views[selected].agent.Sim == null)
            {
                Txt(new Rect(0, y, w, 24), "Keine Arena gefunden.", sText, CDim); y += 26; return;
            }
            var a = views[selected].agent;
            var s = a.Sim;
            Txt(new Rect(0, y, w, 18), $"Arena {selected + 1} von {views.Count} (wechseln im Live-Panel)  ·  Begriffe wie in den Kursfolien", sSmall, CDim);
            y += 20;

            // --- Agent und Umwelt (Woche 1)
            Section(ref y, w, "Agent und Umwelt", "Woche 1: in jedem Schritt t Aktion, dann Zustand + Reward");
            {
                float bw = w * 0.3f, top = y + 6, bh = 92;
                var agentBox = new Rect(0, top, bw, bh);
                var envBox = new Rect(w - bw, top, bw, bh);
                Fill(agentBox, new Color(CDefender.r, CDefender.g, CDefender.b, 0.18f), 8f);
                Fill(envBox, new Color(CAttacker.r, CAttacker.g, CAttacker.b, 0.16f), 8f);
                Txt(new Rect(agentBox.x + 10, top + 8, bw - 20, 20), "Agent", sBold, CText);
                Txt(new Rect(agentBox.x + 10, top + 30, bw - 20, 54), "kleinere Person\nPolicy π(a|s)\nneuronales Netz (PPO)", sWrap, CDim);
                Txt(new Rect(envBox.x + 10, top + 8, bw - 20, 20), "Umwelt", sBold, CText);
                Txt(new Rect(envBox.x + 10, top + 30, bw - 20, 54), "Kampfsimulation\ngrössere Person (Skript)\nWände, Griffe, Treffer", sWrap, CDim);

                float ax1 = bw + 10, ax2 = w - bw - 10;
                string tech = a.LastTechnique > 0 && a.LastTechnique < TechniqueLibrary.Count
                    ? TechniqueAnimations.DisplayName(TechniqueLibrary.All[a.LastTechnique].Name, s.Style) : "keine Technik";
                string move = a.LastMove >= 0 && a.LastMove < MoveNames.Length ? MoveNames[a.LastMove] : "–";
                Txt(new Rect(ax1, top + 2, ax2 - ax1, 16), "Aktion a_t", sCenterSmall, CDim);
                ArrowH(ax1, ax2, top + 24, CDefender);
                Txt(new Rect(ax1, top + 30, ax2 - ax1, 16), move + " + " + tech, sCenterSmall, CText);

                Txt(new Rect(ax1, top + 50, ax2 - ax1, 16), "Zustand s_t+1 und Reward r_t+1", sCenterSmall, CDim);
                ArrowH(ax2, ax1, top + 72, CAttacker);
                Txt(new Rect(ax1, top + 76, ax2 - ax1, 16), $"r = {a.LastReward:+0.000;-0.000;0.000}   ·   Schritt t = {a.DecisionCount}   ·   {s.Time:0.0} s",
                    sCenterSmall, a.LastReward > 0.001f ? CGood : (a.LastReward < -0.01f ? CBad : CText));
                y = top + bh + 8;
            }

            // --- MDP (Woche 6)
            Section(ref y, w, "Das MDP dieser Arena", "Woche 6: S, A, P, R, γ");
            int allowed = 0;
            for (int i = 1; i < TechniqueLibrary.Count; i++) if (s.IsTechniqueAvailable(i)) allowed++;
            KeyVal(ref y, w, "S  Zustand", $"47 Werte, u. a.: Griff {GripName(s.Grip)}, Abstand {s.Distance:0.0} m, Gesundheit {s.DefHealth:P0}, " +
                                             $"Ausdauer {s.DefStamina:P0}, Platz hinter dir {s.SpaceBehind():0.0} m, Zeit {s.Time:0.0}/{s.S.MaxEpisodeTime:0} s");
            KeyVal(ref y, w, "A  Aktionen", $"5 Bewegungen × {TechniqueLibrary.Count} Techniken. Action Masking: jetzt erlaubt {allowed} Techniken" +
                                             (s.DefBusy > 0f ? " (eine Technik läuft gerade, darum alles gesperrt)" : ""));
            // Chips: Techniken des Stils, grün = jetzt erlaubt
            {
                float cx = 150, cy = y;
                for (int i = 1; i < TechniqueLibrary.Count; i++)
                {
                    var t = TechniqueLibrary.All[i];
                    if (!TechniqueLibrary.Allowed(t, s.Style, s.S.DirtyTricksForAll, s.S.ExtendedTechniques)) continue;
                    string label = TechniqueAnimations.DisplayName(t.Name, s.Style);
                    float cw = sSmall.CalcSize(new GUIContent(label)).x + 14;
                    if (cx + cw > w) { cx = 150; cy += 22; }
                    bool ok = s.IsTechniqueAvailable(i);
                    var r = new Rect(cx, cy, cw, 19);
                    Fill(r, ok ? new Color(CGood.r, CGood.g, CGood.b, 0.28f) : CCard, 9f);
                    Txt(r, label, sCenterSmall, ok ? CText : CDim);
                    if (r.Contains(Event.current.mousePosition)) hoverText = $"{label}: {t.Description}  ·  {(ok ? "jetzt erlaubt" : "in dieser Lage gesperrt (Action Masking)")}";
                    cx += cw + 4;
                }
                y = cy + 26;
            }
            KeyVal(ref y, w, "P  Übergänge", "die Kampfsimulation: zufällig (Treffer gelingt oder nicht) und dem Agenten unbekannt, darum modellfrei");
            KeyVal(ref y, w, "R  Reward", "Flucht +1 · Griff gelöst +0.2 · Umwurf +0.1 · ausgeschaltet +0.3 · Schaden −0.5 pro Einheit · " +
                                         "Position verschlechtert −0.3 / verbessert +0.1 · Scheitern −1 · jeder Schritt −0.001");
            KeyVal(ref y, w, "γ  Diskont", "0.99 (config/selfdefense_ppo.yaml): eine Flucht 100 Schritte (10 s) später zählt noch 0.99^100 ≈ 37 %");

            // --- Reward-Zerlegung (Woche 1: Reward Engineering)
            Section(ref y, w, "Reward dieser Episode", "Woche 1: Reward Engineering");
            {
                var p = a.EpisodeParts;
                string[] names = { "Flucht", "Griff gelöst", "Umwurf", "ausgeschaltet", "Schaden", "Position", "Scheitern", "Zeit (pro Schritt)" };
                float[] vals = { p.Escape, p.GripReleased, p.Knockdown, p.Incapacitated, p.Damage, p.Position, p.Fail, p.Time };
                float max = 0.3f;
                foreach (var v in vals) max = Mathf.Max(max, Mathf.Abs(v));
                float labelW = 150, mid = labelW + (w - labelW - 70) * 0.5f, half = (w - labelW - 70) * 0.5f;
                for (int i = 0; i < names.Length; i++)
                {
                    Txt(new Rect(0, y, labelW, 18), names[i], sSmall, CDim);
                    Fill(new Rect(mid, y + 1, 1, 16), CGrid);
                    float len = half * Mathf.Abs(vals[i]) / max;
                    if (vals[i] > 0f) Fill(new Rect(mid, y + 4, len, 10), CGood, 3f);
                    else if (vals[i] < 0f) Fill(new Rect(mid - len, y + 4, len, 10), CBad, 3f);
                    Txt(new Rect(w - 66, y, 66, 18), vals[i].ToString("+0.000;-0.000;0"), sRightSmall, vals[i] == 0f ? CDim : CText);
                    y += 19;
                }
                Txt(new Rect(0, y + 2, w, 18), $"Return bisher G = Σ r = {p.Total:+0.000;-0.000;0.000}   ·   letzte Episode: {a.LastEpisodeParts.Total:+0.00;-0.00;0.00}", sBold, CText);
                y += 26;
            }

            // --- Return pro Schritt der letzten Episode (Woche 1: Value Function, Diskontfaktor)
            Section(ref y, w, "Was jeder Moment wert war (letzte Episode)", "Woche 1: Return G_t = r_t+1 + γ·r_t+2 + … mit γ = 0.99");
            {
                var r = a.LastEpisodeStepRewards;
                var chart = new Rect(0, y, w, 110);
                Fill(chart, CCard, 8f);
                if (r == null || r.Length == 0) Txt(chart, "Noch keine Episode beendet.", sCenterSmall, CDim);
                else
                {
                    var g = new float[r.Length];
                    float acc = 0f;
                    for (int i = r.Length - 1; i >= 0; i--) { acc = r[i] + 0.99f * acc; g[i] = acc; }
                    float gmax = 0.2f;
                    foreach (var v in g) gmax = Mathf.Max(gmax, Mathf.Abs(v));
                    var plot = new Rect(chart.x + 8, chart.y + 8, chart.width - 16, chart.height - 16);
                    float zero = plot.y + plot.height * 0.5f, colW = plot.width / Mathf.Max(g.Length, 40);
                    Fill(new Rect(plot.x, zero, plot.width, 1), CGrid);
                    for (int i = 0; i < g.Length; i++)
                    {
                        float h = plot.height * 0.5f * Mathf.Abs(g[i]) / gmax;
                        var col = g[i] >= 0f ? CGood : CBad;
                        Fill(g[i] >= 0f ? new Rect(plot.x + i * colW, zero - h, Mathf.Max(1f, colW - 0.5f), h)
                                        : new Rect(plot.x + i * colW, zero, Mathf.Max(1f, colW - 0.5f), h), col);
                    }
                    var mp = Event.current.mousePosition;
                    if (plot.Contains(mp))
                    {
                        int i = Mathf.FloorToInt((mp.x - plot.x) / colW);
                        if (i >= 0 && i < g.Length) hoverText = $"Schritt {i + 1} ({(i + 1) * 0.1f:0.0} s): Reward r = {r[i]:+0.000;-0.000;0}, Return ab hier G = {g[i]:+0.000;-0.000;0}";
                    }
                }
                y += 116;
                Txt(new Rect(0, y, w, 34), "Grün = von hier aus ging es gut aus (positiver Return), rot = schlecht. Genau diese Grösse schätzt der Critic von PPO als Value Function V(s).", sWrap, CDim);
                y += 36;
            }

            // --- Lernkurve Return (wie TensorBoard)
            Section(ref y, w, "Lernkurve: Ø Return pro Episode", $"je {returnBucketSize} Episoden · wie „Cumulative Reward“ in TensorBoard");
            DrawSignedChart(new Rect(0, y, w, 110), returnHistory, returnBucketN > 0 ? returnBucketSum / returnBucketN : float.NaN, returnBucketSize, "Ø Return");
            y += 118;

            // --- Exploration (Woche 11)
            Section(ref y, w, "Exploration und Exploitation", "Woche 11: ε-greedy, Softmax, UCB");
            float ent = TechEntropy();
            Meter(ref y, 0, w, "Vielfalt", ent, ent.ToString("P0"), CAccent);
            {
                var chart = new Rect(0, y, w, 70);
                Fill(chart, CCard, 8f);
                if (entropyHistory.Count == 0) Txt(chart, "Verlauf erscheint nach 200 Entscheidungen.", sCenterSmall, CDim);
                else
                {
                    var plot = new Rect(chart.x + 8, chart.y + 6, chart.width - 16, chart.height - 12);
                    float cw = plot.width / Mathf.Max(entropyHistory.Count, 40);
                    for (int i = 0; i < entropyHistory.Count; i++)
                    {
                        float h = Mathf.Max(1f, entropyHistory[i] * plot.height);
                        Fill(new Rect(plot.x + i * cw, plot.yMax - h, Mathf.Max(1f, cw - 0.5f), h), new Color(CAccent.r, CAccent.g, CAccent.b, 0.8f));
                    }
                }
                y += 76;
            }
            Txt(new Rect(0, y, w, 50), "Vielfalt = wie verschieden die gewählten Techniken sind (letzte 600 Entscheidungen). Hoch = probiert viel aus " +
                                       "(Exploration), sinkt im Training = nutzt Gelerntes (Exploitation). PPO wählt nach Wahrscheinlichkeiten wie Softmax, " +
                                       "plus Entropie-Bonus β = 0.005.", sWrap, CDim);
            y += 52;
            {
                var top = Enumerable.Range(0, techCount.Length).Where(i => techCount[i] > 0).OrderByDescending(i => techCount[i]).Take(5).ToList();
                int n = Mathf.Max(1, recentTech.Count);
                foreach (int i in top)
                {
                    string label = i == 0 ? "keine Technik" : TechniqueAnimations.DisplayName(TechniqueLibrary.All[i].Name, s.Style);
                    Meter(ref y, 0, w, label, techCount[i] / (float)n, ((float)techCount[i] / n).ToString("P0"), CAccent);
                }
            }

            // --- Algorithmus und Modus (Woche 3/4, 11)
            Section(ref y, w, "Algorithmus und Modus", "Woche 3/4 und 11");
            KeyVal(ref y, w, "Methode", "PPO: modellfrei, policy-basiert, Actor-Critic (Actor = Policy, Critic = Value Function)");
            KeyVal(ref y, w, "Ablauf", "Initialize → Evaluate Policy → Choose Action → Perform Action → Observe Return → Update Policy " +
                                       "(Update nach 10 240 gesammelten Schritten, Gradientenabstieg)");
            KeyVal(ref y, w, "Modus jetzt", ModeText(a), CAccent);

            // --- Evaluation (Woche 7)
            Section(ref y, w, "Evaluation", "Woche 7: Erfolgsrate über Test-Episoden");
            Wilson(total.wins, total.n, out float lo, out float hi);
            KeyVal(ref y, w, "Erfolgsrate", total.n > 0 ? $"{total.Rate:P1}  (95 %-Konfidenzintervall {lo:P0} bis {hi:P0}, n = {total.n:N0})" : "noch keine Episoden");
            KeyVal(ref y, w, "Ø Return", nReturn > 0 ? $"{sumReturn / nReturn:+0.000;-0.000;0.000}  (letzte Episode {lastReturn:+0.00;-0.00;0.00})" : "–");
            Txt(new Rect(0, y, w, 50), "Für eine faire Auswertung: Behavior Type = Inference Only (kein Lernen mehr, wie ε = 0) und die Auswertungs-Szene, " +
                                       "die alle Kombinationen Stil × Szenario × Grösse gleich oft testet.", sWrap, CDim);
            y += 52;
        }

        /// <summary>Säulendiagramm mit Nulllinie (positive Werte grün, negative rot).</summary>
        void DrawSignedChart(Rect r, List<float> values, float partial, int bucket, string what)
        {
            Fill(r, CCard, 8f);
            int n = values.Count + (float.IsNaN(partial) ? 0 : 1);
            if (n == 0) { Txt(r, "Noch keine Episoden.", sCenterSmall, CDim); return; }
            float max = 0.2f;
            foreach (var v in values) max = Mathf.Max(max, Mathf.Abs(v));
            if (!float.IsNaN(partial)) max = Mathf.Max(max, Mathf.Abs(partial));
            var plot = new Rect(r.x + 40, r.y + 8, r.width - 48, r.height - 16);
            float zero = plot.y + plot.height * 0.5f, cw = plot.width / Mathf.Max(n, 40);
            Fill(new Rect(plot.x, zero, plot.width, 1), CGrid);
            Txt(new Rect(r.x + 2, plot.y - 6, 36, 14), $"+{max:0.0}", sTiny, CDim);
            Txt(new Rect(r.x + 2, zero - 7, 36, 14), "0", sTiny, CDim);
            Txt(new Rect(r.x + 2, plot.yMax - 8, 36, 14), $"−{max:0.0}", sTiny, CDim);
            for (int i = 0; i < n; i++)
            {
                bool part = i >= values.Count;
                float v = part ? partial : values[i];
                float h = Mathf.Max(1f, plot.height * 0.5f * Mathf.Abs(v) / max);
                var c = v >= 0f ? CGood : CBad;
                if (part) c.a = 0.4f;
                Fill(v >= 0f ? new Rect(plot.x + i * cw, zero - h, Mathf.Max(1f, cw - 1f), h)
                             : new Rect(plot.x + i * cw, zero, Mathf.Max(1f, cw - 1f), h), c, cw > 6f ? 2f : 0f);
            }
            var mp = Event.current.mousePosition;
            if (plot.Contains(mp))
            {
                int i = Mathf.FloorToInt((mp.x - plot.x) / cw);
                if (i >= 0 && i < n)
                {
                    float v = i >= values.Count ? partial : values[i];
                    hoverText = i >= values.Count ? $"Laufender Block: {what} {v:+0.00;-0.00;0}" : $"Episoden {i * bucket + 1:N0}–{(i + 1) * bucket:N0}: {what} {v:+0.00;-0.00;0}";
                }
            }
        }

        // ================================================================== Live-Panel
        void SelectArena(int i)
        {
            if (views.Count == 0) return;
            selected = (i % views.Count + views.Count) % views.Count;
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.arena = views[selected];
        }

        void ToggleCameraFollow()
        {
            var main = Camera.main;
            if (main == null || views.Count == 0) return;
            var cam = main.GetComponent<CameraFollow>();
            if (cam == null)
            {
                camHomePos = main.transform.position; camHomeRot = main.transform.rotation; camHomeSaved = true;
                cam = main.gameObject.AddComponent<CameraFollow>();
                cam.arena = views[selected];
                cam.follow = true;
                return;
            }
            cam.follow = !cam.follow;
            if (cam.follow) cam.arena = views[selected];
            else if (camHomeSaved) { main.transform.position = camHomePos; main.transform.rotation = camHomeRot; }
        }

        void DrawLivePanel(float px, float py, float pw)
        {
            if (selected >= views.Count) selected = 0;
            var v = views[selected];
            if (v == null || v.agent == null || v.agent.Sim == null) return;
            var s = v.agent.Sim;

            var r = new Rect(px, py, pw, livePanelHeight);
            Fill(r, CPanel, 12f);
            float x = px + 14, w = pw - 28, y = py + 12;

            Txt(new Rect(x, y, w, 24), "Live-Kampf", sTitle, CText);
            if (views.Count > 1)
            {
                if (FlatButton(new Rect(x + w - 96, y, 26, 24), "<", false)) SelectArena(selected - 1);
                Txt(new Rect(x + w - 70, y, 44, 24), $"{selected + 1}/{views.Count}", sCenterSmall, CDim);
                if (FlatButton(new Rect(x + w - 26, y, 26, 24), ">", false)) SelectArena(selected + 1);
            }
            y += 32;

            Txt(new Rect(x, y, w, 20), StyleName((int)s.Style), sBold, CAccent); y += 20;
            Txt(new Rect(x, y, w, 20), ScenarioName((int)s.Scenario), sText, CText); y += 20;
            if (s.Corridor || s.ClothingGrip || s.HardSurface || s.FreezeLeft > 0f)
            {
                string env = s.Corridor ? "enger Gang (" + (2f * s.HalfX).ToString("0.0") + " m)" : "";
                if (s.ClothingGrip) env += (env.Length > 0 ? "  ·  " : "") + "Griff in die Kleidung";
                if (s.HardSurface) env += (env.Length > 0 ? "  ·  " : "") + "harter Boden";
                if (s.FreezeLeft > 0f) env += (env.Length > 0 ? "  ·  " : "") + "Schrecksekunde";
                Txt(new Rect(x, y, w, 18), env, sSmall, CWarn); y += 18;
            }
            if (s.S.Calibrated)
            {
                Txt(new Rect(x, y, w, 18), $"Grössere Person: {s.MassRatio:0.00}x so schwer, Arme {s.StrengthUpper:0.00}x, Beine {s.StrengthLower:0.00}x so stark", sSmall, CDim); y += 18;
                Txt(new Rect(x, y, w, 18), "Modell kalibriert: Kraftstudien, UFC-Trefferquoten, Motion Capture", sSmall, CAccent); y += 24;
            }
            else
            {
                Txt(new Rect(x, y, w, 18), $"Grössere Person: {s.MassRatio:0.00}x so schwer, {s.StrengthRatio:0.00}x so stark", sSmall, CDim); y += 24;
            }

            Meter(ref y, x, w, "Zeit", s.Time / Mathf.Max(0.01f, s.S.MaxEpisodeTime), $"{s.Time:0.0} / {s.S.MaxEpisodeTime:0} s", CAccent);

            y += 6;
            Fill(new Rect(x, y + 5, 8, 8), CDefender, 4f);
            Txt(new Rect(x + 14, y, w, 18), "Kleinere, schwächere Person" + (s.DefGrounded ? "  ·  am Boden" : ""), sBold, CText); y += 22;
            if (s.S.Experience != Experience.Experte || s.S.Stress)
            {
                Txt(new Rect(x, y, w, 18), "Erfahrung: " + ExperienceName(s.S.Experience) + (s.S.Stress ? "  ·  unter Stress" : ""), sSmall, CDim); y += 18;
            }
            Meter(ref y, x, w, "Gesundheit", s.DefHealth, s.DefHealth.ToString("P0"), RateColor(s.DefHealth));
            Meter(ref y, x, w, "Ausdauer", s.DefStamina, s.DefStamina.ToString("P0"), CAccent);

            y += 6;
            string attState = s.AttDown > 0f ? "  ·  am Boden" : (s.AttStun > 0f ? "  ·  benommen" : "");
            Fill(new Rect(x, y + 5, 8, 8), CAttacker, 4f);
            Txt(new Rect(x + 14, y, w, 18), "Grössere, kräftigere Person" + attState, sBold, CText); y += 22;
            if (s.S.AttackerTypes)
            {
                Txt(new Rect(x, y, w, 18), "Typ: " + AttackerName(s.Attacker), sSmall, s.Attacker == AttackerKind.Kampferfahren ? CDirty : CDim); y += 18;
            }
            float attHealth = Mathf.Clamp01(1f - s.AttDamage);
            Meter(ref y, x, w, "Zustand", attHealth, attHealth.ToString("P0"), RateColor(attHealth));
            Meter(ref y, x, w, "Gleichgewicht", s.AttBalance, s.AttBalance.ToString("P0"), CWarn);

            y += 6;
            Txt(new Rect(x, y, w, 18), "Lage", sBold, CText); y += 22;
            Txt(new Rect(x, y, 96, 18), "Griff", sSmall, CDim);
            Txt(new Rect(x + 96, y, w - 96, 18), GripName(s.Grip), sSmall, s.Grip == GripType.None ? CGood : CDirty); y += 20;
            if (s.Grip != GripType.None) Meter(ref y, x, w, "Griffstärke", s.GripStrength, s.GripStrength.ToString("P0"), CDirty);
            float esc = Mathf.Max(0.1f, s.S.EscapeDistance);
            Meter(ref y, x, w, "Abstand", s.Distance / esc, $"{s.Distance:0.0} / {esc:0} m", s.Distance >= esc * 0.8f ? CGood : CAccent);

            int tech = s.DefTechnique > 0 ? s.DefTechnique : (s.Time - s.LastDefTechniqueTime < 0.6f ? s.LastDefTechnique : 0);
            Txt(new Rect(x, y, 96, 18), "Technik", sSmall, CDim);
            if (tech > 0 && tech < TechniqueLibrary.Count)
            {
                var t = TechniqueLibrary.All[tech];
                Txt(new Rect(x + 96, y, w - 96, 18), TechniqueAnimations.DisplayName(t.Name, s.Style), sBold, t.IsDirty ? CDirty : CText); y += 20;
                Txt(new Rect(x, y, w, 34), t.Description, sWrap, CDim); y += 34;
            }
            else { Txt(new Rect(x + 96, y, w - 96, 18), "–", sSmall, CDim); y += 22; }

            if (lastBySim.TryGetValue(s, out var last))
            {
                y += 4;
                Fill(new Rect(x, y, w, 24), new Color(1f, 1f, 1f, 0.04f), 5f);
                Fill(new Rect(x + 8, y + 8, 8, 8), last.success ? CGood : CBad, 4f);
                Txt(new Rect(x + 22, y, w - 26, 24), "Letzte Episode: " + (last.success ? $"Flucht nach {last.time:0.0} s" : Neutral(last.reason)), sSmall, CText);
                y += 30;
            }

            y += 4;
            var main = Camera.main;
            var follow = main != null ? main.GetComponent<CameraFollow>() : null;
            bool following = follow != null && follow.follow;
            if (FlatButton(new Rect(x, y, w, 26), following ? "Kamera folgt dieser Arena" : "Kamera auf diese Arena", following)) ToggleCameraFollow();
            y += 34;

            if (Event.current.type == EventType.Repaint) livePanelHeight = y - py + 4f;
        }

        // ================================================================== Lebensbalken über den Figuren
        void DrawNameTags(float scale)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var camFollow = cam.GetComponent<CameraFollow>();
            bool few = views.Count <= 2 || (camFollow != null && camFollow.follow);
            foreach (var v in views)
            {
                if (v == null || v.agent == null || v.agent.Sim == null || v.defender == null || v.attacker == null) continue;
                var s = v.agent.Sim;
                bool detail = few && (views.Count <= 2 || v == views[selected]);
                string defSub = null, attSub = null;
                if (detail)
                {
                    int tech = s.DefTechnique > 0 ? s.DefTechnique : (s.Time - s.LastDefTechniqueTime < 0.6f ? s.LastDefTechnique : 0);
                    defSub = tech > 0 && tech < TechniqueLibrary.Count
                        ? TechniqueAnimations.DisplayName(TechniqueLibrary.All[tech].Name, s.Style)
                        : (s.DefGrounded ? "am Boden" : null);
                    attSub = s.AttDown > 0f ? "am Boden" : s.AttStun > 0f ? "benommen" : s.Grip != GripType.None ? GripName(s.Grip) : null;
                }
                Tag(cam, scale, v.defender.HeadPosition + Vector3.up * 0.3f, s.DefHealth, CDefender, detail ? "Kleinere Person · " + StyleName((int)s.Style) : null, defSub);
                Tag(cam, scale, v.attacker.HeadPosition + Vector3.up * 0.3f, 1f - s.AttDamage, CAttacker, detail ? "Grössere Person" : null, attSub);
            }
        }

        void Tag(Camera cam, float scale, Vector3 world, float value, Color team, string title, string sub)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return;
            float x = sp.x / scale, y = (Screen.height - sp.y) / scale;
            float bw = Mathf.Clamp(420f / sp.z, 26f, 96f);
            float bh = bw > 60f ? 7f : 5f;
            var bar = new Rect(x - bw * 0.5f, y - bh, bw, bh);
            Fill(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), new Color(0f, 0f, 0f, 0.6f), 3f);
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(value), bar.height), RateColor(value), 2f);
            Fill(new Rect(bar.x - 2, bar.y - 2, 3, bar.height + 4), team, 1f);
            float ty = bar.y - 4f;
            if (sub != null) { ty -= 16f; TxtShadow(new Rect(x - 110, ty, 220, 16), sub, sCenterSmall, CText); }
            if (title != null) { ty -= 17f; TxtShadow(new Rect(x - 110, ty, 220, 17), title, sCenterBold, team); }
        }

        // ================================================================== Speichern
        string SummaryText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("SelfDefenseRL – Zusammenfassung " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine($"Episoden: {total.n}   Erfolg (Flucht): {total.Rate:P1}   Strassen-Tricks: {(DefenderAgent.DirtyTricksOverride == 1 ? "an" : "aus/Config")}   Modell: {(CalibratedNow() ? "kalibriert (echte Daten)" : "Annahmen")}");
            if (total.wins > 0) sb.AppendLine($"Ø Zeit bis zur Flucht: {sumEscapeTime / total.wins:0.0} s");
            if (total.n > 0) sb.AppendLine($"Ø Zeit an der Wand fixiert: {sumPinned / total.n:0.0} s");

            sb.AppendLine().AppendLine("RANGLISTE KAMPFSTILE (Erfolgsrate, n, Ø Fluchtzeit, Erfolg 1.0x, Erfolg 1.8x)");
            int rank = 1;
            foreach (int s in Enumerable.Range(0, EnumCounts.Styles).Where(i => byStyle[i].n > 0).OrderByDescending(i => byStyle[i].Rate))
            {
                var c = byStyle[s]; var lo = byStyleMass[s, 0]; var hi = byStyleMass[s, MassBins - 1];
                sb.AppendLine($"{rank++,2}. {StyleName(s),-15} {c.Rate,6:P0}  n={c.n,-7} {(c.wins > 0 ? styleEscapeTime[s] / c.wins : 0f),5:0.0} s   {(lo.n > 0 ? lo.Rate.ToString("P0") : "-"),5}  {(hi.n > 0 ? hi.Rate.ToString("P0") : "-"),5}");
            }

            sb.AppendLine().AppendLine("PRO SZENARIO");
            for (int i = 0; i < EnumCounts.Scenarios; i++)
                if (byScenario[i].n > 0) sb.AppendLine($"  {ScenarioName(i),-22} {byScenario[i].Rate,6:P0}  n={byScenario[i].n}");

            sb.AppendLine().AppendLine("PRO GRÖSSENVERHÄLTNIS");
            for (int i = 0; i < MassBins; i++)
                if (byMass[i].n > 0) sb.AppendLine($"  {MassLabel(i),-5} {byMass[i].Rate,6:P0}  n={byMass[i].n}");

            sb.AppendLine().AppendLine("STIL × SZENARIO (Erfolgsrate)");
            sb.Append($"{"",-15}");
            foreach (var n in ScenarioShort) sb.Append($"{n,8}");
            sb.AppendLine();
            for (int s = 0; s < EnumCounts.Styles; s++)
            {
                if (byStyle[s].n == 0) continue;
                sb.Append($"{StyleName(s),-15}");
                for (int c = 0; c < EnumCounts.Scenarios; c++)
                {
                    var k = byStyleScenario[s, c];
                    sb.Append(k.n == 0 ? $"{"-",8}" : $"{k.Rate,8:P0}");
                }
                sb.AppendLine();
            }

            sb.AppendLine().AppendLine("TECHNIKEN (benutzt, Treffer, löst Griff, wirft um, dreht, entscheidend)");
            long decTotal = decisive.Sum();
            foreach (int i in Enumerable.Range(1, TechniqueLibrary.Count - 1).Where(i => uses[i] > 0).OrderByDescending(i => decisive[i]).ThenByDescending(i => uses[i]))
            {
                float dec = decTotal == 0 ? 0f : (float)decisive[i] / decTotal;
                sb.AppendLine($"  {TechniqueLibrary.All[i].Name,-18}{uses[i],9}{(float)hits[i] / uses[i],8:P0}{(float)releases[i] / uses[i],10:P0}{knockdowns[i],9}{wallTurns[i],7}{dec,10:P0}");
            }
            return sb.ToString();
        }

        string HeatmapCsv()
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("style");
            for (int c = 0; c < EnumCounts.Scenarios; c++) sb.Append(',').Append((Scenario)c);
            for (int m = 0; m < MassBins; m++) sb.Append(",mass_").Append((1.0f + 0.2f * m).ToString("0.0", inv));
            sb.AppendLine(",total,n");
            for (int s = 0; s < EnumCounts.Styles; s++)
            {
                if (byStyle[s].n == 0) continue;
                sb.Append((Style)s);
                for (int c = 0; c < EnumCounts.Scenarios; c++) sb.Append(',').Append(byStyleScenario[s, c].n == 0 ? "" : byStyleScenario[s, c].Rate.ToString("0.000", inv));
                for (int m = 0; m < MassBins; m++) sb.Append(',').Append(byStyleMass[s, m].n == 0 ? "" : byStyleMass[s, m].Rate.ToString("0.000", inv));
                sb.Append(',').Append(byStyle[s].Rate.ToString("0.000", inv)).Append(',').Append(byStyle[s].n).AppendLine();
            }
            return sb.ToString();
        }

        void Save()
        {
            string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string txt = Path.Combine(Application.persistentDataPath, $"selfdefense_summary_{stamp}.txt");
            string csv = Path.Combine(Application.persistentDataPath, $"selfdefense_heatmap_{stamp}.csv");
            File.WriteAllText(txt, SummaryText());
            File.WriteAllText(csv, HeatmapCsv());
            Debug.Log($"[SelfDefenseRL] Zusammenfassung gespeichert: {txt}\nHeatmap (CSV): {csv}");
        }
    }
}
