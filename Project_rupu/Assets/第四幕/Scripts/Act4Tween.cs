using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupu.Act4
{
    /// <summary>
    /// 第四幕的小补间器（砖滑出、匾掀起、门转、桶下放……）。由 Act4Director.Update 驱动；
    /// 编辑器探针里 Update 不跑，调用 SnapAll() 立刻把所有补间与延时回调按时间顺序走完。
    /// 起点在补间真正开始（延时结束）时才读取，所以可以串联。
    /// </summary>
    public class Act4Tween
    {
        class Item
        {
            public Transform t;
            public bool usePos, useRot, useScale;
            public Vector3 p1, s1; public Quaternion r1;
            public Vector3 p0, s0; public Quaternion r0;
            public float delay, dur, el;
            public bool started;
            public Action<float> custom;
            public Action done;
            public long order;
        }

        readonly List<Item> items = new List<Item>();
        long counter;

        public int Count => items.Count;

        Item Add(Item i) { i.order = counter++; items.Add(i); return i; }

        public void Move(Transform t, Vector3 worldPos, float dur, float delay = 0f, Action done = null)
        {
            if (t == null) { done?.Invoke(); return; }
            Add(new Item { t = t, usePos = true, p1 = worldPos, dur = dur, delay = delay, done = done });
        }

        public void Rotate(Transform t, Quaternion worldRot, float dur, float delay = 0f, Action done = null)
        {
            if (t == null) { done?.Invoke(); return; }
            Add(new Item { t = t, useRot = true, r1 = worldRot, dur = dur, delay = delay, done = done });
        }

        public void MoveRotate(Transform t, Vector3 worldPos, Quaternion worldRot, float dur, float delay = 0f, Action done = null)
        {
            if (t == null) { done?.Invoke(); return; }
            Add(new Item { t = t, usePos = true, useRot = true, p1 = worldPos, r1 = worldRot, dur = dur, delay = delay, done = done });
        }

        public void Scale(Transform t, Vector3 localScale, float dur, float delay = 0f, Action done = null)
        {
            if (t == null) { done?.Invoke(); return; }
            Add(new Item { t = t, useScale = true, s1 = localScale, dur = dur, delay = delay, done = done });
        }

        /// <summary>每帧回调 f(0..1)；结束时一定会以 f(1) 收尾。</summary>
        public void Custom(float dur, Action<float> f, float delay = 0f, Action done = null)
        {
            Add(new Item { custom = f, dur = dur, delay = delay, done = done });
        }

        public void After(float delay, Action a)
        {
            Add(new Item { dur = 0f, delay = delay, done = a });
        }

        void Begin(Item i)
        {
            i.started = true;
            if (i.t != null) { i.p0 = i.t.position; i.r0 = i.t.rotation; i.s0 = i.t.localScale; }
        }

        void Apply(Item i, float k)
        {
            float e = k * k * (3f - 2f * k);
            if (i.t != null)
            {
                if (i.usePos) i.t.position = Vector3.LerpUnclamped(i.p0, i.p1, e);
                if (i.useRot) i.t.rotation = Quaternion.SlerpUnclamped(i.r0, i.r1, e);
                if (i.useScale) i.t.localScale = Vector3.LerpUnclamped(i.s0, i.s1, e);
            }
            i.custom?.Invoke(k);
        }

        public void Tick(float dt)
        {
            for (int n = 0; n < items.Count; n++)
            {
                var i = items[n];
                if (i.delay > 0f) { i.delay -= dt; if (i.delay > 0f) continue; }
                if (!i.started) Begin(i);
                i.el += dt;
                float k = i.dur <= 0f ? 1f : Mathf.Clamp01(i.el / i.dur);
                Apply(i, k);
                if (k >= 1f)
                {
                    items.RemoveAt(n--);
                    i.done?.Invoke();
                }
            }
        }

        /// <summary>立刻按（剩余延时，加入顺序）走完全部补间，回调里新加的也一并走完。</summary>
        public void SnapAll()
        {
            for (int guard = 0; guard < 5000 && items.Count > 0; guard++)
            {
                Item best = items[0];
                foreach (var i in items)
                    if (i.delay < best.delay - 1e-4f || (Mathf.Abs(i.delay - best.delay) <= 1e-4f && i.order < best.order)) best = i;
                float d = Mathf.Max(0f, best.delay);
                foreach (var i in items) i.delay -= d;
                items.Remove(best);
                if (!best.started) Begin(best);
                Apply(best, 1f);
                best.done?.Invoke();
            }
        }

        public void Clear() => items.Clear();
    }
}
