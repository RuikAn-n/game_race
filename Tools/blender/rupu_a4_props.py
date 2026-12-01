"""
《入谱》第四幕 1941 藏谱 · 新增道具（Docs/入谱_第四幕_建模与场景方案_v1.md §3 / §3.1 / §2.2 旧谱）
（Blender bpy，程序化白模；由 build_yongchang.py 统一生成/导出，recipes() 返回 {资产名: (分类, 生成函数)}）

约定：
  - 1 unit = 1 m；正面朝 Blender -Y（团结 +Z）；道具原点在底面中心（贴墙件在贴墙面 y=0 的底边中点，几何在 y<0 一侧）。
  - 会动 / 会切换状态的部件是固定名字的子物体（Basin / Water / Towel / Lid / Cloth_Wrapped / Brick_01..05 …），
    子物体原点 = 枢轴（Lid 在后沿铰链，Handle 在提梁轴，Flame 在灯芯顶，手持件在握点）。物体本身不带旋转。
  - ANCHOR_* 空物体是站位 / 手位 / 放置点，FX_* 空物体是特效挂点；NOCOL_* 不加碰撞（雪、灰、贴花面片）。
  - 要贴字 / 贴图的面（封条 Strip、题签 Title_Slip、照片正反面、粉笔暗记、补纸、纸条）是 0..1 平面 UV，其余 0.2 m 盒式 UV。
  - 材质前缀 M_A4P_*（颜色写在 Base Color，低饱和，取自 CLAUDE.md 色板）。
"""
import math
import random

import bpy
from mathutils import Vector

import rupu_kit as K
import rupu_act2 as A2
import rupu_a2_text as T2

K.PALETTE.update({
    "M_A4P_Wood": "#6b5039", "M_A4P_WoodDark": "#3e2f24", "M_A4P_WoodOld": "#5a4a3a", "M_A4P_WoodWet": "#5e4c3a",
    "M_A4P_Camphor": "#8a5a3b", "M_A4P_CamphorDark": "#6a4430", "M_A4P_Brass": "#8f7a44", "M_A4P_BrassDark": "#6a5a34",
    "M_A4P_Pewter": "#7a7a72", "M_A4P_Iron": "#45484a", "M_A4P_Steel": "#8a8d8c", "M_A4P_Stone": "#7d7b72",
    "M_A4P_Water": "#4F6B6A", "M_A4P_Towel": "#d8ccb2", "M_A4P_TowelStripe": "#4f6b6a",
    "M_A4P_Paper": "#E8DCC8", "M_A4P_PaperOld": "#cdbd98", "M_A4P_PaperEdge": "#b9a67e", "M_A4P_PaperScorch": "#7a5a3a",
    "M_A4P_Paste": "#e6e0cf", "M_A4P_Ceramic": "#c9c3b2", "M_A4P_CeramicBlue": "#4f5f6a", "M_A4P_Bristle": "#b8a888",
    "M_A4P_Thread": "#d6cfbe", "M_A4P_ThreadOld": "#b8ae96", "M_A4P_Bone": "#d9cfb4", "M_A4P_Bamboo": "#a08c5a",
    "M_A4P_OilCloth": "#94804f", "M_A4P_OilClothDark": "#6e5c38", "M_A4P_Rope": "#b0a07a",
    "M_A4P_Oil": "#3a3022", "M_A4P_Wick": "#e8dcc8", "M_A4P_Fire": "#C4552E", "M_A4P_Ember": "#e08a40",
    "M_A4P_SealStrip": "#ddd3bd", "M_A4P_SealRed": "#8a2e26", "M_A4P_PasteMark": "#c8bfa8",
    "M_A4P_Kraft": "#a08a64", "M_A4P_KraftDark": "#857050", "M_A4P_PhotoFront": "#6a6860", "M_A4P_PhotoBack": "#d8ceb6",
    "M_A4P_PhotoEdge": "#e0d8c4", "M_A4P_RedString": "#9a3a2c", "M_A4P_Chalk": "#e0ddd2", "M_A4P_ChalkDecal": "#d8d4c8",
    "M_A4P_Cloth": "#6e6a5e", "M_A4P_ClothLight": "#8a8576", "M_A4P_Feather": "#6a5a44", "M_A4P_FeatherLight": "#9a8462",
    "M_A4P_Brick": "#6c6a63", "M_A4P_BrickDark": "#55534d", "M_A4P_Mortar": "#a8a294",
    "M_A4P_Snow": "#d9d9d2", "M_A4P_SnowDirty": "#b9b7ad", "M_A4P_Ash": "#5f5b55", "M_A4P_AshLight": "#8a857c",
    "M_A4P_Indigo": "#46546a", "M_A4P_IndigoFade": "#56626f", "M_A4P_IndigoDark": "#2e3844", "M_A4P_Corner": "#4a3a2c",
    "M_A4P_Slip": "#c2b28e", "M_A4P_Ink": "#151311",
})

obj = A2.obj
tb, el, bx = A2.tb, A2.el, A2.bx


# ================================================================= 小工具
def empty(name, loc, kind="ARROWS", size=0.08, parent=None):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = kind
    e.empty_display_size = size
    e.location = loc
    bpy.context.scene.collection.objects.link(e)
    if parent is not None:
        e.parent = parent
        e.location = Vector(loc) - parent.location
    return e


def anchor(name, loc, size=0.08, parent=None):
    return empty(name, loc, "ARROWS", size, parent)


def fx(name, loc, parent=None):
    return empty(name, loc, "SPHERE", 0.04, parent)


def parent_keep(ob, parent):
    """挂到父物体下且保持世界位置（父物体只有平移）。"""
    ob.parent = parent
    ob.location = ob.location - parent.location
    return ob


def revolve(mb, prof, mat, seg=12, x=0.0, y=0.0):
    """回转体：prof = [(r, z), ...]，相邻两圈连成面；r=0 的点收成一个顶点（扇形封口）。
    做空心碗 / 桶：外底 → 外壁 → 口沿 → 内壁 → 内底，r 回到 0 即封口。"""
    rings = []
    for r, z in prof:
        if r < 1e-6:
            rings.append([mb.addv([(x, y, z)])])
        else:
            b = mb.addv([(x + r * math.cos(2 * math.pi * i / seg), y + r * math.sin(2 * math.pi * i / seg), z)
                         for i in range(seg)])
            rings.append([b + i for i in range(seg)])
    for A, B in zip(rings, rings[1:]):
        if len(A) == 1 and len(B) == 1:
            continue
        for i in range(seg):
            j = (i + 1) % seg
            if len(A) == 1:
                mb.face([A[0], B[i], B[j]], mat)
            elif len(B) == 1:
                mb.face([A[i], A[j], B[0]], mat)
            else:
                mb.face([A[i], A[j], B[j], B[i]], mat)


