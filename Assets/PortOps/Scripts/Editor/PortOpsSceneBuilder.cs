using Games.WorldSystem;
using PortOps.Cargo;
using PortOps.Controllers;
using PortOps.Crane;
using PortOps.Data;
using PortOps.Managers;
using PortOps.UI;
using PortOps.Worlds;
using World = Games.WorldSystem.World;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static PortOps.EditorTools.Kit;

namespace PortOps.EditorTools
{
    /// <summary>
    /// Builds the whole project layout (same structure as VECTOR):
    ///   PortLobby  — observation terrace + mode/crane/scenario panel
    ///   Gameplay   — persistent: XR rig, EventSystem, WorldManager(+WorldDatabase), SessionFlowController, SessionRecorder, ReportRepository
    ///   STS_Env / RTG_Env — additive static environment + lighting
    ///   Prefabs/Worlds/STS_World, RTG_World — crane rig + cargo + cabin UI + PortWorld entity
    /// Menu: PORT OPS/Build All.
    /// </summary>
    public static class PortOpsSceneBuilder
    {
        [MenuItem("PORT OPS/Build All")]
        public static void BuildAll()
        {
            EnsureDir(DataDir); EnsureDir(MatDir); EnsureDir(SceneDir); EnsureDir(PrefabDir);
            ResetCache();

            var sts = BuildStsWorld();
            var rtg = BuildRtgWorld();
            var db = WorldDb(sts, rtg);

            BuildLobby();
            BuildGameplay(db);
            BuildStsEnv();
            BuildRtgEnv();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{SceneDir}/{SceneFlow.Lobby}.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/{SceneFlow.Gameplay}.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/{SceneFlow.StsEnv}.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/{SceneFlow.RtgEnv}.unity", true)
            };
            NoNetworkPopupSetup.Apply(); // Gameplay was recreated: re-add the startup NoNetworkPopup + ViewController
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{SceneDir}/{SceneFlow.Lobby}.unity");
            Debug.Log("[PortOps] Built Lobby, Gameplay, STS_Env, RTG_Env + world prefabs. Run 'PORT OPS/Bake Lighting' for baked GI. " +
                      "Keys: W/S trolley, Up/Down hoist, Left/Right gantry, L lock, U unlock, Space E-stop.");
        }

        // ======================================================= LOBBY
        private static void BuildLobby()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var env = Group("Environment");
            Box("Terrace", env, new Vector3(0, -0.15f, 1), new Vector3(10, 0.3f, 8), Concrete);
            for (int i = -2; i <= 2; i++) Cyl("RailPost", env, new Vector3(i * 2f, 0.55f, 4.9f), 0.06f, 1.1f, Steel);
            Box("RailTop", env, new Vector3(0, 1.1f, 4.9f), new Vector3(9, 0.06f, 0.06f), CraneYellow, false);
            Box("RailMid", env, new Vector3(0, 0.6f, 4.9f), new Vector3(9, 0.04f, 0.04f), Steel, false);
            Box("SafetyStripe", env, new Vector3(0, 0.01f, 4.6f), new Vector3(9.5f, 0.02f, 0.25f), LaneYellow, false);
            Box("TerraceBuilding", env, new Vector3(0, -12, -6), new Vector3(16, 24, 12), White);

            // the working port below
            Box("Sea", env, new Vector3(0, -20, 330), new Vector3(1200, 1, 400), Water, false);
            Box("QuayApron", env, new Vector3(0, -19.5f, 110), new Vector3(500, 1, 60), Concrete);
            Box("Yard", env, new Vector3(0, -19.6f, 40), new Vector3(500, 1, 80), Asphalt);
            for (int i = 0; i < 5; i++) DistantSts(env, new Vector3(-140 + i * 65, -19, 118), 0.9f);
            Vessel(env, new Vector3(-20, -19, 160), 0.9f, 140f, 9);
            for (int r = 0; r < 4; r++) for (int b = 0; b < 12; b++) Stack(env, new Vector3(-150 + b * 26, -19, 15 + r * 18), 1 + (r + b) % 4, r * 12 + b);
            for (int i = 0; i < 3; i++) DistantRtg(env, new Vector3(-90 + i * 80, -19, 33));
            FloodMasts(env, new Vector3(-160, -19, 80), new Vector3(160, -19, 80), 6, 30f);

            XrRig(null, Vector3.zero, Quaternion.identity);
            EventSystemXR();

