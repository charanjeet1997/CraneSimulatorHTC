using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortOps.EditorTools
{
    /// <summary>
    /// Quest-friendly port lighting (same approach as VECTOR lighting setup):
    /// crisp morning sun (Mixed, Subtractive), procedural sky, trilight ambient, neutral sea haze,
    /// static environment + baked GI, emissive floodlight heads, light-probe grid along the crane work zone,
    /// one baked reflection probe. Moving crane/cargo use probes. No reliance on bloom.
    /// Menu: PORT OPS/Bake Lighting (All Environments).
    /// </summary>
    public static class PortLightingSetup
    {
        public static readonly string[] Scenes = { "PortLobby", "STS_Env", "RTG_Env" };
        private static Queue<string> queue;

        [MenuItem("PORT OPS/Bake Lighting (All Environments)")]
        public static void BakeAll()
        {
            queue = new Queue<string>(Scenes.Where(s => File.Exists($"{Kit.SceneDir}/{s}.unity")));
            Next();
        }

        private static void Next()
        {
            if (queue == null || queue.Count == 0) { queue = null; Debug.Log("[PortOps] Lighting bake finished."); return; }
            string name = queue.Dequeue();
            var scene = EditorSceneManager.OpenScene($"{Kit.SceneDir}/{name}.unity", OpenSceneMode.Single);
            Apply(name, null);
            EditorSceneManager.SaveScene(scene);
            Lightmapping.bakeCompleted -= OnBaked;
            Lightmapping.bakeCompleted += OnBaked;
            if (!Lightmapping.BakeAsync()) { Lightmapping.bakeCompleted -= OnBaked; Debug.LogError($"[PortOps] Bake failed to start for {name}"); Next(); }
            else Debug.Log($"[PortOps] Baking {name}...");
        }

        private static void OnBaked()
        {
            Lightmapping.bakeCompleted -= OnBaked;
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            EditorApplication.delayCall += Next;
        }

        /// <summary>Sets sky, sun, ambient, fog, probes on the open scene. workZone = area to cover with light probes.</summary>
        public static void Apply(string sceneName, Bounds? workZone)
        {
            Lightmapping.lightingSettings = Settings();

            // sun
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (!sun) sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.name = "Sun";
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.transform.rotation = Quaternion.Euler(32f, -35f, 0f); // morning, behind-left of operator: no glare on glass
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            // sky
            RenderSettings.skybox = Sky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.70f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.57f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.23f, 0.21f);
            RenderSettings.reflectionIntensity = 0.8f;

            // neutral atmospheric sea haze (starts far: never hides the spreader/target)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.80f, 0.86f);
            RenderSettings.fogStartDistance = 160f;
            RenderSettings.fogEndDistance = 900f;

            var env = GameObject.Find("Environment");
            if (env) Kit.MakeStatic(env.transform);

            // reflection probe
            var rp = Object.FindFirstObjectByType<ReflectionProbe>();
            if (!rp) rp = new GameObject("ReflectionProbe", typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.transform.position = new Vector3(0, 15, 0);
            rp.size = new Vector3(260, 80, 260);
            rp.resolution = 128;

            // light probes over the crane work zone (moving crane, spreader, containers)
            var old = Object.FindFirstObjectByType<LightProbeGroup>();
            if (old) Object.DestroyImmediate(old.gameObject);
            var zone = workZone ?? new Bounds(new Vector3(0, 10, 0), new Vector3(40, 20, 40));
            var lpg = new GameObject("LightProbes", typeof(LightProbeGroup)).GetComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            const int nx = 6, ny = 4, nz = 5;
            for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++) for (int z = 0; z < nz; z++)
                pts.Add(zone.min + Vector3.Scale(zone.size, new Vector3(x / (nx - 1f), y / (ny - 1f), z / (nz - 1f))));
            lpg.probePositions = pts.ToArray();
        }

        private static Material Sky()
        {
            string p = $"{Kit.MatDir}/Sky_PortMorning.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(m, p); }
            m.SetFloat("_SunDisk", 2);
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", 0.85f);
            m.SetColor("_SkyTint", new Color(0.52f, 0.60f, 0.70f));
            m.SetColor("_GroundColor", new Color(0.30f, 0.34f, 0.38f));
            m.SetFloat("_Exposure", 1.2f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static LightingSettings Settings()
        {
            string path = $"{Kit.DataDir}/PortLighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!ls) { ls = new LightingSettings { name = "PortLighting" }; AssetDatabase.CreateAsset(ls, path); }
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.mixedBakeMode = MixedLightingMode.Subtractive;
            ls.lightmapResolution = 2;      // large outdoor surfaces: low texel density keeps Quest memory sane
            ls.lightmapMaxSize = 1024;
            ls.lightmapCompression = LightmapCompression.NormalQuality;
            ls.directSampleCount = 32;
            ls.indirectSampleCount = 128;
            ls.environmentSampleCount = 128;
            ls.maxBounces = 2;
            ls.ao = true; ls.aoMaxDistance = 1.5f;
            ls.directionalityMode = LightmapsMode.NonDirectional;
            ls.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(ls);
            return ls;
        }
    }
}