def sheet(mb, x0, y0, x1, y1, nx, ny, h, mat, t=0.004, side_mat=None):
    """起伏的薄片（布、纸）：顶面高度 h(x, y)，厚 t。"""
    side_mat = side_mat or mat
    top, bot = {}, {}
    for i in range(nx + 1):
        for j in range(ny + 1):
            x = x0 + (x1 - x0) * i / nx
            y = y0 + (y1 - y0) * j / ny
            z = h(x, y)
            top[i, j] = mb.addv([(x, y, z)])
            bot[i, j] = mb.addv([(x, y, z - t)])
    for i in range(nx):
        for j in range(ny):
            mb.face([top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1]], mat)
            mb.face([bot[i, j + 1], bot[i + 1, j + 1], bot[i + 1, j], bot[i, j]], mat)
    edge = [(i, 0) for i in range(nx)] + [(nx, j) for j in range(ny)] + \
           [(i, ny) for i in range(nx, 0, -1)] + [(0, j) for j in range(ny, 0, -1)]
    for k, a in enumerate(edge):
        b = edge[(k + 1) % len(edge)]
        mb.face([bot[a], bot[b], top[b], top[a]], side_mat)


def plate(mb, pts, z0, z1, mat):
    """XY 凸多边形薄片（纸、补纸、封条两端的浆痕）。"""
    mb.prism(pts, "z", z0, z1, mat)


def blob(rng, cx, cy, r, n=7, sq=1.0, jit=0.25):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        rr = r * (1 - jit + jit * rng.random())
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a) * sq))
    return pts


def uv01(ob, a=0, b=1, flip_axis=None):
    """平面 0..1 UV（u 取轴 a、v 取轴 b，按物体包围盒归一化）；flip_axis=(轴, 符号) 的面 u 镜像（背面读正字）。"""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new()
    uvl = me.uv_layers.active.data
    co = [v.co for v in me.vertices]
    lo = [min(c[i] for c in co) for i in range(3)]
    hi = [max(c[i] for c in co) for i in range(3)]
    da, db = max(hi[a] - lo[a], 1e-6), max(hi[b] - lo[b], 1e-6)
    for p in me.polygons:
        flip = flip_axis is not None and p.normal[flip_axis[0]] * flip_axis[1] > 0.3
        for li in p.loop_indices:
            c = co[me.loops[li].vertex_index]
            u = (c[a] - lo[a]) / da
            uvl[li].uv = (1.0 - u if flip else u, (c[b] - lo[b]) / db)


def quad_down(name, x0, x1, y0, y1, z, mat, parent=None):
    """朝下（-Z）的平面面片，UV u 镜像，翻过来看是正字（照片背面）。"""
    return T2.mesh_obj(name, [(x0, y1, z), (x1, y1, z), (x1, y0, z), (x0, y0, z)], [[0, 1, 2, 3]],
                       [[(1, 1), (0, 1), (0, 0), (1, 0)]], mat, parent)


def ring_x(mb, c, r, t, mat, seg=10, axis="y"):
    """一圈细杆拼的环（提环 / 拉环）：圆心 c、半径 r、杆粗 t，环面法线沿 axis。"""
    cx, cy, cz = c
    pts = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        u, v = r * math.cos(a), r * math.sin(a)
        pts.append((cx + u, cy, cz + v) if axis == "y" else (cx, cy + u, cz + v) if axis == "x" else (cx + u, cy + v, cz))
    for i in range(seg):
        tb(mb, pts[i], pts[(i + 1) % seg], t, mat, seg=4)


# ================================================================= P0 · §3
def build_wash_basin():
    """净手盆（A1 净手）：四足木盆架（后两足高出做搭巾杆）+ 铜盆 + 水面 + 搭在杆上的手巾。
    Stand 盆架（原点地面）；Basin 铜盆（原点盆底中心，可端起）；Water 水面（原点水面中心，可隐藏 / 降低）；
    Towel 手巾（原点在搭巾杆上，取下擦手）。ANCHOR_Use 站位、ANCHOR_Hands 洗手位、FX_Water 水花 / 涟漪。"""
    L, ZT = 0.17, 0.62                 # 足距（半）、上框高度
    mb = K.MB()
    for sx in (-1, 1):
        for sy in (-1, 1):
            top = 1.36 if sy > 0 else ZT + 0.04
            mb.box(sx * L - 0.016, sy * L - 0.016, 0, sx * L + 0.016, sy * L + 0.016, top, "M_A4P_Wood")
    for z0, z1, w in ((ZT, ZT + 0.035, 0.028), (0.14, 0.165, 0.02)):            # 上框 + 下撑
        for s in (-1, 1):
            mb.box(-L, s * L - w / 2, z0, L, s * L + w / 2, z1, "M_A4P_Wood")
            mb.box(s * L - w / 2, -L, z0, s * L + w / 2, L, z1, "M_A4P_Wood")
    for s in (-1, 1):                                                             # 上框四角内的托木（托住盆底）
        mb.box(-L, s * 0.1 - 0.012, ZT - 0.02, L, s * 0.1 + 0.012, ZT + 0.005, "M_A4P_WoodDark")
    mb.box(-L, L - 0.012, 0.95, L, L + 0.012, 0.99, "M_A4P_Wood")                 # 后背横枨
    mb.box(-0.06, L - 0.008, 0.99, 0.06, L + 0.008, 1.29, "M_A4P_WoodDark")       # 中间立板
    mb.box(-0.25, L - 0.018, 1.29, 0.25, L + 0.018, 1.33, "M_A4P_Wood")           # 搭巾杆
    for s in (-1, 1):                                                             # 杆头上翘
        mb.box(s * 0.25 - 0.03, L - 0.02, 1.29, s * 0.25 + 0.03, L + 0.02, 1.37, "M_A4P_WoodDark")
    obj(mb, "Stand", uv=0.2)
    # 铜盆：外底 → 外壁 → 平沿 → 内壁 → 内底（空心）
    z0 = ZT - 0.02
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.12, 0.0), (0.165, 0.06), (0.205, 0.11), (0.232, 0.118), (0.232, 0.126),
                 (0.2, 0.122), (0.155, 0.065), (0.11, 0.014), (0.0, 0.014)], "M_A4P_Brass", seg=16)
    obj(mb, "Basin", (0, 0, z0), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, -0.004, 0.0, 0.172, "M_A4P_Water", seg=16)
    obj(mb, "Water", (0, 0, z0 + 0.085), uv=0.2)
    # 手巾：搭在杆上，前长后短，一道蓝边
    mb = K.MB()
    mb.box(-0.15, -0.027, 0.02, 0.15, 0.027, 0.028, "M_A4P_Towel")
    mb.box(-0.15, -0.029, -0.3, 0.15, -0.024, 0.026, "M_A4P_Towel")
    mb.box(-0.15, 0.024, -0.2, 0.15, 0.029, 0.026, "M_A4P_Towel")
    mb.box(-0.151, -0.0305, -0.27, 0.151, -0.0285, -0.25, "M_A4P_TowelStripe")
    obj(mb, "Towel", (0, L, 1.31), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.55, 0), 0.25)
    anchor("ANCHOR_Hands", (0, 0, z0 + 0.12), 0.06)
    fx("FX_Water", (0, 0, z0 + 0.085))


