"""
《入谱》第五幕 · 1945 巡游版（v2）· 建模补缺：1945 光复层场景组 + 巡游路线件 + 1945 服装人物
（Blender bpy，程序化；由 build_yongchang.py 在 rupu_a5_text 之后导入，recipes() 返回 {资产名: (分类, 生成函数)}）

依据：Docs/入谱_第五幕_1945巡游版_建模清单_v2.md
  §2.1 街景 P0  ENV_A5_* × 10（光复层：告示墙、返乡人群、寻人墙、修补中的铺面、盐铺、米铺、纸扎铺、空岗亭、祠堂修补、环海楼旗座）
  §2.2 路线 P0  PROP_A5_RouteMarker / RouteBanner / RoadAltar / ParadeBarrier / WaypointFlag / MapBoard
  §3.1 人物      NPC_TownWoman_1945 / NPC_TownOldMan_1945 / NPC_ClanBoy_1945（改 1945 服装）、NPC_ClanElder_Summer（夏装）

清单里其余条目在 v1 已经有了（PROP_A5_RiverLantern / SewingBasket / ChildLantern / ReturnBundle / NewTileStack / MourningChair、
§2.3 的 12 件 P1 道具、§3.2 的 8 个小人物），这里不重做。逐项对照见 Docs/act5_v2_assets.md。

复用原则（本文件不重画已有的模型）：
  - use(资产名) 调用已有资产的配方（含 rupu_a5_text 的文字贴图包装），把这次新建的物体整体挪位、转向后并入本组，
    普通网格加标签前缀；并入的 ANCHOR_* / FX_* 改名成「原名_资产末段」，本组自己的挂点名字不变（团结侧按前缀识别）；
    NOCOL_* 只是不加碰撞的网格，照样加前缀；COL_* 原样。
  - 被并入的资产用到的贴图另存一份到本资产文件夹（FBX 用相对路径，不能指向别的资产文件夹）。
  - 道具 → 场景组时只做「摆放 + 缺的小件」：新做的东西在每个 build_* 的 docstring 里逐条列出。

约定（同 rupu_a5_props / rupu_a5_env）：
  - 1 unit = 1 m；正面朝 Blender -Y（团结 +Z）；原点在地面中心。贴墙件原点在墙面 y=0 的底边中点，几何在 y<0 一侧。
  - ANCHOR_* 站位 / 手位，FX_* 特效挂点，NOCOL_* 不加碰撞，COL_* 只做碰撞。要贴字的面是 0..1 平面 UV。
  - 材质前缀 M_A5V_*（颜色写在 Base Color，低饱和）。文字贴图 T_A5_*_D.png 存在各自的资产文件夹里。
"""
import math
import os
import random
import shutil

import bpy
from mathutils import Matrix

import rupu_kit as K
import rupu_char as C
import rupu_enemy as E
import rupu_a4_props as P4
import rupu_a5_props as P5
import rupu_a5_text as T5
import rupu_a5_cast as C5

K.PALETTE.update({
    # 1945 夏装 / 光复层补的几个颜色
    "M_A5V_TW_Top": "#7c8a9a", "M_A5V_TW_Skirt": "#3c4048", "M_A5V_TW_Scarf": "#566170",            # 街坊妇女 1945：靛蓝夏布衫
    "M_A5V_OM_Top": "#b1aa96", "M_A5V_OM_Pants": "#45463e",                                        # 街坊老汉 1945：浅灰短褂
    "M_A5V_CB_Top": "#a9b2ae", "M_A5V_CB_Pants": "#46526a",                                       # 族中孩童 1945：月白短褂、靛蓝短裤
    "M_A5V_EL_Robe": "#b7ae98",                                                                   # 族老夏装：浅香黄熟罗衫
    "M_A5V_Burlap": "#9c8d6c", "M_A5V_Rice": "#e8e2d0", "M_A5V_WoodBeamOld": "#4a3c30", "M_A5V_BeamCrack": "#241d18",
    "M_A5V_Ingot": "#c8a040",
})

obj, tb, el, bx = P5.obj, P5.tb, P5.el, P5.bx
anchor, fx = P4.anchor, P4.fx
revolve, plate, uv01, ring_x, lantern = P4.revolve, P4.plate, P4.uv01, P4.ring_x, P5.lantern


# ====================================================================== 复用已有资产的小工具
def _orig(name):
    """取当前已注册的配方（排在后面的模块会覆盖前面的，所以拿到的是含文字贴图包装的那一个）。"""
    import sys
    for modname in ("__main__", "build_yongchang"):
        R = getattr(sys.modules.get(modname), "RECIPES", None)
        if isinstance(R, dict) and name in R:
            return R[name]
    raise KeyError(name)


def _uniq(name, scene):
    """场景里已有同名物体时加序号（并入多份同一资产时用）。"""
    n, k = name, 2
    while n in scene.objects:
        n = f"{name}_{k}"
        k += 1
    return n


def use(asset, x=0.0, y=0.0, z=0.0, rz=0.0, tag=None):
    """把已有资产 asset 的配方在本场景里再生成一份，整体挪到 (x, y, z)、绕 Z 转 rz 度后并入当前组。
    tag = 普通网格的名字前缀（None = 用资产名末段；"" = 全部保持原名，别名资产用）。返回这次新建的物体。
    并入的挂点 / 特效点改名成「原名_资产末段」（ANCHOR_Use → ANCHOR_Use_SaltBasket），避免和本组自己的挂点重名；
    NOCOL_* 网格改成 NOCOL_<前缀>原名；COL_* 原样。"""
    _, fn = _orig(asset)
    scene = bpy.context.scene
    before = set(scene.objects)
    fn()
    made = [o for o in scene.objects if o not in before]
    if tag is None:
        tag = asset.rsplit("_", 1)[-1] + "_"
    m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, "Z")
    for o in made:                                   # 只动根物体，子物体跟着走
        if o.parent is None or o.parent not in made:
            o.matrix_basis = m @ o.matrix_basis
    if tag:
        sfx = asset.rsplit("_", 1)[-1]
        for o in made:
            n = o.name
            if n.startswith("NOCOL_"):
                o.name = _uniq("NOCOL_" + tag + n[6:], scene)
            elif n.startswith(("ANCHOR_", "FX_")):
                o.name = _uniq(f"{n}_{sfx}", scene)
            elif not n.startswith("COL_"):
                o.name = _uniq(tag + n, scene)
    return made


def relocate_textures(made, cat, asset):
    """被并入的资产带来的贴图另存一份到本资产文件夹，并把材质指过去。"""
    out_dir = T5.asset_dir(cat, asset)
    os.makedirs(out_dir, exist_ok=True)
    seen = set()
    for ob in made:
        if ob.type != "MESH":
            continue
        for slot in ob.material_slots:
            m = slot.material
            if m is None or not m.use_nodes:
                continue
            for n in m.node_tree.nodes:
                if n.type != "TEX_IMAGE" or n.image is None:
                    continue
                img = n.image
                if img.name in seen:
                    continue
                seen.add(img.name)
                src = os.path.abspath(bpy.path.abspath(img.filepath))
                dst = os.path.join(out_dir, os.path.basename(src))
                if src and os.path.exists(src) and os.path.abspath(dst) != src:
                    shutil.copyfile(src, dst)
                    img.filepath = dst


def tex(key, cat, asset, rough=0.9):
    """生成一张文字贴图存到本资产文件夹（T_A5_<key>_D.png），返回贴图材质。key 在本文件的 TEXT 里，或是 rupu_a5_text 已有的键。"""
    mk = TEXT.get(key) or T5.MAKERS[key]
    img = T5.save_tex(mk(), os.path.join(T5.asset_dir(cat, asset), f"T_A5_{key}_D.png"))
    return T5.tex_mat(f"M_A5T_{key}", img, rough)


def set_all(ob, mat):
    """物体所有材质槽换成 mat（文字面片只有一个槽）。"""
    me = ob.data
    for i in range(len(me.materials)):
        me.materials[i] = mat
    if not me.materials:
        me.materials.append(mat)


