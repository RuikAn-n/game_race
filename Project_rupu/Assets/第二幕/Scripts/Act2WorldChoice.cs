using UnityEngine;

namespace Rupu.Act2
{
    /// <summary>场景里的实体选择：盐锅、田契、门洞、梁木、族约木牌、北门三个站位。
    /// 玩家必须走到它前面按 E，而不是在菜单里按 1/2/3。</summary>
    public class Act2WorldChoice : MonoBehaviour
    {
        public Act2Director director;
        public Act2Player player;
        public string choiceId;
        public int option;
        public string label = "选择";
        public string prompt = "按 E";
        public float radius = 2.2f;
        public GameObject marker;

        private bool inRange;
        private bool eWasDown;
        private GUIStyle style;
        private GUIStyle hint;

        private void Update()
        {
            if (director == null || player == null) return;
            if (!director.CanChoose(choiceId))
            {
                inRange = false;
                eWasDown = Input.GetKey(KeyCode.E);
                if (marker != null) marker.SetActive(false);
                return;
            }
            if (marker != null) marker.SetActive(true);
            inRange = Vector3.Distance(player.transform.position, transform.position) <= radius;
            if (!inRange)
            {
                eWasDown = Input.GetKey(KeyCode.E);
                return;
            }
            bool eDown = Input.GetKey(KeyCode.E);
            // 提示出现前已经按住 E 的，先要求松手；防止上一段刚结束就被下一段吞掉。
            if (eDown && !eWasDown) director.Choose(choiceId, option);
            eWasDown = eDown;
        }

        private void OnGUI()
        {
            if (!inRange || director == null || !director.CanChoose(choiceId)) return;
            if (style == null)
            {
                Font font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
                style = new GUIStyle(GUI.skin.label);
                style.font = font;
                style.fontSize = 18;
                style.fontStyle = FontStyle.Bold;
                style.normal.textColor = new Color(0.98f, 0.9f, 0.7f);
                hint = new GUIStyle(style);
                hint.fontSize = 15;
                hint.fontStyle = FontStyle.Normal;
                hint.normal.textColor = new Color(0.86f, 0.82f, 0.68f);
            }
            Rect r = new Rect(Screen.width - 366f, Screen.height - 100f, 340f, 62f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.76f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 12f, r.y + 6f, 316f, 24f), label, style);
            GUI.Label(new Rect(r.x + 12f, r.y + 32f, 316f, 22f), prompt, hint);
        }
    }
}
