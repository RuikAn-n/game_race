using UnityEngine;

namespace Rupu.Act4
{
    public enum Act4InputMode { Press, Hold, Sequence }

    /// <summary>
    /// 第四幕互动点（数据 + 进度）。输入统一由 Act4Director 处理：
    ///   Press = 按 E；Hold = 按住 E 到进度满（松手会退）；Sequence = 按顺序连按 E（steps 步，每步一个实物反馈）。
    /// 位置 = 本物体；站位 stand（可空）= 做动作时王砚被放到的位置，并朝向 look（可空 = 本物体）。
    /// 一行行话 hint 只在靠近时显示，不弹窗、不打断操作。
    /// </summary>
    public class Act4Interactable : MonoBehaviour
    {
        public string id = "A1";            // A1..H6；散页 H2 由 12 个 H2_01..H2_12 组成
        public string group = "A";          // A..H，或 T（提前转移，分支事件，不计入 40 点）
        public string label = "互动";
        [TextArea] public string hint = "";  // 行话一行
        public string flag = "";
        public Act4InputMode mode = Act4InputMode.Press;
        public int steps = 1;
        public float holdSeconds = 1.2f;
        public float radius = 1.7f;
        public float verticalReach = 2.4f;
        public Transform stand;
        public Transform look;
        public string clip = "";
        public float clipSeconds = 1.5f;
        public bool optional;
        public string route = "";            // wall / well / plaque（只对 D/E/F 线）
        public GameObject ring;              // 高亮环（破祠的 NOCOL_HL_*），完成后隐藏

        [System.NonSerialized] public int step;
        [System.NonSerialized] public float hold;
        [System.NonSerialized] public bool completed;

        public Vector3 LookPoint => look != null ? look.position : transform.position;

        public string PromptVerb
        {
            get
            {
                switch (mode)
                {
                    case Act4InputMode.Hold: return "按住 E";
                    case Act4InputMode.Sequence: return "连按 E（" + step + "/" + steps + "）";
                    default: return "按 E";
                }
            }
        }

        public void ResetProgress()
        {
            step = 0; hold = 0f; completed = false;
            if (ring != null) ring.SetActive(true);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = optional ? new Color(0.5f, 0.8f, 0.9f) : new Color(0.9f, 0.7f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, 0.12f);
            if (stand != null) Gizmos.DrawLine(transform.position, stand.position);
        }
    }
}
