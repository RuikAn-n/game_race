#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 打开第四幕并进入 Play。
    /// 菜单：入谱/第四幕/打开第四幕并开始
    /// 命令行：-executeMethod Rupu.EditorTools.Act4Launch.OpenAndPlay
    /// </summary>
    public static class Act4Launch
    {
        public const string ScenePath = Act4SceneBuilder.ScenePath;

        [MenuItem("入谱/第四幕/打开第四幕并开始", priority = 2)]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError("[Act4Launch] 找不到场景 " + ScenePath + "，先运行 入谱/第四幕/生成第四幕场景");
                return;
            }
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
            Debug.Log("[Act4Launch] 已打开第四幕：" + ScenePath);
        }

        [MenuItem("入谱/第四幕/只打开场景", priority = 3)]
        public static void OpenOnly()
        {
            if (System.IO.File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
#endif
