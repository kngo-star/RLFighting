using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SelfDefenseRL
{
    /// <summary>
    /// Schönere Darstellung, nur Optik (keine Auswirkung auf Simulation oder Training):
    ///  - warmes Hauptlicht mit weichen Schatten + kühles Fülllicht, Himmel, Umgebungslicht, Kantenglättung
    ///  - Trainingsmatte als Boden (Matten-Fugen, Mittelkreis), niedrige Randkante (offener Raum), dunkler Hallenboden rundherum
    ///  - Fluchtradius: Ring um den Angreifer – ist die kleinere Person ausserhalb, ist die Flucht gelungen
    /// Wird automatisch in jeder Szene mit Arenen erzeugt; man muss die Szene dafür nicht neu bauen.
    /// Alle Änderungen gelten nur während Play und werden danach zurückgesetzt.
    /// </summary>
    public class SceneLook : MonoBehaviour
    {
        /// <summary>Ring um den Angreifer anzeigen (Schalter im Dashboard).</summary>
        public static bool ShowEscapeRing = true;

        public bool improveLighting = true;
        public bool texturedFloor = true;
        public bool hallFloor = true;
        /// <summary>Offener Raum: Randwände nur als niedrige Kante, damit man beide Personen von jeder Kameraposition frei sieht.
        /// Die Simulation rechnet weiter mit dem Rand (z. B. "gegen die Wand gedrückt"), nur die Optik ist niedriger.</summary>
        public bool openArena = true;
        public float edgeHeight = 0.25f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindFirstObjectByType<ArenaView>() == null) return;
            if (FindFirstObjectByType<SceneLook>() != null) return;
            new GameObject("SceneLook").AddComponent<SceneLook>();
        }

        struct Ring { public ArenaView view; public LineRenderer line; }
        readonly List<Ring> rings = new List<Ring>();
        const int RingSegments = 64;
        readonly Vector3[] ringPoints = new Vector3[RingSegments];

        // QualitySettings gelten projektweit → beim Beenden zurücksetzen
        float oldShadowDistance; ShadowResolution oldShadowRes; int oldAA; bool qualitySaved;

        void Start()
        {
            var views = FindObjectsByType<ArenaView>(FindObjectsSortMode.None);
            if (improveLighting) SetupLighting(views.Length);

            Material floorMat = texturedFloor ? MakeMaterial(MatTexture(), Color.white, 0.12f) : null;
            Material wallMat = texturedFloor ? MakeMaterial(NoiseTexture(new Color(0.48f, 0.49f, 0.53f), 0.05f), Color.white, 0.05f) : null;
            var ringMat = new Material(Shader.Find("Sprites/Default"));

            var bounds = new Bounds();
            bool hasBounds = false;
            foreach (var v in views)
            {
                foreach (Transform child in v.transform)
                {
                    var rend = child.GetComponent<Renderer>();
                    if (rend == null) continue;
                    if (child.name == "Floor" && floorMat != null) rend.sharedMaterial = floorMat;
                    else if (child.name == "Wall")
                    {
                        if (wallMat != null) rend.sharedMaterial = wallMat;
                        if (openArena)
                        {
                            var sc = child.localScale; var lp = child.localPosition;
                            child.localScale = new Vector3(sc.x, edgeHeight, sc.z);
                            child.localPosition = new Vector3(lp.x, edgeHeight * 0.5f, lp.z);
                        }
                    }
                }
                rings.Add(new Ring { view = v, line = CreateRing(v.transform, ringMat) });

                var p = v.transform.position;
                if (!hasBounds) { bounds = new Bounds(p, Vector3.zero); hasBounds = true; }
                else bounds.Encapsulate(p);
            }
            if (hallFloor && hasBounds) CreateHallFloor(bounds);

            // Demo mit einer Arena: Kamera folgt den Figuren (ältere Szenen hatten das noch nicht)
            var main = Camera.main;
            if (views.Length == 1 && main != null && main.GetComponent<CameraFollow>() == null)
                main.gameObject.AddComponent<CameraFollow>().arena = views[0];
        }

        void OnDestroy()
        {
            if (!qualitySaved) return;
            QualitySettings.shadowDistance = oldShadowDistance;
            QualitySettings.shadowResolution = oldShadowRes;
            QualitySettings.antiAliasing = oldAA;
        }

        // ================================================================== Licht
        void SetupLighting(int arenaCount)
        {
            Light sun = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;

            var fill = new GameObject("FillLight").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.SetParent(transform, false);
            fill.transform.rotation = Quaternion.Euler(28f, 145f, 0f);
            fill.color = new Color(0.72f, 0.8f, 1f);
            fill.intensity = 0.25f;
            fill.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.40f, 0.44f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.32f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.22f);

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.025f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 0.75f);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.42f, 0.47f, 0.58f));
                if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.16f, 0.17f, 0.2f));
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 0.9f);
                RenderSettings.skybox = sky;
                RenderSettings.sun = sun;
            }

            if (arenaCount == 1)
            {
                // leichter Dunst in der Ferne (nur Demo, in der Übersicht würde er die hinteren Arenen verschlucken)
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.27f, 0.29f, 0.33f);
                RenderSettings.fogStartDistance = 16f;
                RenderSettings.fogEndDistance = 55f;
            }

            oldShadowDistance = QualitySettings.shadowDistance;
            oldShadowRes = QualitySettings.shadowResolution;
            oldAA = QualitySettings.antiAliasing;
            qualitySaved = true;
            QualitySettings.shadowDistance = arenaCount > 1 ? 140f : 35f;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.antiAliasing = 4;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowMSAA = true;
            }
        }

        // ================================================================== Boden & Wände
        void CreateHallFloor(Bounds b)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "HallFloor";
            go.transform.SetParent(transform, false);
            Object.Destroy(go.GetComponent<Collider>());
            float size = Mathf.Max(b.size.x, b.size.z) + 120f;
            go.transform.position = new Vector3(b.center.x, -0.02f, b.center.z);
            go.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
            var mat = MakeMaterial(GridTexture(), Color.white, 0.2f);
            float tiles = size / 2f; // ein Raster-Feld = 2 m
            if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", new Vector2(tiles, tiles));
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(tiles, tiles));
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Material MakeMaterial(Texture2D tex, Color tint, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>Trainingsmatten 1 × 1 m mit Fugen, dunkler Rand (1 m an der Wand), weisser Mittelkreis.</summary>
        static Texture2D MatTexture()
        {
            const int size = 1024, tiles = 8, tp = size / tiles;
            var px = new Color32[size * size];
            var a = new Color(0.62f, 0.57f, 0.48f);
            var b = new Color(0.56f, 0.52f, 0.44f);
            var border = new Color(0.27f, 0.29f, 0.33f);
            var seam = new Color(0.34f, 0.32f, 0.28f);
            var line = new Color(0.96f, 0.96f, 0.93f);
            var rnd = new System.Random(7);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int tx = x / tp, ty = y / tp;
                    bool edge = tx == 0 || ty == 0 || tx == tiles - 1 || ty == tiles - 1;
                    Color c = edge ? border : ((tx + ty) % 2 == 0 ? a : b);
                    int lx = x % tp, ly = y % tp;
                    if (lx < 2 || ly < 2 || lx > tp - 3 || ly > tp - 3) c = Color.Lerp(c, seam, edge ? 0.25f : 0.6f);
                    float dx = (x - size * 0.5f) / tp, dy = (y - size * 0.5f) / tp;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - 1f) < 0.025f) c = Color.Lerp(c, line, 0.85f);
                    float n = (float)rnd.NextDouble() * 0.035f - 0.0175f;
                    px[y * size + x] = new Color(c.r + n, c.g + n, c.b + n, 1f);
                }
            }
            return Finish(new Texture2D(size, size, TextureFormat.RGBA32, true), px, TextureWrapMode.Clamp);
        }

        static Texture2D NoiseTexture(Color baseColor, float amount)
        {
            const int size = 128;
            var px = new Color32[size * size];
            var rnd = new System.Random(3);
            for (int i = 0; i < px.Length; i++)
            {
                float n = ((float)rnd.NextDouble() - 0.5f) * 2f * amount;
                px[i] = new Color(baseColor.r + n, baseColor.g + n, baseColor.b + n, 1f);
            }
            return Finish(new Texture2D(size, size, TextureFormat.RGBA32, true), px, TextureWrapMode.Repeat);
        }

        static Texture2D GridTexture()
        {
            const int size = 128;
            var px = new Color32[size * size];
            var baseC = new Color(0.19f, 0.2f, 0.23f);
            var lineC = new Color(0.25f, 0.26f, 0.3f);
            var rnd = new System.Random(5);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool line = x < 2 || y < 2;
                    var c = line ? lineC : baseC;
                    float n = ((float)rnd.NextDouble() - 0.5f) * 0.02f;
                    px[y * size + x] = new Color(c.r + n, c.g + n, c.b + n, 1f);
                }
            return Finish(new Texture2D(size, size, TextureFormat.RGBA32, true), px, TextureWrapMode.Repeat);
        }

        static Texture2D Finish(Texture2D t, Color32[] px, TextureWrapMode wrap)
        {
            t.SetPixels32(px);
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
            t.Apply(true);
            return t;
        }

        // ================================================================== Fluchtradius
        LineRenderer CreateRing(Transform parent, Material mat)
        {
            var go = new GameObject("EscapeRing");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = RingSegments;
            lr.startWidth = lr.endWidth = 0.035f;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 0;
            lr.enabled = false;
            return lr;
        }

        void LateUpdate()
        {
            foreach (var r in rings)
            {
                if (r.line == null) continue;
                var v = r.view;
                bool show = ShowEscapeRing && v != null && v.agent != null && v.agent.Sim != null && v.attacker != null;
                r.line.enabled = show;
                if (!show) continue;

                var s = v.agent.Sim;
                float radius = s.S.EscapeDistance;
                Vector3 c = v.attacker.transform.position;
                c.y = v.transform.position.y + 0.02f;
                for (int i = 0; i < RingSegments; i++)
                {
                    float a = i * Mathf.PI * 2f / RingSegments;
                    ringPoints[i] = c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                }
                r.line.SetPositions(ringPoints);

                // je näher die kleinere Person am Ring, desto heller; geflohen = türkis
                float t = Mathf.Clamp01(s.Distance / Mathf.Max(0.1f, radius));
                Color col = s.Done && s.Success ? new Color(0.3f, 0.9f, 1f, 0.9f)
                                                : Color.Lerp(new Color(1f, 1f, 1f, 0.18f), new Color(0.35f, 0.95f, 0.5f, 0.75f), t * t);
                r.line.startColor = r.line.endColor = col;
            }
        }
    }
}