def paper(name, w, h, loc, mat, curl=0.0, tilt=0.0):
    """一张纸（告示 / 启事）：竖着的薄片，正面朝 -Y，两面都有面，0..1 UV。tilt = 贴歪的角度（度，绕 Y）。"""
    mb = K.MB()
    b = mb.addv([(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, -curl, h / 2), (-w / 2, 0, h / 2)])
    mb.face([b, b + 1, b + 2, b + 3], mat)
    mb.face([b + 3, b + 2, b + 1, b], mat)
    ob = obj(mb, name, loc, uv=0.2)
    ob.rotation_euler = (0, math.radians(tilt), 0)
    uv01(ob, 0, 2, flip_axis=(1, 1))
    return ob


def cloth_xz(mb, x0, x1, z0, z1, nx, nz, sag=0.0, amp=0.0, mat="M_A5P_ClothRed", t=0.006, phase=0.0):
    """竖挂的布（横幅 / 旗面）：XZ 平面里的一块薄板，上沿中间下垂 sag，布面沿 Y 起小波浪（越靠下摆越大）。正面朝 -Y。"""
    cx, W = (x0 + x1) / 2, x1 - x0
    del cx
    front, back = {}, {}
    for i in range(nx + 1):
        u = i / nx
        x = x0 + W * u
        zt = z1 - sag * (1 - (2 * u - 1) ** 2)
        for j in range(nz + 1):
            v = j / nz
            z = z0 + (zt - z0) * v
            y = amp * math.sin(x * 9 + phase) * (1 - v) + amp * 0.6 * math.sin(x * 23 + 1 + phase) * v
            front[i, j] = mb.addv([(x, y - t / 2, z)])
            back[i, j] = mb.addv([(x, y + t / 2, z)])
    for i in range(nx):
        for j in range(nz):
            mb.face([front[i, j], front[i + 1, j], front[i + 1, j + 1], front[i, j + 1]], mat)        # 正面
            mb.face([back[i, j + 1], back[i + 1, j + 1], back[i + 1, j], back[i, j]], mat)             # 背面
    for i in range(nx):                                                                                 # 上、下沿
        mb.face([front[i, nz], back[i, nz], back[i + 1, nz], front[i + 1, nz]], mat)
        mb.face([front[i + 1, 0], back[i + 1, 0], back[i, 0], front[i, 0]], mat)
    for j in range(nz):                                                                                 # 左、右边
        mb.face([front[0, j], back[0, j], back[0, j + 1], front[0, j + 1]], mat)
        mb.face([front[nx, j + 1], back[nx, j + 1], back[nx, j], front[nx, j]], mat)


def sandbag(mb, x, y, z=0.0, rz=0.0, rx=0.0):
    """一只沙袋（0.5 × 0.3 × 0.15），底部在 z。"""
    with mb.at(x, y, z, rz=rz, rx=rx):
        el(mb, (0, 0, 0.075), 0.25, 0.15, 0.08, "M_Sandbag", seg=8, rings=3, zmin=-0.9)
        mb.box(0.2, -0.04, 0.03, 0.27, 0.04, 0.11, "M_A3P_Rope")


def brick(mb, x, y, z, mat, rz=0.0):
    """一块旧青砖（0.24 × 0.115 × 0.06），底部在 z。"""
    with mb.at(x, y, z, rz=rz):
        mb.box(-0.12, -0.0575, 0, 0.12, 0.0575, 0.06, mat)


# ====================================================================== 文字贴图（本文件新增的键）
def make_route_map():
    """街口路线图（MapBoard 牌面 1.24 × 0.78）：左侧竖排标题；中间一条南北向主街，五个节点自南向北（起駕 → 路祭 → 旗陣 → 龍燈 → 齊鳴）；
    右侧一个城郭方框（永昌堡），堡里一点注「回祠收譜」。"""
    def f():
        W, H = 1.24, 0.78
        cv = T5.Canvas(W, H, 1024, face=T5.REG)
        ink, red, blue = (1, 0, 0), (0, 1, 0), (0, 0, 1)
        cv.frame(-W / 2 + 0.012, -H / 2 + 0.012, W / 2 - 0.012, H / 2 - 0.012, 0.008, red)
        xs = -0.14                                                                  # 主街
        cv.rect(xs - 0.011, -H / 2 + 0.08, xs + 0.011, H / 2 - 0.17, blue)
        cv.column("中元巡境路線", -W / 2 + 0.085, H / 2 - 0.07, 0.040, ink, pitch=1.1)   # 标题（左，竖排）
        for i, (a, b) in enumerate((("起駕", "祠堂前"), ("路祭", "街口"), ("旗陣", "廟前"), ("龍燈", "街心"), ("齊鳴", "環海樓"))):
            y = -H / 2 + 0.115 + i * (H - 0.28) / 4
            cv.disc(xs, y, 0.014, rgb=red, z=0.004)                                # 比街道线高一层，免得共面
            cv.column(a, xs + 0.045, y + 0.034, 0.030, ink, pitch=1.06)          # 节点
            cv.column(b, xs + 0.105, y + 0.028, 0.019, ink, pitch=1.05)          # 地名
        cv.frame(0.2, -0.2, 0.56, 0.2, 0.006, ink)                                # 城郭（方框）
        cv.rect(0.355, -0.206, 0.405, -0.194, ink)                                # 南门
        cv.disc(0.3, 0.1, 0.014, rgb=red)
        cv.column("回祠收譜", 0.36, 0.16, 0.022, ink)                             # 堡里：回祠堂收谱
        cv.column("永昌堡", 0.3, -0.02, 0.024, ink)
        mk = cv.render("a5v_routemap")
        base = T5.BG["paper"](T5._rng(150), 1024, "#e4dac4")
        return T5.compose(mk, base, T5._rng(151), 1024, [(0, "#1a1512", 1.0), (1, "#8c2e26", 1.0), (2, "#3f4a58", 0.9)])
    return f


TEXT = {
    # 路线件
    "RouteBanner": T5.make_big("RouteBanner", 3.0, 0.66, "中元巡境闔境平安", "cloth", "#9a3a2c", "#e2c88a", rtl=True, scale=0.6,
                              frame=0.03, frame_col="#e2c88a", seed=140),
    **{f"Waypoint_0{i + 1}": T5.make_big(f"Waypoint_0{i + 1}", 0.86, 0.62, t, "cloth", "#b0904a", "#8c3a2e", rtl=True, scale=0.5,
                                        frame=0.05, frame_col="#8c3a2e", seed=141 + i)
       for i, t in enumerate(("起駕", "路祭", "旗陣", "龍燈", "齊鳴", "收譜"))},
    "RouteMap": make_route_map(),
    # 街景
    "Surrender": T5.make_columns("Surrender", 1.4, 0.9, ["日本無條件投降", "抗戰勝利", "本堡地方自治", "恢復中元巡境", "各家清理門戶",
                                                         "永昌堡同人公啓", "民國三十四年八月"], "paper", "#e9e0cc", "#1a1512", 0.07,
                                 seed=152, face=T5.BOLD, rule="#3a3a3a"),
    **{f"SeekTag_0{i + 1}": T5.make_big(f"SeekTag_0{i + 1}", 0.14, 0.26, s[1], "wood", "#a8865e", "#1a1512", scale=0.8, seed=160 + i)
       for i, s in enumerate(T5.SEEK)},
    "ShopSign_Salt": T5.make_big("ShopSign_Salt", 0.46, 0.7, "鹽", "wood", "#6e533b", "#E8DCC8", scale=0.6, frame=0.05,
                                 frame_col="#c8a860", seed=170),
    "ShopSign_Rice": T5.make_big("ShopSign_Rice", 0.46, 0.7, "米", "wood", "#6e533b", "#E8DCC8", scale=0.6, frame=0.05,
                                 frame_col="#c8a860", seed=171),
}


