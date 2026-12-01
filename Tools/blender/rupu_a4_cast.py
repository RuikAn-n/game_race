"""
《入谱》第四幕「1941 藏谱」· 冬装人物 + 藏谱 / 搜祠 / 寻谱动作
（Blender bpy，程序化；由 build_yongchang.py 统一生成/导出，recipes() 返回 {资产名: (分类, 生成函数)}）

对应 Docs/入谱_第四幕_建模与场景方案_v1.md §3.1（P1 人物变体）、§4.2（P0 18 个动作）、§4.3（P1 其他角色动作）。

约定：
  - 人物沿用 rupu_char.build_character（Humanoid 22 骨，团结标准骨名），从第一幕的配置派生（同脸同高）：
    CH_WangYan_1941_Winter ← CH_WangYan_1941，NPC_ClanElder_Winter ← NPC_ClanElder（= CHR_Elder），
    NPC_A4_JpSearcher_A/B ← NPC_JpSoldier_A/B。全部带 rupu_enemy 的插槽 SOCKET_Hand_R/L、SOCKET_Back、FX_Hit、FX_HitHead；
    手电 / 撬棍 / 登记簿直接用 PROP_JapaneseSearchKit 的子物体挂插槽，不另做。
    族老的手炉是独立子物体 Prop_HandWarmer（骨骼父级 = LeftHand，位置 = 左手插槽），团结里可单独 SetActive。
  - 动作全部是共用骨架 CH_WangYan_1941@<片段>（同第三幕：所有人共用王砚 1941 的 Humanoid 骨架，自动收进
    AC_Humanoid_Locomotion）。前缀：A4_（王砚 P0）、A4E_（族老）、A4J_（日军搜查兵）、A4C_（百姓 / 族人）。
    循环片段名里带 Loop。
  - 姿势写法：每个关键帧给「身体」（髋前屈、下蹲、脊柱、头）+「手的目标点」（脚底原点坐标系，人物面朝 -Y，
    左手 = +X，按 1.75 m 的人），_solved 先按身体量出落地偏移，再用 rupu_a2_anim.reach 把手的握点（= SOCKET_Hand_*）
    送到「落地后」的目标，最后逐帧贴地（同 rupu_act2._grounded，但只量脚 / 小腿顶点，长衫下摆不参与，跪姿膝盖才真正着地）。所以手的目标就是世界里的道具高度：
      书案（ENV_RepairTable 0.82 m）：脚底原点距案前沿 0.25 m（比 ANCHOR_Writer 往前 0.1 m），书心在前方 0.55 m；
      净手盆口 0.8 m、前方 0.45 m；供桌/香案 0.9 m；夹墙松砖中心 0.82 m、前方 0.52 m；
      辘轳摇把转心：右 0.22、前 0.38、高 1.05 m，半径 0.25；匾下沿：站在梯档上（ANCHOR_Climb_Top）时前 0.6、高 1.32 m。
  - 动画事件写在 Data/anim_events.json（A4_EVENTS 是同一份数据，生成 JSON 用）。
  - 材质前缀 M_A4C_*。
"""
import math

import bpy
from mathutils import Matrix, Vector

import rupu_kit as K
import rupu_char as C
import rupu_act2 as A2
import rupu_a2_anim as AN
import rupu_enemy as E

K.PALETTE.update({
    # 王砚冬装：深灰棉长衫、灰褐围巾、袖口墨迹
    "M_A4C_WY_Robe": "#45484a", "M_A4C_WY_Pants": "#2f3133", "M_A4C_WY_Scarf": "#6a5e50", "M_A4C_WY_ScarfDark": "#4e453b",
    "M_A4C_Ink": "#141210", "M_A4C_Quilt": "#3b3e40",
    # 族老冬装：黑褐棉袍 + 黑缎棉马褂、深灰围脖、铜手炉
    "M_A4C_EL_Robe": "#33291f", "M_A4C_EL_Magua": "#1b1a19", "M_A4C_EL_Scarf": "#3c3c3a",
    "M_A4C_Brass": "#8a6a3a", "M_A4C_BrassDark": "#5e4626",
    # 日军搜查兵：白臂章（红字条）、图囊
    "M_A4C_Armband": "#d9d4c6", "M_A4C_ArmbandRed": "#8a2e26", "M_A4C_MapCase": "#4a3524",
})

V = Vector
W = C.W
box, tube, ellipsoid, rings_mesh, _eu = C.box, C.tube, C.ellipsoid, C.rings_mesh, C._eu
_front, _band = A2._front, A2._band


# ====================================================================== 配件钩子
def ex_scarf(S, J, h, c, tw, hipsW):
    """围巾：脖子绕一圈（两层），一头搭在左胸前垂到腹部，一头甩到右肩后。颜色 c["scarf"] / c["scarf2"]。"""
    m1, m2 = c.get("scarf", "M_A4C_WY_Scarf"), c.get("scarf2", "M_A4C_WY_ScarfDark")
    n = J["neck"]
    b = c.get("bulk", 1.0)
    for dz, r, m in ((-0.018, 0.046, m1), (0.0, 0.042, m2)):
        rr = [(n + V((0, 0, (dz - 0.012) * h)), r * h * b, r * 0.92 * h * b), (n + V((0, 0, (dz + 0.012) * h)), r * 0.96 * h * b,
                                                                              r * 0.88 * h * b)]
        S.add(*rings_mesh(rr, seg=10), m, {"Neck": 0.5, "Chest": 0.5})
    # 前垂（左胸）：两节，上节跟胸、下节跟脊柱
    p0 = _front(J, h, c, 0.035 * h, 0.79, 0.012)
    p1 = _front(J, h, c, 0.045 * h, 0.66, 0.012)
    p2 = _front(J, h, c, 0.048 * h, 0.57, 0.012)
    S.add(*box((p0 + p1) / 2, (0.05 * h, 0.012 * h, (p0 - p1).length)), m1, W("Chest"))
    S.add(*box((p1 + p2) / 2, (0.048 * h, 0.012 * h, (p1 - p2).length)), m1, W("Spine"))
    for k in range(3):     # 流苏
        S.add(*box(p2 + V(((k - 1) * 0.015 * h, 0, -0.015 * h)), (0.006 * h, 0.006 * h, 0.022 * h)), m2, W("Spine"))
    # 后甩（右肩后）
    cy = J["chest"].y + 0.07 * h * b
    S.add(*box((-0.05 * h, cy, 0.74 * h), (0.05 * h, 0.012 * h, 0.13 * h), rot=_eu(0, 12, 0)), m1, W("Chest"))


def ex_ink_cuffs(S, J, h, c, tw, hipsW):
    """袖口沾墨：右袖口一圈深色 + 前臂内侧两块墨点；左袖口一小块。"""
    cuff = c.get("cuff", 1.0)
    b = c.get("bulk", 1.0)
    a = J["wristR"] + V((0.026 * h, 0, 0))
    e = J["wristR"] + V((-0.004 * h, 0, 0))
    S.add(*tube(a, e, 0.0245 * h * cuff * b, 0.0245 * h * cuff * b, seg=8), "M_A4C_Ink", W("RightLowerArm"))
    for dx, dz in ((0.05, 0.0), (0.085, 0.006)):
        S.add(*box(J["wristR"] + V((dx * h, -0.024 * h * b, dz * h)), (0.022 * h, 0.004 * h, 0.014 * h)), "M_A4C_Ink",
              W("RightLowerArm"))
    S.add(*box(J["wristL"] + V((-0.015 * h, -0.025 * h * b, -0.004 * h)), (0.02 * h, 0.004 * h, 0.016 * h)), "M_A4C_Ink",
          W("LeftLowerArm"))


def ex_quilted(S, J, h, c, tw, hipsW):
    """棉袍绗线：前襟几道横向深色缝线（看得出是夹棉的）。"""
    for z in (0.56, 0.62, 0.68, 0.74):
        for x in (-0.05, 0.05):
            S.add(*box(_front(J, h, c, x * h, z, 0.003), (0.05 * h, 0.003 * h, 0.004 * h)), "M_A4C_Quilt", tw)


