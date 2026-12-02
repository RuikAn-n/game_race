#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act4;
using Rupu.Act5;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第五幕流程探针（建模方案 §6 Act5FlowProbe：50 点 / 三名字 / 巡游）。在编辑器里直接驱动 Act5Director：
    ///   四条路线（第四幕结果不同、做不做小人物、跟队 / 领队）从 Intro 走到结局，逐个互动断言 flag 和实物状态
    ///   （旧谱换新谱、三个名字页槽的贴图、旗杆立正、残旗升起、旗阵、龙灯灯面、巡游队伍真的走到路祭点和街尾、谱匣回到供桌、结局）；
    ///   四条合起来必须覆盖 50 个互动点；单周目可触发数；
    ///   可走性：0.35 m 网格 + 王砚胶囊（r0.3 h1.75 台阶 0.42），从起点 BFS：所有站位都走得到，走不出外围院墙。
    /// 命令行：-executeMethod Rupu.EditorTools.Act5FlowProbe.ProbeCLI
    /// </summary>
    public static class Act5FlowProbe
    {
        static readonly StringBuilder report = new StringBuilder();
        static int failures, checks;

        [MenuItem("入谱/第五幕/流程探针（四条路线 + 50 点 + 可走性）", priority = 10)]
        public static void ProbeMenu() => Run();

        public static void ProbeCLI()
        {
            try { EditorApplication.Exit(Run() ? 0 : 1); }
            catch (Exception e) { Debug.LogError("[A5FlowProbe] Exception: " + e); EditorApplication.Exit(1); }
        }

        class Route
        {
            public string name, hiding, act3 = "", role, expect;
            public int lost;
            public bool truth, photo;
            public string[] smalls;
        }

        public static bool Run()
        {
            report.Clear(); failures = 0; checks = 0;
            var all = new[] { "G1", "G2", "G3", "G4", "G5", "G6", "G7", "G8", "G9", "G10", "G11", "G12", "G13", "G14" };
            var routes = new[]
            {
                new Route { name = "夹墙 · 照片 + 信 · 全部小人物 · 领队", hiding = "wall", lost = 2, truth = true, photo = true, role = "lead", smalls = all, expect = "Father" },
                new Route { name = "井 · 只有照片 · 不做小人物 · 随队", hiding = "well", lost = 4, truth = false, photo = true, role = "follow", smalls = new string[0], expect = "NamesLost" },
                new Route { name = "匾后 · 什么都没找到 · 无名者线 · 随队", hiding = "plaque", lost = 1, truth = false, photo = false, role = "follow", smalls = new[] { "G9", "G14", "G2", "G6" }, expect = "Nameless" },
                new Route { name = "第三幕旗烧了 · 夹墙 · 半数小人物 · 领队", hiding = "wall", lost = 3, truth = false, photo = true, act3 = "FlagBurned", role = "lead", smalls = new[] { "G1", "G3", "G5", "G7", "G8", "G11", "G12" }, expect = "FlagBurned" },
            };
            var union = new HashSet<string>();
            foreach (var r in routes) RunRoute(r, union);
            var ids = Act5Content.All.Select(d => d.id).ToList();
            var missing = ids.Where(id => !union.Contains(id)).ToList();
            Check(ids.Count == 50, "互动点定义 = 50（实际 " + ids.Count + "：A " + ids.Count(i => i[0] == 'A') + " / B " + ids.Count(i => i[0] == 'B')
                  + " / C " + ids.Count(i => i[0] == 'C') + " / D " + ids.Count(i => i[0] == 'D') + " / E " + ids.Count(i => i[0] == 'E')
                  + " / F " + ids.Count(i => i[0] == 'F') + " / G " + ids.Count(i => i[0] == 'G') + "）");
            Check(missing.Count == 0, "四条路线合起来覆盖 50 个互动点（缺：" + string.Join(",", missing) + "）");
            Walkability();
            Debug.Log("[A5FlowProbe]\n" + report);
            Debug.Log(failures == 0 ? $"[A5FlowProbe] PASS 四条路线 + 50 点 + 可走性（{checks} 项检查）" : "[A5FlowProbe] FAIL " + failures + " 项 / " + checks);
            return failures == 0;
        }

        // ============================================================ 路线
        static void RunRoute(Route r, HashSet<string> union)
        {
            report.AppendLine("== 路线：" + r.name);
            EditorSceneManager.OpenScene(Act5SceneBuilder.ScenePath);
            var d = UnityEngine.Object.FindObjectOfType<Act5Director>();
            if (!Check(d != null, "Act5Director 存在")) return;
            Act5Handoff.Debug(r.hiding, r.lost, r.truth, r.photo, r.act3, 3);
            d.Init();
            Check(d.player != null && d.crowd != null && d.shrineRoot != null && d.templeRoot != null && d.streetRoot != null && d.huanhaiRoot != null,
                  "玩家 / 队伍 / 四个根");
            Check(d.Points.Count == 50, "场景互动点 50 个（实际 " + d.Points.Count + "）");
            Check(d.Points.All(p => !string.IsNullOrEmpty(p.hint) && p.hint.Length <= 40 && !string.IsNullOrEmpty(p.flag)), "每个点都有 flag 和一行文化说明（≤40 字）");
            Check(d.Points.All(p => p.mode != Act4InputMode.Sequence || p.steps > 1), "连按 E 的点都有多步");
            CheckClips(d);
            Check(d.Tex("T_A5_Name_Father_A_D") != null && d.Tex("T_A5_Name_Nameless_B_D") != null && d.Tex("T_A5_Colophon_D") != null, "三个名字的贴图变体都在");

            d.BeginAct(); d.Pump();
            Check(Act5State.phase == Act5Phase.Shrine, "Intro → Shrine（清晨祠堂）");
            Check(Act5State.fatherVariant == (r.truth ? "A" : r.photo ? "B" : "C"), "父亲名字写法 = " + Act5State.fatherVariant);
            var smalls = new HashSet<string>(r.smalls);

            // ---- 祠堂
            DoSmall(d, smalls, "G1", "G3", "G9", "G7", "G8");
            foreach (var id in new[] { "A1", "A2", "A3", "A4", "A5", "A6" }) Do(d, id);
            Check(Active(d, "A5_OldBook") && !Active(d, "A5_FinalBook"), "A6 前：旧谱还在案上，新谱没出现");
            Do(d, "A7");
            Check(!Active(d, "A5_OldBook") && Active(d, "A5_FinalBook"), "A7 题签 / 换书衣：旧谱换成修好的谱");
            Do(d, "A8"); Do(d, "A9"); Do(d, "A10");
            Check(SlotTex(d, "Slot_6") == "T_A5_Name_Father_" + Act5State.fatherVariant + "_D", "页槽 6 = 父亲（" + SlotTex(d, "Slot_6") + "）");
            Check(SlotTex(d, "Slot_7") == "T_A5_Name_Nameless_" + Act5State.namelessVariant + "_D", "页槽 7 = 无名义兵（" + SlotTex(d, "Slot_7") + "）");
            Check(SlotTex(d, "Slot_8") == "T_A5_Name_WangYan_D", "页槽 8 = 王砚");
            Check(Act5State.namesWritten == 3, "三个名字都写了");
            Do(d, "A11");
            Check(d.Carried != null && d.Carried.name == "A5_CaseGroup", "A11 后王砚捧着谱匣");
            Do(d, "A12");
            Check(Act5State.phase == Act5Phase.Temple && d.TimeOfDay == "afternoon", "祠堂 → 庙（午后）");
            var altar = d.N("A5_AltarSpot");
            Check(d.N("A5_CaseGroup") != null && altar != null && Vector3.Distance(d.N("A5_CaseGroup").position, altar.position) < 0.05f, "谱匣放到供桌上");

            // ---- 庙
            DoSmall(d, smalls, "G2", "G4", "G6", "G10", "G5", "G14");
            foreach (var id in new[] { "B1", "B2", "B3", "B4", "B5", "B6", "B7" }) Do(d, id);
            Check(Active(d, "A5_Offering/Pig") && Active(d, "A5_Offering/Fish"), "三牲摆上");
            Check(d.N("A5_RiverLantern_01").position.y < -0.5f, "河灯放到水面");
            Check(Act5State.roadSacrifice, "路祭成礼");
            Check(Act5State.phase == Act5Phase.Huanhai && d.TimeOfDay == "dusk", "庙 → 环海楼（黄昏）");

            // ---- 环海楼
            DoSmall(d, smalls, "G11");
            foreach (var id in new[] { "C1", "C2", "C3" }) Do(d, id);
            var pole = d.N("A5_FlagPole/Pole");
            Check(pole != null && Vector3.Angle(pole.up, Vector3.up) < 2f, "C3 旗杆立正（偏 " + (pole != null ? Vector3.Angle(pole.up, Vector3.up).ToString("0.0") : "?") + "°）");
            Do(d, "C4");
            var cloth = d.N("A5_OldFlag/Cloth"); var top = d.N("A5_FlagPole/ANCHOR_Flag");
            Check(cloth != null && cloth.gameObject.activeInHierarchy && top != null && Vector3.Distance(cloth.position, top.position) < 0.1f, "C4 残旗升到杆顶");
            Check(Enumerable.Range(1, 8).All(i => Active(d, "A5_ArrayFlag_" + i.ToString("00"))), "旗阵 8 面旗排开");
            Do(d, "C5");
            Check(Act5State.phase == Act5Phase.Street && d.TimeOfDay == "night", "环海楼 → 主街（入夜）");

            // ---- 主街 · 龙灯
            DoSmall(d, smalls, "G12", "G13");
            Check(BlankFaces(d) == 8, "龙灯灯面开场是空白（" + BlankFaces(d) + " 块）");
            foreach (var id in new[] { "D1", "D2", "D3" }) Do(d, id);
            Check(BlankFaces(d) == 0, "D3 拼字：灯面全部显字");
            Check(Enumerable.Range(1, 8).All(i => Active(d, "A5_DragonFx_Seg_" + i.ToString("00"))), "D2 接灯：八节都亮");
            Do(d, "D4"); Do(d, "D5");
            Check(Act5State.phase == Act5Phase.Procession && Act5State.dragonLantern, "龙灯 → 巡游");

            // ---- 巡游
            Do(d, "E1");
            Check(d.Stage == Act5Director.Proc.Choosing, "起驾后选随队 / 领队");
            d.DebugChooseRole(r.role); d.Pump();
            Check(d.Stage == Act5Director.Proc.Ready && Act5State.processionRole == r.role, "巡游角色 = " + r.role);
            int n = d.crowd.members.Count;
            Check(n >= 30, "巡游队伍 " + n + " 个成员（人 + 龙灯各节）");
            Do(d, "E2");
            Check(d.Stage == Act5Director.Proc.Walking && d.player.Scripted, "E2 随队：队伍开走、王砚跟着走");
            float x0 = d.crowd.members[0].t.position.x;
            d.DebugWalkTo("altar"); d.Pump();
            float x1 = d.crowd.members[0].t.position.x;
            Check(d.Stage == Act5Director.Proc.AtAltar && x1 < x0 - 30f, $"队伍沿主街走到路祭点停下（队首 x {x0:0.0} → {x1:0.0}）");
            if (smalls.Contains("G14") && !Act5State.Done("G14")) Do(d, "G14");
            Do(d, "E3");
            Check(d.Stage == Act5Director.Proc.Walking2, "复礼后队伍继续走");
            d.DebugWalkTo("end"); d.Pump();
            Check(d.Stage == Act5Director.Proc.AtEnd, "走到街尾");
            Do(d, "D6");
            Check(Act5State.phase == Act5Phase.Return, "收灯 → 回祠堂（短黑场）");

            // ---- 收谱 · 结局
            Do(d, "E4");
            Check(Vector3.Distance(d.N("A5_CaseGroup").position, altar.position) < 0.05f, "E4 谱匣回到供桌");
            if (r.role == "lead") Do(d, "F1");
            Do(d, "F2");
            Check(Act5State.phase == Act5Phase.Ending && d.Ending != null, "进入结局：" + (d.Ending != null ? d.Ending.title : "?"));
            Check(Act5State.endingId == r.expect, "结局 = " + r.expect + "（实际 " + Act5State.endingId + "）");
            int count = Act5State.done.Count;
            report.AppendLine($"   本周目互动 {count} 个（小人物 {Act5State.SmallDone}）；{Act5State.Summary().Replace("\n", "；")}");
            foreach (var id in Act5State.done) union.Add(id);
        }

        static void DoSmall(Act5Director d, HashSet<string> smalls, params string[] ids)
        {
            foreach (var id in ids) if (smalls.Contains(id) && !Act5State.Done(id)) Do(d, id);
        }

        static void Do(Act5Director d, string id)
        {
            bool ok = d.Interact(id);
            d.Pump();
            var def = Act5Content.Get(id);
            Check(ok && Act5State.Has(def.flag), id + " " + def.label + " → " + def.flag);
        }

        static bool Active(Act5Director d, string path) { var t = d.N(path); return t != null && t.gameObject.activeInHierarchy; }

        static string SlotTex(Act5Director d, string slot)
        {
            var t = d.N("A5_FinalBook/" + slot);
            var r = t != null ? t.GetComponent<Renderer>() : null;
            var tex = r != null ? r.sharedMaterial.GetTexture("_BaseMap") : null;
            return tex != null ? tex.name : "";
        }

        static int BlankFaces(Act5Director d)
        {
            var dr = d.N("A5_Dragon");
            return dr == null ? -1 : dr.GetComponentsInChildren<Renderer>(true).Count(r => r.name.EndsWith("_Face") && r.sharedMaterial == d.blankFace);
        }

        static void CheckClips(Act5Director d)
        {
            var anim = d.player.GetComponentInChildren<Animator>();
            var ac = anim != null ? anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
            if (!Check(ac != null, "王砚有 AC_Humanoid_Locomotion")) return;
            var states = new HashSet<string>(ac.layers[0].stateMachine.states.Select(s => s.state.name));
            var want = Act5Content.All.Select(x => x.clip).Concat(new[]
            {
                "A2_PushLoop", "A5_PressPage", "A5_WriteColophon", "IncenseBow", "A5C_DrumBeatLoop", "A3_PlantFlag", "A5E_RaiseHand", "A5_PastePoster",
                "A5_MendFlag", "A5_SewFlag", "A5_SawWood", "A5E_WatchLoop", "A5_QueueWater", "A5_RowBoat", "A5C_WatchLoop", "A5E_TellAncestors",
                "A5_CarryBeam", "A5_LightRiverLantern", "A5C_DragonDanceLoop", "A45_FlagWalkLoop", "A5C_HoldFlagLoop", "A5C_GongWalkLoop",
                "A5C_CheerLoop", "A5C_WipeTearsLoop", "A5C_KowtowLoop", "A5_SitSilent", "A5E_HoldCaseLoop", "A5_SupportElder", "A5_CleanTablet",
                "A5_InspectPage", "A5_PatchPage", "A5_StitchBook", "A5_WriteName", "A5_CloseCase", "A5_RaiseFlag", "A5_CarryGenealogy",
                "A5_WeighSalt", "A5_DistributeLantern", "A5_PourWater", "A5C_ReceiveLantern", "A5_OpenCase"
            }).Distinct().Where(s => !string.IsNullOrEmpty(s));
            var miss = want.Where(s => !states.Contains(s)).ToList();
            Check(miss.Count == 0, "动作状态齐全（缺：" + string.Join(",", miss) + "）");
            int a5 = states.Count(s => s.StartsWith("A5"));
            Check(a5 >= 37, "控制器里第五幕动作 " + a5 + " 个（≥ 37）");
        }

        // ============================================================ 可走性
        static void Walkability()
        {
            report.AppendLine("== 可走性（0.35 m 网格，胶囊 r0.3 h1.75，台阶 0.42）");
            EditorSceneManager.OpenScene(Act5SceneBuilder.ScenePath);
            var d = UnityEngine.Object.FindObjectOfType<Act5Director>();
            d.Init();
            foreach (var c in UnityEngine.Object.FindObjectsOfType<CharacterController>()) c.enabled = false;
            foreach (var c in UnityEngine.Object.FindObjectsOfType<CapsuleCollider>()) if (c.GetComponent<Act1ClanActor>() != null) c.enabled = false;
            var dl = d.N("INT_Door_L"); var dr = d.N("INT_Door_R");          // A1 推开祠门之后的状态
            if (dl != null) dl.rotation = Quaternion.Euler(0f, 90f, 0f);
            if (dr != null) dr.rotation = Quaternion.Euler(0f, -90f, 0f);
            Physics.SyncTransforms();
            var grid = new WalkGrid(-93f, 75f, -23f, 55f, 0.35f);
            grid.Flood(d.playerStart.position);
            grid.SavePng(System.IO.Path.GetFullPath("../Builds/logs/a5_walk.png"));
            report.AppendLine($"  可站格 {grid.Standable} 个，从起点走得到 {grid.Reached} 个");
            Check(grid.Reached > 20000, "起点能走开");
            Check(grid.OutsideReached(-91.6f, 73.6f, -21.6f, 53.6f) == 0, "走不出外围院墙");
            var skip = new HashSet<string> { "D5", "E2", "D6", "F2", "E1" };
            foreach (var it in d.Points)
            {
                if (skip.Contains(it.id)) continue;
                Vector3 target = it.stand != null ? it.stand.position : it.transform.position;
                float dist = grid.NearestReached(target, it.stand != null ? 0.55f : it.radius);
                Check(dist >= 0f, $"走得到 {it.id} {it.label}（{target.x:0.0},{target.y:0.0},{target.z:0.0}）");
            }
            // 巡游路线：主街中线每 2 m 都是可走格（队伍可过）
            int bad = 0;
            for (float x = -44f; x <= 45f; x += 2f) if (grid.NearestReached(new Vector3(x, 0f, 31f), 0.4f) < 0f) bad++;
            Check(bad == 0, "主街中线全程可走（宽 6 m，巡游队可过；不通 " + bad + " 处）");
        }

        class WalkGrid
        {
            const float R = 0.3f, H = 1.75f, Step = 0.42f;
            readonly float x0, z0, Cell; readonly int nx, nz;
            readonly float[] floor; readonly bool[] stand, reached, hasFloor;
            public int Standable, Reached;

            public WalkGrid(float xmin, float xmax, float zmin, float zmax, float cell)
            {
                x0 = xmin; z0 = zmin; Cell = cell;
                nx = Mathf.CeilToInt((xmax - xmin) / Cell); nz = Mathf.CeilToInt((zmax - zmin) / Cell);
                floor = new float[nx * nz]; stand = new bool[nx * nz]; reached = new bool[nx * nz]; hasFloor = new bool[nx * nz];
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        int k = i * nz + j;
                        Vector3 p = new Vector3(x0 + (i + 0.5f) * Cell, 2.4f, z0 + (j + 0.5f) * Cell);
                        float best = float.NegativeInfinity;
                        foreach (var h in Physics.RaycastAll(p, Vector3.down, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                            if (h.normal.y > 0.7f && h.point.y < 1.3f && h.point.y > best) best = h.point.y;
                        if (float.IsNegativeInfinity(best)) continue;
                        floor[k] = best; hasFloor[k] = true;
                        Vector3 f = new Vector3(p.x, best, p.z);
                        stand[k] = !Physics.CheckCapsule(f + Vector3.up * (R + Step + 0.02f), f + Vector3.up * (H - R), R, ~0, QueryTriggerInteraction.Ignore);
                        if (stand[k]) Standable++;
                    }
            }

            public void Flood(Vector3 start)
            {
                int s = -1; float bd = float.MaxValue;
                for (int k = 0; k < stand.Length; k++)
                {
                    if (!stand[k]) continue;
                    Vector3 c = Center(k);
                    float dd = new Vector2(c.x - start.x, c.z - start.z).magnitude + Mathf.Abs(c.y - start.y);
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

            public void SavePng(string path)
            {
                var t = new Texture2D(nx * 2, nz * 2, TextureFormat.RGB24, false);
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        int k = i * nz + j;
                        float h = Mathf.Clamp01((floor[k] + 0.5f) / 1.5f) * 0.35f;
                        Color c = reached[k] ? new Color(0.2f, 0.55f + h, 0.25f) : stand[k] ? new Color(0.8f, 0.2f + h, 0.2f)
                                : hasFloor[k] ? new Color(0.3f + h, 0.3f + h, 0.3f + h) : Color.black;
                        for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) t.SetPixel(i * 2 + a, j * 2 + b, c);
                    }
                t.Apply();
                System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            }

            Vector3 Center(int k) => new Vector3(x0 + (k / nz + 0.5f) * Cell, floor[k], z0 + (k % nz + 0.5f) * Cell);

            public int OutsideReached(float xmin, float xmax, float zmin, float zmax)
            {
                int n = 0;
                for (int k = 0; k < reached.Length; k++)
                {
                    if (!reached[k]) continue;
                    var c = Center(k);
                    if (c.x < xmin || c.x > xmax || c.z < zmin || c.z > zmax) n++;
                }
                return n;
            }

            public float NearestReached(Vector3 target, float radius)
            {
                float best = -1f;
                int ci = Mathf.FloorToInt((target.x - x0) / Cell), cj = Mathf.FloorToInt((target.z - z0) / Cell);
                int rr = Mathf.CeilToInt((radius + Cell) / Cell) + 1;
                for (int i = Mathf.Max(0, ci - rr); i <= Mathf.Min(nx - 1, ci + rr); i++)
                    for (int j = Mathf.Max(0, cj - rr); j <= Mathf.Min(nz - 1, cj + rr); j++)
                    {
                        int k = i * nz + j;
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
            checks++;
            report.AppendLine((ok ? "  ✓ " : "  ✗ ") + what);
            if (!ok) failures++;
            return ok;
        }
    }
}
#endif
