"""
《入谱》第四幕 · 1941 藏谱 · 藏点 / 破祠 / 散页改造 + 祠堂第四幕陈设（Docs/入谱_第四幕_建模与场景方案_v1.md §1.2 / §2.2）
（Blender bpy；由 build_yongchang.py 在 rupu_a4_props 之后导入。recipes() 里同名配方覆盖原配方 = 「包装配方」：
  先调用原配方（rupu_act45 不改源码），再拆件 / 加互动件 / 加锚点）

包装的已有资产（原有子物体、锚点、原点全部保留，只增不删；ENV_Hide_Wall 的 Brick_Loose 拆成五块）：
  ENV_Hide_Wall          Brick_Loose → INT_Brick_01..05（一行一块，枢轴在正面中点，沿 -Y 抽 0.3 m）+ INT_Table 供桌（D1 推开）
  ENV_Hide_Well          INT_Rope 井绳盘（E1）、ANCHOR_Bucket_Case 桶内谱匣挂点（E2，挂在 Bucket 下）、INT_Footholds 井壁脚窝 +
                         COL_Footholds 踏步碰撞（E4）、Hook + ANCHOR_Hook 井壁暗钩（E4）、INT_Lid 井盖 + Lid_Stone 压石（E5）
  ENV_Hide_Plaque        INT_Plaque_Lift 托匾点（挂在 Plaque 下，F2）、COL_Ladder 梯子攀爬碰撞（挂在 Ladder 下）、
                         ANCHOR_Ladder_Bottom / ANCHOR_Climb_Top（已有）/ ANCHOR_Ladder_Stored / ANCHOR_Ladder_Placed（F1）
  PROP_ScatteredPages    每页加 ANCHOR_Pick_NN（托起点）+ PAGEID_<页号> 空物体（可读页 ID），page_id 等写进自定义属性
  ENV_Shrine_Ruin_1941   NOCOL_HL_Page_01..12 搜页高亮环、NOCOL_HL_Photo / NOCOL_HL_Letter、ANCHOR_search_letter、
                         ANCHOR_A4_RuinDesk、FX_SnowFall_2、FX_Ash_01..03
新资产：
  ENV_A4_HallSet         放进 BLD_INT_AncestralHall 同原点同坐标的第四幕陈设：天井盆架、偏厅（西廊）书案 + 毛毡 + 屏风、
                         香盒、正门两扇门 INT_Door_L/R + 门闩 INT_DoorBar、天井竹筐 INT_Basket、东廊柴堆（躲藏遮挡）+ 全部 ANCHOR_A4_*

坐标约定见 Docs/act4_env.md（或本文件 HALL_PLACEMENT）：资产局部 = Blender (X, Y, Z)，团结 = (-X, Z, -Y)，团结 yaw = -Blender rz。

单独运行（不导出，按当前配方生成后把锚点写成 JSON）：
  Blender -b --factory-startup -P Tools/blender/rupu_a4_env.py -- --anchors Data/act4_anchors.json
"""
import json
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import rupu_kit as K           # noqa: E402
import rupu_act45 as A45       # noqa: E402

K.PALETTE.update({
    "M_A4E_Felt": "#3f4a44", "M_A4E_Wood": "#6b5039", "M_A4E_WoodDark": "#3e2f24", "M_A4E_Lacquer": "#6e352a",
    "M_A4E_Bamboo": "#a08c5a", "M_A4E_BambooDark": "#7a6a44", "M_A4E_Iron": "#45484a", "M_A4E_Rope": "#8a7a58",
    "M_A4E_Stone": "#85847b", "M_A4E_Cavity": "#16130f", "M_A4E_Mortar": "#8f897c", "M_A4E_Highlight": "#E8DCC8",
    "M_A4E_HighlightWarm": "#C4552E", "M_A4E_Screen": "#bdb19a", "M_A4E_Copper": "#7a6038", "M_A4E_Incense": "#8a3a2a",
    "M_A4E_Firewood": "#5a4632", "M_A4E_Lens": "#b8c4bc", "M_A4E_Veg": "#6f7a4a", "M_A4E_Cloth": "#7a6e52",
})

obj, empty, fx, anchor, beam = A45.obj, A45.empty, A45.fx, A45.anchor, A45.beam

ZH, ZB = 0.9, 0.6            # 祠堂正厅 / 后堂地面（build_interiors）

# 藏点件在祠堂里的摆放（祠堂局部 Blender 坐标；rz 度）。rupu_act45 文档：夹墙贴后堂西墙内皮（x=-9.55）、井替换 INT_Well、
# 匾罩住内景大匾（贴正厅后墙内皮 y=6.2）。Act4SceneBuilder 照这个摆，JSON 里的藏点锚点也按这个换算成祠堂坐标。
HALL_PLACEMENT = {
    "ENV_Hide_Wall": ((-9.55, 13.6, ZB), 90.0),
    "ENV_Hide_Well": ((0.0, 8.4, 0.0), 0.0),
    "ENV_Hide_Plaque": ((0.0, 6.2, ZH), 0.0),
    "ENV_Shrine_Ruin_1941": ((0.0, 0.0, 0.0), 0.0),
    "ENV_A4_HallSet": ((0.0, 0.0, 0.0), 0.0),
}

