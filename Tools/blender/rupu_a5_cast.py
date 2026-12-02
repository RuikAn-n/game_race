"""
《入谱》第五幕「1945 修谱与巡游」· 小人物 + 修谱 / 路祭 / 旗阵 / 巡游动作
（Blender bpy，程序化；由 build_yongchang.py 统一生成/导出，recipes() 返回 {资产名: (分类, 生成函数)}）

依据：
  Docs/入谱_第五幕_建模与场景方案_v1.md §3.1（NPC_ParadeCrowd_G/H、CH_WangYan_1945_Rain）、§4.2（王砚 P0 12 个动作）、
    §4.3（王秉之 4 个、群众 8 个；不为群众单做骨骼，A—H 共用 locomotion）
  Docs/入谱_第五幕_文化场景与人物细化_v1.md §3（小人物谱）、§7.2（人物 P1 6 个）、§7.3（动作 P1 12 个）；
    §7.2 说「阿良、香火伯、阿琴、小石头可用已有 NPC 改装」，这里一并改装出来（加老船工），都是已有配置派生，不新增骨骼。

约定（同 rupu_a4_cast）：
  - 人物用 rupu_char.build_character（Humanoid 22 骨，团结标准骨名），从已有配置派生（_from），全部带 rupu_enemy 插槽
    SOCKET_Hand_R/L、SOCKET_Back、FX_Hit、FX_HitHead，手持件（鼓槌、灯、旗、秤、碗）挂手部插槽即可。
  - 动作全部是共用骨架 CH_WangYan_1941@<片段>（自动收进 AC_Humanoid_Locomotion）。前缀：A5_（王砚 P0 + 文化 P1）、
    A5E_（王秉之）、A5C_（群众）。方案表里循环但名字不带 Loop 的四个（A5_InspectPage / WriteName / WriteColophon /
    CarryGenealogy）在 Data/anim_events.json 里写 loop=true。
  - 姿势写法、手目标坐标系同 rupu_a4_cast（脚底原点，人物面朝 -Y，左手 = +X，按 1.75 m；_solved 解手、_grounded 落地）。
    道具高度：修谱长案 ENV_RepairTable 案面 0.826（手按 0.85），站位离案沿 0.25 m，谱心在前 0.55 m；谱匣（樟木匣 0.34 × 0.26 × 0.12）
    放案上时匣顶 0.95；旗案（旗台上）面 0.82；香案 / 供桌 0.86—0.9；河埠平台比水面高 0.3 m；坐凳 0.42 m。
  - 动画事件写在 Data/anim_events.json（A5_EVENTS 是同一份数据）。材质前缀 M_A5N_*。
"""
import math

import bpy
from mathutils import Matrix, Quaternion, Vector

import rupu_kit as K
import rupu_char as C
import rupu_act2 as A2
import rupu_a2_anim as AN
import rupu_enemy as E
import rupu_act45 as A45
import rupu_a4_cast as A4C

K.PALETTE.update({
    "M_A5N_LA_Ao": "#56606c", "M_A5N_LA_Skirt": "#2a2a2c", "M_A5N_LA_Scarf": "#1e1c1b",          # 林阿婆：灰蓝大襟衫、黑头巾
    "M_A5N_XM_Coat": "#8a7a5a", "M_A5N_XM_Pants": "#4a4436", "M_A5N_PaperRed": "#b8402e",         # 小满：大一码的旧短褂
    "M_A5N_CS_Coat": "#5a5a50", "M_A5N_CS_Pants": "#3a3832", "M_A5N_CS_Apron": "#6a5a44",          # 陈师傅
    "M_A5N_ZS_Coat": "#34405a", "M_A5N_ZS_Pants": "#2a2e36",                                       # 周水：靛蓝布衫
    "M_A5N_AX_Coat": "#6a5e4e", "M_A5N_AX_Scarf": "#46546a", "M_A5N_AX_Apron": "#8a8070",          # 阿秀：粗布围裙、蓝布包头
    "M_A5N_AK_Coat": "#4e4c46", "M_A5N_AK_Hat": "#3a332c",                                         # 阿坤：旧毡帽
    "M_A5N_AL_Student": "#2c3038", "M_A5N_Button": "#8a7a50", "M_A5N_RopeMark": "#6a3a30",         # 阿良：旧学生装、手腕绳痕
    "M_A5N_XH_Robe": "#6e6c66", "M_A5N_Ash": "#9a958a",                                            # 香火伯：灰袍、袖口香灰
    "M_A5N_AQ_Qipao": "#46587a", "M_A5N_Notebook": "#d8ccb2",                                      # 阿琴：蓝布旗袍
    "M_A5N_ST_Pants": "#4a5a6a", "M_A5N_ST_Dudou": "#a8402e", "M_A5N_ST_Shoe": "#4a3a2c",          # 小石头：肚兜
    "M_A5N_OB_Coat": "#4a4a42",                                                                    # 老船工
    "M_A5N_PG_Ao": "#6a6458", "M_A5N_PH_Coat": "#a85a58", "M_A5N_PH_Pants": "#3a4450",            # 群众 G 老妇 / H 女童
})

V = Vector
W = C.W
box, tube, ellipsoid, rings_mesh, _eu = C.box, C.tube, C.ellipsoid, C.rings_mesh, C._eu
_front = A2._front


# ====================================================================== 配件钩子
def ex_rolled_pants(S, J, h, c, tw, hipsW):
    """裤脚卷到膝盖：膝下一圈卷边（裤色），小腿露肉（肤色套在裤管外）。"""
    skin = c.get("skin", "M_CH_Skin")
    for s, side in (("L", "Left"), ("R", "Right")):
        k, a = J["knee" + s], J["ankle" + s]
        S.add(*tube(k + V((0, 0, -0.01 * h)), k + V((0, 0, 0.025 * h)), 0.042 * h, 0.042 * h, seg=8), c["pants"], W(side + "LowerLeg"))
        S.add(*tube(k + V((0, 0, -0.012 * h)), a + V((0, 0, 0.01 * h)), 0.036 * h, 0.027 * h, seg=8), skin, W(side + "LowerLeg"))


def ex_wrist_marks(S, J, h, c, tw, hipsW):
    """手腕绳痕：两腕各一道暗红勒痕。"""
    for s, side in (("L", "Left"), ("R", "Right")):
        w_, e_ = J["wrist" + s], J["elbow" + s]
        p = w_ + (e_ - w_) * 0.12
        S.add(*tube(p - (e_ - w_).normalized() * 0.006 * h, p + (e_ - w_).normalized() * 0.006 * h, 0.03 * h, 0.03 * h, seg=8),
              "M_A5N_RopeMark", W(side + "LowerArm"))


def ex_student(S, J, h, c, tw, hipsW):
    """学生装：立领一圈 + 前襟五粒铜扣。"""
    n = J["neck"]
    S.add(*rings_mesh([(n + V((0, 0, -0.01 * h)), 0.05 * h, 0.046 * h), (n + V((0, 0, 0.03 * h)), 0.048 * h, 0.044 * h)], seg=10),
          c["top"], {"Neck": 0.4, "Chest": 0.6})
    for k in range(5):
        S.add(*box(_front(J, h, c, 0.0, 0.5 + k * 0.06, 0.012), (0.012 * h, 0.006 * h, 0.012 * h)), "M_A5N_Button", tw)


def ex_pocket_paper(S, J, h, c, tw, hipsW):
    """小满：两侧衣兜里塞满鞭炮纸，露出几角红纸。"""
    for sx in (-1, 1):
        for k in range(3):
            p = V((sx * (0.07 + 0.01 * k) * h, -0.08 * h, (0.46 + 0.012 * k) * h))
            S.add(*box(p, (0.018 * h, 0.006 * h, 0.022 * h), rot=_eu(0, sx * (10 + 15 * k), 0)), "M_A5N_PaperRed", hipsW)


