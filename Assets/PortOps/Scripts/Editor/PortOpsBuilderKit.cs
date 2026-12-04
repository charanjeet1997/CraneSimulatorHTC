using System.Collections.Generic;
using PortOps.Cargo;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace PortOps.EditorTools
{
    /// <summary>Primitive / material / UI helpers shared by the scene builders.</summary>
    internal static class Kit
    {
        public const string Root = "Assets/PortOps";
        public const string DataDir = Root + "/Data";
        public const string MatDir = Root + "/Materials";
        public const string SceneDir = Root + "/Scenes";
        public const string PrefabDir = Root + "/Prefabs/Worlds";
        public const string XrOriginPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        // ---- palette (oxidized crane yellow, maritime blue, faded container paints) ----
        public static Material Concrete => Mat("Concrete", 0.58f, 0.57f, 0.54f, 0.15f);
        public static Material Asphalt => Mat("Asphalt", 0.22f, 0.22f, 0.24f, 0.1f);
        public static Material Water => WaterMat();

        private static Material WaterMat()
        {
            if (cache.TryGetValue("Water", out var m) && m) return m;
            m = LoadOrCreate("Water");
            var sh = Shader.Find("PortOps/Water");
            if (sh) m.shader = sh; else m.color = new Color(0.10f, 0.22f, 0.30f);
            EditorUtility.SetDirty(m);
            return cache["Water"] = m;
        }
        public static Material Hull => Mat("Hull", 0.16f, 0.20f, 0.27f, 0.3f);
        public static Material HullRed => Mat("HullRed", 0.45f, 0.12f, 0.10f, 0.2f);
        public static Material White => Mat("White", 0.90f, 0.90f, 0.88f, 0.3f);
        public static Material Dark => Mat("Dark", 0.13f, 0.13f, 0.15f, 0.35f);
        public static Material Steel => Mat("Steel", 0.45f, 0.47f, 0.50f, 0.5f, 0.6f);
        public static Material CraneYellow => Mat("CraneYellow", 0.90f, 0.66f, 0.10f, 0.35f);
        public static Material LaneWhite => Mat("LaneWhite", 0.88f, 0.88f, 0.84f, 0.1f);
        public static Material LaneYellow => Mat("LaneYellow", 0.95f, 0.78f, 0.12f, 0.1f);
        public static Material Red => Mat("Red", 0.80f, 0.10f, 0.10f, 0.4f);
        public static Material Rubber => Mat("Rubber", 0.06f, 0.06f, 0.06f, 0.2f);
        public static Material Glass => GlassMat();
        public static Material CraneWhite => Mat("CraneWhite", 0.86f, 0.87f, 0.85f, 0.35f, 0.1f);
        public static Material Grating => Mat("Grating", 0.32f, 0.33f, 0.34f, 0.2f, 0.5f);
        public static Material WarnRed => Emissive("WarnRed", new Color(1f, 0.1f, 0.08f), 2.5f);
        public static Material LampEmissive => Emissive("Lamp", new Color(1f, 0.92f, 0.75f), 3f);

        public static readonly Color[] ContainerColors =
        {
            new Color(0.15f, 0.33f, 0.58f), new Color(0.68f, 0.22f, 0.18f), new Color(0.20f, 0.48f, 0.30f),
            new Color(0.80f, 0.50f, 0.15f), new Color(0.55f, 0.55f, 0.55f), new Color(0.35f, 0.25f, 0.45f),
            new Color(0.85f, 0.85f, 0.82f), new Color(0.20f, 0.55f, 0.62f)
        };

        public static Material ContainerMat(int i) { var c = ContainerColors[Mathf.Abs(i) % ContainerColors.Length]; return Mat("Cont" + Mathf.Abs(i) % ContainerColors.Length, c.r, c.g, c.b, 0.25f); }

        public static void ResetCache() => cache.Clear();

        public static Material Mat(string name, float r, float g, float b, float smooth = 0.3f, float metal = 0f)
        {
            if (cache.TryGetValue(name, out var m) && m) return m;
            m = LoadOrCreate(name);
            m.color = new Color(r, g, b);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            m.enableInstancing = true; // many containers
            EditorUtility.SetDirty(m);
            return cache[name] = m;
        }

        public static Material Emissive(string name, Color c, float intensity)
        {
            if (cache.TryGetValue(name, out var m) && m) return m;
            m = LoadOrCreate(name);
            m.color = c;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(m);
            return cache[name] = m;
        }

        private static Material GlassMat()
        {
            if (cache.TryGetValue("Glass", out var m) && m) return m;
            m = LoadOrCreate("Glass");
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.color = new Color(0.6f, 0.75f, 0.8f, 0.18f);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            EditorUtility.SetDirty(m);
            return cache["Glass"] = m;
        }

        private static Material LoadOrCreate(string name)
        {
            string p = $"{MatDir}/M_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m) return m;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        // ---- geometry ----
        public static Transform Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g.transform;
        }

        public static Transform Cyl(string name, Transform parent, Vector3 pos, float diameter, float height, Material mat, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            g.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g.transform;
        }

        /// <summary>Square-section member between two local points (struts, braces, tie-rods).</summary>
        public static Transform Beam(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = (a + b) * 0.5f;
            var d = b - a;
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            g.transform.localScale = new Vector3(thickness, d.magnitude, thickness);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g.transform;
        }

        /// <summary>Warren truss panel between two parallel chords (a0->a1 top, b0->b1 bottom).</summary>
        public static void Truss(Transform parent, Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, int bays, float chord, float web, Material mat)
        {
            Beam("ChordTop", parent, a0, a1, chord, mat);
            Beam("ChordBottom", parent, b0, b1, chord, mat);
            for (int i = 0; i < bays; i++)
            {
                float t0 = i / (float)bays, t1 = (i + 1f) / bays;
                Vector3 ta = Vector3.Lerp(a0, a1, t0), tb = Vector3.Lerp(b0, b1, t1);
                Beam("Web", parent, i % 2 == 0 ? ta : Vector3.Lerp(b0, b1, t0), i % 2 == 0 ? tb : Vector3.Lerp(a0, a1, t1), web, mat);
                Beam("Post", parent, ta, Vector3.Lerp(b0, b1, t0), web * 0.8f, mat);
            }
        }

        /// <summary>Two-rail handrail with posts every ~2 m.</summary>
        public static void Handrail(Transform parent, Vector3 a, Vector3 b, Material mat)
        {
            Beam("RailTop", parent, a + Vector3.up * 1.1f, b + Vector3.up * 1.1f, 0.05f, mat);
            Beam("RailMid", parent, a + Vector3.up * 0.55f, b + Vector3.up * 0.55f, 0.04f, mat);
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 2f));
            for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); Beam("RailPost", parent, p, p + Vector3.up * 1.1f, 0.05f, mat); }
        }

        /// <summary>Caged vertical ladder.</summary>
        public static void Ladder(Transform parent, Vector3 bottom, float height, Material mat)
        {
            Beam("Stile", parent, bottom + new Vector3(0, 0, -0.25f), bottom + new Vector3(0, height, -0.25f), 0.05f, mat);
            Beam("Stile", parent, bottom + new Vector3(0, 0, 0.25f), bottom + new Vector3(0, height, 0.25f), 0.05f, mat);
            for (float y = 0.4f; y < height; y += 1.2f)
                Beam("Hoop", parent, bottom + new Vector3(-0.35f, y, -0.35f), bottom + new Vector3(-0.35f, y, 0.35f), 0.04f, mat);
        }

        public static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>Static stack of plain container boxes (scenery only, no cargo logic).</summary>
        public static void Stack(Transform parent, Vector3 bottomCentre, int tiers, int seed, bool forty = true)
        {
            float len = forty ? 12.19f : 6.06f;
            for (int t = 0; t < tiers; t++)
            {
                var b = Box("Cont", parent, bottomCentre + new Vector3(0, 1.295f + t * 2.59f, 0), new Vector3(2.44f, 2.59f, len), ContainerMat(seed * 7 + t * 3));
                b.gameObject.isStatic = true;
            }
        }

        public static ContainerSlot Slot(Transform parent, string id, SlotKind kind, Vector3 pos)
        {
            var s = new GameObject("Slot_" + id.Replace("/", "-")).AddComponent<ContainerSlot>();
            s.transform.SetParent(parent, false);
            s.transform.localPosition = pos;
            s.Configure(id, kind, 40);
            return s;
        }

        public static ContainerCargo Container(Transform parent, string id, Vector3 bottomCentre, Material mat)
        {
            var g = new GameObject("Container_" + id);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = bottomCentre;
            var box = g.AddComponent<BoxCollider>();
            box.size = new Vector3(2.44f, 2.59f, 12.19f);
            box.center = new Vector3(0, 1.295f, 0);
            Box("Body", g.transform, box.center, box.size, mat, false);
            for (int i = 0; i < 4; i++) // corner castings: visual alignment cues
                Box("Casting", g.transform, new Vector3((i % 2 == 0 ? -1 : 1) * 1.1f, 2.6f, (i < 2 ? -1 : 1) * 5.95f), new Vector3(0.18f, 0.04f, 0.18f), Dark, false);
            var c = g.AddComponent<ContainerCargo>();
            c.Configure(id, 40);
            return c;
        }

        public static void MakeStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        // ---- XR / UI ----
        public static GameObject XrRig(Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPath);
            var cam = Camera.main;
            if (!prefab)
            {
                Debug.LogWarning("[PortOps] XR Origin prefab not found; using plain camera.");
                if (cam) { cam.transform.SetParent(parent, false); cam.transform.localPosition = localPos + Vector3.up * 1.2f; cam.transform.localRotation = localRot; }
                return cam ? cam.gameObject : null;
            }
            if (cam) Object.DestroyImmediate(cam.gameObject);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.SetParent(parent, false);
            rig.transform.localPosition = localPos;
            rig.transform.localRotation = localRot;
            // fixed cabin / terrace: thumbsticks drive the crane, never locomotion
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Locomotion") || t.name.Contains("Teleport") || t.name.Contains("Turn")) t.gameObject.SetActive(false);
            return rig;
        }

        public static void EventSystemXR()
        {
            if (Object.FindFirstObjectByType<EventSystem>()) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
        }

        public static RectTransform Canvas(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 size)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = pos; holder.localRotation = rot;
            var c = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster)).GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)c.transform;
            rt.SetParent(holder, false);
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * 0.001f; // 1 px = 1 mm
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bg.transform.SetParent(rt, false);
            bg.color = new Color32(18, 26, 38, 240); // matte navy ~94% opaque
            var brt = (RectTransform)bg.transform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.sizeDelta = Vector2.zero;
            var bar = new GameObject("AccentBar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(rt, false);
            bar.color = new Color32(242, 178, 51, 255);
            var art = (RectTransform)bar.transform; art.anchorMin = new Vector2(0, 1); art.anchorMax = new Vector2(1, 1); art.sizeDelta = new Vector2(0, 8); art.anchoredPosition = new Vector2(0, -4);
            return rt;
        }

        public static TMP_Text Label(RectTransform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent, false);
            var rt = (RectTransform)t.transform; rt.anchoredPosition = pos; rt.sizeDelta = size;
            t.fontSize = fontSize; t.alignment = align; t.color = new Color32(236, 238, 240, 255); t.text = text;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(RectTransform parent, string text, Vector2 pos, Vector2 size, float fontSize)
        {
            var g = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button));
            g.transform.SetParent(parent, false);
            var rt = (RectTransform)g.transform; rt.anchoredPosition = pos; rt.sizeDelta = size;
            g.GetComponent<Image>().color = new Color32(40, 52, 70, 255);
            var b = g.GetComponent<Button>();
            var colors = b.colors; colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f); colors.pressedColor = new Color(0.7f, 0.7f, 0.7f); colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f); b.colors = colors;
            var t = Label(rt, "Text", text, Vector2.zero, size, fontSize, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Bold;
            return b;
        }

        public static T Asset<T>(string name) where T : ScriptableObject
        {
            string p = $"{DataDir}/{name}.asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(p);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, p);
            return a;
        }

        public static void EnsureDir(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        public static void SetRef(Object target, string prop, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(prop).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