def ex_winter_magua(S, J, h, c, tw, hipsW):
    """族老冬装：棉马褂（比第一幕的马褂更厚、立领），罩在棉袍外，到胯，袖到肘；对襟盘扣。"""
    bk = c.get("bulk", 1.0) * 1.1
    rings = []
    for z, rxx, ryy in ((0.44 * h, 0.108, 0.078), (0.56 * h, 0.095, 0.069), (0.64 * h, 0.101, 0.071),
                        (0.72 * h, 0.113, 0.073), (J["chest_t"].z - 0.002 * h, 0.12, 0.067)):
        rings.append((V((0, C.spine_y(J, z), z)), rxx * h * bk, ryy * h * bk))
    S.add(*rings_mesh(rings, seg=10, cap0=False), "M_A4C_EL_Magua", tw)
    for s_, side in (("L", "Left"), ("R", "Right")):
        sg = 1 if s_ == "L" else -1
        S.add(*tube(J["arm" + s_] + V((sg * 0.01 * h, 0, 0)), J["elbow" + s_], 0.041 * h * bk, 0.036 * h * bk),
              "M_A4C_EL_Magua", W(side + "UpperArm"))
    for k in range(4):
        z = 0.5 * h + k * 0.07 * h
        S.add(*box((0, C.spine_y(J, z) - 0.077 * h * bk, z), (0.016 * h, 0.006 * h, 0.008 * h)), "M_CH_Tag", tw)


def ex_armband(S, J, h, c, tw, hipsW):
    """搜查兵：左上臂白臂章（中间一道红条）。"""
    a = J["armL"] + V((0.06 * h, 0, 0))
    b = J["armL"] + V((0.1 * h, 0, 0))
    S.add(*tube(a, b, 0.036 * h * c.get("bulk", 1.0), 0.034 * h * c.get("bulk", 1.0), seg=8), "M_A4C_Armband", W("LeftUpperArm"))
    S.add(*tube(a + V((0.016 * h, 0, 0)), a + V((0.024 * h, 0, 0)), 0.037 * h * c.get("bulk", 1.0), 0.037 * h * c.get("bulk", 1.0),
                seg=8), "M_A4C_ArmbandRed", W("LeftUpperArm"))


def ex_map_case(S, J, h, c, tw, hipsW):
    """图囊：右胯一只扁皮囊（装登记簿 / 封条），斜带过左肩。"""
    S.add(*box((-0.11 * h, -0.02 * h, 0.44 * h), (0.02 * h, 0.12 * h, 0.1 * h)), "M_A4C_MapCase", hipsW)
    S.add(*box((-0.115 * h, -0.02 * h, 0.5 * h), (0.022 * h, 0.122 * h, 0.012 * h)), "M_CH_JA_Leather", hipsW)
    _band(S, J, h, c, (0.08 * h, 0.81), (-0.1 * h, 0.5), 0.014, "M_CH_JA_Leather", n=4)


C.EXTRA_HOOKS.update({"a4_scarf": ex_scarf, "a4_ink_cuffs": ex_ink_cuffs, "a4_quilted": ex_quilted,
                      "a4_winter_magua": ex_winter_magua, "a4_armband": ex_armband, "a4_map_case": ex_map_case})


# ====================================================================== 人物配置
def _from(base, **kw):
    src = dict(C.CAST[base])
    ex = kw.pop("add_extras", [])
    rm = kw.pop("rm_extras", [])
    src.update(kw)
    src["extras"] = [e for e in src.get("extras", []) if e not in rm] + ex
    return src


A4_CAST = {
    "CH_WangYan_1941_Winter": _from("CH_WangYan_1941", top="M_A4C_WY_Robe", pants="M_A4C_WY_Pants", bulk=1.05, cuff=1.12,
                                    add_extras=["a4_quilted", "a4_scarf", "a4_ink_cuffs"],
                                    desc="王砚 1941 冬装：同脸同高；深灰夹棉长衫（前襟绗线）、灰褐围巾（左胸前垂一头）、右袖口沾墨、"
                                         "仍斜挎相机包"),
    "NPC_ClanElder_Winter": _from("NPC_ClanElder", top="M_A4C_EL_Robe", pants="M_A4C_EL_Robe", bulk=1.0, cuff=1.15,
                                  scarf="M_A4C_EL_Scarf", scarf2="M_A4C_EL_Magua",
                                  rm_extras=["magua"], add_extras=["a4_winter_magua", "a4_scarf"],
                                  desc="族老 1941 冬装（CHR_Elder_Winter）：同脸同高；黑褐棉袍外罩黑缎棉马褂、深灰围脖、念珠；"
                                       "铜手炉 Prop_HandWarmer 挂左手（独立子物体，可隐藏）"),
    "NPC_A4_JpSearcher_A": _from("NPC_JpSoldier_A", hair="field_cap", hair_mat="M_CH_JA_Khaki", add_extras=["a4_armband"],
                                 desc="日军搜查兵 A（NPC_A4_JapaneseSearcher_A）：步枪兵变体，战斗帽、左臂白臂章、三八式斜背；"
                                      "右手持手电（PROP_JapaneseSearchKit/Flashlight 挂 SOCKET_Hand_R）"),
    "NPC_A4_JpSearcher_B": _from("NPC_JpSoldier_B", add_extras=["a4_armband", "a4_map_case"],
                                 desc="日军搜查兵 B（NPC_A4_JapaneseSearcher_B）：搜捕兵变体，护颈战斗帽、白臂章、右胯图囊；"
                                      "撬棍 Crowbar 挂 SOCKET_Hand_R、登记簿 Ledger 挂 SOCKET_Hand_L（都取自 PROP_JapaneseSearchKit）"),
}


def _hand_warmer(rig, J, h):
    """铜手炉：扁圆炉身 + 镂空盖（格线）+ 提梁，原点 = 左手插槽，骨骼父级 LeftHand。T 姿势下手心朝下，炉子托在手心下方。"""
    mb = K.MB()
    mb.cyl(0, 0, -0.085, -0.03, 0.065, "M_A4C_Brass", seg=12, r_top=0.07)
    mb.cyl(0, 0, -0.03, -0.022, 0.07, "M_A4C_BrassDark", seg=12)
    for x in (-0.03, 0.0, 0.03):
        mb.box(x - 0.004, -0.06, -0.022, x + 0.004, 0.06, -0.018, "M_A4C_BrassDark")
    for sx in (-1, 1):
        mb.box(sx * 0.066, -0.006, -0.03, sx * 0.07, 0.006, 0.0, "M_A4C_BrassDark")
    mb.box(-0.07, -0.006, -0.004, 0.07, 0.006, 0.004, "M_A4C_BrassDark")
    ob = mb.to_object("Prop_HandWarmer", uv_scale=0.3)
    pos, _ = E.socket_rest(J, h, "L")
    ob.location = (0, 0, 0)
    ob.parent = rig
    ob.parent_type = "BONE"
    ob.parent_bone = "LeftHand"
    bpy.context.view_layer.update()
    ob.matrix_world = Matrix.Translation(pos)
    return ob


def build_a4_character(name):
    c = A4_CAST[name]
    rig = C.build_character(name, c)
    h = c["H"]
    J = C.joints(h, c.get("hunch", 0.0), c.get("bulk", 1.0))
    E.add_sockets(rig, J, h)
    if name == "NPC_ClanElder_Winter":
        _hand_warmer(rig, J, h)
    return rig


# ====================================================================== 动作
_X, _Y, _Z = AN._X, AN._Y, AN._Z
P_, LG = AN.P_, AN.LG
I3 = Matrix.Identity(3)
ARM_BONES = ("LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand")

# 道具 / 场景高度（脚底原点坐标系，面朝 -Y，左 = +X）
DZ = 0.85            # 书案面 0.826 + 掌厚：手掌平按在案上
DY = -0.55           # 书心
PD = (1, 0, 0)       # 右手掌心朝下、手指朝前时的虎口方向（左手取反）