            var c = Canvas("LobbyPanel", null, new Vector3(0, 1.45f, 1.8f), Quaternion.Euler(8, 0, 0), new Vector2(1300, 920));
            Label(c, "Title", "VR PORT OPS", new Vector2(0, 395), new Vector2(1200, 80), 64, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
            Label(c, "Tagline", "Experience the lift. Master the operation.", new Vector2(0, 335), new Vector2(1200, 40), 28, TextAlignmentOptions.Left);

            var lobby = c.gameObject.AddComponent<LobbyScreen>();
            var quick = Btn(c, "QUICK START  ·  one guided lift  ·  about 3 min (illustrative)", new Vector2(0, 240), new Vector2(1200, 110), 34);
            quick.image.color = new Color32(242, 178, 51, 255);
            quick.GetComponentInChildren<TMP_Text>().color = new Color32(18, 26, 38, 255);
            UnityEventTools.AddPersistentListener(quick.onClick, lobby.QuickStart);

            Label(c, "CraneHdr", "SELECT CRANE", new Vector2(0, 145), new Vector2(1200, 40), 24, TextAlignmentOptions.Left);
            var sts = Btn(c, "STS — Ship-to-Shore\n<size=70%>Berth operations · vessel handling</size>", new Vector2(-305, 80), new Vector2(590, 100), 30);
            var rtg = Btn(c, "RTG — Rubber-Tyred Gantry\n<size=70%>Yard operations · container stacking</size>", new Vector2(305, 80), new Vector2(590, 100), 30);
            UnityEventTools.AddIntPersistentListener(sts.onClick, lobby.SelectCrane, 0);
            UnityEventTools.AddIntPersistentListener(rtg.onClick, lobby.SelectCrane, 1);

            Label(c, "ModeHdr", "EXPERIENCE", new Vector2(0, 0), new Vector2(1200, 40), 24, TextAlignmentOptions.Left);
            string[] modes = { "Explore", "Guided Training", "Operator Assessment" };
            var modeBtns = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                modeBtns[i] = Btn(c, modes[i], new Vector2(-405 + i * 405, -60), new Vector2(390, 90), 30);
                UnityEventTools.AddIntPersistentListener(modeBtns[i].onClick, lobby.SelectMode, i);
            }

            Label(c, "ScenHdr", "SCENARIO", new Vector2(0, -135), new Vector2(1200, 40), 24, TextAlignmentOptions.Left);
            var s1 = Btn(c, "01 — First container", new Vector2(-305, -190), new Vector2(590, 80), 28);
            var s2 = Btn(c, "02 — Multi-container (Learn / Assessment)", new Vector2(305, -190), new Vector2(590, 80), 26);
            UnityEventTools.AddIntPersistentListener(s1.onClick, lobby.SelectScenario, 0);
            UnityEventTools.AddIntPersistentListener(s2.onClick, lobby.SelectScenario, 1);

            var summary = Label(c, "Summary", "", new Vector2(-150, -330), new Vector2(900, 160), 23, TextAlignmentOptions.TopLeft);
            var start = Btn(c, "START", new Vector2(460, -330), new Vector2(280, 120), 40);
            start.image.color = new Color32(76, 210, 126, 255);
            start.GetComponentInChildren<TMP_Text>().color = new Color32(18, 26, 38, 255);
            UnityEventTools.AddPersistentListener(start.onClick, lobby.StartSession);
            lobby.Configure(summary, new[] { sts, rtg }, modeBtns, new[] { s1, s2 });

