using UnityEngine;

namespace Rupu.Act4
{
    /// <summary>
    /// 匾后（F1—F4）：竹梯从西墙搬到匾下（ANCHOR_Ladder_Stored → Placed）→ 上梯（脚本攀爬，每 48 帧上 0.6 m）托匾、
    /// 匾绕上沿铰链掀起 → 谱包侧放进匾后槽 → 匾落回、落钉、扫灰、下梯、梯子搬回原处。
    /// </summary>
    public class Act4HidePlaque : Act4HidePoint
    {
        public float liftAngle = 28f;
        Transform plaque, lift, ladder, ladderStored, ladderPlaced, bottom, top;
        Quaternion plaqueHome;
        float liftSign = 1f;

        public override void Bind(Act4Director director)
        {
            base.Bind(director);
            plaque = Find("Plaque"); lift = Find("INT_Plaque_Lift"); ladder = Find("Ladder");
            ladderStored = Find("ANCHOR_Ladder_Stored"); ladderPlaced = Find("ANCHOR_Ladder_Placed");
            bottom = Find("ANCHOR_Ladder_Bottom"); top = Find("ANCHOR_Climb_Top");
            if (plaque != null)
            {
                plaqueHome = plaque.rotation;
                // 托举点（匾下沿）掀起后应朝梯子一侧（离墙）移动：试一下两个方向，取让托举点离牌位墙更远的那个
                if (lift != null && bottom != null)
                {
                    Vector3 pivot = plaque.position;
                    Vector3 a = Quaternion.AngleAxis(liftAngle, plaque.right) * (lift.position - pivot);
                    Vector3 b = Quaternion.AngleAxis(-liftAngle, plaque.right) * (lift.position - pivot);
                    float da = Vector3.Distance(pivot + a, bottom.position), db = Vector3.Distance(pivot + b, bottom.position);
                    liftSign = da < db ? 1f : -1f;
                }
            }
            // F1 之前梯子靠在正厅西侧墙（建模说明：把 Ladder 的位置 + 旋转设成 ANCHOR_Ladder_Stored）
            if (ladder != null && ladderStored != null && ladderPlaced != null)
            {
                ladder.rotation = Act4Util.Delta(ladderPlaced, ladderStored, ladder.rotation);
                ladder.position = ladderStored.position;
            }
        }

        Quaternion Lifted => Quaternion.AngleAxis(liftSign * liftAngle, plaque.right) * plaqueHome;

        public override void OnComplete(Act4Interactable it)
        {
            switch (it.id)
            {
                case "F1":
                    if (ladder != null && ladderPlaced != null)
                        d.Tween.MoveRotate(ladder, ladderPlaced.position, Act4Util.Delta(ladderStored, ladderPlaced, ladder.rotation), 1.4f, 0.2f);
                    break;
                case "F2":
                    if (bottom != null && top != null)
                        d.ScriptedClimb(bottom.position, top.position, false, () =>
                        {
                            d.PlayerGesture("A4_LiftPlaque", 2f);
                            if (plaque != null) d.Tween.Rotate(plaque, Lifted, 0.9f, 0.5f, () => Dust(Find("FX_Dust")));
                        });
                    break;
                case "F3":
                    PlaceBundle(hideAnchor, Quaternion.Euler(0f, 0f, 90f));
                    break;
                case "F4":
                    if (plaque != null) d.Tween.Rotate(plaque, plaqueHome, 0.9f, 0.5f, () => Dust(Find("FX_Dust")));
                    d.Tween.After(1.6f, () =>
                    {
                        if (bottom != null && top != null)
                            d.ScriptedClimb(top.position, bottom.position, true, () =>
                            {
                                d.EndScripted(bottom.position + Vector3.forward * 0.4f);
                                if (ladder != null && ladderStored != null)
                                    d.Tween.MoveRotate(ladder, ladderStored.position, Act4Util.Delta(ladderPlaced, ladderStored, ladder.rotation), 1.4f, 0.3f);
                            });
                    });
                    break;
            }
        }

        public bool PlaqueLifted => plaque != null && Quaternion.Angle(plaque.rotation, plaqueHome) > liftAngle * 0.5f;
        public bool LadderPlaced => ladder != null && ladderPlaced != null && Vector3.Distance(ladder.position, ladderPlaced.position) < 0.05f;
        public bool LadderStored => ladder != null && ladderStored != null && Vector3.Distance(ladder.position, ladderStored.position) < 0.05f;
    }
}