def body(hips=0.0, sq=0.0, sp=0.0, ch=0.0, hd=0.0, nk=0.0, tw=0.0, side=0.0, legs=None, **arms):
    """身体：hips 髋前屈（腿自动反转保持竖直）、sq 下蹲（大腿前抬度，脚放平）、sp/ch 脊柱/胸前倾、hd 低头、
    nk 转头（+ 向左）、tw 上身扭转（+ 向左）、side 上身侧倾；legs(P) 自定义腿（覆盖 sq）。其余同 rupu_char._pose 的手臂参数。"""
    P = P_(**arms)
    P["Hips"] = _X(hips)
    P["Spine"] = _X(sp) @ _Z(tw) @ _Y(side)
    P["Chest"] = _X(ch)
    P["Neck"] = _Z(nk)
    P["Head"] = _X(hd)
    if legs is not None:
        legs(P, hips)
    else:
        s = sq * 1.8
        LG(P, sq + hips, s, sq - s)
    return P


def lunge(ft=24, fs=32, bt=-12, front="Left"):
    """给 body(legs=...) 用的弓步：先按髋竖直解 AN.lunge，再把两条大腿反转髋前屈角，脚仍放平。"""
    def f(P, hp):
        AN.lunge(P, ft, fs, bt, front)
        for s in ("Left", "Right"):
            P[s + "UpperLeg"] = _X(-hp) @ P[s + "UpperLeg"]
    return f


def k(f, P, R=None, L=None):
    """一个关键帧：R/L = (目标点, 虎口方向 或 None[, q0])；目标点也可以是 ("@", 骨名, 偏移) 表示贴着某根骨。"""
    hands = {}
    for s, v in (("R", R), ("L", L)):
        if v is not None:
            hands[s] = v
    return (f, P, hands)


def _rig_mesh():
    rigs = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if not rigs:
        return None, None
    rig = rigs[-1]
    return rig, next((o for o in rig.children if o.type == "MESH"), None)


CONTACT = ("LeftFoot", "RightFoot", "LeftToes", "RightToes", "LeftLowerLeg", "RightLowerLeg")
_CIDX = {}


def _contact_idx(mesh):
    """只算脚 / 小腿（含膝盖）的顶点：长衫下摆跪地时会被大腿带进地里，不能拿它落地（否则跪姿膝盖悬空 0.3 m）。"""
    key = mesh.name_full
    if key not in _CIDX:
        names = {g.index: g.name for g in mesh.vertex_groups}
        idx = []
        for v in mesh.data.vertices:
            if v.groups:
                g = max(v.groups, key=lambda e: e.weight)
                if names.get(g.group) in CONTACT and g.weight > 0.5:
                    idx.append(v.index)
        _CIDX[key] = idx
    return _CIDX[key]


def _measure(rig, mesh, P, up=0.0, arms=True):
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
    for b, R in P.items():
        if arms or b not in ARM_BONES:
            C.set_rot(rig, b, R)
    rig.pose.bones["Hips"].location = (0, up, 0)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    me = ev.to_mesh()
    idx = _contact_idx(mesh)
    mz = min((mesh.matrix_world @ me.vertices[i].co).z for i in idx)
    ev.to_mesh_clear()
    for pb in rig.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
    return mz


def _lowest(rig, mesh, P):
    """只摆身体（两臂 T 姿势）量脚 / 小腿的最低点：= 落地后整体下沉的量。"""
    return _measure(rig, mesh, P, arms=False)


def _grounded(fn):
    """同 rupu_act2._grounded，但只用脚 / 小腿顶点落地（长衫下摆允许贴地、略穿地）。"""
    def wrapped():
        total, keys = fn()
        rig, mesh = _rig_mesh()
        if mesh is None:
            return total, keys
        return total, [(f, P, round(up - _measure(rig, mesh, P, up), 4)) for f, P, up in keys]
    return wrapped


REACH_ERR = []      # (片段, 帧, 手, 误差 m)


def _solved(name, fn):
    def wrapped():
        T, keys = fn()
        rig, mesh = _rig_mesh()
        out = []
        for f, P, hands in keys:
            P = dict(P)
            for b in AN.FILL:
                P.setdefault(b, I3)
            mz = _lowest(rig, mesh, P) if mesh is not None else 0.0
            for s, spec in hands.items():
                t, th = spec[0], spec[1]
                q0 = spec[2] if len(spec) > 2 else (60, 0, 60, 0, 0)
                if isinstance(t, tuple) and t and t[0] == "@":
                    tgt = AN.at_bone(P, t[1], t[2])
                else:
                    tgt = (t[0], t[1], t[2] + mz)
                AN.reach(P, s, tgt, th, q0)
                g, _ = AN.grip(P, s)
                err = (g - V(tgt)).length
                if err > 0.03:
                    REACH_ERR.append((name, f, s, round(err, 3)))
                    print(f"[a4 reach] {name} f{f} {s} 误差 {err:.3f} m")
            out.append((f, P, 0.0))
        return T, out
    return wrapped


def _mir(p):
    return (-p[0], p[1], p[2])


def both(x, y, z, thR=None, thL=None):
    """左右对称的两手目标（x 为左手）。"""
    return dict(R=((-x, y, z), thR), L=((x, y, z), thL))


# ---------------------------------------------------------------- 书案上常用的身体
def lean(d=0.0, **kw):
    """俯身在书案前（髋前屈 18°、微屈膝、低头看案面）。"""
    a = dict(hips=18 + d, sq=6, sp=10 + d * 0.5, ch=4, hd=26)
    a.update(kw)
    return body(**a)


def rest_hands(xr=-0.2, xl=0.2, y=-0.42):
    return dict(R=((xr, y, DZ), PD), L=((xl, y, DZ), (-1, 0, 0)))


# ====================================================================== 王砚 P0（§4.2，18 个）
def g_wash_hands():
    """A1 净手：俯身双手入盆（盆口 0.8 m、前 0.45 m）→ 搓手 → 再掬水 → 抬手甩水 → 左手取架上布巾（左前 1.0 m）→ 擦干。"""
    dn = lambda z: dict(R=((-0.07, -0.45, z), PD), L=((0.07, -0.45, z), (-1, 0, 0)))
    return 60, [k(0, body()),
                k(10, body(hips=22, sq=8, sp=10, hd=28), **dn(0.79)),
                k(18, body(hips=18, sq=6, sp=8, hd=26), R=((-0.025, -0.42, 0.84), (0, 0, 1)), L=((0.03, -0.43, 0.82), (0, 0, 1))),
                k(24, body(hips=18, sq=6, sp=8, hd=26), R=((-0.03, -0.44, 0.82), (0, 0, 1)), L=((0.025, -0.41, 0.85), (0, 0, 1))),
                k(30, body(hips=22, sq=8, sp=10, hd=28), **dn(0.78)),
                k(38, body(hips=10, sq=4, sp=6, hd=20), R=((-0.1, -0.38, 0.97), PD), L=((0.1, -0.38, 0.97), (-1, 0, 0))),
                k(44, body(hips=6, sp=4, hd=10, nk=30), R=((-0.1, -0.35, 0.97), PD), L=((0.3, -0.36, 1.0), (0, 0, 1))),
                k(50, body(hips=4, hd=18), R=((-0.03, -0.3, 1.02), (0, 0, 1)), L=((0.02, -0.29, 1.0), (0, 0, 1))),
                k(55, body(hips=4, hd=18), R=((0.0, -0.29, 0.99), (0, 0, 1)), L=((-0.01, -0.3, 1.03), (0, 0, 1))),
                k(60, body())]


def g_light_incense():
    """A2 点香：左手从左前香筒取香（第 8 帧）→ 送到右前烛火（第 18 帧点着）→ 摇灭明火 → 双手持香举到额前 → 插进香炉（第 40 帧）。
    香案面 0.9 m：香筒左 0.25 前 0.42，烛火右 0.12 前 0.4 高 1.1，香炉在正前 0.5 m。"""
    return 48, [k(0, body()),
                k(8, body(hips=10, hd=18, nk=18), L=((0.25, -0.42, 0.98), (0, 0, 1))),
                k(16, body(hips=8, hd=14, nk=-12), L=((-0.08, -0.4, 1.08), (-0.6, -0.5, 0.6)), R=((-0.16, -0.36, 1.03), (0, 0, 1))),
                k(22, body(hips=8, hd=14, nk=-12), L=((-0.08, -0.4, 1.09), (-0.6, -0.5, 0.6)), R=((-0.16, -0.36, 1.04), (0, 0, 1))),
                k(28, body(hd=8), L=((0.02, -0.34, 1.22), (0, -0.3, 1)), R=((-0.14, -0.18, 0.98), (0, 0, 1))),
                k(34, body(sp=10, hd=12), L=((0.02, -0.28, 1.36), (0, 0, 1)), R=((-0.02, -0.28, 1.34), (0, 0, 1))),
                k(40, body(hips=14, sp=4, hd=22), L=((0.02, -0.5, 1.04), (0, 0, 1)), R=((-0.02, -0.5, 1.02), (0, 0, 1))),
                k(48, body())]


