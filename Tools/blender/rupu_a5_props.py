"""
《入谱》第五幕 1945 修谱与巡游 · 新增道具
（Blender bpy，程序化白模；由 build_yongchang.py 统一生成/导出，recipes() 返回 {资产名: (分类, 生成函数)}）

依据：
  Docs/入谱_第五幕_建模与场景方案_v1.md §3（P0 6 件）、§3.1（P1 8 件道具；NPC 变体在 rupu_a5_cast）
  Docs/入谱_第五幕_文化场景与人物细化_v1.md §7.1（环境/道具 P1 12 件）
  另补 5 件互动必需的小件（方案没单列，但 50 个互动点要用）：
    PROP_A5_OldFlag（C1 寻残旗 / C2 补旗 / C4 升旗：1941 残旗）、PROP_A5_FlagPoleSet（C3 立杆 / C4 升旗）、
    PROP_A5_SignalSet（C5 旗语 / 鸣号）、PROP_A5_Eulogy（B4 读祭文 / E3 复礼）、PROP_A5_NamelessTablet（B5 / G9 无名牌位）、
    PROP_A5_PaperBurner（B6 焚纸）。
  已有资产（ENV_RepairTable、PROP_BrushInk、PROP_Seal、PROP_Genealogy_Final、PROP_Offering、PROP_ParadeFlag_A/B/C、
  PROP_DragonLantern、PROP_DrumGong、第四幕 PROP_A4_WashBasin / PaperPatch / PressBoard / ThreadNeedle / CamphorChest）不重做。

约定（同 rupu_a4_props）：
  - 1 unit = 1 m；正面朝 Blender -Y（团结 +Z）；道具原点在底面中心。贴墙件（PROP_A5_SeekWall、PROP_A5_OldSlogan）原点在
    贴墙面 y=0 的底边中点，几何全部在 y<0 一侧。
  - 会动 / 会切换状态的部件是固定名字的子物体，子物体原点 = 枢轴（手持件在握点，灯在提钩，旗杆在杆底，梁在中点）。
  - ANCHOR_* 站位 / 手位 / 放置点，FX_* 特效挂点，NOCOL_* 不加碰撞，COL_* 只做碰撞。
  - 要贴字的面（巡游牌、路祭桌围、补丁姓氏、灯面、告示、标语、祭文、牌位、河灯纸面）是 0..1 平面 UV，文字贴图由 rupu_a5_text 包装时贴。
  - 材质前缀 M_A5P_*（颜色写在 Base Color，低饱和，取自 CLAUDE.md 色板）。
"""
import math
import random

import bpy
from mathutils import Vector

import rupu_kit as K
import rupu_act2 as A2
import rupu_a4_props as P4

K.PALETTE.update({
    "M_A5P_Wood": "#6e533b", "M_A5P_WoodDark": "#3f3025", "M_A5P_WoodNew": "#a8865e", "M_A5P_WoodOld": "#5a4a3a",
    "M_A5P_Lacquer": "#6e2a22", "M_A5P_LacquerBlack": "#221c19", "M_A5P_Gold": "#a8894a", "M_A5P_Brass": "#8f7a44",
    "M_A5P_Bronze": "#5d5a43", "M_A5P_BronzeDark": "#3e3c2e", "M_A5P_Iron": "#45484a", "M_A5P_Steel": "#8a8d8c",
    "M_A5P_Stone": "#7d7b72", "M_A5P_StoneDark": "#5e5d57", "M_A5P_Paper": "#E8DCC8", "M_A5P_PaperOld": "#cdbd98",
    "M_A5P_PaperRed": "#a8402e", "M_A5P_PaperYellow": "#d8b866", "M_A5P_PaperWhite": "#efe8da",
    "M_A5P_Candle": "#b8402e", "M_A5P_Wick": "#2a241e", "M_A5P_Wax": "#e6dcc6",
    "M_A5P_Bamboo": "#a08c5a", "M_A5P_BambooDark": "#7a6a44", "M_A5P_Rope": "#b0a07a", "M_A5P_Thread": "#c4552e",
    "M_A5P_ThreadWhite": "#e0d8c8", "M_A5P_Needle": "#b8bab6",
    "M_A5P_ClothRed": "#8c3a2e", "M_A5P_ClothRedOld": "#6e3a30", "M_A5P_ClothBlue": "#46546a", "M_A5P_ClothIndigo": "#36425a",
    "M_A5P_ClothYellow": "#a88a48", "M_A5P_ClothWhite": "#d8d0c0", "M_A5P_ClothGrey": "#8a8576", "M_A5P_ClothGreen": "#5E6B5A",
    "M_A5P_ClothBrown": "#7a6248", "M_A5P_Felt": "#4a4440", "M_A5P_FeltLight": "#6a625a",
    "M_A5P_Ash": "#8a857c", "M_A5P_AshDark": "#5f5b55", "M_A5P_Incense": "#6a3a26", "M_A5P_IncenseTip": "#C4552E",
    "M_A5P_Water": "#4F6B6A", "M_A5P_Salt": "#e4e0d6", "M_A5P_SaltGrey": "#bdb8ac",
    "M_A5P_Tile": "#55585a", "M_A5P_TileNew": "#7c8084", "M_A5P_TileOld": "#3e4144",
    "M_A5P_Brick": "#6c6a63", "M_A5P_Plaster": "#c9c0ae", "M_A5P_Lime": "#ebe8e0", "M_A5P_Soot": "#3a3633",
    "M_A5P_Porcelain": "#d6d2c4", "M_A5P_PorcelainBlue": "#4f5f6a", "M_A5P_Clay": "#8a6a52",
    "M_A5P_Bakelite": "#3a2a20", "M_A5P_Grille": "#8a7a62", "M_A5P_Dial": "#d8c9a0", "M_A5P_Battery": "#4a4a42",
    "M_A5P_Leather": "#5a4030", "M_A5P_Horn": "#b08a4a", "M_A5P_Shaving": "#c8a878", "M_A5P_InkBlack": "#151311",
    "M_A5P_FlagRed": "#9a3a2c", "M_A5P_FlagYellow": "#b0904a", "M_A5P_FlagBlue": "#4a5a72", "M_A5P_FlagOld": "#7e4a3a",
    "M_A5P_Blood": "#4a2a22", "M_A5P_Lotus": "#d89a8a", "M_A5P_LotusDark": "#b87a6e", "M_A5P_LanternRed": "#b8402e",
    "M_A5P_LanternGlow": "#e0b070", "M_A5P_Mud": "#5a4a3a",
})

obj = A2.obj
tb, el, bx = A2.tb, A2.el, A2.bx
anchor, fx, empty = P4.anchor, P4.fx, P4.empty
revolve, sheet, plate, blob, uv01, ring_x = P4.revolve, P4.sheet, P4.plate, P4.blob, P4.uv01, P4.ring_x


def props(ob, **kw):
    for k, v in kw.items():
        ob[k] = v
    return ob


def tri_flag(mb, x0, z0, w, h, t, mat):
    """三角小旗（在 XZ 平面，靠 x0 一侧是旗杆边）。"""
    mb.prism([(x0, z0), (x0, z0 + h), (x0 + w, z0 + h * 0.5)], "y", -t / 2, t / 2, mat)


def lantern(mb, x, y, zt, r=0.14, hgt=0.2, mat="M_A5P_LanternRed", seg=8):
    """圆灯笼：顶盖、灯身（鼓形）、底盖、下穗。zt = 提钩高度。"""
    z1 = zt - 0.03
    mb.cyl(x, y, z1 - 0.02, z1, r * 0.45, "M_A5P_WoodDark", seg=seg)
    zz = z1 - 0.02
    revolve(mb, [(r * 0.45, zz), (r * 0.85, zz - hgt * 0.2), (r, zz - hgt * 0.5), (r * 0.85, zz - hgt * 0.8), (r * 0.45, zz - hgt)],
            mat, seg=seg, x=x, y=y)
    mb.cyl(x, y, z1 - 0.02 - hgt - 0.02, z1 - 0.02 - hgt, r * 0.45, "M_A5P_WoodDark", seg=seg)
    mb.box(x - 0.01, y - 0.01, z1 - 0.06 - hgt - 0.1, x + 0.01, y + 0.01, z1 - 0.04 - hgt, "M_A5P_ClothYellow")


# ================================================================= P0 · §3（6 件）
def build_river_lantern():
    """B6 / G2 中元河灯（300 面以内）：Base 八瓣莲花纸座（浮在水上，原点 = 底面中心）、Paper 四方纸灯罩（四面 0..1 UV 写字）、
    Candle 小红烛（原点在烛底）、FX_Candle 烛焰挂点。ANCHOR_Hold 双手捧灯的位置。整盏放上水面即可（底面 = 水面）。"""
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.02, 0.1, "M_A5P_WoodOld", seg=8)                               # 浮板
    for i in range(8):                                                                  # 八瓣（外圈向外翻）
        a = 2 * math.pi * i / 8
        c, s = math.cos(a), math.sin(a)
        p0 = (0.07 * c, 0.07 * s, 0.02)
        with mb.at(0.11 * c, 0.11 * s, 0.03, rz=math.degrees(a)):
            mb.prism([(-0.05, 0.0), (0.05, 0.0), (0.06, 0.06), (0.0, 0.1), (-0.06, 0.06)], "x", -0.004, 0.004,
                     "M_A5P_Lotus" if i % 2 else "M_A5P_LotusDark")
        del p0
    for v in mb.v:                                                                      # 花瓣外倾：按离中心远近抬高
        r = math.hypot(v.x, v.y)
        if r > 0.1:
            v.z += (r - 0.1) * 0.6
    obj(mb, "Base", (0, 0, 0), uv=0.2)
    mb = K.MB()                                                                          # 纸灯罩：四片竖纸 + 竹框
    a, hgt, z0 = 0.065, 0.13, 0.02
    for k, (p, q) in enumerate((((-a, -a), (a, -a)), ((a, -a), (a, a)), ((a, a), (-a, a)), ((-a, a), (-a, -a)))):
        b = mb.addv([(p[0], p[1], z0), (q[0], q[1], z0), (q[0], q[1], z0 + hgt), (p[0], p[1], z0 + hgt)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A5P_PaperWhite")
        mb.face([b + 3, b + 2, b + 1, b], "M_A5P_PaperWhite")
    for x in (-a, a):
        for y in (-a, a):
            mb.box(x - 0.004, y - 0.004, z0, x + 0.004, y + 0.004, z0 + hgt + 0.005, "M_A5P_Bamboo")
    ob = obj(mb, "Paper", (0, 0, 0), uv=0.2)
    uv01(ob, 0, 2)
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.05, 0.012, "M_A5P_Candle", seg=6)
    mb.cyl(0, 0, 0.05, 0.058, 0.002, "M_A5P_Wick", seg=3)
    obj(mb, "Candle", (0, 0, 0.02), uv=0.2)
    fx("FX_Candle", (0, 0, 0.085))
    anchor("ANCHOR_Hold", (0, 0, 0.06), 0.05)


def build_flag_mend_kit():
    """C2 补旗套件（400 面以内）：Needle 大号缝旗针（原点在针中）、Thread 红线团 + 线头（原点在线团底）、Patch 补布（新布，
    0..1 UV，平放；补到旗上时整块移过去）、Scissors 剪刀（原点在轴钉）。ANCHOR_Use 站在旗案前的位置（-Y 0.55 m）。"""
    mb = K.MB()
    tb(mb, (-0.045, 0, 0.003), (0.045, 0, 0.003), 0.0015, "M_A5P_Needle", seg=4, r1=0.0006)
    ring_x(mb, (-0.05, 0, 0.003), 0.004, 0.0009, "M_A5P_Needle", seg=6, axis="z")
    obj(mb, "Needle", (0.12, -0.08, 0), uv=0.2)
    mb = K.MB()
    el(mb, (0, 0, 0.022), 0.03, 0.03, 0.022, "M_A5P_Thread", seg=8, rings=4)
    for k in range(3):                                                                    # 缠线纹
        ring_x(mb, (0, 0, 0.012 + k * 0.01), 0.03 - abs(k - 1) * 0.004, 0.0015, "M_A5P_ClothRed", seg=8, axis="z")
    tb(mb, (0.025, 0, 0.02), (0.09, -0.02, 0.002), 0.0012, "M_A5P_Thread", seg=3)
    obj(mb, "Thread", (0.0, 0.08, 0), uv=0.2)
    mb = K.MB()
    rng = random.Random(51)
    sheet(mb, -0.14, -0.1, 0.14, 0.1, 4, 3, lambda x, y: 0.003 + 0.002 * math.sin(x * 20) * math.cos(y * 17), "M_A5P_ClothRed", t=0.002)
    ob = obj(mb, "Patch", (-0.12, -0.02, 0), uv=0.2)
    uv01(ob, 0, 1)
    del rng
    mb = K.MB()                                                                           # 中式剪刀：两片刃 + 两个圆环柄
    for s in (-1, 1):
        with mb.at(0, 0, 0.003 + (0.002 if s > 0 else 0), rz=s * 9):
            mb.prism([(0.0, -0.006), (0.11, -0.001), (0.11, 0.001), (0.0, 0.006)], "z", 0, 0.002, "M_A5P_Steel")
            ring_x(mb, (-0.045, s * 0.012, 0.001), 0.022, 0.003, "M_A5P_Iron", seg=8, axis="z")
            tb(mb, (0.0, 0.0, 0.001), (-0.025, s * 0.012, 0.001), 0.003, "M_A5P_Iron", seg=4)
    obj(mb, "Scissors", (0.08, 0.1, 0), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.55, 0))