# 12 张散页的页号（与 rupu_a4_text 的贴图内容一一对应）：(页号, 卷, 部, 叶, 中文)
PAGE_IDS = [
    ("J1_XU_01", 1, "譜序", 1, "卷一 譜序 第一葉"),
    ("J1_XU_02", 1, "譜序", 2, "卷一 譜序 第二葉"),
    ("J1_FL_03", 1, "凡例", 3, "卷一 凡例 第三葉"),
    ("J2_TU_01", 2, "世系圖", 1, "卷二 世系圖 第一葉"),
    ("J2_TU_06", 2, "世系圖", 6, "卷二 世系圖 第六葉"),
    ("J2_TU_12", 2, "世系圖", 12, "卷二 世系圖 第十二葉"),
    ("J3_ZH_04", 3, "行傳", 4, "卷三 行傳 第四葉（沛公）"),
    ("J3_ZH_05", 3, "行傳", 5, "卷三 行傳 第五葉（叔杲公）"),
    ("J3_ZH_17", 3, "行傳", 17, "卷三 行傳 第十七葉"),
    ("J4_JT_02", 4, "祠產", 2, "卷四 祠產祭田 第二葉"),
    ("J4_GY_01", 4, "祠規", 1, "卷四 祠規 第一葉"),
    ("J4_TM_09", 4, "修譜題名", 9, "卷四 民國重修題名 第九葉"),
]
# 原 build_scattered_pages 的页形（不改）+ 贴图补上的损伤：每页都有烧边或泥渍
PAGE_KINDS = ["flat", "fold", "burnt", "mud", "torn", "fold", "burnt", "flat", "mud", "curl", "burnt", "torn"]
PAGE_DAMAGE = ["mud", "burnt", "burnt", "mud", "burnt+mud", "mud", "burnt", "burnt", "mud", "burnt", "burnt+mud", "mud"]


def _orig(name):
    """取当前原配方：优先 build_yongchang 已汇总的 RECIPES（保留前面模块的包装），否则 rupu_act45。"""
    for modname in ("__main__", "build_yongchang"):
        R = getattr(sys.modules.get(modname), "RECIPES", None)
        if isinstance(R, dict) and name in R:
            return R[name]
    r = A45.recipes()
    if name in r:
        return r[name]
    raise KeyError(name)


def _get(name):
    return bpy.context.scene.objects.get(name)


def _child(parent, ob, local):
    """挂到父物体下（父逆矩阵为单位阵，location 即父空间坐标）。"""
    ob.parent = parent
    ob.matrix_parent_inverse = Matrix.Identity(4)
    ob.location = local
    return ob


def _props(ob, **kw):
    for k, v in kw.items():
        ob[k] = v
    return ob


def ring(mb, cx, cy, z, r0, r1, t, mat, seg=12):
    """平放的薄环（闭合实体，法线正确）。"""
    for i in range(seg):
        a0 = 2 * math.pi * i / seg
        a1 = 2 * math.pi * (i + 1) / seg
        p = [(cx + r0 * math.cos(a0), cy + r0 * math.sin(a0)), (cx + r1 * math.cos(a0), cy + r1 * math.sin(a0)),
             (cx + r1 * math.cos(a1), cy + r1 * math.sin(a1)), (cx + r0 * math.cos(a1), cy + r0 * math.sin(a1))]
        mb.prism(p, "z", z, z + t, mat)


def slant_box(mb, p0, p1, w, t, mat):
    """两点间的扁平长条（宽 w 沿 X，厚 t），用于梯子碰撞面。p0/p1 在同一 X。"""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    rx = math.degrees(math.atan2(d.z, d.y))
    with mb.at(p0.x, p0.y, p0.z, rx=rx):
        mb.box(-w / 2, 0, -t / 2, w / 2, d.length, t / 2, mat)


def table_mesh(mb, x0, y0, x1, y1, z0, h, top="M_A4E_Lacquer", leg="M_A4E_WoodDark", t=0.05, lg=0.06):
    mb.box(x0, y0, z0 + h - t, x1, y1, z0 + h, top)
    for x in (x0 + 0.03, x1 - 0.03 - lg):
        for y in (y0 + 0.03, y1 - 0.03 - lg):
            mb.box(x, y, z0, x + lg, y + lg, z0 + h - t, leg)
    mb.box(x0 + 0.05, y0 + 0.04, z0 + h - t - 0.08, x1 - 0.05, y0 + 0.06, z0 + h - t, leg)       # 牙板
    mb.box(x0 + 0.05, y1 - 0.06, z0 + h - t - 0.08, x1 - 0.05, y1 - 0.04, z0 + h - t, leg)


# ====================================================================== ENV_Hide_Wall
BRICK_W, BRICK_H, BRICK_D = 0.632, 0.072, 0.12


def wrap_hide_wall(orig):
    def fn():
        orig()
        old = _get("Brick_Loose")
        loc = old.location.copy() if old else Vector((0.0, -0.412, 0.82))
        if old is not None:
            bpy.data.objects.remove(old, do_unlink=True)
        # 洞口后面补一块暗灰浆背板（原来跟着 Brick_Loose 走，拆开后留在墙里）
        mb = K.MB()
        mb.box(-0.3, BRICK_D + 0.005, -0.19, 0.3, BRICK_D + 0.015, 0.19, "M_A4_BrickDark")
        obj(mb, "NOCOL_BrickBacking", (0, loc.y, loc.z))
        # 五块松砖：自上而下 01..05（D2「按顺序抽」= 01→05，D4「按反序回砖」= 05→01）；每块是两块半砖 + 竖向灰缝
        for k in range(5):
            r = 4 - k
            zc = loc.z - 0.2 + r * 0.08 + 0.04
            mb = K.MB()
            off = 0.06 if r % 2 else -0.06                                   # 错缝：竖缝左右交替
            mats = ("M_A4_Brick", "M_A4_BrickDark") if k % 2 else ("M_A4_BrickDark", "M_A4_Brick")
            mb.box(-BRICK_W / 2, 0.0, -BRICK_H / 2, off - 0.004, BRICK_D, BRICK_H / 2, mats[0])
            mb.box(off + 0.004, 0.0, -BRICK_H / 2, BRICK_W / 2, BRICK_D, BRICK_H / 2, mats[1])
            mb.box(off - 0.004, 0.006, -BRICK_H / 2 + 0.004, off + 0.004, BRICK_D, BRICK_H / 2 - 0.004, "M_A4E_Mortar")
            b = obj(mb, f"INT_Brick_{k + 1:02d}", (0, loc.y, zc))
            _props(b, order=k + 1, pull_axis="-Y", pull_dist=0.3, interaction="D2/D4")
            anchor(f"ANCHOR_Brick_{k + 1:02d}_Out", (0, loc.y - 0.3, zc)).empty_display_size = 0.08
        # D1 移供桌：靠夹墙的一张条案（挡住松砖），枢轴在底面中心，沿 +X 推开 1.9 m
        mb = K.MB()
        table_mesh(mb, -0.6, -0.21, 0.6, 0.21, 0.0, 0.82)
        mb.box(-0.2, -0.1, 0.82, 0.2, 0.1, 0.84, "M_A4E_Cloth")                  # 桌上一块旧布
        mb.cyl(0.35, 0.0, 0.82, 0.95, 0.06, "M_A4E_Copper", seg=8, r_top=0.08)   # 小香炉
        t = obj(mb, "INT_Table", (0.0, -0.72, 0.0))
        _props(t, push_axis="+X", push_dist=1.9, interaction="D1")
        mb = K.MB()
        mb.box(-0.6, -0.21, 0.0, 0.6, 0.21, 0.82, "M_A4_Plaster")
        _child(t, obj(mb, "COL_Table", (0, 0, 0)), (0, 0, 0))
        anchor("ANCHOR_Table", (0.0, -0.72, 0.0))
        anchor("ANCHOR_Table_Pushed", (1.9, -0.72, 0.0))
        a = anchor("ANCHOR_Table_Push", (-1.05, -0.72, 0.0))
        a.rotation_euler = (0, 0, math.radians(-90))                             # 面向 +X 推
    return fn