def g_take_book():
    """A4 请谱：俯身双手掌心朝上托到谱底（供桌面 0.9 m、前 0.5 m，第 12 帧）→ 平举起 → 收到胸前托住（停在末帧）。"""
    up = lambda x, y, z: dict(R=((-x, y, z), (-1, 0, 0)), L=((x, y, z), (1, 0, 0)))
    return 36, [k(0, body()),
                k(10, body(hips=20, sq=6, sp=6, hd=24), **up(0.12, -0.5, 0.93)),
                k(14, body(hips=20, sq=6, sp=6, hd=24), **up(0.12, -0.5, 0.94)),
                k(22, body(hips=8, sp=2, hd=18), **up(0.12, -0.42, 1.02)),
                k(36, body(hd=16), **up(0.12, -0.3, 1.08))]


def g_open_book():
    """A5 展谱：双手按谱（第 8 帧）→ 左手掀书衣左沿、翻到右边（线装书书脊在右，第 20 帧过顶）→ 左手取左侧铜压尺（第 30 帧）→
    压在谱页上沿（第 36 帧）→ 两手按案。"""
    return 40, [k(0, body()),
                k(8, lean(), R=((-0.1, -0.5, DZ), PD), L=((0.1, -0.5, DZ), (-1, 0, 0))),
                k(14, lean(), R=((-0.22, -0.46, DZ), PD), L=((0.13, -0.53, 0.88), (0, 0, 1))),
                k(20, lean(nk=-6), R=((-0.26, -0.44, DZ), PD), L=((0.0, -0.55, 1.0), (0, 0, 1))),
                k(26, lean(nk=-10), R=((-0.3, -0.42, DZ), PD), L=((-0.15, -0.55, 0.87), (1, 0, 0))),
                k(30, lean(nk=14), R=((-0.2, -0.44, DZ), PD), L=((0.36, -0.44, 0.86), (-1, 0, 0))),
                k(36, lean(), R=((-0.2, -0.44, DZ), PD), L=((0.12, -0.64, 0.86), (-1, 0, 0))),
                k(40, lean(), **rest_hands())]


def g_turn_page():
    """A6/B1 翻页：左手捏起左边一页（第 7 帧）→ 弧线翻过（第 14 帧过顶）→ 放到右边（第 21 帧）→ 回按案。"""
    return 30, [k(0, lean(), **rest_hands()),
                k(7, lean(), R=((-0.24, -0.42, DZ), PD), L=((0.15, -0.56, 0.865), (0, -0.5, 1))),
                k(14, lean(nk=-4), R=((-0.3, -0.4, DZ), PD), L=((0.0, -0.56, 0.98), (0, 0, 1))),
                k(21, lean(nk=-8), R=((-0.32, -0.4, DZ), PD), L=((-0.15, -0.56, 0.865), (1, 0, 0))),
                k(30, lean(), **rest_hands())]


def g_inspect_page_loop():
    """B2 辨墨（循环 60 帧）：俯得更低，右手持放大镜在页面上方 10 cm 慢慢移，左手按页，头跟着镜子偏。"""
    def kk(f, x, y, z, nk, sd):
        return k(f, lean(d=6, hd=32, nk=nk, side=sd), R=((x, y, z), (0, 0, 1)), L=((0.17, -0.5, DZ), (-1, 0, 0)))
    return 60, [kk(0, -0.04, -0.55, 0.96, 0, 0), kk(15, 0.02, -0.6, 0.95, 6, 3), kk(30, 0.05, -0.52, 0.97, 8, 5),
                kk(45, -0.06, -0.58, 0.95, -4, -2), kk(60, -0.04, -0.55, 0.96, 0, 0)]


def g_brush_paste():
    """B3 补纸：右手到右侧浆糊碗蘸浆（第 6 帧）→ 在破页上刷三下 → 放回刷子（第 32 帧）→ 左手从左侧纸摞取补纸（第 38 帧）→
    贴到破口（第 44 帧）。碗在右 0.35 前 0.42，纸摞在左 0.32 前 0.45。"""
    br = lambda x, y, z: ((x, y, z), (0, 0, 1))
    Ld = ((0.2, -0.44, DZ), (-1, 0, 0))
    Rd = ((-0.26, -0.42, DZ), PD)
    return 48, [k(0, lean(), **rest_hands()),
                k(6, lean(nk=-14), R=br(-0.35, -0.42, 0.9), L=Ld),
                k(12, lean(), R=br(-0.18, -0.52, 0.96), L=Ld),
                k(16, lean(d=3), R=br(-0.06, -0.6, 0.87), L=Ld),
                k(22, lean(d=3), R=br(0.06, -0.56, 0.87), L=Ld),
                k(28, lean(d=3), R=br(-0.04, -0.5, 0.87), L=Ld),
                k(32, lean(nk=-14), R=br(-0.35, -0.42, 0.9), L=Ld),
                k(38, lean(nk=14), R=Rd, L=((0.33, -0.45, 0.86), (-1, 0, 0))),
                k(44, lean(d=3), R=Rd, L=((0.03, -0.57, 0.865), (-1, 0, 0))),
                k(48, lean(), **rest_hands())]


def g_press_page():
    """B4 压平：双手端起左侧压书板（第 8 帧）→ 移到谱页上方 → 放下（第 22 帧）→ 两掌往下压（第 28 帧）→ 回按案。"""
    return 36, [k(0, lean(), **rest_hands()),
                k(8, lean(nk=16), R=((0.2, -0.48, 0.87), PD), L=((0.46, -0.48, 0.87), (-1, 0, 0))),
                k(16, lean(), R=((-0.12, -0.55, 0.94), PD), L=((0.15, -0.55, 0.94), (-1, 0, 0))),
                k(22, lean(d=2), R=((-0.12, -0.56, 0.875), PD), L=((0.15, -0.56, 0.875), (-1, 0, 0))),
                k(28, lean(d=8, hd=20), R=((-0.12, -0.56, 0.865), PD), L=((0.15, -0.56, 0.865), (-1, 0, 0))),
                k(36, lean(), **rest_hands())]


def g_stitch_book():
    """B5 缝线（四眼线装，书脊在右 x=-0.1）：左手按书；右手锥子打两眼（第 10、20 帧）→ 针穿第 1 眼、往右上抽线（第 34 帧）→
    第 2 眼（第 48 帧）→ 第 3 眼（第 58 帧）→ 两手在书脊处打结（第 64 帧）→ 回按案。"""
    Lp = ((0.08, -0.55, DZ), (-1, 0, 0))
    up = lambda x, y, z: ((x, y, z), (0, 0, 1))
    pull = lambda y: ((-0.34, y, 1.1), (-0.5, 0, 0.8))
    return 72, [k(0, lean(), **rest_hands()),
                k(6, lean(nk=-6), R=up(-0.1, -0.47, 0.98), L=Lp),
                k(10, lean(d=4, nk=-6), R=up(-0.1, -0.47, 0.88), L=Lp),
                k(16, lean(nk=-6), R=up(-0.1, -0.55, 0.98), L=Lp),
                k(20, lean(d=4, nk=-6), R=up(-0.1, -0.55, 0.88), L=Lp),
                k(28, lean(d=3, nk=-6), R=up(-0.1, -0.47, 0.875), L=Lp),
                k(34, lean(nk=-14), R=pull(-0.42), L=Lp),
                k(42, lean(d=3, nk=-6), R=up(-0.1, -0.55, 0.875), L=Lp),
                k(48, lean(nk=-14), R=pull(-0.45), L=Lp),
                k(54, lean(d=3, nk=-6), R=up(-0.1, -0.63, 0.875), L=Lp),
                k(58, lean(nk=-14), R=pull(-0.48), L=Lp),
                k(64, lean(d=2, nk=-8), R=up(-0.14, -0.47, 0.92), L=((-0.05, -0.47, 0.92), (0, 0, 1))),
                k(68, lean(d=2, nk=-8), R=up(-0.22, -0.45, 0.93), L=((0.02, -0.45, 0.93), (0, 0, 1))),
                k(72, lean(), **rest_hands())]