def build_incense_tray():
    """B2 上香 · 香盘 / 香筒（250 面以内）：Tray 朱漆圆香盘（内置竹香筒、一只小炉），Incense_01..03 三炷线香（原点在香脚，
    竖立在香筒里，取出插到大香炉 PROP_A5_IncenseBurner 的 ANCHOR_Insert），Ash 小炉里的香灰（可隐藏 / 加厚）。FX_Tip_01..03 香头。"""
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.012, 0.16, "M_A5P_Lacquer", seg=12)
    mb.cyl(0, 0, 0.012, 0.03, 0.17, "M_A5P_Lacquer", seg=12, r_top=0.18)
    mb.cyl(0.08, 0.0, 0.012, 0.13, 0.03, "M_A5P_Bamboo", seg=8)                          # 香筒
    mb.cyl(-0.06, 0.03, 0.012, 0.05, 0.045, "M_A5P_Bronze", seg=8, r_top=0.055)        # 小香炉
    obj(mb, "Tray", (0, 0, 0), uv=0.2)
    for k in range(3):
        mb = K.MB()
        mb.cyl(0, 0, 0, 0.24, 0.0022, "M_A5P_Incense", seg=3)
        mb.cyl(0, 0, 0.24, 0.255, 0.0026, "M_A5P_IncenseTip", seg=3)
        obj(mb, f"Incense_0{k + 1}", (0.08 + (k - 1) * 0.008, (k - 1) * 0.006, 0.02), uv=0.2)
        fx(f"FX_Tip_0{k + 1}", (0.08 + (k - 1) * 0.008, (k - 1) * 0.006, 0.275))
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.01, 0.042, "M_A5P_Ash", seg=8, r_top=0.03)
    obj(mb, "Ash", (-0.06, 0.03, 0.04), uv=0.2)
    anchor("ANCHOR_Hold", (0.08, 0, 0.1), 0.05)