def build_thread_needle():
    """缝谱针线（B5 缝线：四眼打孔 → 穿线 → 打结）：小木针线盘 Tray 里摆 Needle 钉书长针、Thread 线板（缠白丝线，一段线头搭向针）、
    Awl 锥子（木柄钢锥，打孔用）、BoneFolder 骨刀（折页 / 压线）。手持件原点在握点 / 中心，全部平放、无旋转。"""
    mb = K.MB()
    W, D, H = 0.24, 0.14, 0.016
    mb.box(-W / 2, -D / 2, 0, W / 2, D / 2, 0.006, "M_A4P_Bamboo")
    for s in (-1, 1):
        mb.box(-W / 2, s * D / 2 - (0.008 if s > 0 else 0), 0.006, W / 2, s * D / 2 + (0 if s > 0 else 0.008), H, "M_A4P_Bamboo")
        mb.box(s * W / 2 - (0.008 if s > 0 else 0), -D / 2, 0.006, s * W / 2 + (0 if s > 0 else 0.008), D / 2, H, "M_A4P_Bamboo")
    obj(mb, "Tray", uv=0.2)
    zf = 0.006
    mb = K.MB()                                                                   # 长针：一头尖、一头针眼（扁）
    tb(mb, (-0.038, 0, 0), (0.038, 0, 0), 0.0016, "M_A4P_Steel", seg=5, r1=0.0004)
    mb.box(-0.041, -0.0016, -0.0007, -0.035, 0.0016, 0.0007, "M_A4P_Steel")
    obj(mb, "Needle", (0.03, -0.038, zf + 0.0016), uv=0.2)
    mb = K.MB()                                                                   # 线板 + 缠线 + 线头
    mb.box(-0.018, -0.03, 0, 0.018, 0.03, 0.002, "M_A4P_WoodDark")
    mb.box(-0.0185, -0.016, -0.0005, 0.0185, 0.016, 0.006, "M_A4P_Thread")
    pts = [(0.018, -0.012, 0.004), (0.035, -0.02, 0.0012), (0.055, -0.016, 0.0012), (0.064, -0.013, 0.0016)]
    for p, q in zip(pts, pts[1:]):
        tb(mb, p, q, 0.0008, "M_A4P_Thread", seg=4)
    obj(mb, "Thread", (-0.075, -0.025, zf), uv=0.2)
    mb = K.MB()                                                                   # 锥子：木柄 + 箍 + 钢锥（原点 = 柄中）
    tb(mb, (-0.04, 0, 0), (0.03, 0, 0), 0.0095, "M_A4P_WoodDark", seg=8, r1=0.008)
    tb(mb, (0.03, 0, 0), (0.037, 0, 0), 0.006, "M_A4P_Brass", seg=8)
    tb(mb, (0.037, 0, 0), (0.09, 0, 0), 0.0022, "M_A4P_Steel", seg=6, r1=0.0003)
    obj(mb, "Awl", (-0.04, 0.042, zf + 0.0095), uv=0.2)
    mb = K.MB()                                                                   # 骨刀：扁片，一头圆、一头斜
    plate(mb, [(-0.065, -0.008), (0.05, -0.011), (0.062, -0.006), (0.065, 0.0), (0.062, 0.006), (0.05, 0.011),
               (-0.065, 0.008)], 0, 0.0035, "M_A4P_Bone")
    obj(mb, "BoneFolder", (0.035, 0.005, zf), uv=0.2)


def build_paper_patch():
    """补纸套件（B3 补纸：选纸 → 刷浆 → 贴补；B4 前置）：PaperStack 一叠补纸（顶张错开）、Patch_01..04 四块撕好的补纸
    （不规则，0..1 UV 可贴帘纹 / 纸色）、Brush 浆刷（扁刷，原点在柄中）、PasteBowl 浆糊碗（青花小碗，内有浆面）。"""
    mb = K.MB()
    mb.box(-0.12, -0.085, 0, 0.12, 0.085, 0.012, "M_A4P_Paper")
    with mb.at(0.006, 0.004, 0.012, rz=4):
        mb.box(-0.12, -0.085, 0, 0.12, 0.085, 0.0012, "M_A4P_PaperOld")
    obj(mb, "PaperStack", (-0.09, 0.05, 0), uv=0.2)
    rng = random.Random(404)
    spots = [(-0.17, -0.1, 0.035), (-0.08, -0.11, 0.028), (0.01, -0.1, 0.045), (0.1, -0.12, 0.03)]
    for k, (x, y, r) in enumerate(spots):
        mb = K.MB()
        plate(mb, blob(rng, 0, 0, r, n=10, sq=0.8, jit=0.4), 0, 0.0008, "M_A4P_Paper")
        ob = obj(mb, f"Patch_0{k + 1}", (x, y, 0), uv=0.2)
        uv01(ob, 0, 1)
    mb = K.MB()                                                                   # 浆糊碗（空心）+ 浆面
    revolve(mb, [(0.0, 0.0), (0.025, 0.0), (0.028, 0.008), (0.05, 0.03), (0.058, 0.045), (0.052, 0.045),
                 (0.045, 0.03), (0.022, 0.012), (0.0, 0.012)], "M_A4P_CeramicBlue", seg=12)
    mb.cyl(0, 0, 0.024, 0.028, 0.043, "M_A4P_Paste", seg=12)
    obj(mb, "PasteBowl", (0.15, 0.06, 0), uv=0.2)
    mb = K.MB()                                                                   # 浆刷：木柄 + 铜箍 + 扁刷毛
    mb.box(-0.06, -0.006, 0, 0.03, 0.006, 0.008, "M_A4P_Wood")
    mb.box(0.03, -0.016, 0, 0.042, 0.016, 0.01, "M_A4P_Brass")
    mb.box(0.042, -0.017, 0.001, 0.072, 0.017, 0.009, "M_A4P_Bristle")
    mb.box(0.06, -0.017, 0.0015, 0.072, 0.017, 0.0085, "M_A4P_Paste")
    obj(mb, "Brush", (0.13, -0.06, 0), uv=0.2)
    anchor("ANCHOR_Patch", (0.0, 0.0, 0.0), 0.05)


def build_press_board():
    """压书板（B4 压平：压书板、铜压尺、等待一夜）：Board 木压板（倒角，原点板底中心，盖在谱上）、Weight_L / Weight_R 两块镇石
    （原点底面中心，放在板上）、Ruler 铜压尺（平放在板前，原点底面中心）。"""
    mb = K.MB()
    mb.frustum((-0.155, -0.115, 0.155, 0.115), (-0.148, -0.108, 0.148, 0.108), 0.0, 0.022, "M_A4P_Wood")
    for x in (-0.1, 0.0, 0.1):                                                    # 木纹 / 拼缝
        mb.box(x - 0.001, -0.108, 0.022, x + 0.001, 0.108, 0.0222, "M_A4P_WoodDark")
    obj(mb, "Board", (0, 0, 0), uv=0.2)
    for s, nm in ((-1, "Weight_L"), (1, "Weight_R")):
        mb = K.MB()
        mb.frustum((-0.045, -0.035, 0.045, 0.035), (-0.038, -0.028, 0.038, 0.028), 0.0, 0.045, "M_A4P_Stone")
        mb.frustum((-0.038, -0.028, 0.038, 0.028), (-0.025, -0.016, 0.025, 0.016), 0.045, 0.055, "M_A4P_Stone")
        obj(mb, nm, (s * 0.085, 0.0, 0.022), uv=0.2)
    mb = K.MB()
    mb.box(-0.15, -0.014, 0, 0.15, 0.014, 0.01, "M_A4P_Brass")
    mb.box(-0.02, -0.007, 0.01, 0.02, 0.007, 0.018, "M_A4P_BrassDark")          # 提钮
    obj(mb, "Ruler", (0, -0.16, 0), uv=0.2)
    anchor("ANCHOR_Book", (0, 0, 0), 0.05)


