#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Rupu.Act2;
using Rupu.Act3;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第三幕场景：以第二幕已经建成的永昌堡为底，清除第二幕玩法物件，
    /// 在城堡内外加八个战场锚点/机关/敌人池，而不是另建一座城。
    /// </summary>
    public static class Act3SceneBuilder
    {
        public const string ScenePath = "Assets/第三幕/Scenes/Act3_1560.unity";
        public const string Act2ScenePath = "Assets/第二幕/Scenes/Act2_1560.unity";

        [MenuItem("入谱/第三幕/从第二幕城堡生成守城战场", priority = 1)]
        public static void Create()
        {
            System.IO.Directory.CreateDirectory("Assets/第三幕/Scenes");
            Scene scene = EditorSceneManager.OpenScene(Act2ScenePath);
            if (!scene.IsValid())
            {
                Debug.LogError("[Act3] 找不到第二幕城堡场景 " + Act2ScenePath);
                return;
            }
            CleanAct2Gameplay();
            ShowCompletedCastle();


            InvisibleGround(new Vector3(0f, -0.7f, 10f), new Vector3(160f, 1f, 150f));
            Material water = Mat("A3_Water", new Color(0.12f, 0.22f, 0.25f));
            Material wood = Mat("A3_Wood", new Color(0.30f, 0.20f, 0.12f));
            Material stone = Mat("A3_Stone", new Color(0.42f, 0.41f, 0.37f));

            GameObject story = GameObject.Find("ACT2_STORY");
            if (story == null) story = new GameObject("ACT3_STORY");
            story.name = "ACT3_STORY";
            BuildFullWall(story.transform);

            // W1 东门：玩家在城内门洞内侧，倭寇在墙外；四边城墙单独重建，避免第二幕城墙状态未激活。
            Box(story.transform, "A3_Water", new Vector3(58f, -0.1f, 18f), new Vector3(14f, 0.04f, 18f), water, false);
            LoadModel("Buildings/BLD_MING_Dock/BLD_MING_Dock.fbx", story.transform, new Vector3(56f, 0f, 16f), 0f);
            LoadModel("Props/PROP_CannonEmplacement/PROP_CannonEmplacement.fbx", story.transform, new Vector3(51f, 7.1f, 13f), 90f);
            GameObject cannon = LoadModel("Props/PROP_Cannon_Ming/PROP_Cannon_Ming.fbx", story.transform, new Vector3(51f, 7.15f, 13f), 90f);
            if (cannon != null) cannon.name = "A3_Cannon";
            LoadModel("Props/PROP_BucketSand/PROP_BucketSand.fbx", story.transform, new Vector3(50f, 7.15f, 10f), 0f);
            LoadModel("Environments/ENV_Barricade_A/ENV_Barricade_A.fbx", story.transform, new Vector3(59f, 0f, 12f), 0f);
            List<GameObject> ships = new List<GameObject>();
            ships.Add(LoadModel("Props/PROP_FireShip/PROP_FireShip.fbx", story.transform, new Vector3(55f, 0f, 23f), 180f));
            ships.Add(LoadModel("Props/PROP_FireShip/PROP_FireShip.fbx", story.transform, new Vector3(59f, 0f, 24f), 180f));
            foreach (var s in ships) if (s != null) LoadPrefab("VFX/PF_VFX_Fire.prefab", s.transform, new Vector3(0f, 1.2f, 0f));

            // W2 东水门：堡东墙外水口
            GameObject waterGate = LoadModel("Buildings/BLD_Wall_WaterGate/BLD_Wall_WaterGate.fbx", story.transform,
                new Vector3(52f, 0f, 30f), 90f);
            if (waterGate != null) waterGate.name = "A3_WaterGate";
            LoadModel("Buildings/BLD_MING_WaterGate_Sluice/BLD_MING_WaterGate_Sluice.fbx", story.transform,
                new Vector3(52f, 0f, 30f), 90f);
            LoadModel("Props/PROP_WaterWheel/PROP_WaterWheel.fbx", story.transform, new Vector3(52f, 7.2f, 28f), 0f);
            Box(story.transform, "A3_WaterGatePool", new Vector3(58f, -0.08f, 28f), new Vector3(10f, 0.04f, 12f), water, false);

            // W4 东墙火段
            LoadModel("Buildings/BLD_Wall_Seg/BLD_Wall_Seg.fbx", story.transform, new Vector3(56f, 0f, -8f), 90f);
            LoadModel("Environments/ENV_WallBreach/ENV_WallBreach.fbx", story.transform, new Vector3(55f, 0f, -6f), 90f);
            LoadPrefab("VFX/PF_VFX_Fire.prefab", story.transform, new Vector3(56f, 1f, -8f));

            // W5 祖祠已有，只补证据桌
            Box(story.transform, "A3_EvidenceTable", new Vector3(-20f, 0.75f, 38f), new Vector3(2.2f, 0.15f, 1.1f), wood);
            LoadModel("Props/PROP_Roster/PROP_Roster.fbx", story.transform, new Vector3(-20f, 0.9f, 38f), 180f);
            LoadModel("Props/PROP_Covenant/PROP_Covenant.fbx", story.transform, new Vector3(-18f, 0.95f, 38f), 180f);

            // W6 粮仓：堡内东侧空场
            GameObject granary = LoadModel("Buildings/BLD_MING_Granary/BLD_MING_Granary.fbx", story.transform,
                new Vector3(28f, 0f, 2f), 0f);
            if (granary != null) granary.name = "A3_Granary";
            LoadModel("Environments/ENV_Yongchang_FieldsIn/ENV_Yongchang_FieldsIn.fbx", story.transform,
                new Vector3(32f, 0f, 6f), 0f);
            LoadPrefab("VFX/PF_VFX_Fire.prefab", story.transform, new Vector3(28f, 1f, 5f));

            // W8 环海楼：堡东南外侧
            GameObject huanhai = LoadModel("Buildings/BLD_MING_HuanhaiLou/BLD_MING_HuanhaiLou.fbx", story.transform,
                new Vector3(56f, 0f, 40f), 180f);
            if (huanhai != null) huanhai.name = "A3_HuanhaiLou";
            LoadModel("Buildings/BLD_Wall_Wengcheng/BLD_Wall_Wengcheng.fbx", story.transform,
                new Vector3(60f, 0f, 40f), 90f);

            // 玩家与镜头
            GameObject camObj = new GameObject("A3_Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 180f;
            camObj.AddComponent<AudioListener>();

            GameObject playerObj = LoadModel("Characters/CH_WangYan_1560/CH_WangYan_1560.fbx", null,
                new Vector3(51f, 7.25f, 10f), 0f);
            Act3Player walker = null;
            if (playerObj != null)
            {
                playerObj.name = "A3_Player";
                GroundModel(playerObj, 0.02f);
                SetupLocomotion(playerObj);
                CharacterController cc = playerObj.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.radius = 0.34f;
                cc.center = new Vector3(0f, 0.9f, 0f);
                cc.stepOffset = 0.45f;
                cc.slopeLimit = 50f;
                cc.skinWidth = 0.04f;
                cc.minMoveDistance = 0f;
                walker = playerObj.AddComponent<Act3Player>();
            }

            GameObject systems = new GameObject("A3_SYSTEMS");
            Act3Director director = systems.AddComponent<Act3Director>();
            if (walker != null)
            {
                walker.director = director;
                walker.cameraDistance = 3.4f;
                walker.cameraHeight = 1.75f;
                director.player = walker;
            }
            director.cannon = cannon != null ? cannon.transform : null;
            director.cannonVfx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/VFX/PF_VFX_Fire.prefab");
            director.fireShips = ships.ToArray();

            Transform[] starts = new Transform[8];
            Vector3[] startPos =
            {
                new Vector3(51f, 7.25f, 10f), new Vector3(52f, 7.25f, 28f),
                new Vector3(14f, 7.25f, -38f), new Vector3(52f, 7.25f, -10f),
                new Vector3(-20f, 0.15f, 34f), new Vector3(22f, 0.15f, 10f),
                new Vector3(52f, 7.25f, 6f), new Vector3(48f, 0.15f, 34f)
            };
            for (int i = 0; i < 8; i++)
            {
                GameObject st = new GameObject("A3_WaveStart_" + (i + 1));
                st.transform.SetParent(story.transform, false);
                st.transform.position = startPos[i];
                starts[i] = st.transform;
            }
            director.waveStarts = starts;

            MakePoint(story.transform, "A3_CannonPoint", "cannon", "火炮", "按 E：装药 / 装弹 / 点火", new Vector3(51f, 7.3f, 11.5f), walker, director);
            MakePoint(story.transform, "A3_WaterWheelPoint", "waterwheel", "水门绞盘", "按 E：转水轮", new Vector3(52f, 7.3f, 28f), walker, director);
            MakePoint(story.transform, "A3_LadderPoint", "ladder", "北门云梯", "按 E：推梯 / 落闩", new Vector3(12f, 7.3f, -38f), walker, director);
            MakePoint(story.transform, "A3_FirePoint", "fire", "城墙火", "按 E：灭火", new Vector3(52f, 7.3f, -8f), walker, director);
            MakePoint(story.transform, "A3_EvidenceSalt", "evidence_salt", "盐场账", "按 E：查盐场账", new Vector3(-23f, 1f, 38f), walker, director);
            MakePoint(story.transform, "A3_EvidenceRoster", "evidence_roster", "名录/门籍", "按 E：查名录与门籍", new Vector3(-18f, 1f, 38f), walker, director);
            MakePoint(story.transform, "A3_EvidenceGate", "evidence_gate", "腰牌/血布", "按 E：查腰牌与血布", new Vector3(-20f, 1f, 36f), walker, director);
            MakePoint(story.transform, "A3_GranaryPoint", "granary", "粮仓", "按 E：抢粮 / 灭火", new Vector3(28f, 1f, 10f), walker, director);
            MakePoint(story.transform, "A3_NodeWater", "node_water", "东水门节点", "按 E：守节点", new Vector3(52f, 7.3f, 28f), walker, director);
            MakePoint(story.transform, "A3_NodeNorth", "node_north", "北门节点", "按 E：守节点", new Vector3(52f, 7.3f, 18f), walker, director);
            MakePoint(story.transform, "A3_NodeFire", "node_fire", "缺口节点", "按 E：守节点", new Vector3(52f, 7.3f, 8f), walker, director);
            MakePoint(story.transform, "A3_VolleyPoint", "volley", "环海楼炮位", "按 E：装药 / 装弹 / 点火", new Vector3(56f, 1f, 36f), walker, director);

            Act3Enemy[] wokou = new Act3Enemy[8];
            Vector3[] spawns =
            {
                new Vector3(58f, 0f, 14f), new Vector3(54f, 0f, 14f), new Vector3(56f, 0f, 18f),
                new Vector3(56f, 0f, 30f), new Vector3(0f, 0f, -30f), new Vector3(28f, 0f, 6f),
                new Vector3(28f, 0f, 12f), new Vector3(54f, 0f, 38f)
            };
            for (int i = 0; i < wokou.Length; i++)
            {
                GameObject e = LoadModel("Enemies/EN_Wokou_Sword_A/EN_Wokou_Sword_A.fbx", story.transform, spawns[i], 180f);
                if (e == null) continue;
                e.name = "A3_Wokou_" + i;
                GroundModel(e, 0.02f);
                SetupCombat(e);
                Act3Enemy ai = e.AddComponent<Act3Enemy>();
                ai.director = director;
                ai.player = walker;
                e.SetActive(false);
                wokou[i] = ai;
            }
            director.wokou = wokou;

            Act3Enemy[] bosses = new Act3Enemy[2];
            bosses[0] = MakeBoss("Bosses/BOSS_Chiyan/BOSS_Chiyan.fbx", "A3_Chiyan", new Vector3(54f, 0f, -4f), story.transform, director, walker);
            bosses[1] = MakeBoss("Bosses/BOSS_Guiwo/BOSS_Guiwo.fbx", "A3_Guiwo", new Vector3(56f, 0f, 42f), story.transform, director, walker);
            director.bosses = bosses;

            GameObject agui = LoadModel("Characters/NPC_Militia_D/NPC_Militia_D.fbx", story.transform,
                new Vector3(54f, 0f, 7f), 180f);
            if (agui != null) { agui.name = "A3_Agui_Placeholder"; GroundModel(agui, 0.02f); SetupLocomotion(agui); }
            director.agui = agui;

            AddBoundary(story.transform, new Vector3(0f, 1.2f, -40f), new Vector3(140f, 3f, 0.5f));
            AddBoundary(story.transform, new Vector3(-60f, 1.2f, 10f), new Vector3(0.5f, 3f, 110f));
            AddBoundary(story.transform, new Vector3(62f, 1.2f, 10f), new Vector3(0.5f, 3f, 110f));
            AddBoundary(story.transform, new Vector3(0f, 1.2f, 55f), new Vector3(140f, 3f, 0.5f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Act3] 已在第二幕城堡上生成第三幕八波场景：" + ScenePath);
        }

        private static void CleanAct2Gameplay()
        {
            foreach (var c in Object.FindObjectsOfType<Act2Director>(true)) Object.DestroyImmediate(c);
            foreach (var c in Object.FindObjectsOfType<Act2Player>(true)) Object.DestroyImmediate(c);
            foreach (var c in Object.FindObjectsOfType<Act2Interactable>(true)) Object.DestroyImmediate(c);
            foreach (var c in Object.FindObjectsOfType<Act2WorldChoice>(true)) Object.DestroyImmediate(c);
            foreach (var c in Object.FindObjectsOfType<Act2Facility>(true)) Object.DestroyImmediate(c);
            foreach (var c in Object.FindObjectsOfType<Act2Actor>(true)) Object.DestroyImmediate(c);
            foreach (var c in Object.FindObjectsOfType<Act2SandHotspot>(true)) Object.DestroyImmediate(c);
        }

        private static void ShowCompletedCastle()
        {
            var complete = GameObject.Find("Act2_CompletedCityWall");
            if (complete != null) complete.SetActive(false);
            var build = GameObject.Find("ENV_NorthGate_Build");
            if (build != null) build.SetActive(false);
            var crew = GameObject.Find("Act2_ConstructionCrew");
            if (crew != null) crew.SetActive(false);
            var gate = GameObject.Find("Act2_NorthGate");
            if (gate != null) gate.SetActive(true);
            var player = GameObject.Find("Act2_Player");
            if (player != null) Object.DestroyImmediate(player);
            var cam = GameObject.Find("Act2_Camera");
            if (cam != null) Object.DestroyImmediate(cam);
            var sandCam = GameObject.Find("Act2_SandCamera");
            if (sandCam != null) Object.DestroyImmediate(sandCam);
            var systems = GameObject.Find("Act2_Systems");
            if (systems != null) Object.DestroyImmediate(systems);
        }

        /// <summary>重新铺满四边城墙；城墙顶全部可走，W1/W2/W3/W4/W7 都在墙上。</summary>
        private static void BuildFullWall(Transform parent)
        {
            for (float z = -36f; z <= 60f; z += 8f)
            {
                if (!(z > 32f && z < 40f)) Wall(parent, new Vector3(52f, 0f, z), 90f);
                Wall(parent, new Vector3(-52f, 0f, z), 270f);
            }
            for (float x = -52f; x <= 52f; x += 8f)
            {
                if (x > -10f && x < 10f) continue; // 北门洞
                Wall(parent, new Vector3(x, 0f, -38f), 180f);
                Wall(parent, new Vector3(x, 0f, 58f), 0f);
            }
            // 四面墙顶走道 + 外侧垛墙
            WallWalk(parent, "A3_Walk_E", new Vector3(52f, 7.0f, 10f), new Vector3(4.2f, 0.25f, 108f));
            WallWalk(parent, "A3_Walk_W", new Vector3(-52f, 7.0f, 10f), new Vector3(4.2f, 0.25f, 108f));
            WallWalk(parent, "A3_Walk_N", new Vector3(0f, 7.0f, -38f), new Vector3(108f, 0.25f, 4.2f));
            WallWalk(parent, "A3_Walk_S", new Vector3(0f, 7.0f, 58f), new Vector3(108f, 0.25f, 4.2f));
            Parapet(parent, "A3_Para_E", new Vector3(54.0f, 7.55f, 10f), new Vector3(0.35f, 0.85f, 108f));
            Parapet(parent, "A3_Para_W", new Vector3(-54.0f, 7.55f, 10f), new Vector3(0.35f, 0.85f, 108f));
            Parapet(parent, "A3_Para_N", new Vector3(0f, 7.55f, -40.0f), new Vector3(108f, 0.85f, 0.35f));
            Parapet(parent, "A3_Para_S", new Vector3(0f, 7.55f, 60.0f), new Vector3(108f, 0.85f, 0.35f));
            // 内侧护栏，防止从墙顶走道往城里掉
            Parapet(parent, "A3_Para_E_In", new Vector3(50.0f, 7.55f, 10f), new Vector3(0.35f, 0.85f, 108f));
            Parapet(parent, "A3_Para_W_In", new Vector3(-50.0f, 7.55f, 10f), new Vector3(0.35f, 0.85f, 108f));
            Parapet(parent, "A3_Para_N_In", new Vector3(0f, 7.55f, -36.0f), new Vector3(108f, 0.85f, 0.35f));
            Parapet(parent, "A3_Para_S_In", new Vector3(0f, 7.55f, 56.0f), new Vector3(108f, 0.85f, 0.35f));
            LoadModel("Buildings/BLD_MING_GateTower/BLD_MING_GateTower.fbx", parent,
                new Vector3(52f, 0f, 36f), 90f);
        }

        private static void WallWalk(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            Box(parent, name, pos, size, Mat("A3_WalkStone", new Color(0.44f, 0.43f, 0.39f)), true);
        }

        private static void Parapet(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            Box(parent, name, pos, size, Mat("A3_Parapet", new Color(0.38f, 0.37f, 0.33f)), true);
        }

        private static void Wall(Transform parent, Vector3 pos, float yaw)
        {
            GameObject go = LoadModel("Buildings/BLD_Wall_Seg/BLD_Wall_Seg.fbx", parent, pos, yaw);
            if (go == null) return;
            go.name = "A3_CityWall";
            // 墙体只做视觉；墙顶走道/垛墙负责碰撞，避免玩家在墙顶被墙段胶囊卡住。
        }

        private static void AddBoundsCollider(GameObject go)
        {
            if (go.GetComponent<Collider>() != null) return;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.center = go.transform.InverseTransformPoint(b.center);
            bc.size = b.size;
        }

        private static Act3Enemy MakeBoss(string relative, string name, Vector3 pos, Transform parent,
            Act3Director director, Act3Player player)
        {
            GameObject go = LoadModel(relative, parent, pos, 180f);
            if (go == null) return null;
            go.name = name;
            GroundModel(go, 0.02f);
            Act3Enemy ai = go.AddComponent<Act3Enemy>();
            ai.director = director;
            ai.player = player;
            go.SetActive(false);
            return ai;
        }

        private static void MakePoint(Transform parent, string name, string id, string label, string prompt,
            Vector3 pos, Act3Player player, Act3Director director)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Act3Interactable p = go.AddComponent<Act3Interactable>();
            p.id = id; p.label = label; p.prompt = prompt;
            p.radius = 3.4f; p.holdDuration = 0.12f; p.repeatable = true;
            p.player = player; p.director = director;
        }

        private static void AddBoundary(Transform parent, Vector3 pos, Vector3 size)
        {
            GameObject go = Box(parent, "A3_Boundary", pos, size, Mat("A3_Invisible", new Color(0.1f, 0.1f, 0.1f)), true);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }

        private static void InvisibleGround(Vector3 pos, Vector3 size)
        {
            GameObject go = Box(null, "A3_Ground", pos, size, Mat("A3_InvisibleGround", new Color(0.1f, 0.1f, 0.1f)), true);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!collider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static Material Mat(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader);
            m.name = name;
            m.color = color;
            m.SetColor("_BaseColor", color);
            return m;
        }

        private static GameObject LoadModel(string relative, Transform parent, Vector3 pos, float yaw)
        {
            string path = "Assets/Art/" + relative;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[Act3] 找不到模型 " + path);
                return null;
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private static GameObject LoadPrefab(string relative, Transform parent, Vector3 localPos)
        {
            string path = "Assets/Art/" + relative;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static void SetupLocomotion(GameObject model)
        {
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null) return;
            RuntimeAnimatorController c = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Art/Animations/AC_Humanoid_Locomotion.controller");
            if (c != null) { animator.runtimeAnimatorController = c; animator.applyRootMotion = false; }
        }

        private static void SetupCombat(GameObject model)
        {
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null) return;
            RuntimeAnimatorController c = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Art/Animations/AC_Combat.controller");
            if (c != null) { animator.runtimeAnimatorController = c; animator.applyRootMotion = false; }
        }

        private static void GroundModel(GameObject model, float floorY)
        {
            Renderer[] rs = model.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            model.transform.position += Vector3.up * (floorY - b.min.y);
        }

        private static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
                if (list[i].path == path) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