def build_procession_placard():
    """E1 起驾 · 巡游牌 / 引路牌（350 面以内）：Pole 2.6 m 朱杆（原点在杆底），Board 牌面（竖长 0.52 × 1.0，黑底金边框，正面 0..1 UV
    写「永昌堡 中元巡境」，背面同字镜像），Tassel 牌下两角红穗。ANCHOR_Grip 双手握杆处 1.1 m。"""
    mb = K.MB()
    mb.cyl(0, 0, 0, 2.6, 0.022, "M_A5P_Lacquer", seg=6)
    mb.cyl(0, 0, 2.6, 2.7, 0.03, "M_A5P_Gold", seg=6, r_top=0.0)
    obj(mb, "Pole", (0, 0, 0), uv=0.3)
    zb = 1.45
    mb = K.MB()
    mb.box(-0.28, -0.03, zb, 0.28, 0.03, zb + 1.06, "M_A5P_Gold")
    mb.box(-0.3, -0.035, zb + 1.06, 0.3, 0.035, zb + 1.12, "M_A5P_Lacquer")             # 牌头
    mb.box(-0.3, -0.035, zb - 0.06, 0.3, 0.035, zb, "M_A5P_Lacquer")
    obj(mb, "Board", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                             # 牌面（前后两片，0..1 UV，背面镜像）
    b = mb.addv([(-0.25, -0.032, zb + 0.03), (0.25, -0.032, zb + 0.03), (0.25, -0.032, zb + 1.03), (-0.25, -0.032, zb + 1.03),
                 (0.25, 0.032, zb + 0.03), (-0.25, 0.032, zb + 0.03), (-0.25, 0.032, zb + 1.03), (0.25, 0.032, zb + 1.03)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_LacquerBlack")
    mb.face([b + 4, b + 5, b + 6, b + 7], "M_A5P_LacquerBlack")
    ob = obj(mb, "Board_Face", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2, flip_axis=(1, 1))
    mb = K.MB()
    for sx in (-1, 1):
        tb(mb, (sx * 0.27, 0, zb - 0.06), (sx * 0.27, 0, zb - 0.16), 0.004, "M_A5P_ClothYellow", seg=3)
        mb.cyl(sx * 0.27, 0, zb - 0.42, zb - 0.16, 0.03, "M_A5P_ClothRed", seg=6, r_top=0.012)
    obj(mb, "Tassel", (0, 0, 0), uv=0.3)
    anchor("ANCHOR_Grip", (0, 0, 1.1), 0.06)


def build_street_altar():
    """E3 路祭复礼 · 路祭小案（500 面以内）：Table 方桌 0.9 × 0.6 × 0.82，Cloth 红桌围（正面一块 0..1 UV 写「路祭」，原点在桌面前沿），
    Censer 小铜炉（原点在炉底），Candle_L/R 红烛（原点在烛台底）。ANCHOR_Kneel 跪拜位、ANCHOR_Use 站位、ANCHOR_Eulogy 祭文放置点、
    ANCHOR_Bowl 空碗位（空椅放在桌左侧，见 PROP_A5_MourningChair）。FX_Incense、FX_Candle_L/R。"""
    H = 0.82
    mb = K.MB()
    mb.box(-0.45, -0.3, H - 0.04, 0.45, 0.3, H, "M_A5P_WoodDark")
    for sx in (-1, 1):
        for sy in (-1, 1):
            mb.box(sx * 0.41 - 0.03, sy * 0.26 - 0.03, 0, sx * 0.41 + 0.03, sy * 0.26 + 0.03, H - 0.04, "M_A5P_WoodDark")
        mb.box(sx * 0.41 - 0.02, -0.26, 0.15, sx * 0.41 + 0.02, 0.26, 0.19, "M_A5P_WoodDark")
    mb.box(-0.41, 0.24, 0.15, 0.41, 0.28, 0.19, "M_A5P_WoodDark")
    obj(mb, "Table", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.47, -0.32, 0.1, 0.47, -0.31, H + 0.005, "M_A5P_ClothRed")                    # 前围（贴字片另做）
    for sx in (-1, 1):
        mb.box(sx * 0.46 - 0.005, -0.31, 0.25, sx * 0.46 + 0.005, 0.3, H, "M_A5P_ClothRed")
    mb.box(-0.47, -0.325, H - 0.1, 0.47, -0.32, H - 0.02, "M_A5P_ClothYellow")
    ob = obj(mb, "Cloth", (0, 0, 0), uv=0.3)
    mb = K.MB()
    b = mb.addv([(-0.3, -0.326, 0.2), (0.3, -0.326, 0.2), (0.3, -0.326, H - 0.12), (-0.3, -0.326, H - 0.12)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_ClothRed")
    ob = obj(mb, "Cloth_Face", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2)
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.05, 0.0), (0.075, 0.03), (0.08, 0.08), (0.07, 0.09), (0.0, 0.085)], "M_A5P_Bronze", seg=10)
    for k in range(3):
        a = 2 * math.pi * k / 3
        mb.box(0.055 * math.cos(a) - 0.008, 0.055 * math.sin(a) - 0.008, -0.025, 0.055 * math.cos(a) + 0.008,
               0.055 * math.sin(a) + 0.008, 0.005, "M_A5P_BronzeDark")
    for sx in (-1, 1):
        mb.box(sx * 0.085 - 0.006, -0.008, 0.07, sx * 0.085 + 0.006, 0.008, 0.11, "M_A5P_Bronze")
    obj(mb, "Censer", (0, 0.06, H + 0.025), uv=0.2)
    for s, x in (("L", 0.3), ("R", -0.3)):
        mb = K.MB()
        mb.cyl(0, 0, 0, 0.02, 0.045, "M_A5P_Brass", seg=8)
        mb.cyl(0, 0, 0.02, 0.1, 0.01, "M_A5P_Brass", seg=6)
        mb.cyl(0, 0, 0.1, 0.11, 0.035, "M_A5P_Brass", seg=8)
        mb.cyl(0, 0, 0.11, 0.25, 0.016, "M_A5P_Candle", seg=6)
        obj(mb, f"Candle_{s}", (x, 0.08, H), uv=0.2)
        fx(f"FX_Candle_{s}", (x, 0.08, H + 0.27))
    fx("FX_Incense", (0, 0.06, H + 0.14))
    anchor("ANCHOR_Kneel", (0, -0.75, 0))
    anchor("ANCHOR_Use", (0, -0.6, 0))
    anchor("ANCHOR_Eulogy", (0, -0.12, H))
    anchor("ANCHOR_Bowl", (0.22, -0.12, H))


def build_genealogy_cloth():
    """A3 展谱 / A5 压平 · 修谱垫布（200 面以内）：Felt 深灰毛毡 0.72 × 0.48（铺在 ENV_RepairTable 的毡上再加一层，原点在底面中心），
    Ruler 铜镇尺（原点在尺底中心），Weight 两块方镇石合成一件（原点在底中心）。ANCHOR_Book 谱摊开的位置（毡中心偏后）。"""
    mb = K.MB()
    sheet(mb, -0.36, -0.24, 0.36, 0.24, 6, 4, lambda x, y: 0.004 + 0.0015 * math.sin(x * 9 + y * 5), "M_A5P_Felt", t=0.004,
          side_mat="M_A5P_FeltLight")
    mb.box(-0.36, -0.24, 0.0, -0.33, 0.24, 0.0045, "M_A5P_FeltLight")
    obj(mb, "Felt", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.22, -0.016, 0, 0.22, 0.016, 0.014, "M_A5P_Brass")
    mb.box(-0.04, -0.008, 0.014, 0.04, 0.008, 0.024, "M_A5P_Brass")
    obj(mb, "Ruler", (0, 0.2, 0.008), uv=0.2)
    mb = K.MB()
    for x in (-0.3, 0.3):
        mb.box(x - 0.03, -0.03, 0, x + 0.03, 0.03, 0.035, "M_A5P_StoneDark")
        mb.box(x - 0.012, -0.012, 0.035, x + 0.012, 0.012, 0.045, "M_A5P_Stone")
    obj(mb, "Weight", (0, -0.17, 0.008), uv=0.2)
    anchor("ANCHOR_Book", (0, 0.02, 0.009), 0.05)


# ================================================================= P1 · §3.1（8 件）
def build_lantern_string():
    """跨街灯笼串（模块化，跨 6.4 m 街）：Line 两端钩 + 下垂麻绳，Lantern_01..05 五盏红灯笼（各自原点在提钩，可单独亮灭），
    FX_Lantern_01..05 灯心。原点在跨中地面；两端挂点在 x = ±3.2、高 4.4 m，中点垂到 4.0 m。整件 NOCOL_ 不加碰撞。"""
    n, span, zt, sag = 5, 3.2, 4.4, 0.4
    mb = K.MB()
    pts = []
    for i in range(17):
        t = i / 16
        x = -span + 2 * span * t
        pts.append((x, 0.0, zt - sag * (1 - (2 * t - 1) ** 2)))
    for p, q in zip(pts, pts[1:]):
        tb(mb, p, q, 0.006, "M_A5P_Rope", seg=4)
    for sx in (-1, 1):
        mb.box(sx * span - 0.03, -0.03, zt - 0.05, sx * span + 0.03, 0.03, zt + 0.05, "M_A5P_Iron")
    obj(mb, "NOCOL_Line", (0, 0, 0), uv=0.3)
    for k in range(n):
        t = (k + 1) / (n + 1)
        x = -span + 2 * span * t
        z = zt - sag * (1 - (2 * t - 1) ** 2)
        mb = K.MB()
        tb(mb, (0, 0, 0), (0, 0, -0.12), 0.004, "M_A5P_Rope", seg=3)
        lantern(mb, 0, 0, -0.12, r=0.16, hgt=0.24)
        obj(mb, f"NOCOL_Lantern_0{k + 1}", (x, 0, z), uv=0.3)
        fx(f"FX_Lantern_0{k + 1}", (x, 0, z - 0.27))


def build_firecracker():
    """E1 起驾鞭炮挂点：Pole 3.0 m 竹竿斜插在石墩里（原点在墩底），String 一挂鞭炮（原点在竿梢挂钩，1.4 m 长，红纸卷两列交错），
    Fuse 引线（String 末端），FX_Firecracker 鞭炮中段（炸响 / 烟），FX_Fuse 引线头。ANCHOR_Light 点引线的站位。"""
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.25, 0.16, "M_A5P_Stone", seg=8, r_top=0.13)
    tb(mb, (0, 0, 0.1), (0.0, -0.9, 2.85), 0.025, "M_A5P_Bamboo", seg=6, r1=0.016)
    for z in (0.7, 1.4, 2.1):                                                                # 竹节
        t = (z - 0.1) / 2.75
        mb.cyl(0, -0.9 * t, 0.1 + 2.75 * t - 0.01, 0.1 + 2.75 * t + 0.01, 0.027, "M_A5P_BambooDark", seg=6)
    obj(mb, "Pole", (0, 0, 0), uv=0.3)
    top = (0.0, -0.9, 2.85)
    mb = K.MB()
    tb(mb, (0, 0, 0), (0, 0, -1.4), 0.004, "M_A5P_Rope", seg=3)
    for i in range(14):
        z = -0.06 - i * 0.095
        for s in (-1, 1):
            with mb.at(s * 0.018, 0, z, ry=s * 35):
                mb.cyl(0, 0, -0.03, 0.03, 0.009, "M_A5P_PaperRed", seg=5)
    obj(mb, "String", top, uv=0.2)
    mb = K.MB()
    tb(mb, (0, 0, 0), (0.02, 0, -0.12), 0.0015, "M_A5P_PaperYellow", seg=3)
    obj(mb, "Fuse", (top[0], top[1], top[2] - 1.4), uv=0.2)
    fx("FX_Firecracker", (top[0], top[1], top[2] - 0.7))
    fx("FX_Fuse", (top[0] + 0.02, top[1], top[2] - 1.52))
    anchor("ANCHOR_Light", (0.0, -1.5, 0))


def build_flag_patch():
    """C2 / G11 残旗补丁 · 姓氏贴布：Patch_01..03 三块不同颜色的方补（新红 / 旧红 / 靛蓝，平放，0..1 UV），Patch_Name 圆形姓氏贴布
    （白底，0..1 UV 写「王」），NOCOL_Thread 两段散线。原点在叠放处地面（放旗案上用）。"""
    mats = ("M_A5P_FlagRed", "M_A5P_ClothRedOld", "M_A5P_ClothIndigo")
    for k, (x, y, w, d, rz) in enumerate(((-0.12, 0.0, 0.11, 0.08, 8), (0.02, 0.05, 0.09, 0.07, -14), (0.1, -0.05, 0.08, 0.1, 22))):
        mb = K.MB()
        with mb.at(0, 0, 0, rz=rz):
            sheet(mb, -w, -d, w, d, 2, 2, lambda xx, yy: 0.002, mats[k], t=0.0015)
        ob = obj(mb, f"Patch_0{k + 1}", (x, y, 0.0), uv=0.2)
        uv01(ob, 0, 1)
    mb = K.MB()
    pts = [(0.075 * math.cos(2 * math.pi * i / 14), 0.075 * math.sin(2 * math.pi * i / 14)) for i in range(14)]
    plate(mb, pts, 0, 0.002, "M_A5P_ClothWhite")
    ob = obj(mb, "Patch_Name", (0.0, -0.14, 0.003), uv=0.2)
    uv01(ob, 0, 1)
    mb = K.MB()
    tb(mb, (-0.2, -0.1, 0.002), (-0.08, -0.16, 0.002), 0.001, "M_A5P_Thread", seg=3)
    tb(mb, (0.16, 0.08, 0.002), (0.22, 0.14, 0.002), 0.001, "M_A5P_ThreadWhite", seg=3)
    obj(mb, "NOCOL_Thread", (0, 0, 0), uv=0.2)


def build_dragon_spare():
    """龙灯备用节 / 灯面换字：Stand 竹木架（两个 Y 形叉），Seg_Spare 一节备用龙身（与 PROP_DragonLantern 的节同尺寸：直径 0.6、长 0.64，
    原点在提杆底，平放在架上时杆朝下斜插地），Face_Spare_01..02 两块待换的灯面（0..1 UV，平靠在架边）。D2 接灯 / D3 拼字。"""
    mb = K.MB()
    for x in (-0.45, 0.45):
        tb(mb, (x, 0.0, 0.0), (x, 0.0, 0.62), 0.02, "M_A5P_Bamboo", seg=5)
        tb(mb, (x, 0.0, 0.62), (x, -0.12, 0.8), 0.015, "M_A5P_Bamboo", seg=5)
        tb(mb, (x, 0.0, 0.62), (x, 0.12, 0.8), 0.015, "M_A5P_Bamboo", seg=5)
        mb.box(x - 0.1, -0.1, 0, x + 0.1, 0.1, 0.03, "M_A5P_WoodDark")
    obj(mb, "Stand", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                            # 节：沿 X 躺在架上（灯身轴 = X）
    with mb.at(0, 0, 0, ry=90):
        mb.cyl(0, 0, -0.32, 0.32, 0.3, "M_A5P_ClothGreen", seg=8)
        for zz in (-0.34, 0.3):
            mb.cyl(0, 0, zz, zz + 0.04, 0.32, "M_A5P_Gold", seg=8)
    tb(mb, (0, 0, -0.3), (0, 0.0, -0.72), 0.02, "M_A5P_Bamboo", seg=6)
    obj(mb, "Seg_Spare", (0, 0, 1.08), uv=0.3)
    for k in range(2):
        mb = K.MB()
        b = mb.addv([(-0.22, 0, 0), (0.22, 0, 0), (0.22, 0, 0.4), (-0.22, 0, 0.4)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A5P_PaperWhite")
        mb.face([b + 3, b + 2, b + 1, b], "M_A5P_PaperWhite")
        mb.box(-0.23, -0.006, -0.01, 0.23, 0.006, 0.0, "M_A5P_Bamboo")
        mb.box(-0.23, -0.006, 0.4, 0.23, 0.006, 0.41, "M_A5P_Bamboo")
        ob = obj(mb, f"Face_Spare_0{k + 1}", (0.75 + k * 0.08, -0.18 - k * 0.06, 0.0), uv=0.3)
        ob.rotation_euler = (math.radians(-12), 0, math.radians(-20 + k * 10))
        uv01(ob, 0, 2)
    anchor("ANCHOR_Use", (0, -0.7, 0))


def build_offering_cover():
    """路祭供桌红围 / 桌裙：套在 PROP_Offering 的 Table（1.6 × 0.7 × 0.86）上。Skirt 三面桌裙（正面下摆分三幅、带黄边，
    正中一块 0..1 UV 的绣片 Skirt_Face），Runner 桌面红布条（从桌面中线垂到前沿）。原点 = 供桌原点（地面中心）。"""
    H = 0.86
    mb = K.MB()
    for k in range(3):                                                                        # 正面三幅（中间那幅略长）
        x0, x1 = -0.83 + k * 0.553, -0.83 + (k + 1) * 0.553
        mb.box(x0, -0.39, 0.06 if k == 1 else 0.12, x1 - 0.004, -0.375, H + 0.01, "M_A5P_ClothRed")
        mb.box(x0, -0.393, 0.06 if k == 1 else 0.12, x1 - 0.004, -0.39, (0.1 if k == 1 else 0.16), "M_A5P_ClothYellow")
    for sx in (-1, 1):
        mb.box(sx * 0.83 - 0.008, -0.375, 0.2, sx * 0.83 + 0.008, 0.37, H + 0.01, "M_A5P_ClothRed")
    mb.box(-0.84, -0.395, H - 0.15, 0.84, -0.39, H - 0.05, "M_A5P_ClothYellow")
    obj(mb, "Skirt", (0, 0, 0), uv=0.3)
    mb = K.MB()
    b = mb.addv([(-0.24, -0.396, 0.2), (0.24, -0.396, 0.2), (0.24, -0.396, 0.62), (-0.24, -0.396, 0.62)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_ClothRed")
    ob = obj(mb, "Skirt_Face", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2)
    mb = K.MB()
    mb.box(-0.16, -0.36, H + 0.001, 0.16, 0.36, H + 0.006, "M_A5P_ClothRed")
    mb.box(-0.16, -0.368, H - 0.22, 0.16, -0.36, H + 0.006, "M_A5P_ClothRed")
    obj(mb, "Runner", (0, 0, 0), uv=0.3)


def build_road_mark():
    """巡游路线地标 / 路旗：Stone 方石墩（原点地面，墩顶有插孔），Stake 1.6 m 竹签插在墩里，Flag 三角路旗（0..1 UV 写「巡」，
    背面镜像）。沿主街每隔 9 m 一件，团结里按 ANCHOR_A5_Route_NN 摆。"""
    mb = K.MB()
    mb.box(-0.15, -0.15, 0, 0.15, 0.15, 0.22, "M_A5P_Stone")
    mb.box(-0.12, -0.12, 0.22, 0.12, 0.12, 0.26, "M_A5P_StoneDark")
    obj(mb, "Stone", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.cyl(0, 0, 0.1, 1.7, 0.014, "M_A5P_Bamboo", seg=5)
    obj(mb, "Stake", (0, 0, 0), uv=0.3)
    mb = K.MB()
    b = mb.addv([(0.015, 0, 1.15), (0.015, 0, 1.65), (0.55, 0, 1.4)])
    mb.face([b, b + 1, b + 2], "M_A5P_FlagYellow")
    mb.face([b + 2, b + 1, b], "M_A5P_FlagYellow")
    for i in range(5):                                                                        # 锯齿边
        z = 1.15 + i * 0.1
        t = (z - 1.15) / 0.5
        xe = 0.015 + 0.54 * (1 - abs(2 * t - 1))
        mb.prism([(xe - 0.02, z), (xe + 0.03, z + 0.05), (xe - 0.02, z + 0.1)], "y", -0.002, 0.002, "M_A5P_FlagRed")
    ob = obj(mb, "Flag", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2, flip_axis=(1, 1))


def build_incense_burner():
    """B2 上香 · 庙前大香炉（三足双耳鼎式，高 1.25 m）：Burner 炉身 + 三足 + 双耳 + 炉盖狮钮（原点地面），Ash 炉口香灰面
    （原点在灰面，可升高），ANCHOR_Insert 插香点（灰面中心），FX_Smoke 炉口烟，ANCHOR_Use 上香站位（-Y 0.9 m）。"""
    mb = K.MB()
    z0 = 0.38
    revolve(mb, [(0.0, z0), (0.3, z0), (0.42, z0 + 0.12), (0.46, z0 + 0.36), (0.44, z0 + 0.5), (0.47, z0 + 0.54),
                 (0.47, z0 + 0.58), (0.4, z0 + 0.56), (0.38, z0 + 0.4), (0.0, z0 + 0.4)], "M_A5P_Bronze", seg=14)
    for k in range(3):                                                                         # 三足（兽蹄）
        a = 2 * math.pi * k / 3 + math.pi / 2
        x, y = 0.3 * math.cos(a), 0.3 * math.sin(a)
        tb(mb, (x, y, z0 + 0.05), (x * 1.15, y * 1.15, 0.08), 0.06, "M_A5P_BronzeDark", seg=6, r1=0.045)
        el(mb, (x * 1.17, y * 1.17, 0.06), 0.07, 0.07, 0.06, "M_A5P_BronzeDark", seg=6, rings=3, zmin=0.0)
    for sx in (-1, 1):                                                                         # 双耳（立耳）
        mb.box(sx * 0.42 - 0.03, -0.12, z0 + 0.56, sx * 0.42 + 0.03, -0.08, z0 + 0.82, "M_A5P_Bronze")
        mb.box(sx * 0.42 - 0.03, 0.08, z0 + 0.56, sx * 0.42 + 0.03, 0.12, z0 + 0.82, "M_A5P_Bronze")
        mb.box(sx * 0.42 - 0.03, -0.12, z0 + 0.78, sx * 0.42 + 0.03, 0.12, z0 + 0.84, "M_A5P_Bronze")
    for k in range(4):                                                                         # 腹部饕餮纹（凸条）
        a = 2 * math.pi * (k + 0.5) / 4
        mb.box(0.45 * math.cos(a) - 0.06, 0.45 * math.sin(a) - 0.06, z0 + 0.2, 0.45 * math.cos(a) + 0.06,
               0.45 * math.sin(a) + 0.06, z0 + 0.32, "M_A5P_BronzeDark")
    mb.cyl(0, 0, 0, 0.06, 0.62, "M_A5P_StoneDark", seg=10)                                    # 石座
    obj(mb, "Burner", (0, 0, 0), uv=0.4)
    mb = K.MB()
    mb.cyl(0, 0, -0.03, 0.0, 0.39, "M_A5P_Ash", seg=12, r_top=0.37)
    rng = random.Random(55)
    for _ in range(14):                                                                        # 香脚
        a, r = rng.uniform(0, 2 * math.pi), rng.uniform(0.05, 0.33)
        h = rng.uniform(0.03, 0.12)
        mb.box(r * math.cos(a) - 0.002, r * math.sin(a) - 0.002, 0, r * math.cos(a) + 0.002, r * math.sin(a) + 0.002, h, "M_A5P_Incense")
    obj(mb, "Ash", (0, 0, z0 + 0.5), uv=0.3)
    anchor("ANCHOR_Insert", (0, -0.05, z0 + 0.5))
    fx("FX_Smoke", (0, 0, z0 + 0.62))
    anchor("ANCHOR_Use", (0, -0.9, 0))
    mb = K.MB()
    mb.cyl(0, 0, 0, 1.0, 0.55, "M_A5P_Stone", seg=8)
    obj(mb, "COL_Burner", (0, 0, 0))


def build_crowd_prop():
    """群众手持件（三件并排平放，各自原点在握点，挂 SOCKET_Hand_R 零变换即可：握点在原点、物件朝 +Z）：
    SmallFlag 小三角旗（0.7 m 竹杆，0..1 UV），HandLantern 提灯（0.8 m 竹竿 + 竿头圆灯笼，FX_HandLantern），PaperFan 蒲扇。"""
    mb = K.MB()
    mb.cyl(0, 0, -0.12, 0.6, 0.008, "M_A5P_Bamboo", seg=5)
    b = mb.addv([(0.008, 0, 0.3), (0.008, 0, 0.6), (0.34, 0, 0.45)])
    mb.face([b, b + 1, b + 2], "M_A5P_FlagRed")
    mb.face([b + 2, b + 1, b], "M_A5P_FlagRed")
    ob = obj(mb, "SmallFlag", (-0.4, 0, 0.12), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, -0.1, 0.7, 0.009, "M_A5P_Bamboo", seg=5)
    tb(mb, (0, 0, 0.7), (0.0, -0.18, 0.74), 0.007, "M_A5P_Bamboo", seg=4)
    tb(mb, (0, -0.18, 0.74), (0, -0.18, 0.66), 0.003, "M_A5P_Rope", seg=3)
    lantern(mb, 0, -0.18, 0.66, r=0.09, hgt=0.14)
    obj(mb, "HandLantern", (0.0, 0, 0.1), uv=0.2)
    fx("FX_HandLantern", (0.0, -0.18, 0.1 + 0.55))
    mb = K.MB()
    mb.cyl(0, 0, -0.1, 0.12, 0.01, "M_A5P_Bamboo", seg=5)
    pts = [(0.15 * math.cos(a) * 0.9, 0.22 + 0.15 * math.sin(a)) for a in [math.pi * (-0.15 + 1.3 * i / 10) for i in range(11)]]
    pts = [(0, 0.11)] + pts
    mb.prism([(x, z) for x, z in pts], "y", -0.002, 0.002, "M_A5P_Bamboo")
    obj(mb, "PaperFan", (0.4, 0, 0.1), uv=0.2)
    del ob


# ================================================================= 文化场景 P1 · 文化细化 §7.1（12 件）
def build_sewing_basket():
    """G1 林阿婆穿针补旗 · 针线篮：Basket 竹编圆篮（敞口，原点地面），Cloth_01 叠好的红布、Cloth_02 搭在篮沿的旧旗角，
    Scissors 剪刀、Spool 线板（缠白线）、Needle 针（原点在针中）。ANCHOR_Sit 林阿婆坐门槛的位置（+Y 0.45 m，面朝 -Y）。"""
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.02, 0.2, "M_A5P_BambooDark", seg=12)
    seg = 12
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        b = mb.addv([(0.2 * math.cos(a0), 0.2 * math.sin(a0), 0.02), (0.2 * math.cos(a1), 0.2 * math.sin(a1), 0.02),
                     (0.24 * math.cos(a1), 0.24 * math.sin(a1), 0.14), (0.24 * math.cos(a0), 0.24 * math.sin(a0), 0.14)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Bamboo")
        mb.face([b + 3, b + 2, b + 1, b], "M_A5P_Bamboo")
    ring_x(mb, (0, 0, 0.14), 0.24, 0.012, "M_A5P_BambooDark", seg=12, axis="z")
    obj(mb, "Basket", (0, 0, 0), uv=0.3)
    mb = K.MB()
    for k in range(3):
        mb.box(-0.11, -0.08, 0.02 + k * 0.022, 0.11, 0.08, 0.04 + k * 0.022, ("M_A5P_ClothRed", "M_A5P_ClothBlue", "M_A5P_ClothWhite")[k])
    obj(mb, "Cloth_01", (0, 0, 0.0), uv=0.2)
    mb = K.MB()
    sheet(mb, -0.12, -0.1, 0.12, 0.1, 4, 3, lambda x, y: 0.14 - max(0, x) * 0.9 + 0.01 * math.sin(y * 30), "M_A5P_FlagOld", t=0.003)
    obj(mb, "Cloth_02", (0.14, 0.02, 0.0), uv=0.2)
    mb = K.MB()
    with mb.at(0, 0, 0, rz=0):
        for s in (-1, 1):
            with mb.at(0, 0, 0.002, rz=s * 8):
                mb.prism([(0.0, -0.005), (0.09, -0.001), (0.09, 0.001), (0.0, 0.005)], "z", 0, 0.002, "M_A5P_Steel")
                ring_x(mb, (-0.035, s * 0.01, 0.001), 0.018, 0.0025, "M_A5P_Iron", seg=6, axis="z")
    obj(mb, "Scissors", (-0.08, -0.06, 0.09), uv=0.2)
    mb = K.MB()
    mb.box(-0.03, -0.012, 0, 0.03, 0.012, 0.06, "M_A5P_WoodNew")
    mb.box(-0.022, -0.014, 0.012, 0.022, 0.014, 0.048, "M_A5P_ThreadWhite")
    obj(mb, "Spool", (0.06, -0.08, 0.09), uv=0.2)
    mb = K.MB()
    tb(mb, (-0.035, 0, 0), (0.035, 0, 0), 0.0012, "M_A5P_Needle", seg=4, r1=0.0005)
    obj(mb, "Needle", (0.0, -0.1, 0.11), uv=0.2)
    anchor("ANCHOR_Sit", (0, 0.45, 0))


def build_carpenter_bench():
    """G3 陈师傅 · 木匠凳 / 锯 / 凿 / 墨斗：Bench 长条木马凳（1.6 m，原点地面），Plank 凳上一块待刨的新木板，Saw 中式框锯（原点在把手），
    Chisel 凿子、InkLine 墨斗（原点底面），NOCOL_Shavings 地上的刨花。ANCHOR_Use 站位（-Y 0.6 m）。"""
    mb = K.MB()
    mb.box(-0.8, -0.12, 0.5, 0.8, 0.12, 0.58, "M_A5P_Wood")
    for sx in (-1, 1):
        for sy in (-1, 1):
            tb(mb, (sx * 0.62, sy * 0.06, 0.5), (sx * 0.7, sy * 0.2, 0.0), 0.025, "M_A5P_WoodDark", seg=4)
        mb.box(sx * 0.66 - 0.02, -0.15, 0.2, sx * 0.66 + 0.02, 0.15, 0.24, "M_A5P_WoodDark")
    obj(mb, "Bench", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.7, -0.1, 0, 0.7, 0.1, 0.04, "M_A5P_WoodNew")
    obj(mb, "Plank", (0, 0, 0.58), uv=0.3)
    mb = K.MB()                                                                                # 框锯：两立柄 + 横撑 + 锯条 + 绞绳
    for x in (-0.3, 0.3):
        mb.box(x - 0.015, -0.012, 0, x + 0.015, 0.012, 0.36, "M_A5P_WoodDark")
    mb.box(-0.3, -0.01, 0.17, 0.3, 0.01, 0.2, "M_A5P_Wood")
    mb.box(-0.32, -0.002, 0.03, 0.32, 0.002, 0.06, "M_A5P_Steel")
    tb(mb, (-0.3, 0, 0.34), (0.3, 0, 0.34), 0.004, "M_A5P_Rope", seg=3)
    ob = obj(mb, "Saw", (0.3, 0.6, 0.0), uv=0.2)
    ob.rotation_euler = (math.radians(-75), 0, math.radians(10))
    mb = K.MB()
    mb.box(-0.01, -0.07, 0, 0.01, 0.07, 0.012, "M_A5P_Steel")
    mb.cyl(0, 0.12, 0.006, 0.006, 0.014, "M_A5P_Wood", seg=6)
    with mb.at(0, 0.07, 0.006, rx=-90):
        mb.cyl(0, 0, 0, 0.1, 0.014, "M_A5P_Wood", seg=6)
    obj(mb, "Chisel", (-0.4, 0.04, 0.58), uv=0.2)
    mb = K.MB()
    mb.box(-0.07, -0.035, 0, 0.07, 0.035, 0.06, "M_A5P_WoodDark")
    mb.cyl(0.03, 0, 0.06, 0.07, 0.03, "M_A5P_InkBlack", seg=8)
    with mb.at(-0.03, 0, 0.03, rx=90):
        mb.cyl(0, 0, -0.036, 0.036, 0.028, "M_A5P_Wood", seg=8)
    obj(mb, "InkLine", (0.45, -0.02, 0.58), uv=0.2)
    mb = K.MB()
    rng = random.Random(53)
    for _ in range(18):
        x, y = rng.uniform(-0.8, 0.8), rng.uniform(-0.45, 0.45)
        with mb.at(x, y, 0.004, rz=rng.uniform(0, 180)):
            mb.box(-0.04, -0.012, 0, 0.04, 0.012, 0.008, "M_A5P_Shaving")
    obj(mb, "NOCOL_Shavings", (0, 0, 0), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.6, 0))


def build_new_tile_stack():
    """祠堂补瓦 · 新瓦 / 旧瓦：Stack_New 一垛新小青瓦（浅灰，侧立码放），Stack_Old 一垛拆下的旧瓦（深、带缺口、歪），
    Tile_Loose 单片新瓦（原点在瓦中，搬瓦 / 递瓦用）。新旧颜色不一样（文化细化 §2.1）。"""
    def tiles(mb, x0, n, mat, rng, chip=False):
        for i in range(n):
            x = x0 + i * 0.045
            rz = rng.uniform(-3, 3) if chip else 0
            with mb.at(x, 0, 0, rz=rz, ry=rng.uniform(-4, 4) if chip else 0):
                seg = 5
                for j in range(seg):                                                          # 弧形瓦片（竖立，弧面朝 +X）
                    a0, a1 = math.pi * j / seg, math.pi * (j + 1) / seg
                    p0 = (0.012 * math.sin(a0), -0.1 * math.cos(a0))
                    p1 = (0.012 * math.sin(a1), -0.1 * math.cos(a1))
                    mb.box(min(p0[0], p1[0]), min(p0[1], p1[1]), 0.0, max(p0[0], p1[0]) + 0.01, max(p0[1], p1[1]),
                           0.2 - (0.03 if chip and j == 2 and i % 3 == 0 else 0), mat)
    rng = random.Random(54)
    mb = K.MB()
    tiles(mb, -0.25, 12, "M_A5P_TileNew", rng)
    mb.box(-0.3, -0.13, -0.0, 0.3, 0.13, 0.0, "M_A5P_TileNew")
    obj(mb, "Stack_New", (-0.4, 0, 0), uv=0.2)
    mb = K.MB()
    tiles(mb, -0.2, 9, "M_A5P_TileOld", rng, chip=True)
    obj(mb, "Stack_Old", (0.45, 0.05, 0), uv=0.2)
    mb = K.MB()
    seg = 5
    for j in range(seg):
        a0, a1 = math.pi * j / seg, math.pi * (j + 1) / seg
        mb.box(-0.1 * math.cos(a0), -0.1, 0.012 * math.sin(a0), -0.1 * math.cos(a1), 0.1, 0.012 * math.sin(a1) + 0.01, "M_A5P_TileNew")
    obj(mb, "Tile_Loose", (0.0, -0.35, 0.0), uv=0.2)
    mb = K.MB()
    mb.box(-0.7, -0.15, 0, 0.75, 0.2, 0.22, "M_A5P_Stone")
    obj(mb, "COL_Tiles", (0, 0, 0))


def build_scaffold_small():
    """G3 抬梁 · 祠堂小脚手架（竹竿绑扎，2.4 × 1.2 × 3.2 m）：Frame 竖竿 + 横杆 + 斜撑 + 绑绳，Plank_01（1.6 m 高）/ Plank_02（2.8 m 高）
    两层踏板，Ladder 靠架竹梯，Beam 新梁（4.2 m 杉木，原点在梁中，搁在两只三脚木马 Trestle 上，抬梁时整根升到 ANCHOR_Beam_Up）。
    ANCHOR_Lift_L/R 两人抬梁站位，ANCHOR_Beam_Up 梁装上去的位置（高 3.4 m）。COL_Scaffold 立杆碰撞。"""
    W, D = 1.2, 0.6
    mb = K.MB()
    for x in (-W, 0.0, W):
        for y in (-D, D):
            tb(mb, (x, y, 0), (x, y, 3.2), 0.03, "M_A5P_Bamboo", seg=5)
            mb.box(x - 0.06, y - 0.06, 0, x + 0.06, y + 0.06, 0.04, "M_A5P_Stone")
    for z in (0.9, 1.6, 2.4, 2.8):
        for y in (-D, D):
            tb(mb, (-W - 0.1, y, z), (W + 0.1, y, z), 0.022, "M_A5P_Bamboo", seg=5)
        for x in (-W, 0.0, W):
            tb(mb, (x, -D - 0.08, z), (x, D + 0.08, z), 0.022, "M_A5P_Bamboo", seg=5)
            for y in (-D, D):                                                                   # 绑绳结
                mb.cyl(x, y, z - 0.03, z + 0.03, 0.036, "M_A5P_Rope", seg=5)
    for y in (-D, D):
        tb(mb, (-W, y, 0.2), (0.0, y, 2.4), 0.018, "M_A5P_BambooDark", seg=4)
        tb(mb, (0.0, y, 0.2), (W, y, 2.4), 0.018, "M_A5P_BambooDark", seg=4)
    obj(mb, "Frame", (0, 0, 0), uv=0.3)
    for k, z in enumerate((1.6, 2.8)):
        mb = K.MB()
        for j in range(3):
            mb.box(-W - 0.05, -D + 0.05 + j * 0.38, z + 0.022, W + 0.05, -D + 0.05 + j * 0.38 + 0.32, z + 0.06, "M_A5P_WoodOld")
        obj(mb, f"Plank_0{k + 1}", (0, 0, 0), uv=0.3)
    mb = K.MB()
    for x in (-0.22, 0.22):
        tb(mb, (x, -D - 0.9, 0), (x, -D - 0.05, 3.0), 0.022, "M_A5P_Bamboo", seg=5)
    for k in range(9):
        t = (k + 0.6) / 10
        tb(mb, (-0.22, -D - 0.9 + 0.85 * t, 3.0 * t), (0.22, -D - 0.9 + 0.85 * t, 3.0 * t), 0.014, "M_A5P_BambooDark", seg=4)
    obj(mb, "Ladder", (W + 0.5, 0, 0), uv=0.3)
    mb = K.MB()
    with mb.at(0, 0, 0, ry=90):
        mb.cyl(0, 0, -2.1, 2.1, 0.13, "M_A5P_WoodNew", seg=8)
    obj(mb, "Beam", (0, -1.4, 0.82), uv=0.3)
    mb = K.MB()
    for x in (-1.5, 1.5):
        for s in (-1, 1):
            tb(mb, (x, -1.4, 0.7), (x + s * 0.25, -1.4 - 0.2, 0.0), 0.03, "M_A5P_WoodDark", seg=4)
            tb(mb, (x, -1.4, 0.7), (x + s * 0.25, -1.4 + 0.2, 0.0), 0.03, "M_A5P_WoodDark", seg=4)
        mb.box(x - 0.08, -1.48, 0.62, x + 0.08, -1.32, 0.7, "M_A5P_WoodDark")
    obj(mb, "Trestle", (0, 0, 0), uv=0.3)
    anchor("ANCHOR_Lift_L", (1.0, -2.05, 0))
    anchor("ANCHOR_Lift_R", (-1.0, -2.05, 0))
    anchor("ANCHOR_Beam_Up", (0, 0.0, 3.4))
    mb = K.MB()
    for x in (-W, 0.0, W):
        for y in (-D, D):
            mb.box(x - 0.06, y - 0.06, 0, x + 0.06, y + 0.06, 3.2, "M_A5P_Stone")
    for x in (-1.5, 1.5):
        mb.box(x - 0.3, -1.65, 0, x + 0.3, -1.15, 0.7, "M_A5P_Stone")
    obj(mb, "COL_Scaffold", (0, 0, 0))


def build_water_queue():
    """G7 递水 / G13 分水 · 排队水桶 / 扁担：Bucket_01..03 三只木桶（原点桶底，01 装满水 Water_01），Pole 扁担（原点在中点，挑水时上肩），
    Bowl 粗瓷碗（原点碗底，递水时上手），Ladle 竹舀子（搭在 01 桶沿）。ANCHOR_Use 舀水站位。"""
    for k, (x, y, full) in enumerate(((0.0, 0.0, True), (0.42, 0.08, True), (-0.4, 0.12, False))):
        mb = K.MB()
        revolve(mb, [(0.0, 0.0), (0.15, 0.0), (0.17, 0.34), (0.155, 0.34), (0.135, 0.02), (0.0, 0.02)], "M_A5P_Wood", seg=10)
        for z in (0.06, 0.28):
            ring_x(mb, (0, 0, z), 0.165, 0.008, "M_A5P_Iron", seg=10, axis="z")
        for sx in (-1, 1):
            mb.box(sx * 0.17 - 0.015, -0.02, 0.3, sx * 0.17 + 0.015, 0.02, 0.44, "M_A5P_WoodDark")
        mb.box(-0.185, -0.015, 0.42, 0.185, 0.015, 0.45, "M_A5P_WoodDark")
        obj(mb, f"Bucket_0{k + 1}", (x, y, 0), uv=0.3)
        if full:
            mb = K.MB()
            mb.cyl(0, 0, 0, 0.005, 0.16, "M_A5P_Water", seg=10)
            obj(mb, f"NOCOL_Water_0{k + 1}", (x, y, 0.3), uv=0.3)
    mb = K.MB()
    with mb.at(0, 0, 0, ry=90):
        mb.cyl(0, 0, -0.8, 0.8, 0.025, "M_A5P_Bamboo", seg=6)
    for sx in (-1, 1):
        mb.box(sx * 0.78 - 0.01, -0.01, -0.03, sx * 0.78 + 0.01, 0.01, 0.03, "M_A5P_Iron")
    ob = obj(mb, "Pole", (0.0, -0.4, 0.03), uv=0.3)
    ob.rotation_euler = (0, 0, math.radians(15))
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.035, 0.0), (0.04, 0.012), (0.07, 0.06), (0.064, 0.062), (0.035, 0.016), (0.0, 0.016)],
            "M_A5P_Porcelain", seg=10)
    obj(mb, "Bowl", (-0.25, -0.25, 0.0), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.08, 0.04, "M_A5P_Bamboo", seg=8)
    tb(mb, (0.035, 0, 0.06), (0.35, 0, 0.2), 0.008, "M_A5P_Bamboo", seg=4)
    obj(mb, "Ladle", (0.0, 0.0, 0.34), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.6, 0))


def build_seek_wall():
    """G8 / 文化细化 §2.2 · 寻人墙 / 告示 / 浆糊（贴墙件：原点在墙面 y=0 底边中点，几何在 y<0）：Board 墙上一块旧木告示板（2.4 × 1.4，
    带小檐），Notice_01..06 寻人启事（0..1 UV，大小不一、有的翘角），Notice_Zhongyuan 中元告示（新贴，一角被雨打湿下垂），
    PasteBucket 浆糊桶 + Brush 刷子（原点在柄中，放在桶沿）。ANCHOR_Use 站位（-Y 0.8 m）。"""
    mb = K.MB()
    mb.box(-1.25, -0.06, 0.8, 1.25, 0.0, 2.3, "M_A5P_WoodOld")
    mb.box(-1.35, -0.3, 2.3, 1.35, 0.0, 2.36, "M_A5P_WoodDark")                               # 小檐
    mb.prism([(-0.3, 2.36), (0.0, 2.36), (0.0, 2.5)], "x", -1.35, 1.35, "M_A5P_Tile")
    for x in (-1.2, 1.2):
        mb.box(x - 0.05, -0.1, 0.0, x + 0.05, -0.02, 2.3, "M_A5P_WoodDark")
    obj(mb, "Board", (0, 0, 0), uv=0.3)
    rng = random.Random(56)
    spots = [(-0.85, 1.75, 0.34, 0.46), (-0.4, 1.85, 0.3, 0.4), (0.05, 1.7, 0.36, 0.5), (-0.75, 1.15, 0.32, 0.42),
             (-0.25, 1.2, 0.34, 0.44), (0.25, 1.15, 0.28, 0.38)]
    for k, (x, z, w, h) in enumerate(spots):
        mb = K.MB()
        rz = rng.uniform(-4, 4)
        curl = rng.random() < 0.5
        b = mb.addv([(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, -0.02 if curl else 0, h / 2), (-w / 2, 0, h / 2)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A5P_PaperOld" if k % 2 else "M_A5P_PaperWhite")
        ob = obj(mb, f"Notice_0{k + 1}", (x, -0.065 - k * 0.0006, z), uv=0.2)
        ob.rotation_euler = (0, math.radians(rz), 0)
        uv01(ob, 0, 2)
    mb = K.MB()                                                                                 # 中元告示：大张红纸，右下角湿了往下耷
    b = mb.addv([(-0.4, 0, -0.32), (0.25, 0, -0.32), (0.4, -0.06, -0.44), (0.4, 0, 0.32), (-0.4, 0, 0.32)])
    mb.face([b, b + 1, b + 2, b + 3, b + 4], "M_A5P_PaperRed")
    ob = obj(mb, "Notice_Zhongyuan", (0.75, -0.068, 1.55), uv=0.2)
    uv01(ob, 0, 2)
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.1, 0.0), (0.11, 0.18), (0.1, 0.18), (0.09, 0.02), (0.0, 0.02)], "M_A5P_Wood", seg=8)
    mb.cyl(0, 0, 0.1, 0.13, 0.095, "M_A5P_Plaster", seg=8)
    obj(mb, "PasteBucket", (0.9, -0.35, 0), uv=0.2)
    mb = K.MB()
    mb.box(-0.06, -0.012, -0.02, 0.06, 0.012, 0.02, "M_A5P_Bamboo")
    mb.box(-0.05, -0.012, -0.05, 0.05, 0.012, -0.02, "M_A5P_ClothBrown")
    tb(mb, (0, 0, 0.02), (0, 0, 0.3), 0.01, "M_A5P_Bamboo", seg=4)
    ob = obj(mb, "Brush", (0.9, -0.35, 0.24), uv=0.2)
    ob.rotation_euler = (math.radians(25), 0, 0)
    anchor("ANCHOR_Use", (0, -0.8, 0))
    mb = K.MB()
    mb.box(-1.3, -0.12, 0, 1.3, 0.0, 2.3, "M_A5P_Stone")
    obj(mb, "COL_SeekWall", (0, 0, 0))


def build_mourning_chair():
    """G14 / B5 空椅 · 空碗：Chair 一把旧靠背椅（面朝 -Y，原点地面，椅面 0.46 m），Bowl_01..03 三只空碗（原点碗底；01 在椅面上，
    02、03 放进 PROP_A5_StreetAltar 或侧案），Chopsticks 一双筷子横在 01 碗口。ANCHOR_Stand 在椅前站一会儿的位置（-Y 0.9 m）。"""
    mb = K.MB()
    mb.box(-0.22, -0.2, 0.42, 0.22, 0.22, 0.46, "M_A5P_WoodOld")
    for sx in (-1, 1):
        for sy in (-1, 1):
            top = 0.98 if sy > 0 else 0.42
            mb.box(sx * 0.19 - 0.02, sy * 0.19 - 0.02, 0, sx * 0.19 + 0.02, sy * 0.19 + 0.02, top, "M_A5P_WoodDark")
        mb.box(sx * 0.19 - 0.015, -0.19, 0.12, sx * 0.19 + 0.015, 0.19, 0.15, "M_A5P_WoodDark")
    mb.box(-0.19, 0.18, 0.95, 0.19, 0.22, 1.0, "M_A5P_WoodDark")
    mb.box(-0.06, 0.19, 0.5, 0.06, 0.21, 0.95, "M_A5P_WoodOld")
    obj(mb, "Chair", (0, 0, 0), uv=0.3)
    for k, loc in enumerate(((0.0, -0.02, 0.46), (0.5, 0.0, 0.0), (0.62, 0.1, 0.0))):
        mb = K.MB()
        revolve(mb, [(0.0, 0.0), (0.035, 0.0), (0.04, 0.012), (0.07, 0.06), (0.064, 0.062), (0.035, 0.016), (0.0, 0.016)],
                "M_A5P_Porcelain" if k else "M_A5P_PorcelainBlue", seg=10)
        obj(mb, f"Bowl_0{k + 1}", loc, uv=0.2)
    mb = K.MB()
    for dx in (-0.008, 0.008):
        tb(mb, (dx - 0.1, 0, 0), (dx + 0.1, 0.01, 0), 0.003, "M_A5P_Bamboo", seg=3)
    obj(mb, "Chopsticks", (0.0, -0.02, 0.46 + 0.063), uv=0.2)
    anchor("ANCHOR_Stand", (0, -0.9, 0))


def build_salt_basket():
    """G5 阿秀 · 盐筐 / 秤：Basket_01..02 两只浅竹筐（盛盐，各带盐堆，原点筐底），Scale 杆秤（原点在提纽，秤盘、秤砣是子物体
    Scale_Pan / Scale_Weight，秤砣可沿杆滑），Scoop 木瓢，SaltPack 一小包盐（草纸包 + 麻绳，原点包底；结局回响里塞给孩子）。
    ANCHOR_Use 看秤站位、ANCHOR_Hang 秤挂的高度（1.4 m）。"""
    for k, x in enumerate((-0.3, 0.32)):
        mb = K.MB()
        mb.cyl(0, 0, 0, 0.03, 0.26, "M_A5P_BambooDark", seg=10)
        mb.cyl(0, 0, 0.03, 0.16, 0.3, "M_A5P_Bamboo", seg=10, r_top=0.34)
        mb.cyl(0, 0, 0.12, 0.16, 0.28, "M_A5P_SaltGrey", seg=10, r_top=0.29)
        el(mb, (0, 0, 0.16), 0.27, 0.27, 0.1 + 0.04 * k, "M_A5P_Salt", seg=10, rings=3, zmin=0.0)
        obj(mb, f"Basket_0{k + 1}", (x, 0, 0), uv=0.3)
    hz = 1.4
    mb = K.MB()
    with mb.at(0, 0, 0, ry=90):
        mb.cyl(0, 0, -0.12, 0.62, 0.012, "M_A5P_WoodDark", seg=6, r_top=0.008)
    for x in (0.1, 0.2, 0.3, 0.4, 0.5):
        mb.box(x - 0.002, -0.013, -0.002, x + 0.002, 0.013, 0.002, "M_A5P_Brass")
    tb(mb, (0, 0, 0), (0, 0, 0.12), 0.004, "M_A5P_Rope", seg=3)
    tb(mb, (-0.1, 0, 0), (-0.1, 0, -0.3), 0.002, "M_A5P_Rope", seg=3)
    ob = obj(mb, "Scale", (0.0, -0.4, hz), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, -0.02, 0.0, 0.14, "M_A5P_Brass", seg=10, r_top=0.15)
    for k in range(3):
        a = 2 * math.pi * k / 3
        tb(mb, (0.13 * math.cos(a), 0.13 * math.sin(a), 0.0), (0, 0, 0.22), 0.0015, "M_A5P_Rope", seg=3)
    pan = obj(mb, "Scale_Pan", (-0.1, -0.4, hz - 0.52), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, -0.07, -0.02, 0.025, "M_A5P_Iron", seg=6, r_top=0.018)
    tb(mb, (0, 0, -0.02), (0, 0, 0.012), 0.002, "M_A5P_Rope", seg=3)
    obj(mb, "Scale_Weight", (0.35, -0.4, hz), uv=0.2)
    del ob, pan
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.05, 0.07, "M_A5P_Wood", seg=8, r_top=0.08)
    tb(mb, (0.07, 0, 0.04), (0.22, 0, 0.08), 0.01, "M_A5P_Wood", seg=4)
    obj(mb, "Scoop", (0.32, 0.0, 0.26), uv=0.2)
    mb = K.MB()
    mb.box(-0.05, -0.035, 0, 0.05, 0.035, 0.04, "M_A5P_PaperOld")
    mb.prism([(-0.05, 0.04), (0.05, 0.04), (0.0, 0.06)], "y", -0.035, 0.035, "M_A5P_PaperOld")
    tb(mb, (0, -0.037, 0.0), (0, -0.037, 0.06), 0.002, "M_A5P_Rope", seg=3)
    tb(mb, (0, 0.037, 0.0), (0, 0.037, 0.06), 0.002, "M_A5P_Rope", seg=3)
    obj(mb, "SaltPack", (0.0, -0.3, 0.0), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.85, 0))
    anchor("ANCHOR_Hang", (0, -0.4, hz))


