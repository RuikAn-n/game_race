#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Rupu.Act2;

namespace Rupu.EditorTools
{
    public static class Act2SceneBuilder
    {
        [MenuItem("入谱/第二幕/生成 1560 筑堡原型")]
        public static void Create()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("先退出 Play", "不能在 Play 模式生成第二幕。", "知道了");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("ACT2_STORY");
            Transform story = root.transform;
            Material groundMat = Mat("Act2Ground", new Color(0.36f, 0.33f, 0.26f));
            Material wood = Mat("Act2Wood", new Color(0.30f, 0.20f, 0.12f));
            Material paper = Mat("Act2Paper", new Color(0.82f, 0.76f, 0.62f));
            Material stone = Mat("Act2Stone", new Color(0.34f, 0.34f, 0.30f));
            Material water = Mat("Act2Water", new Color(0.20f, 0.35f, 0.36f));

            // 地面、光、相机
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Act2_Ground";
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            GameObject lightObj = new GameObject("Act2_Sun");
            Light sun = lightObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.05f;
            sun.color = new Color(1f, 0.92f, 0.78f);
            lightObj.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            GameObject player = new GameObject("Act2_Player");
            player.layer = 2; // Ignore Raycast，避免第三人称镜头被自己的胶囊挡住
            player.transform.position = new Vector3(-20f, 0.95f, 26f);
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f); cc.height = 2f; cc.radius = 0.35f;
            cc.stepOffset = 0.6f;
            cc.slopeLimit = 60f;
            Act2Player walker = player.AddComponent<Act2Player>();
            walker.cameraDistance = 4f;
            walker.cameraHeight = 1.8f;

            GameObject camObj = new GameObject("Act2_Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.40f, 0.42f);
            camObj.AddComponent<UniversalAdditionalCameraData>();
            camObj.AddComponent<AudioListener>();
            camObj.transform.SetParent(player.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.8f, -4f);
            camObj.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);

            // 已有的祠堂室内景、盐棚、王宅、城墙门楼
            GameObject shrine = LoadModel("Assets/Art/Buildings/BLD_INT_AncestralHall/BLD_INT_AncestralHall.fbx", story,
                new Vector3(-20f, 0.02f, 42f), Quaternion.Euler(0f, 180f, 0f));
            if (shrine != null) shrine.name = "Act2_AncestralHall";
            Vector3 sandAnchor = AnchorOr(shrine, "ANCHOR_sandtable", new Vector3(-24.8f, 1.87f, 45f));
            Vector3 rosterAnchor = AnchorOr(shrine, "ANCHOR_roster_table", new Vector3(-15.2f, 1.82f, 45f));
            Vector3 steleAnchor = AnchorOr(shrine, "ANCHOR_stele", new Vector3(-14f, 2.42f, 47.5f));
            Vector3 rosterPos = new Vector3(rosterAnchor.x, 0.9f, rosterAnchor.z - 2.2f);
            Vector3 covenantTablePos = new Vector3(-20f, 0.75f, steleAnchor.z - 1.2f);
            Vector3 stelePos = new Vector3(-20f, 1.1f, steleAnchor.z);
            GameObject saltShed = LoadModel("Assets/Art/Buildings/BLD_MING_SaltShed/BLD_MING_SaltShed.fbx", story,
                new Vector3(38f, 0f, 46f), Quaternion.Euler(0f, 180f, 0f));
            if (saltShed != null) saltShed.name = "Act2_SaltShed";