def ex_dudou(S, J, h, c, tw, hipsW):
    """小石头：光膀子穿红肚兜（菱形前片 + 挂脖带）。"""
    p = _front(J, h, c, 0.0, 0.6, 0.006)
    S.add(*box(p, (0.1 * h, 0.006 * h, 0.12 * h), rot=_eu(0, 45, 0)), "M_A5N_ST_Dudou", tw)
    S.add(*box(p + V((0, 0, 0.09 * h)), (0.07 * h, 0.006 * h, 0.06 * h)), "M_A5N_ST_Dudou", tw)


def ex_ash_sleeves(S, J, h, c, tw, hipsW):
    """香火伯：两袖口一圈香灰色。"""
    cuff = c.get("cuff", 1.0)
    for s, side in (("L", "Left"), ("R", "Right")):
        w_, e_ = J["wrist" + s], J["elbow" + s]
        a = w_ + (e_ - w_) * 0.05
        b = w_ + (e_ - w_) * 0.3
        S.add(*tube(a, b, 0.046 * h * cuff, 0.046 * h * cuff, seg=8), "M_A5N_Ash", W(side + "LowerArm"))


def ex_notebook(S, J, h, c, tw, hipsW):
    """阿琴：腰间斜挎小布包，露出一叠纸和一支铅笔。"""
    S.add(*box(V((0.1 * h, -0.05 * h, 0.47 * h)), (0.04 * h, 0.025 * h, 0.05 * h)), "M_A5N_AQ_Qipao", hipsW)
    S.add(*box(V((0.1 * h, -0.055 * h, 0.505 * h)), (0.032 * h, 0.006 * h, 0.03 * h)), "M_A5N_Notebook", hipsW)
    S.add(*box(V((0.115 * h, -0.06 * h, 0.52 * h)), (0.003 * h, 0.003 * h, 0.035 * h)), "M_CH_Tag", hipsW)


def hair_bob(S, J, hc, r, hm, h, cfg):
    """短发齐耳（女学生）：短发 + 两侧垂到下颌的发片 + 齐刘海。"""
    C.hair_short(S, hc, r, hm, h)
    for sx in (-1, 1):
        S.add(*box(hc + V((sx * r[0] * 0.92, r[1] * 0.1, -r[2] * 0.25)), (0.016 * h, r[1] * 1.3, r[2] * 0.95)), hm, W("Head"))
    S.add(*box(hc + V((0, -r[1] * 0.86, r[2] * 0.55)), (r[0] * 1.5, 0.012 * h, r[2] * 0.35)), hm, W("Head"))


C.EXTRA_HOOKS.update({"a5_rolled_pants": ex_rolled_pants, "a5_wrist_marks": ex_wrist_marks, "a5_student": ex_student,
                      "a5_pocket_paper": ex_pocket_paper, "a5_dudou": ex_dudou, "a5_ash_sleeves": ex_ash_sleeves,
                      "a5_notebook": ex_notebook})
C.HAIR_HOOKS.update({"a5_bob": hair_bob})


# ====================================================================== 人物配置
def _from(base, **kw):
    src = dict(C.CAST[base] if base in C.CAST else A45.A45_CAST[base])
    ex = kw.pop("add_extras", [])
    rm = kw.pop("rm_extras", [])
    src.update(kw)
    src["extras"] = [e for e in src.get("extras", []) if e not in rm] + ex
    return src


A5_CAST = {
    # ---- 人物 P1（文化细化 §7.2，6 个）
    "NPC_A5_LinApo": _from("NPC_ClanGranny", H=1.52, top="M_A5N_LA_Ao", skirt="M_A5N_LA_Skirt", pants="M_A5N_LA_Skirt",
                           trim="M_A5N_LA_Skirt", hair="headscarf", hair_mat="M_A5N_LA_Scarf", hunch=0.95, brow_tilt=-14,
                           desc="林阿婆 72：灰蓝大襟衫、黑裙、黑头巾，背驼、手抖、眼睛还亮（儿子 1942 年被抓夫没回来）"),
    "NPC_A5_Xiaoman": _from("NPC_ClanBoy", H=1.25, head=1.28, top="M_A5N_XM_Coat", pants="M_A5N_XM_Pants", shoe="M_CH_Skin",
                            bulk=1.12, cuff=1.4, brow_tilt=-4, add_extras=["a5_pocket_paper", "a2_patches"],
                            desc="小满 9 岁孤儿：大一码的旧短褂（袖子盖过手背）、补丁、赤脚，两侧衣兜塞满鞭炮纸"),
    "NPC_A5_ChenShifu": _from("NPC_ClanUncle", H=1.70, top="M_A5N_CS_Coat", pants="M_A5N_CS_Pants", sash="M_A5N_CS_Pants",
                              hair="short", hair_mat="M_CH_Hair_Grey", brow="M_CH_Hair_Grey", skin="M_CH_Skin_Dark",
                              brow_tilt=6, cuff=1.25, apron="M_A5N_CS_Apron", add_extras=["apron", "a2_carpenter", "a2_sleeves"],
                              desc="陈师傅 50 木匠：旧围裙、袖套，背插曲尺、胯挂墨斗、耳朵夹铅笔（右手少一截小指：贴图表现）"),
    "NPC_A5_ZhouShui": _from("NPC_ClanGirl", H=1.60, head=1.0, top="M_A5N_ZS_Coat", pants="M_A5N_ZS_Pants", hair="back_bun",
                             ribbon=None, skin="M_CH_Skin_Dark", bulk=0.92, cuff=1.25, brow_tilt=-2,
                             add_extras=["a5_rolled_pants"], desc="周水 35 船娘：靛蓝布衫、裤脚卷到膝盖、低髻，手臂晒黑"),
    "NPC_A5_Axiu": _from("NPC_ClanGirl", H=1.58, head=1.0, top="M_A5N_AX_Coat", pants="M_A5N_ZS_Pants", hair="headscarf",
                         hair_mat="M_A5N_AX_Scarf", ribbon=None, skin="M_CH_Skin_Dark", bulk=0.9, cuff=1.3, brow_tilt=-6,
                         apron="M_A5N_AX_Apron", add_extras=["apron", "a2_sleeves"],
                         desc="阿秀 28 盐工 / 寡妇：粗布衫 + 粗布围裙、袖套、蓝布包头，手臂晒黑"),
    "NPC_A5_Akun": _from("NPC_ClanUncle", H=1.66, top="M_A5N_AK_Coat", pants="M_A5N_CS_Pants", hair_mat="M_A5N_AK_Hat",
                         skin="M_CH_Skin_Old", brow="M_CH_Hair_Grey", beard="short_grey", hunch=0.5, brow_tilt=-4,
                         desc="阿坤 65 老鼓手：旧毡帽、灰短褂、灰短须，背微驼（鼓槌用 PROP_DrumGong/Drumstick_L/R 挂手）"),
    # ---- 「其余可用已有 NPC 改装」（文化细化 §7.2）
    "NPC_A5_Aliang": _from("NPC_ClanShao", H=1.72, top="M_A5N_AL_Student", pants="M_A5N_AL_Student", sash="M_A5N_AL_Student",
                           wrap=None, bulk=0.86, brow_tilt=4, rm_extras=["torch"], add_extras=["a5_student", "a5_wrist_marks"],
                           desc="阿良 22 返乡青年：瘦，旧学生装（立领、铜扣），手腕两道绳痕"),
    "NPC_A5_Xianghuo": _from("NPC_ClanElder", H=1.64, top="M_A5N_XH_Robe", pants="M_A5N_XH_Robe", hair="short",
                             hair_mat="M_CH_Hair_White", brow="M_CH_Hair_White", hunch=0.5, cuff=1.25,
                             rm_extras=["magua", "beads"], add_extras=["a5_ash_sleeves"],
                             desc="香火伯 60 庙祝：灰袍、袖口一圈香灰、白短发短须，走路慢"),
    "NPC_A5_Aqin": _from("NPC_ClanGirl", H=1.56, head=1.04, outfit="robe", top="M_A5N_AQ_Qipao", skirt="M_A5N_AQ_Qipao",
                         pants="M_A5N_AQ_Qipao", hair="a5_bob", ribbon=None, hem=0.12, bulk=0.88,
                         add_extras=["a5_notebook"], desc="阿琴 16 女学生：蓝布旗袍、齐耳短发，腰间小布包里一叠纸和铅笔"),
    "NPC_A5_Shitou": _from("NPC_ClanBoy", H=1.12, head=1.32, top="M_CH_Skin", pants="M_A5N_ST_Pants", shoe="M_A5N_ST_Shoe",
                           hair=None, bulk=0.95, add_extras=["a5_dudou"], desc="小石头 7 岁：光头、红肚兜、拖着破鞋"),
    "NPC_A5_OldBoatman": _from("NPC_TownOldMan", H=1.62, outfit="jacket", top="M_A5N_OB_Coat", pants="M_A5N_CS_Pants",
                               sash="M_A5N_CS_Pants", hair="a2_douli", hunch=1.1, skin="M_CH_Skin_Dark",
                               add_extras=["a2_suoyi"], desc="老船工 60（周水的公公）：蓑衣、斗笠、驼背，手里攥着旧船钉"),
    # ---- 方案 §3.1 P1 变体
    "NPC_ParadeCrowd_G": _from("NPC_ParadeCrowd_E", H=1.52, top="M_A5N_PG_Ao", skirt="M_A5C_PC_E_Skirt", hair="back_bun",
                               hair_mat="M_CH_Hair_White", skin="M_CH_Skin_Old", brow="M_CH_Hair_White", hunch=0.8,
                               rm_extras=["A45_hair_flower"], desc="巡游·老妇（G）：灰褐袄黑裙、白发低髻、背驼（观礼 / 跪拜）"),
    "NPC_ParadeCrowd_H": _from("NPC_ParadeCrowd_F", H=1.15, head=1.3, top="M_A5N_PH_Coat", pants="M_A5N_PH_Pants", hair="braid",
                               ribbon="M_A5C_Flower", desc="巡游·女童（H）：6 岁，旧红袄蓝裤、一根小辫扎红绳（提小灯）"),
    "CH_WangYan_1945_Rain": _from("CH_WangYan_1945", hair="a2_douli", add_extras=["a2_suoyi"],
                                  desc="王砚 1945 雨戏变体（可选）：同 CH_WangYan_1945，加斗笠、短蓑衣"),
}