# 樟木谱匣尺寸（OilCloth 的 Cloth_Wrapped 照这个包）
CH_W, CH_D, CH_H, CH_T, CH_FL = 0.34, 0.26, 0.12, 0.02, 0.015
LID_T = 0.03


def build_oil_cloth():
    """油布（C2 包匣：油布包匣、折角、系绳）：Cloth 摊开的方油布（0.8 m，微起伏、一角翻起）；Cloth_Wrapped 包好匣子的状态
    （按 PROP_A4_CamphorChest 外形 + 布厚，顶上信封式四折角，原点 = 底面中心，与匣原点重合）；Tie 包好后的十字麻绳 + 顶结。
    团结里：摊开时显示 Cloth；包好后隐藏 Cloth、显示 Cloth_Wrapped + Tie。"""
    S = 0.4

    def h(x, y):
        z = 0.004 + 0.004 * math.sin(x * 9.0) * math.cos(y * 7.0)
        if x + y > 0.55:                                                          # 右后角翻起
            z += (x + y - 0.55) * 0.35
        return z
    mb = K.MB()
    sheet(mb, -S, -S, S, S, 6, 6, h, "M_A4P_OilCloth", t=0.003, side_mat="M_A4P_OilClothDark")
    obj(mb, "Cloth", uv=0.3)
    W, D, H = CH_W / 2 + 0.008, CH_D / 2 + 0.008, CH_H + LID_T + 0.008
    mb = K.MB()
    mb.box(-W, -D, 0.003, W, D, H, "M_A4P_OilCloth")
    for s in (-1, 1):                                                             # 两端折角（三角压边）
        mb.prism([(-D, 0.02), (D, 0.02), (0.0, H * 0.75)], "x", s * W - 0.003 if s > 0 else -W - 0.003,
                 s * W + 0.003 if s > 0 else -W + 0.003, "M_A4P_OilClothDark")
    plate(mb, [(-W, -D), (W, -D), (0.0, 0.03)], H, H + 0.004, "M_A4P_OilClothDark")   # 顶面信封式两折
    plate(mb, [(-W, D), (0.0, -0.02), (W, D)], H + 0.004, H + 0.008, "M_A4P_OilCloth")
    obj(mb, "Cloth_Wrapped", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                   # 十字绳 + 顶结 + 两个绳头
    r = 0.005
    for ax in ("x", "y"):
        a = W + 0.004 if ax == "x" else D + 0.004
        o = 0.0 if ax == "x" else 0.03
        pts = [(-a, H + 0.011), (a, H + 0.011), (a, 0.006), (-a, 0.006)]
        for (u0, z0), (u1, z1) in zip(pts, pts[1:] + pts[:1]):
            p0 = (u0, o, z0) if ax == "x" else (o, u0, z0)
            p1 = (u1, o, z1) if ax == "x" else (o, u1, z1)
            tb(mb, p0, p1, r, "M_A4P_Rope", seg=5)
    el(mb, (0.03, 0.0, H + 0.016), 0.016, 0.014, 0.01, "M_A4P_Rope", seg=6, rings=3)
    tb(mb, (0.03, 0.0, H + 0.016), (0.075, -0.05, H + 0.012), r, "M_A4P_Rope", seg=4)
    tb(mb, (0.03, 0.0, H + 0.016), (0.09, 0.03, H + 0.012), r, "M_A4P_Rope", seg=4)
    obj(mb, "Tie", (0, 0, 0), uv=0.2)
    anchor("ANCHOR_Case", (0, 0, 0.004), 0.06)


def build_camphor_chest():
    """樟木谱匣（C1 装匣：谱入樟木匣、垫纸、落盖）：外 0.34 × 0.26 × 0.12 m，内腔 0.30 × 0.22 × 0.105 m（放得下一册线装谱
    PROP_A4_Genealogy_1941 / PROP_Genealogy_Final，0.26 × 0.18）。Chest 匣身（铜包角、两侧提环、前面锁鼻），
    Lid 盖（原点 = 后沿铰链轴，绕 X 向后翻开，盖前沿带铜搭扣），Pad 匣底垫纸（原点 = 腔底）。ANCHOR_Book 放谱位。"""
    W, D, H, T, FL = CH_W / 2, CH_D / 2, CH_H, CH_T, CH_FL
    mb = K.MB()
    mb.box(-W, -D, 0, W, D, FL, "M_A4P_Camphor")
    mb.box(-W, -D, FL, W, -D + T, H, "M_A4P_Camphor")
    mb.box(-W, D - T, FL, W, D, H, "M_A4P_Camphor")
    mb.box(-W, -D + T, FL, -W + T, D - T, H, "M_A4P_Camphor")
    mb.box(W - T, -D + T, FL, W, D - T, H, "M_A4P_Camphor")
    mb.box(-W - 0.004, -D - 0.004, 0.0, W + 0.004, D + 0.004, 0.012, "M_A4P_CamphorDark")    # 底沿
    for sx in (-1, 1):                                                                      # 铜包角（八角）
        for sy in (-1, 1):
            xa, xb = (W - 0.02, W + 0.003) if sx > 0 else (-W - 0.003, -W + 0.02)
            ya, yb = (D - 0.02, D + 0.003) if sy > 0 else (-D - 0.003, -D + 0.02)
            for z0, z1 in ((0.0, 0.03), (H - 0.03, H)):
                mb.box(xa, ya, z0, xb, yb, z1, "M_A4P_Brass")
    mb.box(-0.018, -D - 0.006, H - 0.045, 0.018, -D, H - 0.012, "M_A4P_Brass")               # 锁鼻底板
    mb.box(-0.005, -D - 0.014, H - 0.035, 0.005, -D - 0.006, H - 0.02, "M_A4P_BrassDark")
    for s in (-1, 1):                                                                       # 两侧提环
        mb.box(s * W - (0 if s > 0 else 0.004), -0.03, H - 0.06, s * W + (0.004 if s > 0 else 0), 0.03, H - 0.03, "M_A4P_Brass")
        ring_x(mb, (s * (W + 0.008), 0.0, H - 0.07), 0.022, 0.0025, "M_A4P_Brass", seg=8, axis="x")
    for x in (-0.09, 0.09):                                                                 # 后铰链（匣身一半）
        mb.box(x - 0.022, D, H - 0.03, x + 0.022, D + 0.003, H, "M_A4P_Brass")
    obj(mb, "Chest", uv=0.2)
    mb = K.MB()                                                                             # 盖：原点 = 后沿铰链（y=+D, z=H）
    mb.box(-W - 0.003, -2 * D - 0.003, 0.0, W + 0.003, 0.003, LID_T, "M_A4P_Camphor")
    mb.box(-W + 0.03, -2 * D + 0.03, LID_T, W - 0.03, -0.03, LID_T + 0.004, "M_A4P_CamphorDark")   # 盖面起线
    mb.box(-W + T + 0.003, -2 * D + T + 0.003, -0.008, W - T - 0.003, -T - 0.003, 0.0, "M_A4P_Camphor")  # 子口
    mb.box(-0.014, -2 * D - 0.007, -0.03, 0.014, -2 * D - 0.003, LID_T - 0.005, "M_A4P_Brass")      # 搭扣
    for x in (-0.09, 0.09):
        mb.box(x - 0.022, 0.0, 0.0, x + 0.022, 0.006, LID_T, "M_A4P_Brass")
    obj(mb, "Lid", (0, D, H), uv=0.2)
    mb = K.MB()
    plate(mb, [(-W + T + 0.004, -D + T + 0.004), (W - T - 0.004, -D + T + 0.004), (W - T - 0.004, D - T - 0.004),
               (-W + T + 0.004, D - T - 0.004)], 0.0, 0.003, "M_A4P_PaperOld")
    obj(mb, "Pad", (0, 0, FL), uv=0.2)
    anchor("ANCHOR_Book", (0, 0, FL + 0.003), 0.06)
    anchor("ANCHOR_Use", (0, -0.6, 0), 0.2)


def build_lamp():
    """祠堂油灯（夜搜祠 / 书案；G1 熄灯）：锡灯台（圆座、细柱、承油盘）+ 灯盏（空心，盛油）+ 灯芯。
    Lamp 灯身（原点底面中心）；Flame 火苗（原点 = 灯芯顶，缩放 / 隐藏即熄灯）；FX_Lamp 光源 / 烟。高约 0.3 m。"""
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.075, 0.0), (0.075, 0.008), (0.06, 0.02), (0.022, 0.03), (0.014, 0.045),
                 (0.011, 0.2), (0.016, 0.21), (0.016, 0.215), (0.055, 0.218), (0.055, 0.225), (0.016, 0.226),
                 (0.012, 0.235), (0.02, 0.24), (0.03, 0.242), (0.05, 0.262), (0.046, 0.264), (0.026, 0.25),
                 (0.0, 0.25)], "M_A4P_Pewter", seg=12)
    mb.cyl(0, 0, 0.25, 0.256, 0.04, "M_A4P_Oil", seg=12)
    tb(mb, (0.02, 0.0, 0.253), (0.046, 0.0, 0.27), 0.0025, "M_A4P_Wick", seg=4)
    tb(mb, (0.0, 0.0, 0.12), (0.0, 0.0, 0.17), 0.0148, "M_A4P_BrassDark", seg=12)            # 柱上一道铜箍
    obj(mb, "Lamp", uv=0.2)
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.006, 0.006), (0.008, 0.014), (0.005, 0.024), (0.0, 0.036)], "M_A4P_Fire", seg=7)
    revolve(mb, [(0.0, -0.001), (0.004, 0.004), (0.004, 0.01), (0.0, 0.016)], "M_A4P_Ember", seg=6)
    obj(mb, "Flame", (0.047, 0.0, 0.27), uv=0.2)
    fx("FX_Lamp", (0.047, 0.0, 0.29))