            PortLightingSetup.Apply(SceneFlow.Lobby, new Bounds(new Vector3(0, 1.5f, 1), new Vector3(8, 3, 8)));
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{SceneFlow.Lobby}.unity");
        }

        // ======================================================= GAMEPLAY (persistent)
        private static void BuildGameplay(WorldDatabase db)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var light = Object.FindFirstObjectByType<Light>();
            if (light) Object.DestroyImmediate(light.gameObject); // env scene owns the sun

            var managers = new GameObject("_Managers");
            var wm = managers.AddComponent<WorldManager>();
            SetRef(wm, "_worldDatabase", db);
            managers.AddComponent<SessionFlowController>();
            var rec = managers.AddComponent<SessionRecorder>();
            SetRef(rec, "scoring", ScoringV1());
            managers.AddComponent<ReportRepository>();

            XrRig(null, Vector3.zero, Quaternion.identity);
            EventSystemXR();
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{SceneFlow.Gameplay}.unity");
        }

        // ======================================================= STS ENVIRONMENT
        private static void BuildStsEnv()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            DestroyCamera();
            var env = Group("Environment");

            // quay apron, rails, markings
            Box("QuayApron", env, new Vector3(-20, -0.5f, 0), new Vector3(80, 1, 240), Concrete);
            Box("QuayEdgeBeam", env, new Vector3(20.3f, -0.4f, 0), new Vector3(0.8f, 1.2f, 240), Dark);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("CraneRailLand", env, new Vector3(-12 + s * 0.15f, 0.02f, 0), new Vector3(0.12f, 0.06f, 240), Steel, false);
                Box("CraneRailWater", env, new Vector3(18 + s * 0.15f, 0.02f, 0), new Vector3(0.12f, 0.06f, 240), Steel, false);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = -2f - i * 4f;
                Box($"LaneEdgeA{i}", env, new Vector3(x - 1.6f, 0.01f, 0), new Vector3(0.15f, 0.02f, 200), LaneWhite, false);
                Box($"LaneStop{i}", env, new Vector3(x, 0.01f, -6.8f), new Vector3(3.2f, 0.02f, 0.3f), LaneYellow, false);
            }
            Box("LaneEdgeEnd", env, new Vector3(-11.6f, 0.01f, 0), new Vector3(0.15f, 0.02f, 200), LaneWhite, false);
            Box("HazardWalkway", env, new Vector3(-14.5f, 0.01f, 0), new Vector3(1.2f, 0.02f, 200), LaneYellow, false);
            for (int i = -10; i <= 10; i++) Cyl("Bollard", env, new Vector3(19.4f, 0.4f, i * 11f), 0.5f, 0.8f, Dark);
            for (int i = -10; i <= 10; i++) Box("Fender", env, new Vector3(20.8f, -0.8f, i * 11f + 5), new Vector3(0.4f, 1.6f, 2.5f), Rubber, false);

            // sea
            Box("Sea", env, new Vector3(250, -2.5f, 0), new Vector3(460, 1, 1000), Water, false);

            // vessel (berthed, static) — hull top deck at y = 10 under bay 08
            Vessel(env, new Vector3(35, -3.1f, 0), 1f, 130f, 0, true); // hull side clears quay edge (x=21); deck top y≈10 under bay 08

            // trucks in lanes (static chassis; beds are slots in the world prefab)
            for (int i = 0; i < 3; i++) Truck(env, new Vector3(-2f - i * 4f, 0, 0), i);

            // landside yard backdrop
            for (int r = 0; r < 4; r++) for (int b = -6; b <= 6; b++) Stack(env, new Vector3(-30 - r * 3.2f, 0, b * 14f), 1 + Mathf.Abs(r + b) % 4, r * 13 + b);
            for (int i = -2; i <= 2; i++) if (i != 0) DistantSts(env, new Vector3(0, 0, i * 45f), 1f);
            FloodMasts(env, new Vector3(-22, 0, -110), new Vector3(-22, 0, 110), 6, 32f);
            Box("Warehouse", env, new Vector3(-75, 9, 0), new Vector3(30, 18, 140), White);

            PortLightingSetup.Apply(SceneFlow.StsEnv, new Bounds(new Vector3(10, 22, 0), new Vector3(70, 46, 40)));
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{SceneFlow.StsEnv}.unity");
        }

        // ======================================================= RTG ENVIRONMENT
        private static void BuildRtgEnv()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            DestroyCamera();
            var env = Group("Environment");
            Box("YardAsphalt", env, new Vector3(0, -0.5f, 0), new Vector3(240, 1, 300), Asphalt);

            // block A lanes: rows at x = -7.5 / -4.5 / -1.5, truck lane at x = 7, RTG wheel tracks at x = ±11
            float[] rows = { -7.5f, -4.5f, -1.5f };
            for (int r = 0; r < rows.Length; r++)
            {
                Box($"RowLineL{r}", env, new Vector3(rows[r] - 1.35f, 0.01f, 0), new Vector3(0.1f, 0.02f, 120), LaneWhite, false);
                Box($"RowLineR{r}", env, new Vector3(rows[r] + 1.35f, 0.01f, 0), new Vector3(0.1f, 0.02f, 120), LaneWhite, false);
                for (int b = -4; b <= 4; b++)
                {
                    if (b == 0) continue; // bay 0 is the playable bay (world prefab)
                    Stack(env, new Vector3(rows[r], 0, b * 14f), 1 + Mathf.Abs(b * 2 + r) % 3, r * 9 + b);
                }
            }
            for (int s = -1; s <= 1; s += 2) Box("WheelTrack", env, new Vector3(s * 11f, 0.01f, 0), new Vector3(1.4f, 0.02f, 140), LaneYellow, false);
            Box("TruckLaneL", env, new Vector3(5.4f, 0.01f, 0), new Vector3(0.15f, 0.02f, 140), LaneWhite, false);
            Box("TruckLaneR", env, new Vector3(8.6f, 0.01f, 0), new Vector3(0.15f, 0.02f, 140), LaneWhite, false);
            Box("TruckStopBox", env, new Vector3(7f, 0.012f, 0), new Vector3(3.2f, 0.02f, 15f), LaneYellow, false);
            Truck(env, new Vector3(7f, 0, 0), 0);
            Lane(env, "A-01", new Vector3(rows[0], 0.02f, -8f)); Lane(env, "A-02", new Vector3(rows[1], 0.02f, -8f)); Lane(env, "A-03", new Vector3(rows[2], 0.02f, -8f));

            // neighbouring blocks + distant RTGs, fence, masts
            for (int blk = -1; blk <= 1; blk += 2)
                for (int r = 0; r < 6; r++) for (int b = -4; b <= 4; b++)
                    Stack(env, new Vector3(blk * 32f + r * 2.8f - 7f, 0, b * 14f), 1 + Mathf.Abs(r + b) % 4, 50 + r * 9 + b);
            DistantRtg(env, new Vector3(-32, 0, 30)); DistantRtg(env, new Vector3(32, 0, -40));
            for (int i = -14; i <= 14; i++) Box("Fence", env, new Vector3(-55, 1, i * 5f), new Vector3(0.05f, 2, 5f), Steel, false);
            FloodMasts(env, new Vector3(16, 0, -70), new Vector3(16, 0, 70), 5, 28f);

            PortLightingSetup.Apply(SceneFlow.RtgEnv, new Bounds(new Vector3(0, 10, 0), new Vector3(30, 20, 70)));
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{SceneFlow.RtgEnv}.unity");
        }

        // ======================================================= WORLD PREFABS
        private static World BuildStsWorld()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var def = Asset<CraneDefinition>("STS_Training_01");
            def.profileId = "STS_TRAINING_01"; def.craneType = CraneType.STS; def.gantryEnabledDuringLift = false;
            def.hoist = new AxisSettings { min = 2f, max = 44f, maxSpeed = 1.5f, acceleration = 0.6f, start = 25f };
            def.trolley = new AxisSettings { min = -15f, max = 45f, maxSpeed = 3f, acceleration = 0.5f, start = 10f };
            def.gantry = new AxisSettings { min = -20f, max = 20f, maxSpeed = 0.8f, acceleration = 0.3f, start = 0f };
            EditorUtility.SetDirty(def);

            var s1 = Scenario("STS-01", CraneType.STS, "First container: ship to truck", 240f, AllModes(),
                Job("STS-01/1", "ABCU1234567", "VESSEL A / BAY 08 / R1", "TRUCK LANE 2"));
            var s2 = Scenario("STS-02", CraneType.STS, "Three-container unloading", 540f, TrainingModes(),
                Job("STS-02/1", "ABCU1234567", "VESSEL A / BAY 08 / R1", "TRUCK LANE 1"),
                Job("STS-02/2", "TGHU3344556", "VESSEL A / BAY 08 / R2", "TRUCK LANE 2"),
                Job("STS-02/3", "MSCU9988776", "VESSEL A / BAY 08 / R3", "TRUCK LANE 3"));

            var root = new GameObject("STS_World");
            var cargo = Group("Cargo", root.transform);
            string[] ids = { "ABCU1234567", "TGHU3344556", "MSCU9988776" };
            for (int i = 0; i < 3; i++)
            {
                float x = 26f + i * 4f;
                Slot(cargo, $"VESSEL A / BAY 08 / R{i + 1}", SlotKind.VesselBay, new Vector3(x, 10f, 0));
                Container(cargo, ids[i], new Vector3(x, 10f, 0), ContainerMat(i));
                Slot(cargo, $"TRUCK LANE {i + 1}", SlotKind.TruckBed, new Vector3(-2f - i * 4f, 1.5f, 0));
            }

            var crane = Group("Crane", root.transform);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("LegLand", crane, new Vector3(-12, 22, i * 9), new Vector3(1.6f, 44, 1.6f), CraneYellow);
                Box("LegWater", crane, new Vector3(18, 22, i * 9), new Vector3(1.6f, 44, 1.6f), CraneYellow);
                Box("PortalTieBeam", crane, new Vector3(3, 13f, i * 9), new Vector3(29.2f, 1.8f, 1.4f), CraneYellow, false);
                Box("Boom", crane, new Vector3(15, 46.8f, i * 3.2f), new Vector3(78, 2.2f, 1.2f), CraneYellow, false);
                Box("Bogie", crane, new Vector3(-12, 0.5f, i * 9), new Vector3(2.2f, 1f, 5f), Dark, false);
                Box("Bogie", crane, new Vector3(18, 0.5f, i * 9), new Vector3(2.2f, 1f, 5f), Dark, false);
                Box("Stay", crane, new Vector3(30, 56, i * 3.2f), new Vector3(30, 0.4f, 0.4f), Steel, false).localEulerAngles = new Vector3(0, 0, -22);
            }
            Box("PortalBeam", crane, new Vector3(3, 44.5f, 0), new Vector3(32, 1.6f, 19.6f), CraneYellow, false);
            Box("ApexFrame", crane, new Vector3(0, 58, 0), new Vector3(1.2f, 26, 7), CraneYellow, false);
            Box("MachineryHouse", crane, new Vector3(-6, 49.5f, 0), new Vector3(12, 4.5f, 8), White, false);
            Cyl("Beacon", crane, new Vector3(0, 71.3f, 0), 0.4f, 0.5f, Emissive("BeaconAmber", new Color(1f, 0.6f, 0.1f), 2f));

            var seat = CraneRig(crane, def, 45f, out var controller, out _);
            FinishWorld(root, crane, controller, seat, s1, new[] { s1, s2 }, CraneType.STS, WorldName.StsTerminal);
            return SavePrefab(root, "STS_World").GetComponent<World>();
        }

        private static World BuildRtgWorld()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var def = Asset<CraneDefinition>("RTG_Training_01");
            def.profileId = "RTG_TRAINING_01"; def.craneType = CraneType.RTG; def.gantryEnabledDuringLift = true;
            def.hoist = new AxisSettings { min = 1.5f, max = 17f, maxSpeed = 1.0f, acceleration = 0.5f, start = 10f };
            def.trolley = new AxisSettings { min = -9f, max = 9f, maxSpeed = 1.2f, acceleration = 0.4f, start = 7f };
            def.gantry = new AxisSettings { min = -30f, max = 30f, maxSpeed = 1.0f, acceleration = 0.3f, start = 0f };
            def.highSwayDegrees = 3f;
            EditorUtility.SetDirty(def);

            var r1 = Scenario("RTG-01", CraneType.RTG, "Truck to open yard slot", 240f, AllModes(),
                Job("RTG-01/1", "CMAU5566778", "TRUCK STOP 1", "YARD A-03 / T1"));
            var r2 = Scenario("RTG-02", CraneType.RTG, "Container stacking", 420f, TrainingModes(),
                Job("RTG-02/1", "CMAU5566778", "TRUCK STOP 1", "YARD A-02 / T2"),
                Job("RTG-02/2", "OOLU1122334", "YARD A-01 / T1", "YARD A-02 / T3"));

            var root = new GameObject("RTG_World");
            var cargo = Group("Cargo", root.transform);
            float[] rows = { -7.5f, -4.5f, -1.5f };
            Slot(cargo, "YARD A-01 / T1", SlotKind.YardGround, new Vector3(rows[0], 0f, 0));
            Container(cargo, "OOLU1122334", new Vector3(rows[0], 0f, 0), ContainerMat(1));
            Slot(cargo, "YARD A-02 / T1", SlotKind.YardGround, new Vector3(rows[1], 0f, 0));
            Container(cargo, "HLXU2233445", new Vector3(rows[1], 0f, 0), ContainerMat(2));
            Slot(cargo, "YARD A-02 / T2", SlotKind.YardStack, new Vector3(rows[1], 2.59f, 0));
            Slot(cargo, "YARD A-02 / T3", SlotKind.YardStack, new Vector3(rows[1], 5.18f, 0));
            Slot(cargo, "YARD A-03 / T1", SlotKind.YardGround, new Vector3(rows[2], 0f, 0));
            Slot(cargo, "TRUCK STOP 1", SlotKind.TruckBed, new Vector3(7f, 1.5f, 0));
            Container(cargo, "CMAU5566778", new Vector3(7f, 1.5f, 0), ContainerMat(0));

            var crane = Group("Crane", root.transform);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Box("Leg", crane, new Vector3(sx * 11f, 10f, sz * 4f), new Vector3(1f, 18f, 1f), CraneYellow);
                    Cyl("Tyre", crane, new Vector3(sx * 11f, 0.65f, sz * 4f - 0.6f), 1.3f, 0.6f, Rubber, new Vector3(0, 0, 90));
                    Cyl("Tyre", crane, new Vector3(sx * 11f, 0.65f, sz * 4f + 0.6f), 1.3f, 0.6f, Rubber, new Vector3(0, 0, 90));
                }
                Box("SillBeam", crane, new Vector3(sx * 11f, 1.6f, 0), new Vector3(1.2f, 1.2f, 9.5f), CraneYellow, false);
                Box("EngineHouse", crane, new Vector3(sx * 11f + sx * 1.3f, 2.6f, 0), new Vector3(1.4f, 2.2f, 3.5f), White, false);
            }
            for (int sz = -1; sz <= 1; sz += 2) Box("Girder", crane, new Vector3(0, 19.6f, sz * 4f), new Vector3(23.5f, 1.4f, 1f), CraneYellow, false);
            Cyl("Beacon", crane, new Vector3(11, 20.6f, 4), 0.35f, 0.4f, Emissive("BeaconAmber", new Color(1f, 0.6f, 0.1f), 2f));

            var seat = CraneRig(crane, def, 18.5f, out var controller, out _);
            FinishWorld(root, crane, controller, seat, r1, new[] { r1, r2 }, CraneType.RTG, WorldName.RtgYard);
            return SavePrefab(root, "RTG_World").GetComponent<World>();
        }

        /// <summary>Trolley, ropes, spreader, cabin and crane components. Returns the operator seat.</summary>
        private static Transform CraneRig(Transform crane, CraneDefinition def, float trolleyHeight, out CraneController controller, out SpreaderController spreader)
        {
            var trolley = Group("Trolley", crane); trolley.localPosition = new Vector3(def.trolley.start, trolleyHeight, 0);
            Box("TrolleyBody", trolley, new Vector3(0, 0.6f, 0), new Vector3(4, 1.6f, 6), Dark, false);
            for (int i = -1; i <= 1; i += 2) Cyl("Sheave", trolley, new Vector3(0, -0.1f, i * 1.5f), 0.9f, 0.3f, Steel, new Vector3(90, 0, 0));
            var pivot = Group("SwayPivot", trolley);
            var spreaderT = Group("Spreader", pivot); spreaderT.localPosition = new Vector3(0, -def.hoist.start, 0);
            Box("SpreaderFrame", spreaderT, new Vector3(0, 0.3f, 0), new Vector3(2.4f, 0.5f, 12.1f), CraneYellow, false);
            Box("SpreaderHead", spreaderT, new Vector3(0, 0.85f, 0), new Vector3(1.6f, 0.6f, 2.4f), Dark, false);
            for (int i = 0; i < 4; i++)
            {
                var x = (i % 2 == 0 ? -1 : 1) * 1.1f; var z = (i < 2 ? -1 : 1) * 5.95f;
                Box("Twistlock" + (i + 1), spreaderT, new Vector3(x, 0.02f, z), new Vector3(0.22f, 0.08f, 0.22f), Steel, false);
                Box("Flipper" + (i + 1), spreaderT, new Vector3(x * 1.15f, -0.25f, z * 1.02f), new Vector3(0.08f, 0.6f, 0.3f), CraneYellow, false); // corner guides
            }
            var rope = Box("Ropes", pivot, new Vector3(0, -def.hoist.start / 2f, 0), new Vector3(0.08f, def.hoist.start, 0.08f), Dark, false);
            rope.gameObject.AddComponent<RopeStretcher>().Configure(spreaderT);

            // cabin: hangs off the trolley landside; glass floor + front, operator looks down at the spreader
            var cabin = Group("Cabin", trolley); cabin.localPosition = new Vector3(-3.2f, -2.6f, 0);
            Box("Floor", cabin, new Vector3(-0.85f, -0.05f, 0), new Vector3(0.7f, 0.08f, 2.4f), Dark, false);
            Box("FloorGlass", cabin, new Vector3(0.35f, -0.05f, 0), new Vector3(1.7f, 0.04f, 2.4f), Glass, false);
            Box("FrontGlass", cabin, new Vector3(1.2f, 1.15f, 0), new Vector3(0.03f, 2.2f, 2.4f), Glass, false);
            Box("Roof", cabin, new Vector3(0, 2.3f, 0), new Vector3(2.5f, 0.12f, 2.5f), White, false);
            Box("Back", cabin, new Vector3(-1.22f, 1.15f, 0), new Vector3(0.06f, 2.3f, 2.4f), White, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("SideLower", cabin, new Vector3(0, 0.45f, s * 1.22f), new Vector3(2.4f, 0.9f, 0.06f), White, false);
                Box("SideGlass", cabin, new Vector3(0, 1.6f, s * 1.22f), new Vector3(2.4f, 1.3f, 0.03f), Glass, false);
                Box("Post", cabin, new Vector3(1.2f, 1.15f, s * 1.2f), new Vector3(0.08f, 2.3f, 0.08f), Dark, false);
                Box("ArmConsole", cabin, new Vector3(0.05f, 0.62f, s * 0.55f), new Vector3(0.7f, 0.12f, 0.28f), Dark, false);
                Cyl("JoystickShell", cabin, new Vector3(0.2f, 0.78f, s * 0.55f), 0.05f, 0.2f, Rubber);
            }
            Box("SafetyStripe", cabin, new Vector3(-0.5f, 0.01f, 0), new Vector3(0.05f, 0.01f, 2.3f), LaneYellow, false);
            Box("Chair", cabin, new Vector3(-0.35f, 0.45f, 0), new Vector3(0.55f, 0.1f, 0.55f), Rubber, false);
            Box("ChairBack", cabin, new Vector3(-0.62f, 0.85f, 0), new Vector3(0.08f, 0.75f, 0.5f), Rubber, false);
            Cyl("EStopMushroom", cabin, new Vector3(0.2f, 0.72f, -0.82f), 0.09f, 0.06f, Red);
            var seat = Group("Seat", cabin); seat.localPosition = new Vector3(-0.05f, 0.45f, 0f); seat.localRotation = Quaternion.Euler(0, 90, 0);

            var go = crane.gameObject;
            var hoist = AddAxis(go, CraneAxisKind.Hoist, null, Vector3.down, def.hoist);
            var trolleyAxis = AddAxis(go, CraneAxisKind.Trolley, trolley, Vector3.right, def.trolley);
            var gantry = AddAxis(go, CraneAxisKind.Gantry, crane, Vector3.forward, def.gantry);
            var sway = go.AddComponent<SuspendedLoadSway>(); sway.Configure(pivot, spreaderT, def);
            spreader = spreaderT.gameObject.AddComponent<SpreaderController>(); spreader.Configure(def);
            var interlocks = go.AddComponent<CraneSafetyInterlocks>();
            var input = go.AddComponent<CraneInputReader>();
            controller = go.AddComponent<CraneController>();
            controller.Configure(def, hoist, trolleyAxis, gantry, spreader, sway, interlocks, input);
            return seat;
        }

        private static GameObject FinishWorld(GameObject root, Transform crane, CraneController controller, Transform seat, ScenarioDefinition first, ScenarioDefinition[] all, CraneType type, WorldName worldName)
        {
            var logic = Group("_WorldLogic", root.transform);
            var validator = logic.gameObject.AddComponent<PlacementValidator>();
            var runner = logic.gameObject.AddComponent<ScenarioRunner>();
            runner.Configure(first, all, controller, validator);
            // ScenarioRunner searches children for cargo: keep cargo under the same root
            root.transform.Find("Cargo").SetParent(logic, true);

            var cabin = seat.parent;
            // diegetic console display: below window line, tilted to the seated eye line, never across the cargo view
            var disp = Canvas("ConsoleDisplay", cabin, new Vector3(0.55f, 0.95f, 0.62f), Quaternion.Euler(30, 90, 0), new Vector2(700, 440));
            var status = Label(disp, "Status", "", new Vector2(0, 170), new Vector2(660, 70), 36, TextAlignmentOptions.Left);
            var job = Label(disp, "Job", "", new Vector2(0, 80), new Vector2(660, 100), 22, TextAlignmentOptions.TopLeft);
            var tele = Label(disp, "Telemetry", "", new Vector2(-110, -60), new Vector2(440, 160), 26, TextAlignmentOptions.TopLeft);
            var alert = Label(disp, "Alert", "", new Vector2(0, -185), new Vector2(660, 60), 24, TextAlignmentOptions.Left);
            Label(disp, "LocksHdr", "TWISTLOCKS", new Vector2(225, 25), new Vector2(200, 30), 18, TextAlignmentOptions.Center);
            var locks = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var img = new GameObject("Lock" + (i + 1), typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(disp, false);
                var rt = (RectTransform)img.transform; rt.anchoredPosition = new Vector2(190 + (i % 2) * 70, -30 - (i / 2) * 80); rt.sizeDelta = new Vector2(50, 50);
                locks[i] = img;
            }
            disp.gameObject.AddComponent<CabinStatusDisplay>().Configure(controller, runner, status, job, tele, alert, locks);

            var ctl = Canvas("ConsoleButtons", cabin, new Vector3(0.55f, 0.95f, -0.62f), Quaternion.Euler(30, 90, 0), new Vector2(420, 300));
            var bl = Btn(ctl, "LOCK", new Vector2(-105, 95), new Vector2(190, 80), 28); UnityEventTools.AddPersistentListener(bl.onClick, controller.RequestLock);
            var bu = Btn(ctl, "UNLOCK", new Vector2(105, 95), new Vector2(190, 80), 28); UnityEventTools.AddPersistentListener(bu.onClick, controller.RequestUnlock);
            var be = Btn(ctl, "E-STOP", new Vector2(-105, 0), new Vector2(190, 80), 28); be.image.color = new Color32(200, 30, 30, 255);
            UnityEventTools.AddPersistentListener(be.onClick, controller.EmergencyStop);
            var br = Btn(ctl, "RESET", new Vector2(105, 0), new Vector2(190, 80), 28); UnityEventTools.AddPersistentListener(br.onClick, controller.ResetEmergencyStopButton);
            var bx = Btn(ctl, "EXIT TO LOBBY", new Vector2(0, -100), new Vector2(400, 70), 24); UnityEventTools.AddPersistentListener(bx.onClick, runner.ExitToLobby);

            var rep = Canvas("ReportPanel", cabin, new Vector3(0.6f, 1.45f, 1.1f), Quaternion.Euler(0, 40, 0), new Vector2(900, 700));
            var body = Label(rep, "Body", "", new Vector2(0, 50), new Vector2(860, 560), 24, TextAlignmentOptions.TopLeft);
            var panel = rep.parent.gameObject.AddComponent<SessionReportPanel>();
            panel.Configure(rep.gameObject, body);
            var retry = Btn(rep, "RETRY SCENARIO", new Vector2(-220, -295), new Vector2(400, 80), 28); UnityEventTools.AddPersistentListener(retry.onClick, panel.Retry);
            var back = Btn(rep, "BACK TO LOBBY", new Vector2(220, -295), new Vector2(400, 80), 28); UnityEventTools.AddPersistentListener(back.onClick, panel.Lobby);

            var world = root.AddComponent<World>();
            var so = new SerializedObject(world); so.FindProperty("worldName").enumValueIndex = (int)worldName; so.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<PortWorld>().Configure(type, seat, runner);
            return root;
        }

        // ======================================================= SCENERY PIECES
        private static void Vessel(Transform parent, Vector3 pos, float scale, float length, int seed, bool playableBayGap = false)
        {
            var v = Group("Vessel", parent); v.localPosition = pos; v.localScale = Vector3.one * scale;
            Box("Hull", v, new Vector3(0, 6.5f, 0), new Vector3(28, 13, length), Hull);
            Box("Boottop", v, new Vector3(0, 0.6f, 0), new Vector3(28.1f, 1.4f, length + 0.1f), HullRed, false);
            Box("Bridge", v, new Vector3(0, 20, -length / 2 + 10), new Vector3(24, 14, 8), White);
            Box("Funnel", v, new Vector3(0, 27, -length / 2 + 4), new Vector3(5, 7, 4), Dark, false);
            for (int bay = -4; bay <= 4; bay++)
            {
                float z = bay * 14f;
                if (playableBayGap && bay == 0) continue; // bay 08 holds the world-prefab containers
                for (int row = -3; row <= 3; row++)
                    Stack(v, new Vector3(row * 2.6f - 1f, 13, z), 1 + Mathf.Abs(bay * 3 + row + seed) % 4, seed + bay * 7 + row);
            }
            if (playableBayGap) Box("HatchCover", v, new Vector3(0, 12.9f, 0), new Vector3(20, 0.2f, 13f), Steel, false);
        }

        private static void Truck(Transform parent, Vector3 pos, int seed)
        {
            var t = Group("TerminalTruck", parent); t.localPosition = pos;
            Box("Chassis", t, new Vector3(0, 1.1f, 0), new Vector3(2.5f, 0.4f, 12.6f), Dark);
            Box("Cab", t, new Vector3(0, 1.6f, -8.2f), new Vector3(2.4f, 2.4f, 2.6f), ContainerMat(seed + 3));
            for (int i = -1; i <= 1; i += 2) for (int a = 0; a < 3; a++)
                Cyl("Wheel", t, new Vector3(i * 1.05f, 0.5f, -8.6f + a * (a == 0 ? 0 : 6.5f)), 1f, 0.4f, Rubber, new Vector3(0, 0, 90));
        }

        private static void DistantSts(Transform parent, Vector3 pos, float s)
        {
            var c = Group("DistantSTS", parent); c.localPosition = pos; c.localScale = Vector3.one * s;
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Leg", c, new Vector3(-12, 22, i * 9), new Vector3(1.4f, 44, 1.4f), CraneYellow, false);
                Box("Leg", c, new Vector3(18, 22, i * 9), new Vector3(1.4f, 44, 1.4f), CraneYellow, false);
            }
            Box("Boom", c, new Vector3(15, 46.5f, 0), new Vector3(75, 2, 7), CraneYellow, false);
            Box("Apex", c, new Vector3(0, 58, 0), new Vector3(1.2f, 24, 6), CraneYellow, false);
        }

        private static void DistantRtg(Transform parent, Vector3 pos)
        {
            var c = Group("DistantRTG", parent); c.localPosition = pos;
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                Box("Leg", c, new Vector3(sx * 11f, 10f, sz * 4f), new Vector3(1f, 20f, 1f), CraneYellow, false);
            for (int sz = -1; sz <= 1; sz += 2) Box("Girder", c, new Vector3(0, 19.6f, sz * 4f), new Vector3(23.5f, 1.4f, 1f), CraneYellow, false);
        }

        private static void FloodMasts(Transform parent, Vector3 from, Vector3 to, int count, float height)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Vector3.Lerp(from, to, count == 1 ? 0.5f : i / (count - 1f));
                var m = Group("FloodMast", parent); m.localPosition = p;
                Cyl("Pole", m, new Vector3(0, height / 2f, 0), 0.6f, height, Steel);
                Box("Head", m, new Vector3(0, height + 0.5f, 0), new Vector3(3f, 1f, 1.2f), LampEmissive, false);
            }
        }

        private static void Lane(Transform parent, string id, Vector3 pos)
        {
            var c = Canvas("LaneId_" + id, parent, pos, Quaternion.Euler(90, 0, 0), new Vector2(2000, 900));
            c.localScale = Vector3.one * 0.001f;
            c.GetComponentInChildren<Image>().color = new Color(0, 0, 0, 0);
            Label(c, "Id", id, Vector2.zero, new Vector2(2000, 900), 600, TextAlignmentOptions.Center).color = new Color(0.9f, 0.9f, 0.85f);
        }

        // ======================================================= DATA
        private static WorldDatabase WorldDb(World sts, World rtg)
        {
            var db = Asset<WorldDatabase>("PortWorldDatabase");
            var so = new SerializedObject(db);
            var list = so.FindProperty("worlds");
            list.arraySize = 2;
            Set(list.GetArrayElementAtIndex(0), WorldName.StsTerminal, sts);
            Set(list.GetArrayElementAtIndex(1), WorldName.RtgYard, rtg);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            return db;

            static void Set(SerializedProperty e, WorldName n, World w)
            {
                e.FindPropertyRelative("worldName").enumValueIndex = (int)n;
                e.FindPropertyRelative("world").objectReferenceValue = w;
            }
        }

        private static ScoringProfile ScoringV1() => Asset<ScoringProfile>("ScoringProfile_v1");
        private static SessionMode[] AllModes() => new[] { SessionMode.Explore, SessionMode.Learn, SessionMode.Assessment };
        private static SessionMode[] TrainingModes() => new[] { SessionMode.Learn, SessionMode.Assessment };
        private static JobDefinition Job(string id, string c, string src, string dst) => new JobDefinition { jobId = id, containerId = c, sourceSlotId = src, targetSlotId = dst };

        private static ScenarioDefinition Scenario(string id, CraneType crane, string title, float refSeconds, SessionMode[] modes, params JobDefinition[] jobs)
        {
            var s = Asset<ScenarioDefinition>(id);
            s.scenarioId = id; s.craneType = crane; s.title = title; s.referenceDurationSeconds = refSeconds; s.allowedModes = modes; s.jobs = jobs;
            EditorUtility.SetDirty(s);
            return s;
        }

        private static CraneAxis AddAxis(GameObject go, CraneAxisKind kind, Transform target, Vector3 dir, AxisSettings s)
        {
            var a = go.AddComponent<CraneAxis>();
            a.Configure(kind, target, dir, s);
            return a;
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void DestroyCamera() { var c = Camera.main; if (c) Object.DestroyImmediate(c.gameObject); }
    }
}
