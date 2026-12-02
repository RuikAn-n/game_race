#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act5;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第五幕场景截图 → Docs/images/act5/scene_*.jpg。按流程推进导演（同探针），在清晨 / 午后 / 黄昏 / 夜 / 巡游 / 结局各拍几张，
    /// 外加两张俯视（整片场景、祠堂）。命令行（不要加 -nographics）：-executeMethod Rupu.EditorTools.Act5Shots.CaptureCLI
    /// </summary>
    public static class Act5Shots
    {
        [MenuItem("入谱/第五幕/场景截图（Docs/images/act5）", priority = 11)]
        public static void CaptureMenu() => Capture();

        public static void CaptureCLI()
        {
            try { Capture(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static Camera cam; static RenderTexture rt; static Texture2D tex; static string outDir; static Act5Director d;
        const int W = 1600, H = 900;

        static void Pose(Animator a, string state, float t = 0.4f)
        {
            if (a == null || a.runtimeAnimatorController == null) return;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            int h = Animator.StringToHash(string.IsNullOrEmpty(state) ? "Locomotion" : state);
            a.Play(a.HasState(0, h) ? h : Animator.StringToHash("Locomotion"), 0, t);
            a.Update(0.02f);
        }

        static void PoseAll(string player)
        {
            foreach (var a in UnityEngine.Object.FindObjectsOfType<Act1ClanActor>())
                Pose(a.GetComponentInChildren<Animator>(), a.ambient);
            if (d.crowd != null)
                foreach (var m in d.crowd.members)
                    if (m.t != null && !m.isPart) Pose(m.t.GetComponentInChildren<Animator>(), string.IsNullOrEmpty(m.march) ? "Locomotion" : m.march, 0.3f);
            Pose(d.player.GetComponentInChildren<Animator>(), player);
        }

        static void Shot(string name, Vector3 pos, Vector3 look, float fov = 58f, bool top = false, string player = "")
        {
            foreach (var root in new[] { d.shrineRoot, d.templeRoot, d.streetRoot, d.huanhaiRoot })
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("ROOF_")) t.gameObject.SetActive(!top);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = !top;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.transform.position = pos;
            cam.transform.LookAt(look, top ? Vector3.forward : Vector3.up);
            cam.fieldOfView = fov;
            foreach (var ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>()) ps.Simulate(2.5f, true, true);
            PoseAll(player);
            cam.Render();
            RenderSettings.fog = fog;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(85));
        }

        static void Do(params string[] ids) { foreach (var id in ids) { d.Interact(id); d.Pump(); } }

        public static void Capture()
        {
            EditorSceneManager.OpenScene(Act5SceneBuilder.ScenePath);
            d = UnityEngine.Object.FindObjectOfType<Act5Director>();
            Act5Handoff.Debug("wall", 2, true, true);
            d.Init();
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "images", "act5"));
            Directory.CreateDirectory(outDir);
            var go = new GameObject("A5_CaptureCam");
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            if (Camera.main != null) Camera.main.enabled = false;

            d.BeginAct(); d.Pump();
            // ---- 清晨 · 祠堂
            Shot("scene_topdown_all", new Vector3(-9f, 190f, 16.01f), new Vector3(-9f, 0f, 16f), 50f, true);
            Shot("scene_shrine_gate_morning", new Vector3(3.0f, 1.7f, 25.0f), new Vector3(-1.2f, 1.4f, 18.4f), 60f, false, "WatchLoop");
            Do("G1", "A1", "A2", "A3", "A4", "A5");
            Shot("scene_shrine_desk", new Vector3(-2.4f, 2.0f, 10.6f), new Vector3(-4.2f, 0.9f, 8.6f), 55f, false, "A5_PatchPage");
            Shot("scene_shrine_courtyard", new Vector3(1.0f, 2.5f, 12.4f), new Vector3(-2.5f, 0.9f, 6.5f), 64f, false, "A5_PatchPage");
            Do("A6", "A7", "A8", "A9", "A10");
            Shot("scene_shrine_names", new Vector3(-3.35f, 1.75f, 9.55f), new Vector3(-4.2f, 0.84f, 8.7f), 42f, false, "A5_WriteName");
            Do("G3", "G9", "A11", "A12");
            Shot("scene_shrine_hall", new Vector3(3.6f, 2.4f, 4.0f), new Vector3(0f, 1.6f, -3.5f), 60f, false, "KneelPray");
            Shot("scene_shrine_topdown", new Vector3(0f, 52f, 0.01f), Vector3.zero, 46f, true, "KneelPray");
            // ---- 午后 · 汤和庙
            Do("B1", "B2", "B3", "B4");
            Shot("scene_temple_afternoon", new Vector3(-44.5f, 3.2f, 26.5f), new Vector3(-58f, 1.2f, 31f), 60f);
            Do("B5", "G2", "G4", "B6");
            Shot("scene_river_lanterns", new Vector3(-50.5f, 1.6f, 15.8f), new Vector3(-58f, -0.6f, 9.5f), 58f);
            Do("B7");
            // ---- 黄昏 · 环海楼
            Do("C1", "C2", "C3", "C4");
            Shot("scene_huanhai_dusk", new Vector3(47.0f, 3.0f, 37.5f), new Vector3(57f, 3.5f, 30f), 62f);
            Do("C5");
            // ---- 夜 · 主街龙灯
            Do("G8", "G12", "D1", "D2", "D3", "D4");
            Shot("scene_street_night_dragon", new Vector3(29.5f, 3.4f, 29.2f), new Vector3(37.5f, 2.3f, 31.6f), 60f);
            Shot("scene_street_slogan", new Vector3(15.5f, 1.8f, 30.5f), new Vector3(18f, 1.8f, 35.2f), 55f);
            Do("D5", "E1");
            d.DebugChooseRole("lead"); d.Pump();
            Do("E2");
            d.crowd.SnapTo(d.crowd.head + 18f); d.Pump();
            Shot("scene_procession_night", new Vector3(-4f, 3.6f, 27.0f), new Vector3(10f, 1.6f, 31f), 60f, false, "A5_CarryGenealogy");
            Shot("scene_procession_topdown", new Vector3(8f, 60f, 31.01f), new Vector3(8f, 0f, 31f), 48f, true, "A5_CarryGenealogy");
            d.DebugWalkTo("altar"); d.Pump();
            Shot("scene_road_altar", new Vector3(-8.2f, 2.8f, 27.4f), new Vector3(-12.5f, 1.0f, 34.2f), 64f, false, "WatchLoop");
            Do("G14", "E3");
            d.DebugWalkTo("end"); d.Pump();
            Do("D6", "E4", "F2");
            Shot("scene_ending_cam", d.endingCam.position, d.endingCam.position + d.endingCam.forward * 10f, 55f, false, "KneelPray");

            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(go);
            rt.Release();
            Debug.Log("[Act5Shots] 截图已保存到 " + outDir + "，结局 " + Act5State.endingTitle);
        }
    }
}
#endif