# ====================================================================== ENV_Hide_Well
WINDLASS_Z = 1.05

def wrap_hide_well(orig):
    R1, Hc = 0.58, 0.72

    def fn():
        orig()
        # 辘轳降到 A4_LowerBucketLoop 的摇把高度：轴心 1.05 m、摇把半径 0.25 m（原 1.6 m / 0.29 m）；
        # 立柱顶跟着截短，绳、桶、桶锚点一起下移 DROP
        DROP = 1.6 - WINDLASS_Z
        wl = _get("Windlass")
        if wl is not None:
            wl.location.z = WINDLASS_Z
            for v in wl.data.vertices:
                if v.co.z > 0.2:
                    v.co.z -= 0.04
            wl.data.update()
        well = _get("Well")
        if well is not None:
            for v in well.data.vertices:
                if v.co.z > 1.5 and 0.8 < abs(v.co.x) < 1.0 and abs(v.co.y) < 0.1:
                    v.co.z -= DROP
            well.data.update()
        for n in ("Rope", "Bucket", "ANCHOR_Hide_Bucket"):
            o = _get(n)
            if o is not None:
                o.location.z -= DROP
        a = anchor("ANCHOR_Crank_Stand", (1.12, -0.45, 0.05))      # 面向 +Y，摇把转盘在身前 0.45 m（YZ 平面）
        a["interaction"] = "E3"
        # E1 井绳：一盘新绳挂在 -X 立柱上（解下后系到辘轳）
        mb = K.MB()
        with mb.at(0, 0, 0, ry=90):
            ring(mb, 0, 0, -0.03, 0.09, 0.14, 0.06, "M_A4E_Rope", seg=10)
        mb.box(-0.02, -0.02, 0.1, 0.02, 0.02, 0.16, "M_A4E_Iron")                # 挂钉
        rope = obj(mb, "INT_Rope", (-0.9, -0.12, 0.85))
        _props(rope, interaction="E1")
        a = anchor("ANCHOR_Rope_Use", (-0.9, -0.75, 0.05))
        a.rotation_euler = (0, 0, 0)
        # E2 桶内谱匣挂点（跟着 Bucket 走）
        bucket = _get("Bucket")
        a = anchor("ANCHOR_Bucket_Case", (0, 0, -0.3))
        if bucket is not None:
            _child(bucket, a, (0, 0, -0.3))
        else:
            a.location = (0, -0.1, 0.68)
        # E4 井壁脚窝：±X 两侧交错，脚窝 = 井壁上的暗凹（显示）+ 伸出 8 cm 的踏步（碰撞）
        vis, col = K.MB(), K.MB()
        rin = R1 * math.cos(math.pi / 8)            # 井筒内壁到中心的距离（八边形内切）
        levels = [0.3, 0.0, -0.3, -0.6, -0.9, -1.2]
        for i, z in enumerate(levels):
            for sx in (-1, 1):
                if (i + (sx > 0)) % 2:
                    continue
                y = 0.1 if sx > 0 else -0.1
                x_in = sx * (rin - 0.004)
                vis.box(min(x_in, x_in - sx * 0.006), y - 0.1, z, max(x_in, x_in - sx * 0.006), y + 0.1, z + 0.1, "M_A4E_Cavity")
                col.box(min(sx * (rin - 0.09), sx * rin), y - 0.12, z - 0.03, max(sx * (rin - 0.09), sx * rin), y + 0.12, z, "M_A4_Stone")
        fh = obj(vis, "INT_Footholds", (0, 0, 0))
        _props(fh, interaction="E4")
        obj(col, "COL_Footholds", (0, 0, 0))
        anchor("ANCHOR_Climb_Down_Top", (0, -0.2, Hc))
        anchor("ANCHOR_Climb_Down_Bottom", (0, 0, -1.2))
        # E4 暗钩：+Y 井壁，水面上 0.6 m
        mb = K.MB()
        mb.box(-0.03, 0.0, -0.03, 0.03, 0.06, 0.03, "M_A4E_Iron")
        mb.box(-0.012, -0.08, -0.012, 0.012, 0.0, 0.012, "M_A4E_Iron")
        mb.box(-0.012, -0.08, 0.012, 0.012, -0.06, 0.07, "M_A4E_Iron")
        obj(mb, "Hook", (0, rin - 0.05, -1.05))
        anchor("ANCHOR_Hook", (0, rin - 0.12, -1.0))
        # E5 井盖：两块半圆木板拼的圆盖（枢轴在底面中心；盖上 = 放到 ANCHOR_Lid_Closed），先斜靠在井栏后（+Y）
        mb = K.MB()
        rl, n = 0.8, 12
        pts = [(rl * math.cos(2 * math.pi * i / n), rl * math.sin(2 * math.pi * i / n)) for i in range(n)]
        mb.prism(pts, "z", 0.0, 0.05, "M_A4E_Wood")
        for x in (-0.35, 0.35):
            mb.box(x - 0.05, -0.68, 0.05, x + 0.05, 0.68, 0.09, "M_A4E_WoodDark")    # 两道穿带
        mb.box(-0.01, -0.79, 0.05, 0.01, 0.79, 0.052, "M_A4E_Cavity")                # 拼缝
        mb.box(-0.06, -0.06, 0.09, 0.06, 0.06, 0.13, "M_A4E_Iron")                    # 提环座
        lid = obj(mb, "INT_Lid", (0.0, 0.95, 0.8))
        lid.rotation_euler = (math.radians(-70), 0, 0)
        _props(lid, interaction="E5")
        anchor("ANCHOR_Lid_Stored", (0.0, 0.95, 0.8)).rotation_euler = (math.radians(-70), 0, 0)
        anchor("ANCHOR_Lid_Closed", (0.0, 0.0, Hc))
        mb = K.MB()
        A45.mound(mb, random.Random(5), 0, 0, 0.0, 0.2, 0.17, "M_A4E_Stone", n=7)
        st = obj(mb, "Lid_Stone", (0.95, -0.95, 0.05))
        _props(st, interaction="E5")
        anchor("ANCHOR_LidStone_Placed", (0.25, 0.2, Hc + 0.13))
    return fn