# ====================================================================== §2.2 巡游路线件（新做 4 件）
def build_route_banner():
    """巡游横幅：两根 3.4 m 竹杆（杆距 4 m，石座）之间挂一条红布横幅（3.2 × 0.7，上沿中间下垂，0..1 UV 写「中元巡境 · 闔境平安」），
    杆顶拉绳，两侧斜拉绳 + 地锚。Pole_L/R、Base_L/R（有碰撞）；NOCOL_Banner 横幅、Rope 顶绳、Guy_L/R 斜拉绳、Peg_L/R 地锚（不加碰撞）。
    原点在跨中地面，沿 X 跨街，正面朝 -Y。"""
    H = 3.4
    for s, sx in (("L", 1), ("R", -1)):
        px = sx * 2.0
        mb = K.MB()
        mb.cyl(0, 0, 0, H, 0.05, "M_A5P_Bamboo", seg=6, r_top=0.04)
        mb.cyl(0, 0, H, H + 0.12, 0.055, "M_A5P_ClothRed", seg=6)
        obj(mb, f"Pole_{s}", (px, 0, 0), uv=0.4)
        mb = K.MB()
        mb.box(-0.16, -0.16, 0, 0.16, 0.16, 0.16, "M_A5P_Stone")
        obj(mb, f"Base_{s}", (px, 0, 0), uv=0.3)
        mb = K.MB()                                                                         # 斜拉绳 + 地锚
        tb(mb, (0, 0, H - 0.25), (sx * 0.75, 0.95, 0.04), 0.008, "M_A5P_Rope", seg=3)
        obj(mb, f"Guy_{s}", (px, 0, 0), uv=0.2)
        mb = K.MB()
        tb(mb, (sx * 0.75, 0.95, 0.0), (sx * 0.72, 0.9, 0.22), 0.014, "M_A5P_WoodDark", seg=4)
        obj(mb, f"Peg_{s}", (px, 0, 0), uv=0.2)
    mb = K.MB()
    tb(mb, (-2.0, 0, H - 0.1), (2.0, 0, H - 0.1), 0.01, "M_A5P_Rope", seg=4)                # 杆顶之间的绳
    obj(mb, "NOCOL_Rope", (0, 0, 0), uv=0.2)
    mb = K.MB()
    cloth_xz(mb, -1.6, 1.6, 2.35, 3.12, 8, 3, sag=0.14, amp=0.02, mat="M_A5P_ClothRed")
    ob = obj(mb, "NOCOL_Banner", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2, flip_axis=(1, 1))
    set_all(ob, tex("RouteBanner", "Props", "PROP_A5_RouteBanner"))
    mb = K.MB()                                                                             # 横幅两角系在杆上的短绳
    for sx in (-1, 1):
        tb(mb, (sx * 1.6, 0, 3.1), (sx * 1.98, 0, 3.24), 0.006, "M_A5P_Rope", seg=3)
    obj(mb, "NOCOL_Ties", (0, 0, 0), uv=0.2)


def build_parade_barrier():
    """观礼线（2 m 一段，可首尾相接）：三根 1.05 m 竹柱（Post_01..03，石座 Base_01..03），上下两道下垂麻绳 Rope_Top / Rope_Mid，
    绳上挂四片小三角旗 Pennants。COL_Barrier 碰撞。ANCHOR_Join_L / ANCHOR_R 在两端柱位，下一段接在这里。原点在中柱地面，沿 X。"""
    for k, x in enumerate((-1.0, 0.0, 1.0)):
        mb = K.MB()
        mb.cyl(0, 0, 0, 1.05, 0.035, "M_A5P_Bamboo", seg=6, r_top=0.03)
        obj(mb, f"Post_0{k + 1}", (x, 0, 0), uv=0.3)
        mb = K.MB()
        mb.box(-0.11, -0.11, 0, 0.11, 0.11, 0.12, "M_A5P_Stone")
        obj(mb, f"Base_0{k + 1}", (x, 0, 0), uv=0.2)
    for nm, z in (("Rope_Top", 0.92), ("Rope_Mid", 0.56)):
        mb = K.MB()
        for xa in (-1.0, 0.0):                                                              # 每跨 3 段，中间下垂 7 cm
            pts = [(xa + 1.0 * i / 3, 0, z - 0.07 * math.sin(math.pi * i / 3)) for i in range(4)]   # 每跨 1 m，中间下垂 7 cm
            for p, q in zip(pts, pts[1:]):
                tb(mb, p, q, 0.012, "M_A5P_Rope", seg=3)
        obj(mb, nm, (0, 0, 0), uv=0.2)
    mb = K.MB()
    for k, x in enumerate((-0.75, -0.25, 0.25, 0.75)):                                      # 三角旗上沿 0.90，套在顶绳上（绳在该处 0.87）
        mb.prism([(x - 0.08, 0.9), (x + 0.08, 0.9), (x, 0.72)], "y", -0.002, 0.002,
                 "M_A5P_FlagRed" if k % 2 == 0 else "M_A5P_FlagYellow")
    obj(mb, "Pennants", (0, 0, 0), uv=0.2)
    mb = K.MB()
    mb.box(-1.0, -0.04, 0, 1.0, 0.04, 0.95, "M_A5P_Stone")
    obj(mb, "COL_Barrier", (0, 0, 0), uv=1.0)
    anchor("ANCHOR_Join_L", (1.0, 0, 0))
    anchor("ANCHOR_Join_R", (-1.0, 0, 0))