def g_write_title_loop():
    """B6 题签（循环 60 帧）：左手按书衣，右手竖握毛笔从签条上端往下一笔一笔写（签条在书衣左上，竖排），写完提笔回到上端。"""
    Lp = ((0.15, -0.5, DZ), (-1, 0, 0))
    br = lambda y, z: ((0.0, y, z), (0, 0, 1))
    return 60, [k(0, lean(hd=30), R=br(-0.64, 0.875), L=Lp),
                k(10, lean(hd=30), R=br(-0.61, 0.872), L=Lp),
                k(15, lean(hd=30), R=br(-0.59, 0.895), L=Lp),
                k(25, lean(hd=30), R=br(-0.56, 0.872), L=Lp),
                k(35, lean(hd=30), R=br(-0.52, 0.872), L=Lp),
                k(45, lean(hd=28), R=br(-0.56, 0.94), L=Lp),
                k(60, lean(hd=30), R=br(-0.64, 0.875), L=Lp)]


def g_seal():
    """B7 钤印：右手取右侧宗族印（第 8 帧）→ 在前方印泥盒蘸泥 → 左手按住页边、印对准骑缝 → 用力按下（第 30 帧）→ 直上提起 →
    放回（第 44 帧）。印在右 0.3 前 0.42，印泥在右 0.2 前 0.62。"""
    st = lambda x, y, z: ((x, y, z), (0, 0, 1))
    Lp = ((0.17, -0.55, DZ), (-1, 0, 0))
    Lr = ((0.2, -0.42, DZ), (-1, 0, 0))
    return 48, [k(0, lean(), **rest_hands()),
                k(8, lean(nk=-14), R=st(-0.3, -0.42, 0.88), L=Lr),
                k(14, lean(nk=-6), R=st(-0.2, -0.62, 0.96), L=Lr),
                k(18, lean(d=3, nk=-6), R=st(-0.2, -0.62, 0.88), L=Lr),
                k(24, lean(), R=st(0.02, -0.58, 0.99), L=Lp),
                k(30, lean(d=8, hd=22), R=st(0.02, -0.58, 0.875), L=Lp),
                k(36, lean(d=8, hd=22), R=st(0.02, -0.58, 0.875), L=Lp),
                k(40, lean(), R=st(0.02, -0.58, 1.0), L=Lp),
                k(44, lean(nk=-14), R=st(-0.3, -0.42, 0.88), L=Lr),
                k(48, lean(), **rest_hands())]


def g_wrap_cloth():
    """C2 包油布（樟木匣放在案上，匣顶 1.08 m、匣心前 0.55 m）：双手提起前片翻到匣顶（第 14 帧）→ 左片 → 右片 →
    两手在匣顶收绳（第 38 帧）、往两边一拉系紧（第 42 帧）→ 两手按在匣顶。"""
    return 48, [k(0, body()),
                k(8, lean(), **both(0.06, -0.3, 0.86, PD, (-1, 0, 0))),
                k(14, lean(d=4), **both(0.06, -0.5, 1.12, PD, (-1, 0, 0))),
                k(20, lean(nk=14), R=((-0.06, -0.55, 1.11), PD), L=((0.34, -0.55, 0.88), (0, 0, 1))),
                k(25, lean(d=4), R=((-0.08, -0.52, 1.11), PD), L=((0.05, -0.56, 1.13), (-1, 0, 0))),
                k(29, lean(nk=-14), R=((-0.34, -0.55, 0.88), (0, 0, 1)), L=((0.06, -0.55, 1.11), (-1, 0, 0))),
                k(33, lean(d=4), R=((-0.05, -0.58, 1.13), PD), L=((0.08, -0.52, 1.11), (-1, 0, 0))),
                k(38, lean(d=4), **both(0.03, -0.5, 1.15, (0, 0, 1), (0, 0, 1))),
                k(42, lean(d=2), **both(0.15, -0.48, 1.15, (0, 0, 1), (0, 0, 1))),
                k(48, lean(), **both(0.12, -0.48, 1.11, PD, (-1, 0, 0)))]


def g_pull_brick():
    """D2 抽砖（36 帧，首尾同一个准备姿势，可连续抽 5 块；倒放 = 回砖）：半蹲，两手捏住松砖两侧（砖心高 0.82、前 0.52，第 8 帧）→
    往外一拽（第 14 帧）→ 抽出到胸前 → 转身放到左侧砖堆（左 0.32 前 0.3 高 0.5，第 28 帧）→ 回准备姿势。"""
    ready = lambda: body(hips=14, sq=18, sp=8, hd=8)
    grip = lambda y, z: dict(R=((-0.09, y, z), (0, 0, 1)), L=((0.09, y, z), (0, 0, 1)))
    return 36, [k(0, ready(), **both(0.12, -0.34, 0.92, (0, 0, 1), (0, 0, 1))),
                k(8, body(hips=18, sq=20, sp=10, hd=6), **grip(-0.52, 0.82)),
                k(14, body(hips=8, sq=22, sp=2, hd=4), **grip(-0.46, 0.83)),
                k(20, body(hips=6, sq=18, sp=2, hd=14), **grip(-0.3, 0.86)),
                k(28, body(hips=20, sq=36, sp=16, hd=24, tw=40, nk=20), R=((0.22, -0.32, 0.6), (0, -0.6, 0.8)),
                  L=((0.36, -0.22, 0.6), (0, -0.6, 0.8))),
                k(36, ready(), **both(0.12, -0.34, 0.92, (0, 0, 1), (0, 0, 1)))]


def _rail_y(z):
    """竹梯梯帮在高 z 处的 y：脚踩的那一档（z=0）在脚掌下（前 0.08），梯子靠墙斜放约 21°，越高越靠前（dy/dz = 0.38）。"""
    return -0.08 - 0.38 * z


def g_climb_ladder_loop():
    """F1 上梯（循环 48 帧，原地；团结里按循环把根节点往上 + 往前移两档 ≈ 0.6 m 上、0.23 m 前）：手交替抓高处梯帮、
    脚交替踩档（第 0、24 帧踩实）。梯帮在左右 ±0.22。"""
    def kk(f, hi, lo_z, hi_z, lift):
        a, b = ("Left", "Right") if hi == "L" else ("Right", "Left")

        def legs(P, hp):
            LG(P, 50 * lift + hp, 85 * lift, -25 * lift, a)
            LG(P, 6 * (1 - lift) + hp, 8, -4, b)
        rl = {"L": hi_z if hi == "L" else lo_z, "R": hi_z if hi == "R" else lo_z}
        P = body(hips=16, sp=10, hd=-18, legs=legs)
        return k(f, P, R=((-0.22, _rail_y(rl["R"]), rl["R"]), (0, 0, 1)), L=((0.22, _rail_y(rl["L"]), rl["L"]), (0, 0, 1)))
    return 48, [kk(0, "L", 1.22, 1.62, 1.0), kk(12, "L", 1.32, 1.52, 0.5), kk(24, "R", 1.22, 1.62, 1.0),
                kk(36, "R", 1.32, 1.52, 0.5), kk(48, "L", 1.22, 1.62, 1.0)]


