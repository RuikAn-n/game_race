#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rupu;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 从第一幕开始跑完整前三幕。
    /// 菜单：入谱/启动三幕战役
    /// 命令行：-executeMethod Rupu.EditorTools.CampaignLaunch.OpenAndPlay
    /// </summary>
    public static class CampaignLaunch
    {
        public const string Act1ScenePath = "Assets/Scenes/Act1_ROC.unity";

        [MenuItem("入谱/启动三幕战役", priority = 1)]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (!System.IO.File.Exists(Act1ScenePath))
            {
                Debug.LogError("[CampaignLaunch] 找不到第一幕场景 " + Act1ScenePath);
                return;
            }
            CampaignProgress.ResetAll();
            EditorSceneManager.OpenScene(Act1ScenePath);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
            Debug.Log("[CampaignLaunch] 已从第一幕开始：Act1_ROC → Act2_1560 → Act3_1560");
        }

        [MenuItem("入谱/启动三幕战役（只打开第一幕）", priority = 2)]
        public static void OpenOnly()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            CampaignProgress.ResetAll();
            EditorSceneManager.OpenScene(Act1ScenePath);
            Debug.Log("[CampaignLaunch] 已打开第一幕：" + Act1ScenePath);
        }
    }
}
#endif