def build_a5_character(name):
    c = A5_CAST[name]
    rig = C.build_character(name, c)
    h = c["H"]
    J = C.joints(h, c.get("hunch", 0.0), c.get("bulk", 1.0))
    E.add_sockets(rig, J, h)
    return rig


# ====================================================================== 动作
_X, _Y, _Z = AN._X, AN._Y, AN._Z
P_, LG = AN.P_, AN.LG
body, k, lean, both, rest_hands, lunge = A4C.body, A4C.k, A4C.lean, A4C.both, A4C.rest_hands, A4C.lunge
DZ, PD = A4C.DZ, A4C.PD
UP = (0, 0, 1)
CASE_Z = 0.95          # 案上谱匣顶


def _sit(P, hp):
    """坐在 0.42 m 的凳上：两条大腿水平、小腿竖直、脚放平。"""
    LG(P, 88 + hp, 88, 0)


def _kneel2(P, hp):
    """双膝跪：大腿竖直、小腿向后平放、脚背贴地。"""
    LG(P, hp, 92, 60)


def _kneel1(P, hp):
    A4C._kneel_legs(P, hp)


def _walk(t, small=1.0):
    """一个行走相位的腿（只取腿 / 脚），small < 1 是小步（各关节转角按比例缩小）。"""
    P0, _ = C.pose_at(t, "walk")
    out = {}
    for s in ("Left", "Right"):
        for b in ("UpperLeg", "LowerLeg", "Foot"):
            R = P0[s + b]
            if small != 1.0:
                R = Quaternion().slerp(R.to_quaternion(), small).to_matrix()
            out[s + b] = R
    return out


def walk_loop(period, hands, steps=8, small=1.0, **bkw):
    """原地行走循环：腿按 walk 相位，上身 body(**bkw)，hands(t) → dict(R=..., L=...)。"""
    keys = []
    for i in range(steps + 1):
        f = round(i * period / steps)
        t = (f / period) % 1.0
        P = body(**bkw)
        P.update(_walk(t, small))
        keys.append(k(f, P, **hands(t)))
    return period, keys


def at(x, y, z, th=UP):
    return ((x, y, z), th)


# ---------------------------------------------------------------- 王砚 P0（方案 §4.2，12 个）
def g_open_case():
    """A3 开谱匣（36 帧）：双手指尖扣住匣盖前沿（匣顶 0.95、前 0.43，第 8 帧）→ 往上往后掀开（盖绕后沿翻起，第 20 帧手到前 0.6 高 1.18）→
    双手扶住立起的盖、按到位（第 28 帧）→ 回按案面。"""
    lid = lambda y, z: dict(R=((-0.12, y, z), PD), L=((0.12, y, z), (-1, 0, 0)))
    return 36, [k(0, lean(), **rest_hands()),
                k(8, lean(d=2), **lid(-0.43, CASE_Z + 0.01)),
                k(14, lean(), **lid(-0.47, CASE_Z + 0.12)),
                k(20, lean(d=-4, hd=18), **lid(-0.6, 1.18)),
                k(28, lean(d=-2, hd=20), **lid(-0.66, 1.12)),
                k(36, lean(), **rest_hands())]


def g_inspect_page():
    """A4 验残页 / 对版心（循环 60 帧，不用放大镜）：右手捏起一叶的书口角（第 10 帧）→ 举到眼前迎光看帘纹（第 22—34 帧，头偏）→
    左手比着版心对页码 → 放回（第 48 帧）→ 两手按案。"""
    Lp = ((0.17, -0.5, DZ), (-1, 0, 0))
    return 60, [k(0, lean(), **rest_hands()),
                k(10, lean(nk=-8), R=at(-0.2, -0.5, 0.88, (0, -0.5, 1)), L=Lp),
                k(22, body(hips=6, sp=2, hd=-6, nk=-10), R=((-0.12, -0.36, 1.3), None), L=((0.06, -0.35, 1.28), None)),
                k(34, body(hips=6, sp=2, hd=-4, nk=6), R=((-0.1, -0.36, 1.29), None), L=((0.08, -0.35, 1.29), None)),
                k(48, lean(nk=-6), R=at(-0.18, -0.52, 0.875, (0, -0.5, 1)), L=Lp),
                k(60, lean(), **rest_hands())]