def g_lift_plaque():
    """F2/F4 托匾（站在梯档上，左脚高一档）：两手离开梯帮 → 托住匾下沿（前 0.6、高 1.32，第 10 帧）→ 往上顶、匾下沿绕上沿铰链往外掀（第 18 帧）→
    托住 → 放回（第 38 帧）→ 两手回梯帮。倒放可当「复位」。"""
    def legs(P, hp):
        LG(P, 38 + hp, 62, -24, "Left")
        LG(P, hp, 4, -4, "Right")
    st = lambda **kw: body(hips=16, legs=legs, **kw)
    rail = dict(R=((-0.22, _rail_y(1.1), 1.1), (0, 0, 1)), L=((0.22, _rail_y(1.1), 1.1), (0, 0, 1)))
    up = lambda y, z: dict(R=((-0.28, y, z), (-1, 0, 0)), L=((0.28, y, z), (1, 0, 0)))
    return 48, [k(0, st(sp=4, hd=-14), **rail),
                k(10, st(sp=8, hd=-24), **up(-0.6, 1.32)),
                k(18, st(sp=2, ch=-4, hd=-30), **up(-0.52, 1.5)),
                k(26, st(sp=0, ch=-4, hd=-32), **up(-0.48, 1.56)),
                k(34, st(sp=6, hd=-26), **up(-0.58, 1.36)),
                k(38, st(sp=8, hd=-24), **up(-0.6, 1.32)),
                k(48, st(sp=4, hd=-14), **rail)]


def g_lower_bucket_loop():
    """E3 放谱下井（循环 60 帧，一圈）：右手握辘轳摇把慢慢摇（转心右 0.22、前 0.38、高 1.05，半径 0.25），左手攥着往下走的井绳
    （前 0.42、高 0.95）当刹；身子随摇把前后送。"""
    cx, cy, cz, r = -0.22, -0.38, 1.05, 0.25
    out = []
    frames = (0, 8, 15, 23, 30, 38, 45, 53, 60)
    for i, f in enumerate(frames):
        th = 2 * math.pi * i / 8
        y = cy - r * math.sin(th)
        z = cz + r * math.cos(th)
        fwd = -math.sin(th)
        P = body(hips=10 + 8 * fwd, sq=8, sp=6 + 6 * fwd, hd=18, nk=-12, tw=-8 * fwd)
        out.append(k(f, P, R=((cx, y, z), (1, 0, 0)), L=((0.06, -0.42, 0.95), (0, 0, 1))))
    out[-1] = (60, out[0][1], out[0][2])
    return 60, out


def g_search_rubble_loop():
    """H1 翻瓦（循环 48 帧）：深蹲，双手扒起地上瓦片（前 0.5 高 0.15，第 0 帧）→ 抬起 → 扔到右后（第 16 帧）→ 双手抓断梁一头
    （左前，第 24 帧）→ 抬起较劲（第 32 帧）→ 挪到左边放下（第 40 帧）。"""
    sqb = lambda **kw: body(**dict(dict(hips=45, sq=60, sp=30, ch=15, hd=10), **kw))
    return 48, [k(0, sqb(), **both(0.08, -0.5, 0.15, (0, 0, 1), (0, 0, 1))),
                k(8, sqb(hips=25, sp=10, hd=14), **both(0.08, -0.4, 0.5, (0, 0, 1), (0, 0, 1))),
                k(16, sqb(sp=8, tw=-28, nk=-20), R=((-0.42, -0.2, 0.42), (0, 0, 1)), L=((-0.26, -0.3, 0.45), (0, 0, 1))),
                k(24, sqb(tw=14, nk=10), R=((0.04, -0.52, 0.13), (1, 0, 0)), L=((0.2, -0.5, 0.13), (-1, 0, 0))),
                k(32, sqb(hips=20, sq=50, sp=8, hd=10, tw=10, nk=8), R=((0.04, -0.44, 0.56), (1, 0, 0)), L=((0.2, -0.42, 0.56), (-1, 0, 0))),
                k(40, sqb(sp=10, tw=30, nk=24), R=((0.28, -0.3, 0.36), (1, 0, 0)), L=((0.44, -0.2, 0.36), (-1, 0, 0))),
                k(48, sqb(), **both(0.08, -0.5, 0.15, (0, 0, 1), (0, 0, 1)))]


def _kneel_legs(P, hp):
    """右膝着地的单膝跪：左脚在前踩实（大腿平、小腿竖），右膝跪地、右小腿向后平放。"""
    LG(P, 84 + hp, 88, 4, "Left")
    LG(P, hp, 92, 60, "Right")


def g_pick_page():
    """H2 拾页：右膝跪下，两手掌心朝上从两侧托到地上散页下面（前 0.55、离地 5 cm，第 12 帧）→ 平托起 → 跪直、托在胸前（停在末帧）。"""
    kn = lambda **kw: body(legs=_kneel_legs, **kw)
    up = lambda x, y, z: dict(R=((-x, y, z), (-1, 0, 0)), L=((x, y, z), (1, 0, 0)))
    return 30, [k(0, body()),
                k(10, kn(hips=50, sp=35, ch=10, hd=10), **up(0.07, -0.55, 0.06)),
                k(14, kn(hips=50, sp=35, ch=10, hd=10), **up(0.07, -0.55, 0.08)),
                k(22, kn(hips=8, sp=8, hd=20), **up(0.08, -0.36, 0.6)),
                k(30, kn(hips=0, sp=2, hd=22), **up(0.08, -0.3, 0.82))]


# ====================================================================== 族老 P1（§4.3，5 个）
def g_elder_hold_lamp_loop():
    """族老持灯（循环 48 帧）：右手提油灯在胸前（灯座高 1.0），左手拢在灯焰旁挡风，头慢慢左右看。"""
    def kk(f, nk, d):
        return k(f, body(sp=4, hd=8, nk=nk), R=((-0.1, -0.3, 1.0 + d), (0, 0, 1)), L=((-0.04, -0.32, 1.24 + d), (0, 0, 1)))
    return 48, [kk(0, 14, 0.0), kk(16, -10, 0.01), kk(32, 4, -0.005), kk(48, 14, 0.0)]


def g_elder_flip_ledger():
    """族老翻簿：双手捧簿到胸前（第 10 帧）→ 右手翻过一页（第 24 帧）→ 再翻一页（第 34 帧）→ 低头看。"""
    def hold(f, flip=None, d=0.0):
        return k(f, body(sp=6, hd=20), L=((0.13, -0.32, 1.1 - d), (0, -0.3, 1)),
                 R=(flip or (-0.13, -0.32, 1.1 + d), (0, -0.3, 1)))
    return 48, [k(0, body()), hold(10), hold(18, (0.08, -0.34, 1.13)), hold(24, (-0.04, -0.37, 1.19)), hold(28),
                hold(31, (0.06, -0.34, 1.13)), hold(34, (-0.04, -0.37, 1.18)), hold(38), hold(48, None, 0.005)]


def g_elder_seal():
    """族老盖印（书案前）：俯身、右手提印对准（第 8 帧）→ 按下（第 16 帧）→ 停 → 提起 → 直身。"""
    st = lambda y, z: ((0.0, y, z), (0, 0, 1))
    Lp = ((0.16, -0.52, DZ), (-1, 0, 0))
    return 40, [k(0, body()), k(8, lean(), R=st(-0.55, 1.0), L=Lp), k(16, lean(d=8, hd=22), R=st(-0.55, 0.875), L=Lp),
                k(24, lean(d=8, hd=22), R=st(-0.55, 0.875), L=Lp), k(30, lean(), R=st(-0.55, 1.0), L=Lp), k(40, body())]


def g_elder_point_hide():
    """族老指藏点：转头看左前下方，右手抬起横过身前指向那里（第 12 帧）、点两下，收手背到身后。"""
    pt = lambda d: body(sp=4, hd=14, nk=24, R=(62 + d, -24), RF=6, L=(10, 8), LF=30)
    return 40, [k(0, body()), k(12, pt(0)), k(18, pt(-6)), k(24, pt(0)), k(30, pt(-5)),
                k(40, body(hd=6, R=(-24, -10), RF=60, L=(-20, -10), LF=60))]


