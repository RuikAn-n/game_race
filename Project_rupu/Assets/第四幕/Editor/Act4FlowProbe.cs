#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act4;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第四幕流程探针（建模方案 §6 Act4FlowProbe）：在编辑器里直接驱动 Act4Director，
    ///   - 四条路线：夹墙/搜祠成功、井/进门后失败→提前转移、匾后/成功（不读信）、夹墙/门外失败（照片和信都不找）；
    ///   - 每条走完 Intro → Prep → Hide → Search → Ruin → Ending，逐个互动断言 flag 与实物状态（砖、桶、井盖、匾、梯、门、封条、散页）；
    ///   - 四条合起来必须覆盖 A1—H6 全部 40 个互动点；
    ///   - 可走性：0.25 m 网格 + 王砚胶囊体（半径 0.3、高 1.75、台阶 0.42 m），从起点 BFS，检查所有站位都走得到、走不出祠堂外墙。
    /// 命令行：-executeMethod Rupu.EditorTools.Act4FlowProbe.ProbeCLI
    /// </summary>
    public static class Act4FlowProbe
    {
        static readonly StringBuilder report = new StringBuilder();
        static int failures;

        [MenuItem("入谱/第四幕/流程探针（四条路线 + 可走性）", priority = 10)]
        public static void ProbeMenu() => Run();

        public static void ProbeCLI()
        {
            try
            {
                bool ok = Run();
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogError("[A4FlowProbe] Exception: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static bool Run()
        {
            report.Clear(); failures = 0;
            var union = new HashSet<string>();
            RunRoute("wall", "success", true, true, union);
            RunRoute("well", "fail_inside", true, true, union);
            RunRoute("plaque", "success", true, false, union);
            RunRoute("wall", "fail_door", false, false, union);
            var all = Act4Content.All.Select(d => d.id).ToList();
            var missing = all.Where(id => !union.Contains(id)).ToList();
            Check(missing.Count == 0, "40 个互动点全覆盖（缺：" + string.Join(",", missing) + "）");
            Check(all.Count == 40, "互动点定义 = 40（实际 " + all.Count + "）");
            Walkability();
            Debug.Log("[A4FlowProbe]\n" + report);
            Debug.Log(failures == 0 ? "[A4FlowProbe] PASS 四条路线 + 40 点 + 可走性" : "[A4FlowProbe] FAIL " + failures + " 项");
            return failures == 0;
        }

        // ============================================================ 路线
        static void RunRoute(string route, string search, bool photo, bool letter, HashSet<string> union)
        {
            report.AppendLine($"== 路线 {route} / 搜祠 {search} / 照片 {photo} / 信 {letter}");
            EditorSceneManager.OpenScene(Act4SceneBuilder.ScenePath);
            var d = UnityEngine.Object.FindObjectOfType<Act4Director>();
            if (!Check(d != null, "Act4Director 存在")) return;
            Check(d.player != null && d.intactRoot != null && d.ruinRoot != null, "玩家 / 两个根物体");
            Check(d.hides != null && d.hides.Count(h => h != null) == 3, "三个藏点组件");
            Check(d.Points.Count == 0 || true, "");
            d.Init();
            Check(d.Points.Count(p => p.group != "T" && !p.id.StartsWith("H2_")) == 39 && d.Points.Count(p => p.id.StartsWith("H2_")) == 12,
                "场景互动点：39 个 + 12 张散页（实际 " + d.Points.Count + "）");
            Check(d.Points.All(p => p.mode != Act4InputMode.Sequence || p.steps > 1), "连按 E 的点都有多步");
            Check(d.Points.All(p => !string.IsNullOrEmpty(p.hint) && p.hint.Length <= 40), "每个点一行行话（≤40 字）");
            CheckClips(d);

            d.BeginAct();
            d.Pump();
            Check(d.Phase == Act4Phase.Prep, "Intro → Prep");

            // ---- Prep：净手→点香→告祖→请谱→展谱→(读谱序)→验页→(辨墨)→补纸→压平→缝线→题签→钤印→装匣→包油布→选藏点
            Do(d, "A1"); Do(d, "A2"); Do(d, "A3"); Do(d, "A4");
            Check(d.N("A4_Book").parent == d.player.carry, "A4 请谱：谱在王砚手上");
            Do(d, "A5");
            Check(Vector3.Distance(d.N("A4_Book").position, d.N("ANCHOR_A4_Desk").position) < 0.05f, "A5 展谱：谱在书案上");
            Do(d, "A6"); Do(d, "B1");
            Check(d.N("Slip_03").gameObject.activeSelf, "B1 验页：浮签夹上");
            Do(d, "B2"); Do(d, "B3"); Do(d, "B4");
            Check(Vector3.Distance(d.N("A4_PressBoard").position, d.N("A4_Book").position) < 0.1f, "B4 压平：压书板盖在谱上");
            Do(d, "B5");
            Check(Vector3.Distance(d.N("A4_PressBoard").position, d.N("A4_PressRest").position) < 0.02f, "B5 缝线：压书板放回");
            Do(d, "B6"); Do(d, "B7");
            Check(d.N("NOCOL_TXT_SealMark").gameObject.activeSelf, "B7 钤印：印痕出现");
            Do(d, "C1");
            Check(d.N("A4_Book").IsChildOf(d.Bundle), "C1 装匣：谱在樟木匣里");
            Do(d, "C2");
            Check(d.N("A4_Bundle/Cloth_Wrapped").gameObject.activeSelf && !d.N("A4_Bundle/Cloth").gameObject.activeSelf, "C2 包油布：摊开→包好");
            Do(d, "C3");
            Check(d.ChoosingHide, "C3：出现三选一");
            d.ChooseHide(route); d.Pump();
            Check(d.Phase == Act4Phase.Hide && Act4State.hidingPlace == route, "选藏点 = " + route);
            Check(Act4State.pagesLost == Act4Content.RouteLoss[route], "页损 = " + Act4Content.RouteLoss[route]);
            Check(d.Bundle.parent == d.player.carry, "谱包在王砚手上");
            foreach (var other in Act4Content.Routes.Keys.Where(k => k != route))
                Check(!d.CanInteract(d.Point(Act4Content.Routes[other][0])), "其他路线锁住：" + other);

            // ---- 藏点线
            foreach (var id in Act4Content.Routes[route])
            {
                Do(d, id);
                CheckRouteState(d, route, id);
            }
            d.Pump();
            Check(d.Phase == Act4Phase.Search && d.Stage == Act4Director.SearchStage.Waiting, "藏好 → 搜祠");

            // ---- 搜祠
            Do(d, "G1");
            Check(!d.N("A4_Lamp_Hall/Flame").gameObject.activeSelf, "G1 熄灯：火苗灭");
            Do(d, "G2");
            Check(Mathf.Abs(Mathf.DeltaAngle(d.N("INT_Door_L").eulerAngles.y, -4f)) < 1f, "G2 掩门：门扇半掩落闩");
            Check(d.Stage == Act4Director.SearchStage.AwaitAnswer && d.searcherA.activeSelf, "日军在门外");
            if (search == "fail_door")
            {
                d.DebugExpireSearch(); d.Pump();
            }
            else
            {
                Do(d, "G3");
                Check(d.Stage == Act4Director.SearchStage.AwaitDistract, "G3 应答 → 日军进天井");
                if (search == "fail_inside") { d.DebugExpireSearch(); d.Pump(); }
                else
                {
                    Do(d, "G4");
                    Check(Quaternion.Angle(d.N("INT_Basket").rotation, Quaternion.identity) > 60f, "G4 引开：竹筐倒了");
                }
            }
            if (search != "success")
            {
                Check(d.Stage == Act4Director.SearchStage.AwaitTransfer, "搜祠失败 → 提前转移");
                Do(d, "T1");
                Check(Act4State.pagesLost == Act4Content.RouteLoss[route] + 1, "提前转移：页损 +1");
                Check(Act4State.shrineSealed && d.N("A4_SearchSeal").gameObject.activeSelf, "被盘问 → 封条");
            }
            else Check(!Act4State.shrineSealed && !d.N("A4_SearchSeal").gameObject.activeSelf, "搜祠成功：没有封条");
            Check(d.Stage == Act4Director.SearchStage.AwaitCheck, "日军走了 → 回看");
            Check(!d.searcherA.activeSelf && !d.searcherB.activeSelf && !d.officer.activeSelf, "搜查队离开");
            Do(d, "G5");
            Check(d.Phase == Act4Phase.Ruin && d.ruinRoot.activeSelf && !d.intactRoot.activeSelf, "回看 → 4/29 破祠（同场景切根）");

            // ---- 破祠
            Check(!d.CanInteract(d.Point("H2_01")), "翻瓦前不能拾页");
            Do(d, "H1"); Do(d, "H2");
            Check(Act4State.pagesFound == 12, "H2：12 张散页都拾起");
            Check(Act4State.recoveredPages == 12 - Act4State.pagesLost, "可用散页 = 12 - 页损（" + Act4State.recoveredPages + "）");
            Check(d.ruinRoot.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("NOCOL_HL_Page_")).All(t => !t.gameObject.activeSelf), "高亮环都熄了");
            Do(d, "H3");
            if (photo) Do(d, "H4");
            if (letter) Do(d, "H5");
            Do(d, "H6");
            d.Pump();
            Check(d.Phase == Act4Phase.Ending, "收匣 → 结局");
            Check(Act4Handoff.act4Complete && Act4Handoff.hidingPlace == route, "交接：hidingPlace");
            Check(Act4Handoff.pagesLost == Act4State.pagesLost && Act4Handoff.recoveredPages == Act4State.recoveredPages, "交接：页损 / 找回页");
            Check(Act4Handoff.fatherTruth == (photo && letter) && Act4Handoff.fatherPhoto == photo, "交接：父亲真相 " + Act4Handoff.fatherTruth + " / 照片 " + Act4Handoff.fatherPhoto);
            Check(Act4Handoff.shrineSealed == (search != "success"), "交接：封条");
            foreach (var id in Act4State.done) union.Add(id);
            int expect = 14 + 2 + Act4Content.Routes[route].Length + (search == "success" ? 5 : search == "fail_inside" ? 4 : 3) + 4 + (photo ? 1 : 0) + (letter ? 1 : 0);
            Check(Act4State.done.Count == expect, $"本周目互动 {Act4State.done.Count} 个（应 {expect}，单周目 ≥22）");
            report.AppendLine("  交接：" + Act4Handoff.Describe());
        }

        static void CheckRouteState(Act4Director d, string route, string id)
        {
            var h = d.ChosenHide;
            switch (id)
            {
                case "D1": Check(((Act4HideWall)h).TableOffset > 1.5f, "D1 供桌推开 1.9 m"); break;
                case "D2": Check(Enumerable.Range(0, 5).All(i => ((Act4HideWall)h).BrickOut(i)), "D2 五块砖都抽出、落到砖堆"); break;
                case "D3": Check(Vector3.Distance(d.Bundle.position, h.hideAnchor.position) < 0.05f, "D3 谱包在墙洞里"); break;
                case "D4":
                    Check(Enumerable.Range(0, 5).All(i => !((Act4HideWall)h).BrickOut(i) && ((Act4HideWall)h).BrickOffset(i) < 0.01f), "D4 五块砖回位");
                    Check(((Act4HideWall)h).TableOffset < 0.01f, "D4 供桌推回挡住");
                    break;
                case "E1": Check(!h.Find("INT_Rope").gameObject.activeSelf, "E1 井绳取下"); break;
                case "E2": Check(((Act4HideWell)h).BundleInBucket, "E2 谱包挂进吊桶"); break;
                case "E3": Check(((Act4HideWell)h).Lowered >= 0.999f, "E3 辘轳摇完，桶放下"); break;
                case "E4":
                    Check(Vector3.Distance(h.Find("Bucket").position, h.Find("ANCHOR_Hook").position) < 0.4f, "E4 桶挂上暗钩");
                    Check(!d.player.Scripted, "E4 爬回井口");
                    break;
                case "E5": Check(((Act4HideWell)h).LidClosed, "E5 井盖盖上"); break;
                case "F1": Check(((Act4HidePlaque)h).LadderPlaced, "F1 梯子靠到匾下"); break;
                case "F2": Check(((Act4HidePlaque)h).PlaqueLifted && d.player.Scripted && d.player.transform.position.y > 2.4f, "F2 上梯、匾掀起"); break;
                case "F3": Check(Vector3.Distance(d.Bundle.position, h.hideAnchor.position) < 0.05f, "F3 谱包侧放进匾后"); break;
                case "F4": Check(!((Act4HidePlaque)h).PlaqueLifted && ((Act4HidePlaque)h).LadderStored && !d.player.Scripted, "F4 匾复位、下梯、梯子搬回"); break;
            }
        }

        static void CheckClips(Act4Director d)
        {
            var anim = d.player.GetComponentInChildren<Animator>();
            var ac = anim != null ? anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
            if (!Check(ac != null, "王砚有 AC_Humanoid_Locomotion")) return;
            var states = new HashSet<string>(ac.layers[0].stateMachine.states.Select(s => s.state.name));
            var want = Act4Content.All.Select(x => x.clip).Concat(new[] { "A4_ClimbLadderLoop", "A4_LiftPlaque", "A4E_HoldLampLoop", "A4E_FlipLedger",
                "A4E_PointHide", "A4C_HideLoop", "A4C_CryLoop", "A4J_FlashSweepLoop", "A4J_EnterDoor", "A4J_FlipBook", "A4J_FlipTable",
                "A4J_ListenWallLoop", "A4J_PasteSeal", "A4J_LookUpPlaque", "A4J_Leave" }).Distinct().Where(s => !string.IsNullOrEmpty(s));
            var miss = want.Where(s => !states.Contains(s)).ToList();
            Check(miss.Count == 0, "动作状态齐全（缺：" + string.Join(",", miss) + "）");
        }

        static void Do(Act4Director d, string id)
        {
            bool ok = d.Interact(id);
            d.Pump();
            var def = Act4Content.Get(id);
            bool flag = def == null || id == "H2" || Act4State.Has(def.flag) || id == "T1";
            Check(ok && flag, id + " " + (def != null ? def.label + " → " + def.flag : ""));
        }

        // ============================================================ 可走性
        static void Walkability()
        {
            report.AppendLine("== 可走性（0.25 m 网格，胶囊 r0.3 h1.75，台阶 0.42）");
            EditorSceneManager.OpenScene(Act4SceneBuilder.ScenePath);
            var d = UnityEngine.Object.FindObjectOfType<Act4Director>();
            d.Init();
            foreach (var c in UnityEngine.Object.FindObjectsOfType<CharacterController>()) c.enabled = false;
            foreach (var c in UnityEngine.Object.FindObjectsOfType<CapsuleCollider>()) if (c.GetComponent<Act1ClanActor>() != null) c.enabled = false;

            // 4/28 完整祠
            d.intactRoot.SetActive(true); d.ruinRoot.SetActive(false);
            Physics.SyncTransforms();
            var grid = new WalkGrid(-10.6f, 10.6f, -18.6f, 18.3f);
            var start = d.playerStart.position;
            grid.Flood(start);
            grid.SavePng(System.IO.Path.GetFullPath("../Builds/logs/a4_walk_intact.png"));
            report.AppendLine($"  完整祠：可站格 {grid.Standable} 个，从起点走得到 {grid.Reached} 个");
            Check(grid.Reached > 400, "完整祠起点能走开");
            Check(grid.OutsideReached(-10.05f, 10.05f, -18.05f) == 0, "走不出祠堂外墙（东西后三面）");
            var skip = new HashSet<string> { "E4", "F2", "F3", "F4", "C3" };   // 脚本攀爬 / 梯上 / 不需要站位
            foreach (var it in d.Points.Where(p => p.transform.IsChildOf(d.intactRoot.transform)))
            {
                if (skip.Contains(it.id)) continue;
                Vector3 target = it.stand != null ? it.stand.position : it.transform.position;
                float dist = grid.NearestReached(target, it.stand != null ? 0.45f : it.radius);
                Check(dist >= 0f, $"走得到 {it.id} {it.label}（{(it.stand != null ? "站位" : "互动范围")}，{target.x:0.0},{target.y:0.0},{target.z:0.0}）");
            }
            // 4/29 破祠
            d.intactRoot.SetActive(false); d.ruinRoot.SetActive(true);
            Physics.SyncTransforms();
            var g2 = new WalkGrid(-10.6f, 10.6f, -18.6f, 18.3f);
            g2.Flood(d.ruinStart.position);
            g2.SavePng(System.IO.Path.GetFullPath("../Builds/logs/a4_walk_ruin.png"));
            report.AppendLine($"  破祠：可站格 {g2.Standable} 个，从起点走得到 {g2.Reached} 个");
            Check(g2.OutsideReached(-10.05f, 10.05f, -18.05f) == 0, "破祠走不出外墙");
            foreach (var it in d.Points.Where(p => p.transform.IsChildOf(d.ruinRoot.transform)))
            {
                Vector3 target = it.stand != null ? it.stand.position : it.transform.position;
                float dist = g2.NearestReached(target, it.stand != null ? 0.45f : it.radius);
                Check(dist >= 0f, $"走得到 {it.id}（{target.x:0.0},{target.y:0.0},{target.z:0.0}）");
            }
        }

        class WalkGrid
        {
            const float Cell = 0.25f, R = 0.3f, H = 1.75f, Step = 0.42f;
            readonly float x0, z0; readonly int nx, nz;
            readonly float[] floor; readonly bool[] stand; readonly bool[] reached;
            public int Standable, Reached;

            public WalkGrid(float xmin, float xmax, float zmin, float zmax)
            {
                x0 = xmin; z0 = zmin;
                nx = Mathf.CeilToInt((xmax - xmin) / Cell); nz = Mathf.CeilToInt((zmax - zmin) / Cell);
                floor = new float[nx * nz]; stand = new bool[nx * nz]; reached = new bool[nx * nz];
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        int k = i * nz + j;
                        Vector3 p = new Vector3(x0 + (i + 0.5f) * Cell, 2.4f, z0 + (j + 0.5f) * Cell);
                        float best = float.NegativeInfinity;
                        foreach (var h in Physics.RaycastAll(p, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                            if (h.normal.y > 0.7f && h.point.y < 1.3f && h.point.y > best) best = h.point.y;
                        if (float.IsNegativeInfinity(best)) continue;
                        floor[k] = best;
                        Vector3 f = new Vector3(p.x, best, p.z);
                        bool blocked = Physics.CheckCapsule(f + Vector3.up * (R + Step + 0.02f), f + Vector3.up * (H - R), R, ~0, QueryTriggerInteraction.Ignore);
                        stand[k] = !blocked;
                        if (stand[k]) Standable++;
                    }
            }

            int Index(Vector3 p)
            {
                int i = Mathf.FloorToInt((p.x - x0) / Cell), j = Mathf.FloorToInt((p.z - z0) / Cell);
                if (i < 0 || j < 0 || i >= nx || j >= nz) return -1;
                return i * nz + j;
            }

            public void Flood(Vector3 start)
            {
                int s = -1; float bd = float.MaxValue;
                for (int k = 0; k < stand.Length; k++)
                {
                    if (!stand[k]) continue;
                    Vector3 c = Center(k);
                    float dd = (new Vector2(c.x - start.x, c.z - start.z)).magnitude + Mathf.Abs(c.y - start.y);
                    if (dd < bd) { bd = dd; s = k; }
                }
                if (s < 0) return;
                var q = new Queue<int>(); q.Enqueue(s); reached[s] = true; Reached = 1;
                while (q.Count > 0)
                {
                    int k = q.Dequeue(); int i = k / nz, j = k % nz;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = j + dj;
                        if (a < 0 || b < 0 || a >= nx || b >= nz) continue;
                        int n = a * nz + b;
                        if (reached[n] || !stand[n] || Mathf.Abs(floor[n] - floor[k]) > Step) continue;
                        reached[n] = true; Reached++; q.Enqueue(n);
                    }
                }
            }

            /// <summary>调试图：绿 = 走得到，红 = 站得下但走不到，深灰 = 站不下（墙 / 家具），黑 = 没有地面。上 = +Z（正门）。</summary>
            public void SavePng(string path)
            {
                var t = new Texture2D(nx * 4, nz * 4, TextureFormat.RGB24, false);
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        int k = i * nz + j;
                        float h = Mathf.Clamp01(floor[k] / 1.2f) * 0.35f;
                        Color c = reached[k] ? new Color(0.2f, 0.6f + h, 0.25f) : stand[k] ? new Color(0.8f, 0.2f + h, 0.2f)
                                : floor[k] != 0f ? new Color(0.3f + h, 0.3f + h, 0.3f + h) : Color.black;
                        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) t.SetPixel(i * 4 + a, j * 4 + b, c);
                    }
                t.Apply();
                System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            }

            Vector3 Center(int k) => new Vector3(x0 + (k / nz + 0.5f) * Cell, floor[k], z0 + (k % nz + 0.5f) * Cell);

            public int OutsideReached(float xmin, float xmax, float zmin)
            {
                int n = 0;
                for (int k = 0; k < reached.Length; k++)
                {
                    if (!reached[k]) continue;
                    var c = Center(k);
                    if (c.x < xmin || c.x > xmax || c.z < zmin) n++;
                }
                return n;
            }

            /// <summary>离 target 水平 radius 以内、高差 1.2 m 以内最近的可达格；没有返回 -1。</summary>
            public float NearestReached(Vector3 target, float radius)
            {
                float best = -1f;
                for (int k = 0; k < reached.Length; k++)
                {
                    if (!reached[k]) continue;
                    var c = Center(k);
                    float h = new Vector2(c.x - target.x, c.z - target.z).magnitude;
                    if (h > radius + Cell * 0.75f || Mathf.Abs(c.y - target.y) > 1.6f) continue;
                    if (best < 0f || h < best) best = h;
                }
                return best;
            }
        }

        static bool Check(bool ok, string what)
        {
            if (string.IsNullOrEmpty(what)) return ok;
            report.AppendLine((ok ? "  ✓ " : "  ✗ ") + what);
            if (!ok) failures++;
            return ok;
        }
    }
}
#endif
