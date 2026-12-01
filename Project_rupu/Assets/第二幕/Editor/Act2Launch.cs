#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 打开第二幕并直接进入 Play，方便从桌面启动。
    /// 菜单：入谱/第二幕/打开并开始游戏
    /// 命令行：Tuanjie.exe -projectPath ... -executeMethod Rupu.EditorTools.Act2Launch.OpenAndPlay
    /// </summary>
    public static class Act2Launch
    {
        const string ScenePath = "Assets/第二幕/Scenes/Act2_1560.unity";

        [MenuItem("入谱/第二幕/打开并开始游戏", priority = 1)]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError("[Act2Launch] 找不到场景 " + ScenePath);
                return;
            }

            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
            Debug.Log("[Act2Launch] 已打开第二幕并进入 Play：" + ScenePath);
        }
    }
}
#endif