# ====================================================================== ENV_Hide_Plaque
def wrap_hide_plaque(orig):
    zb, zt = 3.0, 4.15

    def fn():
        orig()
        plaque = _get("Plaque")
        a = empty("INT_Plaque_Lift", (0, -0.3, zb), "CUBE", 0.06)
        if plaque is not None:
            _child(plaque, a, (0, -0.09, -(zt - zb) - 0.02))      # 匾下沿正中（Plaque 枢轴在上沿铰链）
        _props(a, interaction="F2/F4")
        ladder = _get("Ladder")
        mb = K.MB()
        slant_box(mb, (0, -1.35, 0.0), (0, -0.25, zb - 0.1), 0.6, 0.06, "M_A4_Plaster")
        c = obj(mb, "COL_Ladder", (0, 0, 0))
        if ladder is not None:
            _child(ladder, c, (0, 0, 0))
        anchor("ANCHOR_Ladder_Bottom", (0.9, -1.75, 0.0))
        anchor("ANCHOR_Ladder_Placed", (0.9, 0.0, 0.0))
        # F1 之前梯子平时靠在正厅西侧墙（祠堂 x=-6.6 墙皮）：Ladder 物体放到这个锚点（位置 + 旋转）即可
        a = anchor("ANCHOR_Ladder_Stored", (-6.82, -0.6, 0.0))
        a.rotation_euler = (0, 0, math.radians(90))
    return fn


# ====================================================================== PROP_ScatteredPages
def page_rotations():
    """复现 rupu_act45.build_scattered_pages 的随机序列，返回每页顶点被转过的角度（度），用于还原页面局部坐标。"""
    rng = random.Random(12)
    out = []
    for i, kd in enumerate(PAGE_KINDS):
        if kd == "mud" or i in (4, 10):
            rng.random()
            rng.random()
            for _ in range(7):
                rng.random()
        rng.random()
        rng.random()
        out.append(rng.random() * 360)
    return out


def wrap_scattered_pages(orig):
    def fn():
        orig()
        rots = page_rotations()
        for i, (pid, juan, part, leaf, zh) in enumerate(PAGE_IDS):
            p = _get(f"Page_{i + 1:02d}")
            if p is None:
                continue
            _props(p, page_id=pid, juan=juan, section=part, leaf=leaf, label=zh, kind=PAGE_KINDS[i],
                   damage=PAGE_DAMAGE[i], rot_deg=rots[i], interaction="H2/H3")
            a = anchor(f"ANCHOR_Pick_{i + 1:02d}", (0, 0, 0))
            a.empty_display_size = 0.06
            _child(p, a, (0, 0, 0.004))
            a.rotation_euler = (0, 0, math.radians(rots[i]))      # 箭头 Y = 页面「上」方向（版心页码朝上读）
            e = empty(f"PAGEID_{pid}", (0, 0, 0), "PLAIN_AXES", 0.02)
            _child(p, e, (0, 0, 0.002))
    return fn


# ====================================================================== ENV_Shrine_Ruin_1941
RUIN_PAGES = [(-2.4, 1.0, ZH), (0.9, 4.6, ZH), (-4.6, 4.2, ZH), (3.6, -0.9, ZH), (-0.2, -3.8, ZH), (-5.8, -8.4, 0.0),
              (4.4, -9.6, 0.0), (8.4, -4.0, 0.35), (-8.4, 3.5, 0.35), (1.2, 7.6, 0.0), (-4.2, 13.6, 0.6), (6.5, 16.2, 0.6)]
LETTER_POS = (2.1, 2.6, ZH + 0.153)           # 空谱匣里（匣底暗面 z=ZH+0.151 上，H5）
RUIN_DESK = (0.0, 13.5, ZB + 0.86)            # 后堂修谱长案（破祠里还在），H3 拼页


