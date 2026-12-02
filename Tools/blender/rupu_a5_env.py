"""
《入谱》第五幕 1945 修谱与巡游 · 场景件 + 布局 / 锚点
（Blender bpy；由 build_yongchang.py 统一生成/导出，recipes() 返回 {资产名: (分类, 生成函数)}）

依据：Docs/入谱_第五幕_建模与场景方案_v1.md §1（一个场景四个根、关键锚点）、§7 第一步（白盒：祠堂 → 庙 → 环海楼 → 主街全部步行，
主街 ≥ 6 m，巡游队可过）；Docs/入谱_第五幕_文化场景与人物细化_v1.md §2（五段文化场景）、§5.1（新旧对照）。

第五幕不新建一座城：祠堂内景、汤和庙、庙前广场、巡游主街、环海楼、城墙、店铺全部是已有资产。这里只做把它们拼成一个可走场景的「胶水」：
  ENV_A5_Town        地面（挖开祠堂占地和河道）、石板主街 / 祠前 / 庙前 / 校场铺地、河道（驳岸 + 水面 + 河床）、
                     河沿石栏、外围院墙、碰撞（COL_Ground / COL_Bounds）。原点 = 世界原点（= 祠堂原点）。
  ENV_A5_RiverBank   汤和庙南的河埠头：石阶下到水边的踏步平台、系船石桩、一条小木船 Boat（原点在水面），放灯点 ANCHOR_Launch_01..06。
  ENV_A5_FlagPlatform 环海楼前旗台：0.45 m 高石台 + 三级台阶、旗座孔（放 PROP_A5_FlagPoleSet）、旗案（C2 补旗）、
                     四周 8 个旗阵插座（ANCHOR_Array_01..08，C4 挂旗阵）、旧旗杆断桩（C1 残旗木匣放旁边）。
  ENV_A5_ShrineSet   1945 祠堂陈设（叠在 BLD_INT_AncestralHall + ENV_A4_HallSet 上，同原点）：正厅前檐新幡 Banner_01..04（0..1 UV）、
                     新做的木牌一桌、墙角旧砖、地上香灰 / 木屑 / 纸边、天井里的修谱位锚点和人物站位。

布局（LAYOUT）与锚点：写在本文件，团结坐标（x = 东、z = 北、y = 上，单位 m，yaw 绕 +Y 度）。
  dump_anchors() 生成 Data/act5_anchors.json（不手改）：placements（每个场景件 / 建筑 / 道具的位置朝向和所属根）+ 各场景件里
  ANCHOR_* / FX_* / INT_* 的世界坐标 + 50 个互动点的位置。团结侧 Act5SceneBuilder 只读这个文件摆场景。
  Blender → 团结：(X, Y, Z) → (-X, Z, -Y)；yaw_unity = -rz_blender（同第四幕 Data/act4_anchors.json）。

单独运行（只写锚点 JSON）：
  Blender -b --factory-startup -P Tools/blender/rupu_a5_env.py -- --anchors Data/act5_anchors.json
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
import rupu_act2 as A2         # noqa: E402
import rupu_a4_props as P4     # noqa: E402

K.PALETTE.update({
    "M_A5E_Earth": "#7a6e58", "M_A5E_Curb": "#6a6a62", "M_A5E_Slab": "#8a8a80", "M_A5E_Moss": "#5E6B5A",
    "M_A5E_Bed": "#4a4438", "M_A5E_Wood": "#6e533b", "M_A5E_WoodDark": "#3f3025", "M_A5E_WoodNew": "#a8865e",
    "M_A5E_Boat": "#5a4836", "M_A5E_BoatDark": "#3a2e24", "M_A5E_Mat": "#9a8a62", "M_A5E_Rope": "#b0a07a",
    "M_A5E_BannerWhite": "#e6e0d2", "M_A5E_BannerRed": "#9a3a2c", "M_A5E_Ash": "#8a857c", "M_A5E_Saw": "#c8a878",
    "M_A5E_PaperEdge": "#d8ccb2", "M_A5E_Brick": "#6c6a63", "M_A5E_BrickOld": "#55534d", "M_A5E_Lacquer": "#6e2a22",
    "M_A5E_Stone": "#7d7b72", "M_A5E_StoneDark": "#5e5d57", "M_A5E_Felt": "#4a4440",
})

obj = A2.obj
tb, el, bx = A2.tb, A2.el, A2.bx
anchor, fx, empty = P4.anchor, P4.fx, P4.empty


# ====================================================================== 坐标
def u2b(x, y, z):
    """团结 (x, y, z) → Blender (X, Y, Z)。"""
    return (-x, -z, y)


def b2u(v):
    return [round(-v[0], 4), round(v[2], 4), round(-v[1], 4)]


def ubox(mb, x0, z0, x1, z1, y0, y1, mat):
    """团结坐标的轴对齐盒子（x0..x1, z0..z1, 高 y0..y1）写进 Blender 网格。"""
    mb.box(-x1, -z1, y0, -x0, -z0, y1, mat)


# ====================================================================== 布局（团结世界坐标）
ZS0, ZS1 = 28.0, 34.0                 # 主街（东西向，宽 6 m）
XS0, XS1 = -47.0, 47.0
HALL_RECT = (-10.0, -18.0, 10.0, 18.0)     # BLD_INT_AncestralHall 地面（build_interiors：x ±10、y ±18）
RIVER = (-100.0, 5.0, -44.0, 14.0)    # 河道（x0, z0, x1, z1）
WATER_Y, BED_Y = -0.75, -1.5
BOUNDS = (-92.0, -22.0, 74.0, 54.0)   # 外围院墙
TEMPLE_FRONT = (-56.0, 0.0, 31.0)     # ENV_TempleFront 中心，yaw 90（彩门朝东）
TEMPLE = (-75.45, 0.0, 31.0)          # BLD_ROC_Temple，yaw 90
GATE_E = (66.0, 0.0, 31.0)            # 东城门城台 BLD_Wall_GateBaseL，yaw 90（外侧朝东）
HUANHAI = (66.0, 7.08, 31.0)          # 环海楼 BLD_ROC_HuanhaiLou 坐在城台走道面上
FLAG_PLAT = (53.0, 0.0, 31.0)         # ENV_A5_FlagPlatform，yaw -90（正面朝西对着主街）
RIVER_BANK = (-56.0, 0.0, 14.0)       # ENV_A5_RiverBank，yaw 180（台阶朝南下到河）
STREET_ALTAR = (-12.0, 0.0, 34.6)     # 路祭点（E3 / G14）：主街北沿

# placements：名字 → (资产, (x, y, z), yaw, 根)。根：Shrine / Temple / Street / Huanhai / Systems
PLACEMENTS = {}


def P(name, asset, pos, yaw=0.0, root="Street"):
    PLACEMENTS[name] = (asset, tuple(float(c) for c in pos), float(yaw), root)


def _layout():
    PLACEMENTS.clear()
    # ---- 地面 / 祠堂
    P("A5_Town", "ENV_A5_Town", (0, 0, 0), 0, "Systems")
    P("A5_Hall", "BLD_INT_AncestralHall", (0, 0, 0), 0, "Shrine")
    P("A5_HallSet4", "ENV_A4_HallSet", (0, 0, 0), 0, "Shrine")
    P("A5_ShrineSet", "ENV_A5_ShrineSet", (0, 0, 0), 0, "Shrine")
    # ---- 汤和庙
    P("A5_TempleFront", "ENV_TempleFront", TEMPLE_FRONT, 90, "Temple")
    P("A5_Temple", "BLD_ROC_Temple", TEMPLE, 90, "Temple")
    P("A5_RiverBank", "ENV_A5_RiverBank", RIVER_BANK, 180, "Temple")
    # ---- 环海楼 + 东城墙
    P("A5_GateE", "BLD_Wall_GateBaseL", GATE_E, 90, "Huanhai")
    P("A5_Huanhai", "BLD_ROC_HuanhaiLou", HUANHAI, 90, "Huanhai")
    for k, z in enumerate((47.0, 55.0)):
        P(f"A5_WallN_{k + 1}", "BLD_Wall_Seg", (66.0, 0.0, z), 90, "Huanhai")
    for k, z in enumerate((15.0, 7.0, -1.0)):
        P(f"A5_WallS_{k + 1}", "BLD_Wall_Seg", (66.0, 0.0, z), 90, "Huanhai")
    P("A5_FlagPlatform", "ENV_A5_FlagPlatform", FLAG_PLAT, -90, "Huanhai")
    # ---- 主街：巡游装饰模块（9 m 一段，转 90° 顺街）+ 两侧民国店铺 / 盐铺
    for k in range(10):
        P(f"A5_StreetMod_{k:02d}", "ENV_Street_Parade", (-40.5 + 9 * k, 0.0, 31.0), 90, "Street")
    north = [(-41.0, "BLD_ROC_Shop_A"), (-34.2, "BLD_ROC_Shop_B"), (-10.0, "BLD_ROC_SaltShed"), (1.6, "BLD_ROC_Shop_B"),
             (8.4, "BLD_ROC_Shop_A"), (27.6, "BLD_ROC_Shop_A"), (34.4, "BLD_ROC_Shop_B"), (41.2, "BLD_ROC_Shop_A")]
    for k, (x, a) in enumerate(north):
        d = 4.7 if "SaltShed" in a else 5.75
        P(f"A5_ShopN_{k + 1}", a, (x, 0.0, ZS1 + 0.6 + d), 180, "Street")
    south = [(-41.0, "BLD_ROC_Shop_B"), (-34.2, "BLD_ROC_Shop_A"), (-27.4, "BLD_ROC_Shop_B"), (-20.6, "BLD_ROC_Shop_A"),
             (-13.8, "BLD_ROC_Shop_B"), (13.8, "BLD_ROC_Shop_A"), (20.6, "BLD_ROC_Shop_B"), (27.4, "BLD_ROC_Shop_A"),
             (34.2, "BLD_ROC_Shop_B"), (41.0, "BLD_ROC_Shop_A")]
    for k, (x, a) in enumerate(south):
        P(f"A5_ShopS_{k + 1}", a, (x, 0.0, ZS0 - 0.6 - 5.75), 0, "Street")
    for k, (x, z) in enumerate(((-24.0, 44.5), (18.0, 44.5), (-66.0, 47.0), (-48.0, 16.5), (14.0, -6.0), (-20.0, -8.0),
                                (48.0, 47.0), (-86.0, 18.0), (58.0, 12.0))):
        P(f"A5_Tree_{k + 1}", "PROP_Tree_Camphor" if k % 2 == 0 else "PROP_Tree_Small", (x, 0.0, z), k * 37.0, "Systems")
    _layout_props()


# 道具摆放（团结世界坐标）。祠堂里的件用 ShrineSet 的锚点算（这里直接写结果，和 build_shrine_set 的锚点一致）
DESK = (-4.2, 0.0, 8.6)               # 天井修谱长案 ENV_RepairTable（yaw 0：写字的人在 +Z 一侧，面朝 -Z 对着正厅）
DESK_TOP = 0.826


def _layout_props():
    dx, dy, dz = DESK
    # ---- 祠堂（A1—A12、G1、G3、G9、E4、F1/F2）
    P("A5_RepairTable", "ENV_RepairTable", DESK, 0, "Shrine")                                   # 写字的人在 +Z 侧（长凳那边），面朝 -Z 对着正厅
    P("A5_GenCloth", "PROP_A5_GenealogyCloth", (dx, DESK_TOP + 0.006, dz + 0.1), 0, "Shrine")
    P("A5_BrushInk", "PROP_BrushInk", (dx - 0.9, DESK_TOP + 0.006, dz + 0.1), 90, "Shrine")     # 写字人的右手边（世界 -X）
    P("A5_PaperPatch", "PROP_A4_PaperPatch", (dx - 0.5, DESK_TOP + 0.006, dz + 0.26), 0, "Shrine")
    P("A5_PressBoard", "PROP_A4_PressBoard", (dx + 0.55, DESK_TOP + 0.006, dz + 0.2), 90, "Shrine")
    P("A5_ThreadNeedle", "PROP_A4_ThreadNeedle", (dx + 0.55, DESK_TOP + 0.006, dz - 0.2), 90, "Shrine")
    P("A5_Seal", "PROP_Seal", (dx + 0.95, DESK_TOP + 0.006, dz + 0.15), 0, "Shrine")
    P("A5_OldChest", "PROP_A4_CamphorChest", (-1.0, 0.6 + 0.85, -13.5), 0, "Shrine")          # A2：后堂长案上的樟木谱匣（1941 藏过的那只）
    P("A5_OldBook", "PROP_A4_Genealogy_1941", (-1.0, 0.6 + 0.85 + 0.012, -13.5), 0, "Shrine")
    P("A5_FinalBook", "PROP_Genealogy_Final", (dx, DESK_TOP + 0.015, dz + 0.1), 0, "Shrine")   # A7 换书衣后出现 / A8—A11 写名
    P("A5_WashBasin", "PROP_A4_WashBasin", (2.7, 0.0, 15.6), 180, "Shrine")                  # A1：门厅里
    P("A5_SewingBasket", "PROP_A5_SewingBasket", (-2.4, 0.0, 19.6), 180, "Shrine")           # G1：门槛外
    P("A5_Scaffold", "PROP_A5_ScaffoldSmall", (4.4, 0.0, 7.6), 180, "Shrine")                # G3：天井东侧（新梁在 -Z 一侧的木马上）
    P("A5_CarpenterBench", "PROP_A5_CarpenterBench", (4.3, 0.0, 10.4), 180, "Shrine")
    P("A5_TileStack", "PROP_A5_NewTileStack", (8.7, 0.35, 4.0), 90, "Shrine")
    P("A5_BrickPile", "PROP_A4_BrickPile", (-8.6, 0.35, 9.4), 30, "Shrine")
    P("A5_NamelessTablet", "PROP_A5_NamelessTablet", (3.55, 0.9 + 0.8, -4.25), 180, "Shrine")  # G9 / B5 同款：正厅新木牌桌上
    P("A5_IncenseTray_Hall", "PROP_A5_IncenseTray", (0.55, 0.9 + 0.85, -1.9), 0, "Shrine")
    P("A5_Radio", "PROP_A5_Radio", (-6.4, 0.35 + 0.0, 12.6), 120, "Shrine")                   # 门厅西侧（断断续续的「日本投降」）
    # ---- 汤和庙（B1—B7、G2、G4、G6、G10）
    tx, _, tz = TEMPLE_FRONT
    P("A5_TempleBasin", "PROP_A4_WashBasin", (tx + 6.0, 0.0, tz + 4.0), -90, "Temple")      # B1：彩门内侧北
    P("A5_IncenseBurner", "PROP_A5_IncenseBurner", (tx - 1.0, 0.0, tz), -90, "Temple")       # B2：香亭前（香亭在 tx-1.5）
    P("A5_IncenseTray_Temple", "PROP_A5_IncenseTray", (tx + 0.2, 0.0, tz + 1.4), -90, "Temple")
    P("A5_Offering", "PROP_Offering", (tx + 2.2, 0.0, tz), -90, "Temple")                    # B3：TempleFront 的 ANCHOR_Offering
    P("A5_OfferingCover", "PROP_A5_OfferingCover", (tx + 2.2, 0.0, tz), -90, "Temple")
    P("A5_Eulogy", "PROP_A5_Eulogy", (tx + 2.2, 0.86, tz - 0.55), -90, "Temple")             # B4：供桌右端
    P("A5_SideAltar", "PROP_A5_StreetAltar", (tx + 1.0, 0.0, tz - 5.2), 0, "Temple")         # B5：侧案（祭无名者）
    P("A5_SideTablet", "PROP_A5_NamelessTablet", (tx + 1.0, 0.82, tz - 5.12), 0, "Temple")
    P("A5_SideChair", "PROP_A5_MourningChair", (tx + 2.2, 0.0, tz - 5.0), -30, "Temple")
    P("A5_PaperBurner", "PROP_A5_PaperBurner", (-60.0, 0.0, 17.6), 0, "Temple")              # B6：河埠上
    P("A5_DrumGong", "PROP_DrumGong", (tx + 4.0, 0.0, tz - 3.2), -90, "Temple")             # B7 / G6
    for k in range(6):
        P(f"A5_RiverLantern_{k + 1:02d}", "PROP_A5_RiverLantern", (-56.0 + (k - 2.5) * 0.7, 0.0, 16.0), 0, "Temple")
    # ---- 环海楼（C1—C5、E1）
    fxp, _, fzp = FLAG_PLAT
    P("A5_OldFlag", "PROP_A5_OldFlag", (fxp + 4.4, 0.0, fzp + 3.6), -90, "Huanhai")          # C1：城门洞南侧旧旗杆断桩旁的木匣
    P("A5_FlagMendKit", "PROP_A5_FlagMendKit", (fxp - 1.2, 0.45 + 0.82, fzp - 2.6), -90, "Huanhai")   # C2：旗案上
    P("A5_FlagPatch", "PROP_A5_FlagPatch", (fxp - 1.1, 0.45 + 0.82, fzp - 3.3), -90, "Huanhai")
    P("A5_FlagPole", "PROP_A5_FlagPoleSet", (fxp + 1.5, 0.45, fzp), -90, "Huanhai")          # C3 / C4：旗座孔
    P("A5_SignalSet", "PROP_A5_SignalSet", (fxp + 0.2, 0.45, fzp + 2.8), -90, "Huanhai")     # C5
    P("A5_Placard", "PROP_A5_ProcessionPlacard", (fxp - 4.6, 0.0, fzp - 1.0), -90, "Huanhai")  # E1 起驾：引路牌
    P("A5_Firecracker", "PROP_A5_Firecracker", (fxp - 4.0, 0.0, fzp + 4.6), -90, "Huanhai")
    # ---- 主街（D1—D6、E2/E3、G5、G7、G8、G11—G14）
    P("A5_Dragon", "PROP_DragonLantern", (40.0, 0.0, 31.6), 90, "Street")                    # 龙头朝东（-Y→+X），龙身往西排开
    P("A5_DragonSpare", "PROP_A5_DragonSpare", (31.5, 0.0, 26.0), 0, "Street")
    P("A5_StreetAltar", "PROP_A5_StreetAltar", STREET_ALTAR, 180, "Street")                  # E3：面朝街心
    P("A5_StreetChair", "PROP_A5_MourningChair", (STREET_ALTAR[0] - 1.0, 0.0, STREET_ALTAR[2] - 0.1), 160, "Street")   # G14
    P("A5_StreetEulogy", "PROP_A5_Eulogy", (STREET_ALTAR[0], 0.82, STREET_ALTAR[2] + 0.1), 180, "Street")
    P("A5_SaltBasket", "PROP_A5_SaltBasket", (-10.0, 0.0, ZS1 + 0.2), 180, "Street")         # G5：盐铺门口
    P("A5_WaterQueue", "PROP_A5_WaterQueue", (3.8, 0.0, 26.2), 0, "Street")                  # G7：祠前街口
    P("A5_WaterQueue2", "PROP_A5_WaterQueue", (-20.0, 0.0, ZS0 + 0.2), 0, "Street")          # G13：主街（阿琴分水）
    P("A5_SeekWall", "PROP_A5_SeekWall", (-23.0, 0.0, ZS1 + 1.2), 180, "Street")             # 寻人墙（北侧院墙）
    P("A5_OldSlogan", "PROP_A5_OldSlogan", (18.0, 0.0, ZS1 + 1.2), 180, "Street")            # G8（北侧院墙）
    P("A5_ChildLantern", "PROP_A5_ChildLantern", (-3.8, 0.0, 26.4), 0, "Street")             # G12
    P("A5_ReturnBundle", "PROP_A5_ReturnBundle", (6.6, 0.0, 24.6), 70, "Street")
    P("A5_TrampledFlag", "PROP_ParadeFlag_B", (-30.0, 0.0, 29.0), 0, "Street")               # G11：被踩倒的牙旗（倒地，团结里转 90°）
    for k in range(9):
        P(f"A5_RoadMark_{k + 1}", "PROP_A5_RoadMark", (44.0 - k * 10.4, 0.0, ZS0 - 0.25), 0, "Street")
    for k in range(5):
        P(f"A5_LanternString_{k + 1}", "PROP_A5_LanternString", (-36.0 + k * 18.0 + 4.5, 0.0, 31.0), 90, "Street")


# ====================================================================== 50 个互动点（位置 / 站位，团结世界坐标）
# id: (锚点名, 互动点位置, 站位, 站位朝向 yaw)。站位 None = 不移动玩家。
def _points():
    dx, dy, dz = DESK
    tx, _, tz = TEMPLE_FRONT
    fxp, _, fzp = FLAG_PLAT
    st = (dx, 0.0, dz + 0.65)                                         # 修谱长案写字位（+Z 侧，离案沿 0.25 m，面朝 -Z）
    top = DESK_TOP + 0.02
    pts = {
        # A 祠堂 · 修谱（12）
        "A1": ("ANCHOR_A5_ShrineGate", (0.0, 1.2, 17.9), (0.0, 0.0, 19.0), 180),
        "A2": ("ANCHOR_A5_GenealogyCase", (-1.0, 1.5, -13.5), (-1.0, 0.6, -12.55), 180),
        "A3": ("ANCHOR_A5_RepairDesk", (dx, top, dz + 0.1), st, 180),
        "A4": ("ANCHOR_A5_Desk_Inspect", (dx, top, dz + 0.1), st, 180),
        "A5": ("ANCHOR_A5_Desk_Patch", (dx - 0.5, top, dz + 0.26), st, 180),
        "A6": ("ANCHOR_A5_Desk_Stitch", (dx, top, dz + 0.1), st, 180),
        "A7": ("ANCHOR_A5_Desk_Title", (dx, top, dz + 0.1), st, 180),
        "A8": ("ANCHOR_A5_Desk_Name1", (dx, top, dz + 0.1), st, 180),
        "A9": ("ANCHOR_A5_Desk_Name2", (dx, top, dz + 0.1), st, 180),
        "A10": ("ANCHOR_A5_Desk_Name3", (dx, top, dz + 0.1), st, 180),
        "A11": ("ANCHOR_A5_Desk_Seal", (dx + 0.95, top, dz + 0.15), st, 180),
        "A12": ("ANCHOR_A5_Tablet", (0.0, 1.9, -3.4), (0.0, 0.9, -0.6), 180),
        # B 汤和庙 · 路祭（7）
        "B1": ("ANCHOR_A5_TempleGate", (tx + 6.0, 0.8, tz + 4.0), (tx + 6.75, 0.0, tz + 4.0), -90),
        "B2": ("ANCHOR_A5_Incense", (tx - 1.0, 1.0, tz), (tx - 0.1, 0.0, tz), -90),
        "B3": ("ANCHOR_A5_Offering", (tx + 2.2, 0.95, tz), (tx + 2.95, 0.0, tz), -90),
        "B4": ("ANCHOR_A5_Eulogy", (tx + 2.2, 0.95, tz - 0.55), (tx + 2.95, 0.0, tz - 0.45), -90),
        "B5": ("ANCHOR_A5_SideAltar", (tx + 1.0, 0.95, tz - 5.2), (tx + 1.0, 0.0, tz - 4.55), 180),
        "B6": ("ANCHOR_A5_RiverBank", (-56.0, -0.3, 10.5), (-56.0, -0.45, 11.0), 180),
        "B7": ("ANCHOR_A5_Drum", (tx + 4.0, 1.0, tz - 3.2), (tx + 4.0, 0.0, tz - 2.45), 180),
        # C 环海楼 · 旗阵（5）
        "C1": ("ANCHOR_A5_HuanhaiFlag", (fxp + 4.4, 0.3, fzp + 3.6), (fxp + 3.75, 0.0, fzp + 3.6), 90),
        "C2": ("ANCHOR_A5_FlagTable", (fxp - 1.2, 1.3, fzp - 2.9), (fxp - 1.95, 0.45, fzp - 2.9), 90),
        "C3": ("ANCHOR_A5_FlagBase", (fxp + 1.5, 1.2, fzp), (fxp + 0.75, 0.45, fzp), 90),
        "C4": ("ANCHOR_A5_FlagRaise", (fxp + 1.5, 1.6, fzp), (fxp + 0.75, 0.45, fzp + 0.35), 90),
        "C5": ("ANCHOR_A5_Signal", (fxp + 0.2, 1.0, fzp + 2.8), (fxp - 0.5, 0.45, fzp + 2.8), 90),
        # D 主街 · 龙灯（6）
        "D1": ("ANCHOR_A5_DragonHead", (40.6, 2.0, 31.6), (40.6, 0.0, 30.4), 0),
        "D2": ("ANCHOR_A5_DragonBody", (35.0, 2.0, 31.6), (35.0, 0.0, 30.4), 0),
        "D3": ("ANCHOR_A5_DragonWords", (32.5, 2.0, 31.6), (32.5, 0.0, 30.4), 0),
        "D4": ("ANCHOR_A5_DragonRaise", (36.0, 1.2, 30.2), (36.0, 0.0, 29.4), 0),
        "D5": ("ANCHOR_A5_DragonDance", (24.0, 1.2, 31.0), None, 0),
        "D6": ("ANCHOR_A5_StreetExit", (-44.0, 1.2, 31.0), None, 0),
        # E 巡游（4）
        "E1": ("ANCHOR_A5_StreetStart", (fxp - 4.6, 1.2, fzp - 1.0), (fxp - 5.3, 0.0, fzp - 1.0), 90),
        "E2": ("ANCHOR_A5_StreetMid", (0.0, 1.2, 31.0), None, 0),
        "E3": ("ANCHOR_A5_RoadAltar", (STREET_ALTAR[0], 0.95, STREET_ALTAR[2]), (STREET_ALTAR[0], 0.0, STREET_ALTAR[2] - 0.65), 0),
        "E4": ("ANCHOR_A5_ReturnAltar", (0.0, 1.9, -3.4), (0.0, 0.9, -0.6), 180),
        # F 图鉴 / 结局（2）
        "F1": ("ANCHOR_A5_Codex", (dx, top, dz + 0.1), st, 180),
        "F2": ("ANCHOR_A5_EndingCam", (0.0, 0.9, -1.6), None, 180),
        # G 小人物（14）
        "G1": ("ANCHOR_A5_G1_LinApo", (-2.4, 0.5, 19.6), (-2.4, 0.0, 20.5), 180),
        "G2": ("ANCHOR_A5_G2_Xiaoman", (-57.1, -0.3, 10.5), (-57.1, -0.45, 11.0), 180),
        "G3": ("ANCHOR_A5_G3_Beam", (4.4, 1.0, 9.0), (5.4, 0.0, 9.65), 180),
        "G4": ("ANCHOR_A5_G4_Boat", (-53.6, -0.5, 10.3), (-54.9, -0.45, 10.65), 90),
        "G5": ("ANCHOR_A5_G5_Salt", (-10.0, 1.0, 34.6), (-10.0, 0.0, 33.75), 0),
        "G6": ("ANCHOR_A5_G6_Drum", (tx + 4.0, 1.0, tz - 3.2), (tx + 4.75, 0.0, tz - 3.2), -90),
        "G7": ("ANCHOR_A5_G7_Water", (3.8, 0.6, 26.2), (3.8, 0.0, 25.45), 0),
        "G8": ("ANCHOR_A5_G8_Slogan", (18.0, 1.8, 35.0), (18.0, 0.0, 34.0), 0),
        "G9": ("ANCHOR_A5_G9_Tablet", (3.55, 1.9, -4.25), (3.55, 0.9, -3.6), 180),
        "G10": ("ANCHOR_A5_G10_Steps", (tx - 7.0, 0.3, tz + 2.0), (tx - 6.3, 0.0, tz + 2.0), -90),
        "G11": ("ANCHOR_A5_G11_Flag", (-30.0, 0.3, 29.4), (-30.0, 0.0, 30.2), 180),
        "G12": ("ANCHOR_A5_G12_Lantern", (-3.8, 0.8, 26.4), (-3.8, 0.0, 25.7), 0),
        "G13": ("ANCHOR_A5_G13_WaterTeam", (-20.0, 0.6, 28.2), (-20.0, 0.0, 29.0), 180),
        "G14": ("ANCHOR_A5_G14_Chair", (STREET_ALTAR[0] - 1.0, 0.6, STREET_ALTAR[2] - 0.1), (STREET_ALTAR[0] - 1.0, 0.0, STREET_ALTAR[2] - 1.0), 0),
    }
    return pts


# 人物站位（团结世界坐标，yaw）：开场位置；导演按阶段挪动
CAST_SPOTS = {
    "A5_Player": ((0.0, 0.0, 21.5), 180),
    "A5_Bingzhi": ((-1.6, 0.9, -1.2), 180),
    "A5_LinApo": ((-2.4, 0.0, 20.0), 180),
    "A5_ChenShifu": ((5.4, 0.0, 10.0), 180),
    "A5_Xianghuo": ((4.4, 0.9, -3.4), 200),
    "A5_Xiaoman": ((-57.6, -0.45, 10.9), 160),
    "A5_ZhouShui": ((-54.8, -0.45, 11.3), 200),
    "A5_OldBoatman": ((-52.6, 0.0, 16.4), 220),
    "A5_Akun": ((-51.4, 0.0, 27.4), 200),
    "A5_Axiu": ((-10.8, 0.0, 35.0), 160),
    "A5_Aliang": ((5.0, 0.0, 26.8), 210),
    "A5_Aqin": ((-19.2, 0.0, 28.6), 200),
    "A5_Shitou": ((-3.0, 0.0, 25.9), 170),
}
CROWD_SPOTS = [((-8.0 + 2.1 * (i % 8), 0.0, 23.0 + 1.6 * (i // 8)), 180 + (i * 37) % 60 - 30) for i in range(20)]


# ====================================================================== 小工具
def _cells(outer, holes):
    """outer 矩形（x0, z0, x1, z1）减去若干矩形洞 → 矩形格子列表（团结坐标）。"""
    xs = sorted({outer[0], outer[2]} | {c for h in holes for c in (h[0], h[2]) if outer[0] < c < outer[2]})
    zs = sorted({outer[1], outer[3]} | {c for h in holes for c in (h[1], h[3]) if outer[1] < c < outer[3]})
    out = []
    for i in range(len(xs) - 1):
        for j in range(len(zs) - 1):
            cx, cz = (xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2
            if any(h[0] <= cx <= h[2] and h[1] <= cz <= h[3] for h in holes):
                continue
            out.append((xs[i], zs[j], xs[i + 1], zs[j + 1]))
    return out


def _quad_u(mb, x0, z0, x1, z1, y, mat):
    """团结坐标的水平面片（朝上）。"""
    b = mb.addv([u2b(x0, y, z0), u2b(x1, y, z0), u2b(x1, y, z1), u2b(x0, y, z1)])
    mb.face([b, b + 1, b + 2, b + 3], mat)   # u2b 在水平面内是 180° 旋转，不改手性：此顺序法线朝上


# ====================================================================== ENV_A5_Town
PAVED = [
    ("street", (XS0 - 1.0, ZS0, XS1 + 1.0, ZS1)),
    ("forecourt", (-10.0, 18.0, 10.0, ZS0)),
    ("temple", (-66.0, 18.0, XS0 - 1.0, 44.0)),
    ("riverwalk", (-70.0, RIVER[3], -44.0, 18.0)),
    ("muster", (XS1 + 1.0, 18.0, 61.5, 44.0)),
]


def build_town():
    """第五幕地面：土地（挖开祠堂占地与河道）+ 石板铺地（主街、祠前、庙前广场、河沿、环海门校场）+ 主街两侧路沿石 +
    河道（驳岸石墙、河床、水面 NOCOL_Water）+ 河沿石栏 + 外围院墙 + 主街北侧两段院墙（寻人墙 / 旧标语贴在上面）。
    碰撞：COL_Ground（地面、河床、驳岸）、COL_Bounds（外围墙、河沿石栏、东城门洞挡板，高 2.5 m）。"""
    x0, z0, x1, z1 = BOUNDS
    holes = [HALL_RECT, RIVER] + [r for _, r in PAVED]
    G, C = K.MB(), K.MB()
    for c in _cells((x0, z0, x1, z1), holes):
        _quad_u(G, c[0], c[1], c[2], c[3], 0.0, "M_Ground_Town")
    obj(G, "Ground", (0, 0, 0), uv=4.0)
    S = K.MB()
    for nm, r in PAVED:
        for c in _cells(r, [HALL_RECT, RIVER] if nm != "forecourt" else []):
            _quad_u(S, c[0], c[1], c[2], c[3], 0.02, "M_Road_Stone")
    for zc in (ZS0, ZS1):                                                               # 主街路沿石
        for k in range(int((XS1 - XS0) / 1.2)):
            xa = XS0 + k * 1.2
            if zc == ZS0 and -3.2 < xa < 3.2:
                continue                                                                # 祠前巷口不砌路沿
            ubox(S, xa + 0.02, zc - 0.12, xa + 1.18, zc + 0.12, 0.0, 0.06, "M_A5E_Curb")
    rng = random.Random(45)
    for _ in range(40):                                                                 # 石板缝里几块深色补石
        x = rng.uniform(XS0, XS1)
        z = rng.uniform(ZS0 + 0.3, ZS1 - 0.3)
        ubox(S, x, z, x + rng.uniform(0.4, 0.9), z + rng.uniform(0.3, 0.6), 0.02, 0.026, "M_A5E_Slab")
    obj(S, "Paving", (0, 0, 0), uv=2.0)
    # ---- 河道：驳岸（北岸 = 河沿步道南边，南岸），河床，水面
    R = K.MB()
    rx0, rz0, rx1, rz1 = RIVER
    ubox(R, rx0, rz0, rx1, rz1, BED_Y - 0.2, BED_Y, "M_A5E_Bed")
    for zz, sgn in ((rz1, 1), (rz0, -1)):
        za, zb = (zz, zz + 0.5) if sgn > 0 else (zz - 0.5, zz)
        ubox(R, rx0, za, rx1, zb, BED_Y, 0.0, "M_Bank_Stone")
        ubox(R, rx0, za, rx1, zb, 0.0, 0.08, "M_A5E_Curb")
    ubox(R, rx1, rz0 - 0.5, rx1 + 0.5, rz1 + 0.5, BED_Y, 0.0, "M_Bank_Stone")          # 东端堵头
    for k in range(int((rx1 - rx0) / 2.0)):                                            # 驳岸上一道青苔线
        xa = rx0 + k * 2.0
        ubox(R, xa, rz1 - 0.01, xa + 1.9, rz1 + 0.0, WATER_Y + 0.05, WATER_Y + 0.25, "M_A5E_Moss")
    obj(R, "Riverbed", (0, 0, 0), uv=2.0)
    Wt = K.MB()
    _quad_u(Wt, rx0, rz0, rx1, rz1, WATER_Y, "M_Water")
    obj(Wt, "NOCOL_Water", (0, 0, 0), uv=4.0)
    # ---- 河沿石栏（北岸，河埠台阶处 -58.5..-53.5 断开）
    Rl = K.MB()
    for xa, xb in ((-92.0, -58.6), (-53.4, rx1)):
        n = max(1, int((xb - xa) / 2.2))
        for k in range(n + 1):
            x = xa + (xb - xa) * k / n
            ubox(Rl, x - 0.12, rz1 + 0.1, x + 0.12, rz1 + 0.34, 0.08, 0.7, "M_Stone_Base")
        ubox(Rl, xa, rz1 + 0.14, xb, rz1 + 0.3, 0.5, 0.62, "M_Stone_Base")
    obj(Rl, "Railing", (0, 0, 0), uv=1.0)
    # ---- 外围院墙（粉墙黛瓦压顶）+ 主街北侧两段院墙
    Wl = K.MB()
    def wall(xa, za, xb, zb, h=2.8, t=0.4):
        ubox(Wl, xa, za, xb, zb, 0.0, h, "M_Plaster")
        ubox(Wl, xa - 0.1, za - 0.1, xb + 0.1, zb + 0.1, h, h + 0.12, "M_Roof_Tile")
        ubox(Wl, xa, za, xb, zb, 0.0, 0.5, "M_Plaster_Lower")
        ubox(C, xa, za, xb, zb, 0.0, 2.6, "M_Plaster")
    wall(x0, z0, x1, z0 + 0.4)
    wall(x0, z1 - 0.4, x1, z1)
    wall(x0, z0, x0 + 0.4, RIVER[1])
    wall(x0, RIVER[3], x0 + 0.4, z1)
    wall(x1 - 0.4, z0, x1, z1)
    for xa, xb in ((-30.85, -13.5), (11.75, 24.2)):                                    # 北侧店铺之间的院墙
        wall(xa, ZS1 + 1.2, xb, ZS1 + 1.6, h=3.0)
    obj(Wl, "Walls", (0, 0, 0), uv=2.0)
    # ---- 碰撞：地面（含铺地、河床、驳岸顶面）
    for c in _cells((x0, z0, x1, z1), [HALL_RECT, RIVER]):
        ubox(C, c[0], c[1], c[2], c[3], -0.3, 0.02, "M_Plaster")
    ubox(C, rx0, rz0, rx1, rz1, BED_Y - 0.4, BED_Y, "M_Plaster")
    ubox(C, rx0, rz1, -58.6, rz1 + 0.4, 0.0, 1.6, "M_Plaster")                         # 河沿石栏挡人（河埠台阶处断开）
    ubox(C, -53.4, rz1, rx1, rz1 + 0.4, 0.0, 1.6, "M_Plaster")
    ubox(C, rx1, rz0 - 0.5, rx1 + 0.5, rz1 + 0.5, BED_Y, 1.6, "M_Plaster")
    ubox(C, 70.8, 25.0, 71.4, 37.0, 0.0, 6.0, "M_Plaster")                             # 东城门洞外挡板（不出城）
    obj(C, "COL_Town", (0, 0, 0))
    anchor("ANCHOR_cam_top", u2b(0.0, 60.0, 16.0))


# ====================================================================== ENV_A5_RiverBank
def build_river_bank():
    """汤和庙南的河埠头（原点在岸沿地面中点，水在 -Y 一侧；团结里 yaw 180 让台阶朝南下到河）：
    Steps 五级石阶从地面（0）下到踏步平台（-0.45，水面 -0.75 之上 0.3 m），Landing 3.2 × 1.4 m 平台，两根系船石桩 Bollard_L/R，
    Boat 一条小木乌篷船（原点在水面，船头朝 +X，篷可见；周水 G4 拉船时整条沿 X 移动），Mooring 缆绳（桩到船头），
    ANCHOR_Launch_01..06 放灯点（水面上，B6 / G2 河灯落点），ANCHOR_Use 平台站位，ANCHOR_Boat_Pull 拉船站位，FX_Water 水花。"""
    S, C = K.MB(), K.MB()
    W = 2.5
    for k in range(5):
        z1 = -0.09 * (k + 1)
        y0, y1 = -0.5 * k, -0.5 * (k + 1)
        S.box(-W, y1, z1 - 0.05, W, y0, z1 + 0.0 if k else 0.0, "M_Stone_Base")
        S.box(-W, y1, -1.6, W, y0, z1 - 0.05, "M_Bank_Stone")
    S.box(-1.6, -3.9, -1.6, 1.6, -2.5, -0.45, "M_Bank_Stone")                       # 平台
    S.box(-1.65, -3.95, -0.47, 1.65, -2.5, -0.45, "M_Stone_Base")
    for sx in (-1, 1):                                                                  # 台阶两侧压阑石
        S.box(sx * W - 0.15 * sx - 0.15, -2.5, -0.45, sx * W - 0.15 * sx + 0.15, 0.0, 0.1, "M_Stone_Base")
    obj(S, "Steps", (0, 0, 0), uv=1.0)
    C.prism([(0.0, 0.0), (-2.5, -0.45), (-2.5, -1.6), (0.0, -1.6)], "x", -W, W, "M_Plaster")      # 台阶斜坡碰撞
    C.box(-1.6, -3.9, -1.6, 1.6, -2.5, -0.45, "M_Plaster")
    C.box(-1.75, -4.1, -0.45, 1.75, -3.95, 0.6, "M_Plaster")                         # 平台边挡板（不掉进河）
    for sx in (-1, 1):
        C.box(sx * 1.6, -4.1, -0.45, sx * 1.75, -2.5, 0.6, "M_Plaster")               # 平台两侧
        C.box(sx * W, -2.5, -1.6, sx * (W + 0.3), 0.0, 0.8, "M_Plaster")              # 台阶两侧
    obj(C, "COL_RiverBank", (0, 0, 0))
    for s, x in (("L", 1.35), ("R", -1.35)):
        mb = K.MB()
        mb.cyl(0, 0, 0, 0.55, 0.11, "M_Stone_Base", seg=8, r_top=0.09)
        mb.cyl(0, 0, 0.45, 0.5, 0.12, "M_A5E_StoneDark", seg=8)
        obj(mb, f"Bollard_{s}", (x, -3.75, -0.45), uv=0.5)
    # 小木船（乌篷）：原点在水面，长 4.6 m
    mb = K.MB()
    Lh, Bw = 2.3, 0.62
    sec = []
    for i in range(9):
        t = i / 8
        x = -Lh + 2 * Lh * t
        w = Bw * math.sin(math.pi * (0.1 + 0.8 * t)) + 0.08
        zb = -0.28 + 0.18 * (2 * t - 1) ** 4
        sec.append((x, w, zb, 0.22 + 0.12 * (2 * t - 1) ** 2))
    for a, b in zip(sec, sec[1:]):
        for side in (-1, 1):
            q = [(a[0], side * a[1], a[3]), (b[0], side * b[1], b[3]), (b[0], side * b[1] * 0.6, b[2]), (a[0], side * a[1] * 0.6, a[2])]
            bb = mb.addv(q)
            mb.face([bb, bb + 1, bb + 2, bb + 3] if side < 0 else [bb + 3, bb + 2, bb + 1, bb], "M_A5E_Boat")
            mb.face([bb + 3, bb + 2, bb + 1, bb] if side < 0 else [bb, bb + 1, bb + 2, bb + 3], "M_A5E_BoatDark")
        bb = mb.addv([(a[0], -a[1] * 0.6, a[2]), (b[0], -b[1] * 0.6, b[2]), (b[0], b[1] * 0.6, b[2]), (a[0], a[1] * 0.6, a[2])])
        mb.face([bb, bb + 1, bb + 2, bb + 3], "M_A5E_BoatDark")
        mb.face([bb + 3, bb + 2, bb + 1, bb], "M_A5E_BoatDark")
    for x in (-1.2, 0.0, 1.2):
        mb.box(x - 0.06, -0.55, 0.05, x + 0.06, 0.55, 0.1, "M_A5E_Wood")
    for k in range(7):                                                                  # 乌篷：半圆竹篷
        a0, a1 = math.pi * k / 7, math.pi * (k + 1) / 7
        mb.box(-0.6, 0.55 * math.cos(a0) if math.cos(a0) < math.cos(a1) else 0.55 * math.cos(a1), 0.2 + 0.5 * min(math.sin(a0), math.sin(a1)),
               0.6, 0.55 * max(math.cos(a0), math.cos(a1)), 0.24 + 0.5 * max(math.sin(a0), math.sin(a1)), "M_A5E_Mat")
    tb(mb, (1.9, 0.0, 0.2), (2.1, 0.0, 1.1), 0.02, "M_A5E_WoodDark", seg=4)            # 船头竹篙
    obj(mb, "Boat", (3.4, -3.7, -0.75), uv=0.5)
    mb = K.MB()
    tb(mb, (1.35, -3.75, 0.05), (1.1 + 2.4, -3.7, 0.0), 0.012, "M_A5E_Rope", seg=3)
    obj(mb, "NOCOL_Mooring", (0, 0, -0.45), uv=0.5)
    for k in range(6):
        anchor(f"ANCHOR_Launch_{k + 1:02d}", (-1.0 + 0.4 * k, -4.5 - 0.35 * (k % 2), -0.75))
    anchor("ANCHOR_Use", (0.0, -3.0, -0.45))
    anchor("ANCHOR_Boat_Pull", (1.1, -3.35, -0.45))
    anchor("ANCHOR_Boat_Moored", (1.9, -4.2, -0.75))
    fx("FX_Water", (0.0, -4.5, -0.74))


# ====================================================================== ENV_A5_FlagPlatform
def build_flag_platform():
    """环海楼前旗台（原点在台中心地面，正面 -Y 朝主街；团结里 yaw -90）：Platform 8 × 10 m、高 0.45 m 石台，正面三级台阶；
    Socket 旗座孔（放 PROP_A5_FlagPoleSet，ANCHOR_Socket），FlagTable 旗案（2.4 × 0.8，C2 补旗），OldStump 1941 旧旗杆断桩
    （C1：残旗木匣放旁边），Array_Bases 四周 8 个旗阵插座（ANCHOR_Array_01..08 插 PROP_ParadeFlag_*），
    ANCHOR_Muster 起驾集合点（台前），ANCHOR_Crowd_01..08 观礼人站位。COL_FlagPlatform。"""
    S, C = K.MB(), K.MB()
    X, Y, H = 4.0, 5.0, 0.45
    S.box(-X, -Y, 0, X, Y, H, "M_Stone_Base")
    S.box(-X - 0.05, -Y - 0.05, H - 0.04, X + 0.05, Y + 0.05, H + 0.02, "M_Wall_Top")
    for k in range(3):
        S.box(-2.2, -Y - 0.45 * (3 - k), 0, 2.2, -Y - 0.45 * (2 - k), H * (k + 1) / 3, "M_Stone_Base")
    C.box(-X, -Y, 0, X, Y, H, "M_Plaster")
    C.prism([(-Y - 1.35, 0.0), (-Y, H), (-Y, 0.0)], "x", -2.2, 2.2, "M_Plaster")
    for sx in (-1, 1):                                                                 # 侧面台阶（两头上台）
        for k in range(3):
            S.box(sx * X, -1.5, 0, sx * (X + 0.45 * (3 - k)), 1.5, H * (k + 1) / 3, "M_Stone_Base")
        C.prism([(sx * (X + 1.35), 0.0), (sx * X, H), (sx * X, 0.0)] if sx > 0 else
                [(sx * X, 0.0), (sx * X, H), (sx * (X + 1.35), 0.0)], "y", -1.5, 1.5, "M_Plaster")
    obj(S, "Platform", (0, 0, 0), uv=1.0)
    mb = K.MB()                                                                       # 旗座孔：方石框
    for sx in (-1, 1):
        mb.box(sx * 0.35 - 0.12, -0.47, H, sx * 0.35 + 0.12, 0.47, H + 0.12, "M_A5E_StoneDark")
        mb.box(-0.47, sx * 0.35 - 0.12, H, 0.47, sx * 0.35 + 0.12, H + 0.12, "M_A5E_StoneDark")
    obj(mb, "Socket", (0, 1.5, 0), uv=0.5)
    mb = K.MB()                                                                       # 旗案
    mb.box(-1.2, -0.4, 0.78, 1.2, 0.4, 0.82, "M_A5E_Wood")
    for sx in (-1, 1):
        for sy in (-1, 1):
            mb.box(sx * 1.1 - 0.04, sy * 0.32 - 0.04, 0, sx * 1.1 + 0.04, sy * 0.32 + 0.04, 0.78, "M_A5E_WoodDark")
    mb.box(-1.0, -0.3, 0.82, 1.0, 0.3, 0.825, "M_A5E_Felt")
    obj(mb, "FlagTable", (2.9, -1.2, H), uv=0.5)
    C.box(2.9 - 1.2, -1.2 - 0.4, H, 2.9 + 1.2, -1.2 + 0.4, H + 0.82, "M_Plaster")
    mb = K.MB()                                                                       # 旧旗杆断桩（烧过，劈裂）
    mb.cyl(0, 0, 0, 0.9, 0.11, "M_A5E_WoodDark", seg=8, r_top=0.09)
    mb.prism([(-0.09, 0.9), (0.09, 0.9), (0.02, 1.25)], "y", -0.05, 0.05, "M_A5E_WoodDark")
    mb.box(-0.3, -0.25, 0, 0.3, 0.25, 0.3, "M_A5E_StoneDark")
    obj(mb, "OldStump", (-4.4, 5.6, 0), uv=0.5)
    C.cyl(-4.4, 5.6, 0, 1.2, 0.3, "M_Plaster", seg=6)
    mb = K.MB()
    arr = [(-3.4, -4.4), (3.4, -4.4), (-3.4, -1.5), (3.4, -1.5), (-3.4, 1.5), (3.4, 1.5), (-3.4, 4.4), (3.4, 4.4)]
    for x, y in arr:
        mb.box(x - 0.2, y - 0.2, H, x + 0.2, y + 0.2, H + 0.3, "M_Stone_Base")
        mb.cyl(x, y, H + 0.3, H + 0.32, 0.06, "M_A5E_StoneDark", seg=6)
    obj(mb, "Array_Bases", (0, 0, 0), uv=0.5)
    obj(C, "COL_FlagPlatform", (0, 0, 0))
    for k, (x, y) in enumerate(arr):
        anchor(f"ANCHOR_Array_{k + 1:02d}", (x, y, H + 0.3))
    anchor("ANCHOR_Socket", (0, 1.5, H))
    anchor("ANCHOR_Table", (2.9, -1.2, H + 0.825))
    anchor("ANCHOR_Muster", (0, -8.0, 0))
    for k in range(8):
        anchor(f"ANCHOR_Crowd_{k + 1:02d}", (-4.5 + 1.3 * k, -10.0 - (k % 2) * 0.8, 0))


# ====================================================================== ENV_A5_ShrineSet（祠堂局部 = 世界，Blender 坐标）
def build_shrine_set():
    """1945 祠堂陈设（叠在 BLD_INT_AncestralHall 上，同原点）：
    NOCOL_Banner_01..04 正厅前檐四条新幡（两白两红，各 0.45 × 2.4，0..1 UV 写字，原点在幡顶挂钩）；
    SET_TabletTable 正厅东侧新木牌桌（六块新做的浅色木牌 + 一块无名牌位的空位 ANCHOR_A5_NamelessSlot），新旧牌位颜色不一样；
    NOCOL_FloorBits 天井 / 正厅地上的香灰、木屑、纸边；SET_OldBricks 门厅墙角从废墟捡回的旧砖；NOCOL_Soot 正厅前檐梁上烟熏黑。
    锚点：ANCHOR_A5_* 修谱位、人物站位（与 Data/act5_anchors.json 的 points 一致）。"""
    ZH = 0.9
    for k, (x, mat) in enumerate(((-5.2, "M_A5E_BannerWhite"), (-3.2, "M_A5E_BannerRed"), (3.2, "M_A5E_BannerRed"),
                                  (5.2, "M_A5E_BannerWhite"))):
        mb = K.MB()
        b = mb.addv([(-0.22, 0, -2.4), (0.22, 0, -2.4), (0.22, 0, 0), (-0.22, 0, 0)])
        mb.face([b, b + 1, b + 2, b + 3], mat)
        mb.face([b + 3, b + 2, b + 1, b], mat)
        tb(mb, (-0.26, 0, 0.02), (0.26, 0, 0.02), 0.012, "M_A5E_WoodDark", seg=4)
        mb.prism([(-0.22, -2.4), (0.22, -2.4), (0.0, -2.62)], "y", -0.002, 0.002, mat)
        ob = obj(mb, f"NOCOL_Banner_0{k + 1}", (x, -2.75, ZH + 4.1), uv=0.5)
        P4.uv01(ob, 0, 2, flip_axis=(1, 1))
    mb = K.MB()                                                                        # 新木牌桌（Blender x = -3.55 → 团结 x = 3.55）
    tx, ty = -3.55, 4.25
    mb.box(tx - 0.65, ty - 0.25, ZH + 0.76, tx + 0.65, ty + 0.25, ZH + 0.8, "M_A5E_Lacquer")
    for sx in (-1, 1):
        for sy in (-1, 1):
            mb.box(tx + sx * 0.58 - 0.03, ty + sy * 0.19 - 0.03, ZH, tx + sx * 0.58 + 0.03, ty + sy * 0.19 + 0.03, ZH + 0.76, "M_A5E_WoodDark")
    for k in range(6):
        x = tx - 0.55 + k * 0.17 + (0.17 if k >= 3 else 0)
        mb.box(x - 0.05, ty + 0.06, ZH + 0.8, x + 0.05, ty + 0.14, ZH + 0.84, "M_A5E_WoodDark")
        mb.box(x - 0.04, ty + 0.09, ZH + 0.84, x + 0.04, ty + 0.11, ZH + 1.14, "M_A5E_WoodNew")
    obj(mb, "SET_TabletTable", (0, 0, 0), uv=0.5)
    anchor("ANCHOR_A5_NamelessSlot", (tx, ty, ZH + 0.8))
    rng = random.Random(1945)
    mb = K.MB()
    for _ in range(26):
        x, y = rng.uniform(-6.5, 6.5), rng.uniform(-10.5, -6.3)
        kind = rng.random()
        with mb.at(x, y, 0.005, rz=rng.uniform(0, 180)):
            if kind < 0.35:
                mb.box(-0.05, -0.015, 0, 0.05, 0.015, 0.006, "M_A5E_Saw")
            elif kind < 0.7:
                P4.plate(mb, P4.blob(rng, 0, 0, rng.uniform(0.06, 0.14), n=7), 0.0, 0.004, "M_A5E_Ash")
            else:
                mb.box(-0.06, -0.03, 0, 0.06, 0.03, 0.002, "M_A5E_PaperEdge")
    for _ in range(10):                                                                # 正厅里也有一点
        x, y = rng.uniform(-5.0, 5.0), rng.uniform(-2.0, 1.5)
        with mb.at(x, y, ZH + 0.025, rz=rng.uniform(0, 180)):
            P4.plate(mb, P4.blob(rng, 0, 0, rng.uniform(0.05, 0.1), n=6), 0.0, 0.003, "M_A5E_Ash")
    obj(mb, "NOCOL_FloorBits", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                        # 门厅西北墙角旧砖（团结 (-8.6, 0, 16.4)）
    for k in range(22):
        lvl = k // 8
        i = k % 8
        x = 8.2 + (i % 4) * 0.25 + (0.12 if lvl % 2 else 0) - lvl * 0.05
        y = -16.8 + (i // 4) * 0.13
        with mb.at(x, y, 0.06 + lvl * 0.065, rz=rng.uniform(-8, 8)):
            mb.box(-0.12, -0.055, -0.03, 0.12, 0.055, 0.03, "M_A5E_BrickOld" if (k % 3) else "M_A5E_Brick")
    obj(mb, "SET_OldBricks", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                        # 正厅前檐梁烟熏（贴在檐下的黑斑）
    for x in (-4.8, -1.6, 2.2, 5.0):
        P4.plate(mb, [(x - 0.9, -2.62), (x + 0.8, -2.62), (x + 0.6, -2.58), (x - 0.7, -2.58)], ZH + 3.55, ZH + 3.9, "M_Soot" if False else "M_A5E_StoneDark")
    obj(mb, "NOCOL_Soot", (0, 0, 0), uv=0.3)
    pts = _points()
    for pid, (aname, pos, stand, yaw) in pts.items():
        if not (-10.2 < pos[0] < 10.2 and -18.8 < pos[2] < 18.8):
            continue                                                                   # 只放祠堂里的
        a = anchor(aname, u2b(*pos))
        a["interaction"] = pid
        if stand is not None:
            s = anchor(aname + "_Stand", u2b(*stand))
            s.rotation_euler = (0, 0, math.radians(-yaw))
    for nm in ("A5_Bingzhi", "A5_LinApo", "A5_ChenShifu", "A5_Xianghuo"):
        pos, yaw = CAST_SPOTS[nm]
        a = anchor("ANCHOR_" + nm, u2b(*pos))
        a.rotation_euler = (0, 0, math.radians(-yaw))


# ====================================================================== 注册
def recipes():
    return {
        "ENV_A5_Town": ("Environments", build_town),
        "ENV_A5_RiverBank": ("Environments", build_river_bank),
        "ENV_A5_FlagPlatform": ("Environments", build_flag_platform),
        "ENV_A5_ShrineSet": ("Environments", build_shrine_set),
    }


# ====================================================================== 锚点 JSON
def _world(place, yaw, local_unity):
    a = math.radians(yaw)
    x, y, z = local_unity
    return [round(place[0] + x * math.cos(a) + z * math.sin(a), 4), round(place[1] + y, 4),
            round(place[2] - x * math.sin(a) + z * math.cos(a), 4)]


SCAN = ("ENV_A5_Town", "ENV_A5_RiverBank", "ENV_A5_FlagPlatform", "ENV_A5_ShrineSet", "ENV_TempleFront", "ENV_A4_HallSet",
        "PROP_A5_ScaffoldSmall", "PROP_A5_FlagPoleSet", "PROP_A5_StreetAltar", "PROP_DragonLantern")


def dump_anchors(path):
    import build_yongchang as BY      # noqa: F401  （导入即汇总全部配方）
    _layout()
    out = {
        "_doc": "第五幕布局与锚点（rupu_a5_env.py --anchors 生成，不手改）。全部是团结世界坐标（x = 东、z = 北、y = 上，m）；"
                "祠堂原点 = 世界原点。placements：场景件 / 建筑 / 道具（asset、pos、yaw 度、root = 所属根）；"
                "objects：SCAN 列出的资产里 ANCHOR_* / FX_* / INT_* 等子物体换算到世界（按该资产第一个 placement）；"
                "points：50 个互动点（anchor 名、pos、stand 站位、yaw 站位朝向）；cast：人物开场站位；crowd：群众站位。",
        "convention": {"blender_to_unity": "(X,Y,Z) -> (-X, Z, -Y)", "yaw": "unity_yaw = -blender_rz",
                       "rotation": "world = pos + R_yaw(local)，R_yaw 绕 +Y"},
        "placements": {}, "objects": {}, "points": {}, "cast": {}, "crowd": [],
    }
    for name, (asset, pos, yaw, root) in PLACEMENTS.items():
        out["placements"][name] = {"asset": asset, "pos": list(pos), "yaw": yaw, "root": root}
    first = {}
    for name, (asset, pos, yaw, root) in PLACEMENTS.items():
        first.setdefault(asset, (name, pos, yaw))
    for asset in SCAN:
        if asset not in first or asset not in BY.RECIPES:
            continue
        pname, pos, yaw = first[asset]
        cat, fn = BY.RECIPES[asset]
        bpy.ops.wm.read_factory_settings(use_empty=True)
        fn()
        bpy.context.view_layer.update()
        rows = {}
        for o in sorted(bpy.context.scene.objects, key=lambda o: o.name):
            if not o.name.startswith(("ANCHOR_", "FX_", "INT_", "Boat", "Beam", "Pole", "Seg_", "Head", "Tail", "Pearl")):
                continue
            mw = o.matrix_world
            lu = b2u(mw.translation)
            lrz = math.degrees(mw.to_euler().z)
            r = {"world": _world(pos, yaw, lu), "local": lu, "yaw": round(yaw - lrz, 2), "placement": pname}
            if "interaction" in o.keys():
                r["ids"] = o["interaction"]
            rows[o.name] = r
        out["objects"][asset] = rows
    for pid, (aname, pos, stand, yaw) in _points().items():
        out["points"][pid] = {"anchor": aname, "pos": [round(c, 4) for c in pos],
                              "stand": [round(c, 4) for c in stand] if stand else None, "yaw": yaw}
    for nm, (pos, yaw) in CAST_SPOTS.items():
        out["cast"][nm] = {"pos": list(pos), "yaw": yaw}
    out["crowd"] = [{"pos": [round(c, 3) for c in p], "yaw": y} for p, y in CROWD_SPOTS]
    out["regions"] = {"street": [XS0, ZS0, XS1, ZS1], "hall": list(HALL_RECT), "river": list(RIVER), "bounds": list(BOUNDS),
                      "water_y": WATER_Y}
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)
    print("[a5_env] 锚点写入", path, "placements", len(out["placements"]), "points", len(out["points"]))


_layout()

if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--anchors" in argv:
        dump_anchors(argv[argv.index("--anchors") + 1])
