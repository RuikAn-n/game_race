#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act4;
using Rupu.Act5;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 生成第五幕场景 Assets/第五幕/Scenes/Act5_1945.unity（建模方案 §1：一个场景、四个根，只加载一次）：
    ///   A5_Shrine_Root  ：BLD_INT_AncestralHall + ENV_A4_HallSet（门）+ ENV_A5_ShrineSet（1945 新幡、新牌、旧砖）+ 修谱长案与小件 + 祠堂里的人
    ///   A5_Temple_Root  ：ENV_TempleFront + BLD_ROC_Temple + ENV_A5_RiverBank + 路祭三牲、香炉、侧案、河灯
    ///   A5_Street_Root  ：ENV_Street_Parade × 10 + 两侧民国店铺 / 盐铺 + 寻人墙、旧标语、路祭小案、空椅、龙灯、灯笼串
    ///   A5_Huanhai_Root ：东城门城台 + 环海楼 + 城墙 + ENV_A5_FlagPlatform + 残旗、旗杆、旗阵、引路牌、鞭炮
    ///   A5_Systems      ：ENV_A5_Town（地面 / 河道 / 院墙）、Act5Director、Act5Crowd、A5_Player（CH_WangYan_1945）、A5_Camera
    /// 位置全部来自 Data/act5_anchors.json（rupu_a5_env.py --anchors，团结世界坐标）。
    /// 菜单：入谱/第五幕/生成第五幕场景　命令行：-executeMethod Rupu.EditorTools.Act5SceneBuilder.CreateCLI
    /// </summary>
    public static class Act5SceneBuilder
    {
        public const string ScenePath = "Assets/第五幕/Scenes/Act5_1945.unity";
        const string Art = "Assets/Art";

        static readonly Dictionary<string, Transform> roots = new Dictionary<string, Transform>();
        static readonly Dictionary<string, GameObject> placed = new Dictionary<string, GameObject>();
        static Act5Director director;
        static Act5Player walker;
        static RuntimeAnimatorController ac;
        static readonly List<Light> nightLights = new List<Light>();

        [MenuItem("入谱/第五幕/生成第五幕场景（1945 修谱与巡游）", priority = 1)]
        public static void Create()
        {
            Act5Anchors.Reload();
            roots.Clear(); placed.Clear(); nightLights.Clear();
            System.IO.Directory.CreateDirectory("Assets/第五幕/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var r in new[] { "Shrine", "Temple", "Street", "Huanhai", "Systems" })
                roots[r] = new GameObject("A5_" + r + "_Root").transform;
            ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RupuCharacters.ControllerPath);
            var sun = SetupLighting();
            director = roots["Systems"].gameObject.AddComponent<Act5Director>();
            PlaceAll();
            Dress();
            BuildSystems(sun);
            BuildCast();
            BuildPoints();
            BuildFx();
            director.nightLights = nightLights.ToArray();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Act5] 已生成第五幕场景：" + ScenePath + "　场景件 " + placed.Count + " 个，互动点 "
                      + Object.FindObjectsOfType<Act5Interactable>(true).Length + " 个，人物 " + Object.FindObjectsOfType<Act1ClanActor>(true).Length + " 个");
        }

        public static void CreateCLI()
        {
            try { Create(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // ============================================================ 光照（开场清晨；导演按阶段改）
        static Light SetupLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.6f, 0.62f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.76f, 0.76f);
            RenderSettings.fogStartDistance = 25f; RenderSettings.fogEndDistance = 110f;
            RenderSettings.skybox = null;
            var go = new GameObject("A5_Sun");
            go.transform.SetParent(roots["Systems"], false);
            go.transform.rotation = Quaternion.Euler(22f, 120f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 0.8f; l.color = new Color(0.95f, 0.92f, 0.86f); l.shadows = LightShadows.Soft;
            return l;
        }

        // ============================================================ 场景件
        static readonly HashSet<string> KeepColliders = new HashSet<string>
        { "PROP_A5_ScaffoldSmall", "PROP_A5_SeekWall", "PROP_A5_IncenseBurner", "PROP_A5_FlagPoleSet", "PROP_A5_NewTileStack",
          "PROP_Tree_Camphor", "PROP_Tree_Small", "ENV_RepairTable", "PROP_A5_StreetAltar", "PROP_Offering", "PROP_DrumGong" };

        static void PlaceAll()
        {
            foreach (var p in Act5Anchors.Placements())
            {
                var parent = roots.TryGetValue(p.root, out var r) ? r : roots["Systems"];
                bool bld = p.asset.StartsWith("BLD_") || p.asset == "ENV_A5_Town" || p.asset.StartsWith("PROP_Tree");
                var go = RupuMapBuilder.PlaceForStory(p.asset, parent, p.pos, p.yaw, p.name, "ROC", bld);
                if (go == null) { Debug.LogError("[Act5] 放不下 " + p.name + "（" + p.asset + "）"); continue; }
                if (!bld)
                {
                    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    if (p.asset.StartsWith("PROP_") && !KeepColliders.Contains(p.asset))
                        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                }
                placed[p.name] = go;
            }
        }

        static GameObject P(string name) => placed.TryGetValue(name, out var g) ? g : null;

        /// <summary>摆完之后的小改动：藏长凳（王砚站着修谱）、门厅里第四幕的盆架、被踩倒的牙旗躺下、旗阵 8 面旗、标记点。</summary>
        static void Dress()
        {
            SetActive(P("A5_RepairTable"), "Bench", false);
            SetActive(P("A5_HallSet4"), "SET_BasinStand", false);
            SetActive(P("A5_HallSet4"), "INT_Basket", false);
            var tf = P("A5_TrampledFlag");
            if (tf != null) { tf.transform.rotation = Quaternion.Euler(0f, 20f, 84f); tf.transform.position += Vector3.up * 0.05f; }
            // 旗阵：8 面旗（A/B/C 轮换）插在旗台四周的座上，C4 时出现
            var plat = P("A5_FlagPlatform");
            for (int i = 1; i <= 8; i++)
            {
                var a = plat != null ? Find(plat.transform, "ANCHOR_Array_" + i.ToString("00")) : null;
                if (a == null) continue;
                string kind = "ABC"[(i - 1) % 3].ToString();
                Prop("PROP_ParadeFlag_" + kind, "A5_ArrayFlag_" + i.ToString("00"), roots["Huanhai"], a.position, plat.transform.eulerAngles.y + (i % 2 == 0 ? 180f : 0f));
            }
            // 标记点
            var sys = roots["Systems"];
            Act5Anchors.Cast("A5_Player", out var ps, out var py);
            Marker("A5_PlayerStart", sys, ps, py);
            Marker("A5_ReturnStart", roots["Shrine"], new Vector3(0f, 0f, 16.4f), 180f);
            var cam = Marker("A5_EndingCam", sys, new Vector3(0f, 4.6f, 9.6f), 0f);
            cam.rotation = Quaternion.LookRotation(new Vector3(0f, 1.6f, -3.4f) - cam.position);
            var cloth = P("A5_GenCloth");
            Marker("A5_DeskBook", roots["Shrine"], cloth != null ? W(cloth, "ANCHOR_Book") : Vector3.zero, 0f);
            Marker("A5_DeskCase", roots["Shrine"], new Vector3(-4.6f, 0.832f, 8.32f), 0f);
            Marker("A5_PressHome", roots["Shrine"], W(P("A5_PressBoard"), "Board"), 0f);
            Marker("A5_NeedleHome", roots["Shrine"], W(P("A5_ThreadNeedle"), "Needle"), 0f);
            Marker("A5_AltarSpot", roots["Shrine"], new Vector3(0.95f, 1.9f, -3.38f), 0f);
            Marker("A5_BingzhiAltar", roots["Shrine"], new Vector3(1.6f, 0.9f, -1.2f), 200f);
            Marker("A5_FlagOnTable", roots["Huanhai"], plat != null ? W(plat, "ANCHOR_Table") : Vector3.zero, plat != null ? plat.transform.eulerAngles.y : 0f);
            var eu = P("A5_Eulogy");
            if (eu != null) Marker("A5_EulogyHome", roots["Temple"], eu.transform.position + Vector3.up * 0.16f, eu.transform.eulerAngles.y).rotation = eu.transform.rotation * Quaternion.Euler(-70f, 0f, 0f);
            Marker("A5_LinApoTemple", roots["Temple"], new Vector3(-53.4f, 0f, 26.6f), 200f);
            Marker("A5_BingzhiTemple", roots["Temple"], new Vector3(-52.6f, 0f, 30.4f), -90f);
            // 修好的谱：放在毛毡上（和旧谱同位），谱匣在旁边
            var fb = P("A5_FinalBook");
            if (fb != null && cloth != null) fb.transform.position = W(cloth, "ANCHOR_Book") + Vector3.up * 0.002f;
        }

        // ============================================================ 系统：镜头、玩家、导演、队伍
        static void BuildSystems(Light sun)
        {
            var sys = roots["Systems"];
            var camObj = new GameObject("A5_Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(sys, false);
            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 55f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 220f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.74f, 0.76f, 0.76f);
            camObj.AddComponent<AudioListener>();

            var start = sys.Find("A5_PlayerStart");
            var playerObj = new GameObject("A5_Player");
            playerObj.transform.SetParent(sys, false);
            playerObj.transform.SetPositionAndRotation(start.position, start.rotation);
            var cc = playerObj.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.895f, 0f);
            cc.stepOffset = 0.4f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f; cc.minMoveDistance = 0f;
            var model = RupuCharacters.Instantiate("CH_WangYan_1945", playerObj.transform, start.position, start.eulerAngles.y, ac);
            if (model != null)
            {
                model.name = "CH_WangYan_1945";
                model.AddComponent<RupuAnimEventRelay>();
                var anim = model.GetComponent<Animator>();
                if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            var carry = new GameObject("A5_Carry").transform;
            carry.SetParent(playerObj.transform, false);
            carry.localPosition = new Vector3(0f, 1.0f, 0.34f);
            walker = playerObj.AddComponent<Act5Player>();
            walker.carry = carry; walker.director = director; walker.startYaw = start.eulerAngles.y;

            var crowdGo = new GameObject("A5_Crowd");
            crowdGo.transform.SetParent(sys, false);
            var crowd = crowdGo.AddComponent<Act5Crowd>();
            crowd.path = new[] { new Vector3(46f, 0f, 31f), new Vector3(20f, 0f, 31f), new Vector3(-12f, 0f, 30.6f), new Vector3(-45f, 0f, 31f) };
            crowd.speed = 1.45f;
            director.crowd = crowd;
            director.altarStop = 70f;     // 队首过了路祭桌 10 m：族长和王砚正好在桌前

            director.player = walker;
            director.shrineRoot = roots["Shrine"].gameObject; director.templeRoot = roots["Temple"].gameObject;
            director.streetRoot = roots["Street"].gameObject; director.huanhaiRoot = roots["Huanhai"].gameObject;
            director.sun = sun;
            director.playerStart = start;
            director.returnStart = roots["Shrine"].Find("A5_ReturnStart");
            director.endingCam = sys.Find("A5_EndingCam");
            director.vfxPrefabs = new[]
            {
                "PF_VFX_A5_IncenseSmoke", "PF_VFX_A5_Candle", "PF_VFX_A5_RiverLantern", "PF_VFX_A5_FlagWave", "PF_VFX_A5_DragonLight",
                "PF_VFX_A5_Confetti", "PF_VFX_A5_Firecracker", "PF_VFX_A5_InkDry", "PF_VFX_A4_IncenseSmoke", "PF_VFX_A4_PaperDust",
                "PF_VFX_A4_Ash", "PF_VFX_WaterSplash", "PF_VFX_StampPuff"
            }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/VFX/{n}.prefab")).Where(g => g != null).ToArray();
            var texPaths = AssetDatabase.FindAssets("T_A5_ t:Texture2D", new[] { Art })
                .Select(AssetDatabase.GUIDToAssetPath).Concat(new[] { $"{Art}/Props/PROP_ScatteredPages/T_A4_BanXin_D.png" });
            director.textures = texPaths.Select(p => AssetDatabase.LoadAssetAtPath<Texture2D>(p)).Where(t => t != null)
                                        .GroupBy(t => t.name).Select(g => g.First()).ToArray();
            director.blankFace = Mat("M_A5_BlankFace", new Color(0.93f, 0.88f, 0.76f));
        }

        // ============================================================ 人物（小人物 + 巡游队 + 群众）
        static readonly Dictionary<string, string> CastModels = new Dictionary<string, string>
        {
            { "A5_Bingzhi", "NPC_WangBingzhi_1945" }, { "A5_LinApo", "NPC_A5_LinApo" }, { "A5_ChenShifu", "NPC_A5_ChenShifu" },
            { "A5_Xianghuo", "NPC_A5_Xianghuo" }, { "A5_Xiaoman", "NPC_A5_Xiaoman" }, { "A5_ZhouShui", "NPC_A5_ZhouShui" },
            { "A5_OldBoatman", "NPC_A5_OldBoatman" }, { "A5_Akun", "NPC_A5_Akun" }, { "A5_Axiu", "NPC_A5_Axiu" },
            { "A5_Aliang", "NPC_A5_Aliang" }, { "A5_Aqin", "NPC_A5_Aqin" }, { "A5_Shitou", "NPC_A5_Shitou" },
        };

        static void BuildCast()
        {
            var player = walker.transform;
            foreach (var kv in CastModels)
            {
                if (!Act5Anchors.Cast(kv.Key, out var pos, out var yaw)) continue;
                var root = pos.x < -44f ? roots["Temple"] : (Mathf.Abs(pos.x) < 10.2f && pos.z < 18.8f) ? roots["Shrine"] : roots["Street"];
                Npc(kv.Value, kv.Key, root, pos, yaw, player);
            }
            Npc("NPC_ParadeCrowd_G", "A5_OldWoman", roots["Temple"], new Vector3(-61.4f, 0f, 33.4f), -90f, player, "A5C_WatchLoop");
            Npc("NPC_ParadeCrowd_H", "A5_Girl", roots["Street"], new Vector3(-2.2f, 0f, 25.4f), 160f, player, "A5C_WatchLoop");
            Npc("NPC_A5_OldBoatman", "A5_Veteran", roots["Huanhai"], new Vector3(59.2f, 0f, 24.2f), -60f, player, "A5C_WatchLoop");

            // 巡游队（E1 之前收着）：引路牌、四面旗、锣
            var proc = new GameObject("A5_Procession").transform;
            proc.SetParent(roots["Huanhai"], false);
            var pb = Npc("NPC_ParadeCrowd_A", "A5_PlacardBearer", proc, new Vector3(47.5f, 0f, 29.2f), -90f, player, "A5C_HoldFlagLoop");
            Hold(P("A5_Placard"), pb, new Vector3(0.22f, 0f, 0.25f));
            for (int i = 1; i <= 4; i++)
            {
                var fb = Npc("NPC_ParadeCrowd_A", "A5_FlagBearer_" + i.ToString("00"), proc, new Vector3(48.5f + i, 0f, 33.2f), -90f, player, "A5C_HoldFlagLoop");
                var flag = Prop("PROP_ParadeFlag_" + "ABCA"[i - 1], "A5_ProcFlag_" + i.ToString("00"), proc, Vector3.zero, 0f);
                Hold(flag, fb, new Vector3(0.22f, 0f, 0.25f));
            }
            Npc("NPC_ParadeCrowd_C", "A5_Gong", proc, new Vector3(49f, 0f, 28.4f), -90f, player, "A5C_WatchLoop");

            // 龙灯手 10 个：站在各节提杆旁
            var dragon = P("A5_Dragon");
            string[] parts = { "Pearl", "Head", "Seg_01", "Seg_02", "Seg_03", "Seg_04", "Seg_05", "Seg_06", "Seg_07", "Seg_08" };
            for (int i = 0; i < parts.Length; i++)
            {
                var t = dragon != null ? Find(dragon.transform, parts[i]) : null;
                if (t == null) continue;
                Npc("NPC_ParadeCrowd_B", "A5_Carrier_" + i.ToString("00"), roots["Street"], t.position + new Vector3(0f, 0f, -0.55f), 0f, player, "A5C_WatchLoop");
            }

            // 群众 20 人：返乡者、工匠、缝旗妇女、孩子、船民、盐工、老人（文化细化 §7.4），散在祠前 / 主街 / 庙前 / 校场
            string[] models = { "NPC_ParadeCrowd_D", "NPC_ParadeCrowd_E", "NPC_ParadeCrowd_F", "NPC_ParadeCrowd_G", "NPC_TownRefugee", "NPC_TownWoman",
                                "NPC_TownOldMan", "NPC_VendorVeg", "NPC_ParadeCrowd_H", "NPC_ClanGirl", "NPC_ParadeCrowd_A", "NPC_TownInjured",
                                "NPC_ParadeCrowd_E", "NPC_ParadeCrowd_D", "NPC_ClanBoy", "NPC_VendorGoods", "NPC_ParadeCrowd_C", "NPC_TownWoman",
                                "NPC_ParadeCrowd_G", "NPC_ParadeCrowd_F" };
            string[] amb = { "A5C_WatchLoop", "A5_QueueWater", "A5C_CheerLoop", "A5C_WipeTearsLoop", "A5C_WatchLoop", "A5C_WatchLoop", "A5_SitSilent",
                             "A5C_WatchLoop", "A5C_CheerLoop", "A5C_WatchLoop", "A5C_HoldFlagLoop", "A5C_WatchLoop", "A5C_KowtowLoop", "A5C_WatchLoop",
                             "A5C_CheerLoop", "A5C_WatchLoop", "A5C_WatchLoop", "A5C_WipeTearsLoop", "A5C_KowtowLoop", "A5C_CheerLoop" };
            var spots = new[]
            {
                new Vector3(-6.5f, 0f, 22.5f), new Vector3(2.2f, 0f, 25.8f), new Vector3(7.2f, 0f, 21.6f), new Vector3(-7.4f, 0f, 25.2f),
                new Vector3(-16f, 0f, 29.0f), new Vector3(-21.5f, 0f, 33.2f), new Vector3(-25.0f, 0f, 33.4f), new Vector3(10.5f, 0f, 33.3f),
                new Vector3(24f, 0f, 28.8f), new Vector3(14.5f, 0f, 28.9f), new Vector3(-36f, 0f, 33.0f), new Vector3(-42f, 0f, 28.8f),
                new Vector3(-55.2f, 0f, 34.6f), new Vector3(-50.2f, 0f, 36.4f), new Vector3(-49.5f, 0f, 24.5f), new Vector3(-58f, 0f, 19.4f),
                new Vector3(46.5f, 0f, 36.8f), new Vector3(45.8f, 0f, 25.2f), new Vector3(-57.8f, 0f, 36.2f), new Vector3(33f, 0f, 33.1f),
            };
            for (int i = 0; i < 20; i++)
            {
                var pos = spots[i];
                var root = pos.x < -44f ? roots["Temple"] : pos.x > 44f ? roots["Huanhai"] : roots["Street"];
                float yaw = pos.z > 31f ? 180f : 0f;
                if (pos.x < -44f) yaw = amb[i] == "A5C_KowtowLoop" ? -90f : 200f;
                Npc(models[i], "A5_Crowd_" + i.ToString("00"), root, pos, yaw + (i * 23 % 40) - 20f, player, amb[i]);
            }
        }

        static void Hold(GameObject prop, GameObject who, Vector3 local)
        {
            if (prop == null || who == null) return;
            prop.transform.SetParent(who.transform, false);
            prop.transform.localPosition = local; prop.transform.localRotation = Quaternion.identity;
        }

        // ============================================================ 50 个互动点
        static void BuildPoints()
        {
            var parents = new Dictionary<string, Transform>();
            foreach (var r in new[] { "Shrine", "Temple", "Street", "Huanhai" })
            {
                var t = new GameObject("A5_Points").transform;
                t.SetParent(roots[r], false);
                parents[r] = t;
            }
            foreach (var def in Act5Content.All)
            {
                if (!Act5Anchors.Point(def.id, out var pos, out var stand, out var yaw, out var anchor)) { Debug.LogError("[Act5] 锚点 JSON 缺互动点 " + def.id); continue; }
                string root = (Mathf.Abs(pos.x) < 10.2f && pos.z < 18.9f) ? "Shrine" : pos.x < -44f ? "Temple" : pos.x > 44f ? "Huanhai" : "Street";
                if (def.id == "G1") root = "Shrine";
                var go = new GameObject("A5_Point_" + def.id);
                go.transform.SetParent(parents[root], false);
                go.transform.position = pos;
                var it = go.AddComponent<Act5Interactable>();
                it.id = def.id; it.group = def.group; it.label = def.label; it.hint = def.hint; it.flag = def.flag;
                it.mode = def.mode; it.steps = def.steps; it.holdSeconds = def.hold; it.clip = def.clip; it.clipSeconds = def.clipSeconds;
                it.optional = def.optional; it.npc = def.npc ?? "";
                if (def.id == "D5" || def.id == "E2" || def.id == "D6") it.radius = 3.0f;
                if (stand.HasValue)
                {
                    var s = new GameObject("Stand");
                    s.transform.SetParent(go.transform, false);
                    s.transform.SetPositionAndRotation(stand.Value, Quaternion.Euler(0f, yaw, 0f));
                    it.stand = s.transform;
                }
            }
        }

        // ============================================================ 特效与夜灯
        static void BuildFx()
        {
            // 龙灯：龙珠、龙头、八节的暖光（D1/D2 点亮）
            var dragon = P("A5_Dragon");
            if (dragon != null)
            {
                var pairs = new List<(string part, string fx, string name)> { ("Pearl", "FX_Pearl_Light", "A5_DragonFx_Pearl"), ("Head", "FX_Head_Light", "A5_DragonFx_Head") };
                for (int i = 1; i <= 8; i++) pairs.Add(("Seg_" + i.ToString("00"), "FX_Seg_" + i.ToString("00") + "_Light", "A5_DragonFx_Seg_" + i.ToString("00")));
                foreach (var (part, fx, name) in pairs)
                {
                    var t = Find(dragon.transform, part); var f = Find(dragon.transform, fx);
                    if (t == null) continue;
                    var go = Vfx("PF_VFX_A5_DragonLight", t, f != null ? f.position : t.position + Vector3.up * 2.1f, Quaternion.identity);
                    if (go != null) go.name = name;
                }
            }
            // 灯笼串：每盏一个烛火（夜里亮）
            int n = 0;
            foreach (var kv in placed.Where(k => k.Key.StartsWith("A5_LanternString_")))
                foreach (Transform t in kv.Value.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("FX_Lantern_") && (n++ % 2 == 0))
                    {
                        var go = Vfx("PF_VFX_A5_Candle", kv.Value.transform, t.position, Quaternion.identity);
                        if (go != null) go.name = "A5_LanternFx_" + kv.Key.Substring(17) + "_" + t.name.Substring(11);
                    }
            // 常驻：香亭的香、供桌烛、祠堂香案的香
            var tfront = P("A5_TempleFront");
            if (tfront != null) Vfx("PF_VFX_A5_IncenseSmoke", roots["Temple"], W(tfront, "FX_Incense"), Quaternion.identity);
            var off = P("A5_Offering");
            if (off != null) { Vfx("PF_VFX_A5_Candle", off.transform, W(off, "FX_Candle_L"), Quaternion.identity); Vfx("PF_VFX_A5_Candle", off.transform, W(off, "FX_Candle_R"), Quaternion.identity); }
            Vfx("PF_VFX_A4_IncenseSmoke", roots["Shrine"], new Vector3(0f, 1.9f, -1.9f), Quaternion.identity);
            // 夜灯（入夜后打开）：主街每 9 m 一盏暖光、庙前、校场、祠堂正厅
            for (int i = 0; i < 10; i++) nightLights.Add(PointLight("A5_NightLight_" + i, roots["Street"], new Vector3(-40.5f + 9f * i, 3.9f, 31f), new Color(1f, 0.66f, 0.38f), 11f, 1.4f));
            nightLights.Add(PointLight("A5_NightLight_Temple", roots["Temple"], new Vector3(-56f, 4f, 31f), new Color(1f, 0.66f, 0.38f), 14f, 1.4f));
            nightLights.Add(PointLight("A5_NightLight_Muster", roots["Huanhai"], new Vector3(52f, 4f, 31f), new Color(1f, 0.66f, 0.38f), 14f, 1.2f));
            nightLights.Add(PointLight("A5_NightLight_Hall", roots["Shrine"], new Vector3(0f, 3.2f, -1.5f), new Color(1f, 0.7f, 0.45f), 10f, 1.2f));
            nightLights.Add(PointLight("A5_NightLight_Yard", roots["Shrine"], new Vector3(-3f, 2.6f, 8.6f), new Color(1f, 0.7f, 0.45f), 8f, 0.9f));
            foreach (var l in nightLights) l.enabled = false;
        }

        // ============================================================ 工具
        static GameObject Prop(string asset, string name, Transform parent, Vector3 worldPos, float yaw)
        {
            var go = RupuMapBuilder.PlaceForStory(asset, parent, Vector3.zero, 0f, name, "ROC", false);
            if (go == null) return null;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            placed[name] = go;
            return go;
        }

        static GameObject Npc(string asset, string name, Transform parent, Vector3 pos, float yaw, Transform player, string ambient = "")
        {
            var go = RupuCharacters.Instantiate(asset, parent, pos, yaw, ac);
            if (go == null) return null;
            go.name = name;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f); col.height = 1.7f; col.radius = 0.26f;
            var actor = go.AddComponent<Act1ClanActor>();
            actor.player = player; actor.facePlayer = false; actor.ambient = ambient ?? "";
            go.AddComponent<RupuAnimEventRelay>();
            var anim = go.GetComponent<Animator>();
            if (anim != null) anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            return go;
        }

        static Transform Marker(string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
        }

        static GameObject Vfx(string prefab, Transform parent, Vector3 pos, Quaternion rot)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/VFX/{prefab}.prefab");
            if (p == null) { Debug.LogWarning("[Act5] 缺特效 " + prefab); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            go.transform.position = pos;
            go.transform.rotation = rot * p.transform.localRotation;
            return go;
        }

        static Light PointLight(string name, Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        static Material Mat(string name, Color c)
        {
            string path = "Assets/第五幕/Scenes/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.color = c;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Vector3 W(GameObject root, string child)
        {
            var t = root != null ? Find(root.transform, child) : null;
            if (t == null) { Debug.LogWarning("[Act5] 找不到 " + (root != null ? root.name : "?") + "/" + child); return root != null ? root.transform.position : Vector3.zero; }
            return t.position;
        }

        public static Transform Find(Transform root, string path)
        {
            if (root == null) return null;
            Transform r = root;
            foreach (var part in path.Split('/')) { r = Act4Util.FindDeep(r, part); if (r == null) return null; }
            return r;
        }

        static void SetActive(GameObject root, string child, bool on)
        {
            var t = root != null ? Find(root.transform, child) : null;
            if (t != null) t.gameObject.SetActive(on);
        }

        static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Any(s => s.path == path)) return;
            int at = list.FindIndex(s => s.path.EndsWith("Act4_1941.unity"));
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
