#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 打开第三幕纵切片并进入 Play。
    /// 菜单：入谱/第三幕/打开 W1 并开始
    /// 命令行：-executeMethod Rupu.EditorTools.Act3Launch.OpenAndPlay
    /// </summary>
    public static class Act3Launch
    {
        public const string ScenePath = "Assets/第三幕/Scenes/Act3_1560.unity";

        [MenuItem("入谱/第三幕/打开 W1 并开始", priority = 2)]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError("[Act3Launch] 找不到场景 " + ScenePath);
                return;
            }
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
            Debug.Log("[Act3Launch] 已打开第三幕 W1：" + ScenePath);
        }
    }
}
#endif