def build_waypoint_flag():
    """六个巡游节点的节点旗：Stone 石座、Pole 2.9 m 竹杆 + 横臂、Flag 旗面（0.86 × 0.62，0..1 UV）、Tassel 穗。
    一面旗配六张贴图 T_A5_Waypoint_01..06_D（起駕 / 路祭 / 旗陣 / 龍燈 / 齊鳴 / 收譜），模型默认贴第 1 张，
    团结里按节点换材质。ANCHOR_Use 站位（-Y 0.8 m）。原点在石座地面。"""
    mb = K.MB()
    mb.box(-0.18, -0.18, 0, 0.18, 0.18, 0.3, "M_A5P_Stone")
    mb.box(-0.14, -0.14, 0.3, 0.14, 0.14, 0.34, "M_A5P_StoneDark")
    obj(mb, "Stone", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.cyl(0, 0, 0.1, 2.9, 0.03, "M_A5P_Bamboo", seg=6, r_top=0.022)
    mb.cyl(0, 0, 2.9, 2.98, 0.035, "M_A5P_ClothRed", seg=6)
    tb(mb, (0, 0, 2.62), (0.98, 0, 2.62), 0.018, "M_A5P_Bamboo", seg=4)
    obj(mb, "Pole", (0, 0, 0), uv=0.3)
    mb = K.MB()
    cloth_xz(mb, 0.06, 0.92, 1.98, 2.6, 3, 3, sag=0.02, amp=0.004, mat="M_A5P_ClothYellow")
    ob = obj(mb, "Flag", (0, 0, 0), uv=0.3)
    uv01(ob, 0, 2, flip_axis=(1, 1))
    for i in range(6):                                                                      # 六个节点各一张，第 1 张贴在模型上
        m = tex(f"Waypoint_0{i + 1}", "Props", "PROP_A5_WaypointFlag")
        if i == 0:
            set_all(ob, m)
    mb = K.MB()
    mb.cyl(0.98, 0, 2.36, 2.6, 0.02, "M_A5P_ClothRed", seg=6, r_top=0.012)
    obj(mb, "Tassel", (0, 0, 0), uv=0.2)
    anchor("ANCHOR_Use", (0, -0.8, 0))


def build_map_board():
    """街口路线图木牌：Post_L/R 两根木柱（2.1 m）、Board 木牌（1.3 × 0.86，1.0—1.86 m 高）、Roof 小瓦檐，
    Board_Face 牌面（0..1 UV：标题 + 主街 + 五个节点 + 城郭方框「永昌堡 / 回祠收譜」）。ANCHOR_Use 看图站位（-Y 0.7 m）。正面朝 -Y，原点在地面中心。"""
    for s, sx in (("L", 1), ("R", -1)):
        mb = K.MB()
        mb.box(-0.06, -0.06, 0, 0.06, 0.06, 2.1, "M_A5P_WoodDark")
        obj(mb, f"Post_{s}", (sx * 0.62, 0.05, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.66, -0.02, 1.0, 0.66, 0.08, 1.87, "M_A5P_WoodOld")
    mb.gable_roof(-0.8, 0.8, -0.22, 0.16, 1.82, 0.2, ohf=0.04, ohs=0.04, curl=False, ridge=False, t=0.03, mat="M_A5P_Tile")
    obj(mb, "Board", (0, 0, 0), uv=0.3)
    mb = K.MB()
    b = mb.addv([(-0.62, -0.025, 1.04), (0.62, -0.025, 1.04), (0.62, -0.025, 1.84), (-0.62, -0.025, 1.84)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Paper")
    ob = obj(mb, "Board_Face", (0, 0, 0), uv=0.2)
    uv01(ob, 0, 2)
    set_all(ob, tex("RouteMap", "Props", "PROP_A5_MapBoard"))
    anchor("ANCHOR_Use", (0, -0.7, 0))


PROPS = {"PROP_A5_RouteBanner": build_route_banner, "PROP_A5_ParadeBarrier": build_parade_barrier,
         "PROP_A5_WaypointFlag": build_waypoint_flag, "PROP_A5_MapBoard": build_map_board}
ALIAS = {"PROP_A5_RouteMarker": "PROP_A5_RoadMark",        # 路旗 / 路线牌：v1 的路旗（石墩 + 竹签 +「巡」字三角旗），原样复用
         "PROP_A5_RoadAltar": "PROP_A5_StreetAltar"}        # 街口路祭小案：v1 的路祭桌，原样复用


def build_alias(name, cat, src):
    """别名资产：用已有资产的配方（含文字贴图）再生成一份，子物体名不变；贴图另存到本资产文件夹。"""
    relocate_textures(use(src, tag=""), cat, name)


# ====================================================================== §2.1 街景 P0 · 1945 光复层（10 组）
def build_peace_notice_wall():
    """光复告示墙（贴墙件，原点在墙面 y=0 底边中点，几何在 y<0；宽 6.1 m）：
    复用 PROP_A5_OldSlogan（旧标语 + 三段石灰 +「慶祝光復」红纸 + 石灰桶刷子，挪到右半 x +1.25）；
    新做：Board 左半一块带小檐的木告示牌（2.3 × 1.0，z 1.2—2.2）、Notice_Surrender 日本投降告示（1.4 × 0.9，0..1 UV）、
    Notice_Small_01 / 02 两张小告示（复用 v1 的 Guangfu / ZhongyuanNotice 贴图）。
    ANCHOR_Use_Notice 看告示站位、ANCHOR_Use_OldSlogan（随旧标语）刷标语站位。"""
    A = "ENV_A5_PeaceNoticeWall"
    use("PROP_A5_OldSlogan", x=1.25, tag="Slogan_")
    cx = -1.9
    mb = K.MB()
    mb.box(-1.15, -0.05, 1.2, 1.15, 0.0, 2.2, "M_A5P_WoodOld")
    mb.box(-1.25, -0.3, 2.2, 1.25, 0.0, 2.26, "M_A5P_WoodDark")                           # 小檐
    mb.prism([(-0.3, 2.26), (0.0, 2.26), (0.0, 2.4)], "x", -1.25, 1.25, "M_A5P_Tile")
    for x in (-1.1, 1.1):
        mb.box(x - 0.05, -0.1, 0.0, x + 0.05, -0.02, 2.2, "M_A5P_WoodDark")
    obj(mb, "Board", (cx, 0, 0), uv=0.3)
    set_all(paper("Notice_Surrender", 1.4, 0.9, (cx - 0.25, -0.056, 1.7), "M_A5P_PaperWhite"), tex("Surrender", "Environments", A))
    set_all(paper("Notice_Small_01", 0.5, 0.6, (cx + 0.9, -0.056, 1.55), "M_A5P_PaperRed", tilt=-3),
            tex("Guangfu", "Environments", A))
    set_all(paper("Notice_Small_02", 0.34, 0.46, (cx + 0.9, -0.058, 1.5), "M_A5P_PaperRed", tilt=4),
            tex("ZhongyuanNotice", "Environments", A))
    anchor("ANCHOR_Use_Notice", (cx, -0.85, 0))
    relocate_textures([o for o in bpy.context.scene.objects if o.name.startswith("Slogan_")], "Environments", A)


def build_missing_wall():
    """寻人墙（贴墙件，宽 2.7 m）：复用 PROP_A5_SeekWall（木告示板 + 六张寻人启事 + 中元告示 + 浆糊桶刷子，原位）；
    新做：檐下挂六块寻人木牌 Tag_01..06（0.14 × 0.26，写被寻的人名，0..1 UV，线吊在小檐下）。
    ANCHOR_Use_SeekWall（随寻人墙）贴启事站位。"""
    A = "ENV_A5_MissingWall"
    made = use("PROP_A5_SeekWall", tag="Wall_")
    rng = random.Random(61)
    for i, s in enumerate(T5.SEEK):
        x = -1.05 + i * 0.42
        mb = K.MB()
        tb(mb, (0, 0, 0), (0, 0, -0.16), 0.003, "M_A5P_ThreadWhite", seg=3)              # 吊线
        mb.box(-0.07, -0.006, -0.42, 0.07, 0.006, -0.16, "M_A5P_WoodNew")                  # 木牌
        ob = obj(mb, f"Tag_0{i + 1}", (x, -0.22, 2.3), uv=0.2)
        ob.rotation_euler = (0, math.radians(rng.uniform(-5, 5)), 0)
        uv01(ob, 0, 2, flip_axis=(1, 1))
        set_all(ob, tex(f"SeekTag_0{i + 1}", "Environments", A))
    relocate_textures(made, "Environments", A)


def build_return_queue():
    """返乡人群的行李（街口，原点在地面中心，约 5 × 3 m）：
    复用 PROP_A5_ReturnBundle × 2（铺盖担子，Load_01 / Load_02）、PROP_A5_WaterQueue（水桶扁担，Water）；
    新做：Bedroll 地上的铺盖卷、Bundle_01 / 02 两个包袱、Basket 一只敞口竹筐（里有锅）、Stool 小板凳。
    ANCHOR_Spot_01..05 排队站位（一排，面朝 +Y 的铺面）。人群本身是 NPC，不在模型里。"""
    use("PROP_A5_ReturnBundle", x=-0.7, y=0.2, rz=18, tag="Load_01_")
    use("PROP_A5_ReturnBundle", x=1.5, y=0.7, rz=-40, tag="Load_02_")
    use("PROP_A5_WaterQueue", x=-2.1, y=1.1, tag="Water_")
    mb = K.MB()
    with mb.at(0, 0, 0.17, rx=90):
        mb.cyl(0, 0, -0.4, 0.4, 0.17, "M_A5P_ClothGrey", seg=10)
    for y in (-0.24, 0.24):
        ring_x(mb, (0, y, 0.17), 0.175, 0.01, "M_A5P_Rope", seg=10, axis="y")
    obj(mb, "Bedroll", (0.5, -0.9, 0), uv=0.3)
    for k, (x, y, mat) in enumerate(((1.0, -0.7, "M_A5P_ClothIndigo"), (0.25, -1.35, "M_A5P_ClothBrown"))):
        mb = K.MB()
        el(mb, (0, 0, 0.12), 0.2, 0.17, 0.12, mat, seg=8, rings=4, zmin=-1.0)
        tb(mb, (-0.14, 0, 0.16), (0.14, 0, 0.16), 0.006, "M_A5P_Rope", seg=3)
        obj(mb, f"Bundle_0{k + 1}", (x, y, 0), uv=0.3)
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.03, 0.2, "M_A5P_BambooDark", seg=10)
    mb.cyl(0, 0, 0.03, 0.3, 0.22, "M_A5P_Bamboo", seg=10, r_top=0.26)
    mb.cyl(0, 0, 0.06, 0.08, 0.2, "M_A5P_BambooDark", seg=10)
    mb.cyl(0.04, 0.02, 0.08, 0.22, 0.12, "M_A5P_Iron", seg=8, r_top=0.14)                 # 筐里一口锅
    obj(mb, "Basket", (-1.2, -0.5, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.18, -0.12, 0.4, 0.18, 0.12, 0.44, "M_A5P_Wood")
    for sx in (-1, 1):
        for sy in (-1, 1):
            mb.box(sx * 0.14 - 0.015, sy * 0.08 - 0.015, 0, sx * 0.14 + 0.015, sy * 0.08 + 0.015, 0.4, "M_A5P_WoodDark")
    obj(mb, "Stool", (2.2, -0.3, 0), uv=0.3)
    for k in range(5):
        anchor(f"ANCHOR_Spot_0{k + 1}", (-2.0 + 1.0 * k, -1.9, 0))


def build_repair_shop():
    """修补中的铺面（主街，原点在地面中心，铺面墙在 +Y 一侧，约 6 × 5 m）：
    新做：Facade 半截铺面墙（6 × 3.3 m，砖下碱，门洞 x ±0.75、窗洞 x 1.5—2.5 / z 1.1—1.9）、Window_Dark 门洞窗洞的暗面、
    Board_New 封门的三块新木板、Board_Win_01 / 02 斜钉在窗洞上的新板（新板颜色比墙新）、Soot 门洞周围的烟熏、
    Plank_Stack 一垛新木板、Brick_Pile 一堆旧砖（18 块 + 3 块散砖）；
    复用 PROP_A5_ScaffoldSmall（竹脚手架 + 新梁 + 木马，Scaffold_）。
    ANCHOR_Use 门前站位。"""
    y0, y1 = 1.0, 1.25
    mb = K.MB()
    mb.box(-3.0, y0, 0, -0.75, y1, 3.3, "M_A5P_Plaster")                                   # 左段墙
    mb.box(0.75, y0, 0, 1.5, y1, 3.3, "M_A5P_Plaster")                                     # 右段：窗左
    mb.box(2.5, y0, 0, 3.0, y1, 3.3, "M_A5P_Plaster")                                      # 窗右
    mb.box(1.5, y0, 0, 2.5, y1, 1.1, "M_A5P_Plaster")                                      # 窗下
    mb.box(1.5, y0, 1.9, 2.5, y1, 3.3, "M_A5P_Plaster")                                    # 窗上
    mb.box(-0.75, y0, 2.3, 0.75, y1, 3.3, "M_A5P_Plaster")                                 # 门洞上方
    for xa, xb in ((-3.0, -0.75), (0.75, 1.5), (2.5, 3.0)):                                # 砖下碱（比粉墙面凸出 2 cm）
        mb.box(xa, y0 - 0.02, 0, xb, y0 + 0.03, 1.0, "M_Brick_Grey")
    obj(mb, "Facade", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.75, y1 - 0.02, 0, 0.75, y1, 2.3, "M_Window")                                 # 门洞暗面
    mb.box(1.5, y1 - 0.02, 1.1, 2.5, y1, 1.9, "M_Window")                                  # 窗洞暗面
    obj(mb, "Window_Dark", (0, 0, 0), uv=0.5)
    mb = K.MB()
    for z in (0.55, 1.05, 1.6):
        mb.box(-0.82, y0 - 0.05, z, 0.82, y0, z + 0.3, "M_A5P_WoodNew")
    obj(mb, "Board_New", (0, 0, 0), uv=0.3)
    for k, (z, ry) in enumerate(((1.3, 14), (1.72, -10))):
        mb = K.MB()
        with mb.at(2.0, y0 - 0.05, z, ry=ry):
            mb.box(-0.62, -0.025, -0.11, 0.62, 0.0, 0.11, "M_A5P_WoodNew")
        obj(mb, f"Board_Win_0{k + 1}", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                             # 烟熏：门洞上方 + 两侧三条梯形黑带（贴墙面外 2 mm）
    rng = random.Random(62)
    for pts in ([(-0.95, 2.36), (0.95, 2.36), (1.25 + rng.uniform(0, 0.15), 2.6 + rng.uniform(0, 0.12)),
                 (-1.25 - rng.uniform(0, 0.15), 2.6 + rng.uniform(0, 0.12))],
                [(-0.79, 0.35), (-0.79, 2.34), (-1.25 - rng.uniform(0, 0.1), 2.34), (-1.0 - rng.uniform(0, 0.08), 0.35)],
                [(0.79, 0.35), (0.79, 2.34), (1.25 + rng.uniform(0, 0.1), 2.34), (1.0 + rng.uniform(0, 0.08), 0.35)]):
        mb.prism(pts, "y", y0 - 0.006, y0 - 0.004, "M_A5P_Soot")
    obj(mb, "NOCOL_Soot", (0, 0, 0), uv=0.5)
    use("PROP_A5_ScaffoldSmall", x=1.05, y=-0.55, tag="Scaffold_")
    mb = K.MB()                                                                             # 一垛新木板
    for k in range(5):
        with mb.at(-0.02 * k, 0.03 * k, k * 0.047, rz=rng.uniform(-1.5, 1.5)):
            mb.box(-1.1, -0.11, 0, 1.1, 0.11, 0.045, "M_A5P_WoodNew")
    obj(mb, "Plank_Stack", (-2.0, 0.45, 0), uv=0.3)
    mb = K.MB()                                                                             # 旧砖堆
    for layer in range(3):
        for i in range(6 - layer):
            brick(mb, -0.4 + i * 0.25 + 0.125 * layer, 0.0, layer * 0.062, "M_Brick_Grey", rz=rng.uniform(-4, 4))
    for x, y, rz in ((0.55, -0.3, 25), (-0.6, -0.32, -40), (0.1, -0.42, 70)):
        brick(mb, x, y, 0.0, "M_A5E_BrickOld", rz=rz)
    obj(mb, "Brick_Pile", (-2.4, -0.35, 0), uv=0.3)
    mb = K.MB()
    mb.box(-2.7, 0.9, 0, 2.7, 1.25, 3.3, "M_A5P_Stone")
    obj(mb, "COL_Facade", (0, 0, 0), uv=1.0)
    anchor("ANCHOR_Use", (0, 0.25, 0))


def _shop_frame(key):
    """铺面骨架（盐铺 / 米铺共用，原点在地面中心）：Post_L/R 两根柱（x ±1.6、y 0.95、高 2.75 m，石座 Base_L/R）、Beam 横梁、
    Sign 挂招牌（0.52 × 0.72，正面 0..1 UV）、Sign_Face、Shelf 货架（三层的木架，在最后面）、Goods 货架上的坛坛罐罐。"""
    for s, sx in (("L", 1), ("R", -1)):
        mb = K.MB()
        mb.box(-0.07, -0.07, 0, 0.07, 0.07, 2.75, "M_A5P_WoodDark")
        obj(mb, f"Post_{s}", (sx * 1.6, 0.95, 0), uv=0.3)
        mb = K.MB()
        mb.box(-0.15, -0.15, 0, 0.15, 0.15, 0.14, "M_A5P_Stone")
        obj(mb, f"Base_{s}", (sx * 1.6, 0.95, 0), uv=0.2)
    mb = K.MB()
    mb.box(-1.75, 0.87, 2.7, 1.75, 1.03, 2.84, "M_A5P_WoodDark")
    obj(mb, "Beam", (0, 0, 0), uv=0.3)
    mb = K.MB()
    mb.box(-0.26, -0.02, 1.9, 0.26, 0.02, 2.62, "M_A5P_WoodDark")
    for sx in (-1, 1):
        tb(mb, (sx * 0.2, 0, 2.62), (sx * 0.2, 0, 2.7), 0.006, "M_A5P_Rope", seg=3)
    obj(mb, "Sign", (0, 0.95, 0), uv=0.3)
    mb = K.MB()
    b = mb.addv([(-0.23, -0.025, -0.36), (0.23, -0.025, -0.36), (0.23, -0.025, 0.36), (-0.23, -0.025, 0.36)])
    mb.face([b, b + 1, b + 2, b + 3], "M_A5P_Wood")
    ob = obj(mb, "Sign_Face", (0, 0.95, 2.26), uv=0.2)
    uv01(ob, 0, 2)
    return ob


def _shelf(tag):
    """铺子后面的木货架（2.8 × 0.35 × 1.9 m，三层）+ 层上的货。"""
    mb = K.MB()
    for x in (-1.35, 0.0, 1.35):
        for y in (1.25, 1.58):
            mb.box(x - 0.035, y - 0.035, 0, x + 0.035, y + 0.035, 1.9, "M_A5P_WoodDark")
    for z in (0.45, 0.95, 1.45):
        mb.box(-1.4, 1.22, z, 1.4, 1.62, z + 0.04, "M_A5P_WoodOld")
    obj(mb, "Shelf", (0, 0, 0), uv=0.3)
    mb = K.MB()
    rng = random.Random(63)
    for z in (0.49, 0.99, 1.49):
        for i in range(7):
            x, y = -1.2 + i * 0.4 + rng.uniform(-0.05, 0.05), 1.43 + rng.uniform(-0.06, 0.06)
            if i % 2:
                mb.cyl(x, y, z, z + rng.uniform(0.2, 0.3), 0.085, tag, seg=8, r_top=0.06)   # 坛
            else:
                mb.box(x - 0.09, y - 0.07, z, x + 0.09, y + 0.07, z + 0.2, "M_A5P_PaperOld")  # 纸包
    obj(mb, "Goods", (0, 0, 0), uv=0.3)


def build_salt_shop():
    """盐铺（街口，原点在地面中心，约 3.5 × 2.5 m）：
    复用 PROP_A5_SaltBasket（两只盐筐 + 杆秤 + 木瓢 + 盐包，Salt_）；
    新做：铺面骨架（两根柱 + 横梁 + 挂招牌「鹽」）、Shelf 货架 + Goods、Counter 柜台、Shutter_01..03 三块卸下来靠着的排门板、
    Salt_Chest 敞口盐箱（箱里一堆盐）、Salt_Bag_01 / 02 柜台上的两包盐。
    ANCHOR_Use 看秤站位。"""
    A = "ENV_A5_SaltShop"
    use("PROP_A5_SaltBasket", x=1.1, y=-0.4, tag="Salt_")
    set_all(_shop_frame("Salt"), tex("ShopSign_Salt", "Environments", A))
    _shelf("M_A5P_Porcelain")
    mb = K.MB()
    mb.box(-1.0, -0.3, 0, 1.0, 0.3, 0.9, "M_A5P_Wood")
    mb.box(-1.05, -0.35, 0.9, 1.05, 0.35, 0.94, "M_A5P_WoodNew")
    mb.box(-0.9, -0.31, 0.3, 0.9, -0.3, 0.8, "M_A5P_WoodDark")
    obj(mb, "Counter", (0, 0.5, 0), uv=0.3)
    for k, x in enumerate((-1.42, -1.08, -0.74)):
        mb = K.MB()
        with mb.at(x, 0.72, 0, rx=-12):
            mb.box(-0.15, -0.02, 0, 0.15, 0.02, 2.2, "M_A5P_WoodOld")
        obj(mb, f"Shutter_0{k + 1}", (0, 0, 0), uv=0.3)
    mb = K.MB()                                                                             # 敞口盐箱
    mb.box(-0.5, -0.35, 0, 0.5, 0.35, 0.06, "M_A5P_Wood")
    for xa, xb, ya, yb in ((-0.5, -0.44, -0.35, 0.35), (0.44, 0.5, -0.35, 0.35), (-0.5, 0.5, -0.35, -0.29), (-0.5, 0.5, 0.29, 0.35)):
        mb.box(xa, ya, 0.06, xb, yb, 0.6, "M_A5P_Wood")
    el(mb, (0, 0, 0.5), 0.44, 0.3, 0.12, "M_A5P_Salt", seg=10, rings=3, zmin=0.0)
    obj(mb, "Salt_Chest", (-1.6, -0.6, 0), uv=0.3)
    mb = K.MB()
    for k, (x, y, rz) in enumerate(((0.3, 0.5, 15), (-0.4, 0.6, -20))):
        with mb.at(x, y, 0.94, rz=rz):
            mb.box(-0.09, -0.06, 0, 0.09, 0.06, 0.07, "M_A5P_PaperOld")
            mb.prism([(-0.09, 0.06), (0.09, 0.06), (0.0, 0.1)], "y", -0.06, 0.06, "M_A5P_PaperOld")
            mb.box(-0.012, -0.062, 0, 0.012, 0.062, 0.07, "M_A5P_Rope")
        obj(mb, f"Salt_Bag_0{k + 1}", (0, 0, 0), uv=0.2)
    anchor("ANCHOR_Use", (0, -1.0, 0))


def build_rice_queue():
    """米铺（主街，原点在地面中心，约 3.5 × 3 m）：
    复用 PROP_A3_GrainMeasure（木斗 + 秤，Measure_）；
    新做：铺面骨架 + 挂招牌「米」、Shelf 货架 + Goods、Rice_Chest 敞口米箱（箱里一堆米）、Sack_01..03 三只扎口米袋、
    Queue_Post_01 / 02 + Queue_Rope 排队的绳子（在 -Y 一侧）。排队的人是 NPC，不在模型里。
    ANCHOR_Queue_01..04 排队站位、ANCHOR_Use 量米站位。"""
    A = "ENV_A5_RiceQueue"
    use("PROP_A3_GrainMeasure", x=0.45, y=-0.5, tag="Measure_")
    set_all(_shop_frame("Rice"), tex("ShopSign_Rice", "Environments", A))
    _shelf("M_A5V_Burlap")
    mb = K.MB()
    mb.box(-0.55, -0.35, 0, 0.55, 0.35, 0.06, "M_A5P_Wood")
    for xa, xb, ya, yb in ((-0.55, -0.49, -0.35, 0.35), (0.49, 0.55, -0.35, 0.35), (-0.55, 0.55, -0.35, -0.29),
                            (-0.55, 0.55, 0.29, 0.35)):
        mb.box(xa, ya, 0.06, xb, yb, 0.65, "M_A5P_Wood")
    el(mb, (0, 0, 0.55), 0.48, 0.3, 0.12, "M_A5V_Rice", seg=10, rings=3, zmin=0.0)
    obj(mb, "Rice_Chest", (-0.9, 0.5, 0), uv=0.3)
    for k, (x, y, rz) in enumerate(((-1.75, -0.1, 10), (-1.55, 0.55, -30), (1.4, 0.3, 65))):
        mb = K.MB()
        revolve(mb, [(0.0, 0.0), (0.2, 0.0), (0.26, 0.16), (0.25, 0.36), (0.12, 0.48), (0.07, 0.54), (0.0, 0.5)], "M_A5V_Burlap", seg=10)
        ring_x(mb, (0, 0, 0.46), 0.08, 0.008, "M_A5P_Rope", seg=8, axis="z")
        ob = obj(mb, f"Sack_0{k + 1}", (x, y, 0), uv=0.3)
        ob.rotation_euler = (0, 0, math.radians(rz))
    for s, sx in (("01", 1), ("02", -1)):
        mb = K.MB()
        mb.cyl(0, 0, 0, 0.9, 0.04, "M_A5P_WoodDark", seg=6, r_top=0.035)
        obj(mb, f"Queue_Post_{s}", (sx * 1.2, -1.3, 0), uv=0.3)
    mb = K.MB()
    pts = [(-1.2 + 2.4 * i / 6, -1.3, 0.82 - 0.08 * math.sin(math.pi * i / 6)) for i in range(7)]
    for p, q in zip(pts, pts[1:]):
        tb(mb, p, q, 0.011, "M_A5P_Rope", seg=3)
    obj(mb, "NOCOL_Queue_Rope", (0, 0, 0), uv=0.2)
    for k in range(4):
        anchor(f"ANCHOR_Queue_0{k + 1}", (-0.9 + 0.6 * k, -0.85, 0))
    anchor("ANCHOR_Use", (0.45, -1.15, 0))


def build_paper_shop():
    """纸扎铺（庙前，原点在地面中心，约 3 × 2.5 m）：
    新做：Rack 竹架（挂灯用）、Lantern_01..04 四只纸灯笼（红 / 白 / 黄 / 藕，各带 FX_Lantern_*）、
    PaperHouse 纸扎屋（竹骨彩纸）、Ingot_Basket 一篮纸元宝；
    复用 PROP_A5_RiverLantern × 3（河灯，River_01..03）、PROP_A5_ChildLantern（小灯竹竿，Child_）。
    ANCHOR_Use 站位。"""
    use("PROP_A5_RiverLantern", x=0.5, y=-0.5, tag="River_01_")
    use("PROP_A5_RiverLantern", x=1.0, y=-0.25, rz=30, tag="River_02_")
    use("PROP_A5_RiverLantern", x=1.45, y=-0.75, rz=-20, tag="River_03_")
    use("PROP_A5_ChildLantern", x=-0.5, y=-0.75, rz=20, tag="Child_")
    mb = K.MB()
    for sx in (-1, 1):
        tb(mb, (sx * 1.2, 0.6, 0), (sx * 1.2, 1.2, 2.0), 0.03, "M_A5P_Bamboo", seg=5)
        tb(mb, (sx * 1.2, 1.2, 0), (sx * 1.2, 0.6, 2.0), 0.03, "M_A5P_Bamboo", seg=5)
    tb(mb, (-1.35, 0.9, 1.95), (1.35, 0.9, 1.95), 0.028, "M_A5P_Bamboo", seg=5)
    obj(mb, "Rack", (0, 0, 0), uv=0.3)
    for k, (x, mat) in enumerate(((-0.9, "M_A5P_LanternRed"), (-0.3, "M_A5P_PaperWhite"), (0.3, "M_A5P_PaperYellow"),
                                  (0.9, "M_A5P_LotusDark"))):
        mb = K.MB()
        lantern(mb, 0, 0, 0, r=0.14, hgt=0.2, mat=mat)
        obj(mb, f"Lantern_0{k + 1}", (x, 0.9, 1.9), uv=0.2)
        fx(f"FX_Lantern_0{k + 1}", (x, 0.9, 1.72))
    # 纸扎屋：四根竹柱 + 两圈横杆 + 彩纸墙身 + 纸屋顶，屋脊沿 X
    mb = K.MB()
    w, d, h = 0.9, 0.7, 0.8
    for sx in (-1, 1):
        for sy in (-1, 1):
            tb(mb, (sx * w / 2, sy * d / 2, 0), (sx * w / 2, sy * d / 2, h), 0.018, "M_A5P_Bamboo", seg=4)
    for z in (0.02, h):
        for sy in (-1, 1):
            tb(mb, (-w / 2, sy * d / 2, z), (w / 2, sy * d / 2, z), 0.015, "M_A5P_Bamboo", seg=4)
        for sx in (-1, 1):
            tb(mb, (sx * w / 2, -d / 2, z), (sx * w / 2, d / 2, z), 0.015, "M_A5P_Bamboo", seg=4)
    mb.box(-w / 2 + 0.02, -d / 2 + 0.02, 0.02, w / 2 - 0.02, -d / 2 + 0.035, h - 0.02, "M_A5P_ClothGreen")       # 四面彩纸
    mb.box(-w / 2 + 0.02, d / 2 - 0.035, 0.02, w / 2 - 0.02, d / 2 - 0.02, h - 0.02, "M_A5P_ClothGreen")
    mb.box(-w / 2 + 0.02, -d / 2 + 0.02, 0.02, -w / 2 + 0.035, d / 2 - 0.02, h - 0.02, "M_A5P_PaperRed")
    mb.box(w / 2 - 0.035, -d / 2 + 0.02, 0.02, w / 2 - 0.02, d / 2 - 0.02, h - 0.02, "M_A5P_PaperRed")
    mb.box(-0.14, -d / 2 + 0.035, 0.02, 0.14, -d / 2 + 0.04, 0.62, "M_A5P_InkBlack")                             # 门（黑纸）
    mb.gable_fill(-w / 2, w / 2, -d / 2, d / 2, h, 0.36, "M_A5P_PaperWhite")                                      # 山墙（白纸）
    mb.gable_roof(-w / 2 - 0.06, w / 2 + 0.06, -d / 2 - 0.04, d / 2 + 0.04, h - 0.1, 0.36, ohf=0.04, ohs=0.06,   # 薄纸顶：不留脊条
                  curl=False, ridge=False, fill=False, t=0.03, mat="M_A5P_PaperRed")
    obj(mb, "PaperHouse", (-1.5, 0.15, 0), uv=0.3)
    mb = K.MB()
    mb.cyl(0, 0, 0, 0.03, 0.16, "M_A5P_BambooDark", seg=10)
    mb.cyl(0, 0, 0.03, 0.18, 0.17, "M_A5P_Bamboo", seg=10, r_top=0.2)
    rng = random.Random(64)
    for _ in range(7):
        el(mb, (rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), 0.16 + rng.uniform(0, 0.04)), 0.055, 0.035, 0.03, "M_A5V_Ingot",
           seg=6, rings=3)
    obj(mb, "Ingot_Basket", (1.4, 0.25, 0), uv=0.3)
    anchor("ANCHOR_Use", (0, -1.4, 0))


def build_empty_post():
    """空岗亭（1941 日军岗哨撤走后的样子，原点在地面中心，约 5 × 3 m）：
    新做：Booth 空岗亭（2 × 2 × 2.5 m，木墙铁皮顶，正面留窗洞、侧面门洞敞着，里面是空的）、
    Sandbags_Left 剩下的半截沙袋垛（6 袋）、Sandbags_Moved 搬开后散在地上的 5 袋（有的翻倒）、
    Rope 一卷旧绳 + 绳头、Flagpole 光杆旗杆（5 m，旗已降下，Halyard 半截升旗绳）。
    没有任何日本旗、武器。ANCHOR_Use 岗亭门口站位。"""
    mb = K.MB()
    mb.box(-1.0, -1.0, 0, 1.0, 1.0, 0.12, "M_A5P_WoodOld")                                 # 地板
    for sx in (-1, 1):
        for sy in (-1, 1):
            mb.box(sx - 0.08, sy - 0.08, 0.12, sx + 0.08 if sx < 0 else sx, sy + 0.08 if sy < 0 else sy, 2.5,
                   "M_A5P_WoodDark")                                                       # 四根角柱
    mb.box(-1.0, 0.88, 0.12, 1.0, 1.0, 2.5, "M_A5P_Wood")                                  # 后墙
    mb.box(-1.0, -1.0, 0.12, -0.88, 1.0, 2.5, "M_A5P_Wood")                                # 左墙
    mb.box(0.88, -0.4, 0.12, 1.0, 1.0, 2.5, "M_A5P_Wood")                                  # 右墙后半（门洞在 y -1—-0.4）
    mb.box(0.88, -1.0, 2.0, 1.0, -0.4, 2.5, "M_A5P_Wood")                                  # 门洞上方
    mb.box(-0.88, -1.0, 0.12, 0.88, -0.88, 0.9, "M_A5P_Wood")                              # 前墙：窗下
    mb.box(-0.88, -1.0, 1.6, 0.88, -0.88, 2.5, "M_A5P_Wood")                               # 前墙：窗上
    mb.box(-0.88, -1.0, 0.9, -0.6, -0.88, 1.6, "M_A5P_Wood")                               # 前墙：窗左
    mb.box(0.6, -1.0, 0.9, 0.88, -0.88, 1.6, "M_A5P_Wood")                                 # 前墙：窗右
    mb.shed_roof(-1.25, 1.25, 1.25, -1.25, 2.75, 2.5, "M_Metal_Roof")
    obj(mb, "Booth", (0, 0, 0), uv=0.3)
    mb = K.MB()
    for layer in range(2):
        for i in range(3 - layer):
            sandbag(mb, 0.26 * i + 0.13 * layer, 0.0, layer * 0.15)
    obj(mb, "Sandbags_Left", (-1.9, 0.9, 0), uv=0.3)
    mb = K.MB()
    for x, y, rz, rx in ((-0.3, 0.0, 12, 0), (0.25, 0.2, -30, 0), (0.5, -0.25, 50, 0), (-0.2, -0.35, 80, 0), (0.15, -0.5, 20, 24)):
        sandbag(mb, x, y, 0.0 if rx == 0 else 0.05, rz=rz, rx=rx)
    obj(mb, "Sandbags_Moved", (2.1, -0.7, 0), uv=0.3)
    mb = K.MB()
    ring_x(mb, (0, 0, 0.03), 0.2, 0.025, "M_A5P_Rope", seg=12, axis="z")
    ring_x(mb, (0, 0, 0.075), 0.17, 0.025, "M_A5P_Rope", seg=12, axis="z")
    tb(mb, (0.18, 0, 0.02), (0.75, 0.35, 0.02), 0.012, "M_A5P_Rope", seg=3)                # 拖在地上的绳头
    obj(mb, "Rope", (0.6, -1.5, 0), uv=0.2)
    mb = K.MB()
    mb.cyl(0, 0, 0, 5.0, 0.06, "M_A5P_WoodDark", seg=6, r_top=0.045)
    obj(mb, "Flagpole", (2.0, 1.1, 0), uv=0.5)
    mb = K.MB()
    tb(mb, (0, 0, 4.85), (0, 0, 3.6), 0.004, "M_A5P_Rope", seg=3)
    tb(mb, (0.06, 0, 1.6), (0.06, 0, 0.9), 0.004, "M_A5P_Rope", seg=3)
    obj(mb, "Halyard", (2.0, 1.1, 0), uv=0.2)
    anchor("ANCHOR_Use", (1.6, -0.7, 0))


def build_shrine_repair():
    """祠堂修补（原点在地面中心，约 5 × 6 m）：
    复用 PROP_A5_ScaffoldSmall（竹脚手架 + 新梁 + 木马，Scaffold_）、PROP_A5_NewTileStack（新瓦 / 旧瓦，Tile_）；
    新做：OldBeam 拆下来的旧梁（发黑、一头劈裂，搁在两块垫木 Beam_Blocks 上，和待上的新梁新旧对照）、OldTiles 地上几片旧瓦。
    ANCHOR_Use 旧梁旁站位。"""
    use("PROP_A5_ScaffoldSmall", tag="Scaffold_")
    use("PROP_A5_NewTileStack", x=2.3, y=0.7, tag="Tile_")
    mb = K.MB()
    with mb.at(0, 0, 0.95, ry=90):                                                           # 竖圆柱绕 Y 转 90° 横放
        mb.cyl(0, 0, -1.8, 1.8, 0.14, "M_A5V_WoodBeamOld", seg=8)
    mb.box(1.5, -0.1, 0.86, 1.82, 0.1, 1.0, "M_A5V_WoodBeamOld")                           # 劈裂的一头
    mb.box(-1.4, -0.03, 1.05, 0.3, 0.03, 1.09, "M_A5V_BeamCrack")                           # 一道裂
    mb.box(-0.6, -0.14, 0.82, 0.2, -0.1, 0.84, "M_A5V_BeamCrack")
    obj(mb, "OldBeam", (-0.4, -2.7, 0), uv=0.3)
    mb = K.MB()
    for x in (-1.2, 1.2):
        mb.box(x - 0.2, -0.15, 0, x + 0.2, 0.15, 0.8, "M_A5P_WoodDark")
    obj(mb, "Beam_Blocks", (-0.4, -2.7, 0), uv=0.3)
    mb = K.MB()
    for k, (x, y, rz) in enumerate(((0.6, -2.2, 20), (0.85, -2.45, -35), (0.3, -2.5, 60))):
        with mb.at(x, y, 0.0, rz=rz):
            mb.prism([(-0.1, 0.0), (-0.1, 0.012), (0.1, 0.012), (0.1, 0.0)], "y", -0.1, 0.1, "M_A5P_TileOld")
    obj(mb, "OldTiles", (0, 0, 0), uv=0.2)
    anchor("ANCHOR_Use", (-0.4, -3.5, 0))


def build_huanhai_repair():
    """环海楼旗座（原点在地面中心，约 3 × 7.5 m，旗杆朝 -Y 横放）：
    复用 PROP_A5_FlagPoleSet（夹杆石 + 旗杆斜放在木马上 + 木楔 + 木槌 + 升旗绳，Pole_）；
    新做：FlagTable 旗案（1.2 × 0.6 × 0.8）。
    复用 PROP_A5_FlagPatch（补丁布 + 姓氏贴布，摆在旗案上，Patch_）；
    新做：NewCloth 旗案上一叠新旗布。
    ANCHOR_Mend 补旗站位。"""
    use("PROP_A5_FlagPoleSet", tag="Pole_")
    mb = K.MB()
    mb.box(-0.6, -0.3, 0.75, 0.6, 0.3, 0.8, "M_A5P_Wood")
    for sx in (-1, 1):
        for sy in (-1, 1):
            mb.box(sx * 0.54 - 0.03, sy * 0.24 - 0.03, 0, sx * 0.54 + 0.03, sy * 0.24 + 0.03, 0.75, "M_A5P_WoodDark")
    mb.box(-0.54, 0.2, 0.2, 0.54, 0.24, 0.24, "M_A5P_WoodDark")
    obj(mb, "FlagTable", (1.6, -2.4, 0), uv=0.3)
    made = use("PROP_A5_FlagPatch", x=1.45, y=-2.4, z=0.806, tag="Patch_")
    relocate_textures(made, "Environments", "ENV_A5_HuanhaiRepair")
    mb = K.MB()
    for k, mat in enumerate(("M_A5P_FlagRed", "M_A5P_FlagRed", "M_A5P_ClothYellow")):
        mb.box(-0.2 + 0.01 * k, -0.14 + 0.01 * k, k * 0.012, 0.2 - 0.01 * k, 0.14 - 0.008 * k, 0.012 + k * 0.012, mat)
    obj(mb, "NewCloth", (2.05, -2.45, 0.8), uv=0.2)
    anchor("ANCHOR_Mend", (1.6, -3.25, 0))


ENVS = {"ENV_A5_PeaceNoticeWall": build_peace_notice_wall, "ENV_A5_ReturnQueue": build_return_queue,
        "ENV_A5_MissingWall": build_missing_wall, "ENV_A5_RepairShop": build_repair_shop,
        "ENV_A5_SaltShop": build_salt_shop, "ENV_A5_RiceQueue": build_rice_queue,
        "ENV_A5_PaperShop": build_paper_shop, "ENV_A5_EmptyPost": build_empty_post,
        "ENV_A5_ShrineRepair": build_shrine_repair, "ENV_A5_HuanhaiRepair": build_huanhai_repair}


# ====================================================================== §3.1 人物：已有街坊改 1945 服装
# 从已有配置派生（同 rupu_a5_cast._from），不新增骨骼；带 SOCKET_Hand_R/L、SOCKET_Back、FX_Hit、FX_HitHead。
NPC = {
    "NPC_TownWoman_1945": C5._from("NPC_TownWoman", top="M_A5V_TW_Top", skirt="M_A5V_TW_Skirt", pants="M_A5V_TW_Skirt",
                                   trim="M_A5V_TW_Skirt", hair_mat="M_A5V_TW_Scarf", skin="M_CH_Skin_Dark", cuff=0.92,
                                   brow_tilt=-3, desc="街坊·妇女 1945（中元，夏装）：靛蓝夏布衫、黑裤、蓝布包头，袖口收窄，眉眼比 1941 舒展"),
    "NPC_TownOldMan_1945": C5._from("NPC_TownOldMan", outfit="jacket", top="M_A5V_OM_Top", pants="M_A5V_OM_Pants",
                                    sash="M_A5V_OM_Pants", cuff=0.95, add_extras=["a5_rolled_pants"],
                                    desc="街坊·老汉 1945（中元，夏装）：浅灰短褂、深裤卷脚、白发长须，驼背"),
    "NPC_ClanBoy_1945": C5._from("NPC_ClanBoy", top="M_A5V_CB_Top", pants="M_A5V_CB_Pants", shoe="M_CH_Skin", cuff=0.95,
                                  brow_tilt=2, add_extras=["a5_rolled_pants"],
                                  desc="族中孩童 1945：月白短褂、靛蓝裤卷到膝盖、赤脚"),
    "NPC_ClanElder_Summer": C5._from("NPC_ClanElder", top="M_A5V_EL_Robe", pants="M_A5V_EL_Robe", cuff=0.95,
                                      rm_extras=["magua"], desc="族老夏装（1945 中元）：浅香黄熟罗衫、不罩马褂、念珠"),
}


def build_npc(name):
    """用rupu_char.build_character 按 NPC[name] 的配置生成人物（同 rupu_a5_cast.build_a5_character）。"""
    c = NPC[name]
    rig = C.build_character(name, c)
    h = c["H"]
    J = C.joints(h, c.get("hunch", 0.0), c.get("bulk", 1.0))
    E.add_sockets(rig, J, h)
    return rig


# ====================================================================== 注册
def recipes():
    R = {}
    for n, fn in PROPS.items():                                     # 新做的路线件
        R[n] = ("Props", fn)
    for n, src in ALIAS.items():                                    # 别名：已有模型原样复用
        R[n] = ("Props", (lambda nm=n, s=src: build_alias(nm, "Props", s)))
    for n, fn in ENVS.items():                                      # 1945 光复层场景组
        R[n] = ("Environments", fn)
    for n in NPC:                                                   # 1945 服装人物
        R[n] = ("Characters", (lambda nm=n: build_npc(nm)))
    return R