def build_search_seal():
    """日军封条（搜祠后封门）：Strip 一条 0.62 × 0.085 m 的白纸封条，贴在门缝上（原点 = 贴门面 y=0 的底边中点，几何在 -Y 一侧），
    整条 0..1 UV（u 沿长、v 沿宽）贴日期 / 字样；两端有浆痕。Stamp 红色方印（0..1 UV，可单独显隐）。"""
    L, Hs = 0.31, 0.085
    mb = K.MB()
    mb.box(-L, -0.0012, 0.0, L, 0.0, Hs, "M_A4P_SealStrip")
    ob = obj(mb, "Strip", uv=0.2)
    uv01(ob, 0, 2)
    mb = K.MB()
    for s in (-1, 1):                                                             # 浆痕（比封条略宽的晕）
        mb.box(s * L - 0.025 * s, -0.0008, -0.006, s * L + 0.012 * s, -0.0002, Hs + 0.006, "M_A4P_PasteMark")
    obj(mb, "NOCOL_PasteMarks", uv=0.2)
    mb = K.MB()
    mb.box(-0.024, -0.0016, -0.024, 0.024, -0.0012, 0.024, "M_A4P_SealRed")
    ob = obj(mb, "Stamp", (0.17, 0.0, Hs / 2), uv=0.2)
    uv01(ob, 0, 2)
    anchor("ANCHOR_Use", (0, -0.7, 0), 0.2)


# ================================================================= P1 · §3.1
def build_photo_envelope():
    """照片纸袋（H4 找照片 / H5 读信）：牛皮纸信封（背面朝上，Flap 封舌原点在上沿折线，可翻开），Envelope 整体 0..1 UV（写字面），
    旁边一张 Photo（照片卡，NOCOL_Photo_Front 朝上的正面 0..1 UV、NOCOL_Photo_Back 朝下的背面 0..1 UV，背面写父亲的字）。
    ANCHOR_PhotoSlot = 照片在信封里的位置（也可放第一幕的 PROP_FatherPhoto）。"""
    EW, ED = 0.06, 0.085
    mb = K.MB()
    mb.box(-EW, -ED, 0, EW, ED, 0.0035, "M_A4P_Kraft")
    ob = obj(mb, "Envelope", (-0.07, 0, 0), uv=0.2)
    uv01(ob, 0, 1, flip_axis=(2, -1))
    mb = K.MB()                                                                   # 封舌：合上状态，三角压在背面上沿
    plate(mb, [(-EW, 0.0), (0.0, -0.05), (EW, 0.0)], -0.0002, 0.0006, "M_A4P_KraftDark")
    obj(mb, "Flap", (-0.07, ED, 0.0035), uv=0.2)
    anchor("ANCHOR_PhotoSlot", (-0.07, 0, 0.0018), 0.04)
    PW, PD = 0.043, 0.06
    mb = K.MB()
    mb.box(-PW, -PD, 0, PW, PD, 0.0012, "M_A4P_PhotoEdge")
    ph = obj(mb, "Photo", (0.07, -0.01, 0), uv=0.2)
    mf = K.get_mat("M_A4P_PhotoFront")
    mk = K.get_mat("M_A4P_PhotoBack")
    T2.quad_xy("NOCOL_Photo_Front", -PW + 0.004, PW - 0.004, -PD + 0.004, PD - 0.004, 0.00125, mf, parent=ph)
    quad_down("NOCOL_Photo_Back", -PW + 0.002, PW - 0.002, -PD + 0.002, PD - 0.002, -0.00005, mk, parent=ph)


