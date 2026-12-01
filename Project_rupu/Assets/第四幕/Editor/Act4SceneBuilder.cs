#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Rupu.Act4;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 生成第四幕场景 Assets/第四幕/Scenes/Act4_1941.unity（建模方案 §1）：
    ///   A4_Intact_Root：BLD_INT_AncestralHall + ENV_A4_HallSet + 三藏点 + 道具（按 Data/act4_anchors.json）+ 互动点 + 搜查队
    ///   A4_Ruin_Root  ：ENV_Shrine_Ruin_1941（同原点）+ 12 张散页 + 照片纸袋 + 废墟件 + 雪 / 灰 + 互动点
    ///   A4_Systems    ：Act4Director、A4_Player（王砚冬装）、A4_Camera、族老（冬装，两个时段共用）
    /// 祠堂原点 = 世界原点，所以祠堂局部（hall_unity）= 世界坐标。
    /// 菜单：入谱/第四幕/生成第四幕场景　命令行：-executeMethod Rupu.EditorTools.Act4SceneBuilder.CreateCLI
    /// </summary>
    public static class Act4SceneBuilder
    {
        public const string ScenePath = "Assets/第四幕/Scenes/Act4_1941.unity";
        const string Art = "Assets/Art";

        static Transform intact, ruin, systems, points, ruinPoints, intactProps, ruinProps;
        static GameObject hall, hallSet, ruinEnv;
        static Act4Player walker;
        static Act4Director director;

        [MenuItem("入谱/第四幕/生成第四幕场景（1941 藏谱）", priority = 1)]
        public static void Create()
        {
            Act4Anchors.Reload();
            doorZ = float.NaN;
            System.IO.Directory.CreateDirectory("Assets/第四幕/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            intact = new GameObject("A4_Intact_Root").transform;
            ruin = new GameObject("A4_Ruin_Root").transform;
            systems = new GameObject("A4_Systems").transform;

            var sun = SetupLighting();
            BuildIntact();
            var intactFloor = SampleFloors();
            intact.gameObject.SetActive(false);      // 破祠贴地射线不要打到完整祠
            BuildRuin();
            FixRuinFloor(intactFloor);
            intact.gameObject.SetActive(true);
            BuildSystems(sun);
            BuildPoints();
            BuildRuinPoints();

            ruin.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Act4] 已生成第四幕场景：" + ScenePath + "　互动点 " + Object.FindObjectsOfType<Act4Interactable>(true).Length + " 个");
        }

        public static void CreateCLI()
        {
            try { Create(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // ============================================================ 光照
        static Light SetupLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.52f, 0.53f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.55f, 0.57f, 0.58f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 70f;
            RenderSettings.skybox = null;
            var go = new GameObject("A4_Sun");
            go.transform.SetParent(systems, false);
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 0.55f; l.color = new Color(0.78f, 0.8f, 0.82f);
            l.shadows = LightShadows.Soft;
            return l;
        }

        // ============================================================ 4/28 完整祠
        static void BuildIntact()
        {
            hall = RupuMapBuilder.PlaceForStory("BLD_INT_AncestralHall", intact, Vector3.zero, 0f, "BLD_INT_AncestralHall", "ROC", true);
            // 后天井的井由 ENV_Hide_Well 替换（同位置，辘轳 / 吊桶 / 暗钩齐全）
            SetActive(hall, "INT_Well", false);
            hallSet = Env("ENV_A4_HallSet", intact);
            SetActive(hallSet, "SET_BasinStand", false);     // 用 PROP_A4_WashBasin 自带的盆架

            var wall = Env("ENV_Hide_Wall", intact);
            var well = Env("ENV_Hide_Well", intact);
            var plaque = Env("ENV_Hide_Plaque", intact);
            // ENV_Hide_Well 只有 COL_Footholds，井栏本身补一个碰撞（不能走进井口）
            if (well != null)
            {
                var col = new GameObject("COL_WellRim");
                col.transform.SetParent(well.transform, false);
                var cap = col.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.6f, 0f); cap.radius = 0.95f; cap.height = 1.2f;
            }

            intactProps = new GameObject("A4_Props").transform;
            intactProps.SetParent(intact, false);

            // A1 净手盆：放在地上（自带四足盆架）
            Prop("PROP_A4_WashBasin", "A4_WashBasin", intactProps, W(hallSet, "ANCHOR_A4_WashBasin", 0f), 0f);
            // A4 旧谱：供桌上
            var bookPos = W(hallSet, "ANCHOR_A4_Altar");
            Prop("PROP_A4_Genealogy_1941", "A4_Book", intactProps, bookPos, 90f);
            // A2 三炷香
            var sticks = new GameObject("A4_IncenseSticks").transform;
            sticks.SetParent(intactProps, false);
            sticks.position = W(hallSet, "ANCHOR_A4_Incense");
            var stickMat = Mat("M_A4_IncenseStick", new Color(0.42f, 0.2f, 0.14f));
            for (int i = 1; i <= 3; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.name = "A4_Stick_" + i;
                c.transform.SetParent(sticks, false);
                c.transform.localPosition = new Vector3((i - 2) * 0.05f, 0.13f, 0f);
                c.transform.localScale = new Vector3(0.006f, 0.13f, 0.006f);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 2) * 4f);
                c.GetComponent<Renderer>().sharedMaterial = stickMat;
            }
            // 偏厅书案：补纸套件、压书板、针线、文房、印、验页浮签、油灯
            Vector3 desk = W(hallSet, "ANCHOR_A4_Desk");
            Prop("PROP_A4_PaperPatch", "A4_PaperPatch", intactProps, desk + new Vector3(-0.35f, 0f, -0.45f), 90f);
            var board = Prop("PROP_A4_PressBoard", "A4_PressBoard", intactProps, desk + new Vector3(-0.05f, 0f, -0.45f), 90f);
            Marker("A4_PressRest", intactProps, board != null ? board.transform.position : desk, 0f);
            var needle = Prop("PROP_A4_ThreadNeedle", "A4_ThreadNeedle", intactProps, W(hallSet, "ANCHOR_A4_Stitch") + new Vector3(0.05f, 0f, -0.02f), 90f);
            if (needle != null) { var th = Find(needle.transform, "Thread"); if (th != null) th.name = "Thread_Spool"; }
            Prop("PROP_BrushInk", "A4_BrushInk", intactProps, desk + new Vector3(0.2f, 0f, 0.58f), 90f);
            var seal = Prop("PROP_Seal", "A4_Seal", intactProps, W(hallSet, "ANCHOR_A4_Seal") + new Vector3(-0.05f, 0f, -0.1f), -90f);
            if (seal != null) Marker("A4_SealHome", intactProps, Find(seal.transform, "Seal").position, 0f);
            Prop("PROP_A4_PageMarker", "A4_PageMarker", intactProps, desk + new Vector3(-0.32f, 0f, 0.3f), 90f);
            Lamp("A4_Lamp_Desk", intactProps, W(hallSet, "ANCHOR_A4_Lamp"));
            Lamp("A4_Lamp_Hall", intactProps, W(hallSet, "ANCHOR_A4_Incense_Box") + new Vector3(1.15f, 0f, 0f));

            // C1/C2 后堂修谱长案：樟木谱匣 + 摊开的油布（同一原点），合成「谱包」
            var bundle = new GameObject("A4_Bundle").transform;
            bundle.SetParent(intactProps, false);
            bundle.position = W(hallSet, "ANCHOR_A4_Case");
            var cloth = Prop("PROP_A4_OilCloth", "A4_OilCloth", bundle, bundle.position, 0f);
            var chest = Prop("PROP_A4_CamphorChest", "A4_Chest", bundle, bundle.position + Vector3.up * 0.006f, 0f);
            Prop("PROP_A4_AshCloth", "A4_AshCloth", intactProps, W(hallSet, "ANCHOR_A4_Case") + new Vector3(1.1f, 0f, 0.15f), 20f);

            // 藏点：组件 + 砖堆 + 暗记
            if (wall != null)
            {
                var hw = wall.AddComponent<Act4HideWall>();
                hw.route = "wall"; hw.pagesLost = Act4Content.RouteLoss["wall"];
                Vector3 stand = W(wall, "INT_Brick_03"); stand.x -= 0.52f; stand.y = W(wall, "ANCHOR_Use").y;
                Marker("A4_Stand_Wall", wall.transform, stand, 90f);
                hw.brickPile = Prop("PROP_A4_BrickPile", "A4_BrickPile", wall.transform, stand + new Vector3(-0.15f, 0f, 0.55f), 0f);
                hw.marker = Prop("PROP_A4_HideMarker", "A4_HideMarker_Wall", wall.transform, new Vector3(9.1f, W(wall, "ANCHOR_Use").y, -14.2f), -90f);
            }
            if (well != null)
            {
                var hw = well.AddComponent<Act4HideWell>();
                hw.route = "well"; hw.pagesLost = Act4Content.RouteLoss["well"];
                hw.marker = Prop("PROP_A4_HideMarker", "A4_HideMarker_Well", well.transform, W(well, "Rim_Stone") + new Vector3(0.35f, -0.22f, 0.07f), 0f);
            }
            if (plaque != null)
            {
                var hp = plaque.AddComponent<Act4HidePlaque>();
                hp.route = "plaque"; hp.pagesLost = Act4Content.RouteLoss["plaque"];
                hp.marker = Prop("PROP_A4_HideMarker", "A4_HideMarker_Plaque", plaque.transform, new Vector3(-2.9f, 0.9f, -5.45f), 0f);
            }

            // 搜祠后封门的封条（门关上时门扇外皮）
            var seal2 = Prop("PROP_A4_SearchSeal", "A4_SearchSeal", intactProps, new Vector3(0f, 1.45f, DoorOuterZ() + 0.004f), 0f);
            if (seal2 != null) seal2.transform.rotation = Quaternion.Euler(0f, 0f, 12f);

            // 雨：正厅檐口雨帘 + 天井溅点
            foreach (float x in new[] { -4.5f, -1.5f, 1.5f, 4.5f })
                Vfx("PF_VFX_A4_RainWindow", intactProps, new Vector3(x, 0.02f, 4.2f), Quaternion.identity);
            Vfx("PF_VFX_A3_RainSplash", intactProps, new Vector3(0f, 0.03f, 7.2f), Quaternion.identity);

            // 搜查队（G 段才出现）
            var cast = new GameObject("A4_Cast").transform;
            cast.SetParent(intact, false);
            var ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RupuCharacters.ControllerPath);
            var door = W(hallSet, "ANCHOR_A4_SearchDoor");
            var officer = Npc("NPC_JpOfficer", "A4_Officer", cast, door + Vector3.forward, 180f, ac, false);
            var sa = Npc("NPC_A4_JpSearcher_A", "A4_SearcherA", cast, door + new Vector3(0.7f, 0, 0.2f), 180f, ac, false);
            var sb = Npc("NPC_A4_JpSearcher_B", "A4_SearcherB", cast, door + new Vector3(-0.7f, 0, 0.2f), 180f, ac, false);
            var kitA = Kit(); Hand(sa, "SOCKET_Hand_R", Find(kitA.transform, "Flashlight"), new Vector3(0f, 0f, -0.07f), Quaternion.identity); Object.DestroyImmediate(kitA);
            var kitB = Kit();
            Hand(sb, "SOCKET_Hand_R", Find(kitB.transform, "Crowbar"), Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Hand(sb, "SOCKET_Hand_L", Find(kitB.transform, "Ledger"), Vector3.zero, Quaternion.identity);
            Object.DestroyImmediate(kitB);
            director = systems.gameObject.AddComponent<Act4Director>();
            director.officer = officer; director.searcherA = sa; director.searcherB = sb;
            director.hides = new Act4HidePoint[] { wall?.GetComponent<Act4HidePoint>(), well?.GetComponent<Act4HidePoint>(), plaque?.GetComponent<Act4HidePoint>() };

            // 灯
            var lights = new List<Light>();
            lights.Add(PointLight("A4_Light_Hall", intact, new Vector3(0f, 4.2f, -1.2f), new Color(1f, 0.9f, 0.78f), 14f, 2.0f));
            lights.Add(PointLight("A4_Light_RearYard", intact, new Vector3(0f, 3.0f, -8.4f), new Color(0.85f, 0.84f, 0.8f), 8f, 1.2f));
            lights.Add(PointLight("A4_Light_RearHallE", intact, new Vector3(6f, 3.0f, -14f), new Color(1f, 0.8f, 0.58f), 9f, 1.4f));
            lights.Add(PointLight("A4_Light_RearHallW", intact, new Vector3(-6f, 3.0f, -14f), new Color(1f, 0.8f, 0.58f), 9f, 1.4f));
            lights.Add(PointLight("A4_Light_Desk", intact, desk + new Vector3(-0.6f, 1.3f, 0f), new Color(1f, 0.72f, 0.42f), 6f, 1.4f));
            lights.Add(PointLight("A4_Light_Rear", intact, new Vector3(0f, 3.4f, -13.4f), new Color(1f, 0.8f, 0.58f), 11f, 1.8f));
            lights.Add(PointLight("A4_Light_Gate", intact, new Vector3(0f, 3.2f, 15.5f), new Color(0.9f, 0.82f, 0.7f), 9f, 0.9f));
            lights.Add(PointLight("A4_Light_WestHall", intact, new Vector3(-8.6f, 2.6f, -5f), new Color(1f, 0.74f, 0.46f), 7f, 0.9f));
            director.hallLights = lights.ToArray();
            director.ruinLights = new Light[0];
        }

        // ============================================================ 4/29 破祠
        static void BuildRuin()
        {
            ruinEnv = RupuMapBuilder.PlaceForStory("ENV_Shrine_Ruin_1941", ruin, Vector3.zero, 0f, "ENV_Shrine_Ruin_1941", "ROC", true);
            ruinProps = new GameObject("A4_RuinProps").transform;
            ruinProps.SetParent(ruin, false);
            Physics.SyncTransforms();

            // 12 张散页：从页组里拆出来，逐张放到 ANCHOR_search_page_NN（落在瓦砾 / 地面上）
            var set = Prop("PROP_ScatteredPages", "A4_PageSet", ruinProps, Vector3.zero, 0f);
            var pages = new GameObject("A4_Pages").transform;
            pages.SetParent(ruinProps, false);
            if (set != null)
            {
                for (int i = 1; i <= 12; i++)
                {
                    var pg = Find(set.transform, "Page_" + i.ToString("00"));
                    if (pg == null) continue;
                    pg.SetParent(pages, true);
                    Vector3 a = W(ruinEnv, "ANCHOR_search_page_" + i.ToString("00"));
                    pg.position = Ground(a, 0.012f);
                }
                Object.DestroyImmediate(set);
            }
            // H1 废墟件：断梁压在第 5 张散页上（月台）
            Prop("PROP_SearchDebris", "A4_Debris", ruinProps, new Vector3(-1.0f, 0.9f, 3.4f), 180f);
            // H4 照片纸袋：谱柜下
            Prop("PROP_A4_PhotoEnvelope", "A4_PhotoEnvelope", ruinProps, Ground(W(ruinEnv, "ANCHOR_search_photo"), 0.004f), 15f);
            // H6 收匣：空樟木匣（与信同处）
            var cas = Prop("PROP_A4_CamphorChest", "A4_RuinCase", ruinProps, Ground(W(ruinEnv, "ANCHOR_search_case") + new Vector3(0.6f, 0f, 0.35f), 0.002f), 160f);
            var rs = Prop("PROP_A4_SearchSeal", "A4_RuinSeal", ruinProps, new Vector3(0f, 1.45f, DoorOuterZ() + 0.004f), 0f);
            if (rs != null) rs.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
            // 雪片 / 灰
            Prop("PROP_A4_SnowPatch", "A4_SnowPatch_1", ruinProps, Ground(new Vector3(2.6f, 0.9f, 1.6f), 0f), 30f);
            Prop("PROP_A4_SnowPatch", "A4_SnowPatch_2", ruinProps, Ground(new Vector3(-3.5f, 0f, 7.5f), 0f), -40f);
            Prop("PROP_A4_SnowPatch", "A4_SnowPatch_3", ruinProps, Ground(new Vector3(3.5f, 0f, 11.5f), 0f), 75f);
            // 特效：落雪、冷灰、浮尘
            foreach (var fx in new[] { "FX_SnowFall", "FX_SnowFall_2" })
                Vfx("PF_VFX_A4_SnowFall", ruinProps, W(ruinEnv, fx), Quaternion.identity);
            foreach (var fx in new[] { "FX_Ash_01", "FX_Ash_02", "FX_Ash_03" })
                Vfx("PF_VFX_A4_Ash", ruinProps, W(ruinEnv, fx), Quaternion.identity);
            Vfx("PF_VFX_Dust", ruinProps, W(ruinEnv, "FX_Dust_Hall"), Quaternion.identity);
        }

        // ============================================================ 系统、玩家、族老
        static void BuildSystems(Light sun)
        {
            var camObj = new GameObject("A4_Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(systems, false);
            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 55f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 140f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.57f, 0.58f);
            camObj.AddComponent<AudioListener>();

            var ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RupuCharacters.ControllerPath);
            Vector3 start = W(hall, "ANCHOR_pray");
            var playerObj = new GameObject("A4_Player");
            playerObj.transform.SetParent(systems, false);
            playerObj.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 180f, 0f));
            var cc = playerObj.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.875f + 0.02f, 0f);
            cc.stepOffset = 0.4f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f; cc.minMoveDistance = 0f;
            var model = RupuCharacters.Instantiate("CH_WangYan_1941_Winter", playerObj.transform, start, 180f, ac);
            if (model != null)
            {
                model.name = "CH_WangYan_1941_Winter";
                model.AddComponent<RupuAnimEventRelay>();
                var anim = model.GetComponent<Animator>();
                if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            var carry = new GameObject("A4_Carry").transform;
            carry.SetParent(playerObj.transform, false);
            carry.localPosition = new Vector3(0f, 1.02f, 0.34f);
            walker = playerObj.AddComponent<Act4Player>();
            walker.carry = carry;
            walker.director = director;
            walker.startYaw = 180f;

            var elder = Npc("NPC_ClanElder_Winter", "A4_Elder", systems, start + new Vector3(-2.2f, 0f, -1.1f), 90f, ac, true);
            if (elder != null) elder.GetComponent<Act1ClanActor>().player = playerObj.transform;
            Lamp("A4_Lamp_Elder", null, Vector3.zero, elder != null ? Find(elder.transform, "SOCKET_Hand_R") : null);

            Marker("A4_PlayerStart", systems, start, 180f);
            Marker("A4_RuinStart", systems, new Vector3(0f, 0f, 14.6f), 180f);
            Marker("A4_ElderRear", systems, W(hallSet, "ANCHOR_A4_HideChoice") + new Vector3(1.3f, 0f, -0.4f), -90f);
            Marker("A4_ElderHall", systems, start + new Vector3(-1.6f, 0f, -0.6f), 90f);
            Marker("A4_ElderRuin", systems, new Vector3(-2.6f, 0.9f, 1.6f), 160f);

            director.player = walker;
            director.elder = elder;
            director.intactRoot = intact.gameObject;
            director.ruinRoot = ruin.gameObject;
            director.sun = sun;
            director.playerStart = systems.Find("A4_PlayerStart");
            director.ruinStart = systems.Find("A4_RuinStart");
            director.vfxPrefabs = new[]
            {
                "PF_VFX_A4_IncenseSmoke", "PF_VFX_A4_InkBleed", "PF_VFX_A4_PaperDust", "PF_VFX_A4_LampFlicker", "PF_VFX_A4_SnowFall",
                "PF_VFX_A4_Ash", "PF_VFX_A4_RainWindow", "PF_VFX_A4_Flashlight", "PF_VFX_WaterSplash", "PF_VFX_StampPuff"
            }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/VFX/{n}.prefab")).Where(g => g != null).ToArray();
            var texNames = new[]
            {
                "Props/PROP_A4_Genealogy_1941/T_A4_Preface_D", "Props/PROP_A4_Genealogy_1941/T_A4_FatherPage_D", "Props/PROP_A4_Genealogy_1941/T_A4_TitleSlip_D",
                "Props/PROP_A4_Genealogy_1941/T_A4_SealMark_D", "Props/PROP_A4_Genealogy_1941/T_A4_Cover_D", "Props/PROP_A4_Genealogy_1941/T_A4_Lineage_D",
                "Props/PROP_ScatteredPages/T_A4_BanXin_D", "Props/PROP_A4_PhotoEnvelope/T_A4_Letter_D", "Props/PROP_A4_PhotoEnvelope/T_A4_PhotoBack_D",
                "Props/PROP_A4_PhotoEnvelope/T_A4_PhotoFront_D",
            };
            director.pageTextures = texNames.Select(n => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/{n}.png")).Where(t => t != null).ToArray();
            if (director.pageTextures.Length != texNames.Length) Debug.LogWarning("[Act4] 页面贴图缺 " + (texNames.Length - director.pageTextures.Length) + " 张");
        }

        // ============================================================ 40 个互动点
        static void BuildPoints()
        {
            points = new GameObject("A4_Points").transform;
            points.SetParent(intact, false);
            var wall = intact.Find("ENV_Hide_Wall"); var well = intact.Find("ENV_Hide_Well"); var plaque = intact.Find("ENV_Hide_Plaque");
            Transform HS(string n) => Find(hallSet.transform, n);
            Transform St(string name, Vector3 pos) => Marker("A4_Stand_" + name, points, pos, 0f);

            Point("A1", Find(intactProps, "A4_WashBasin/Basin").position, Find(intactProps, "A4_WashBasin/ANCHOR_Use"), null);
            Point("A2", HS("ANCHOR_A4_Incense").position, HS("ANCHOR_A4_Incense_Stand"), null);
            Point("A3", W(hall, "ANCHOR_pray") + new Vector3(0f, 0.3f, -0.6f), Find(hall.transform, "ANCHOR_pray"), Find(hall.transform, "ANCHOR_tablet_pei"));
            Point("A4", HS("ANCHOR_A4_Altar").position, HS("ANCHOR_A4_Altar_Stand"), null);
            var deskStand = HS("ANCHOR_A4_Desk_Stand");
            Point("A5", HS("ANCHOR_A4_Desk").position, deskStand, null);
            Point("A6", HS("ANCHOR_A4_Desk").position + new Vector3(0f, 0f, 0.12f), deskStand, HS("ANCHOR_A4_Desk"));
            Point("B1", HS("ANCHOR_A4_Desk").position, deskStand, null);
            Point("B2", HS("ANCHOR_A4_Desk").position + new Vector3(0f, 0f, -0.12f), deskStand, HS("ANCHOR_A4_Desk"));
            var pressStand = St("Press", deskStand.position + new Vector3(0f, 0f, -0.35f));
            Point("B3", HS("ANCHOR_A4_Press").position, pressStand, HS("ANCHOR_A4_Desk"));
            Point("B4", HS("ANCHOR_A4_Press").position, pressStand, HS("ANCHOR_A4_Desk"));
            var stitchStand = St("Stitch", deskStand.position + new Vector3(0f, 0f, 0.3f));
            Point("B5", HS("ANCHOR_A4_Stitch").position, stitchStand, HS("ANCHOR_A4_Desk"));
            var sealStand = St("Seal", deskStand.position + new Vector3(0f, 0f, 0.45f));
            Point("B6", HS("ANCHOR_A4_Seal").position, sealStand, HS("ANCHOR_A4_Desk"));
            Point("B7", HS("ANCHOR_A4_Seal").position, sealStand, HS("ANCHOR_A4_Desk"));
            Point("C1", HS("ANCHOR_A4_Case").position, HS("ANCHOR_A4_Case_Stand"), null);
            Point("C2", HS("ANCHOR_A4_Case").position, HS("ANCHOR_A4_Case_Stand"), null);
            Point("C3", HS("ANCHOR_A4_HideChoice").position + Vector3.up * 0.4f, null, null);

            if (wall != null)
            {
                var stand = Find(wall, "A4_Stand_Wall");
                Point("D1", Find(wall, "INT_Table").position + Vector3.up * 0.5f, Find(wall, "ANCHOR_Table_Push"), Find(wall, "ANCHOR_Table_Pushed"));
                Point("D2", Find(wall, "INT_Brick_03").position, stand, Find(wall, "INT_Brick_03"));
                Point("D3", Find(wall, "ANCHOR_Hide").position, stand, Find(wall, "ANCHOR_Hide"));
                Point("D4", Find(wall, "INT_Brick_03").position, stand, Find(wall, "INT_Brick_03"));
            }
            if (well != null)
            {
                // 井台前只有 0.3 m（正厅后廊地台 0.9 m 直接落到天井），站到井东侧
                var front = St("Well", Find(well, "Windlass").position + new Vector3(1.3f, -1.05f, 0f));
                var crankLook = Marker("A4_Look_Crank", points, Find(well, "ANCHOR_Crank_Stand").position + new Vector3(0f, 1f, -0.6f), 0f);
                Point("E1", Find(well, "INT_Rope").position, Find(well, "ANCHOR_Rope_Use"), null);
                Point("E2", Find(well, "Bucket").position, front, Find(well, "Bucket"));
                Point("E3", Find(well, "Windlass").position + new Vector3(-1.0f, 0f, 0f), Find(well, "ANCHOR_Crank_Stand"), crankLook);
                Point("E4", Find(well, "ANCHOR_Climb_Down_Top").position, null, null);
                Point("E5", Find(well, "ANCHOR_Lid_Closed").position, front, Find(well, "ANCHOR_Lid_Closed"));
            }
            if (plaque != null)
            {
                var stored = Find(plaque, "ANCHOR_Ladder_Stored");
                Point("F1", stored.position + Vector3.up * 0.8f, St("Ladder", stored.position + new Vector3(-0.8f, 0f, 0f)), stored);
                Point("F2", Find(plaque, "ANCHOR_Ladder_Bottom").position + Vector3.up * 0.5f, null, null);
                var f3 = Point("F3", Find(plaque, "ANCHOR_Hide").position, null, null);
                f3.verticalReach = 2.2f; f3.radius = 2.0f;
                var f4 = Point("F4", Find(plaque, "INT_Plaque_Lift").position, null, null);
                f4.verticalReach = 2.2f; f4.radius = 2.0f;
            }
            Point("G1", Find(intactProps, "A4_Lamp_Hall").position, HS("ANCHOR_A4_Incense_Stand"), Find(intactProps, "A4_Lamp_Hall"));   // ANCHOR_A4_LightsOut 夹在香案与供桌之间，站不下
            var doorPos = new Vector3(0f, 1.5f, HS("INT_Door_L").position.z - 0.2f);
            Point("G2", doorPos, HS("ANCHOR_A4_Answer"), null);
            Point("G3", doorPos, HS("ANCHOR_A4_Answer"), null);
            Point("G4", HS("INT_Basket").position + Vector3.up * 0.3f, HS("ANCHOR_A4_Basket_Stand"), HS("INT_Basket"));
            Point("G5", wall != null ? Find(wall, "ANCHOR_Use").position + Vector3.up * 0.3f : Vector3.zero, null, null);
            // 分支事件：搜祠失败 → 提前转移（不计入 40 点）
            var t1 = Point("T1", wall != null ? Find(wall, "ANCHOR_Use").position + Vector3.up * 0.3f : Vector3.zero, null, null, new Act4Content.Def
            {
                id = "T1", group = "T", label = "提前转移 · 藏点", hint = "来不及了：把谱从藏点挪到柴堆后。", flag = "a4_transfer",
                mode = Act4InputMode.Hold, hold = 2.0f, clip = "A4_SearchRubbleLoop", clipSeconds = 2f
            });
        }

        static void BuildRuinPoints()
        {
            ruinPoints = new GameObject("A4_RuinPoints").transform;
            ruinPoints.SetParent(ruin, false);
            var debris = Find(ruinProps, "A4_Debris");
            Point("H1", Find(debris, "Beam_Broken").position + Vector3.up * 0.2f, null, null, null, ruinPoints);
            var pages = Find(ruinProps, "A4_Pages");
            for (int i = 1; i <= 12; i++)
            {
                var pg = Find(pages, "Page_" + i.ToString("00"));
                if (pg == null) continue;
                var it = Point("H2_" + i.ToString("00"), pg.position + Vector3.up * 0.1f, null, pg, Act4Content.Get("H2"), ruinPoints);
                it.radius = 1.3f;
                var ring = Find(ruinEnv.transform, "NOCOL_HL_Page_" + i.ToString("00"));
                it.ring = ring != null ? ring.gameObject : null;
            }
            Point("H3", W(ruinEnv, "ANCHOR_A4_RuinDesk"), Find(ruinEnv.transform, "ANCHOR_A4_RuinDesk_Stand"), null, null, ruinPoints);
            var h4 = Point("H4", Find(ruinProps, "A4_PhotoEnvelope").position + Vector3.up * 0.1f, null, null, null, ruinPoints);
            h4.ring = Find(ruinEnv.transform, "NOCOL_HL_Photo")?.gameObject;
            var h5 = Point("H5", W(ruinEnv, "INT_Letter") + Vector3.up * 0.1f, null, null, null, ruinPoints);
            h5.ring = Find(ruinEnv.transform, "NOCOL_HL_Letter")?.gameObject;
            Point("H6", Find(ruinProps, "A4_RuinCase").position + Vector3.up * 0.2f, null, null, null, ruinPoints);
        }

        static Act4Interactable Point(string id, Vector3 pos, Transform stand, Transform look, Act4Content.Def def = null, Transform parent = null)
        {
            def = def ?? Act4Content.Get(id);
            var go = new GameObject("A4_Point_" + id);
            go.transform.SetParent(parent != null ? parent : points, false);
            go.transform.position = pos;
            var it = go.AddComponent<Act4Interactable>();
            it.id = id;
            it.group = def.group; it.label = def.label; it.hint = def.hint; it.flag = def.flag;
            it.mode = def.mode; it.steps = def.steps; it.holdSeconds = def.hold;
            it.clip = def.clip; it.clipSeconds = def.clipSeconds; it.optional = def.optional; it.route = def.route ?? "";
            it.stand = stand; it.look = look;
            return it;
        }

        // ============================================================ 工具
        static GameObject Env(string asset, Transform parent)
        {
            if (!Act4Anchors.Placement(asset, out var p, out var yaw)) { Debug.LogError("[Act4] placements 缺 " + asset); return null; }
            var go = RupuMapBuilder.PlaceForStory(asset, parent, p, yaw, asset, "ROC", false);
            if (go != null) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return go;
        }

        /// <summary>道具：按年代材质库换色，展开预制体（子物体要单独移动），去掉碰撞（桌上小件不挡人）。</summary>
        static GameObject Prop(string asset, string name, Transform parent, Vector3 worldPos, float yaw)
        {
            var go = RupuMapBuilder.PlaceForStory(asset, parent, Vector3.zero, 0f, name, "ROC", false);
            if (go == null) return null;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go;
        }

        static GameObject Lamp(string name, Transform parent, Vector3 pos, Transform socket = null)
        {
            var go = Prop("PROP_A4_Lamp", name, parent != null ? parent : socket, pos, 0f);
            if (go == null) return null;
            if (socket != null)
            {
                go.transform.SetParent(socket, false);
                go.transform.localPosition = new Vector3(0f, -0.28f, 0f);
                go.transform.localRotation = Quaternion.identity;
            }
            var fx = Find(go.transform, "FX_Lamp");
            if (fx != null) Vfx("PF_VFX_A4_LampFlicker", fx, fx.position, Quaternion.identity);
            return go;
        }

        static GameObject Kit()
        {
            var kit = RupuMapBuilder.PlaceForStory("PROP_JapaneseSearchKit", null, Vector3.zero, 0f, "Kit", "ROC", false);
            PrefabUtility.UnpackPrefabInstance(kit, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in kit.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return kit;
        }

        static void Hand(GameObject who, string socket, Transform prop, Vector3 local, Quaternion rot)
        {
            if (who == null || prop == null) return;
            var s = Find(who.transform, socket);
            if (s == null) { Debug.LogWarning("[Act4] " + who.name + " 没有 " + socket); return; }
            prop.SetParent(s, false);
            prop.localPosition = local; prop.localRotation = rot;
        }

        static GameObject Npc(string asset, string name, Transform parent, Vector3 pos, float yaw, RuntimeAnimatorController ac, bool facePlayer)
        {
            var go = RupuCharacters.Instantiate(asset, parent, pos, yaw, ac);
            if (go == null) return null;
            go.name = name;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f); col.height = 1.7f; col.radius = 0.26f;
            var actor = go.AddComponent<Act1ClanActor>();
            actor.facePlayer = facePlayer;
            actor.faceRadius = 3.5f;
            go.AddComponent<RupuAnimEventRelay>();
            return go;
        }

        static Transform Marker(string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
        }

        static GameObject Vfx(string prefab, Transform parent, Vector3 pos, Quaternion rot, bool warn = true)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/VFX/{prefab}.prefab");
            if (p == null) { if (warn) Debug.LogWarning("[Act4] 缺特效 " + prefab); return null; }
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
            string path = "Assets/第四幕/Scenes/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c); m.color = c;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------ 破祠地面碰撞补丁
        const float FX0 = -9.875f, FZ0 = -17.875f, FCell = 0.25f;
        const int FNX = 80, FNZ = 144;

        static float[] SampleFloors()
        {
            Physics.SyncTransforms();
            var f = new float[FNX * FNZ];
            for (int i = 0; i < FNX; i++)
                for (int j = 0; j < FNZ; j++)
                {
                    var p = new Vector3(FX0 + i * FCell, 2.4f, FZ0 + j * FCell);
                    float best = float.NaN;
                    foreach (var h in Physics.RaycastAll(p, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                        if (h.normal.y > 0.7f && h.point.y < 1.3f && (float.IsNaN(best) || h.point.y > best)) best = h.point.y;
                    f[i * FNZ + j] = best;
                }
            return f;
        }

        /// <summary>
        /// ENV_Shrine_Ruin_1941 的 COL_Hall 少了正厅 +0.9 m 的地台（射线直接打到 0 m），玩家会陷进正厅地面、走不上去。
        /// 这里对照完整祠的地面高度，把「完整祠 0.9、破祠 &lt;0.5」的格子包起来，补一块顶面 0.9 m 的盒子碰撞。
        /// </summary>
        static void FixRuinFloor(float[] intactFloor)
        {
            var ruinFloor = SampleFloors();
            float xmin = float.MaxValue, xmax = float.MinValue, zmin = float.MaxValue, zmax = float.MinValue;
            int n = 0;
            for (int i = 0; i < FNX; i++)
                for (int j = 0; j < FNZ; j++)
                {
                    float a = intactFloor[i * FNZ + j], b = ruinFloor[i * FNZ + j];
                    if (float.IsNaN(a) || Mathf.Abs(a - 0.9f) > 0.05f) continue;
                    if (!float.IsNaN(b) && b > 0.5f) continue;
                    float x = FX0 + i * FCell, z = FZ0 + j * FCell;
                    xmin = Mathf.Min(xmin, x); xmax = Mathf.Max(xmax, x); zmin = Mathf.Min(zmin, z); zmax = Mathf.Max(zmax, z);
                    n++;
                }
            if (n == 0) { Debug.Log("[Act4] 破祠地面与完整祠一致，不用补"); return; }
            var go = new GameObject("COL_A4_RuinHallFloor");
            go.transform.SetParent(ruin, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3((xmin + xmax) * 0.5f, 0.85f, (zmin + zmax) * 0.5f);
            bc.size = new Vector3(xmax - xmin + 2f * FCell, 0.1f, zmax - zmin + 2f * FCell);
            Debug.Log($"[Act4] 破祠正厅地台补碰撞：{n} 格，x {xmin:0.0}..{xmax:0.0} z {zmin:0.0}..{zmax:0.0}");
        }

        /// <summary>门扇关上时外皮的 z（封条贴在这里）。</summary>
        static float doorZ = float.NaN;
        static float DoorOuterZ()
        {
            if (!float.IsNaN(doorZ)) return doorZ;
            var l = Find(hallSet.transform, "INT_Door_L");
            if (l == null) return 17.7f;
            var rot = l.rotation;
            l.rotation = Quaternion.identity;
            float z = l.GetComponentsInChildren<Renderer>().Select(r => r.bounds.max.z).DefaultIfEmpty(17.7f).Max();
            l.rotation = rot;
            doorZ = z;
            return z;
        }

        /// <summary>从 p 上方往下找碰撞面（瓦砾 / 地面），取比锚点高的那个。</summary>
        static Vector3 Ground(Vector3 p, float lift)
        {
            Physics.SyncTransforms();
            var hits = Physics.RaycastAll(p + Vector3.up * 0.8f, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float y = p.y;
            foreach (var h in hits) if (h.normal.y > 0.5f && h.point.y > y - 0.05f && h.point.y < p.y + 0.6f) y = Mathf.Max(y, h.point.y);
            return new Vector3(p.x, y + lift, p.z);
        }

        static Vector3 W(GameObject root, string child, float y = float.NaN)
        {
            var t = root != null ? Find(root.transform, child) : null;
            if (t == null) { Debug.LogError("[Act4] 找不到 " + (root != null ? root.name : "?") + "/" + child); return Vector3.zero; }
            var p = t.position;
            if (!float.IsNaN(y)) p.y = y;
            return p;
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
            int at = list.FindIndex(s => s.path.EndsWith("Act3_1560.unity"));
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
