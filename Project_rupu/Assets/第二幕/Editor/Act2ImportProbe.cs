#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 检查 ef2eb88 这批第二幕补缺口资产是否真的导入、关键子物体是否齐全。
    /// 菜单：入谱/第三幕/检查最新资产导入
    /// 命令行：-executeMethod Rupu.EditorTools.Act2ImportProbe.ProbeCLI
    /// </summary>
    public static class Act2ImportProbe
    {
        [MenuItem("入谱/第三幕/检查最新资产导入")]
        public static void ProbeMenu() => Probe();

        public static void ProbeCLI()
        {
            bool ok = Probe();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            { "Assets/Art/Environments/ENV_SandTable/ENV_SandTable.fbx", new[] { "Ridge_Hill_26", "Ridge_River_24", "CardTray", "ANCHOR_Card_Wall", "Rim_Broken_FL_1941" } },
            { "Assets/Art/Props/PROP_Sand_Wall/PROP_Sand_Wall.fbx", new[] { "Wall_Hill", "Wall_River" } },
            { "Assets/Art/Props/PROP_Sand_Gate/PROP_Sand_Gate.fbx", new[] { "Water_Flow", "Water_Still", "Gate_Board" } },
            { "Assets/Art/Props/PROP_Sand_Flags/PROP_Sand_Flags.fbx", new[] { "Card_Wall", "Card_Tower", "Card_Water", "Card_House" } },
            { "Assets/Art/Environments/ENV_Stele/ENV_Stele.fbx", new[] { "NOCOL_TXT_Stele_Face", "Clause_1" } },
            { "Assets/Art/Props/PROP_Roster/PROP_Roster.fbx", new[] { "NOCOL_TXT_Roster_PageR", "InkRow_30", "Roster_Open" } },
            { "Assets/Art/Environments/ENV_WangHouse/ENV_WangHouse.fbx", new[] { "State_Beam_Intact", "State_Beam_Removed", "ANCHOR_Beam_Ladder" } },
            { "Assets/Art/Buildings/BLD_Wall_Seg_Build/BLD_Wall_Seg_Build.fbx", new[] { "Stage_0", "Stage_1", "Stage_2", "Stage_3" } },
            { "Assets/Art/Buildings/BLD_Wall_Gap/BLD_Wall_Gap.fbx", new[] { "Gap_Fill", "Gap_Barricade" } },
            { "Assets/Art/Buildings/BLD_MING_GateTower/BLD_MING_GateTower.fbx", new[] { "Gate_Door_L", "Gate_Door_R", "NOCOL_TXT_Gate_TongShi" } },
            { "Assets/Art/Buildings/BLD_MING_WaterGate_Sluice/BLD_MING_WaterGate_Sluice.fbx", new[] { "State_Open", "State_Closed" } },
            { "Assets/Art/Props/PROP_Flag_Wang/PROP_Flag_Wang.fbx", new[] { "NOCOL_Flag" } },
            { "Assets/Art/Props/PROP_Lantern_Wang/PROP_Lantern_Wang.fbx", new[] { "Lantern_Body" } },
        };

        static bool Probe()
        {
            int total = 0;
            int found = 0;
            foreach (var kv in Required)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(kv.Key);
                if (prefab == null)
                {
                    Debug.LogError("[A2ImportProbe] MISSING PREFAB " + kv.Key);
                    total += kv.Value.Length;
                    continue;
                }
                foreach (string child in kv.Value)
                {
                    total++;
                    if (Find(prefab.transform, child) != null) found++;
                    else Debug.LogError("[A2ImportProbe] MISSING CHILD " + child + " in " + kv.Key);
                }
                Debug.Log("[A2ImportProbe] OK " + prefab.name);
            }

            bool sceneOk = true;
            var scene = EditorSceneManager.OpenScene("Assets/第二幕/Scenes/Act2_1560.unity");
            sceneOk &= scene.IsValid();
            var sand = GameObject.Find("Act2_SandTable_Actual");
            if (sand == null) { Debug.LogError("[A2ImportProbe] Act2_SandTable_Actual missing"); sceneOk = false; }
            else Debug.Log("[A2ImportProbe] sand table children=" + sand.transform.childCount);
            if (GameObject.Find("Act2_Player") == null) { Debug.LogError("[A2ImportProbe] Act2_Player missing"); sceneOk = false; }
            if (Object.FindObjectOfType<Rupu.Act2.Act2Director>() == null) { Debug.LogError("[A2ImportProbe] Act2Director missing"); sceneOk = false; }

            var gate = GameObject.Find("Act2_NorthGate");
            if (gate == null) { Debug.LogError("[A2ImportProbe] Act2_NorthGate missing"); sceneOk = false; }
            else
            {
                foreach (string side in new[] { "L", "R" })
                {
                    var door = Find(gate.transform, "Gate_Door_" + side);
                    var open = Find(gate.transform, "ANCHOR_Gate_Door_" + side + "_Open");
                    bool opened = door != null && open != null && Quaternion.Angle(door.localRotation, open.localRotation) < 5f;
                    Debug.Log("[A2ImportProbe] gate door " + side + " open=" + opened);
                    if (!opened) sceneOk = false;
                }
            }

            var card = sand != null ? Find(sand.transform, "Card_Wall") : null;
            var cardAnchor = sand != null ? Find(sand.transform, "ANCHOR_Card_Wall") : null;
            bool cardOk = card != null && card.parent != null && card.parent.name == "ANCHOR_Card_Wall";
            Debug.Log("[A2ImportProbe] card wall=" + (card != null) + " anchor=" + (cardAnchor != null) + " parent=" + (card != null && card.parent != null ? card.parent.name : "-") + " onTray=" + cardOk);
            sceneOk &= cardOk;

            var wangHouse = GameObject.Find("Act2_WangHouse");
            var court = GameObject.Find("Act2_Courtyard");
            var shrine = GameObject.Find("Act2_AncestralHall");
            if (shrine != null)
            {
                foreach (string a in new[] { "ANCHOR_roster_table", "ANCHOR_stele", "ANCHOR_sandtable" })
                {
                    var t = Find(shrine.transform, a);
                    Debug.Log("[A2ImportProbe] shrine " + a + "=" + (t != null) + (t != null ? " pos=" + t.position : ""));
                }
                foreach (var t in shrine.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("vat") || t.name.Contains("缸"))
                        Debug.Log("[A2ImportProbe] shrine vat " + t.name + " pos=" + t.position);
                }
                foreach (var p in new[] { new Vector3(-24f, 0f, 34f), new Vector3(-22f, 0f, 34f), new Vector3(-20f, 0f, 34f), new Vector3(-22f, 0f, 32f), new Vector3(-22f, 0f, 36f) })
                {
                    if (Physics.Raycast(new Vector3(p.x, 6f, p.z), Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore))
                        Debug.Log("[A2ImportProbe] floor " + p.x + "," + p.z + " y=" + hit.point.y + " hit=" + hit.collider.name);
                }
            }
            var yardAnchor = wangHouse != null ? Find(wangHouse.transform, "ANCHOR_Interior_Courtyard") : null;
            bool courtInside = court != null && yardAnchor != null && Vector3.Distance(court.transform.position, yardAnchor.position) < 1.2f;
            Debug.Log("[A2ImportProbe] wang courtyard point=" + (court != null) + " anchor=" + (yardAnchor != null) + " inside=" + courtInside);
            sceneOk &= courtInside;
            if (wangHouse != null)
            {
                var doorIn = Find(wangHouse.transform, "ANCHOR_Door_Inner");
                bool pathClear = doorIn != null && yardAnchor != null;
                if (pathClear)
                {
                    for (int i = 0; i <= 6; i++)
                    {
                        Vector3 p = Vector3.Lerp(doorIn.position, yardAnchor.position, i / 6f) + Vector3.up * 1.05f;
                        if (Physics.CheckSphere(p, 0.32f, ~0, QueryTriggerInteraction.Ignore)) pathClear = false;
                    }
                }
                Debug.Log("[A2ImportProbe] wang door-to-courtyard path clear=" + pathClear);
                if (!pathClear) sceneOk = false;
                foreach (string side in new[] { "L", "R" })
                {
                    var door = Find(wangHouse.transform, "Door_" + side);
                    var open = Find(wangHouse.transform, "ANCHOR_Door_" + side + "_Open");
                    bool opened = door != null && open != null && Quaternion.Angle(door.localRotation, open.localRotation) < 5f;
                    Debug.Log("[A2ImportProbe] wang door " + side + " open=" + opened
                        + " doorLocal=" + (door != null ? door.localEulerAngles.ToString("F1") : "-")
                        + " anchorLocal=" + (open != null ? open.localEulerAngles.ToString("F1") : "-")
                        + " doorWorld=" + (door != null ? door.position.ToString("F2") : "-"));
                    if (!opened) sceneOk = false;
                }
                var doorInner = Find(wangHouse.transform, "ANCHOR_Door_Inner");
                if (doorInner != null && yardAnchor != null)
                {
                    foreach (var c in wangHouse.GetComponentsInChildren<Collider>(true))
                    {
                        if (c == null) continue;
                        Bounds b = c.bounds;
                        bool near = false;
                        for (int i = 0; i <= 6; i++)
                        {
                            Vector3 p = Vector3.Lerp(doorInner.position, yardAnchor.position, i / 6f);
                            if (b.SqrDistance(p) < 0.25f) near = true;
                        }
                        if (near) Debug.Log("[A2ImportProbe] near door collider " + c.name + " type=" + c.GetType().Name + " center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2"));
                    }
                    for (int i = 0; i <= 6; i++)
                    {
                        Vector3 p = Vector3.Lerp(doorInner.position, yardAnchor.position, i / 6f);
                        Collider[] hits = Physics.OverlapCapsule(p + Vector3.up * 0.15f, p + Vector3.up * 1.65f, 0.34f, ~0, QueryTriggerInteraction.Ignore);
                        if (hits.Length > 0)
                        {
                            var names = string.Join(",", System.Array.ConvertAll(hits, h => h.name));
                            Debug.Log("[A2ImportProbe] door capsule hit at " + i + ": " + names);
                        }
                    }
                }
            }

            var d = Object.FindObjectOfType<Rupu.Act2.Act2Director>();
            bool flowOk = d != null && d.boatPoint != null && d.cannonPoint != null
                && d.northGateBuild != null && d.civilianGroup != null && d.wokouC != null
                && d.rosterProp != null && d.cannon != null && d.nightTable != null;
            Debug.Log("[A2ImportProbe] director flow refs=" + flowOk
                + " boat=" + (d != null && d.boatPoint != null)
                + " cannonPoint=" + (d != null && d.cannonPoint != null)
                + " crew=" + (d != null && d.northGateBuild != null)
                + " civilians=" + (d != null && d.civilianGroup != null)
                + " wokouC=" + (d != null && d.wokouC != null)
                + " rosterProp=" + (d != null && d.rosterProp != null)
                + " nightTable=" + (d != null && d.nightTable != null));
            sceneOk &= flowOk;

            bool texOk = true;
            texOk &= HasTexture("Assets/Art/Environments/ENV_Stele/ENV_Stele.fbx", "NOCOL_TXT_Stele_Face", "族约碑文");
            texOk &= HasTexture("Assets/Art/Props/PROP_Roster/PROP_Roster.fbx", "NOCOL_TXT_Roster_PageR", "名录纸面");
            texOk &= HasTexture("Assets/Art/Props/PROP_Sand_Flags/PROP_Sand_Flags.fbx", "Card_Wall", "沙盘纸卡");
            texOk &= HasTexture("Assets/Art/Buildings/BLD_MING_AncestralHall/BLD_MING_AncestralHall.fbx", "NOCOL_TXT_Gate", "祖祠门匾");
            texOk &= HasTexture("Assets/Art/Buildings/BLD_MING_HuanhaiLou/BLD_MING_HuanhaiLou.fbx", "NOCOL_TXT_Flag_Front", "环海楼王旗");

            Debug.Log("[A2ImportProbe] children " + found + "/" + total + " sceneOk=" + sceneOk + " texOk=" + texOk);
            return found == total && sceneOk && texOk;
        }

        static bool HasTexture(string prefabPath, string childName, string label)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var child = prefab != null ? Find(prefab.transform, childName) : null;
            var r = child != null ? child.GetComponent<Renderer>() : null;
            var mat = r != null ? r.sharedMaterial : null;
            bool ok = mat != null && mat.mainTexture != null;
            Debug.Log("[A2ImportProbe] texture " + label + " ok=" + ok + " mat=" + (mat != null ? mat.name : "-") + " tex=" + (mat != null && mat.mainTexture != null ? mat.mainTexture.name : "-"));
            return ok;
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
#endif
