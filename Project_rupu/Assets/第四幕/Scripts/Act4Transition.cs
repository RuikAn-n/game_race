using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupu.Act4
{
    /// <summary>
    /// 第四幕转场（策划案 §7 / 建模方案 §6.3）：不硬切。
    ///   Enter(scene)：黑场 0.4s → 谱页特写 + 墨迹洇开（LoadSceneAsync，allowSceneActivation=false）→ 1.8s 激活 → 淡入 0.5s。
    ///   Fade(caption, mid)：本幕内部「完整祠 → 4/29 破祠」的 2 秒黑场（中点回调里切根物体）。
    ///   转场期间 Busy = true：锁输入，不锁音频；结束才交还玩家控制。
    /// 谱页贴图 Resources/A4_PageCard（T_A4_Lineage_D 的 1024 拷贝），墨迹是运行时生成的软边圆。
    /// </summary>
    public class Act4Transition : MonoBehaviour
    {
        public static bool Busy { get; private set; }
        public static Act4Transition Current { get; private set; }

        public const float FadeOut = 0.4f, Activate = 1.8f, FadeIn = 0.5f;

        float black;          // 0..1 黑场
        float page;           // 0..1 谱页
        float ink;            // 0..1 墨迹扩散
        string caption = "";
        string pageText = "";
        Texture2D pageTex;
        static Texture2D inkTex;
        GUIStyle capStyle, pageStyle;
        Font font;

        /// <summary>跨场景转场（第三幕 → 第四幕；第四幕 → 第五幕）。scene 不在 Build Settings 里时只播谱页，不加载。</summary>
        public static Act4Transition Enter(string scene, string caption = "民国三十年 · 四月二十八日 · 雨", string pageText = "")
        {
            var t = Create();
            t.StartCoroutine(t.RunEnter(scene, caption, pageText));
            return t;
        }

        /// <summary>场景内黑场：mid 在全黑时调用。</summary>
        public static Act4Transition Fade(string caption, Action mid, float hold = 1.2f)
        {
            var t = Create();
            t.StartCoroutine(t.RunFade(caption, mid, hold));
            return t;
        }

        /// <summary>进场时如果上一幕留下了转场物体，等它淡完；否则直接从黑淡入。</summary>
        public static void FadeInFromBlack(float seconds = 0.6f)
        {
            if (Current != null) return;
            var t = Create();
            t.black = 1f;
            t.StartCoroutine(t.RunFadeIn(seconds));
        }

        static Act4Transition Create()
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("A4_Transition");
            DontDestroyOnLoad(go);
            Current = go.AddComponent<Act4Transition>();
            Busy = true;
            return Current;
        }

        IEnumerator RunEnter(string scene, string cap, string text)
        {
            caption = cap; pageText = text;
            pageTex = Resources.Load<Texture2D>("A4_PageCard");
            AsyncOperation op = null;
            if (!string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene))
            {
                op = SceneManager.LoadSceneAsync(scene);
                op.allowSceneActivation = false;
            }
            float t = 0f;
            while (t < 2.4f)
            {
                t += Time.unscaledDeltaTime;
                // 0—0.4 黑场；0.4—0.6 全黑；0.6—1.8 谱页 + 墨迹；1.8 激活；1.8—2.4 淡出谱页
                black = Mathf.Clamp01(t / FadeOut);
                page = t < 0.6f ? 0f : t < 0.9f ? (t - 0.6f) / 0.3f : t < Activate ? 1f : Mathf.Clamp01(1f - (t - Activate) / 0.6f);
                ink = Mathf.Clamp01((t - 0.9f) / 0.9f);
                if (op != null && t >= Activate && !op.allowSceneActivation) op.allowSceneActivation = true;
                yield return null;
            }
            if (op != null) while (!op.isDone) yield return null;
            page = 0f;
            yield return RunFadeIn(FadeIn);
        }

        IEnumerator RunFade(string cap, Action mid, float hold)
        {
            caption = cap;
            float t = 0f;
            while (t < 0.4f) { t += Time.unscaledDeltaTime; black = Mathf.Clamp01(t / 0.4f); yield return null; }
            black = 1f;
            mid?.Invoke();
            yield return new WaitForSecondsRealtime(hold);
            yield return RunFadeIn(0.5f);
        }

        IEnumerator RunFadeIn(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; black = 1f - Mathf.Clamp01(t / seconds); yield return null; }
            black = 0f;
            Busy = false;
            Current = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Current == this) { Current = null; Busy = false; }
        }

        private void OnGUI()
        {
            GUI.depth = -100;
            if (black <= 0f && page <= 0f) return;
            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Songti SC", "SimSun", "Microsoft YaHei", "PingFang SC" }, 22);
                capStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 22, alignment = TextAnchor.MiddleCenter };
                capStyle.normal.textColor = new Color(0.91f, 0.86f, 0.78f);
                pageStyle = new GUIStyle(capStyle) { fontSize = 40, fontStyle = FontStyle.Bold };
                pageStyle.normal.textColor = new Color(0.12f, 0.1f, 0.09f);
            }
            var full = new Rect(0, 0, Screen.width, Screen.height);
            GUI.color = new Color(0, 0, 0, black);
            GUI.DrawTexture(full, Texture2D.whiteTexture);
            if (page > 0f)
            {
                float h = Screen.height * 0.82f;
                var r = new Rect((Screen.width - h) * 0.5f, (Screen.height - h) * 0.5f, h, h);
                GUI.color = new Color(1, 1, 1, page);
                if (pageTex != null) GUI.DrawTexture(r, pageTex, ScaleMode.ScaleToFit);
                else { GUI.color = new Color(0.91f, 0.86f, 0.78f, page); GUI.DrawTexture(r, Texture2D.whiteTexture); }
                if (ink > 0f)
                {
                    float s = h * (0.08f + 0.55f * ink);
                    GUI.color = new Color(0.05f, 0.045f, 0.04f, page * Mathf.Lerp(0.9f, 0.55f, ink));
                    GUI.DrawTexture(new Rect(r.center.x - s * 0.5f + h * 0.12f, r.center.y - s * 0.5f - h * 0.05f, s, s), InkTex());
                }
                if (!string.IsNullOrEmpty(pageText))
                {
                    GUI.color = new Color(1, 1, 1, page * ink);
                    GUI.Label(new Rect(r.x, r.y + h * 0.4f, h, 60), pageText, pageStyle);
                }
            }
            if (!string.IsNullOrEmpty(caption) && black > 0.6f)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Max(page, black) * 0.95f);
                GUI.Label(new Rect(0, Screen.height - 90, Screen.width, 40), caption, capStyle);
            }
            GUI.color = Color.white;
        }

        static Texture2D InkTex()
        {
            if (inkTex != null) return inkTex;
            const int N = 128;
            inkTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(1941);
            float[] lobes = new float[12];
            for (int i = 0; i < lobes.Length; i++) lobes[i] = 0.75f + 0.25f * (float)rnd.NextDouble();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float ang = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f) * lobes.Length;
                    int i0 = (int)ang % lobes.Length, i1 = (i0 + 1) % lobes.Length;
                    float edge = Mathf.Lerp(lobes[i0], lobes[i1], ang - Mathf.Floor(ang)) * 0.95f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / edge;
                    float a = Mathf.Clamp01((1f - d) * 4f);
                    inkTex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            inkTex.Apply();
            return inkTex;
        }
    }
}
