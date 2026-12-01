using UnityEngine;

namespace Rupu.Act4
{
    /// <summary>
    /// 夹墙（D1—D4）：推开条案 → 按 01→05 抽五块松砖（每块沿正面滑出 0.3 m，再落到左手边的砖堆）→
    /// 谱包匣口朝里放进墙洞 → 05→01 反序回砖、抹灰撒灰 → 条案推回原位挡住。
    /// </summary>
    public class Act4HideWall : Act4HidePoint
    {
        public GameObject brickPile;      // PROP_A4_BrickPile（Brick_01..05 先隐藏）
        Transform table, tablePushed, tableHome;
        readonly Transform[] bricks = new Transform[5];
        readonly Vector3[] brickHome = new Vector3[5];
        readonly Transform[] pile = new Transform[5];

        public override void Bind(Act4Director director)
        {
            base.Bind(director);
            table = Find("INT_Table");
            tablePushed = Find("ANCHOR_Table_Pushed");
            tableHome = Find("ANCHOR_Table");
            for (int i = 0; i < 5; i++)
            {
                bricks[i] = Find("INT_Brick_0" + (i + 1));
                if (bricks[i] != null) brickHome[i] = bricks[i].position;
                pile[i] = brickPile != null ? Act4Util.FindDeep(brickPile.transform, "Brick_0" + (i + 1)) : null;
                if (pile[i] != null) pile[i].gameObject.SetActive(false);
            }
        }

        public override void OnStep(Act4Interactable it, int step)
        {
            int k = step - 1;
            if (it.id == "D2" && k >= 0 && k < 5)
            {
                var b = bricks[k];
                var outA = Find("ANCHOR_Brick_0" + step + "_Out");
                if (b == null) return;
                d.Tween.Move(b, outA != null ? outA.position : b.position - b.forward * 0.3f, 0.45f, 0.35f, () =>
                {
                    Dust(Find("FX_Dust"));
                    d.Tween.After(0.45f, () =>
                    {
                        b.gameObject.SetActive(false);
                        if (pile[k] != null) pile[k].gameObject.SetActive(true);
                    });
                });
            }
            else if (it.id == "D4" && k >= 0 && k < 5)
            {
                int n = 4 - k;      // 05 → 01
                var b = bricks[n];
                if (b == null) return;
                if (pile[n] != null) pile[n].gameObject.SetActive(false);
                b.gameObject.SetActive(true);
                d.Tween.Move(b, brickHome[n], 0.45f, 0.4f, () => Dust(Find("FX_Dust")));
            }
        }

        public override void OnComplete(Act4Interactable it)
        {
            switch (it.id)
            {
                case "D1":
                    if (table != null && tablePushed != null) d.Tween.Move(table, tablePushed.position, 1.2f, 0.2f);
                    break;
                case "D3":
                    PlaceBundle(hideAnchor, Quaternion.identity);
                    break;
                case "D4":
                    // 抹灰撒灰 + 条案推回原位挡住墙洞
                    d.PlayVfx("PF_VFX_A4_PaperDust", Find("FX_Dust").position);
                    if (table != null && tableHome != null) d.Tween.Move(table, tableHome.position, 1.2f, 0.8f);
                    break;
            }
        }

        public bool BrickOut(int i) => bricks[i] != null && !bricks[i].gameObject.activeSelf;
        public float BrickOffset(int i) => bricks[i] != null ? Vector3.Distance(bricks[i].position, brickHome[i]) : -1f;
        public float TableOffset => table != null && tableHome != null ? Vector3.Distance(table.position, tableHome.position) : -1f;
    }
}