def g_patch_page():
    """A5 补页（60 帧）：右手蘸浆（右 0.35 前 0.42）→ 顺帘纹刷三下 → 左手取补纸（左 0.32 前 0.45）贴到破口 → 右手掌心由中间往外抹平两下。"""
    br = lambda x, y, z: at(x, y, z)
    Ld = ((0.2, -0.44, DZ), (-1, 0, 0))
    Rd = ((-0.26, -0.42, DZ), PD)
    return 60, [k(0, lean(), **rest_hands()),
                k(6, lean(nk=-14), R=br(-0.35, -0.42, 0.9), L=Ld),
                k(12, lean(), R=br(-0.14, -0.54, 0.95), L=Ld),
                k(16, lean(d=3), R=br(-0.08, -0.6, 0.87), L=Ld),
                k(20, lean(d=3), R=br(0.06, -0.6, 0.87), L=Ld),
                k(24, lean(d=3), R=br(-0.06, -0.52, 0.87), L=Ld),
                k(28, lean(d=3), R=br(0.08, -0.52, 0.87), L=Ld),
                k(32, lean(nk=-14), R=br(-0.35, -0.42, 0.9), L=Ld),
                k(38, lean(nk=14), R=Rd, L=((0.33, -0.45, 0.86), (-1, 0, 0))),
                k(44, lean(d=3), R=Rd, L=((0.02, -0.57, 0.865), (-1, 0, 0))),
                k(50, lean(d=5), R=((-0.02, -0.57, 0.862), PD), L=((0.1, -0.5, DZ), (-1, 0, 0))),
                k(55, lean(d=5), R=((-0.14, -0.6, 0.862), PD), L=((0.1, -0.5, DZ), (-1, 0, 0))),
                k(60, lean(), **rest_hands())]


def g_press_page():
    """A5 压平（36 帧）：双手从左侧端起压书板（第 8 帧）→ 盖到谱上（第 18 帧）→ 右手取镇石压左角、左手取镇石压右角（第 24、30 帧）→ 回按案。"""
    return 36, [k(0, lean(), **rest_hands()),
                k(8, lean(nk=16), R=((0.2, -0.48, 0.87), PD), L=((0.46, -0.48, 0.87), (-1, 0, 0))),
                k(18, lean(d=3), R=((-0.12, -0.56, 0.875), PD), L=((0.15, -0.56, 0.875), (-1, 0, 0))),
                k(24, lean(nk=8), R=((0.04, -0.58, 0.9), None), L=((0.15, -0.5, 0.88), (-1, 0, 0))),
                k(30, lean(nk=-8), R=((-0.15, -0.5, 0.88), PD), L=((-0.04, -0.58, 0.9), None)),
                k(36, lean(), **rest_hands())]


def g_stitch_book():
    """A6 四眼缝线（72 帧，书脊在右 x=-0.1）：锥子打四眼（第 6、12、18、24 帧）→ 穿针过第一眼、抽线（第 34 帧）→ 绕书脊再穿两眼
    （第 46、56 帧）→ 两手在书脊处打结、往两边拉紧（第 66 帧，线不打死结）→ 回按案。"""
    Lp = ((0.08, -0.55, DZ), (-1, 0, 0))
    awl = lambda y, d: at(-0.1, y, 0.88 + d)
    pull = lambda y: ((-0.36, y, 1.08), (-0.5, 0, 0.8))
    keys = [k(0, lean(), **rest_hands())]
    for i, y in enumerate((-0.44, -0.5, -0.56, -0.62)):
        keys += [k(3 + 6 * i, lean(nk=-6), R=awl(y, 0.08), L=Lp), k(6 + 6 * i, lean(d=4, nk=-6), R=awl(y, 0.0), L=Lp)]
    keys += [k(30, lean(d=3, nk=-6), R=awl(-0.44, -0.005), L=Lp), k(34, lean(nk=-14), R=pull(-0.42), L=Lp),
             k(42, lean(d=3, nk=-6), R=awl(-0.5, -0.005), L=Lp), k(46, lean(nk=-14), R=pull(-0.46), L=Lp),
             k(52, lean(d=3, nk=-6), R=awl(-0.56, -0.005), L=Lp), k(56, lean(nk=-14), R=pull(-0.5), L=Lp),
             k(62, lean(d=2, nk=-8), R=at(-0.14, -0.47, 0.92), L=((-0.06, -0.47, 0.92), UP)),
             k(66, lean(d=2, nk=-8), R=at(-0.26, -0.45, 0.94), L=((0.04, -0.45, 0.94), UP)),
             k(72, lean(), **rest_hands())]
    return 72, keys


def _brush_column(x0, cols, period, ink=(-0.42, -0.4)):
    """竖排一列列写：每列从上（远）往下（近）写，换列往左（+X）；每写两列回砚台舔一次墨。"""
    Lp = ((0.2, -0.47, DZ), (-1, 0, 0))
    keys = [k(0, lean(hd=30), R=at(x0, -0.61, 0.875), L=Lp)]
    n = len(cols)
    step = period / (n * 2 + 2)
    f = 0.0
    for i, (x, y0, y1) in enumerate(cols):
        f += step
        keys.append(k(round(f), lean(hd=30), R=at(x, y0, 0.874), L=Lp))
        f += step
        keys.append(k(round(f), lean(hd=29, d=1), R=at(x, y1, 0.874), L=Lp))
        if i == n // 2 - 1:
            f += step
            keys.append(k(round(f), lean(nk=-14), R=at(ink[0], ink[1], 0.9), L=Lp))
    keys.append(k(period, lean(hd=30), R=at(x0, -0.61, 0.875), L=Lp))
    keys = sorted({kk[0]: kk for kk in keys}.values(), key=lambda q: q[0])
    return period, keys


def g_write_name():
    """A8—A10 写名字（循环 60 帧）：右页右起竖写（名字 + 注），左手按页；中途回砚台舔墨一次。"""
    return _brush_column(-0.06, [(-0.06, -0.61, -0.49), (-0.04, -0.61, -0.51), (-0.02, -0.6, -0.52)], 60)


def g_write_colophon():
    """A11 写谱跋 / 年款（循环 60 帧）：左页上更多列、往左写，字小，偶尔停笔抬头想（第 30 帧）。"""
    p, keys = _brush_column(0.02, [(0.02, -0.6, -0.48), (0.04, -0.6, -0.48), (0.06, -0.6, -0.5), (0.08, -0.59, -0.51)], 60)
    keys = [kk for kk in keys if kk[0] != 30] + [k(30, lean(hd=10, nk=6), R=at(0.06, -0.5, 0.95), L=((0.2, -0.47, DZ), (-1, 0, 0)))]
    return p, sorted(keys, key=lambda q: q[0])


def g_close_case():
    """A12 收谱入匣（36 帧）：双手托起合好的谱（第 8 帧）→ 放进匣里（第 16 帧）→ 扶住立着的匣盖往前合上（第 26 帧）→ 两掌按住盖顶。"""
    up = lambda x, y, z: dict(R=((-x, y, z), (-1, 0, 0)), L=((x, y, z), (1, 0, 0)))
    lid = lambda y, z: dict(R=((-0.12, y, z), PD), L=((0.12, y, z), (-1, 0, 0)))
    return 36, [k(0, lean(), **rest_hands()),
                k(8, lean(d=2), **up(0.1, -0.5, 0.88)),
                k(16, lean(d=4), **up(0.1, -0.5, 0.86)),
                k(20, lean(d=-2), **lid(-0.66, 1.12)),
                k(26, lean(d=2), **lid(-0.47, CASE_Z + 0.08)),
                k(32, lean(d=6, hd=22), **lid(-0.43, CASE_Z + 0.012)),
                k(36, lean(), **lid(-0.43, CASE_Z + 0.015))]