def g_elder_close_door():
    """G2 掩门：双手推门扇往外合上（门在前 0.45，第 18 帧合拢）→ 右手从右侧取门闩 → 架到门上 → 落闩（第 38 帧）。"""
    return 48, [k(0, body()),
                k(8, body(hips=6, hd=4), **both(0.2, -0.46, 1.12, (0, 0, 1), (0, 0, 1))),
                k(18, body(hips=14, sp=8, hd=2, legs=lunge(22, 30, -12)),
                  **both(0.2, -0.58, 1.12, (0, 0, 1), (0, 0, 1))),
                k(26, body(hips=8, nk=-28, tw=-14), R=((-0.38, -0.3, 1.0), (1, 0, 0)), L=((0.12, -0.5, 1.12), (0, 0, 1))),
                k(33, body(hips=6, hd=-4), R=((-0.2, -0.48, 1.18), (1, 0, 0)), L=((0.2, -0.48, 1.18), (-1, 0, 0))),
                k(38, body(hips=8, hd=0), R=((-0.2, -0.48, 1.1), (1, 0, 0)), L=((0.2, -0.48, 1.1), (-1, 0, 0))),
                k(48, body())]


# ====================================================================== 日军搜查兵 P1（§4.3，8 个）
def _turn(p, deg):
    a = math.radians(deg)
    return (p[0] * math.cos(a) - p[1] * math.sin(a), p[0] * math.sin(a) + p[1] * math.cos(a), p[2])


FL = (0, 0, 1)       # 手电：竖握（虎口朝上），灯头朝指节方向


def g_jp_enter_door():
    """日军进门：右手猛推门（门在前 0.55、手高 1.25，第 12 帧）→ 迈步跨进门槛（第 20、28 帧落脚）→ 站定、举手电照屋里。"""
    return 40, [k(0, body()),
                k(6, body(sp=-4, hd=-2), R=((-0.14, -0.3, 1.25), (0, 0, 1))),
                k(12, body(hips=10, sp=10, legs=lunge(26, 32, -16)), R=((-0.12, -0.6, 1.28), (0, 0, 1))),
                k(20, body(hips=4, sp=4, legs=lunge(30, 50, -10, "Right")),
                  R=((-0.18, -0.4, 1.2), FL)),
                k(28, body(hips=2, legs=lunge(14, 20, -8)), R=((-0.16, -0.42, 1.3), FL)),
                k(40, body(hd=-2, nk=10), R=((-0.15, -0.45, 1.32), FL), L=((0.12, -0.08, 0.95), (0, 0, 1)))]


def g_jp_flash_sweep_loop():
    """日军手电扫照（循环 48 帧）：右手平举手电（高 1.32），上身带着手电左右扫 ±28°，左手搭在腰带上。"""
    def kk(f, a):
        return k(f, body(tw=a * 0.6, nk=a * 0.4, hd=4), R=(_turn((-0.14, -0.46, 1.32), a), FL),
                 L=(_turn((0.13, -0.06, 0.95), a * 0.6), (0, 0, 1)))
    return 48, [kk(0, 0), kk(12, 28), kk(24, 0), kk(36, -28), kk(48, 0)]


def g_jp_flip_book():
    """日军翻谱：右手从桌上（0.88、前 0.5）抓起谱册（第 8 帧）→ 双手在胸前乱翻两页（第 22、28 帧）→ 往右下一甩扔掉（第 38 帧）。"""
    hold = lambda f, rf=None: k(f, body(sp=4, hd=18), L=((0.12, -0.32, 1.15), (0, -0.3, 1)),
                                R=(rf or (-0.12, -0.32, 1.15), (0, -0.3, 1)))
    return 48, [k(0, body()),
                k(8, body(hips=16, sq=6, hd=22), R=((-0.05, -0.5, 0.9), PD)),
                hold(16), hold(22, (0.06, -0.36, 1.22)), hold(25), hold(28, (0.04, -0.37, 1.22)),
                k(34, body(sp=2, hd=10, tw=10), R=((-0.05, -0.36, 1.32), (0, 0, 1)), L=((0.14, -0.2, 1.05), (0, 0, 1))),
                k(38, body(hips=8, sp=6, hd=16, tw=-24), R=((-0.45, -0.42, 0.95), PD), L=((0.14, -0.2, 1.0), (0, 0, 1))),
                k(48, body())]


def g_jp_flip_table():
    """日军掀桌：半蹲两手抄到桌沿底下（桌面 0.78、前 0.45、两手间 0.6，第 8 帧）→ 猛起掀翻（第 18 帧）→ 往前一推（第 26 帧桌倒）。"""
    up = lambda y, z: dict(R=((-0.3, y, z), (-1, 0, 0)), L=((0.3, y, z), (1, 0, 0)))
    return 36, [k(0, body()),
                k(8, body(hips=20, sq=26, sp=10, hd=10), **up(-0.45, 0.76)),
                k(18, body(hips=2, sq=6, sp=-6, hd=-4), **up(-0.52, 1.25)),
                k(26, body(hips=14, sp=10, legs=lunge(26, 34, -14)),
                  **dict(R=((-0.28, -0.72, 1.3), (0, 0, 1)), L=((0.28, -0.72, 1.3), (0, 0, 1)))),
                k(36, body())]


def g_jp_listen_wall_loop():
    """日军贴墙听（循环 48 帧，墙在前 0.35）：上身前倾、头右转把左耳贴墙，左掌按墙；右手指节敲两下（第 12、20 帧）再静听。"""
    base = lambda: body(hips=12, sp=10, hd=6, nk=-70, side=-8)
    Lw = ((0.14, -0.38, 1.42), (0, 0, 1))
    kn = lambda z, y=-0.37: ((-0.08, y, z), (0, 0, 1))
    return 48, [k(0, base(), R=kn(1.18, -0.3), L=Lw), k(9, base(), R=kn(1.2, -0.3), L=Lw), k(12, base(), R=kn(1.2), L=Lw),
                k(16, base(), R=kn(1.21, -0.31), L=Lw), k(20, base(), R=kn(1.2), L=Lw), k(28, base(), R=kn(1.18, -0.3), L=Lw),
                k(48, base(), R=kn(1.18, -0.3), L=Lw)]


def g_jp_paste_seal():
    """日军贴封条：两手捏封条两端举到胸前（第 8 帧）→ 斜按到门上（门在前 0.48，第 16 帧）→ 右手从左往右抹平 → 拍一下（第 28 帧）。"""
    return 40, [k(0, body()),
                k(8, body(hd=6), R=((-0.2, -0.3, 1.32), (0, 0, 1)), L=((0.2, -0.3, 1.32), (0, 0, 1))),
                k(16, body(hips=6, sp=4), R=((-0.3, -0.48, 1.25), (0, 0, 1)), L=((0.3, -0.48, 1.52), (0, 0, 1))),
                k(22, body(hips=6, sp=4), R=((0.05, -0.48, 1.42), PD), L=((0.3, -0.48, 1.52), (0, 0, 1))),
                k(28, body(hips=8, sp=6), R=((0.0, -0.49, 1.38), (0, 0, 1)), L=((0.2, -0.3, 1.2), (0, 0, 1))),
                k(40, body())]


def g_jp_look_up_plaque():
    """日军抬头看匾：停步、仰头（第 12 帧），右手把手电举高往上照，盯着看（停在末帧，头微动）。"""
    up = lambda f, nk: k(f, body(sp=-6, ch=-6, hd=-34, nk=nk), R=((-0.14, -0.38, 1.5), (0, 0.3, 1)))
    return 48, [k(0, body()), up(12, 0), up(24, 8), up(36, -6), up(48, 0)]


def g_jp_leave():
    """日军离开：回头冲屋里一摆手（第 10 帧）→ 转身（第 20 帧转过 90°、第 30 帧 160°，各落一步）→ 背过身站定（转满 180°）。
    转身烘在髋旋转里：片段结束后脚本把物体转 180° 并切回待机。"""
    def tn(deg, lg=None):
        P = body(legs=lg)
        P["Hips"] = _Z(deg) @ P["Hips"]
        return P
    return 40, [k(0, body()),
                k(10, body(nk=-36, tw=-10), R=((-0.38, -0.25, 1.3), (0, 0, 1))),
                k(20, tn(90, lunge(20, 30, -10)), R=None),
                k(30, tn(160, lunge(18, 26, -8, "Right"))),
                k(40, tn(180))]


