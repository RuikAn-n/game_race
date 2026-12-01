using UnityEngine;

namespace Rupu.Act4
{
    /// <summary>
    /// 井（E1—E5）：取下立柱上的井绳盘 → 谱包挂进吊桶（ANCHOR_Bucket_Case）→ 按住 E 摇辘轳，桶随进度下放、
    /// 井绳拉长、辘轳转动 → 下井（脚本攀爬，A4_ClimbLadderLoop），把桶挂上水面上的暗钩 → 盖板、压石、做旧。
    /// </summary>
    public class Act4HideWell : Act4HidePoint
    {
        Transform windlass, bucket, rope, ropeCoil, hook, lid, lidClosed, lidStored, stone, stonePlaced, climbTop, climbBottom, use;
        Vector3 bucketStart, ropeScale0;
        Quaternion windlassRot0;
        float lowered;   // 0..1 下放进度
        int ropeAxis = 1;
        float ropeLen = 0.5f;

        public override void Bind(Act4Director director)
        {
            base.Bind(director);
            windlass = Find("Windlass"); bucket = Find("Bucket"); rope = Find("Rope"); ropeCoil = Find("INT_Rope");
            hook = Find("ANCHOR_Hook"); lid = Find("INT_Lid"); lidClosed = Find("ANCHOR_Lid_Closed"); lidStored = Find("ANCHOR_Lid_Stored");
            stone = Find("Lid_Stone"); stonePlaced = Find("ANCHOR_LidStone_Placed");
            climbTop = Find("ANCHOR_Climb_Down_Top"); climbBottom = Find("ANCHOR_Climb_Down_Bottom"); use = Find("ANCHOR_Use");
            if (bucket != null) bucketStart = bucket.position;
            if (windlass != null) windlassRot0 = windlass.localRotation;
            if (rope != null)
            {
                ropeScale0 = rope.localScale;
                // 找出与世界 +Y 最接近的本地轴，下放时只拉长这一轴
                float best = -1f;
                for (int a = 0; a < 3; a++)
                {
                    Vector3 ax = a == 0 ? rope.right : a == 1 ? rope.up : rope.forward;
                    float dot = Mathf.Abs(Vector3.Dot(ax, Vector3.up));
                    if (dot > best) { best = dot; ropeAxis = a; }
                }
                var r = rope.GetComponent<Renderer>();
                if (r != null) ropeLen = Mathf.Max(0.1f, r.bounds.size.y);
            }
        }

        public override Vector3 HidePosition => bucket != null ? bucket.position : base.HidePosition;

        float BucketDrop => hook != null ? Mathf.Max(0.3f, bucketStart.y - (hook.position.y - 0.12f)) : 1.4f;

        void SetLowered(float t)
        {
            lowered = Mathf.Clamp01(t);
            float drop = BucketDrop * lowered;
            if (bucket != null) bucket.position = bucketStart + Vector3.down * drop;
            if (rope != null)
            {
                rope.position = RopeOrigin0() + Vector3.down * drop;
                Vector3 s = ropeScale0;
                float k = (ropeLen + drop) / ropeLen;
                if (ropeAxis == 0) s.x *= k; else if (ropeAxis == 1) s.y *= k; else s.z *= k;
                rope.localScale = s;
            }
            if (windlass != null) windlass.localRotation = windlassRot0 * Quaternion.Euler(lowered * 900f, 0f, 0f);
        }

        Vector3 ropeOrigin0; bool ropeOriginSet;
        Vector3 RopeOrigin0()
        {
            if (!ropeOriginSet && rope != null) { ropeOrigin0 = rope.position; ropeOriginSet = true; }
            return ropeOrigin0;
        }

        public override void OnHold(Act4Interactable it, float t)
        {
            if (it.id == "E3") { RopeOrigin0(); SetLowered(Mathf.Max(lowered, t)); }
        }

        public override void OnStep(Act4Interactable it, int step)
        {
            if (it.id != "E5") return;
            if (step == 1 && lid != null && lidClosed != null && lidStored != null)
                d.Tween.MoveRotate(lid, lidClosed.position, Act4Util.Delta(lidStored, lidClosed, lid.rotation), 0.9f, 0.3f);
            else if (step == 2 && stone != null && stonePlaced != null)
                d.Tween.Move(stone, stonePlaced.position, 0.7f, 0.3f);
            else if (step == 3)
                d.PlayVfx("PF_VFX_A4_PaperDust", use != null ? use.position + Vector3.up * 0.2f : transform.position);
        }

        public override void OnComplete(Act4Interactable it)
        {
            switch (it.id)
            {
                case "E1":
                    if (ropeCoil != null) d.Tween.Scale(ropeCoil, Vector3.zero, 0.5f, 0.6f, () => ropeCoil.gameObject.SetActive(false));
                    break;
                case "E2":
                    {
                        var slot = Find("ANCHOR_Bucket_Case");
                        if (slot != null) d.DropBundle(slot.position + Vector3.up * 0.05f, slot.rotation, 0.7f, bucket);
                        break;
                    }
                case "E3":
                    RopeOrigin0();
                    SetLowered(1f);
                    break;
                case "E4":
                    if (climbTop != null && climbBottom != null)
                    {
                        var startPos = climbTop.position; var endPos = climbBottom.position + Vector3.up * 0.25f;
                        d.ScriptedClimb(startPos, endPos, false, () =>
                        {
                            // 把桶挂上暗钩（桶背铁钩贴井壁），再爬回井口
                            if (bucket != null && hook != null)
                                d.Tween.Move(bucket, hook.position + (transform.position - hook.position).normalized * 0.16f + Vector3.down * 0.18f, 0.8f);
                            if (rope != null) d.Tween.Scale(rope, ropeScale0, 0.6f, 0.4f, () => rope.gameObject.SetActive(false));
                            d.Tween.After(1.0f, () => d.ScriptedClimb(endPos, startPos, true, () =>
                                d.EndScripted(use != null ? use.position : startPos + Vector3.forward * 1.2f)));
                        });
                    }
                    break;
            }
        }

        public float Lowered => lowered;
        public bool LidClosed => lid != null && lidClosed != null && Vector3.Distance(lid.position, lidClosed.position) < 0.05f;
        public bool BundleInBucket => d != null && d.Bundle != null && bucket != null && d.Bundle.parent == bucket;
    }
}