            GameObject wangHouse = LoadModel("Assets/Art/Environments/ENV_WangHouse/ENV_WangHouse.fbx", story,
                new Vector3(-58f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            if (wangHouse != null) wangHouse.name = "Act2_WangHouse";
            Vector3 wangYard = AnchorOr(wangHouse, "ANCHOR_Interior_Courtyard", new Vector3(-53.2f, 0.9f, 0f));
            Vector3 wangDesk = AnchorOr(wangHouse, "ANCHOR_study_desk", new Vector3(-56.5f, 1.12f, 7.3f));
            Vector3 wangBeam = AnchorOr(wangHouse, "Beam_Removable", new Vector3(-31.5f, 1.2f, 1f));
            Vector3 wangGate = AnchorOr(wangHouse, "ANCHOR_Door_Inner", new Vector3(-34f, 0.9f, -10f));
            GameObject courtyardIndoor = new GameObject("Act2_CourtyardIndoor");
            courtyardIndoor.transform.SetParent(story, false);
            courtyardIndoor.transform.position = new Vector3(wangYard.x, 0.9f, wangYard.z);

            GameObject gate = LoadModel("Assets/Art/Buildings/BLD_MING_GateTower/BLD_MING_GateTower.fbx", story,
                new Vector3(0f, 0f, -42f), Quaternion.Euler(0f, 0f, 0f));
            if (gate != null) gate.name = "Act2_NorthGate";
            if (shrine != null)
            {
                ApplyMingMaterials(shrine);
                AddInteriorColliders(shrine);
                HideVatNear(shrine, new Vector3(-20f, 0f, 33f));
            }
            if (saltShed != null) { ApplyMingMaterials(saltShed); AddMeshColliders(saltShed); }
            if (wangHouse != null)
            {
                // ENV_WangHouse 是完整可进入的一进院，不再用 ROC 外壳 + 手搭正屋。
                ApplyMingMaterials(wangHouse);
                AddWalkableMeshColliders(wangHouse);
                RebuildWangHouseCollision(wangHouse);
                ClearCollidersNear(wangHouse, wangGate, 4.2f);
                OpenDoors(wangHouse);
            }
            if (gate != null) { ApplyMingMaterials(gate); AddMeshColliders(gate); OpenGateDoors(gate); }

            // 决策在世界上留下的结果：两案城墙、敌台、工地民夫、倭寇。
            GameObject worldRoot = new GameObject("Act2_WorldBuildResult");
            worldRoot.transform.SetParent(story, false);
            GameObject worldWallRiver = BuildWallGroup(worldRoot.transform, "Wall_River_World", 52f, -36f, 52f, 90f);
            GameObject worldWallHill = BuildWallGroup(worldRoot.transform, "Wall_Hill_World", -52f, -36f, 52f, 270f);
            GameObject worldTowerEast = AddMingBuilding(worldRoot.transform, "BLD_Wall_DiTai", new Vector3(52f, 0f, 18f), 90f);
            GameObject worldTowerNorth = AddMingBuilding(worldRoot.transform, "BLD_Wall_DiTai", new Vector3(-24f, 0f, -36f), 0f);
            GameObject worldCrew = new GameObject("Act2_ConstructionCrew");
            worldCrew.transform.SetParent(worldRoot.transform, false);
            for (int i = 0; i < 5; i++)
            {
                GameObject laborer = LoadModel("Assets/Art/Characters/NPC_Laborer_" + (char)('A' + i) + "/NPC_Laborer_" + (char)('A' + i) + ".fbx",
                    worldCrew.transform, new Vector3(-8f + i * 4f, 0f, -34f), Quaternion.Euler(0f, 180f, 0f));
                if (laborer != null) { GroundModel(laborer, 0.02f); SetupAnimator(laborer); Actor(laborer); }
            }
            GameObject northGateBuild = AddEnv(worldRoot.transform, "ENV_NorthGate_Build", new Vector3(0f, 0f, -36f), Quaternion.identity);
            worldWallRiver.SetActive(false);
            worldWallHill.SetActive(false);
            if (worldTowerEast != null) worldTowerEast.SetActive(false);
            if (worldTowerNorth != null) worldTowerNorth.SetActive(false);
            worldCrew.SetActive(false);
            GameObject worldCompleteWall = new GameObject("Act2_CompletedCityWall");
            worldCompleteWall.transform.SetParent(worldRoot.transform, false);
            for (float z = -36f; z <= 56f; z += 8f) AddMingBuilding(worldCompleteWall.transform, "BLD_Wall_Seg", new Vector3(52f, 0f, z), 90f);
            for (float z = -36f; z <= 56f; z += 8f) AddMingBuilding(worldCompleteWall.transform, "BLD_Wall_Seg", new Vector3(-52f, 0f, z), 270f);
            for (float x = -48f; x <= 48f; x += 8f) AddMingBuilding(worldCompleteWall.transform, "BLD_Wall_Seg", new Vector3(x, 0f, 58f), 0f);
            for (float x = -48f; x <= 48f; x += 8f) AddMingBuilding(worldCompleteWall.transform, "BLD_Wall_Seg", new Vector3(x, 0f, -38f), 180f);
            worldCompleteWall.SetActive(false);
            GameObject worldWangEnclosure = new GameObject("Act2_WangHouse_Enclosed");
            worldWangEnclosure.transform.SetParent(worldRoot.transform, false);
            for (float z = -16f; z <= 16f; z += 8f)
                AddMingBuilding(worldWangEnclosure.transform, "BLD_Wall_Seg", new Vector3(-66f, 0f, z), 270f);
            for (float x = -64f; x <= -50f; x += 8f)
            {
                AddMingBuilding(worldWangEnclosure.transform, "BLD_Wall_Seg", new Vector3(x, 0f, 16f), 0f);
                AddMingBuilding(worldWangEnclosure.transform, "BLD_Wall_Seg", new Vector3(x, 0f, -16f), 180f);
            }
            worldWangEnclosure.SetActive(false);

            GameObject wokouA = LoadModel("Assets/Art/Enemies/EN_Wokou_Sword_A/EN_Wokou_Sword_A.fbx", story,
                new Vector3(-4.2f, 0f, -45f), Quaternion.Euler(0f, 0f, 0f));
            GameObject wokouB = LoadModel("Assets/Art/Enemies/EN_Wokou_Sword_B/EN_Wokou_Sword_B.fbx", story,
                new Vector3(4.2f, 0f, -45f), Quaternion.Euler(0f, 0f, 0f));
            GameObject wokouC = LoadModel("Assets/Art/Enemies/EN_Wokou_Sword_A/EN_Wokou_Sword_A.fbx", story,
                new Vector3(9f, 0f, -43f), Quaternion.Euler(0f, 0f, 0f));
            SetupCombatAnimator(wokouA);
            SetupCombatAnimator(wokouB);
            SetupCombatAnimator(wokouC);
            if (wokouA != null) { GroundModel(wokouA, 0.02f); Actor(wokouA); wokouA.SetActive(false); }
            if (wokouB != null) { GroundModel(wokouB, 0.02f); Actor(wokouB); wokouB.SetActive(false); }
            if (wokouC != null) { GroundModel(wokouC, 0.02f); Actor(wokouC); wokouC.SetActive(false); }

            // 城镇街面：一条南北主街 + 东西横街，建筑按街两侧成行排列。
            Material road = Mat("Act2Road", new Color(0.30f, 0.29f, 0.26f));
            BoxNoCollider(story, "Town_MainStreet", new Vector3(0f, 0.015f, 0f), new Vector3(9f, 0.03f, 92f), road);
            BoxNoCollider(story, "Town_CrossStreet", new Vector3(0f, 0.018f, 14f), new Vector3(108f, 0.03f, 8f), road);
            BoxNoCollider(story, "Town_LaneWest", new Vector3(-24f, 0.016f, -11f), new Vector3(6f, 0.03f, 54f), road);
            BoxNoCollider(story, "Town_LaneEast", new Vector3(24f, 0.016f, -11f), new Vector3(6f, 0.03f, 54f), road);

            // 主街西侧（祠堂占据 z24 以上；横街 z10..18 必须留空）
            AddMingBuilding(story, "BLD_MING_ShopWest", new Vector3(-14f, 0f, -2f), 90f);
            AddMingBuilding(story, "BLD_MING_House_S_B", new Vector3(-14f, 0f, -20f), 90f);
            // 主街东侧：补上店屋，避免右侧空成一片
            AddMingBuilding(story, "BLD_MING_Shop_A", new Vector3(14f, 0f, 4f), 270f);
            AddMingBuilding(story, "BLD_MING_Shop_B", new Vector3(14f, 0f, -8f), 270f);
            AddMingBuilding(story, "BLD_MING_House_L_A", new Vector3(14f, 0f, -22f), 270f);
            AddMingBuilding(story, "BLD_MING_House_S_A", new Vector3(10.5f, 0f, 24f), 270f);
            // 第二排
            AddMingBuilding(story, "BLD_MING_House_L_A", new Vector3(-34f, 0f, 2f), 90f);
            AddMingBuilding(story, "BLD_MING_House_L_B", new Vector3(-34f, 0f, -14f), 90f);
            AddMingBuilding(story, "BLD_MING_House_L_A", new Vector3(34f, 0f, -16f), 270f);
            AddMingBuilding(story, "BLD_MING_House_S_B", new Vector3(-46f, 0f, -24f), 90f);

            AddProp(story, "PROP_Tree_Camphor", new Vector3(-20f, 0f, 18f), Quaternion.identity);
            AddProp(story, "PROP_Tree_Camphor", new Vector3(20f, 0f, 36f), Quaternion.Euler(0f, 70f, 0f));
            AddProp(story, "PROP_Tree_Small", new Vector3(-6f, 0f, 18f), Quaternion.identity);
            AddProp(story, "PROP_StreetLamp", new Vector3(5f, 0f, 24f), Quaternion.identity);
            AddProp(story, "PROP_StreetLamp", new Vector3(-5f, 0f, 2f), Quaternion.identity);
            AddProp(story, "PROP_Bollards", new Vector3(5.5f, 0f, 9.5f), Quaternion.identity);
            AddProp(story, "PROP_VendorGoods", new Vector3(6.8f, 0f, 6.5f), Quaternion.identity);
            AddEnv(story, "ENV_VendorStall_Veg", new Vector3(7.2f, 0f, 6f), Quaternion.Euler(0f, 270f, 0f));

            // 最新库道具：名录、族约、田契、算盘、笔墨、盐具
            GameObject rosterProp = AddProp(story, "PROP_Roster", rosterPos + new Vector3(0f, 0.09f, 0f), Quaternion.Euler(0f, 180f, 0f));
            AddProp(story, "PROP_Covenant", covenantTablePos + new Vector3(0f, 0.2f, 0f), Quaternion.Euler(0f, 180f, 0f));
            AddProp(story, "PROP_Deed", new Vector3(wangDesk.x, wangDesk.y + 0.02f, wangDesk.z), Quaternion.Euler(0f, 90f, 0f));
            AddProp(story, "PROP_Abacus", new Vector3(wangDesk.x + 1.2f, wangDesk.y + 0.02f, wangDesk.z + 0.4f), Quaternion.Euler(0f, 90f, 0f));
            AddProp(story, "PROP_BrushInk", rosterPos + new Vector3(0.8f, 0.2f, 0.15f), Quaternion.Euler(0f, 180f, 0f));
            AddProp(story, "PROP_Seal", rosterPos + new Vector3(0.45f, 0.2f, 0.1f), Quaternion.Euler(0f, 180f, 0f));
            AddEnv(story, "ENV_SaltField", new Vector3(32f, 0f, 30f), Quaternion.Euler(0f, 180f, 0f));
            AddProp(story, "PROP_SaltSet", new Vector3(32f, 0f, 34f), Quaternion.Euler(0f, 180f, 0f));
            AddProp(story, "PROP_BrineVat_M", new Vector3(28f, 0f, 28f), Quaternion.identity);
            AddProp(story, "PROP_BrineVat_S", new Vector3(36f, 0f, 28f), Quaternion.identity);
            AddEnv(story, "ENV_SaltFurnace", new Vector3(38f, 0f, 26f), Quaternion.Euler(0f, 180f, 0f));

            // 沙盘：祠堂供桌左侧，桌面是可视化的缩微城墙/敌台/水门/王宅
            Vector3 sandPos = new Vector3(sandAnchor.x, 0.95f, sandAnchor.z);
            GameObject sandRoot = new GameObject("Act2_SandTableVisual");
            sandRoot.transform.SetParent(story, false);
            sandRoot.transform.position = sandPos;
            Act2SandTable sandVisual = sandRoot.AddComponent<Act2SandTable>();
            Box(sandRoot.transform, "SandTable_Top", sandPos, new Vector3(1.2f, 0.15f, 0.8f), wood);
            Box(sandRoot.transform, "SandTable_Leg_L", sandPos + new Vector3(-0.45f, -0.45f, -0.28f), new Vector3(0.1f, 0.9f, 0.1f), wood);
            Box(sandRoot.transform, "SandTable_Leg_R", sandPos + new Vector3(0.45f, -0.45f, -0.28f), new Vector3(0.1f, 0.9f, 0.1f), wood);
            sandVisual.wallRiver = Box(sandRoot.transform, "Sand_Wall_River", sandPos + new Vector3(0f, 0.12f, -0.18f), new Vector3(0.82f, 0.08f, 0.06f), stone);
            sandVisual.wallHill = Box(sandRoot.transform, "Sand_Wall_Hill", sandPos + new Vector3(0.18f, 0.12f, 0f), new Vector3(0.06f, 0.08f, 0.68f), stone);
            sandVisual.towerEast = Box(sandRoot.transform, "Sand_Tower_East", sandPos + new Vector3(0.38f, 0.22f, 0.24f), new Vector3(0.14f, 0.3f, 0.14f), stone);
            sandVisual.towerNorth = Box(sandRoot.transform, "Sand_Tower_North", sandPos + new Vector3(-0.3f, 0.22f, 0.24f), new Vector3(0.14f, 0.3f, 0.14f), stone);
            sandVisual.waterOpen = Box(sandRoot.transform, "Sand_Water_Open", sandPos + new Vector3(-0.36f, 0.1f, -0.1f), new Vector3(0.18f, 0.03f, 0.16f), water);
            sandVisual.waterClosed = Box(sandRoot.transform, "Sand_Water_Closed", sandPos + new Vector3(-0.36f, 0.14f, -0.1f), new Vector3(0.18f, 0.08f, 0.16f), stone);
            sandVisual.courtyardInside = Box(sandRoot.transform, "Sand_WangHouse_In", sandPos + new Vector3(0.2f, 0.16f, -0.22f), new Vector3(0.16f, 0.14f, 0.16f), paper);
            sandVisual.courtyardOutside = Box(sandRoot.transform, "Sand_WangHouse_Out", sandPos + new Vector3(-0.1f, 0.16f, -0.28f), new Vector3(0.16f, 0.14f, 0.16f), paper);

            // 沙盘上的整座城：四墙、四门、河、田、民居、旗
            Box(sandRoot.transform, "Sand_CityBase", sandPos + new Vector3(0f, 0.06f, 0f), new Vector3(1.05f, 0.03f, 0.68f), Mat("SandBase", new Color(0.58f, 0.48f, 0.33f)));
            Box(sandRoot.transform, "Sand_CityWall_N", sandPos + new Vector3(0f, 0.10f, 0.30f), new Vector3(1.0f, 0.08f, 0.04f), stone);
            Box(sandRoot.transform, "Sand_CityWall_S", sandPos + new Vector3(0f, 0.10f, -0.30f), new Vector3(1.0f, 0.08f, 0.04f), stone);
            Box(sandRoot.transform, "Sand_CityWall_E", sandPos + new Vector3(0.48f, 0.10f, 0f), new Vector3(0.04f, 0.08f, 0.6f), stone);
            Box(sandRoot.transform, "Sand_CityWall_W", sandPos + new Vector3(-0.48f, 0.10f, 0f), new Vector3(0.04f, 0.08f, 0.6f), stone);
            Box(sandRoot.transform, "Sand_River", sandPos + new Vector3(0.30f, 0.075f, -0.12f), new Vector3(0.12f, 0.02f, 0.5f), water);
            Box(sandRoot.transform, "Sand_Fields", sandPos + new Vector3(-0.26f, 0.075f, 0.12f), new Vector3(0.24f, 0.02f, 0.24f), Mat("SandField", new Color(0.30f, 0.42f, 0.25f)));
            for (int i = 0; i < 8; i++)
            {
                float x = -0.30f + (i % 4) * 0.20f;
                float z = -0.12f + (i / 4) * 0.22f;
                Box(sandRoot.transform, "Sand_House_" + i, sandPos + new Vector3(x, 0.13f, z), new Vector3(0.10f, 0.08f, 0.08f), Mat("SandHouse", new Color(0.52f, 0.38f, 0.24f)));
            }
            Box(sandRoot.transform, "Sand_Gate_E", sandPos + new Vector3(0.48f, 0.18f, 0f), new Vector3(0.08f, 0.20f, 0.08f), wood);
            Box(sandRoot.transform, "Sand_Gate_N", sandPos + new Vector3(0f, 0.18f, 0.30f), new Vector3(0.08f, 0.20f, 0.08f), wood);
            sandVisual.Apply();

            GameObject sandCamObj = new GameObject("Act2_SandCamera");
            Camera sandCam = sandCamObj.AddComponent<Camera>();
            sandCam.fieldOfView = 50f;
            sandCam.nearClipPlane = 0.01f;
            sandCam.farClipPlane = 20f;
            sandCam.clearFlags = CameraClearFlags.SolidColor;
            sandCam.backgroundColor = new Color(0.10f, 0.09f, 0.07f);
            sandCamObj.transform.position = sandPos + new Vector3(0f, 1.35f, -1.25f);
            sandCamObj.transform.LookAt(sandPos + Vector3.up * 0.08f);
            sandCamObj.SetActive(false);

            SandHotspot(sandRoot.transform, "Hot_WallRiver", sandPos + new Vector3(-0.24f, 0.24f, 0.12f), new Vector3(0.36f, 0.05f, 0.06f), "wall", 0, "贴河墙线");
            SandHotspot(sandRoot.transform, "Hot_WallHill", sandPos + new Vector3(0.22f, 0.24f, 0.10f), new Vector3(0.36f, 0.05f, 0.06f), "wall", 1, "靠山墙线");
            SandHotspot(sandRoot.transform, "Hot_TowerEast", sandPos + new Vector3(0.40f, 0.42f, 0.24f), new Vector3(0.14f, 0.12f, 0.14f), "tower", 0, "东台");
            SandHotspot(sandRoot.transform, "Hot_TowerNorth", sandPos + new Vector3(-0.32f, 0.42f, 0.24f), new Vector3(0.14f, 0.12f, 0.14f), "tower", 1, "北台");
            SandHotspot(sandRoot.transform, "Hot_WaterOpen", sandPos + new Vector3(-0.38f, 0.25f, -0.12f), new Vector3(0.14f, 0.05f, 0.12f), "water", 0, "开水门");
            SandHotspot(sandRoot.transform, "Hot_WaterClosed", sandPos + new Vector3(-0.20f, 0.25f, -0.12f), new Vector3(0.14f, 0.05f, 0.12f), "water", 1, "闭水门");
            foreach (Collider c in sandRoot.GetComponentsInChildren<Collider>(true))
            {
                if (c.GetComponent<Act2SandHotspot>() == null) Object.DestroyImmediate(c);
            }
            SetLayerRecursive(sandRoot, 31);
            sandCam.cullingMask = 1 << 31;
            foreach (Act2SandHotspot h in sandRoot.GetComponentsInChildren<Act2SandHotspot>(true)) h.enabled = false;

            // 正式沙盘：ENV_SandTable + PROP_Sand_*，替换程序化桌子和 2D 城图。
            Act2SandTable actualView;
            GameObject actualSand = BuildActualSandTable(story, sandPos, out actualView);
            sandRoot.SetActive(false);
            if (actualSand != null && sandCam != null)
            {
                Transform camAnchor = FindDeep(actualSand.transform, "CAM_Overview");
                Transform look = FindDeep(actualSand.transform, "LOOK_Overview");
                if (camAnchor != null && look != null)
                {
                    sandCam.transform.position = camAnchor.position;
                    sandCam.transform.LookAt(look.position);
                }
            }

            // 名录、族约碑：全部放回祠堂室内，不再摆到横街/主街
            Box(story, "Roster_Table", rosterPos, new Vector3(2.2f, 0.15f, 1.2f), wood);
            Box(story, "Roster_Paper", rosterPos + new Vector3(0f, 0.09f, 0f), new Vector3(1.2f, 0.01f, 0.7f), paper);
            Box(story, "Covenant_Table", covenantTablePos, new Vector3(8f, 0.15f, 1.4f), wood);
            Box(story, "Covenant_Stele", stelePos, new Vector3(0.9f, 2.2f, 0.25f), stone);

            // 关键人物：使用仓库现有 1560 角色
            GameObject elder = LoadModel("Assets/Art/Characters/NPC_WangBingzhi/NPC_WangBingzhi.fbx", story,
                new Vector3(-17f, 0f, 37f), Quaternion.Euler(0f, 0f, 0f));
            GameObject shugao = LoadModel("Assets/Art/Characters/NPC_WangShugao/NPC_WangShugao.fbx", story,
                new Vector3(-23f, 0f, 40f), Quaternion.Euler(0f, 180f, 0f));
            GameObject pei = LoadModel("Assets/Art/Characters/NPC_WangPei/NPC_WangPei.fbx", story,
                new Vector3(1.5f, 0f, -31f), Quaternion.Euler(0f, 180f, 0f));
            GameObject de = LoadModel("Assets/Art/Characters/NPC_WangDe/NPC_WangDe.fbx", story,
                new Vector3(-1.5f, 0f, -34f), Quaternion.Euler(0f, 180f, 0f));
            GameObject body = LoadModel("Assets/Art/Characters/CH_WangYan_1560/CH_WangYan_1560.fbx", player.transform,
                Vector3.zero, Quaternion.identity);
            if (body != null) body.name = "WangYan_1560_Visual";

            SetupAnimator(elder);
            SetupAnimator(shugao);
            SetupAnimator(pei);
            SetupAnimator(de);
            SetupAnimator(body);
            GroundModel(elder, 0.9f);
            GroundModel(shugao, 0.9f);
            GroundModel(pei, 0.02f);
            GroundModel(de, 0.02f);

            Act2Actor elderActor = Actor(elder);
            Act2Actor shugaoActor = Actor(shugao);
            Act2Actor peiActor = Actor(pei);
            Act2Actor deActor = Actor(de);
            AddNamelessMilitia(story);
            GameObject civilians = new GameObject("Act2_Civilians_NorthGate");
            civilians.transform.SetParent(story, false);
            string[] civModels =
            {
                "Assets/Art/Characters/NPC_MingWoman_A/NPC_MingWoman_A.fbx",
                "Assets/Art/Characters/NPC_MingChild/NPC_MingChild.fbx",
                "Assets/Art/Characters/NPC_Laborer_C/NPC_Laborer_C.fbx"
            };
            for (int i = 0; i < civModels.Length; i++)
            {
                GameObject civ = LoadModel(civModels[i], civilians.transform,
                    new Vector3(2.5f + i * 1.2f, 0f, -44f), Quaternion.Euler(0f, 180f, 0f));
                if (civ != null)
                {
                    GroundModel(civ, 0.02f);
                    SetupAnimator(civ);
                    Actor(civ);
                }
            }
            civilians.SetActive(false);
            GameObject houseShugao = LoadModel("Assets/Art/Characters/NPC_WangShugao/NPC_WangShugao.fbx", story,
                new Vector3(wangYard.x, wangYard.y, wangYard.z), Quaternion.Euler(0f, 180f, 0f));
            if (houseShugao != null)
            {
                houseShugao.name = "王叔杲_宅";
                GroundModel(houseShugao, Mathf.Max(0.02f, wangYard.y));
                SetupAnimator(houseShugao);
                Actor(houseShugao);
            }

            // 互动点
            Act2Interactable sand = Point(story, "Act2_SandTable", "sandtable", "筑堡沙盘", "按住 E 在沙盘上定墙线", new Vector3(-24.8f, 1.1f, 45f), 2.8f, 1f);
            Act2Interactable salt = Point(story, "Act2_SaltField", "salt", "盐场", "按住 E 煮盐", new Vector3(32f, 0.8f, 32f), 6f, 1f);
            Act2Interactable roster = Point(story, "Act2_Roster", "roster", "义师名录", "按住 E 记名", new Vector3(rosterPos.x, 1.0f, rosterPos.z), 2.8f, 1f);
            Act2Interactable court = Point(story, "Act2_Courtyard", "courtyard", "王叔杲宅", "进入王宅后按 E 决定宅院", new Vector3(wangYard.x, Mathf.Max(0.9f, wangYard.y), wangYard.z), 3.0f, 1f);
            Act2Interactable covenant = Point(story, "Act2_Covenant", "covenant", "族约碑", "按住 E 刻族约", new Vector3(stelePos.x, 1.2f, stelePos.z - 1.0f), 3f, 1f);
            // 夜议桌放在祠堂石台（y≈0.92）上，紧挨左侧水缸；互动点留在台阶下。
            Box(story, "Night_Table", new Vector3(-22f, 1.0f, 36f), new Vector3(1.8f, 0.15f, 1.0f), wood);
            for (int i = 0; i < 4; i++)
            {
                float lx = -22f + (i < 2 ? -0.72f : 0.72f);
                float lz = 36f + (i % 2 == 0 ? -0.36f : 0.36f);
                BoxNoCollider(story, "Night_Table_Leg_" + i, new Vector3(lx, 0.96f, lz), new Vector3(0.1f, 0.08f, 0.1f), wood);
            }
            for (int i = 0; i < 4; i++)
                BoxNoCollider(story, "Night_Token_" + i, new Vector3(-22.55f + i * 0.36f, 1.11f, 36f), new Vector3(0.22f, 0.08f, 0.16f), i == 0 ? stone : paper);
            Act2Interactable night = Point(story, "Act2_NightTable", "night", "夜议桌", "按住 E 夜议", new Vector3(-22f, 1.0f, 34.5f), 2.6f, 1f);


            GameObject north = new GameObject("Act2_NorthGatePoint");
            north.transform.SetParent(story, false);
            north.transform.position = new Vector3(0f, 0.1f, -38f);
            GameObject cannonObj = Box(story, "Act2_Cannon", new Vector3(-3f, 0.7f, -34f), new Vector3(1.6f, 0.8f, 0.8f), stone);
            Act2Interactable boat = Point(story, "Act2_BoatLookout", "boat", "北门看船", "按住 E 和王沛看一会儿船", new Vector3(2f, 1.0f, -40f), 2.6f, 1f);
            Act2Interactable cannon = Point(story, "Act2_CannonTest", "cannon", "试炮", "按住 E 点一次火", new Vector3(-3f, 1.0f, -34f), 2.4f, 1f);

            // 盐场三处实体：火塘、卤缸、盐盘，对应最新库 ENV_SaltFurnace / BrineVat / SaltSet
            Act2WorldChoice saltFireChoice = WorldChoice(story, "Salt_Fire_Choice", "salt_fire", 0, "火塘", "按 E 看火色", new Vector3(38f, 0.9f, 26f), 3.2f);
            Act2WorldChoice saltBrineChoice = WorldChoice(story, "Salt_Brine_Choice", "salt_brine", 1, "卤缸", "按 E 下卤水", new Vector3(28f, 0.9f, 28f), 3.2f);
            Act2WorldChoice saltPanChoice = WorldChoice(story, "Salt_Pan_Choice", "salt_pan", 2, "盐盘", "按 E 起盐", new Vector3(32f, 0.9f, 34f), 3.2f);

            // 王宅三处实体：田契 / 门洞 / 梁木
            Box(story, "Wang_Contract_Choice", new Vector3(wangDesk.x, wangDesk.y + 0.05f, wangDesk.z), new Vector3(0.55f, 0.04f, 0.4f), paper);
            WorldChoice(story, "Courtyard_In_Choice", "courtyard_in", 0, "王宅田契", "按 E 把宅子圈进墙内", new Vector3(wangDesk.x, wangDesk.y + 0.1f, wangDesk.z), 2.2f);
            WorldChoice(story, "Courtyard_Out_Choice", "courtyard_out", 1, "宅院门洞", "按 E 把宅子留在墙外", new Vector3(wangGate.x, Mathf.Max(0.9f, wangGate.y), wangGate.z), 2.4f);
            Box(story, "Wang_Beam_Choice", new Vector3(wangBeam.x, wangBeam.y, wangBeam.z), new Vector3(0.35f, 0.5f, 0.35f), wood);
            WorldChoice(story, "Courtyard_Self_Choice", "courtyard_self", 2, "王叔杲的梁木", "按 E 让他自己拆梁修水门", new Vector3(wangBeam.x, wangBeam.y + 0.2f, wangBeam.z), 2.2f);

            // 族约六块木牌 + 碑前确认：一字排开，玩家必须逐块走近
            string[] covenantLabels =
            {
                "助筑者免徭役三年", "守城死者，祠中留名", "三更后不得开城门",
                "盐场归公，牙行不得抽", "妇孺先撤", "匠人日给双粮"
            };
            for (int i = 0; i < 6; i++)
            {
                float x = stelePos.x - 3f + i * 1.2f;
                Box(story, "Covenant_Term_" + i, new Vector3(x, 0.9f, stelePos.z - 1.2f), new Vector3(0.55f, 0.08f, 0.3f), paper);
                WorldChoice(story, "Covenant_Term_Choice_" + i, "term_" + i, i, (i + 1) + "　" + covenantLabels[i], "按 E 拿起/放下", new Vector3(x, 1.05f, stelePos.z - 1.2f), 1.1f);
            }
            WorldChoice(story, "Covenant_Confirm_Choice", "covenant_confirm", 0, "族约碑", "按 E 凿碑", new Vector3(stelePos.x, 1.1f, stelePos.z - 1.0f), 2.0f);

            // 北门三个站位
            WorldChoice(story, "Martyr_Follow_Choice", "martyr_follow", 0, "跟王沛出城", "按 E 出城断后", new Vector3(-4f, 1.0f, -46f), 3.0f);
            WorldChoice(story, "Martyr_Stay_Choice", "martyr_stay", 1, "守工地合龙", "按 E 守最后一段墙", new Vector3(0f, 1.0f, -46f), 3.0f);
            WorldChoice(story, "Martyr_Protect_Choice", "martyr_protect", 2, "护民撤祠堂", "按 E 带百姓撤回祠堂", new Vector3(4f, 1.0f, -46f), 3.0f);

            GameObject systems = new GameObject("Act2_Systems");
            Act2Director director = systems.AddComponent<Act2Director>();

            // 第三幕设施：可选择建，也可以不建；写进 Act2State，第三幕直接读取。
            FacilityPoint(story, "Act2_Facility_Arrow", "arrow", "箭楼", "第三幕箭 +4（银150 木1）",
                new Vector3(-10f, 1.0f, 30f), 150, 1, 0, walker, director);
            FacilityPoint(story, "Act2_Facility_Oil", "oil", "油坊", "第三幕火油 +2（银150 木1）",
                new Vector3(28f, 1.0f, 24f), 150, 1, 0, walker, director);
            FacilityPoint(story, "Act2_Facility_Grain", "grain", "粮仓", "第三幕粮 +2（银200 石1）",
                new Vector3(8f, 1.0f, -8f), 200, 0, 1, walker, director);
            FacilityPoint(story, "Act2_Facility_Signal", "signal", "旗台", "第三幕族望 +1（银150 木1）",
                new Vector3(4f, 1.0f, -32f), 150, 1, 0, walker, director);

            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "Act2_GuideBeacon";
            beacon.transform.position = new Vector3(-24.8f, 3f, 45f);
            beacon.transform.localScale = new Vector3(0.12f, 1.4f, 0.12f);
            beacon.GetComponent<Renderer>().sharedMaterial = Mat("Act2Beacon", new Color(1f, 0.72f, 0.18f));
            Object.DestroyImmediate(beacon.GetComponent<Collider>());
            director.guideBeacon = beacon.transform;
            director.player = walker;
            walker.director = director;
            director.sandtable = sand;
            director.saltField = salt;
            director.rosterTable = roster;
            director.courtyard = court;
            director.covenantStele = covenant;
            director.nightTable = night;
            director.boatPoint = boat;
            director.cannonPoint = cannon;
            director.cannon = cannonObj.transform;
            director.sandTableVisual = actualView;
            director.sandCamera = sandCam;
            director.saltFire = saltFireChoice.transform;
            director.saltBrine = saltBrineChoice.transform;
            director.saltPan = saltPanChoice.transform;
            director.courtyardIndoor = courtyardIndoor.transform;
            director.worldWallRiver = worldWallRiver;
            director.worldWallHill = worldWallHill;
            director.worldTowerEast = worldTowerEast;
            director.worldTowerNorth = worldTowerNorth;
            director.worldConstructionCrew = worldCrew;
            director.worldCompleteWall = worldCompleteWall;
            director.worldWangEnclosure = worldWangEnclosure;
            director.northGateBuild = northGateBuild;
            director.civilianGroup = civilians;
            director.rosterProp = rosterProp != null ? rosterProp.transform : null;
            director.wokouA = wokouA;
            director.wokouB = wokouB;
            director.wokouC = wokouC;
            foreach (Act2SandHotspot hotspot in sandRoot.GetComponentsInChildren<Act2SandHotspot>(true))
                hotspot.director = director;
            director.elder = elder != null ? elder.transform : null;
            director.wangShugao = shugao != null ? shugao.transform : null;
            director.wangPei = pei != null ? pei.transform : null;
            director.wangDe = de != null ? de.transform : null;
            director.northGate = north.transform;

            foreach (Act2Interactable i in new[] { sand, salt, roster, court, covenant, night, boat, cannon })
            {
                i.player = walker;
                i.director = director;
            }
            foreach (Act2Actor a in new[] { elderActor, shugaoActor, peiActor, deActor })
            {
                if (a != null) a.player = player.transform;
            }
            foreach (Act2WorldChoice wc in Object.FindObjectsOfType<Act2WorldChoice>(true))
            {
                wc.director = director;
                wc.player = walker;
            }

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.42f, 0.44f, 0.42f);
            RenderSettings.fogDensity = 0.004f;

            const string path = "Assets/第二幕/Scenes/Act2_1560.unity";
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Act1_ROC.unity", true),
                new EditorBuildSettingsScene(path, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Act2] 已生成第二幕原型：" + path);
        }

