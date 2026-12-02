using UnityEngine;
using Rupu.Act4;

namespace Rupu.Act5
{
    /// <summary>
    /// 第五幕互动点（数据 + 进度），输入统一由 Act5Director 处理（同第四幕）：
    ///   Press = 按 E；Hold = 按住 E 到进度满（松手会退）；Sequence = 连按 E（steps 步，每步一个实物反馈）。
    /// 位置 = 本物体；stand（可空）= 做动作时王砚被放到的位置，朝向 look（可空 = 本物体）。
    /// hint 是一行文化说明，只在靠近时显示，完成后停在右上角，不弹窗。
    /// </summary>
    public class Act5Interactable : MonoBehaviour
    {
        public string id = "A1";
        public string group = "A";
        public string label = "互动";
        [TextArea] public string hint = "";
        public string flag = "";
        public Act4InputMode mode = Act4InputMode.Press;
        public int steps = 1;
        public float holdSeconds = 1.2f;
        public float radius = 1.8f;
        public float verticalReach = 2.4f;
        public Transform stand;
        public Transform look;
        public string clip = "";
        public float clipSeconds = 1.5f;
        public bool optional;
        public string npc = "";
        public GameObject ring;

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
            Gizmos.DrawWireSphere(transform.position, 0.15f);
            if (stand != null) Gizmos.DrawLine(transform.position, stand.position);
        }
    }
}
