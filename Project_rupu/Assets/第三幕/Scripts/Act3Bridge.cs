using UnityEngine.SceneManagement;

namespace Rupu.Act3
{
    /// <summary>
    /// 第一/二幕接入第三幕时实现这个接口即可，不需要第三幕反向引用 Act1/Act2。
    /// </summary>
    public interface IAct3LegacySource
    {
        Act3Legacy BuildLegacy();
    }

    /// <summary>
    /// 外部入口：把上一幕的结果转换成 Act3Legacy，再进入第三幕。
    /// 以后 Act2 的结尾只需要 new 一个适配器实现 IAct3LegacySource。
    /// </summary>
    public static class Act3Bridge
    {
        public const string SceneName = "Act3_1560";

        public static void EnterFrom(IAct3LegacySource source)
        {
            Act3Legacy data = source != null ? source.BuildLegacy() : Act3Legacy.Default();
            Act3Handoff.Push(data);
            SceneManager.LoadScene(SceneName);
        }

        public static void EnterWith(Act3Legacy data)
        {
            Act3Handoff.Push(data ?? Act3Legacy.Default());
            SceneManager.LoadScene(SceneName);
        }
    }
}
