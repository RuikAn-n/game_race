#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第二幕布局探针：列出主要建筑包围盒重叠、压主街/横街/巷子的建筑。
    /// 菜单：入谱/第二幕/检查建筑与道路
    /// 命令行：-executeMethod Rupu.EditorTools.Act2LayoutProbe.ProbeCLI
    /// </summary>
    public static class Act2LayoutProbe
    {
        [MenuItem("入谱/第二幕/检查建筑与道路")]
        public static void ProbeMenu() => Probe();

        public static void ProbeCLI()
        {
            Probe();
            EditorApplication.Exit(0);
        }

        static void Probe()
        {
            EditorSceneManager.OpenScene("Assets/第二幕/Scenes/Act2_1560.unity");
            var list = new List<GameObject>();
            foreach (var go in Object.FindObjectsOfType<GameObject>(true))
            {
                if (!go.activeInHierarchy || go.transform.parent == null) continue;
                string parent = go.transform.parent.name;
                if (parent != "ACT2_STORY" && parent != "Act2_WorldBuildResult") continue;
                if (go.name.StartsWith("BLD_MING_") || go.name == "Act2_WangHouse"
                    || go.name == "Act2_AncestralHall" || go.name == "Act2_SaltShed"
                    || go.name == "ENV_SaltField" || go.name == "ENV_SaltFurnace"
                    || go.name == "BLD_Wall_Seg_Build" || go.name == "BLD_Wall_Gap")
                    list.Add(go);
            }

            var bounds = new Dictionary<GameObject, Bounds>();
            foreach (var go in list)
            {
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                bounds[go] = b;
            }

            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (!bounds.ContainsKey(list[i]) || !bounds.ContainsKey(list[j])) continue;
                    string an = list[i].name, bn = list[j].name;
                    if ((an == "ENV_SaltField" && bn == "ENV_SaltFurnace") || (bn == "ENV_SaltField" && an == "ENV_SaltFurnace")) continue;
                    Bounds a = bounds[list[i]], b = bounds[list[j]];
                    float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                    float oz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                    if (ox > 0.35f && oz > 0.35f)
                        Debug.LogWarning("[A2Layout] overlap " + list[i].name + " / " + list[j].name
                            + " x=" + ox.ToString("F2") + " z=" + oz.ToString("F2"));
                }

            Rect[] roads =
            {
                Rect.MinMaxRect(-4.5f, -38f, 4.5f, 58f),
                Rect.MinMaxRect(-54f, 10f, 54f, 18f),
                Rect.MinMaxRect(-27f, -38f, -21f, 16f),
                Rect.MinMaxRect(21f, -38f, 27f, 16f)
            };
            foreach (var kv in bounds)
            {
                if (kv.Key.name == "BLD_MING_GateTower") continue;
                Bounds b = kv.Value;
                for (int r = 0; r < roads.Length; r++)
                {
                    Rect road = roads[r];
                    float ox = Mathf.Min(b.max.x, road.xMax) - Mathf.Max(b.min.x, road.xMin);
                    float oz = Mathf.Min(b.max.z, road.yMax) - Mathf.Max(b.min.z, road.yMin);
                    if (ox > 0.45f && oz > 0.45f)
                        Debug.LogWarning("[A2Layout] on road " + r + " " + kv.Key.name
                            + " x=" + ox.ToString("F2") + " z=" + oz.ToString("F2"));
                }
            }
            Debug.Log("[A2Layout] checked " + bounds.Count + " buildings");
        }
    }
}
#endif