def build_page_marker():
    """验页标记（B1 验页：标记已验 / 缺页）：RedString 一根红绳书签（原点在绳头，带小穗），Slip_01..05 五张浮签纸条
    （0.02 × 0.1 m，0..1 UV 可写页码，夹在页间露头用），全部平放。"""
    mb = K.MB()
    pts = [(0.0, 0.0, 0.002), (0.05, 0.02, 0.002), (0.1, 0.0, 0.002), (0.15, -0.025, 0.002), (0.2, -0.01, 0.002),
           (0.25, 0.015, 0.002), (0.29, 0.01, 0.002)]
    for p, q in zip(pts, pts[1:]):
        tb(mb, p, q, 0.002, "M_A4P_RedString", seg=4)
    tb(mb, (0.29, 0.01, 0.004), (0.33, 0.012, 0.004), 0.0045, "M_A4P_RedString", seg=6, r1=0.007)   # 穗
    el(mb, (0.29, 0.01, 0.004), 0.005, 0.005, 0.004, "M_A4P_RedString", seg=6, rings=2)
    obj(mb, "RedString", (-0.2, 0.08, 0), uv=0.2)
    for k in range(5):
        mb = K.MB()
        with mb.at(0, 0, 0, rz=(k - 2) * 7):
            mb.box(-0.01, -0.05, 0, 0.01, 0.05, 0.0006, "M_A4P_Paper" if k % 2 == 0 else "M_A4P_PaperOld")
        ob = obj(mb, f"Slip_0{k + 1}", (-0.12 + k * 0.05, -0.03, 0), uv=0.2)
        uv01(ob, 0, 1)


def build_hide_marker():
    """藏点暗记（C3 / G5：给藏点做记号、回看）：贴墙件，原点 = 贴墙面 y=0 的底边中点，几何在 -Y 一侧。
    NOCOL_ChalkMark 粉笔暗记贴花面片（0.16 m 见方，0..1 UV，换贴图画记号）；RedKnot 墙上一颗铁钉上系的红线结（原点在钉头，两根线头垂下）；
    Chalk 掉在墙脚的一截粉笔。"""
    mb = K.MB()                                                                   # 粉笔圈 + 十字（凸 0.6 mm 的笔画，整体 0..1 UV）
    n, R, cz = 12, 0.06, 0.48
    ring = [(R * math.cos(2 * math.pi * i / n), cz + R * math.sin(2 * math.pi * i / n)) for i in range(n)]
    for i in range(n - 1):                                                        # 留一个缺口，像手画的
        (x0, z0), (x1, z1) = ring[i], ring[i + 1]
        tb(mb, (x0, -0.0006, z0), (x1, -0.0006, z1), 0.0035, "M_A4P_ChalkDecal", seg=4)
    tb(mb, (-0.075, -0.0006, cz + 0.004), (0.078, -0.0006, cz - 0.006), 0.0035, "M_A4P_ChalkDecal", seg=4)
    tb(mb, (0.004, -0.0006, cz - 0.08), (-0.004, -0.0006, cz + 0.075), 0.0035, "M_A4P_ChalkDecal", seg=4)
    ob = obj(mb, "NOCOL_ChalkMark", uv=0.2)
    uv01(ob, 0, 2)
    mb = K.MB()
    tb(mb, (0, 0.02, 0), (0, -0.012, 0), 0.0025, "M_A4P_Iron", seg=6)                     # 钉
    tb(mb, (0, -0.011, 0), (0, -0.014, 0), 0.005, "M_A4P_Iron", seg=6)                     # 钉帽
    el(mb, (0, -0.006, 0), 0.007, 0.005, 0.006, "M_A4P_RedString", seg=6, rings=3)
    tb(mb, (0.002, -0.007, -0.004), (0.01, -0.008, -0.05), 0.0012, "M_A4P_RedString", seg=4)
    tb(mb, (-0.002, -0.007, -0.004), (-0.006, -0.008, -0.065), 0.0012, "M_A4P_RedString", seg=4)
    obj(mb, "RedKnot", (0.12, 0.0, 0.34), uv=0.2)
    mb = K.MB()
    tb(mb, (-0.025, 0, 0.005), (0.025, 0, 0.005), 0.005, "M_A4P_Chalk", seg=6)
    obj(mb, "Chalk", (0.05, -0.08, 0.0), uv=0.2)
    anchor("ANCHOR_Mark", (0, -0.003, 0.5), 0.05)


def build_ash_cloth():
    """扫灰布 / 掸子（D4 抹灰撒灰、F4 扫灰、G5 抹掉脚印 / 灰、H4 擦照片）：DustCloth 一团揉皱的旧布（原点底面中心），
    Duster 鸡毛掸子（竹柄 + 鸡毛，平放，原点在柄尾握点），FX_Dust 掸灰挂点。"""
    rng = random.Random(77)
    mb = K.MB()                                                                   # 对折两层的旧布，上层起皱、一角掀开
    mb.box(-0.11, -0.08, 0.0, 0.11, 0.08, 0.012, "M_A4P_Cloth")
    sheet(mb, -0.105, -0.075, 0.1, 0.078, 5, 4,
          lambda x, y: 0.02 + 0.008 * math.sin(x * 38 + 1.0) * math.cos(y * 25) + max(0.0, x - 0.04) * 0.25,
          "M_A4P_ClothLight", t=0.006, side_mat="M_A4P_Cloth")
    plate(mb, [(0.1, -0.08), (0.19, -0.11), (0.2, -0.06), (0.11, -0.02)], 0.0, 0.004, "M_A4P_Cloth")   # 拖在地上的布角
    obj(mb, "DustCloth", (-0.2, 0.05, 0), uv=0.2)
    mb = K.MB()
    tb(mb, (0.0, 0.0, 0.008), (0.4, 0.0, 0.04), 0.008, "M_A4P_Bamboo", seg=6, r1=0.007)
    for x in (0.1, 0.2, 0.3):
        tb(mb, (x - 0.004, 0, 0.008 + x * 0.08), (x + 0.004, 0, 0.008 + x * 0.08), 0.0095, "M_A4P_WoodDark", seg=6)
    el(mb, (0.53, 0.0, 0.062), 0.16, 0.06, 0.058, "M_A4P_Feather", seg=8, rings=4, zmin=-0.93)
    el(mb, (0.47, 0.0, 0.058), 0.1, 0.066, 0.054, "M_A4P_FeatherLight", seg=8, rings=3, zmin=-0.93)
    obj(mb, "Duster", (-0.05, -0.12, 0), uv=0.2)
    fx("FX_Dust", (0.5, -0.12, 0.08))


# ENV_Hide_Wall 的 Brick_Loose 里单块砖：0.312 × 0.12 × 0.072（宽 × 进深 × 高），见 rupu_act45.build_hide_wall
BRICK = (0.312, 0.12, 0.072)
# 「正」字五笔（粉笔写在砖正面 -Y）：(x0, x1, z0, z1)，第 k 块砖写前 k 笔
ZHENG = [(-0.035, 0.035, 0.054, 0.059), (-0.0025, 0.0025, 0.016, 0.057), (0.0, 0.026, 0.034, 0.039),
         (-0.028, -0.023, 0.016, 0.038), (-0.042, 0.042, 0.011, 0.016)]


