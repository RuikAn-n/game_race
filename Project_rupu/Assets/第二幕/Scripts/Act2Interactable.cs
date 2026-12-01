using UnityEngine;

namespace Rupu.Act2
{
    public class Act2Interactable : MonoBehaviour
    {
        public string id;
        public string label = "互动";
        public string prompt = "按住 E";
        public float radius = 3f;
        public float holdDuration = 1.2f;
        public Act2Player player;
        public Act2Director director;

        private float progress;
        private bool inRange;
        private bool holding;
        private bool consumed;
        private GUIStyle labelStyle;
        private GUIStyle hintStyle;
        private Font font;

        private void Start()
        {
            if (player == null) player = FindObjectOfType<Act2Player>();
            if (director == null) director = FindObjectOfType<Act2Director>();
        }

        private void Update()
        {
            if (consumed || player == null || director == null) return;
            if (director.BlocksMovement || !director.CanInteract(id))
            {
                progress = 0f;
                inRange = false;
                holding = false;
                return;
            }
            inRange = Vector3.Distance(player.transform.position, transform.position) <= radius;
            if (!inRange) { progress = 0f; holding = false; return; }
            if (!holding)
            {
                // 只认提示出现后的第一次按下，避免上一段对话/互动按住 E 直接触发下一段。
                if (!Input.GetKeyDown(KeyCode.E)) return;
                holding = true;
                progress = 0f;
            }
            if (Input.GetKey(KeyCode.E))
            {
                progress += Time.deltaTime;
                if (progress >= holdDuration)
                {
                    progress = 0f;
                    holding = false;
                    if (director.CompleteInteraction(id) && id != "night") consumed = true;
                }
            }
            else
            {
                holding = false;
                progress = Mathf.Max(0f, progress - Time.deltaTime * 2f);
            }
        }

        private void OnGUI()
        {
            if (consumed || director == null || director.BlocksMovement || !director.CanInteract(id)) return;
            if (!inRange) return;
            if (labelStyle == null)
            {
                font = font != null ? font : Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.font = font;
                labelStyle.fontSize = 18;
                labelStyle.fontStyle = FontStyle.Bold;
                labelStyle.normal.textColor = new Color(0.96f, 0.9f, 0.76f);
                hintStyle = new GUIStyle(labelStyle);
                hintStyle.fontSize = 15;
                hintStyle.fontStyle = FontStyle.Normal;
                hintStyle.normal.textColor = new Color(0.82f, 0.78f, 0.68f);
            }

            Rect panel = new Rect(Screen.width / 2f - 190f, Screen.height - 132f, 380f, 76f);
            GUI.color = new Color(0.04f, 0.03f, 0.02f, 0.84f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, 356f, 24f), label, labelStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 34f, 356f, 22f), prompt, hintStyle);
            float fill = holdDuration > 0f ? Mathf.Clamp01(progress / holdDuration) : 0f;
            GUI.color = new Color(0.85f, 0.68f, 0.28f);
            GUI.DrawTexture(new Rect(panel.x + 12f, panel.y + 62f, 356f * fill, 5f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
