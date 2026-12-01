#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Rupu.EditorTools
{
    public static class Act2SandProbe
    {
        [MenuItem("入谱/第二幕/打印沙盘层级")]
        public static void Probe()
        {
            string[] paths =
            {
                "Assets/Art/Environments/ENV_SandTable/ENV_SandTable.fbx",
                "Assets/Art/Props/PROP_Sand_Wall/PROP_Sand_Wall.fbx",
                "Assets/Art/Props/PROP_Sand_Gate/PROP_Sand_Gate.fbx",
                "Assets/Art/Props/PROP_Sand_Tower/PROP_Sand_Tower.fbx",
                "Assets/Art/Props/PROP_Sand_House/PROP_Sand_House.fbx",
                "Assets/Art/Props/PROP_Sand_Flags/PROP_Sand_Flags.fbx"
            };
            foreach (string p in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (prefab == null) { Debug.Log("[Act2SandProbe] MISSING " + p); continue; }
                Debug.Log("[Act2SandProbe] ==== " + p + " root=" + prefab.name);
                Dump(prefab.transform, 0);
            }
        }

        private static void Dump(Transform t, int depth)
        {
            string pad = new string(' ', depth * 2);
            Debug.Log("[Act2SandProbe] " + pad + t.name + " local=" + t.localPosition.ToString("F2") + " scale=" + t.localScale.ToString("F2"));
            if (depth >= 3) return;
            foreach (Transform c in t) Dump(c, depth + 1);
        }
    }
}
#endif