# ====================================================================== 百姓 / 族人 P1（§4.3，4 个）
def g_civ_panic_loop():
    """惊慌（循环 32 帧）：两手捂到嘴边，身子往后缩，头在门口和身后之间来回看。"""
    def kk(f, nk, sp):
        return k(f, body(sp=sp, hd=4, nk=nk, legs=lunge(10, 16, -8)),
                 R=((-0.04, -0.2, 1.48), (0.3, 0, 1)), L=((0.05, -0.19, 1.5), (-0.3, 0, 1)))
    return 32, [kk(0, 20, -6), kk(8, -24, -10), kk(16, 10, -4), kk(24, -16, -8), kk(32, 20, -6)]


def g_civ_hide_loop():
    """躲藏（循环 48 帧）：躲在桌 / 箱后深蹲（遮挡物顶高 0.85、在前 0.4），左手扒着遮挡物上沿，过一会儿探头往外看再缩回。"""
    def kk(f, sq, hd, nk):
        return k(f, body(hips=10, sq=sq, sp=20, hd=hd, nk=nk), L=((0.1, -0.4, 0.84), (-1, 0, 0)),
                 R=((-0.06, -0.24, 0.62), (0, 0, 1)))
    return 48, [kk(0, 56, 24, 0), kk(14, 46, -8, 16), kk(28, 46, -10, 22), kk(36, 56, 24, 0), kk(48, 56, 24, 0)]


def g_civ_hug_chest_loop():
    """抱谱匣（循环 48 帧）：谱匣（宽 0.4 深 0.3 高 0.25）紧抱在胸前，两手从两边扣住匣子，缩肩低头前后轻轻摇。"""
    def kk(f, sp, sw):
        return k(f, body(sp=sp, ch=6, hd=24, side=sw, hips=4), R=((-0.2, -0.24, 1.08), (0, -0.4, 1)),
                 L=((0.2, -0.24, 1.08), (0, -0.4, 1)))
    return 48, [kk(0, 8, 0), kk(12, 13, 3), kk(24, 8, 0), kk(36, 13, -3), kk(48, 8, 0)]


def g_civ_cry_loop():
    """哭（循环 48 帧）：站着，右手背捂住眼睛、左手抱着右肘，肩膀一抽一抽、头低下去。"""
    def kk(f, ch, hd):
        return k(f, body(sp=8, ch=ch, hd=hd), R=(("@", "Head", (-0.01, -0.17, 0.07)), (1, 0, 0.3)),
                 L=(("@", "RightLowerArm", (-0.02, 0.0, -0.05)), (0, 0, 1)))
    return 48, [kk(0, 4, 18), kk(8, 10, 24), kk(16, 4, 18), kk(24, 10, 24), kk(36, 4, 20), kk(48, 4, 18)]


# ====================================================================== 注册表
A4_ANIM = {
    # 王砚 P0（§4.2）
    "A4_WashHands": g_wash_hands, "A4_LightIncense": g_light_incense, "A4_TakeBook": g_take_book, "A4_OpenBook": g_open_book,
    "A4_TurnPage": g_turn_page, "A4_InspectPageLoop": g_inspect_page_loop, "A4_BrushPaste": g_brush_paste,
    "A4_PressPage": g_press_page, "A4_StitchBook": g_stitch_book, "A4_WriteTitleLoop": g_write_title_loop, "A4_Seal": g_seal,
    "A4_WrapCloth": g_wrap_cloth, "A4_PullBrick": g_pull_brick, "A4_ClimbLadderLoop": g_climb_ladder_loop,
    "A4_LiftPlaque": g_lift_plaque, "A4_LowerBucketLoop": g_lower_bucket_loop, "A4_SearchRubbleLoop": g_search_rubble_loop,
    "A4_PickPage": g_pick_page,
    # 族老 P1
    "A4E_HoldLampLoop": g_elder_hold_lamp_loop, "A4E_FlipLedger": g_elder_flip_ledger, "A4E_Seal": g_elder_seal,
    "A4E_PointHide": g_elder_point_hide, "A4E_CloseDoor": g_elder_close_door,
    # 日军搜查兵 P1
    "A4J_EnterDoor": g_jp_enter_door, "A4J_FlashSweepLoop": g_jp_flash_sweep_loop, "A4J_FlipBook": g_jp_flip_book,
    "A4J_FlipTable": g_jp_flip_table, "A4J_ListenWallLoop": g_jp_listen_wall_loop, "A4J_PasteSeal": g_jp_paste_seal,
    "A4J_LookUpPlaque": g_jp_look_up_plaque, "A4J_Leave": g_jp_leave,
    # 百姓 / 族人 P1
    "A4C_PanicLoop": g_civ_panic_loop, "A4C_HideLoop": g_civ_hide_loop, "A4C_HugChestLoop": g_civ_hug_chest_loop,
    "A4C_CryLoop": g_civ_cry_loop,
}

# 动画事件（帧号 24 fps）。新事件名 Stamp / PageTurn / Stitch / Tie / Knock 需要在 RupuAnimEventRelay 里加同名方法。
A4_EVENTS = {
    "A4_WashHands": [("Splash", 12), ("Splash", 30), ("Grab", 44)],
    "A4_LightIncense": [("Grab", 8), ("Ignite", 18), ("Plant", 40)],
    "A4_TakeBook": [("Grab", 12)],
    "A4_OpenBook": [("PageTurn", 20), ("Grab", 30), ("Plant", 36)],
    "A4_TurnPage": [("PageTurn", 14)],
    "A4_InspectPageLoop": [],
    "A4_BrushPaste": [("Grab", 6), ("Plant", 32), ("Grab", 38), ("Plant", 44)],
    "A4_PressPage": [("Grab", 8), ("Plant", 22), ("PryEffort", 28)],
    "A4_StitchBook": [("Stitch", 10), ("Stitch", 20), ("Stitch", 34), ("Stitch", 48), ("Stitch", 58), ("Tie", 66)],
    "A4_WriteTitleLoop": [],
    "A4_Seal": [("Grab", 8), ("Stamp", 30), ("Plant", 44)],
    "A4_WrapCloth": [("Grab", 8), ("Tie", 42)],
    "A4_PullBrick": [("Grab", 8), ("PryEffort", 14), ("Plant", 28)],
    "A4_ClimbLadderLoop": [("Footstep", 0), ("Footstep", 24)],
    "A4_LiftPlaque": [("Grab", 10), ("PryEffort", 18), ("Plant", 38)],
    "A4_LowerBucketLoop": [],
    "A4_SearchRubbleLoop": [("Grab", 0), ("Plant", 16), ("Grab", 24), ("PryEffort", 32), ("Plant", 40)],
    "A4_PickPage": [("Grab", 12)],
    "A4E_HoldLampLoop": [],
    "A4E_FlipLedger": [("PageTurn", 24), ("PageTurn", 34)],
    "A4E_Seal": [("Stamp", 16)],
    "A4E_PointHide": [],
    "A4E_CloseDoor": [("Plant", 18), ("Plant", 38)],
    "A4J_EnterDoor": [("PryEffort", 12), ("Footstep", 20), ("Footstep", 28)],
    "A4J_FlashSweepLoop": [],
    "A4J_FlipBook": [("Grab", 8), ("PageTurn", 22), ("PageTurn", 28), ("Plant", 38)],
    "A4J_FlipTable": [("Grab", 8), ("PryEffort", 18), ("Plant", 26)],
    "A4J_ListenWallLoop": [("Knock", 12), ("Knock", 20)],
    "A4J_PasteSeal": [("Plant", 16), ("Plant", 28)],
    "A4J_LookUpPlaque": [],
    "A4J_Leave": [("Footstep", 20), ("Footstep", 30)],
    "A4C_PanicLoop": [],
    "A4C_HideLoop": [],
    "A4C_HugChestLoop": [],
    "A4C_CryLoop": [],
}

C.GESTURE_HOOKS.update({n: _grounded(_solved(n, fn)) for n, fn in A4_ANIM.items()})


# ====================================================================== 注册
def recipes():
    R = {}
    for n in A4_CAST:
        R[n] = ("Characters", (lambda nm=n: build_a4_character(nm)))
    for g in A4_ANIM:
        R[f"CH_WangYan_1941@{g}"] = ("Characters", (lambda gg=g: C.build_gesture(gg)))
    return R
