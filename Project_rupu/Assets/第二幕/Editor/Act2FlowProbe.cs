#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act2;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第二幕主线流程探针：不进入 Play，只按真实状态机走
    /// 沙盘 → 日内行动 → 盐场 → 族约 → 王宅 → 第5天 → 北门。
    /// 菜单：入谱/第三幕/检查第二幕主线流程
    /// 命令行：-executeMethod Rupu.EditorTools.Act2FlowProbe.ProbeCLI
    /// </summary>
    public static class Act2FlowProbe
    {
        [MenuItem("入谱/第三幕/检查第二幕主线流程")]
        public static void ProbeMenu() => Probe();

        public static void ProbeCLI()
        {
            bool ok = Probe();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Probe()
        {
            var scene = EditorSceneManager.OpenScene("Assets/第二幕/Scenes/Act2_1560.unity");
            if (!scene.IsValid()) return Fail("scene invalid");
            var d = UnityEngine.Object.FindObjectOfType<Act2Director>();
            if (d == null) return Fail("director missing");

            Act2State.Reset();
            Call(d, "BeginExplore");
            if (!Check(d, "mode", "None") || !Check(d, "stepIndex", 0)) return Fail("begin explore");

            if (!d.CompleteInteraction("sandtable")) return Fail("sand interact");
            SetField(d, "sandEnteredAt", -100f);
            SetField(d, "lastSandFrame", -1);
            d.ChooseSand("wall", 0);
            SetField(d, "lastSandFrame", -1);
            d.ChooseSand("tower", 0);
            SetField(d, "lastSandFrame", -1);
            d.ChooseSand("water", 0);
            Pump(d);
            if (!Check(d, "mode", "DayAction")) return Fail("day action after sand");
            if (!d.CompleteInteraction("night")) return Fail("night table 0");
            Call(d, "ResolveDayAction", 0);
            Pump(d);
            if (!Check(d, "stepIndex", 1)) return Fail("salt main");

            if (!d.CompleteInteraction("salt")) return Fail("salt interact");
            SetField(d, "lastWorldFrame", -1);
            d.Choose("salt_fire", 0);
            Pump(d);
            SetField(d, "lastWorldFrame", -1);
            d.Choose("salt_brine", 0);
            Pump(d);
            SetField(d, "lastWorldFrame", -1);
            d.Choose("salt_pan", 0);
            Pump(d);
            if (!Check(d, "mode", "DayAction")) return Fail("day action after salt");
            if (!d.CompleteInteraction("night")) return Fail("night table");
            Call(d, "ResolveDayAction", 1);
            Pump(d);
            if (!Check(d, "stepIndex", 2)) return Fail("covenant main");
            if (Act2State.recordedNames < 3) return Fail("record action");

            if (!d.CompleteInteraction("covenant")) return Fail("covenant interact");
            SetField(d, "lastWorldFrame", -1);
            d.Choose("term_0", 0);
            SetField(d, "lastWorldFrame", -1);
            d.Choose("term_1", 0);
            SetField(d, "lastWorldFrame", -1);
            d.Choose("term_2", 0);
            SetField(d, "lastWorldFrame", -1);
            d.Choose("covenant_confirm", 0);
            Pump(d);
            if (!Check(d, "mode", "DayAction")) return Fail("day action after covenant");
            if (!d.CompleteInteraction("night")) return Fail("night table 2");
            Call(d, "ResolveDayAction", 3);
            Pump(d);
            if (!Check(d, "mode", "Persuade")) return Fail("persuade panel");
            Call(d, "ResolvePersuade", 1);
            Pump(d);
            if (!Check(d, "stepIndex", 3)) return Fail("courtyard main");

            if (!d.CompleteInteraction("courtyard")) return Fail("courtyard interact");
            Pump(d);
            SetField(d, "lastWorldFrame", -1);
            d.Choose("courtyard_out", 0);
            Pump(d);
            if (!Check(d, "mode", "DayAction")) return Fail("day action after courtyard");
            if (!d.CompleteInteraction("night")) return Fail("night table 3");
            Call(d, "ResolveDayAction", 0);
            Pump(d);
            if (!Check(d, "mode", "DayAction")) return Fail("day 5 action");
            if (!d.CompleteInteraction("night")) return Fail("night table 4");
            Call(d, "ResolveDayAction", 0);
            Pump(d);
            if (!Check(d, "stage", "Martyr")) return Fail("martyr begin");
            if (!Check(d, "mode", "Martyr")) return Fail("martyr choices");
            if (d.BlocksMovement) return Fail("martyr movement blocked");

            Call(d, "BeginFinalRoster");
            if (!d.CompleteInteraction("roster")) return Fail("roster interact");
            Call(d, "RosterChoose", 0);
            Pump(d);
            if (!Check(d, "stage", "Ending")) return Fail("summary");
            if (Act2State.Pages != 7) return Fail("pages " + Act2State.Pages);
            var wall = GameObject.Find("Act2_CompletedCityWall");
            if (wall == null || !wall.activeSelf) return Fail("completed wall not shown");
            var build = GameObject.Find("ENV_NorthGate_Build");
            if (build != null && build.activeSelf) return Fail("construction still visible");
            Debug.Log("[A2FlowProbe] PASS names=" + Act2State.recordedNames + " pages=" + Act2State.Pages
                + " trustPei=" + Act2State.trustPei + " trustShugao=" + Act2State.trustShugao);
            return true;
        }

        static void Pump(Act2Director d)
        {
            for (int i = 0; i < 80; i++)
            {
                if (!(bool)GetField(d, "dialogueActive")) return;
                Call(d, "Advance");
            }
        }

        static bool Check(object d, string field, object expected)
        {
            object v = GetField(d, field);
            bool ok = v != null && v.ToString() == expected.ToString();
            if (!ok) Debug.LogError("[A2FlowProbe] " + field + " expected " + expected + " got " + v);
            return ok;
        }

        static object GetField(object o, string name)
        {
            var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return f != null ? f.GetValue(o) : null;
        }

        static void SetField(object o, string name, object value)
        {
            var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) f.SetValue(o, value);
        }

        static object Call(object o, string name, params object[] args)
        {
            var m = o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null) throw new MissingMethodException(o.GetType().Name, name);
            return m.Invoke(o, args);
        }

        static bool Fail(string msg)
        {
            Debug.LogError("[A2FlowProbe] FAIL " + msg);
            return false;
        }
    }
}
#endif
