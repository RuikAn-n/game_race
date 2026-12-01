using System.Collections.Generic;
using UnityEngine;

namespace Rupu.Act4
{
    /// <summary>
    /// 三个藏点（夹墙 / 井 / 匾后）的共用基类：挂在 ENV_Hide_* 的根上。
    /// 每条线是一串不同的操作（策划案 §4 D/E/F），基类只管：按名字找子物体、谱包（油布包好的樟木匣）放进藏点、
    /// 搜祠后的「回看」与失败时的「提前转移」。子类在 OnStep / OnHold / OnComplete 里做各自的实物反馈。
    /// </summary>
    public abstract class Act4HidePoint : MonoBehaviour
    {
        public string route = "wall";
        public int pagesLost = 2;
        public Transform hideAnchor;
        public GameObject marker;       // PROP_A4_HideMarker（选定后出现）

        protected Act4Director d;
        readonly Dictionary<string, Transform> cache = new Dictionary<string, Transform>();

        public virtual void Bind(Act4Director director)
        {
            d = director;
            if (hideAnchor == null) hideAnchor = Find("ANCHOR_Hide");
            if (marker != null) marker.SetActive(false);
        }

        public Transform Find(string n)
        {
            if (cache.TryGetValue(n, out var t) && t != null) return t;
            t = Act4Util.FindDeep(transform, n);
            cache[n] = t;
            return t;
        }

        /// <summary>选定这个藏点时调用（C3）。</summary>
        public virtual void OnChosen()
        {
            if (marker != null) marker.SetActive(true);
        }

        public virtual void OnStep(Act4Interactable it, int step) { }
        public virtual void OnHold(Act4Interactable it, float t) { }
        public abstract void OnComplete(Act4Interactable it);

        /// <summary>回看 / 提前转移时王砚站的位置（藏点的 ANCHOR_Use，在地面上）。</summary>
        public virtual Vector3 CheckPosition
        {
            get { var u = Find("ANCHOR_Use"); return u != null ? u.position + Vector3.up * 0.3f : HidePosition; }
        }

        /// <summary>藏点里谱包的位置。</summary>
        public virtual Vector3 HidePosition => hideAnchor != null ? hideAnchor.position : transform.position;

        /// <summary>谱包放进藏点：从王砚手上滑到 ANCHOR_Hide，可附加旋转（匾后侧放）。</summary>
        protected void PlaceBundle(Transform target, Quaternion extraRot, float dur = 0.8f)
        {
            if (target == null) return;
            d.DropBundle(target.position, target.rotation * extraRot, dur, target);
        }

        protected void Dust(Transform at)
        {
            d.PlayVfx("PF_VFX_A4_PaperDust", at != null ? at.position : transform.position);
        }
    }

    public static class Act4Util
    {
        public static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        public static void SetActive(Transform root, string name, bool on)
        {
            var t = FindDeep(root, name);
            if (t != null) t.gameObject.SetActive(on);
        }

        /// <summary>Delta 旋转：把 obj 从 from 锚点的朝向转到 to 锚点的朝向（FBX 里网格与空物体的轴向偏差会抵消）。</summary>
        public static Quaternion Delta(Transform from, Transform to, Quaternion current)
        {
            return to.rotation * Quaternion.Inverse(from.rotation) * current;
        }
    }
}