        private static void ApplyMingMaterials(GameObject model)
        {
            if (model == null) return;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (r == null || r.sharedMaterial == null) continue;
                string name = r.sharedMaterial.name;
                string path = "Assets/Art/Materials/MING/" + name + ".mat";
                Material ming = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (ming != null) r.sharedMaterial = ming;
            }
        }

        private static void AddMeshColliders(GameObject model)
        {
            if (model == null) return;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (mf.gameObject.name.StartsWith("NOCOL_")) continue;
                if (mf.GetComponent<Collider>() != null) continue;
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
        }

        private static void AddWalkableMeshColliders(GameObject model)
        {
            if (model == null) return;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                string n = mf.gameObject.name;
                if (n.StartsWith("NOCOL_") || n.StartsWith("Door_") || n.StartsWith("ROOF_") || n.StartsWith("Beam_Removable")) continue;
                if (mf.GetComponent<Collider>() != null) continue;
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
        }

        private static GameObject BuildWallGroup(Transform parent, string name, float x, float z0, float z1, float yaw)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            for (float z = z0; z <= z1; z += 8f)
                AddMingBuilding(group.transform, "BLD_Wall_Seg", new Vector3(x, 0f, z), yaw);
            return group;
        }

        private static void SetupCombatAnimator(GameObject model)
        {
            if (model == null) return;
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null) return;
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/Animations/AC_Combat.controller");
            if (controller != null) { animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; }
        }

        private static void AddInteriorColliders(GameObject model)
        {
            if (model == null) return;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("COL_")) continue;
                MeshFilter mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                MeshCollider mc = t.GetComponent<MeshCollider>();
                if (mc == null) mc = t.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
        }

        private static void AddBuildingCollider(GameObject model)
        {
            if (model == null || model.GetComponent<Collider>() != null) return;
            Renderer[] rs = model.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            BoxCollider bc = model.AddComponent<BoxCollider>();
            bc.center = model.transform.InverseTransformPoint(b.center);
            Vector3 size = model.transform.InverseTransformVector(b.size);
            bc.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        private static Act2WorldChoice WorldChoice(Transform parent, string name, string id, int option, string label, string prompt, Vector3 pos, float radius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Act2WorldChoice wc = go.AddComponent<Act2WorldChoice>();
            wc.choiceId = id;
            wc.option = option;
            wc.label = label;
            wc.prompt = prompt;
            wc.radius = radius;
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Marker";
            marker.transform.SetParent(go.transform, false);
            marker.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            marker.transform.localScale = new Vector3(0.08f, 0.55f, 0.08f);
            marker.GetComponent<Renderer>().sharedMaterial = Mat("WorldChoiceMarker", new Color(1f, 0.72f, 0.18f));
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            wc.marker = marker;
            return wc;
        }

        private static void SandHotspot(Transform parent, string name, Vector3 pos, Vector3 scale, string decision, int option, string label)
        {
            GameObject go = Box(parent, name, pos, scale, Mat("SandHot_" + name, new Color(0.78f, 0.62f, 0.28f)));
            Act2SandHotspot hotspot = go.AddComponent<Act2SandHotspot>();
            hotspot.decision = decision;
            hotspot.option = option;
            hotspot.label = label;
            hotspot.targetRenderer = go.GetComponent<Renderer>();
            hotspot.normal = new Color(0.78f, 0.62f, 0.28f);
            hotspot.hover = new Color(1f, 0.86f, 0.25f);
        }

        private static void HideVatNear(GameObject shrine, Vector3 center)
        {
            foreach (Renderer r in shrine.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Bounds b = r.bounds;
                Vector3 flat = new Vector3(b.center.x, 0f, b.center.z);
                Vector3 target = new Vector3(center.x, 0f, center.z);
                if (Vector3.Distance(flat, target) < 1.8f && b.size.y > 0.35f && b.size.y < 2.2f && b.size.x < 2.5f && b.size.z < 2.5f)
                {
                    r.gameObject.SetActive(false);
                }
            }
        }

        private static void BuildWangHouse(Transform parent, Material wood, Material paper, Material stone)
        {
            Vector3 c = new Vector3(-34f, 0f, 0f);
            GameObject root = new GameObject("Act2_WangHouse_Interior");
            root.transform.SetParent(parent, false);
            Box(root.transform, "WangFloor", c + new Vector3(0f, 0.05f, 0f), new Vector3(10f, 0.1f, 8f), stone);
            Box(root.transform, "WangWall_Back", c + new Vector3(0f, 1.6f, 4f), new Vector3(10f, 3.2f, 0.35f), wood);
            Box(root.transform, "WangWall_Left", c + new Vector3(-5f, 1.6f, 0f), new Vector3(0.35f, 3.2f, 8f), wood);
            Box(root.transform, "WangWall_Right", c + new Vector3(5f, 1.6f, 0f), new Vector3(0.35f, 3.2f, 8f), wood);
            Box(root.transform, "WangWall_FrontL", c + new Vector3(-3.5f, 1.6f, -4f), new Vector3(3f, 3.2f, 0.35f), wood);
            Box(root.transform, "WangWall_FrontR", c + new Vector3(3.5f, 1.6f, -4f), new Vector3(3f, 3.2f, 0.35f), wood);
            Box(root.transform, "WangDoorTop", c + new Vector3(0f, 3.0f, -4f), new Vector3(2f, 0.6f, 0.35f), wood);
            GameObject roofL = Box(root.transform, "WangRoof_L", c + new Vector3(0f, 3.5f, -2.1f), new Vector3(11f, 0.22f, 4.5f), stone);
            roofL.transform.rotation = Quaternion.Euler(-24f, 0f, 0f);
            GameObject roofR = Box(root.transform, "WangRoof_R", c + new Vector3(0f, 3.5f, 2.1f), new Vector3(11f, 0.22f, 4.5f), stone);
            roofR.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            Box(root.transform, "WangRoof_Ridge", c + new Vector3(0f, 3.95f, 0f), new Vector3(11.2f, 0.18f, 0.3f), stone);
            Box(root.transform, "WangWindow_L", c + new Vector3(-5.0f, 1.7f, 0.8f), new Vector3(0.08f, 0.8f, 1.2f), Mat("WangWindow", new Color(0.12f, 0.12f, 0.10f)));
            Box(root.transform, "WangWindow_R", c + new Vector3(5.0f, 1.7f, -0.8f), new Vector3(0.08f, 0.8f, 1.2f), Mat("WangWindow2", new Color(0.12f, 0.12f, 0.10f)));
            Box(root.transform, "WangPlaque", c + new Vector3(0f, 2.7f, -4.22f), new Vector3(1.4f, 0.42f, 0.08f), wood);
            BoxNoCollider(root.transform, "WangStep", c + new Vector3(0f, 0.15f, -4.6f), new Vector3(2.4f, 0.3f, 0.8f), stone);
            BoxNoCollider(root.transform, "WangPath", c + new Vector3(0f, 0.045f, -8f), new Vector3(3.2f, 0.09f, 7f), stone);
            Box(root.transform, "WangCourtWall_L", c + new Vector3(-5.2f, 0.7f, -8f), new Vector3(0.3f, 1.4f, 8f), wood);
            Box(root.transform, "WangCourtWall_R", c + new Vector3(5.2f, 0.7f, -8f), new Vector3(0.3f, 1.4f, 8f), wood);
            BoxNoCollider(root.transform, "WangCourtWall_FrontL", c + new Vector3(-3.5f, 0.7f, -12f), new Vector3(3f, 1.4f, 0.3f), wood);
            BoxNoCollider(root.transform, "WangCourtWall_FrontR", c + new Vector3(3.5f, 0.7f, -12f), new Vector3(3f, 1.4f, 0.3f), wood);
            BoxNoCollider(root.transform, "WangGate_L", c + new Vector3(-1.3f, 1.1f, -12f), new Vector3(0.3f, 2.2f, 0.3f), stone);
            BoxNoCollider(root.transform, "WangGate_R", c + new Vector3(1.3f, 1.1f, -12f), new Vector3(0.3f, 2.2f, 0.3f), stone);
            BoxNoCollider(root.transform, "WangGateTop", c + new Vector3(0f, 2.25f, -12f), new Vector3(2.9f, 0.35f, 0.35f), stone);
            Box(root.transform, "WangTable", c + new Vector3(-1.6f, 0.8f, 1.8f), new Vector3(2.2f, 0.15f, 1.0f), wood);
            Box(root.transform, "WangBeam", c + new Vector3(2.2f, 0.8f, 2.2f), new Vector3(0.25f, 0.25f, 3.2f), wood);
            Box(root.transform, "WangContract", c + new Vector3(-1.6f, 0.92f, 1.8f), new Vector3(0.6f, 0.02f, 0.4f), paper);
            BoxNoCollider(root.transform, "WangDoor_L", c + new Vector3(-1.0f, 1.5f, -3.85f), new Vector3(0.12f, 2.8f, 0.12f), wood);
            BoxNoCollider(root.transform, "WangDoor_R", c + new Vector3(1.0f, 1.5f, -3.85f), new Vector3(0.12f, 2.8f, 0.12f), wood);
            GameObject lightObj = new GameObject("WangHouse_Light");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.position = c + new Vector3(0f, 2.4f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.76f, 0.48f);
            light.range = 8f;
            light.intensity = 1.3f;
        }

        private static Vector3 AnchorOr(GameObject root, string name, Vector3 fallback)
        {
            Transform t = FindDeep(root != null ? root.transform : null, name);
            return t != null ? t.position : fallback;
        }

        private static GameObject AddProp(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            string path = "Assets/Art/Props/" + name + "/" + name + ".fbx";
            GameObject go = LoadModel(path, parent, pos, rot);
            if (go != null && pos.y <= 0.2f) GroundModel(go, 0.02f);
            return go;
        }

        private static GameObject AddEnv(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            string path = "Assets/Art/Environments/" + name + "/" + name + ".fbx";
            GameObject go = LoadModel(path, parent, pos, rot);
            if (go != null && pos.y <= 0.2f) GroundModel(go, 0.02f);
            return go;
        }

        private static GameObject AddMingBuilding(Transform parent, string name, Vector3 pos, float yaw)
        {
            string path = "Assets/Art/Buildings/" + name + "/" + name + ".fbx";
            GameObject go = LoadModel(path, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            if (go == null) return null;
            ApplyMingMaterials(go);
            AddMeshColliders(go);
            return go;
        }

        private static void RebuildWangHouseCollision(GameObject house)
        {
            if (house == null) return;
            // 原 FBX 是一整块合并 MeshCollider，门洞没法单独挖开。
            // 去掉整块碰撞，用外墙盒体 + 门洞缺口代替；室内细碎碰撞仍保留。
            foreach (Collider c in house.GetComponentsInChildren<Collider>(true))
            {
                if (c == null) continue;
                if (c.name == house.name || c.name == "ENV_WangHouse")
                    Object.DestroyImmediate(c);
            }

            Renderer[] renderers = house.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            Transform door = FindDeep(house.transform, "ANCHOR_Door");
            float doorZ = door != null ? door.position.z : b.center.z;
            float h = Mathf.Max(3.6f, b.size.y);
            float cy = b.min.y + h * 0.5f;
            float t = 0.45f;
            Transform parent = house.transform.parent;
            WallBox(parent, "COL_Wang_West", new Vector3(b.min.x + t * 0.5f, cy, b.center.z), new Vector3(t, h, b.size.z));
            WallBox(parent, "COL_Wang_North", new Vector3(b.center.x, cy, b.max.z - t * 0.5f), new Vector3(b.size.x, h, t));
            WallBox(parent, "COL_Wang_South", new Vector3(b.center.x, cy, b.min.z + t * 0.5f), new Vector3(b.size.x, h, t));
            float gap = 1.35f;
            float lowMax = doorZ - gap;
            float highMin = doorZ + gap;
            float lowLen = lowMax - b.min.z;
            float highLen = b.max.z - highMin;
            if (lowLen > 0.1f)
                WallBox(parent, "COL_Wang_East_Low", new Vector3(b.max.x - t * 0.5f, cy, b.min.z + lowLen * 0.5f), new Vector3(t, h, lowLen));
            if (highLen > 0.1f)
                WallBox(parent, "COL_Wang_East_High", new Vector3(b.max.x - t * 0.5f, cy, highMin + highLen * 0.5f), new Vector3(t, h, highLen));
        }

        private static void WallBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }

        private static void ClearCollidersNear(GameObject root, Vector3 point, float radius)
        {
            if (root == null) return;
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                if (c == null) continue;
                Vector3 p = c.bounds.center;
                if (Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(point.x, 0f, point.z)) <= radius)
                    Object.DestroyImmediate(c);
            }
        }

        private static void OpenGateDoors(GameObject gate)
        {
            if (gate == null) return;
            foreach (string side in new[] { "L", "R" })
            {
                Transform door = FindDeep(gate.transform, "Gate_Door_" + side);
                Transform open = FindDeep(gate.transform, "ANCHOR_Gate_Door_" + side + "_Open");
                if (door != null && open != null)
                {
                    door.localRotation = open.localRotation;
                    continue;
                }
                // 兜底：没有开门锚点时，至少不要让门扇碰撞体堵住门洞。
                foreach (Collider c in gate.GetComponentsInChildren<Collider>(true))
                    if (c != null && c.name == "COL_Gate_Door_" + side) Object.DestroyImmediate(c);
            }
        }

        private static void OpenDoors(GameObject house)
        {
            if (house == null) return;
            foreach (Transform t in house.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Door_L" || t.name == "Door_L_01")
                {
                    Transform open = FindDeep(house.transform, "ANCHOR_Door_L_Open");
                    if (open != null) t.localRotation = open.localRotation;
                    else t.Rotate(0f, -78f, 0f, Space.Self);
                }
                else if (t.name == "Door_R" || t.name == "Door_R_01")
                {
                    Transform open = FindDeep(house.transform, "ANCHOR_Door_R_Open");
                    if (open != null) t.localRotation = open.localRotation;
                    else t.Rotate(0f, 78f, 0f, Space.Self);
                }
            }
        }

        private static void AddNamelessMilitia(Transform parent)
        {
            string[] paths =
            {
                "Assets/Art/Characters/NPC_Militia_A/NPC_Militia_A.fbx",
                "Assets/Art/Characters/NPC_Militia_B/NPC_Militia_B.fbx",
                "Assets/Art/Characters/NPC_Militia_C/NPC_Militia_C.fbx"
            };
            Vector3[] positions =
            {
                new Vector3(-18f, 0f, 23f),
                new Vector3(10f, 0f, 12f),
                new Vector3(-28f, 0f, 6f)
            };
            Material band = Mat("NamelessBand", new Color(0.38f, 0.08f, 0.05f));
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject go = LoadModel(paths[i], parent, positions[i], Quaternion.Euler(0f, 180f + i * 42f, 0f));
                if (go == null) continue;
                go.name = "无名士兵_" + (i + 1);
                GroundModel(go, 0.02f);
                SetupAnimator(go);
                GameObject headband = GameObject.CreatePrimitive(PrimitiveType.Cube);
                headband.name = "无名_头巾";
                headband.transform.SetParent(go.transform, false);
                headband.transform.localPosition = new Vector3(0f, 1.66f, 0f);
                headband.transform.localScale = new Vector3(0.32f, 0.07f, 0.32f);
                headband.GetComponent<Renderer>().sharedMaterial = band;
                Object.DestroyImmediate(headband.GetComponent<Collider>());
                Act2Actor actor = Actor(go);
                if (actor != null) actor.actorName = "无名义兵";
            }
        }

        private static void FacilityPoint(Transform parent, string name, string id, string label, string detail,
            Vector3 pos, int silver, int wood, int stone, Act2Player player, Act2Director director)
        {
            AddProp(parent, "PROP_Scaffold", new Vector3(pos.x, 0f, pos.z), Quaternion.identity);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Act2Facility f = go.AddComponent<Act2Facility>();
            f.id = id;
            f.label = label;
            f.detail = detail;
            f.silverCost = silver;
            f.woodCost = wood;
            f.stoneCost = stone;
            f.player = player;
            f.director = director;
        }

        private static Act2Interactable Point(Transform parent, string name, string id, string label, string prompt, Vector3 pos, float radius, float hold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Act2Interactable i = go.AddComponent<Act2Interactable>();
            i.id = id; i.label = label; i.prompt = prompt; i.radius = radius; i.holdDuration = hold;
            return i;
        }

        private static Act2Actor Actor(GameObject model)
        {
            if (model == null) return null;
            Act2Actor a = model.GetComponent<Act2Actor>();
            if (a == null) a = model.AddComponent<Act2Actor>();
            return a;
        }

        private static void SetupAnimator(GameObject model)
        {
            if (model == null) return;
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null) return;
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/Animations/AC_Humanoid_Locomotion.controller");
            if (controller != null) { animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; }
        }

        private static void GroundModel(GameObject model, float floorY)
        {
            if (model == null) return;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            model.transform.position += Vector3.up * (floorY + 0.015f - b.min.y);
        }

        private static GameObject BuildActualSandTable(Transform parent, Vector3 sandPos, out Act2SandTable view)
        {
            view = null;
            Vector3 basePos = new Vector3(sandPos.x, 0.9f, sandPos.z);
            GameObject table = LoadModel("Assets/Art/Environments/ENV_SandTable/ENV_SandTable.fbx", parent, basePos, Quaternion.identity);
            if (table == null) return null;
            table.name = "Act2_SandTable_Actual";
            Transform origin = FindDeep(table.transform, "ANCHOR_SandOrigin");
            if (origin == null) origin = table.transform;

            GameObject wall = LoadChild("Assets/Art/Props/PROP_Sand_Wall/PROP_Sand_Wall.fbx", origin);
            GameObject gate = LoadChild("Assets/Art/Props/PROP_Sand_Gate/PROP_Sand_Gate.fbx", origin);
            GameObject tower = LoadChild("Assets/Art/Props/PROP_Sand_Tower/PROP_Sand_Tower.fbx", origin);
            GameObject house = LoadChild("Assets/Art/Props/PROP_Sand_House/PROP_Sand_House.fbx", origin);
            GameObject flags = LoadChild("Assets/Art/Props/PROP_Sand_Flags/PROP_Sand_Flags.fbx", origin);
            AttachSandCards(table.transform, flags);

            Transform kit = FindDeep(wall != null ? wall.transform : null, "Kit");
            if (kit != null) kit.gameObject.SetActive(false);
            Transform cover = FindDeep(table.transform, "Cover_1945");
            if (cover != null) cover.gameObject.SetActive(false);

            view = table.AddComponent<Act2SandTable>();
            view.wallRiver = ChildObject(wall, "Wall_River");
            view.wallHill = ChildObject(wall, "Wall_Hill");
            view.towerEast = ChildObject(tower, "Tower_East");
            view.towerNorth = ChildObject(tower, "Tower_North");
            view.waterOpen = ChildObject(gate, "Water_Flow");
            view.waterClosed = ChildObject(gate, "Water_Still");
            view.courtyardInside = null;
            view.courtyardOutside = null;

            SetLayerRecursive(table, 31);
            foreach (GameObject go in new[] { wall, gate, tower, house, flags })
                if (go != null) SetLayerRecursive(go, 31);
            view.Apply();
            return table;
        }

        private static void AttachSandCards(Transform table, GameObject flags)
        {
            if (table == null || flags == null) return;
            foreach (string key in new[] { "Wall", "Tower", "Water", "House" })
            {
                Transform card = FindDeep(flags.transform, "Card_" + key);
                Transform anchor = FindDeep(table, "ANCHOR_Card_" + key);
                if (card == null || anchor == null) continue;
                GameObject copy = Object.Instantiate(card.gameObject, anchor);
                copy.name = "Card_" + key;
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = Vector3.one;
                Object.DestroyImmediate(card.gameObject);
            }
        }

        private static GameObject ChildObject(GameObject root, string name)
        {
            Transform t = FindDeep(root != null ? root.transform : null, name);
            return t != null ? t.gameObject : null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject LoadChild(string path, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[Act2] 缺沙盘模型 " + path); return null; }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go;
        }

        private static GameObject LoadModel(string path, Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[Act2] 缺模型 " + path); return null; }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = position;
            go.transform.rotation = rotation;
            return go;
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject BoxNoCollider(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = Box(parent, name, pos, scale, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material Mat(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader);
            m.name = name; m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            return m;
        }
    }
}
#endif