def g_light_river_lantern():
    """B6 / G2 点河灯（48 帧）：右膝跪在河埠平台上，左手托住河灯（前 0.45、平台上 0.1），右手捏火柴凑到烛心（第 14 帧点着）→
    双手捧灯往前送到平台沿外（前 0.75、平台面下 0.12 = 水面上 0.18，第 30 帧）→ 轻轻一推（第 36 帧）→ 收手合十。"""
    kn = lambda **kw: body(legs=_kneel1, **kw)
    return 48, [k(0, body()),
                k(8, kn(hips=40, sp=30, hd=14), L=((0.05, -0.45, 0.12), (1, 0, 0)), R=at(-0.12, -0.4, 0.2)),
                k(14, kn(hips=42, sp=32, hd=18), L=((0.05, -0.45, 0.12), (1, 0, 0)), R=at(-0.02, -0.45, 0.2)),
                k(22, kn(hips=44, sp=32, hd=16), R=((-0.08, -0.5, 0.1), (-1, 0, 0)), L=((0.08, -0.5, 0.1), (1, 0, 0))),
                k(30, kn(hips=55, sp=36, hd=10), R=((-0.08, -0.62, 0.04), None), L=((0.08, -0.62, 0.04), None)),
                k(36, kn(hips=58, sp=38, hd=10), R=((-0.08, -0.68, 0.03), None), L=((0.08, -0.68, 0.03), None)),
                k(48, kn(hips=12, sp=6, hd=24), R=((-0.02, -0.26, 0.86), None), L=((0.02, -0.26, 0.86), None))]


def g_raise_flag():
    """C4 升旗（48 帧）：站在旗杆前（杆在前 0.75），双手交替拉升旗绳（绳在杆右前、x=-0.08），三把：手从 1.75 拉到 1.1，第 46 帧系绳到杆上的羊角（高 1.2）。"""
    def pull(f, rz, lz, lean_=4):
        return k(f, body(sp=-lean_, hd=-12), R=((-0.06, -0.45, rz), None), L=((-0.02, -0.45, lz), None))
    return 48, [k(0, body()),
                pull(6, 1.65, 1.4), pull(12, 1.15, 1.62), pull(18, 1.6, 1.12),
                pull(24, 1.12, 1.6), pull(30, 1.6, 1.1), pull(36, 1.1, 1.58),
                k(42, body(hips=10, hd=10), R=((-0.1, -0.46, 1.2), None), L=((0.0, -0.46, 1.22), None)),
                k(48, body(hd=-10), R=((-0.1, -0.46, 1.2), None), L=((0.0, -0.46, 1.22), None))]


def g_mend_flag():
    """C2 补残旗（60 帧，旗案面 0.82）：左手按住旗面和补布（前 0.5），右手持针扎下（第 8 帧）→ 从下往上带线、拉出一臂长（第 16 帧）→
    再扎再拉 ×3；第 52 帧低头咬断线头。"""
    Lp = ((0.12, -0.5, 0.85), (-1, 0, 0))
    keys = [k(0, lean(), **rest_hands())]
    for i in range(3):
        f0 = 4 + i * 16
        x = -0.02 + i * 0.03
        keys += [k(f0, lean(d=4, hd=28), R=at(x, -0.52, 0.88), L=Lp),
                 k(f0 + 4, lean(d=5, hd=30), R=at(x, -0.52, 0.85), L=Lp),
                 k(f0 + 12, lean(d=-2, hd=18, nk=-14), R=((-0.32, -0.38, 1.12), (-0.5, 0, 0.8)), L=Lp)]
    keys += [k(54, lean(d=8, hd=36), R=at(-0.04, -0.45, 0.98), L=((0.04, -0.45, 0.98), UP)),
             k(60, lean(), **rest_hands())]
    return 60, keys


def g_carry_genealogy():
    """A2 / E2 / E4 捧谱巡游（循环 48 帧）：谱匣（0.34 宽）平端在胸前，两手托在匣两侧偏下，小步慢走，头微低。"""
    def hands(t):
        bob = 0.008 * math.sin(4 * math.pi * t)
        return dict(R=((-0.19, -0.3, 1.04 + bob), (0, -0.3, 1)), L=((0.19, -0.3, 1.04 + bob), (0, -0.3, 1)))
    return walk_loop(48, hands, steps=8, small=0.7, sp=2, hd=12)


# ---------------------------------------------------------------- 文化 P1（文化细化 §7.3，12 个）
def g_sew_flag():
    """G1 林阿婆坐着缝旗（循环 48 帧）：坐矮凳（0.42），旗布摊在膝上，左手按布，右手持针往下扎、往右上抽线，抽一针歇一下。"""
    sb = lambda **kw: body(legs=_sit, **kw)
    Lp = ((0.08, -0.34, 0.56), (-1, 0, 0))
    return 48, [k(0, sb(hips=14, sp=10, hd=30), R=at(-0.02, -0.38, 0.6), L=Lp),
                k(8, sb(hips=16, sp=12, hd=32), R=at(-0.02, -0.38, 0.57), L=Lp),
                k(20, sb(hips=12, sp=8, hd=24, nk=-10), R=((-0.26, -0.3, 0.82), None), L=Lp),
                k(30, sb(hips=14, sp=10, hd=30), R=at(-0.06, -0.36, 0.62), L=Lp),
                k(40, sb(hips=14, sp=10, hd=30), R=at(-0.04, -0.37, 0.6), L=Lp),
                k(48, sb(hips=14, sp=10, hd=30), R=at(-0.02, -0.38, 0.6), L=Lp)]


def g_saw_wood():
    """G3 陈师傅锯木（循环 32 帧）：弓步，左手按板（凳面 0.62，左前 0.45），右手握锯前推（第 8 帧到前 0.7）→ 拉回（第 16 帧）×2。"""
    st = lambda d: body(hips=20 + d, sq=10, sp=6, hd=26, legs=lunge(16, 24, -8))
    Lp = ((0.16, -0.38, 0.73), None)
    return 32, [k(0, st(0), R=((-0.12, -0.32, 0.74), None), L=Lp),
                k(8, st(6), R=((-0.1, -0.5, 0.73), None), L=Lp),
                k(16, st(0), R=((-0.12, -0.32, 0.74), None), L=Lp),
                k(24, st(6), R=((-0.1, -0.5, 0.73), None), L=Lp),
                k(32, st(0), R=((-0.12, -0.32, 0.74), None), L=Lp)]


def g_carry_beam():
    """G3 抬梁（48 帧）：半蹲两手抓住木马上的梁（高 0.82、前 0.4，第 10 帧）→ 起身抱到肩（第 24 帧）→ 两手托举过头（1.95，第 36 帧）停住。"""
    return 48, [k(0, body()),
                k(10, body(hips=30, sq=30, sp=12, hd=10), **both(0.2, -0.4, 0.84, UP, UP)),
                k(24, body(hips=4, sq=10, hd=-6), **both(0.18, -0.26, 1.38)),
                k(36, body(sp=-6, hd=-20, legs=lunge(14, 18, -8)), **both(0.18, -0.16, 1.88)),
                k(48, body(sp=-6, hd=-22, legs=lunge(14, 18, -8)), **both(0.18, -0.16, 1.89))]


def g_row_boat():
    """G4 周水摇橹（循环 48 帧）：侧身站在船尾，两手握橹柄（右侧、腰高 1.0），身子一推一收，橹柄前后画小圈。"""
    def kk(f, y, z, d):
        return k(f, body(hips=8 + d, sp=4, tw=-20, nk=-10, legs=lunge(16, 22, -10)),
                 R=((-0.32, y, z), (1, 0, 0)), L=((-0.12, y - 0.04, z + 0.04), (1, 0, 0)))
    return 48, [kk(0, -0.2, 1.0, 0), kk(12, -0.42, 0.98, 8), kk(24, -0.5, 1.04, 10), kk(36, -0.28, 1.05, 2), kk(48, -0.2, 1.0, 0)]


