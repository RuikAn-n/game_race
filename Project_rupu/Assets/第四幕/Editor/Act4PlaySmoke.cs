#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act4;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第四幕 Play 模式冒烟测试（补编辑器探针测不到的运行时路径：补间真实计时、协程转场、DontDestroyOnLoad、异步加载）。
    /// 进 Play → 用 Act4Transition.Enter 把 Act4_1941 自己重新加载一次（走 match cut 转场）→ 匾后线一路做到结局（不读信）
    /// → 检查阶段、交接和控制台没有报错。命令行（不要加 -quit，结束时自己退出）：
    ///   -executeMethod Rupu.EditorTools.Act4PlaySmoke.RunCLI
    /// </summary>
    [InitializeOnLoad]
    public static class Act4PlaySmoke
    {
        const string Key = "A4PlaySmoke";
        static int step;
        static double waitUntil;
        static int errors;
        static readonly List<string> errorLines = new List<string>();
        static string[] plan;
        static double startedAt;

        static Act4PlaySmoke()
        {
            if (!SessionState.GetBool(Key, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        public static void RunCLI()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + "_step", 0);
            EditorSceneManager.OpenScene(Act4SceneBuilder.ScenePath);
            EditorApplication.EnterPlaymode();
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                if (msg.Contains("[A4Smoke]")) return;
                errors++;
                if (errorLines.Count < 20) errorLines.Add(msg);
            }
        }

        static void Finish(bool ok, string why)
        {
            Debug.Log((ok ? "[A4Smoke] PASS " : "[A4Smoke] FAIL ") + why + "　错误 " + errors + (errorLines.Count > 0 ? "\n" + string.Join("\n", errorLines) : ""));
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(ok && errors == 0 ? 0 : 1);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            double now = EditorApplication.timeSinceStartup;
            if (startedAt == 0) startedAt = now;
            if (now - startedAt > 600) { Finish(false, "超时"); return; }
            if (now < waitUntil) return;
            var d = Object.FindObjectOfType<Act4Director>();
            switch (step)
            {
                case 0:   // 场景内转场：再进一次自己，走 Enter（谱页 + 异步加载）
                    if (d == null || Act4Transition.Busy) return;
                    Debug.Log("[A4Smoke] 进 Play，阶段 " + d.Phase + "；走一次 Act4Transition.Enter(Act4_1941)");
                    Act4Handoff.FromAct3("CityAndRoster", "结局 · 城在，谱在", 7, 8);
                    Act4Transition.Enter("Act4_1941");
                    step = 1; waitUntil = now + 0.5;
                    return;
                case 1:
                    if (Act4Transition.Busy || d == null) return;
                    if (d.Phase != Act4Phase.Intro && d.Phase != Act4Phase.Prep) { Finish(false, "转场后阶段 " + d.Phase); return; }
                    Debug.Log("[A4Smoke] 转场完成，第三幕交接 fromAct3=" + Act4Handoff.fromAct3);
                    plan = new[] { "A1", "A2", "A3", "A4", "A5", "B1", "B3", "B4", "B5", "B6", "B7", "C1", "C2", "C3",
                                   "F1", "F2", "F3", "F4", "G1", "G2", "G3", "G4", "G5", "H1", "H2", "H3", "H4", "H6" };
                    step = 2;
                    return;
                default:
                    if (d == null) return;
                    if (d.DialogueActive) { d.Advance(); waitUntil = now + 0.2; return; }
                    if (Act4Transition.Busy || d.Tween.Count > 0 || (d.player != null && d.player.Scripted && d.Tween.Count > 0)) return;
                    int i = step - 2;
                    if (d.ChoosingHide) { d.ChooseHide("plaque"); waitUntil = now + 0.5; return; }
                    if (i >= plan.Length)
                    {
                        if (d.Phase == Act4Phase.Ending && Act4Handoff.act4Complete && Act4Handoff.hidingPlace == "plaque" && Act4Handoff.fatherPhoto && !Act4Handoff.fatherTruth)
                            Finish(true, "匾后线 Play 模式跑到结局：" + Act4Handoff.Describe());
                        else if (now - waitUntil > 15) Finish(false, "没到结局：阶段 " + d.Phase + " " + Act4Handoff.Describe());
                        return;
                    }
                    string id = plan[i];
                    var p = id == "H2" ? null : d.Point(id);
                    if (p != null && !d.CanInteract(p))
                    {
                        // 等导演自己推进（搜祠里日军走路、阶段切换）
                        if (now - waitUntil > 40) Finish(false, id + " 一直不能做：阶段 " + d.Phase + " / 搜祠 " + d.Stage);
                        return;
                    }
                    bool ok = d.Interact(id);
                    Debug.Log("[A4Smoke] " + id + (ok ? " ✓" : " ✗") + "　阶段 " + d.Phase + " / " + d.Stage);
                    if (!ok) { Finish(false, id + " 失败"); return; }
                    step++;
                    waitUntil = now + 0.3;
                    return;
            }
        }
    }
}
#endif
