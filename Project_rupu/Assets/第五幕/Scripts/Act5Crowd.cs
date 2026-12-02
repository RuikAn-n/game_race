using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupu.Act5
{
    /// <summary>
    /// 巡游队伍（建模方案 §6 Act5Crowd，文化细化 §2.5 / §7.4）：队伍真的沿主街走，不是背景贴片。
    ///   path = 主街中线折线（东 → 西）；head = 队首走过的距离（m）。每个成员按 back（在队首后多少米）+ side（左右偏移）
    ///   站到折线上，朝前进方向；march 为空时由 Act1ClanActor 按位移自动播走路，否则 Hold 该循环（举旗走、舞龙、边走边敲锣……）。
    ///   龙灯各节（Head / Seg_01..08 / Tail / Pearl）也是成员（isPart），沿路摆出 S 形并随鼓点上下起伏。
    ///   stops：走到某个距离时停下并回调（路祭点），导演 Resume() 后继续；end：走到尽头回调。
    /// 由 Act5Director.Update 驱动；探针里用 SnapTo 直接跳到某个距离。
    /// </summary>
    public class Act5Crowd : MonoBehaviour
    {
        public class Member
        {
            public Transform t;
            public float back, side;
            public string march = "";
            public string idle = "";
            public bool isPart;
            public float lift;          // 龙灯节抬起的高度（起龙后 0.9 m）
            public float phase;
        }

        public Vector3[] path = new Vector3[0];
        public float speed = 1.5f;
        public float head;
        public bool moving;
        public readonly List<Member> members = new List<Member>();
        readonly List<KeyValuePair<float, Action>> stops = new List<KeyValuePair<float, Action>>();
        Action onEnd;
        float time;

        public float Length
        {
            get
            {
                float L = 0f;
                for (int i = 1; i < path.Length; i++) L += Vector3.Distance(path[i - 1], path[i]);
                return L;
            }
        }

        public Member Add(Transform t, float back, float side, string march = "", string idle = "", bool isPart = false)
        {
            if (t == null) return null;
            var m = new Member { t = t, back = back, side = side, march = march ?? "", idle = idle ?? "", isPart = isPart, phase = back * 0.6f };
            members.Add(m);
            return m;
        }

        public void Stop(float at, Action a) => stops.Add(new KeyValuePair<float, Action>(at, a));
        public void OnEnd(Action a) => onEnd = a;

        public void Begin(float fromHead = 0f)
        {
            head = fromHead;
            moving = true;
            foreach (var m in members) SetMarch(m, true);
        }

        public void Resume()
        {
            moving = true;
            foreach (var m in members) SetMarch(m, true);
        }

        public void Halt()
        {
            moving = false;
            foreach (var m in members) SetMarch(m, false);
        }

        void SetMarch(Member m, bool marching)
        {
            if (m.isPart || m.t == null) return;
            var a = m.t.GetComponent<Act1ClanActor>();
            if (a == null) return;
            string s = marching ? m.march : m.idle;
            if (string.IsNullOrEmpty(s)) a.Release(); else a.Hold(s);
        }

        /// <summary>折线上距离 d 处的位置与前进方向。</summary>
        public Vector3 At(float d, out Vector3 dir)
        {
            dir = Vector3.forward;
            if (path.Length == 0) return Vector3.zero;
            if (path.Length == 1) return path[0];
            d = Mathf.Max(0f, d);
            for (int i = 1; i < path.Length; i++)
            {
                float L = Vector3.Distance(path[i - 1], path[i]);
                dir = (path[i] - path[i - 1]).normalized;
                if (d <= L || i == path.Length - 1)
                {
                    float u = L > 1e-4f ? Mathf.Clamp01(d / L) : 0f;
                    if (d > L) return path[i] + dir * (d - L);
                    return Vector3.Lerp(path[i - 1], path[i], u);
                }
                d -= L;
            }
            return path[path.Length - 1];
        }

        public void Tick(float dt)
        {
            time += dt;
            if (moving)
            {
                float next = head + speed * dt;
                for (int i = 0; i < stops.Count; i++)
                {
                    if (stops[i].Key > head && stops[i].Key <= next)
                    {
                        next = stops[i].Key;
                        var cb = stops[i].Value;
                        stops.RemoveAt(i);
                        head = next;
                        Place(time);
                        Halt();
                        cb?.Invoke();
                        return;
                    }
                }
                head = next;
                if (head >= Length)
                {
                    head = Length;
                    Place(time);
                    Halt();
                    var e = onEnd; onEnd = null;
                    e?.Invoke();
                    return;
                }
            }
            Place(time);
        }

        /// <summary>探针：直接跳到 d（触发途中的停点回调）。</summary>
        public void SnapTo(float d)
        {
            while (stops.Count > 0 && stops[0].Key <= d)
            {
                head = stops[0].Key;
                var cb = stops[0].Value;
                stops.RemoveAt(0);
                Place(time);
                Halt();
                cb?.Invoke();
                if (!moving) return;
            }
            head = Mathf.Min(d, Length);
            Place(time);
            if (head >= Length)
            {
                Halt();
                var e = onEnd; onEnd = null;
                e?.Invoke();
            }
        }

        public void Place(float t)
        {
            foreach (var m in members)
            {
                if (m.t == null) continue;
                Vector3 p = At(head - m.back, out var dir);
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                float side = m.side;
                if (m.isPart) side += moving ? Mathf.Sin(t * 2.4f - m.phase) * 0.9f : 0f;     // 龙身 S 形摆动
                p += right * side;
                if (m.isPart)
                {
                    p.y += m.lift + (m.lift > 0f ? Mathf.Sin(t * 4.2f - m.phase) * 0.18f : 0f);
                    m.t.position = p;
                    m.t.rotation = Quaternion.LookRotation(dir, Vector3.up);                       // 龙灯资产龙头朝本地 +Z（Blender -Y = 团结 +Z）
                }
                else
                {
                    m.t.position = p;
                    if (!moving) m.t.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }
            }
        }
    }
}
