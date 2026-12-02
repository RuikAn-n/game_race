#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act4;
using Rupu.Act5;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第五幕 Play 模式冒烟测试（补编辑器探针测不到的运行时路径：真实计时的补间、对白回调、DontDestroyOnLoad 转场、异步加载、
    /// 巡游队伍按真实速度走完主街）。进 Play → 假装第四幕刚结束（Act4Handoff，井线、只有照片）→ Act5Transition.Enter
    /// （谱页翻到民國三十四年、异步加载 Act5_1945）→ 主线 A1—F2 一路做到结局（领队）→ 检查交接、结局和控制台没有报错。
    /// 命令行（不要加 -quit，结束时自己退出）：-executeMethod Rupu.EditorTools.Act5PlaySmoke.RunCLI
    /// </summary>
    [InitializeOnLoad]
    public static class Act5PlaySmoke
    {
        const string Key = "A5PlaySmoke";
        static int step;
        static double waitUntil, startedAt, stuckSince;
        static int errors;
        static readonly List<string> errorLines = new List<string>();
        static readonly string[] plan =
        {
            "A1", "A2", "A3", "A4", "A5", "A6", "A7", "A8", "A9", "A10", "A11", "A12",
            "G2", "B1", "B2", "B3", "B4", "B5", "B6", "B7", "C1", "C2", "C3", "C4", "C5",
            "G12", "D1", "D2", "D3", "D4", "D5", "E1", "E2", "E3", "D6", "E4", "F2"
        };

        static Act5PlaySmoke()
        {
            if (!SessionState.GetBool(Key, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        public static void RunCLI()
        {
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene(Act5SceneBuilder.ScenePath);
            EditorApplication.EnterPlaymode();
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (msg.Contains("[A5Smoke]")) return;
            errors++;
            if (errorLines.Count < 20) errorLines.Add(msg);
        }

        static void Finish(bool ok, string why)
        {
            Debug.Log((ok ? "[A5Smoke] PASS " : "[A5Smoke] FAIL ") + why + "　错误 " + errors + (errorLines.Count > 0 ? "\n" + string.Join("\n", errorLines) : ""));
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(ok && errors == 0 ? 0 : 1);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            double now = EditorApplication.timeSinceStartup;
            if (startedAt == 0) startedAt = now;
            if (now - startedAt > 900) { Finish(false, "超时"); return; }
            if (now < waitUntil) return;
            var d = Object.FindObjectOfType<Act5Director>();
            switch (step)
            {
                case 0:
                    if (d == null || Act4Transition.Busy) return;
                    Act4Handoff.hidingPlace = "well"; Act4Handoff.pagesLost = 4; Act4Handoff.fatherPhoto = true; Act4Handoff.fatherTruth = false;
                    Act4Handoff.recoveredPages = 8; Act4Handoff.act4Complete = true;
                    Debug.Log("[A5Smoke] 进 Play；模拟第四幕结尾，走 Act5Transition.Enter（谱页 → 民國三十四年）");
                    Act5Transition.Enter();
                    step = 1; waitUntil = now + 0.5;
                    return;
                case 1:
                    if (Act4Transition.Busy || d == null) return;
                    Debug.Log("[A5Smoke] 转场完成：" + Act5Handoff.Describe());
                    if (!Act5Handoff.fromAct4 || Act5Handoff.hidingPlace != "well") { Finish(false, "没读到第四幕交接"); return; }
                    step = 2; stuckSince = now;
                    return;
                default:
                    if (d == null) return;
                    if (d.DialogueActive) { d.Advance(); waitUntil = now + 0.2; return; }
                    if (d.Stage == Act5Director.Proc.Choosing) { d.DebugChooseRole("lead"); waitUntil = now + 0.5; return; }
                    if (Act4Transition.Busy || d.Tween.Count > 0) return;
                    int i = step - 2;
                    if (i >= plan.Length)
                    {
                        if (Act5State.phase == Act5Phase.Ending && Act5Handoff.endingId == "NamesLost")
                            Finish(true, "主线 Play 模式跑到结局「" + Act5State.endingTitle + "」，本周目互动 " + Act5State.done.Count + " 个；" + Act5State.Summary().Replace("\n", "；"));
                        else if (now - stuckSince > 20) Finish(false, "没到预期结局：阶段 " + Act5State.phase + " 结局 " + Act5Handoff.endingId);
                        return;
                    }
                    string id = plan[i];
                    var p = d.Point(id);
                    if (p == null) { Finish(false, "没有互动点 " + id); return; }
                    if (!d.CanInteract(p))
                    {
                        if (now - stuckSince > 120) Finish(false, id + " 一直不能做：阶段 " + d.Phase + " / 巡游 " + d.Stage + " / 下一个 " + d.NextCore());
                        return;
                    }
                    bool ok = d.Interact(id);
                    Debug.Log("[A5Smoke] " + id + (ok ? " ✓" : " ✗") + "　阶段 " + d.Phase + " / " + d.Stage + "　t=" + (now - startedAt).ToString("0"));
                    if (!ok) { Finish(false, id + " 失败"); return; }
                    step++; stuckSince = now; waitUntil = now + 0.3;
                    return;
            }
        }
    }
}
#endif
