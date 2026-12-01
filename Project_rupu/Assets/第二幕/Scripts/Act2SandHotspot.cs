using UnityEngine;

namespace Rupu.Act2
{
    /// <summary>
    /// 沙盘上的实体热区。玩家不是点菜单，而是把鼠标移到沙盘的城墙/敌台/水门/王宅上点下去。
    /// </summary>
    public class Act2SandHotspot : MonoBehaviour
    {
        public Act2Director director;
        public string decision;
        public int option;
        public string label;
        public Renderer targetRenderer;
        public Color normal = new Color(0.75f, 0.68f, 0.50f);
        public Color hover = new Color(1f, 0.82f, 0.30f);

        private bool hovered;

        private void Start()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            if (targetRenderer != null) targetRenderer.material.color = normal;
        }

        private void OnMouseEnter()
        {
            hovered = true;
            if (targetRenderer != null && director != null && director.IsSandMode)
                targetRenderer.material.color = hover;
        }

        private void OnMouseExit()
        {
            hovered = false;
            if (targetRenderer != null) targetRenderer.material.color = normal;
        }

        private void OnMouseDown()
        {
            if (director != null && director.IsSandMode) director.ChooseSand(decision, option);
        }

        private void OnGUI()
        {
            if (!hovered || director == null || !director.IsSandMode) return;
            Vector3 p = Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 0.4f) : Vector3.zero;
            if (p.z <= 0f) return;
            Rect r = new Rect(p.x - 80f, Screen.height - p.y - 40f, 160f, 28f);
            GUI.color = new Color(0.03f, 0.02f, 0.01f, 0.9f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 8f, r.y + 4f, 144f, 22f), label, GUI.skin.label);
        }
    }
}
