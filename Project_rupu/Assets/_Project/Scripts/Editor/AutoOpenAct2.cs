#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupu.EditorTools
{
    [InitializeOnLoad]
    public static class AutoOpenAct2
    {
        private static bool done;
        static AutoOpenAct2() { EditorApplication.update += TryOpen; }
        private static void TryOpen()
        {
            if (done || EditorApplication.isPlaying) return;
            Scene active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path)) { done = true; EditorApplication.update -= TryOpen; return; }
            const string path = "Assets/第二幕/Scenes/Act2_1560.unity";
            string full = Path.Combine(Application.dataPath, "第二幕/Scenes/Act2_1560.unity");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null && !File.Exists(full)) return;
            done = true;
            EditorApplication.update -= TryOpen;
            EditorSceneManager.OpenScene(File.Exists(full) ? full : path);
            Debug.Log("[Act2] 自动打开第二幕");
        }
    }
}
#endif