def build_return_bundle():
    """返乡铺盖 / 担子（文化细化 §2.2，地上歇着的一副担子）：Pole 扁担（原点中点，上肩时整副抬起），Bundle_F 前头的铺盖卷 + 包袱，
    Bundle_B 后头的竹筐（锅、碗、破伞），Shoes 一双磨穿的布鞋（沾泥）。原点 = 扁担中点正下方地面。"""
    mb = K.MB()
    with mb.at(0, 0, 0, rx=90):
        mb.cyl(0, 0, -0.85, 0.85, 0.024, "M_A5P_Bamboo", seg=6)
    ob = obj(mb, "Pole", (0, 0, 0.45), uv=0.3)
    ob.rotation_euler = (math.radians(4), 0, 0)
    mb = K.MB()
    with mb.at(0, 0, 0.18, ry=90):
        mb.cyl(0, 0, -0.32, 0.32, 0.17, "M_A5P_ClothGrey", seg=8)
    for x in (-0.2, 0.2):
        ring_x(mb, (x, 0, 0.18), 0.175, 0.01, "M_A5P_Rope", seg=8, axis="x")
    mb.box(-0.18, -0.15, 0.33, 0.18, 0.15, 0.5, "M_A5P_ClothIndigo")
    for x in (-0.15, 0.15):
        tb(mb, (x, 0, 0.5), (0, 0, 0.45 + 0.3), 0.005, "M_A5P_Rope", seg=3)
    obj(mb, "Bundle_F", (0, -0.78, 0), uv=0.3)
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.34, 0.22, "M_A5P_Bamboo", seg=10, r_top=0.25)
    mb.cyl(0, 0, 0.25, 0.42, 0.18, "M_A5P_Iron", seg=10, r_top=0.12)
    tb(mb, (0.15, 0.1, 0.3), (0.3, 0.25, 0.85), 0.012, "M_A5P_Bamboo", seg=4)
    mb.cyl(0.3, 0.25, 0.65, 0.88, 0.05, "M_A5P_PaperYellow", seg=6, r_top=0.02)
    for k in range(4):
        a = 2 * math.pi * k / 4
        tb(mb, (0.24 * math.cos(a), 0.24 * math.sin(a), 0.34), (0, 0, 0.45 + 0.28), 0.005, "M_A5P_Rope", seg=3)
    obj(mb, "Bundle_B", (0, 0.78, 0), uv=0.3)
    mb = K.MB()
    for x, rz in ((-0.08, 10), (0.08, -6)):
        with mb.at(x, 0, 0, rz=rz):
            mb.box(-0.045, -0.12, 0, 0.045, 0.12, 0.03, "M_A5P_ClothBrown")
            mb.box(-0.04, -0.11, 0.0, 0.04, 0.02, 0.06, "M_A5P_Mud")
    obj(mb, "Shoes", (0.45, -0.3, 0), uv=0.2)