def build_brick_pile():
    """抽出的五块松砖（D2 按顺序抽 5 块砖、D4 反序回砖）：Brick_01..05 每块与 ENV_Hide_Wall 松砖同尺寸（0.312 × 0.12 × 0.072），
    原点 = 砖底面中心，正面（-Y，即在墙里朝外那面）用粉笔写「正」字的前 k 笔作编号（一、二…正），带一点灰浆残迹。
    摆法：下三上二，按抽出的顺序从左到右。"""
    W, D, H = BRICK
    rng = random.Random(5)
    spots = [(-0.33, 0.0, 0.0), (0.0, 0.0, 0.0), (0.33, 0.0, 0.0), (-0.165, 0.0, H), (0.165, 0.0, H)]
    for k, (x, y, z) in enumerate(spots):
        mb = K.MB()
        mb.box(-W / 2 + 0.002, -D / 2, 0, W / 2 - 0.002, D / 2, H, "M_A4P_Brick" if k % 2 == 0 else "M_A4P_BrickDark")
        for _ in range(3):                                                        # 灰浆残迹（顶面 / 端面）
            cx, cy = rng.uniform(-0.12, 0.12), rng.uniform(-0.04, 0.04)
            mb.box(cx - 0.025, cy - 0.015, H, cx + 0.025, cy + 0.015, H + 0.002, "M_A4P_Mortar")
        for x0, x1, z0, z1 in ZHENG[:k + 1]:
            mb.box(x0, -D / 2 - 0.001, z0, x1, -D / 2, z1, "M_A4P_Chalk")
        obj(mb, f"Brick_0{k + 1}", (x, y, z), uv=0.2)


def build_water_bucket():
    """井台吊桶（E2 系桶 / E3 放谱 / E4 把桶挂暗钩）：木吊桶（口径 0.31 m、高 0.3 m、两道铁箍、两侧耳板），
    Bucket 桶身（原点底面中心）；Handle 铁提梁（原点 = 耳板上的轴心，绕 X 摆）；RopeRing 提梁顶的铁绳环（原点环心）；
    Rope 绳头（原点在绳环处，向上 0.3 m，可拉长 Z 接井绳）；桶背一只铁钩，ANCHOR_CaseHook = 包了油布的谱匣挂绳处。
    ENV_Hide_Well 已有吊桶（Bucket），这一件是可单独拿 / 换上的道具版。"""
    mb = K.MB()
    revolve(mb, [(0.0, 0.0), (0.13, 0.0), (0.155, 0.3), (0.142, 0.3), (0.118, 0.025), (0.0, 0.025)],
            "M_A4P_WoodWet", seg=12)
    for z in (0.05, 0.24):                                                        # 铁箍（空心环）
        r = 0.13 + 0.025 * z / 0.3
        revolve(mb, [(r - 0.004, z), (r + 0.005, z), (r + 0.005, z + 0.025), (r - 0.004, z + 0.025), (r - 0.004, z)],
                "M_A4P_Iron", seg=12)
    for s in (-1, 1):                                                             # 耳板
        mb.box(s * 0.152 - 0.012, -0.03, 0.22, s * 0.152 + 0.012, 0.03, 0.39, "M_A4P_WoodWet")
        tb(mb, (s * 0.135, 0, 0.36), (s * 0.18, 0, 0.36), 0.007, "M_A4P_Iron", seg=6)
    mb.box(-0.025, 0.145, 0.2, 0.025, 0.162, 0.25, "M_A4P_Iron")                 # 桶背钩座 + 钩
    tb(mb, (0.0, 0.16, 0.225), (0.0, 0.2, 0.2), 0.005, "M_A4P_Iron", seg=5)
    tb(mb, (0.0, 0.2, 0.2), (0.0, 0.205, 0.165), 0.005, "M_A4P_Iron", seg=5)
    tb(mb, (0.0, 0.205, 0.165), (0.0, 0.185, 0.15), 0.005, "M_A4P_Iron", seg=5)
    tb(mb, (0.0, 0.185, 0.15), (0.0, 0.175, 0.17), 0.005, "M_A4P_Iron", seg=5)
    obj(mb, "Bucket", uv=0.2)
    mb = K.MB()                                                                   # 提梁：半圆拱，原点在轴心
    n = 8
    pts = [(-0.172 * math.cos(math.pi * i / n), 0.0, 0.17 * math.sin(math.pi * i / n)) for i in range(n + 1)]
    for p, q in zip(pts, pts[1:]):
        tb(mb, p, q, 0.006, "M_A4P_Iron", seg=5)
    obj(mb, "Handle", (0, 0, 0.36), uv=0.2)
    mb = K.MB()
    ring_x(mb, (0, 0, 0), 0.028, 0.005, "M_A4P_Iron", seg=8, axis="y")
    obj(mb, "RopeRing", (0, 0, 0.36 + 0.17 + 0.026), uv=0.2)
    mb = K.MB()
    el(mb, (0, 0, 0.03), 0.014, 0.012, 0.014, "M_A4P_Rope", seg=6, rings=3)
    tb(mb, (0, 0, 0.04), (0, 0, 0.3), 0.008, "M_A4P_Rope", seg=6)
    obj(mb, "Rope", (0, 0, 0.36 + 0.17 + 0.026), uv=0.2)
    anchor("ANCHOR_CaseHook", (0.0, 0.19, 0.155), 0.05)
    anchor("ANCHOR_Grab", (0, 0, 0.53), 0.05)


def build_snow_patch():
    """破祠雪片 / 灰片（H 段废墟，补 ENV_Shrine_Ruin_1941 外的零散处）：NOCOL_Snow_01 / NOCOL_Snow_02 两片薄雪（中间微隆起），
    NOCOL_Ash_01 一片冷灰（带几块焦炭）。都不加碰撞，各自原点在底面中心，可单独摆。"""
    rng = random.Random(1941)
    for nm, x, r, mats in (("NOCOL_Snow_01", -0.75, 0.45, ("M_A4P_Snow", "M_A4P_SnowDirty")),
                           ("NOCOL_Snow_02", 0.15, 0.32, ("M_A4P_Snow", "M_A4P_SnowDirty")),
                           ("NOCOL_Ash_01", 0.85, 0.35, ("M_A4P_Ash", "M_A4P_AshLight"))):
        mb = K.MB()
        plate(mb, blob(rng, 0, 0, r, n=9, sq=0.75), 0.0, 0.006, mats[1])
        base = blob(rng, 0.02, 0.0, r * 0.7, n=8, sq=0.7)
        top = [(x0 * 0.4, y0 * 0.4) for x0, y0 in base]
        b = mb.addv([(p[0], p[1], 0.004) for p in base] + [(p[0], p[1], 0.03 if "Snow" in nm else 0.02) for p in top])
        nb = len(base)
        mb.face([b + i for i in reversed(range(nb))], mats[0])
        mb.face([b + nb + i for i in range(nb)], mats[0])
        for i in range(nb):
            j = (i + 1) % nb
            mb.face([b + i, b + j, b + nb + j, b + nb + i], mats[0])
        if "Ash" in nm:
            for _ in range(4):
                cx, cy = rng.uniform(-0.15, 0.15), rng.uniform(-0.12, 0.12)
                bx(mb, (cx, cy, 0.022), (rng.uniform(0.03, 0.07), 0.02, 0.016), "M_A4P_Oil", rot=(0, 0, rng.uniform(0, 180)))
        obj(mb, nm, (x, 0, 0), uv=0.5)


