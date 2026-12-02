#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 打开第五幕并进入 Play。菜单：入谱/第五幕/打开第五幕并开始　命令行：-executeMethod Rupu.EditorTools.Act5Launch.OpenAndPlay
    /// 直接打开时第四幕交接用缺省值（夹墙、页损 2、只有照片）；完整战役从第四幕结局按 T 进入。
    /// </summary>
    public static class Act5Launch
    {
        public const string ScenePath = Act5SceneBuilder.ScenePath;

        [MenuItem("入谱/第五幕/打开第五幕并开始", priority = 2)]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (!System.IO.File.Exists(ScenePath)) { Debug.LogError("[Act5Launch] 找不到场景 " + ScenePath + "，先运行 入谱/第五幕/生成第五幕场景"); return; }
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("入谱/第五幕/只打开场景", priority = 3)]
        public static void OpenOnly()
        {
            if (System.IO.File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
#endif