def g_weigh_salt():
    """G5 阿秀看秤（48 帧）：左手提秤纽举到 1.4（第 10 帧），右手把秤砣沿杆往外拨（第 18—32 帧），秤杆平了，低头看星（第 38 帧），放下。"""
    Lh = ((0.06, -0.36, 1.4), UP)
    return 48, [k(0, body()),
                k(10, body(hd=-6), R=at(-0.1, -0.36, 1.32), L=Lh),
                k(18, body(hd=-4, nk=-10), R=at(-0.16, -0.38, 1.38, (0, 0, 1)), L=Lh),
                k(32, body(hd=-2, nk=-16), R=at(-0.36, -0.38, 1.38, (0, 0, 1)), L=Lh),
                k(38, body(hd=6, nk=-18, side=-4), R=at(-0.34, -0.36, 1.34), L=Lh),
                k(48, body())]


def g_queue_water():
    """G7 / G13 排队等水（循环 48 帧）：两手捧空碗在腹前，重心左右换，抬头往前看队伍。"""
    def kk(f, sd, nk):
        return k(f, body(side=sd, nk=nk, hd=4), R=((-0.06, -0.26, 0.98), (-1, 0, 0)), L=((0.06, -0.26, 0.98), (1, 0, 0)))
    return 48, [kk(0, 0, 0), kk(12, 3, 10), kk(24, 0, 0), kk(36, -3, -8), kk(48, 0, 0)]


def g_paste_poster():
    """G8 刷标语 / 贴告示（48 帧，墙在前 0.55）：右手刷子在墙上横刷三下（高 1.5—1.8，第 6—22 帧）→ 两手把红纸按上墙（第 32 帧）→
    从中间往两边抹平（第 40 帧）。"""
    wall = -0.52
    br = lambda x, z: ((x, wall, z), (1, 0, 0))
    return 48, [k(0, body()),
                k(6, body(hd=-10), R=br(-0.3, 1.72)), k(12, body(hd=-8, nk=12), R=br(0.1, 1.68)),
                k(17, body(hd=-6), R=br(-0.3, 1.6)), k(22, body(hd=-4, nk=12), R=br(0.1, 1.56)),
                k(32, body(hd=-8), R=((-0.2, wall, 1.68), (0, 0, 1)), L=((0.2, wall, 1.68), (0, 0, 1))),
                k(40, body(hd=-8), R=((-0.36, wall, 1.66), (0, 0, 1)), L=((0.36, wall, 1.66), (0, 0, 1))),
                k(48, body())]


def g_clean_tablet():
    """G9 擦无名牌位（48 帧，案面 0.8、牌心高 1.0、前 0.48）：左手扶牌顶（1.16），右手拿布绕小圈擦牌面两圈（第 8—40 帧），吹一口灰（第 42 帧）。"""
    Lp = ((0.05, -0.48, 1.16), UP)
    ring = [k(8 + 4 * i, lean(d=-8, hd=20), R=at(-0.03 + 0.04 * math.cos(i * math.pi / 2), -0.46, 1.0 + 0.06 * math.sin(i * math.pi / 2),
                                                 (0, -1, 0.3)), L=Lp) for i in range(9)]
    return 48, [k(0, body())] + ring + [k(44, lean(d=-4, hd=14), R=at(-0.05, -0.4, 0.98), L=Lp), k(48, body())]


def g_support_elder():
    """G10 扶老人上台阶（循环 32 帧）：老人在左边，左手托住老人右肘（左 0.38、高 0.98），右手扶老人后背（左 0.25、后 0.05、高 1.12），小步慢走。"""
    def hands(t):
        return dict(L=((0.38, -0.12, 0.98), (0, 0, 1)), R=((0.2, 0.02, 1.12), (0, -1, 0)))
    return walk_loop(32, hands, steps=8, small=0.55, sp=4, tw=14, nk=20, hd=10)


def g_distribute_lantern():
    """G12 分灯（36 帧）：从左边灯架取一根小灯竿（左 0.35、高 0.9，第 8 帧）→ 转到身前、弯腰递给孩子（前 0.5、高 0.8，第 22 帧）→ 松手、直身。"""
    return 36, [k(0, body()),
                k(8, body(hips=8, nk=30, tw=14), R=at(0.18, -0.2, 0.92), L=at(0.36, -0.12, 0.9)),
                k(16, body(hips=12, hd=10), R=at(-0.02, -0.38, 0.98), L=at(0.04, -0.36, 0.9)),
                k(22, body(hips=26, sq=10, sp=8, hd=14), R=at(-0.02, -0.52, 0.82), L=at(0.04, -0.5, 0.74)),
                k(28, body(hips=20, sq=8, hd=12), R=at(-0.14, -0.4, 0.9)),
                k(36, body())]


def g_pour_water():
    """G7 / G13 递水（36 帧）：半蹲，右手竹舀子到右下桶里舀水（右 0.3、前 0.4、高 0.32，第 8 帧）→ 起身倒进左手端着的碗（碗在 1.0，第 20 帧）→
    双手捧碗往前递（前 0.45、高 1.1，第 30 帧）。"""
    return 36, [k(0, body()),
                k(8, body(hips=34, sq=52, sp=12, nk=-20), R=((-0.28, -0.36, 0.42), None), L=((0.06, -0.3, 0.7), None)),
                k(20, body(hips=6, hd=16), R=at(-0.02, -0.34, 1.12, (1, 0, 0.3)), L=((0.04, -0.32, 1.0), (1, 0, 0))),
                k(30, body(hips=8, hd=6), R=((-0.06, -0.45, 1.1), (-1, 0, 0)), L=((0.06, -0.45, 1.1), (1, 0, 0))),
                k(36, body(hips=4, hd=4), R=((-0.06, -0.46, 1.1), (-1, 0, 0)), L=((0.06, -0.46, 1.1), (1, 0, 0)))]


def g_sit_silent():
    """G14 坐着不说话（循环 72 帧）：坐（凳 0.42），两手放在膝上，低头，肩随呼吸起伏，中途抬头看一眼空椅（第 36 帧）。"""
    sb = lambda **kw: body(legs=_sit, **kw)
    hands = dict(R=((-0.12, -0.36, 0.52), PD), L=((0.12, -0.36, 0.52), (-1, 0, 0)))
    return 72, [k(0, sb(hips=8, sp=8, ch=4, hd=26), **hands),
                k(18, sb(hips=8, sp=9, ch=6, hd=28), **hands),
                k(36, sb(hips=6, sp=6, ch=2, hd=8, nk=-24), **hands),
                k(54, sb(hips=8, sp=9, ch=6, hd=28), **hands),
                k(72, sb(hips=8, sp=8, ch=4, hd=26), **hands)]


# ---------------------------------------------------------------- 王秉之（方案 §4.3，4 个）
def g_elder_hold_case_loop():
    """王秉之捧匣（循环 48 帧）：谱匣端在胸前，两手托在匣两侧，老人身子微晃、头低。"""
    def kk(f, sp, sd):
        return k(f, body(sp=sp, ch=4, hd=18, side=sd), R=((-0.19, -0.28, 1.02), (0, -0.3, 1)), L=((0.19, -0.28, 1.02), (0, -0.3, 1)))
    return 48, [kk(0, 6, 0), kk(12, 8, 2), kk(24, 6, 0), kk(36, 8, -2), kk(48, 6, 0)]


def g_elder_tell_ancestors():
    """王秉之告祖（48 帧）：两手抱拳作揖（拳在胸前 1.15，第 8 帧）→ 躬身 30°（第 20 帧）→ 起身，抱拳举到额前（第 34 帧）→ 放下。"""
    fist = lambda y, z: dict(R=((-0.02, y, z), (0, -1, 0.5)), L=((0.03, y, z + 0.02), (0, -1, 0.5)))
    return 48, [k(0, body()),
                k(8, body(hd=4), **fist(-0.25, 1.15)),
                k(20, body(hips=30, sp=6, hd=10), **fist(-0.22, 1.0)),
                k(28, body(hips=8, hd=2), **fist(-0.25, 1.15)),
                k(34, body(hd=-6), R=((-0.02, -0.26, 1.36), None), L=((0.03, -0.26, 1.38), None)),
                k(48, body())]