def build_genealogy_1941():
    """1941 旧谱（藏谱的那一册；第二节 §2.2「1941 旧谱版本」）：与 PROP_Genealogy_Final 同开本 0.26 × 0.18（更厚 0.044），
    装得进 PROP_A4_CamphorChest。Cover 褪色靛蓝书衣（前封一角磨缺、有水渍、书脊两角褐色包角）；PageBlock 发黄的书叶；
    Title_Slip 左上题签（0..1 UV，u 沿宽、v 沿高，换贴图写「英桥王氏族谱」；下角撕缺）；Thread 四眼线装（书脊在 +X，旧线发黄）；
    Page_Loose_01..03 三张夹着的散页（从书口 / 天头 / 地脚露出，原点在页中心，可抽出）。原点 = 书底中心。"""
    W, D = 0.13, 0.09
    HB = 0.044
    mb = K.MB()
    mb.box(-W, -D, 0, W, D, 0.003, "M_A4P_Indigo")                                       # 后封
    plate(mb, [(-W + 0.03, -D), (W, -D), (W, D), (-W, D), (-W, -D + 0.025)], HB - 0.003, HB, "M_A4P_Indigo")  # 前封（左下角磨缺）
    rng = random.Random(41)
    for _ in range(3):                                                                    # 水渍 / 褪色
        cx, cy = rng.uniform(-0.08, 0.06), rng.uniform(-0.05, 0.05)
        plate(mb, blob(rng, cx, cy, rng.uniform(0.02, 0.035), n=10, jit=0.4), HB, HB + 0.0004, "M_A4P_IndigoFade")
    for sy in (-1, 1):                                                                    # 书脊包角
        y0, y1 = (D - 0.02, D + 0.001) if sy > 0 else (-D - 0.001, -D + 0.02)
        mb.box(W - 0.02, y0, -0.0005, W + 0.001, y1, HB + 0.0005, "M_A4P_Corner")
    obj(mb, "Cover", uv=0.2)
    mb = K.MB()
    mb.box(-W + 0.003, -D + 0.003, 0.003, W - 0.001, D - 0.003, HB - 0.003, "M_A4P_PaperOld")
    mb.box(-W + 0.001, -D + 0.01, 0.012, -W + 0.004, D - 0.02, 0.02, "M_A4P_PaperEdge")  # 书口参差
    mb.box(-W + 0.001, -D + 0.03, 0.028, -W + 0.004, D - 0.01, 0.034, "M_A4P_PaperEdge")
    obj(mb, "PageBlock", uv=0.2)
    mb = K.MB()                                                                           # 题签（左上，竖长，下角撕缺）
    plate(mb, [(-0.112, -0.035), (-0.086, -0.042), (-0.086, 0.078), (-0.112, 0.078)], 0.0, 0.0006, "M_A4P_Slip")
    ob = obj(mb, "Title_Slip", (0, 0, HB), uv=0.2)
    uv01(ob, 0, 1)
    mb = K.MB()                                                                           # 四眼线装：书脊在 +X
    xs, r = 0.113, 0.0014
    ys = (-0.066, -0.022, 0.022, 0.066)
    tb(mb, (xs, ys[0], HB + 0.0005), (xs, ys[-1], HB + 0.0005), r, "M_A4P_ThreadOld", seg=4)
    tb(mb, (xs, ys[0], -0.0005), (xs, ys[-1], -0.0005), r, "M_A4P_ThreadOld", seg=4)
    for y in ys:
        tb(mb, (xs, y, HB + 0.0005), (W + 0.0008, y, HB + 0.0005), r, "M_A4P_ThreadOld", seg=4)
        tb(mb, (W + 0.0008, y, HB + 0.0005), (W + 0.0008, y, -0.0005), r, "M_A4P_ThreadOld", seg=4)
        tb(mb, (W + 0.0008, y, -0.0005), (xs, y, -0.0005), r, "M_A4P_ThreadOld", seg=4)
    for y in (ys[0], ys[-1]):                                                             # 天头 / 地脚绕线
        e = D + 0.0008 if y > 0 else -D - 0.0008
        tb(mb, (xs, y, HB + 0.0005), (xs, e, HB + 0.0005), r, "M_A4P_ThreadOld", seg=4)
        tb(mb, (xs, e, HB + 0.0005), (xs, e, -0.0005), r, "M_A4P_ThreadOld", seg=4)
    obj(mb, "Thread", uv=0.2)
    for k, (x, y, z, rz, sx, sy) in enumerate(((-0.015, 0.0, 0.022, 6, 0.12, 0.08),       # 书口露出
                                              (0.0, 0.012, 0.031, -4, 0.11, 0.08),        # 天头露出
                                              (-0.01, -0.01, 0.015, 3, 0.11, 0.082))):    # 地脚露出
        mb = K.MB()
        with mb.at(0, 0, 0, rz=rz):
            mb.box(-sx, -sy, 0, sx, sy, 0.0004, "M_A4P_Paper")
            mb.box(-sx - 0.001, -sy, 0.0, -sx + 0.006, sy, 0.0005, "M_A4P_PaperScorch")    # 焦边 / 旧边
        obj(mb, f"Page_Loose_0{k + 1}", (x, y, z), uv=0.2)
    anchor("ANCHOR_Hold", (0, 0, HB / 2), 0.05)


# ================================================================= 汇总
def recipes():
    R = {
        "PROP_A4_WashBasin": build_wash_basin, "PROP_A4_ThreadNeedle": build_thread_needle,
        "PROP_A4_PaperPatch": build_paper_patch, "PROP_A4_PressBoard": build_press_board,
        "PROP_A4_OilCloth": build_oil_cloth, "PROP_A4_CamphorChest": build_camphor_chest,
        "PROP_A4_Lamp": build_lamp, "PROP_A4_SearchSeal": build_search_seal,
        "PROP_A4_PhotoEnvelope": build_photo_envelope, "PROP_A4_PageMarker": build_page_marker,
        "PROP_A4_HideMarker": build_hide_marker, "PROP_A4_AshCloth": build_ash_cloth,
        "PROP_A4_BrickPile": build_brick_pile, "PROP_A4_WaterBucket": build_water_bucket,
        "PROP_A4_SnowPatch": build_snow_patch, "PROP_A4_Genealogy_1941": build_genealogy_1941,
    }
    return {k: ("Props", v) for k, v in R.items()}
