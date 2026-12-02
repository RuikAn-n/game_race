using System;
using Rupu.Act4;

namespace Rupu.Act5
{
    /// <summary>
    /// 第五幕转场（建模方案 §6.3 / 策划案 §7）。复用第四幕的 Act4Transition（同一套黑场 + 谱页 + 墨迹 IMGUI）：
    ///   第四幕结尾 Act4Transition.Enter("Act5_1945", "民国三十四年", "民國三十四年")：谱页翻到 1945 空白页、墨迹洇出年款，异步加载本场景；
    ///   FadeInFromBlack：直接打开本场景时从黑淡入；
    ///   Short：本幕内部唯一的短黑场（收谱回祠堂 1.2 s），不做第二次 Loading；
    ///   结局不换场景、不黑屏：镜头从谱页拉远 + 结局页（Act5Director）。
    /// </summary>
    public static class Act5Transition
    {
        public const string Scene = "Act5_1945";
        public static bool Busy => Act4Transition.Busy;

        public static void Enter() => Act4Transition.Enter(Scene, "民国三十四年 · 八月 · 中元", "民國三十四年");

        public static void FadeInFromBlack(float seconds = 0.6f)
        {
            if (UnityEngine.Application.isPlaying) Act4Transition.FadeInFromBlack(seconds);
        }

        public static void Short(string caption, Action mid, float hold = 1.2f)
        {
            if (!UnityEngine.Application.isPlaying) { mid?.Invoke(); return; }      // 编辑器探针：直接切
            Act4Transition.Fade(caption, mid, hold);
        }
    }
}