def build_radio():
    """文化细化 §2.1 收音机 / 电池：Radio 1940 年代拱顶木壳台式收音机（布面喇叭、调台窗 Dial 0..1 UV、两只旋钮 Knob_L/R 原点在轴心可转），
    Battery 一块大干电池（「甲电」）+ Wire 两根线。FX_Sound 喇叭位（断断续续的「日本投降」）。原点地面 / 桌面。"""
    mb = K.MB()
    W, D, H = 0.2, 0.12, 0.24
    prof = [(-W, 0)] + [(W * math.cos(math.pi * i / 8 + math.pi), 0) for i in range(0)] + [(W, 0)]
    del prof
    pts = [(-W, 0.0), (W, 0.0), (W, H * 0.62)] + [(W * math.cos(math.pi * i / 8), H * 0.62 + H * 0.38 * math.sin(math.pi * i / 8))
                                                  for i in range(1, 8)] + [(-W, H * 0.62)]
    mb.prism(pts, "y", -D, D, "M_A5P_Wood")
    mb.box(-W - 0.01, -D - 0.01, 0, W + 0.01, D + 0.01, 0.02, "M_A5P_WoodDark")
    mb.box(-0.14, -D - 0.004, 0.08, 0.14, -D, 0.2, "M_A5P_Grille")                                # 喇叭布
    for x in (-0.07, 0.0, 0.07):
        mb.box(x - 0.006, -D - 0.008, 0.08, x + 0.006, -D - 0.004, 0.2, "M_A5P_WoodDark")
    obj(mb, "Radio", (0, 0, 0), uv=0.2)
    mb = K.MB()
    b = mb.addv([(-0.08, -D - 0.006, 0.035), (0.08, -D - 0.006, 0.035), (0.08, -D - 0.006, 0.07), (-0.08, -D - 0.006, 0.07)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Dial")
    ob = obj(mb, "Dial", (0, 0, 0), uv=0.2)
    uv01(ob, 0, 2)
    for s, x in (("L", 0.12), ("R", -0.12)):
        mb = K.MB()
        with mb.at(0, 0, 0, rx=90):
            mb.cyl(0, 0, 0, 0.02, 0.018, "M_A5P_Bakelite", seg=8)
        obj(mb, f"Knob_{s}", (x, -D, 0.05), uv=0.2)
    mb = K.MB()
    mb.box(-0.08, -0.05, 0, 0.08, 0.05, 0.14, "M_A5P_Battery")
    mb.box(-0.082, -0.052, 0.1, 0.082, 0.052, 0.12, "M_A5P_PaperYellow")
    for x in (-0.04, 0.04):
        mb.cyl(x, 0, 0.14, 0.16, 0.008, "M_A5P_Brass", seg=6)
    obj(mb, "Battery", (0.36, 0.02, 0), uv=0.2)
    mb = K.MB()
    for dx, c in ((-0.04, "M_A5P_ClothRed"), (0.04, "M_A5P_InkBlack")):
        tb(mb, (0.36 + dx, 0.02, 0.16), (0.3 + dx * 0.5, 0.1, 0.12), 0.003, c, seg=3)
        tb(mb, (0.3 + dx * 0.5, 0.1, 0.12), (W, 0.08, 0.1), 0.003, c, seg=3)
    obj(mb, "Wire", (0, 0, 0), uv=0.2)
    fx("FX_Sound", (0, -D - 0.02, 0.14))


def build_old_slogan():
    """G8 刷旧标语（贴墙件：原点墙面 y=0 底边中点，几何在 y<0）：Slogan_Old 墙上一段日军占领时刷的横标语（2.8 × 0.6，0..1 UV），
    Lime_Cover_01..03 三段石灰覆盖（每段 1/3 宽、分步显示：刷三下，石灰薄、底下旧字透出），Notice_Red 「慶祝光復」红纸（贴正前歪着，
    原点在纸中，贴正 = 转回 0°），Bucket 石灰桶 + Brush 长柄石灰刷（原点在握点）。ANCHOR_Use 站位（-Y 0.9 m）。"""
    z0, z1 = 1.5, 2.1
    mb = K.MB()
    b = mb.addv([(-1.4, -0.004, z0), (1.4, -0.004, z0), (1.4, -0.004, z1), (-1.4, -0.004, z1)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Plaster")
    ob = obj(mb, "Slogan_Old", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2)
    for k in range(3):
        mb = K.MB()
        x0 = -1.45 + k * 0.97
        b = mb.addv([(x0, -0.008, z0 - 0.06), (x0 + 0.98, -0.008, z0 - 0.04), (x0 + 0.98, -0.008, z1 + 0.05), (x0, -0.008, z1 + 0.07)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Lime")
        ob = obj(mb, f"Lime_Cover_0{k + 1}", (0, 0, 0), uv=0.3)
        uv01(ob, 0, 2)
    mb = K.MB()
    b = mb.addv([(-0.3, 0, -0.42), (0.3, 0, -0.42), (0.3, 0, 0.42), (-0.3, 0, 0.42)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_PaperRed")
    ob = obj(mb, "Notice_Red", (1.9, -0.01, 1.3), uv=0.3)
    ob.rotation_euler = (0, math.radians(-9), 0)
    uv01(ob, 0, 2)
    props(ob, straight_ry=0.0)
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.13, 0.0), (0.14, 0.26), (0.13, 0.26), (0.12, 0.02), (0.0, 0.02)], "M_A5P_Wood", seg=8)
    mb.cyl(0, 0, 0.18, 0.2, 0.125, "M_A5P_Lime", seg=8)
    obj(mb, "Bucket", (-1.7, -0.4, 0), uv=0.2)
    mb = K.MB()
    tb(mb, (0, 0, -0.3), (0, 0, 1.2), 0.014, "M_A5P_Bamboo", seg=4)
    mb.box(-0.1, -0.025, 1.2, 0.1, 0.025, 1.28, "M_A5P_WoodDark")
    mb.box(-0.09, -0.02, 1.28, 0.09, 0.02, 1.38, "M_A5P_ClothBrown")
    ob = obj(mb, "Brush", (-1.5, -0.25, 0.3), uv=0.2)
    ob.rotation_euler = (math.radians(-12), math.radians(10), 0)
    anchor("ANCHOR_Use", (0, -0.9, 0))


def build_child_lantern():
    """G12 分灯 / D1 小满点龙珠 · 小灯 / 竹竿：Pole_01 / Pole_02 两根 0.9 m 小竹竿（原点在握点），Lantern_01 圆红灯（挂在 Pole_01 竿头，
    原点在提钩），Lantern_02 小兔子灯（挂 Pole_02），FX_Light_01/02 灯心。两根并排靠在原点两侧，分给孩子时整组挂 SOCKET_Hand_R。"""
    for k, x in enumerate((-0.15, 0.15)):
        mb = K.MB()
        mb.cyl(0, 0, -0.1, 0.8, 0.008, "M_A5P_Bamboo", seg=5)
        tb(mb, (0, 0, 0.8), (0, -0.14, 0.84), 0.006, "M_A5P_Bamboo", seg=4)
        obj(mb, f"Pole_0{k + 1}", (x, 0, 0.1), uv=0.2)
        mb = K.MB()
        tb(mb, (0, 0, 0), (0, 0, -0.06), 0.002, "M_A5P_Rope", seg=3)
        if k == 0:
            lantern(mb, 0, 0, -0.06, r=0.08, hgt=0.12)
        else:                                                                               # 兔子灯：椭圆身 + 两只长耳 + 四个小轮
            el(mb, (0, 0, -0.14), 0.06, 0.1, 0.06, "M_A5P_PaperWhite", seg=8, rings=4)
            for sx in (-1, 1):
                bx(mb, (sx * 0.02, -0.07, -0.06), (0.014, 0.025, 0.08), "M_A5P_PaperWhite", rot=(-20, 0, 0))
            el(mb, (0, -0.1, -0.12), 0.012, 0.012, 0.012, "M_A5P_LanternRed", seg=6, rings=3)
            for sx in (-1, 1):
                for sy in (-1, 1):
                    mb.cyl(sx * 0.05, sy * 0.06, -0.21, -0.19, 0.02, "M_A5P_WoodDark", seg=6)
        obj(mb, f"Lantern_0{k + 1}", (x, -0.14, 0.94 - 0.0), uv=0.2)
        fx(f"FX_Light_0{k + 1}", (x, -0.14, 0.94 - 0.13))


# ================================================================= 互动必需补件（方案未单列）
def build_old_flag():
    """C1 / C2 / C4 · 1941 残旗：Cloth 展开的旧旗面（1.0 × 1.4，褪红，旧血渍 + 两处弹孔 + 下角撕缺，0..1 UV；原点在旗面靠杆的上角，
    挂到旗杆顶的 ANCHOR_Flag 即可），Cloth_Folded 叠成方块的状态（原点底面），Patch_Applied 补上去的新布（默认隐藏，C2 后显示；
    颜色比旧布鲜，新旧不一样），Box 收旗的旧木匣（原点底面，C1 从旗杆下的匣子里取出）+ Box_Lid（枢轴在后沿）。"""
    W, H = 1.0, 1.4
    holes = [(0.35, -0.45, 0.05), (0.62, -0.9, 0.035)]
    mb = K.MB()
    nu, nv = 8, 10
    top, bot = {}, {}
    for i in range(nu + 1):
        for j in range(nv + 1):
            u, v = i / nu, j / nv
            x = u * W
            z = -v * H
            y = 0.04 * math.sin(u * 5.5 + v * 2.0) * u
            if u > 0.75 and v > 0.8:                                                   # 下角撕缺：往回收
                x -= (u - 0.75) * (v - 0.8) * 3.0
            top[i, j] = mb.addv([(x, y, z)])
    for i in range(nu):
        for j in range(nv):
            cx, cz = (i + 0.5) / nu * W, -(j + 0.5) / nv * H
            if any(math.hypot(cx - hx, cz - hz) < r * 2.2 for hx, hz, r in holes):
                continue                                                               # 弹孔：挖掉这一格
            q = [top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1]]
            mb.face(q, "M_A5P_FlagOld")
            mb.face(list(reversed(q)), "M_A5P_FlagOld")
    ob = obj(mb, "Cloth", (-0.5, 0.45, 1.42), uv=0.3)
    uv01(ob, 0, 2)
    mb = K.MB()
    sheet(mb, -0.17, -0.12, 0.17, 0.12, 3, 2, lambda x, y: 0.06 + 0.005 * math.sin(x * 20), "M_A5P_FlagOld", t=0.06)
    obj(mb, "Cloth_Folded", (0, 0, 0.12), uv=0.2)
    mb = K.MB()
    for hx, hz, r in holes:
        b = mb.addv([(hx - r * 3, -0.006, hz - r * 3), (hx + r * 3, -0.006, hz - r * 3), (hx + r * 3, -0.006, hz + r * 3),
                     (hx - r * 3, -0.006, hz + r * 3)])
        mb.face([b, b + 1, b + 2, b + 3], "M_A5P_FlagRed")
        mb.face([b + 3, b + 2, b + 1, b], "M_A5P_FlagRed")
    ob = obj(mb, "Patch_Applied", (-0.5, 0.45, 1.42), uv=0.3)
    uv01(ob, 0, 2)
    mb = K.MB()
    mb.box(-0.22, -0.16, 0, 0.22, 0.16, 0.12, "M_A5P_WoodOld")
    mb.box(-0.21, -0.15, 0.02, 0.21, 0.15, 0.121, "M_A5P_WoodDark")
    obj(mb, "Box", (0.0, 0.0, 0.0), uv=0.3)
    mb = K.MB()
    mb.box(-0.225, -0.325, 0, 0.225, 0.0, 0.03, "M_A5P_WoodOld")
    obj(mb, "Box_Lid", (0.0, 0.165, 0.12), uv=0.3)
    anchor("ANCHOR_Grab", (0, -0.5, 0))


def build_flag_pole_set():
    """C3 立杆 / C4 升旗 · 旗杆套件：Base 一对夹杆石（1.3 m 高，中间夹缝 0.2 m，两道铁箍孔，原点地面），Pole 6.5 m 新杉木旗杆
    （原点在杆底；默认斜放在两只木马 Rest 上，立杆 = 移到 ANCHOR_Socket 并转正），Wedge_01/02 两块木楔（原点在楔底，楔紧时打进夹缝），
    Mallet 木槌（原点在握点），Halyard 升旗绳（原点在杆顶滑轮，立杆后随杆），Flag_Ring 杆顶滑轮环。ANCHOR_Socket 杆底落座点，
    ANCHOR_Flag 旗面挂点（立杆后杆顶下 0.3 m），ANCHOR_Lift 抬杆站位，ANCHOR_Use 楔紧 / 升旗站位。"""
    L = 6.5
    mb = K.MB()
    for sx in (-1, 1):
        mb.box(sx * 0.1, -0.2, 0, sx * 0.34, 0.2, 1.3, "M_A5P_Stone")
        mb.prism([(-0.2, 1.3), (0.2, 1.3), (0.0, 1.45)], "x", sx * 0.1, sx * 0.34, "M_A5P_Stone")
    mb.box(-0.34, -0.22, 0, 0.34, 0.22, 0.12, "M_A5P_StoneDark")
    for z in (0.45, 1.0):
        mb.box(-0.36, -0.03, z - 0.03, 0.36, 0.03, z + 0.03, "M_A5P_Iron")
    obj(mb, "Base", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.cyl(0, 0, 0, L, 0.085, "M_A5P_WoodNew", seg=8, r_top=0.055)
    mb.cyl(0, 0, L, L + 0.15, 0.06, "M_A5P_Gold", seg=8, r_top=0.0)
    pole = obj(mb, "Pole", (0, 0, 0), uv=0.3)
    mb = K.MB()
    ring_x(mb, (0, 0, 0), 0.07, 0.01, "M_A5P_Iron", seg=8, axis="y")
    ring = obj(mb, "Flag_Ring", (0, 0, L - 0.2), uv=0.2)
    mb = K.MB()
    tb(mb, (0.08, 0, 0), (0.1, 0, -(L - 1.4)), 0.005, "M_A5P_Rope", seg=3)
    hal = obj(mb, "Halyard", (0, 0, L - 0.2), uv=0.2)
    for ch in (ring, hal):                                       # 滑轮环、升旗绳跟杆走
        ch.parent = pole
    pole.location = (0.0, -0.55, 0.62)                           # 默认斜放在木马上（杆梢朝 -Y）；立杆 = 移到 ANCHOR_Socket、旋转归零
    pole.rotation_euler = (math.radians(91), 0, 0)
    props(pole, upright_at="ANCHOR_Socket", upright_rot=(0, 0, 0))
    for k, sx in enumerate((-1, 1)):
        mb = K.MB()
        mb.prism([(-0.03, 0.0), (0.03, 0.0), (0.01, 0.22), (-0.01, 0.22)], "y", -0.05, 0.05, "M_A5P_WoodNew")
        ob = obj(mb, f"Wedge_0{k + 1}", (sx * 0.5, -0.45, 0.05), uv=0.2)
        ob.rotation_euler = (math.radians(90), 0, 0)
    mb = K.MB()
    tb(mb, (0, 0, -0.1), (0, 0, 0.35), 0.016, "M_A5P_Wood", seg=4)
    with mb.at(0, 0, 0.4, ry=90):
        mb.cyl(0, 0, -0.11, 0.11, 0.055, "M_A5P_WoodDark", seg=8)
    ob = obj(mb, "Mallet", (0.7, -0.3, 0.06), uv=0.2)
    ob.rotation_euler = (math.radians(90), 0, math.radians(30))
    mb = K.MB()                                                                              # 两只木马（杆斜放）
    for y in (-1.2, -3.4):
        for s in (-1, 1):
            tb(mb, (0.0, y, 0.55), (s * 0.2, y, 0.0), 0.025, "M_A5P_WoodDark", seg=4)
        mb.box(-0.08, y - 0.06, 0.5, 0.08, y + 0.06, 0.56, "M_A5P_WoodDark")
    obj(mb, "Rest", (0, 0, 0), uv=0.3)
    anchor("ANCHOR_Socket", (0, 0, 0.12))
    anchor("ANCHOR_Flag", (0.06, 0, L - 0.3))
    anchor("ANCHOR_Lift", (0.6, -2.4, 0))
    anchor("ANCHOR_Use", (0, -0.75, 0))
    mb = K.MB()
    mb.box(-0.36, -0.22, 0, 0.36, 0.22, 1.3, "M_A5P_Stone")
    obj(mb, "COL_FlagBase", (0, 0, 0))


def build_signal_set():
    """C5 旗语 / 鸣号：Rack 小木旗架（三个插孔，原点地面），Flag_Red / Flag_Yellow / Flag_Blue 三面方令旗（0.9 m 杆，原点在握点，
    挂 SOCKET_Hand_R），Horn 长铜号（喇叭口朝 -Y，原点在吹口握点）。ANCHOR_Use 站位。"""
    mb = K.MB()
    mb.box(-0.3, -0.08, 0, 0.3, 0.08, 0.06, "M_A5P_WoodDark")
    mb.box(-0.3, -0.06, 0.06, 0.3, 0.06, 0.5, "M_A5P_Wood")
    for x in (-0.2, 0.0, 0.2):
        mb.cyl(x, 0, 0.5, 0.53, 0.025, "M_A5P_Iron", seg=6)
    obj(mb, "Rack", (0, 0, 0), uv=0.3)
    for k, (s, m) in enumerate((("Red", "M_A5P_FlagRed"), ("Yellow", "M_A5P_FlagYellow"), ("Blue", "M_A5P_FlagBlue"))):
        mb = K.MB()
        mb.cyl(0, 0, -0.45, 0.45, 0.012, "M_A5P_Lacquer", seg=5)
        mb.box(0.012, -0.003, 0.05, 0.42, 0.003, 0.43, m)
        obj(mb, f"Flag_{s}", (-0.2 + k * 0.2, 0, 0.53 + 0.45), uv=0.2)
    mb = K.MB()
    with mb.at(0, 0, 0, rx=90):
        mb.cyl(0, 0, -0.05, 0.6, 0.012, "M_A5P_Horn", seg=8, r_top=0.018)
        mb.cyl(0, 0, 0.6, 0.85, 0.018, "M_A5P_Horn", seg=8, r_top=0.09)
        mb.cyl(0, 0, -0.1, -0.05, 0.02, "M_A5P_Horn", seg=8, r_top=0.012)
    ob = obj(mb, "Horn", (0.55, 0, 0.1), uv=0.2)
    ob.rotation_euler = (0, 0, math.radians(20))
    anchor("ANCHOR_Use", (0, -0.7, 0))


def build_eulogy():
    """B4 读祭文 / E3 复礼 · 祭文：Scroll_Rolled 卷好的祭文（黄纸卷 + 红绳，原点卷底），Scroll_Open 展开的祭文（0.5 × 0.3，
    两端木轴，0..1 UV 竖排祭文；原点在纸中心，双手捧读时挂到两手之间），Tray 托盘（原点底面）。"""
    mb = K.MB()
    mb.box(-0.13, -0.09, 0, 0.13, 0.09, 0.015, "M_A5P_Lacquer")
    mb.box(-0.13, -0.09, 0.015, 0.13, -0.08, 0.025, "M_A5P_Gold")
    mb.box(-0.13, 0.08, 0.015, 0.13, 0.09, 0.025, "M_A5P_Gold")
    obj(mb, "Tray", (0, 0, 0), uv=0.2)
    mb = K.MB()
    with mb.at(0, 0, 0.022, ry=90):
        mb.cyl(0, 0, -0.1, 0.1, 0.02, "M_A5P_PaperYellow", seg=8)
        mb.cyl(0, 0, -0.012, 0.012, 0.0215, "M_A5P_ClothRed", seg=8)
    obj(mb, "Scroll_Rolled", (0, 0, 0.015), uv=0.2)
    mb = K.MB()
    b = mb.addv([(-0.25, 0, -0.15), (0.25, 0, -0.15), (0.25, 0, 0.15), (-0.25, 0, 0.15)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_PaperYellow")
    mb.face([b + 3, b + 2, b + 1, b], "M_A5P_PaperOld")
    for x in (-0.26, 0.26):
        mb.cyl(x, 0, -0.17, 0.17, 0.008, "M_A5P_WoodDark", seg=6)
    ob = obj(mb, "Scroll_Open", (0, 0.4, 0.4), uv=0.2)
    uv01(ob, 0, 2)


def build_nameless_tablet():
    """B5 祭无名者 / G9 擦无名牌位 · 无名牌位：Base 牌座（原点底面），Tablet 新做的木牌（正面 0..1 UV 写「無名義士之位」，原点在牌底），
    NOCOL_Dust 牌面一层灰（擦拭时逐步隐藏 / 缩小），Cloth 擦布（原点在布中，挂 SOCKET_Hand_R 擦拭）。ANCHOR_Use 站位（-Y 0.55 m）。"""
    mb = K.MB()
    mb.box(-0.1, -0.06, 0, 0.1, 0.06, 0.05, "M_A5P_LacquerBlack")
    mb.box(-0.085, -0.05, 0.05, 0.085, 0.05, 0.07, "M_A5P_Lacquer")
    obj(mb, "Base", (0, 0, 0), uv=0.2)
    mb = K.MB()
    mb.box(-0.06, -0.012, 0, 0.06, 0.012, 0.36, "M_A5P_WoodNew")
    mb.prism([(-0.06, 0.36), (0.06, 0.36), (0.04, 0.4), (-0.04, 0.4)], "y", -0.012, 0.012, "M_A5P_WoodNew")
    obj(mb, "Tablet", (0, 0, 0.07), uv=0.2)
    mb = K.MB()
    b = mb.addv([(-0.05, -0.0125, 0.03), (0.05, -0.0125, 0.03), (0.05, -0.0125, 0.34), (-0.05, -0.0125, 0.34)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_WoodNew")
    ob = obj(mb, "Tablet_Face", (0, 0, 0.07), uv=0.2)
    uv01(ob, 0, 2)
    mb = K.MB()
    b = mb.addv([(-0.058, -0.0135, 0.02), (0.058, -0.0135, 0.02), (0.058, -0.0135, 0.38), (-0.058, -0.0135, 0.38)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Ash")
    obj(mb, "NOCOL_Dust", (0, 0, 0.07), uv=0.2)
    mb = K.MB()
    sheet(mb, -0.07, -0.05, 0.07, 0.05, 3, 2, lambda x, y: 0.01 + 0.008 * math.sin(x * 40), "M_A5P_ClothWhite", t=0.004)
    obj(mb, "Cloth", (0.18, -0.02, 0.0), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.55, 0))


def build_paper_burner():
    """B6 焚纸 · 化纸炉：Basin 铁盆架（三足铁圈 + 铁盆，原点地面），Paper 一摞纸钱 / 元宝（原点在盆底，焚完隐藏），
    Ash 盆底纸灰（焚后显示），FX_Fire 盆中火 / 烟。ANCHOR_Use 站位（-Y 0.7 m）。"""
    mb = K.MB()
    for k in range(3):
        a = 2 * math.pi * k / 3 + math.pi / 2
        tb(mb, (0.22 * math.cos(a), 0.22 * math.sin(a), 0.35), (0.3 * math.cos(a), 0.3 * math.sin(a), 0.0), 0.012, "M_A5P_Iron", seg=4)
    ring_x(mb, (0, 0, 0.35), 0.23, 0.012, "M_A5P_Iron", seg=10, axis="z")
    revolve(mb, [(0.0, 0.25), (0.12, 0.25), (0.24, 0.4), (0.22, 0.4), (0.11, 0.27), (0.0, 0.27)], "M_A5P_Iron", seg=12)
    obj(mb, "Basin", (0, 0, 0), uv=0.3)
    mb = K.MB()
    rng = random.Random(57)
    for k in range(6):
        with mb.at(rng.uniform(-0.06, 0.06), rng.uniform(-0.06, 0.06), k * 0.012, rz=rng.uniform(0, 90)):
            mb.box(-0.06, -0.04, 0, 0.06, 0.04, 0.01, "M_A5P_PaperYellow")
    for k in range(3):
        with mb.at(-0.05 + k * 0.05, 0.03, 0.075):
            mb.prism([(-0.03, 0.0), (0.03, 0.0), (0.02, 0.025), (-0.02, 0.025)], "y", -0.015, 0.015, "M_A5P_Gold")
    obj(mb, "Paper", (0, 0, 0.27), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.02, 0.12, "M_A5P_AshDark", seg=10, r_top=0.09)
    obj(mb, "Ash", (0, 0, 0.27), uv=0.2)
    fx("FX_Fire", (0, 0, 0.36))
    anchor("ANCHOR_Use", (0, -0.7, 0))


# ================================================================= 汇总
P0 = {"PROP_A5_RiverLantern": build_river_lantern, "PROP_A5_FlagMendKit": build_flag_mend_kit,
      "PROP_A5_IncenseTray": build_incense_tray, "PROP_A5_ProcessionPlacard": build_procession_placard,
      "PROP_A5_StreetAltar": build_street_altar, "PROP_A5_GenealogyCloth": build_genealogy_cloth}
P1 = {"PROP_A5_LanternString": build_lantern_string, "PROP_A5_Firecracker": build_firecracker,
      "PROP_A5_FlagPatch": build_flag_patch, "PROP_A5_DragonSpare": build_dragon_spare,
      "PROP_A5_OfferingCover": build_offering_cover, "PROP_A5_RoadMark": build_road_mark,
      "PROP_A5_IncenseBurner": build_incense_burner, "PROP_A5_CrowdProp": build_crowd_prop}
CULTURE = {"PROP_A5_SewingBasket": build_sewing_basket, "PROP_A5_CarpenterBench": build_carpenter_bench,
           "PROP_A5_NewTileStack": build_new_tile_stack, "PROP_A5_ScaffoldSmall": build_scaffold_small,
           "PROP_A5_WaterQueue": build_water_queue, "PROP_A5_SeekWall": build_seek_wall,
           "PROP_A5_MourningChair": build_mourning_chair, "PROP_A5_SaltBasket": build_salt_basket,
           "PROP_A5_ReturnBundle": build_return_bundle, "PROP_A5_Radio": build_radio,
           "PROP_A5_OldSlogan": build_old_slogan, "PROP_A5_ChildLantern": build_child_lantern}
EXTRA = {"PROP_A5_OldFlag": build_old_flag, "PROP_A5_FlagPoleSet": build_flag_pole_set,
         "PROP_A5_SignalSet": build_signal_set, "PROP_A5_Eulogy": build_eulogy,
         "PROP_A5_NamelessTablet": build_nameless_tablet, "PROP_A5_PaperBurner": build_paper_burner}


def recipes():
    R = {}
    for d in (P0, P1, CULTURE, EXTRA):
        for k, v in d.items():
            R[k] = ("Props", v)
    return R
