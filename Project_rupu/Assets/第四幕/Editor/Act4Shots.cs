#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu.Act4;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 第四幕场景截图 → Docs/images/act4/scene_*.jpg（第三人称 + 俯视，完整祠 + 破祠，外加几处互动特写）。
    /// 命令行（不要加 -nographics）：-executeMethod Rupu.EditorTools.Act4Shots.CaptureCLI
    /// </summary>
    public static class Act4Shots
    {
        struct Shot { public string name; public Vector3 pos, look; public float fov; public bool ruin, top; public string light; }

        [MenuItem("入谱/第四幕/场景截图（Docs/images/act4）", priority = 11)]
        public static void CaptureMenu() => Capture();

        public static void CaptureCLI()
        {
            try { Capture(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// <summary>编辑器里手动推一帧 Animator，截图时不是 T 字姿势。</summary>
        static void Pose(Animator a, string state)
        {
            if (a == null || a.runtimeAnimatorController == null) return;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            a.Play(state, 0, 0.95f);
            a.Update(0.02f);
        }

        public static void Capture()
        {
            var scene = EditorSceneManager.OpenScene(Act4SceneBuilder.ScenePath);
            var d = UnityEngine.Object.FindObjectOfType<Act4Director>();
            d.Init();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "images", "act4"));
            Directory.CreateDirectory(outDir);
            Vector3 p = d.player.transform.position;
            var shots = new[]
            {
                new Shot { name = "scene_intact_thirdperson", pos = p + new Vector3(0.35f, 2.0f, 2.9f), look = p + new Vector3(0f, 0.9f, -2.5f), fov = 60, light = "rain" },
                new Shot { name = "scene_intact_courtyard", pos = new Vector3(2.5f, 1.8f, 15.5f), look = new Vector3(0f, 1.2f, 2f), fov = 62, light = "rain" },
                new Shot { name = "scene_intact_topdown", pos = new Vector3(0f, 46f, 0.01f), look = Vector3.zero, fov = 48, top = true, light = "rain" },
                new Shot { name = "scene_intact_desk", pos = new Vector3(7.0f, 1.9f, -4.0f), look = new Vector3(9.0f, 1.1f, -5.0f), fov = 55, light = "rain" },
                new Shot { name = "scene_intact_rear_wall", pos = new Vector3(5.5f, 2.0f, -11.0f), look = new Vector3(9.2f, 1.2f, -13.8f), fov = 58, light = "rain" },
                new Shot { name = "scene_intact_well", pos = new Vector3(2.3f, 2.5f, -9.5f), look = new Vector3(0f, 0.4f, -8.2f), fov = 58, light = "rain" },
                new Shot { name = "scene_intact_plaque", pos = new Vector3(2.5f, 2.2f, -0.8f), look = new Vector3(0f, 3.6f, -6.0f), fov = 60, light = "rain" },
                new Shot { name = "scene_ruin_thirdperson", pos = new Vector3(0.9f, 1.9f, 17.6f), look = new Vector3(0f, 1.2f, 6f), fov = 60, ruin = true, light = "snow" },
                new Shot { name = "scene_ruin_hall", pos = new Vector3(3.5f, 2.4f, 5.5f), look = new Vector3(0f, 0.9f, -2.5f), fov = 60, ruin = true, light = "snow" },
                new Shot { name = "scene_ruin_topdown", pos = new Vector3(0f, 46f, 0.01f), look = Vector3.zero, fov = 48, ruin = true, top = true, light = "snow" },
            };
            var go = new GameObject("A4_CaptureCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.57f, 0.58f);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
            const int W = 1600, H = 900;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var mainCam = Camera.main;
            if (mainCam != null) mainCam.enabled = false;
            foreach (var s in shots)
            {
                d.intactRoot.SetActive(!s.ruin);
                d.ruinRoot.SetActive(s.ruin);
                if (d.elder != null) d.elder.SetActive(!s.top);
                d.SetLighting(s.light);
                foreach (var root in new[] { d.intactRoot, d.ruinRoot })
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name.StartsWith("ROOF_")) t.gameObject.SetActive(!s.top);
                d.player.gameObject.SetActive(!s.ruin || !s.top);
                if (s.ruin && d.ruinStart != null) d.player.transform.position = d.ruinStart.position;
                else if (d.playerStart != null) d.player.transform.position = d.playerStart.position;
                bool fog = RenderSettings.fog;
                RenderSettings.fog = !s.top;
                go.transform.position = s.pos;
                go.transform.LookAt(s.look, s.top ? Vector3.forward : Vector3.up);
                cam.fieldOfView = s.fov;
                foreach (var ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>()) { ps.Simulate(3f, true, true); }
                Pose(d.player.GetComponentInChildren<Animator>(), s.ruin ? "Locomotion" : "KneelPray");
                if (d.elder != null) Pose(d.elder.GetComponentInChildren<Animator>(), "WatchLoop");
                cam.Render();
                RenderSettings.fog = fog;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, s.name + ".jpg"), tex.EncodeToJPG(85));
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(go);
            rt.Release();
            Debug.Log("[Act4Shots] 截图已保存到 " + outDir);
        }
    }
}
#endif
