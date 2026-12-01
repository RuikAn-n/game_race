#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第四幕布局自检：在空场景里按 Data/act4_anchors.json 的 placements 摆祠堂 + 第四幕陈设 + 三藏点 + 破祠，
    /// 打印层级/包围盒，并把 FBX 里的锚点世界位置与 JSON 的 hall_unity 对照（误差 &gt; 3 cm 报警）。
    /// 命令行：-executeMethod Rupu.EditorTools.Act4LayoutProbe.DumpCLI
    /// </summary>
    public static class Act4LayoutProbe
    {
        static readonly string[] Assets = { "ENV_A4_HallSet", "ENV_Hide_Wall", "ENV_Hide_Well", "ENV_Hide_Plaque", "ENV_Shrine_Ruin_1941" };

        public static void DumpCLI()
        {
            try { int bad = Dump(true); EditorApplication.Exit(bad == 0 ? 0 : 1); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [MenuItem("入谱/第四幕/锚点对照自检", priority = 20)]
        public static void DumpMenu() => Dump(false);

        public static int Dump(bool verbose)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Hall").transform;
            var hall = RupuMapBuilder.PlaceForStory("BLD_INT_AncestralHall", root, Vector3.zero, 0f, "BLD_INT_AncestralHall", "ROC", false);
            var sb = new StringBuilder();
            if (verbose) Tree(sb, hall.transform, 0, 2);
            int bad = 0;
            foreach (var a in Assets)
            {
                Act4Anchors.Placement(a, out var p, out var yaw);
                var go = RupuMapBuilder.PlaceForStory(a, root, p, yaw, a, "ROC", false);
                if (go == null) { Debug.LogError("[A4Layout] 缺 " + a); bad++; continue; }
                if (verbose) Tree(sb, go.transform, 0, 3);
                foreach (var kv in Act4Anchors.Objects(a))
                {
                    if (!kv.Value.ContainsKey("hall_unity")) continue;
                    Act4Anchors.Hall(a, kv.Key, out var want);
                    var t = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == kv.Key);
                    if (t == null) { sb.AppendLine($"  [缺物体] {a}/{kv.Key}"); bad++; continue; }
                    float err = Vector3.Distance(root.InverseTransformPoint(t.position), want);
                    if (err > 0.03f) { sb.AppendLine($"  [锚点偏差] {a}/{kv.Key} json={want} fbx={root.InverseTransformPoint(t.position)} err={err:0.000}"); bad++; }
                }
            }
            if (verbose)
                foreach (var prop in new[] { "PROP_A4_WashBasin", "PROP_A4_ThreadNeedle", "PROP_A4_PaperPatch", "PROP_A4_PressBoard", "PROP_A4_OilCloth",
                                             "PROP_A4_CamphorChest", "PROP_A4_Lamp", "PROP_A4_SearchSeal", "PROP_A4_Genealogy_1941", "PROP_A4_PhotoEnvelope",
                                             "PROP_A4_PageMarker", "PROP_A4_HideMarker", "PROP_A4_AshCloth", "PROP_A4_BrickPile", "PROP_A4_WaterBucket",
                                             "PROP_A4_SnowPatch", "PROP_ScatteredPages", "PROP_JapaneseSearchKit", "PROP_SearchDebris", "PROP_FatherPhoto",
                                             "PROP_BrushInk", "PROP_Seal" })
                {
                    var g = RupuMapBuilder.PlaceForStory(prop, null, new Vector3(0, 0, 50), 0f, prop, "ROC", false);
                    if (g == null) { sb.AppendLine("缺 " + prop); continue; }
                    Tree(sb, g.transform, 0, 2);
                }
            Debug.Log("[A4Layout]\n" + sb + $"\n[A4Layout] 锚点不一致 {bad} 处");
            return bad;
        }

        /// <summary>调试：在第四幕场景破祠 / 完整祠里沿 z 打一列竖直射线，打印命中物体与高度。</summary>
        public static void RayCLI()
        {
            EditorSceneManager.OpenScene(Act4SceneBuilder.ScenePath);
            var d = UnityEngine.Object.FindObjectOfType<Rupu.Act4.Act4Director>();
            var sb = new StringBuilder();
            foreach (bool ruinOn in new[] { true, false })
            {
                d.intactRoot.SetActive(!ruinOn); d.ruinRoot.SetActive(ruinOn);
                Physics.SyncTransforms();
                sb.AppendLine(ruinOn ? "== 破祠" : "== 完整祠");
                foreach (float x in new[] { 0f, 1.2f })
                    for (float z = -5.0f; z >= -10f; z -= 0.25f)
                    {
                        var p0 = new Vector3(x, 2.4f, z);
                        var hits = Physics.RaycastAll(p0, Vector3.down, 4f).OrderByDescending(h => h.point.y);
                        var f = new Vector3(x, hits.Any() ? hits.First().point.y : 0f, z);
                        var cols = Physics.OverlapCapsule(f + Vector3.up * 0.74f, f + Vector3.up * 1.45f, 0.3f);
                        sb.AppendLine($"x={x} z={z:0.00}: " + string.Join(" | ", hits.Select(h => $"{h.collider.name}@{h.point.y:0.00} n{h.normal.y:0.0}"))
                            + "  capsule: " + string.Join(",", cols.Select(c => c.name)));
                    }
            }
            Debug.Log("[A4Ray]\n" + sb);
            EditorApplication.Exit(0);
        }

        static void Tree(StringBuilder sb, Transform t, int depth, int max)
        {
            var r = t.GetComponent<Renderer>();
            var cols = t.GetComponents<Collider>();
            string b = r != null ? $" bounds c={r.bounds.center:F2} s={r.bounds.size:F2}" : "";
            string c = cols.Length > 0 ? " COL" : "";
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name} pos={t.position:F2} rot={t.eulerAngles:F0}{b}{c}");
            if (depth >= max) return;
            foreach (Transform ch in t) Tree(sb, ch, depth + 1, max);
        }
    }
}
#endif
