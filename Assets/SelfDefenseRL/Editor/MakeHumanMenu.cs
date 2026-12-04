using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SelfDefenseRL.EditorTools
{
    /// <summary>
    /// Menü "SelfDefenseRL > MakeHuman": eine MakeHuman-FBX über die Kämpfer der offenen Szene legen.
    /// Vorher die FBX im Project-Fenster anklicken.
    /// </summary>
    public static class MakeHumanMenu
    {
        const string Title = "MakeHuman";
        const string ModelName = "MakeHuman";
        enum Target { Defender, Attacker, Both }

        [MenuItem("SelfDefenseRL/MakeHuman/Ausgewählte FBX auf kleinere Person legen", priority = 200)]
        static void ApplyDefender() => Apply(Target.Defender);

        [MenuItem("SelfDefenseRL/MakeHuman/Ausgewählte FBX auf Angreifer legen", priority = 201)]
        static void ApplyAttacker() => Apply(Target.Attacker);

        [MenuItem("SelfDefenseRL/MakeHuman/Ausgewählte FBX auf beide legen", priority = 202)]
        static void ApplyBoth() => Apply(Target.Both);

        const string CharacterFolder = "Assets/SelfDefenseRL/Characters";
        const string DemoScenePath = "Assets/SelfDefenseRL/Scenes/Demo.unity";

        [MenuItem("SelfDefenseRL/MakeHuman/KleinerePerson.fbx + Angreifer.fbx auf Demo-Szene legen", priority = 210)]
        static void ApplyStandardCharacters()
        {
            AssetDatabase.Refresh();
            string defPath = CharacterFolder + "/KleinerePerson.fbx";
            string attPath = CharacterFolder + "/Angreifer.fbx";
            if (AssetImporter.GetAtPath(defPath) == null || AssetImporter.GetAtPath(attPath) == null)
            {
                EditorUtility.DisplayDialog(Title, "KleinerePerson.fbx und Angreifer.fbx wurden in " + CharacterFolder + " nicht gefunden.", "OK");
                return;
            }

            var active = EditorSceneManager.GetActiveScene();
            if (active.path != DemoScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            }

            var missing = new HashSet<string>();
            int ok = ApplyPath(defPath, Target.Defender, missing) + ApplyPath(attPath, Target.Attacker, missing);
            MarkDirty();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            string msg = $"{ok} MakeHuman-Figur(en) aufgelegt und Demo-Szene gespeichert. Drück auf Play.";
            if (missing.Count > 0) msg += "\n\nNicht gefundene Knochen: " + string.Join(", ", missing);
            Debug.Log("[MakeHuman] " + msg);
        }

        static int ApplyPath(string path, Target target, HashSet<string> missing)
        {
            var modelAsset = PrepareModel(path, out string error);
            if (modelAsset == null) { Debug.LogWarning("[MakeHuman] " + path + ": " + error); return 0; }
            int ok = 0;
            foreach (var fig in FindFigures(target))
                if (ApplyTo(fig, modelAsset, missing)) ok++;
            return ok;
        }

        static GameObject PrepareModel(string path, out string error)
        {
            error = null;
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) { error = "keine Modell-Datei"; return null; }
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            Avatar avatar = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                if (a is Avatar av) avatar = av;
            if (avatar == null || !avatar.isHuman) { error = "kein menschliches Skelett erkannt"; return null; }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // ---------------------------------------------------------------- Materialien

        [MenuItem("SelfDefenseRL/MakeHuman/Materialien der Figuren reparieren", priority = 211)]
        static void FixMaterialsMenu()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharacterFolder }))
                FixMaterials(AssetDatabase.GUIDToAssetPath(guid));
            AssetDatabase.SaveAssets();
            Debug.Log("[MakeHuman] Materialien repariert.");
        }

        /// <summary>
        /// MakeHuman-Materialien für Unity tauglich machen: Materialien aus der FBX herauslösen,
        /// Normal-Maps als solche markieren, Haut ohne Textur hautfarben, Haare/Wimpern mit Alpha-Ausschnitt.
        /// </summary>
        static void FixMaterials(string fbxPath)
        {
            string folder = CharacterFolder + "/Materials/" + System.IO.Path.GetFileNameWithoutExtension(fbxPath);
            EnsureFolder(folder);

            // 0) Oberflächen-Normalen von Unity neu berechnen lassen (die aus MakeHuman machen die Figur dunkel/gemustert)
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi != null && (mi.importNormals != ModelImporterNormals.Calculate || mi.importTangents != ModelImporterTangents.CalculateMikk))
            {
                mi.importNormals = ModelImporterNormals.Calculate;
                mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                mi.normalSmoothingAngle = 70f;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.SaveAndReimport();
            }

            // 1) Eingebettete Materialien herauslösen (wie "Extract Materials" im Inspector)
            bool extracted = false;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (!(obj is Material m)) continue;
                string dest = folder + "/" + Safe(m.name) + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(dest) != null) continue;
                string err = AssetDatabase.ExtractAsset(m, dest);
                if (string.IsNullOrEmpty(err)) extracted = true;
                else Debug.LogWarning("[MakeHuman] " + m.name + ": " + err);
            }
            if (extracted)
            {
                AssetDatabase.WriteImportSettingsIfDirty(fbxPath);
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            }

            // 2) Jedes Material anpassen
            var standard = Shader.Find("Standard");
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null) continue;
                string n = mat.name.ToLowerInvariant();

                Texture main = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Texture bump = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                Debug.Log($"[MakeHuman] Material {mat.name}: shader={mat.shader.name}, main={(main ? main.name : "-")}, bump={(bump ? bump.name : "-")}");

                if (standard != null && mat.shader != standard) mat.shader = standard;

                // Normal-Map fälschlich als Farbtextur?
                if (main != null && main.name.ToLowerInvariant().Contains("normal"))
                {
                    if (bump == null) bump = main;
                    main = FindTexture(main.name.Replace("_normal", "_diffuse"));
                }
                mat.SetTexture("_MainTex", main);

                if (bump != null)
                {
                    MarkNormalMap(bump);
                    mat.SetTexture("_BumpMap", bump);
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_NORMALMAP");
                }

                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Glossiness", 0.15f);
                mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");

                bool isHairLike = n.Contains("hair") || n.Contains("ponytail") || n.Contains("short0") || n.Contains("eyebrow") || n.Contains("eyelash");
                if (main == null && !isHairLike && !n.Contains("eye"))
                {
                    // Haut (MakeHuman exportiert sie ohne Textur)
                    mat.color = new Color(0.86f, 0.68f, 0.56f);
                    mat.SetFloat("_Glossiness", 0.25f);
                }
                else
                {
                    mat.color = Color.white;
                }

                if (isHairLike) SetCutout(mat); else SetOpaque(mat);
                EditorUtility.SetDirty(mat);
            }
        }

        static Texture FindTexture(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { CharacterFolder }))
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                if (t != null && t.name == name) return t;
            }
            return null;
        }

        static void MarkNormalMap(Texture tex)
        {
            var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
        }

        static void SetOpaque(Material m)
        {
            m.SetFloat("_Mode", 0f);
            m.SetOverrideTag("RenderType", "");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            m.SetInt("_ZWrite", 1);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = -1;
        }

        static void SetCutout(Material m)
        {
            m.SetFloat("_Mode", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            m.SetInt("_ZWrite", 1);
            m.EnableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }

        static string Safe(string s)
        {
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(':', '_');
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        static List<HumanoidFigure> FindFigures(Target target)
        {
            var figures = new List<HumanoidFigure>();
            foreach (var view in Object.FindObjectsByType<ArenaView>(FindObjectsSortMode.None))
            {
                if (target != Target.Attacker && view.defender != null) figures.Add(view.defender);
                if (target != Target.Defender && view.attacker != null) figures.Add(view.attacker);
            }
            return figures;
        }

        [MenuItem("SelfDefenseRL/MakeHuman/MakeHuman-Figuren entfernen (zurück zu Klötzchen)", priority = 220)]
        static void RemoveAll()
        {
            int n = 0;
            foreach (var skin in Object.FindObjectsByType<MakeHumanSkin>(FindObjectsSortMode.None))
            {
                Remove(skin);
                n++;
            }
            MarkDirty();
            EditorUtility.DisplayDialog(Title, n > 0 ? $"{n} MakeHuman-Figur(en) entfernt." : "In der offenen Szene gibt es keine MakeHuman-Figuren.", "OK");
        }

        static void Apply(Target target)
        {
            // 1) FBX prüfen
            var selected = Selection.activeObject;
            string path = selected != null ? AssetDatabase.GetAssetPath(selected) : null;
            var importer = string.IsNullOrEmpty(path) ? null : AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog(Title,
                    "Klick zuerst im Project-Fenster auf die FBX-Datei deiner MakeHuman-Figur und wähl dann diesen Menüpunkt nochmals.", "OK");
                return;
            }

            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Avatar avatar = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                if (a is Avatar av) avatar = av;
            if (avatar == null || !avatar.isHuman)
            {
                EditorUtility.DisplayDialog(Title,
                    "Unity erkennt in dieser FBX kein menschliches Skelett.\n\n" +
                    "Exportiere die Figur in MakeHuman nochmals und wähl vorher unter Pose/Animate → Skeleton das Skelett «Game engine».", "OK");
                return;
            }

            // 2) Kämpfer in der offenen Szene finden
            var figures = new List<HumanoidFigure>();
            foreach (var view in Object.FindObjectsByType<ArenaView>(FindObjectsSortMode.None))
            {
                if (target != Target.Attacker && view.defender != null) figures.Add(view.defender);
                if (target != Target.Defender && view.attacker != null) figures.Add(view.attacker);
            }
            if (figures.Count == 0)
            {
                EditorUtility.DisplayDialog(Title,
                    "In der offenen Szene gibt es keine Kämpfer. Öffne zuerst die Demo-Szene (Assets/SelfDefenseRL/Scenes/Demo.unity).", "OK");
                return;
            }
            if (figures.Count > 4 &&
                !EditorUtility.DisplayDialog(Title, $"Diese Szene hat {figures.Count} Kämpfer. Alle mit MakeHuman ausstatten?", "Ja", "Abbrechen"))
                return;

            // 3) Einsetzen
            int ok = 0;
            var missing = new HashSet<string>();
            foreach (var fig in figures)
                if (ApplyTo(fig, modelAsset, missing)) ok++;
            MarkDirty();

            string msg = $"MakeHuman-Figur auf {ok} Kämpfer gelegt.\n\nDrück auf Play: Die Figur macht alle Bewegungen der Klötzchen-Figur mit.";
            if (missing.Count > 0)
                msg += "\n\nDiese Knochen hat Unity nicht gefunden (die Stellen bewegen sich nicht mit): " + string.Join(", ", missing);
            msg += "\n\nSpeichern nicht vergessen (Cmd+S).";
            EditorUtility.DisplayDialog(Title, msg, "OK");
        }

        static bool ApplyTo(HumanoidFigure fig, GameObject modelAsset, HashSet<string> missing)
        {
            if (fig.pelvis == null) return false;

            var old = fig.GetComponent<MakeHumanSkin>();
            if (old != null) Remove(old);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, fig.transform);
            go.name = ModelName;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var animator = go.GetComponent<Animator>();
            if (animator == null)
            {
                Object.DestroyImmediate(go);
                return false;
            }

            var skin = fig.gameObject.AddComponent<MakeHumanSkin>();
            skin.model = go.transform;
            skin.hips = Bone(animator, HumanBodyBones.Hips, missing);
            skin.spine = Bone(animator, HumanBodyBones.Spine, missing);
            skin.neck = animator.GetBoneTransform(HumanBodyBones.Neck); // optional
            skin.head = Bone(animator, HumanBodyBones.Head, missing);
            skin.upperArmL = Bone(animator, HumanBodyBones.LeftUpperArm, missing);
            skin.lowerArmL = Bone(animator, HumanBodyBones.LeftLowerArm, missing);
            skin.handL = Bone(animator, HumanBodyBones.LeftHand, missing);
            skin.upperArmR = Bone(animator, HumanBodyBones.RightUpperArm, missing);
            skin.lowerArmR = Bone(animator, HumanBodyBones.RightLowerArm, missing);
            skin.handR = Bone(animator, HumanBodyBones.RightHand, missing);
            skin.upperLegL = Bone(animator, HumanBodyBones.LeftUpperLeg, missing);
            skin.lowerLegL = Bone(animator, HumanBodyBones.LeftLowerLeg, missing);
            skin.footL = Bone(animator, HumanBodyBones.LeftFoot, missing);
            skin.upperLegR = Bone(animator, HumanBodyBones.RightUpperLeg, missing);
            skin.lowerLegR = Bone(animator, HumanBodyBones.RightLowerLeg, missing);
            skin.footR = Bone(animator, HumanBodyBones.RightFoot, missing);

            // Der Animator würde die Knochen sonst selbst bewegen
            animator.enabled = false;

            // Grösse: Beinlänge der MakeHuman-Figur = Beinlänge der Klötzchen-Figur
            float figLeg = Dist(fig.hipL, fig.kneeL) + Dist(fig.kneeL, fig.ankleL);
            float skinLeg = Dist(skin.upperLegL, skin.lowerLegL) + Dist(skin.lowerLegL, skin.footL);
            if (figLeg > 0.01f && skinLeg > 0.001f)
                go.transform.localScale = Vector3.one * (figLeg / skinLeg);

            skin.CaptureBindPose();
            if (skin.Init())
                skin.ApplyPose(); // gleich in der Szene richtig hinstellen

            Undo.RegisterCreatedObjectUndo(go, "MakeHuman einsetzen");
            EditorUtility.SetDirty(skin);
            return true;
        }

        static void Remove(MakeHumanSkin skin)
        {
            skin.SetFigureVisible(true);
            if (skin.model != null) Object.DestroyImmediate(skin.model.gameObject);
            Object.DestroyImmediate(skin);
        }

        static Transform Bone(Animator animator, HumanBodyBones b, HashSet<string> missing)
        {
            var t = animator.GetBoneTransform(b);
            if (t == null) missing.Add(b.ToString());
            return t;
        }

        static float Dist(Transform a, Transform b) => a != null && b != null ? Vector3.Distance(a.position, b.position) : 0f;

        static void MarkDirty()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