def g_elder_raise_hand():
    """王秉之起驾抬手（36 帧）：右手抬过头、掌心向前（第 12 帧）→ 停住（第 24 帧）→ 往前一挥落下。"""
    return 36, [k(0, body()),
                k(12, body(sp=-4, hd=-8), R=at(-0.22, -0.22, 1.78, (1, 0, 0))),
                k(24, body(sp=-4, hd=-8), R=at(-0.22, -0.24, 1.8, (1, 0, 0))),
                k(30, body(hips=6, hd=0), R=at(-0.2, -0.5, 1.3, (1, 0, 0))),
                k(36, body())]


def g_elder_watch_loop():
    """王秉之看巡游（循环 72 帧）：两手叠放在拐杖头上（身前 0.25、高 0.88），头慢慢左右看，中途点一下头。"""
    hands = dict(R=((-0.02, -0.25, 0.9), (0, 0, 1)), L=((0.02, -0.24, 0.94), (0, 0, 1)))
    return 72, [k(0, body(sp=4, hd=6, nk=0), **hands), k(18, body(sp=4, hd=4, nk=24), **hands), k(30, body(sp=4, hd=14, nk=20), **hands),
                k(48, body(sp=4, hd=4, nk=-22), **hands), k(72, body(sp=4, hd=6, nk=0), **hands)]


# ---------------------------------------------------------------- 群众（方案 §4.3，9 个；A—H 共用）
def g_crowd_receive_lantern():
    """接灯（30 帧）：两手往前伸（前 0.45、高 0.95，第 10 帧接住竿）→ 收到胸前竖着拿（右上左下，第 22 帧）。"""
    return 30, [k(0, body()),
                k(10, body(hips=10, hd=10), R=at(-0.03, -0.45, 0.97), L=at(0.03, -0.45, 0.92)),
                k(22, body(hd=-4), R=at(-0.02, -0.26, 1.12), L=at(0.0, -0.25, 0.86)),
                k(30, body(hd=-6), R=at(-0.02, -0.26, 1.12), L=at(0.0, -0.25, 0.86))]


def g_crowd_hold_flag_loop():
    """举旗（站着，循环 48 帧）：两手一上一下握竖旗杆（右 1.18、左 0.86，身前 0.24），身子随风轻晃，抬头看旗。"""
    def kk(f, sd):
        return k(f, body(side=sd, hd=-10), R=((-0.02, -0.25, 1.16), None), L=((0.0, -0.25, 0.88), None))
    return 48, [kk(0, 0), kk(12, 3), kk(24, 0), kk(36, -3), kk(48, 0)]


def g_crowd_dragon_dance_loop():
    """舞龙（循环 32 帧）：弓步左右交替，两手把提杆举过头（右 1.9、左 1.55），杆头随身子左右甩 ±0.25 m（每节错相位成龙）。"""
    def kk(f, s, front):
        return k(f, body(hips=6, tw=16 * s, side=6 * s, hd=-14, legs=lunge(22, 30, -12, front)),
                 R=((-0.05 + 0.18 * s, -0.24, 1.86), None), L=((0.04 + 0.14 * s, -0.24, 1.52), None))
    return 32, [kk(0, 1, "Left"), kk(8, 0, "Left"), kk(16, -1, "Right"), kk(24, 0, "Right"), kk(32, 1, "Left")]


def g_crowd_gong_walk_loop():
    """边走边敲锣（循环 24 帧）：左手提锣在胸前（1.25），右手锣槌后引再敲（第 6、18 帧）。"""
    def hands(t):
        hit = abs(math.cos(2 * math.pi * t))
        return dict(L=((0.06, -0.34, 1.22), None), R=((-0.08 - 0.14 * hit, -0.42 + 0.12 * hit, 1.24 + 0.18 * hit), None))
    return walk_loop(24, hands, steps=8, small=0.8, hd=-2)


def g_crowd_drum_beat_loop():
    """擂鼓（站在鼓架前，循环 24 帧；鼓面中心前 0.5、高 0.98）：双槌交替砸下（第 6、18 帧击中），身子跟着压。"""
    def kk(f, r, l, d):
        return k(f, body(hips=8 + d, sp=4, hd=14), R=((-0.12, -0.42 - 0.08 * (r < 1.1), r), None),
                 L=((0.12, -0.42 - 0.08 * (l < 1.1), l), None))
    return 24, [kk(0, 1.32, 1.2, 0), kk(6, 1.0, 1.3, 4), kk(12, 1.3, 1.24, 0), kk(18, 1.22, 1.0, 4), kk(24, 1.32, 1.2, 0)]


def g_crowd_cheer_loop():
    """欢呼（循环 24 帧）：两臂举过头一下一下挥，脚跟一踮一踮。"""
    def kk(f, z, s):
        return k(f, body(hd=-14, side=3 * s), R=((-0.24 - 0.04 * s, -0.16, z), None), L=((0.24 - 0.04 * s, -0.16, z + 0.04 * s), None))
    return 24, [kk(0, 1.76, 1), kk(6, 1.84, 0), kk(12, 1.76, -1), kk(18, 1.84, 0), kk(24, 1.76, 1)]


def g_crowd_kowtow_loop():
    """跪拜（循环 60 帧）：双膝跪，两手合十举到额前（第 10 帧）→ 俯身两掌按地、额头近地（第 28 帧）→ 起身（第 44 帧）→ 合十停一下。"""
    kn = lambda **kw: body(legs=_kneel2, **kw)
    pray = dict(R=((-0.02, -0.28, 0.8), None), L=((0.02, -0.28, 0.8), None))
    return 60, [k(0, kn(hd=6), **pray),
                k(10, kn(hd=-4), R=((-0.02, -0.3, 0.92), None), L=((0.02, -0.3, 0.92), None)),
                k(28, kn(hips=72, sp=12, hd=20), R=((-0.12, -0.48, 0.03), PD), L=((0.12, -0.48, 0.03), (-1, 0, 0))),
                k(38, kn(hips=70, sp=12, hd=24), R=((-0.12, -0.48, 0.03), PD), L=((0.12, -0.48, 0.03), (-1, 0, 0))),
                k(50, kn(hd=6), **pray), k(60, kn(hd=6), **pray)]


def g_crowd_watch_loop():
    """观望（循环 72 帧）：两手在腹前交握（0.88），头慢慢随队伍转，踮脚看一下（第 36 帧）。"""
    hands = dict(R=((-0.02, -0.18, 0.88), (0, 0, 1)), L=((0.02, -0.17, 0.9), (0, 0, 1)))
    return 72, [k(0, body(nk=-20, hd=2), **hands), k(24, body(nk=6, hd=0), **hands), k(36, body(nk=12, hd=-8, sp=-3), **hands),
                k(54, body(nk=24, hd=2), **hands), k(72, body(nk=-20, hd=2), **hands)]


def g_crowd_wipe_tears_loop():
    """抹眼泪（循环 48 帧）：右手捏着手帕按眼角（第 10 帧）→ 放下到胸前（第 26 帧）→ 再按一下；左手抱着右肘，低头。"""
    eye = (("@", "Head", (-0.03, -0.16, 0.06)), (1, 0, 0.3))
    Lh = ((0.04, -0.2, 1.02), None)
    return 48, [k(0, body(sp=6, hd=16), R=at(-0.06, -0.22, 1.12), L=Lh),
                k(10, body(sp=8, hd=20), R=eye, L=Lh),
                k(20, body(sp=8, hd=22), R=eye, L=Lh),
                k(30, body(sp=6, hd=16), R=at(-0.06, -0.22, 1.12), L=Lh),
                k(40, body(sp=8, hd=20), R=eye, L=Lh),
                k(48, body(sp=6, hd=16), R=at(-0.06, -0.22, 1.12), L=Lh)]


