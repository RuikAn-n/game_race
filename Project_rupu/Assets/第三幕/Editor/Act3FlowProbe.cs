#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act2;
using Rupu.Act3;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第三幕 W1—W8 状态机探针。
    /// 命令行：-executeMethod Rupu.EditorTools.Act3FlowProbe.ProbeCLI
    /// </summary>
    public static class Act3FlowProbe
    {
        public static void ProbeCLI()
        {
            try
            {
                bool ok = Probe();
                Debug.Log(ok ? "[A3FlowProbe] PASS W1—W8" : "[A3FlowProbe] FAIL");
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogError("[A3FlowProbe] Exception: " + e);
                EditorApplication.Exit(1);
            }
        }

        private static bool Probe()
        {
            var scene = EditorSceneManager.OpenScene(Act3SceneBuilder.ScenePath);
            if (!scene.IsValid()) return Fail("scene invalid");
            var d = UnityEngine.Object.FindObjectOfType<Act3Director>();
            if (d == null) return Fail("director missing");
            if (d.player == null) return Fail("player missing");
            if (d.waveStarts == null || d.waveStarts.Length < 8) return Fail("8 wave starts missing");
            if (d.wokou == null || d.wokou.Length < 8) return Fail("wokou pool missing");
            if (d.bosses == null || d.bosses.Length < 2) return Fail("boss pool missing");

            // 桥接字段验证：第二幕设施/数据必须真的进入 Act3Legacy。
            Act2State.Reset();
            Act2State.wall = WallLine.Hill;
            Act2State.tower = TowerChoice.North;
            Act2State.watergate = WaterGateChoice.Open;
            Act2State.facilityArrow = true;
            Act2State.facilityOil = true;
            Act2State.facilityGrain = true;
            Act2State.arrows = 2;
            Act2State.oil = 1;
            Act2State.saltDone = true;
            Act2State.recordedNames = 20;
            Act3Legacy bridged = Act2ToAct3Legacy.Build();
            if (!bridged.facilityArrow || !bridged.facilityOil || !bridged.facilityGrain) return Fail("facility bridge");
            if (bridged.arrows < 15) return Fail("arrow bridge " + bridged.arrows);
            if (bridged.fireOil < 4) return Fail("oil bridge " + bridged.fireOil);
            if (bridged.food < 8) return Fail("food bridge " + bridged.food);

            Act3Handoff.Push(Act3Legacy.Default());
            d.BeginCampaign();
            Pump(d);
            if (!Check(d, "CurrentMode", "WaveCard")) return Fail("campaign start");

            for (int wave = 1; wave <= 8; wave++)
            {
                if (!Check(d, "CurrentMode", "WaveCard")) return Fail("wave " + wave + " card");
                Call(d, "BeginCouncil");
                if (!Check(d, "CurrentMode", "Council")) return Fail("wave " + wave + " council");
                d.ResolveCouncil(0, 0);
                d.ResolveCouncil(1, 0);
                if (!Check(d, "CurrentMode", "Action")) return Fail("wave " + wave + " action");

                if (wave == 1)
                {
                    var cp = GameObject.Find("A3_CannonPoint");
                    Debug.Log("[A3FlowProbe] W1 player=" + d.player.transform.position
                        + " point=" + (cp != null ? cp.transform.position.ToString() : "missing")
                        + " dist=" + (cp != null ? Vector3.Distance(d.player.transform.position, cp.transform.position).ToString("F2") : "-")
                        + " canCannon=" + d.CanInteract("cannon"));
                    var cc = d.player.GetComponent<CharacterController>();
                    Debug.Log("[A3FlowProbe] W1 grounded=" + (cc != null && cc.isGrounded));
                    var cols = Physics.OverlapCapsule(d.player.transform.position + Vector3.up * 0.15f,
                        d.player.transform.position + Vector3.up * 1.65f, 0.34f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var c in cols)
                        Debug.Log("[A3FlowProbe] W1 overlap " + c.name);
                }

                d.DebugCompleteAction();
                if (wave == 5)
                {
                    if (!Check(d, "CurrentMode", "Suspect")) return Fail("W5 suspect");
                    d.ChooseSuspect(0);
                    Pump(d);
                    if (!Check(d, "CurrentMode", "Action")) return Fail("W5 gate fight");
                    d.DebugCompleteAction();
                }
                else if (wave == 6)
                {
                    if (!Check(d, "CurrentMode", "Grain")) return Fail("W6 grain");
                    d.ChooseGrain(0);
                }
                if (!Check(d, "CurrentMode", "Command")) return Fail("wave " + wave + " command");
                d.ChooseCommand(0);
                Pump(d);
                if (!Check(d, "CurrentMode", "Repair")) return Fail("wave " + wave + " repair");

                d.ChooseRepair(0);
                d.ChooseRepair(1);
                if (!Check(d, "CurrentMode", "Record")) return Fail("wave " + wave + " record");
                d.ChooseName(0);

                if (wave < 8)
                {
                    if (!Check(d, "CurrentMode", "WaveCard")) return Fail("wave " + wave + " next");
                }
            }

            if (!Check(d, "CurrentMode", "Ending")) return Fail("ending");
            if (Act3State.wavesWon != 8) return Fail("waves won " + Act3State.wavesWon);
            if (Act3State.namesRecorded != 8) return Fail("names " + Act3State.namesRecorded);
            if (!Act3State.w1Held || !Act3State.w8Won) return Fail("flags");
            if (Act3State.genealogy < 1 || Act3State.genealogy > 8) return Fail("pages");
            Debug.Log("[A3FlowProbe] PASS waves=" + Act3State.wavesWon
                + " names=" + Act3State.namesRecorded
                + " pages=" + Act3State.genealogy
                + " defense=" + Act3State.defense
                + " soldiers=" + Act3State.soldiers
                + " ending=" + Act3State.endingTitle);
            return true;
        }

        private static void Pump(object d)
        {
            for (int i = 0; i < 30; i++)
            {
                var f = d.GetType().GetField("dialogueActive", BindingFlags.Instance | BindingFlags.NonPublic);
                if (f == null || !(bool)f.GetValue(d)) return;
                Call(d, "Advance");
            }
        }

        private static bool Check(object d, string field, string expected)
        {
            var f = d.GetType().GetProperty(field, BindingFlags.Instance | BindingFlags.Public);
            object v = f != null ? f.GetValue(d) : null;
            bool ok = v != null && v.ToString() == expected;
            if (!ok) Debug.LogError("[A3FlowProbe] " + field + " expected " + expected + " got " + v);
            return ok;
        }

        private static object Call(object o, string name, params object[] args)
        {
            var m = o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null) throw new MissingMethodException(o.GetType().Name, name);
            return m.Invoke(o, args);
        }

        private static bool Fail(string msg)
        {
            Debug.LogError("[A3FlowProbe] " + msg);
            return false;
        }
    }
}
#endif