def wrap_shrine_ruin(orig):
    def fn():
        orig()
        sc = bpy.context.scene.objects
        for i in range(12):
            a = sc.get(f"ANCHOR_search_page_{i + 1:02d}")
            p = tuple(a.location) if a is not None else RUIN_PAGES[i]
            mb = K.MB()
            ring(mb, 0, 0, 0.0, 0.26, 0.31, 0.006, "M_A4E_Highlight", seg=12)
            obj(mb, f"NOCOL_HL_Page_{i + 1:02d}", (p[0], p[1], p[2] + 0.06 if p[2] < 0.05 else p[2] + 0.06))
        ph = sc.get("ANCHOR_search_photo")
        pp = tuple(ph.location) if ph is not None else (-6.2, 16.6, 0.6)
        for name, p, mat in (("NOCOL_HL_Photo", pp, "M_A4E_HighlightWarm"), ("NOCOL_HL_Letter", LETTER_POS, "M_A4E_HighlightWarm")):
            mb = K.MB()
            ring(mb, 0, 0, 0.0, 0.3, 0.35, 0.006, mat, seg=12)
            obj(mb, name, (p[0], p[1], p[2] + 0.06))
        anchor("ANCHOR_search_letter", LETTER_POS)
        anchor("ANCHOR_A4_RuinDesk", RUIN_DESK)
        a = anchor("ANCHOR_A4_RuinDesk_Stand", (0.0, 12.45, ZB))
        a.rotation_euler = (0, 0, 0)
        fx("FX_SnowFall_2", (0.0, -8.5, 7.5))                    # 内院（露天）
        for k, p in enumerate(((0.3, 3.4, ZH + 0.08), (-1.6, 3.8, ZH + 0.08), (2.6, 1.6, ZH + 0.08))):
            fx(f"FX_Ash_{k + 1:02d}", p)                          # 三堆冷灰（rupu_act45 的灰堆位置）
    return fn


# ====================================================================== ENV_A4_HallSet（新）
# 偏厅 = 正厅西侧门（x=-6.8, y=0.2..1.8）出去的西廊北段（廊庑地面 +0.35），窗下摆书案，两扇矮屏风隔出一个小间
DESK = (-9.02, 5.0)            # 书案中心（x, y）
DESK_Z = 0.35 + 0.8            # 案面高
SIDE_Z = 0.35