# ====================================================================== 注册表
A5_ANIM = {
    # 王砚 P0（方案 §4.2，12 个）
    "A5_OpenCase": g_open_case, "A5_InspectPage": g_inspect_page, "A5_PatchPage": g_patch_page, "A5_PressPage": g_press_page,
    "A5_StitchBook": g_stitch_book, "A5_WriteName": g_write_name, "A5_WriteColophon": g_write_colophon,
    "A5_CloseCase": g_close_case, "A5_LightRiverLantern": g_light_river_lantern, "A5_RaiseFlag": g_raise_flag,
    "A5_MendFlag": g_mend_flag, "A5_CarryGenealogy": g_carry_genealogy,
    # 文化 P1（文化细化 §7.3，12 个）
    "A5_SewFlag": g_sew_flag, "A5_SawWood": g_saw_wood, "A5_CarryBeam": g_carry_beam, "A5_RowBoat": g_row_boat,
    "A5_WeighSalt": g_weigh_salt, "A5_QueueWater": g_queue_water, "A5_PastePoster": g_paste_poster,
    "A5_CleanTablet": g_clean_tablet, "A5_SupportElder": g_support_elder, "A5_DistributeLantern": g_distribute_lantern,
    "A5_PourWater": g_pour_water, "A5_SitSilent": g_sit_silent,
    # 王秉之（方案 §4.3，4 个）
    "A5E_HoldCaseLoop": g_elder_hold_case_loop, "A5E_TellAncestors": g_elder_tell_ancestors,
    "A5E_RaiseHand": g_elder_raise_hand, "A5E_WatchLoop": g_elder_watch_loop,
    # 群众（方案 §4.3：接灯、举旗、舞龙、敲锣、击鼓、欢呼、跪拜、观望 + 抹泪）
    "A5C_ReceiveLantern": g_crowd_receive_lantern, "A5C_HoldFlagLoop": g_crowd_hold_flag_loop,
    "A5C_DragonDanceLoop": g_crowd_dragon_dance_loop, "A5C_GongWalkLoop": g_crowd_gong_walk_loop,
    "A5C_DrumBeatLoop": g_crowd_drum_beat_loop, "A5C_CheerLoop": g_crowd_cheer_loop, "A5C_KowtowLoop": g_crowd_kowtow_loop,
    "A5C_WatchLoop": g_crowd_watch_loop, "A5C_WipeTearsLoop": g_crowd_wipe_tears_loop,
}

# 方案表里要循环、但名字不带 Loop 的片段（写进 Data/anim_events.json 的 loop=true）
A5_FORCE_LOOP = ("A5_InspectPage", "A5_WriteName", "A5_WriteColophon", "A5_CarryGenealogy", "A5_SewFlag", "A5_SawWood",
                 "A5_RowBoat", "A5_QueueWater", "A5_SupportElder", "A5_SitSilent")

# 动画事件（帧号 24 fps）。新事件名 Gong / Brush / Needle 在 RupuAnimEventRelay.OnEvent 里统一转发。
A5_EVENTS = {
    "A5_OpenCase": [("Grab", 8), ("Plant", 28)],
    "A5_InspectPage": [("PageTurn", 10), ("PageTurn", 48)],
    "A5_PatchPage": [("Grab", 6), ("Brush", 16), ("Brush", 24), ("Grab", 38), ("Plant", 44)],
    "A5_PressPage": [("Grab", 8), ("Plant", 18), ("Plant", 24), ("Plant", 30)],
    "A5_StitchBook": [("Stitch", 6), ("Stitch", 12), ("Stitch", 18), ("Stitch", 24), ("Stitch", 34), ("Stitch", 46),
                      ("Stitch", 56), ("Tie", 66)],
    "A5_WriteName": [("Brush", 10)],
    "A5_WriteColophon": [("Brush", 10)],
    "A5_CloseCase": [("Grab", 8), ("Plant", 16), ("Plant", 32)],
    "A5_LightRiverLantern": [("Ignite", 14), ("Splash", 36)],
    "A5_RaiseFlag": [("Grab", 6), ("PryEffort", 12), ("PryEffort", 24), ("PryEffort", 36), ("Tie", 44)],
    "A5_MendFlag": [("Needle", 8), ("Needle", 24), ("Needle", 40), ("Tie", 54)],
    "A5_CarryGenealogy": [("Footstep", 0), ("Footstep", 24)],
    "A5_SewFlag": [("Needle", 8)],
    "A5_SawWood": [("Saw", 8), ("Saw", 24)],
    "A5_CarryBeam": [("Grab", 10), ("PryEffort", 24), ("Plant", 36)],
    "A5_RowBoat": [("Splash", 24)],
    "A5_WeighSalt": [("Grab", 10)],
    "A5_QueueWater": [],
    "A5_PastePoster": [("Brush", 6), ("Brush", 12), ("Brush", 17), ("Brush", 22), ("Plant", 32)],
    "A5_CleanTablet": [("Brush", 16), ("Brush", 32)],
    "A5_SupportElder": [("Footstep", 0), ("Footstep", 16)],
    "A5_DistributeLantern": [("Grab", 8), ("Give", 22)],
    "A5_PourWater": [("Splash", 8), ("Splash", 20), ("Give", 30)],
    "A5_SitSilent": [],
    "A5E_HoldCaseLoop": [],
    "A5E_TellAncestors": [],
    "A5E_RaiseHand": [],
    "A5E_WatchLoop": [],
    "A5C_ReceiveLantern": [("Receive", 10)],
    "A5C_HoldFlagLoop": [],
    "A5C_DragonDanceLoop": [("Footstep", 0), ("Footstep", 16)],
    "A5C_GongWalkLoop": [("Gong", 6), ("Gong", 18), ("Footstep", 0), ("Footstep", 12)],
    "A5C_DrumBeatLoop": [("DrumHit", 6), ("DrumHit", 18)],
    "A5C_CheerLoop": [],
    "A5C_KowtowLoop": [],
    "A5C_WatchLoop": [],
    "A5C_WipeTearsLoop": [],
}

C.GESTURE_HOOKS.update({n: A4C._grounded(A4C._solved(n, fn)) for n, fn in A5_ANIM.items()})


# ====================================================================== 注册
def recipes():
    R = {}
    for n in A5_CAST:
        R[n] = ("Characters", (lambda nm=n: build_a5_character(nm)))
    for g in A5_ANIM:
        R[f"CH_WangYan_1941@{g}"] = ("Characters", (lambda gg=g: C.build_gesture(gg)))
    return R


def write_events(path):
    """把 A5_EVENTS / A5_FORCE_LOOP 合并进 Data/anim_events.json（其他片段不动）。"""
    import json
    with open(path, encoding="utf-8") as f:
        d = json.load(f)
    clips = d.setdefault("clips", {})
    for g, ev in A5_EVENTS.items():
        e = {"events": [[n, fr] for n, fr in ev]}
        if g in A5_FORCE_LOOP:
            e["loop"] = True
        clips[f"CH_WangYan_1941@{g}"] = e
    with open(path, "w", encoding="utf-8") as f:
        json.dump(d, f, ensure_ascii=False, indent=1)
    print("[a5_cast] 动画事件写入", path, len(A5_EVENTS))


if __name__ == "__main__":
    import sys
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--events" in argv:
        write_events(argv[argv.index("--events") + 1])
