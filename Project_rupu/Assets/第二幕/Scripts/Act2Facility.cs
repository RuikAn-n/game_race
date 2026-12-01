using UnityEngine;

namespace Rupu.Act2
{
    /// <summary>
    /// 第二幕的“第三幕设施”建设点。玩家可选择建或不建；建了会写进 Act2State，
    /// 第三幕通过 Act2ToAct3Legacy 读取。
    /// </summary>
    public class Act2Facility : MonoBehaviour
    {
        public string id;
        public string label = "设施";
        public string detail = "";
        public int silverCost = 150;
        public int woodCost = 1;
        public int stoneCost = 0;
        public Act2Player player;
        public Act2Director director;

        private bool inRange;
        private bool eWasDown;
        private bool built;
        private GUIStyle style;
        private GUIStyle hint;

        private void Start()
        {
            if (player == null) player = FindObjectOfType<Act2Player>();
            if (director == null) director = FindObjectOfType<Act2Director>();
            built = director != null && director.FacilityBuilt(id);
        }

        private void Update()
        {
            if (built || director == null || player == null) return;
            if (!director.CanBuildFacility(id, silverCost, woodCost, stoneCost))
            {
                inRange = false;
                eWasDown = Input.GetKey(KeyCode.E);
                return;
            }
            inRange = Vector3.Distance(player.transform.position, transform.position) <= 2.6f;
            bool eDown = Input.GetKey(KeyCode.E);
            if (inRange && eDown && !eWasDown)
            {
                if (director.BuildFacility(id, silverCost, woodCost, stoneCost))
                    built = true;
            }
            eWasDown = eDown;
        }

        private void OnGUI()
        {
            if (built || director == null || !inRange || !director.CanBuildFacility(id, silverCost, woodCost, stoneCost)) return;
            if (style == null)
            {
                Font font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
                style = new GUIStyle(GUI.skin.label);
                style.font = font;
                style.fontSize = 18;
                style.fontStyle = FontStyle.Bold;
                style.normal.textColor = new Color(0.96f, 0.9f, 0.76f);
                hint = new GUIStyle(style);
                hint.fontSize = 15;
                hint.fontStyle = FontStyle.Normal;
                hint.normal.textColor = new Color(0.82f, 0.78f, 0.68f);
            }
            Rect panel = new Rect(Screen.width / 2f - 210f, Screen.height - 142f, 420f, 86f);
            GUI.color = new Color(0.04f, 0.03f, 0.02f, 0.86f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, 396f, 24f), label, style);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 32f, 396f, 22f), detail, hint);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 56f, 396f, 22f), "按 E 建设（一次性）", hint);
        }
    }
}