def build_hall_set():
    """第四幕祠堂陈设（与 BLD_INT_AncestralHall 同原点同坐标，直接叠放）：只放内景里没有的东西 + 第四幕全部互动锚点。"""
    rng = random.Random(428)
    # ---------------- 偏厅书案（A5/A6/B1-B7）：长 1.5（沿 Y）× 深 0.65，案面铺毛毡；案后（+X 侧）一张方凳
    mb = K.MB()
    cx, cy = DESK
    table_mesh(mb, cx - 0.325, cy - 0.75, cx + 0.325, cy + 0.75, SIDE_Z, 0.8, top="M_A4E_Wood", leg="M_A4E_WoodDark")
    mb.box(cx - 0.27, cy - 0.62, DESK_Z, cx + 0.27, cy + 0.62, DESK_Z + 0.006, "M_A4E_Felt")      # 毛毡
    for dy in (-0.45, 0.45):                                                                       # 两根铜压尺
        mb.box(cx - 0.2, cy + dy - 0.012, DESK_Z + 0.006, cx + 0.2, cy + dy + 0.012, DESK_Z + 0.02, "M_A4E_Copper")
    mb.box(cx + 0.55, cy - 0.2, SIDE_Z, cx + 0.95, cy + 0.2, SIDE_Z + 0.45, "M_A4E_WoodDark")    # 方凳
    obj(mb, "SET_SideDesk", (0, 0, 0), uv=0.5)
    # 两扇矮屏风（纸面木框），隔出偏厅：南扇在书案南边，北扇在北边，都只占廊子靠外墙的一半（留出通道）
    mb = K.MB()
    for y in (3.4, 6.6):
        mb.box(-9.5, y - 0.03, SIDE_Z, -8.45, y + 0.03, SIDE_Z + 1.9, "M_A4E_WoodDark")
        mb.box(-9.45, y - 0.035, SIDE_Z + 0.25, -8.5, y + 0.035, SIDE_Z + 1.8, "M_A4E_Screen")
        for x in (-9.2, -8.85):
            mb.box(x - 0.015, y - 0.04, SIDE_Z + 0.25, x + 0.015, y + 0.04, SIDE_Z + 1.8, "M_A4E_WoodDark")
        for sx in (-9.45, -8.55):
            mb.box(sx - 0.05, y - 0.2, SIDE_Z, sx + 0.05, y + 0.2, SIDE_Z + 0.06, "M_A4E_WoodDark")   # 墩子
    obj(mb, "SET_SideScreens", (0, 0, 0), uv=0.5)
    # 放大镜（A4_InspectPageLoop 手持，B2 辨墨）：平放在案上，原点 = 握把中点
    mb = K.MB()
    mb.box(-0.006, -0.05, 0.0, 0.006, 0.05, 0.012, "M_A4E_WoodDark")                              # 木柄（沿 +Y）
    mb.box(-0.004, 0.05, 0.003, 0.004, 0.068, 0.009, "M_A4E_Copper")                               # 柄箍
    ring(mb, 0, 0.11, 0.0, 0.036, 0.042, 0.012, "M_A4E_Copper", seg=14)                            # 铜框
    mb.cyl(0, 0.11, 0.003, 0.009, 0.036, "M_A4E_Lens", seg=14)                                     # 镜片
    mg = obj(mb, "Magnifier", (cx + 0.15, cy + 0.15, DESK_Z + 0.006), uv=0.5)
    mg.rotation_euler = (0, 0, math.radians(-120))
    _props(mg, interaction="B2", hold="右手握点 = 原点，镜片沿 +Y")
    # ---------------- 天井盆架（A1）：六足盆架，后两足高出挂巾；盆本体是 PROP_A4_WashBasin，放 ANCHOR_A4_WashBasin
    bx, by = -3.6, -8.2
    mb = K.MB()
    for k in range(6):
        a = 2 * math.pi * k / 6 + math.pi / 6
        x, y = bx + 0.2 * math.cos(a), by + 0.2 * math.sin(a)
        top = 1.45 if math.sin(a) > 0.6 else 0.72
        mb.box(x - 0.02, y - 0.02, 0, x + 0.02, y + 0.02, top, "M_A4E_WoodDark")
    mb.box(bx - 0.25, by + 0.16, 1.35, bx + 0.25, by + 0.2, 1.39, "M_A4E_WoodDark")               # 巾架横杆
    ring(mb, bx, by, 0.7, 0.17, 0.23, 0.03, "M_A4E_WoodDark", seg=8)                               # 盆托圈
    ring(mb, bx, by, 0.18, 0.15, 0.21, 0.025, "M_A4E_WoodDark", seg=8)                             # 下撑圈
    obj(mb, "SET_BasinStand", (0, 0, 0), uv=0.5)
    # ---------------- 香盒 + 一把线香（A2）：放在内景香案（x -0.9..0.9, y 1.6..2.2, 面高 ZH+0.85）右端
    mb = K.MB()
    mb.box(-0.1, -0.06, 0, 0.1, 0.06, 0.06, "M_A4E_Lacquer")
    mb.cyl(0.16, 0, 0, 0.12, 0.04, "M_A4E_Copper", seg=8)                                          # 香筒
    for k in range(5):
        mb.box(0.15 + 0.008 * (k % 3) - 0.004, -0.01 + 0.006 * k - 0.002, 0.12, 0.154 + 0.008 * (k % 3), -0.01 + 0.006 * k + 0.002, 0.36,
               "M_A4E_Incense")
    obj(mb, "SET_IncenseBox", (0.55, 1.9, ZH + 0.85), uv=0.5)
    # ---------------- 正门两扇门（G2 掩门）：枢轴在门轴（门洞 x=±1.4、内皮 y=-17.6），默认向内开 90° 靠墙
    for side, sx in (("L", -1), ("R", 1)):
        mb = K.MB()
        x0, x1 = (0.0, 1.38) if sx < 0 else (-1.38, 0.0)
        mb.box(x0, -0.04, 0.02, x1, 0.04, 3.35, "M_Wood_Dark")
        for z in (0.5, 1.7, 2.9):
            mb.box(x0, 0.04, z, x1, 0.06, z + 0.1, "M_Wood")
        for k in range(5):                                                                         # 门钉
            for z in (0.9, 2.3):
                x = x0 + 0.2 + k * 0.24
                mb.box(x - 0.015, -0.055, z - 0.015, x + 0.015, -0.04, z + 0.015, "M_A4E_Iron")
        hx = 1.2 if sx < 0 else -1.2
        mb.box(hx - 0.04, 0.04, 1.4, hx + 0.04, 0.12, 1.48, "M_A4E_Iron")                          # 闩座（门背）
        d = obj(mb, f"INT_Door_{side}", (sx * 1.4, -17.55, 0.0))
        d.rotation_euler = (0, 0, math.radians(-90 * sx))        # 开：L 绕 -90°（门扇转到 +Y），R 绕 +90°
        _props(d, interaction="G2", closed_rz=0.0, open_rz=-90.0 * sx, half_rz=-35.0 * sx)
        mb = K.MB()
        mb.box(x0, -0.04, 0.02, x1, 0.04, 3.35, "M_A4_Plaster")
        _child(d, obj(mb, f"COL_Door_{side}", (0, 0, 0)), (0, 0, 0))
    # 门闩：平时立在门东侧墙边（枢轴在闩中心），落闩 = 放到 ANCHOR_A4_DoorBar_Set（两扇门背的闩座高度）
    mb = K.MB()
    mb.box(-1.5, -0.04, -0.05, 1.5, 0.04, 0.05, "M_A4E_WoodDark")
    bar = obj(mb, "INT_DoorBar", (2.05, -17.5, 1.52))
    bar.rotation_euler = (0, math.radians(90), 0)
    _props(bar, interaction="G2")
    # ---------------- 天井竹筐（G4 引开：碰倒）：枢轴在筐底中心，旁边一只矮凳
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.05, 0.2, "M_A4E_BambooDark", seg=10, r_top=0.22)
    seg = 10
    for i in range(seg):                                                                           # 筐壁（开口薄壁）
        a0 = 2 * math.pi * i / seg
        a1 = 2 * math.pi * (i + 1) / seg
        o0, o1 = (0.22 * math.cos(a0), 0.22 * math.sin(a0)), (0.22 * math.cos(a1), 0.22 * math.sin(a1))
        O0, O1 = (0.27 * math.cos(a0), 0.27 * math.sin(a0)), (0.27 * math.cos(a1), 0.27 * math.sin(a1))
        b = mb.addv([(o0[0], o0[1], 0.05), (o1[0], o1[1], 0.05), (O1[0], O1[1], 0.42), (O0[0], O0[1], 0.42)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A4E_Bamboo")
        mb.face([b + 3, b + 2, b + 1, b], "M_A4E_Bamboo")
    ring(mb, 0, 0, 0.42, 0.26, 0.29, 0.025, "M_A4E_BambooDark", seg=10)
    for k in range(5):                                                                             # 筐里几个芋头 / 菜
        mb.ico(-0.08 + 0.05 * k, 0.03 * ((k % 2) * 2 - 1), 0.2, 0.07, "M_A4E_Veg", subdiv=1)
    bk = obj(mb, "INT_Basket", (-6.75, -3.6, 0.0), uv=0.5)
    _props(bk, interaction="G4")
    # ---------------- 东廊北端柴堆（G 搜祠时躲藏的遮挡）
    mb = K.MB()
    for k in range(14):
        x = 8.22 + (k % 3) * 0.15 + (0.07 if (k // 3) % 2 else 0.0)
        z = SIDE_Z + 0.07 + (k // 3) * 0.14
        if x > 8.55:
            continue
        with mb.at(x, 8.75 + rng.uniform(-0.05, 0.05), z, rz=rng.uniform(-6, 6)):
            mb.box(-0.07, -0.7, -0.07, 0.07, 0.7, 0.07, "M_A4E_Firewood")
    obj(mb, "SET_Firewood", (0, 0, 0), uv=0.5)
    # ---------------- 碰撞（书案、凳、屏风、盆架、柴堆）
    mb = K.MB()
    mb.box(cx - 0.325, cy - 0.75, SIDE_Z, cx + 0.325, cy + 0.75, DESK_Z, "M_A4_Plaster")
    mb.box(cx + 0.55, cy - 0.2, SIDE_Z, cx + 0.95, cy + 0.2, SIDE_Z + 0.45, "M_A4_Plaster")
    for y in (3.4, 6.6):
        mb.box(-9.5, y - 0.05, SIDE_Z, -8.45, y + 0.05, SIDE_Z + 1.9, "M_A4_Plaster")
    mb.cyl(bx, by, 0, 0.75, 0.24, "M_A4_Plaster", seg=6)
    mb.box(8.2, 8.0, SIDE_Z, 8.5, 9.5, SIDE_Z + 0.9, "M_A4_Plaster")
    obj(mb, "COL_A4_HallSet", (0, 0, 0))

    # ---------------- 锚点（祠堂局部；rz 度 = 站位朝向，0 = 面向 +Y（往祠堂里））
    for n, p, rz in [
        ("ANCHOR_A4_WashBasin", (bx, by, 0.73), 0),                  # A1 盆放这里（PROP_A4_WashBasin 原点）
        ("ANCHOR_A4_WashBasin_Stand", (bx, by - 0.65, 0.0), 0),
        ("ANCHOR_A4_Incense", (0.0, 1.9, ZH + 1.0), 0),               # A2 内景香案上的香炉口
        ("ANCHOR_A4_Incense_Box", (0.55, 1.9, ZH + 0.85), 0),
        ("ANCHOR_A4_Incense_Stand", (0.0, 1.05, ZH), 0),
        ("ANCHOR_A4_Altar", (1.05, 3.375, ZH + 1.14), 0),            # A4 供桌上谱匣顶（请谱）
        ("ANCHOR_A4_Altar_Stand", (1.05, 2.55, ZH), 0),
        ("ANCHOR_A4_Desk", (cx, cy, DESK_Z + 0.006), 0),             # A5/A6/B1/B2 展谱（毛毡中心）
        ("ANCHOR_A4_Desk_Stand", (cx + 0.75, cy, SIDE_Z), 90),       # 坐/站在案后，面向 -X（窗）
        ("ANCHOR_A4_Press", (cx, cy + 0.42, DESK_Z + 0.006), 0),     # B3/B4 补纸、压书板
        ("ANCHOR_A4_Stitch", (cx, cy - 0.38, DESK_Z + 0.006), 0),    # B5 四眼缝线
        ("ANCHOR_A4_Seal", (cx + 0.12, cy - 0.62, DESK_Z + 0.006), 0),   # B6/B7 题签、钤印（印盒在案角）
        ("ANCHOR_A4_Magnifier", (cx + 0.15, cy + 0.15, DESK_Z + 0.006), -120),
        ("ANCHOR_A4_Lamp", (cx - 0.2, cy + 0.62, DESK_Z + 0.006), 0),     # PROP_A4_Lamp
        ("ANCHOR_A4_Case", (1.0, 13.5, ZB + 0.85), 0),               # C1/C2 后堂修谱长案：装匣、包油布
        ("ANCHOR_A4_Case_Stand", (1.0, 12.6, ZB), 0),
        ("ANCHOR_A4_HideChoice", (0.0, 11.6, ZB), 0),                # C3 后堂中间：看三处藏点
        ("ANCHOR_A4_SearchDoor", (0.0, -18.8, 0.0), 0),             # G 日军进门（门外，面向祠堂里）
        ("ANCHOR_A4_DoorBar_Set", (0.0, -17.45, 1.44), 0),          # G2 落闩
        ("ANCHOR_A4_DoorBar_Stored", (2.05, -17.5, 1.52), 0),
        ("ANCHOR_A4_Answer", (0.0, -16.6, 0.0), 180),               # G3 隔门应答（面向门）
        ("ANCHOR_A4_Basket", (-6.75, -3.6, 0.0), 0),                 # G4 竹筐（碰倒）
        ("ANCHOR_A4_Basket_Stand", (-6.0, -3.6, 0.0), 90),
        ("ANCHOR_A4_LightsOut", (0.0, 2.55, ZH), 0),                 # G1 正厅熄灯（供桌烛台前）
        ("ANCHOR_A4_HideBreath", (8.95, 8.85, SIDE_Z), 90),          # 搜祠时躲在东廊柴堆后
        ("ANCHOR_A4_RuinDesk", RUIN_DESK, 0),                        # H3 拼页（破祠也有同名锚点）
        ("ANCHOR_A4_Searcher_Hall", (0.0, -0.6, ZH), 180),           # 搜查兵在正厅的停步点
        ("ANCHOR_A4_Searcher_Yard", (-3.0, -5.0, 0.0), 180),
        ("ANCHOR_A4_Officer_Yard", (0.0, -9.6, 0.0), 180),
    ]:
        a = anchor(n, p)
        a.rotation_euler = (0, 0, math.radians(rz))


# ====================================================================== 注册
def recipes():
    R = {}
    for name, wrap in (("ENV_Hide_Wall", wrap_hide_wall), ("ENV_Hide_Well", wrap_hide_well),
                       ("ENV_Hide_Plaque", wrap_hide_plaque), ("PROP_ScatteredPages", wrap_scattered_pages),
                       ("ENV_Shrine_Ruin_1941", wrap_shrine_ruin)):
        try:
            cat, fn = _orig(name)
        except KeyError:
            print(f"[a4_env] 找不到原配方 {name}，跳过包装")
            continue
        R[name] = (cat, wrap(fn))
    R["ENV_A4_HallSet"] = ("Environments", build_hall_set)
    return R


# ====================================================================== 锚点 JSON
INTERACTIONS = {
    "ANCHOR_A4_WashBasin": "A1", "ANCHOR_A4_Incense": "A2", "ANCHOR_A4_Altar": "A3/A4", "ANCHOR_A4_Desk": "A5/A6/B1/B2",
    "ANCHOR_A4_Press": "B3/B4", "ANCHOR_A4_Stitch": "B5", "ANCHOR_A4_Seal": "B6/B7", "ANCHOR_A4_Case": "C1/C2",
    "ANCHOR_A4_HideChoice": "C3", "ANCHOR_A4_LightsOut": "G1", "ANCHOR_A4_DoorBar_Set": "G2", "ANCHOR_A4_Answer": "G3",
    "ANCHOR_A4_Basket": "G4", "ANCHOR_A4_SearchDoor": "G", "ANCHOR_A4_HideBreath": "G", "ANCHOR_A4_RuinDesk": "H3",
    "ANCHOR_Table": "D1", "ANCHOR_Table_Push": "D1", "ANCHOR_Brick_01_Out": "D2", "ANCHOR_Hide": "D3/E2/F3",
    "ANCHOR_Rope_Use": "E1", "ANCHOR_Crank_Stand": "E3", "Magnifier": "B2", "ANCHOR_Bucket_Case": "E2/E3", "ANCHOR_Hook": "E4", "ANCHOR_Lid_Closed": "E5",
    "ANCHOR_LidStone_Placed": "E5", "ANCHOR_Ladder_Stored": "F1", "ANCHOR_Ladder_Placed": "F1", "ANCHOR_Climb_Top": "F2/F3",
    "INT_Plaque_Lift": "F2/F4", "ANCHOR_search_letter": "H5", "ANCHOR_search_photo": "H4", "ANCHOR_search_case": "H6",
}


def b2u(v):
    return [round(-v[0], 4), round(v[2], 4), round(-v[1], 4)]


def dump_anchors(path):
    import build_yongchang as BY      # noqa: F401  （导入即汇总全部配方，含本模块的包装）
    import rupu_pipeline as RP
    out = {
        "_doc": "第四幕锚点（rupu_a4_env.py --anchors 生成，不手改）。space=hall：BLD_INT_AncestralHall 局部（原点 = 祠堂地面中心）。"
                "blender=[X,Y,Z] 资产/祠堂局部 Blender 坐标；unity=[x,y,z] = (-X, Z, -Y)，即 FBX 导入后在同一父物体下的 localPosition；"
                "yaw_unity = -Blender rz（度，绕 +Y）。藏点件按 placements 摆进祠堂后换算到 hall。",
        "convention": {"blender_to_unity": "(X,Y,Z) -> (-X, Z, -Y)", "yaw": "unity_yaw = -blender_rz", "unit": "m",
                       "front": "Blender -Y = Unity +Z（祠堂正门在 Blender y=-18 → Unity z=+18）"},
        "placements": {}, "assets": {},
    }
    for asset, (loc, rz) in HALL_PLACEMENT.items():
        out["placements"][asset] = {"blender": list(loc), "rz_blender": rz, "unity": b2u(loc), "yaw_unity": -rz}
    for asset in ("ENV_A4_HallSet", "ENV_Hide_Wall", "ENV_Hide_Well", "ENV_Hide_Plaque", "ENV_Shrine_Ruin_1941", "PROP_ScatteredPages"):
        cat, fn = BY.RECIPES[asset]
        bpy.ops.wm.read_factory_settings(use_empty=True)
        fn()
        bpy.context.view_layer.update()
        loc, rz = HALL_PLACEMENT.get(asset, ((0, 0, 0), 0.0))
        P = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(rz), 4, "Z")
        rows = {}
        for o in sorted(bpy.context.scene.objects, key=lambda o: o.name):
            if not (o.name.startswith(("ANCHOR_", "INT_", "FX_", "PAGEID_", "Page_")) or o.name in ("Lid_Stone", "Hook", "Magnifier", "Windlass", "Bucket", "Rope")):
                continue
            if asset == "ENV_Shrine_Ruin_1941" and not (o.name.startswith(("ANCHOR_search", "ANCHOR_A4", "FX_", "ANCHOR_cam_ruin"))):
                continue
            mw = o.matrix_world
            lp = mw.translation
            lrz = math.degrees(mw.to_euler().z)
            r = {"local_blender": [round(c, 4) for c in lp], "rz_blender": round(lrz, 2)}
            if asset != "PROP_ScatteredPages":
                hp = P @ lp
                r["hall_blender"] = [round(c, 4) for c in hp]
                r["hall_unity"] = b2u(hp)
                r["yaw_unity"] = round(-(lrz + rz), 2)
            else:
                r["unity"] = b2u(lp)
                if "page_id" in o.keys():
                    r["page_id"] = o["page_id"]
                    r["label"] = o["label"]
                    r["damage"] = o["damage"]
            if o.parent is not None:
                r["parent"] = o.parent.name
            if o.name in INTERACTIONS:
                r["ids"] = INTERACTIONS[o.name]
            elif "interaction" in o.keys():
                r["ids"] = o["interaction"]
            rows[o.name] = r
        out["assets"][asset] = {"category": cat, "space": "page-set local" if asset == "PROP_ScatteredPages" else "hall",
                                "objects": rows}
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)
    print("[a4_env] 锚点写入", path)
    del RP


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--anchors" in argv:
        dump_anchors(argv[argv.index("--anchors") + 1])
