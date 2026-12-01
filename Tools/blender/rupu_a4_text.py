"""
《入谱》第四幕 · 1941 藏谱 · 文字贴图（Docs/入谱_第四幕_建模与场景方案_v1.md §5.2）
（Blender bpy；由 build_yongchang.py 在 rupu_a4_props / rupu_a4_env / rupu_a4_cast 之后导入，recipes() 里同名配方覆盖原配方 = 「包装配方」）

做法同 rupu_a2_text / rupu_a3_text：Blender 文字对象（宋体，只烘进贴图、不分发字体）+ Workbench 平光渲遮罩，numpy 合成纸色、墨色、做旧。
排版一律竖排右起（线装书：文武边版框、界行、版心单鱼尾 + 书名 / 卷次 / 叶码）。文字只进贴图，不进网格。

贴图（T_A4_*_D.png，1024 / 2048 方图，存在使用它的资产文件夹里）：
  PROP_A4_Genealogy_1941：Preface 谱序页、Lineage 世系页、Biography 行传页、FatherPage 父亲名字页（王世清名字被新墨涂黑，旧字从墨下透出）、
                          TitleSlip 题签「英橋王氏族譜」、Cover 书衣、SealMark 印文「英橋王氏」
  PROP_ScatteredPages：Page_01..12（每页版心有可读页号；烧边 / 泥渍 / 鞋钉印做进贴图）、BanXin 版心页码条（12 条，拼页 UI 用）
  PROP_A4_SearchSeal / PROP_JapaneseSearchKit：JpSealStrip 日军封条、JpStamp 检印、JpLedger 押收品目录（登记簿跨页）
  PROP_A4_PhotoEnvelope：PhotoBack 父亲照片背面、Letter 信件（八行笺）、Envelope 信封；照片正面复用第一幕 T_FatherPhoto_D
  ENV_Shrine_Ruin_1941：Letter（空谱匣里那封信 INT_Letter）
  ENV_Hide_Wall / Well / Plaque：HideMarks 藏点暗记（粉笔编号一至五 + 三处藏点记号，图集）

单独运行（全部贴图写进各资产文件夹 + 出贴图总览）：
  Blender -b --factory-startup -P Tools/blender/rupu_a4_text.py -- --sheet Docs/images/act4/text_sheet.jpg
"""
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
import rupu_a2_text as T2      # noqa: E402
import rupu_a4_env as E        # noqa: E402

Canvas, save_tex, tex_mat, hexrgb, ink_on = T2.Canvas, T2.save_tex, T2.tex_mat, T2.hexrgb, T2.ink_on
paper_bg, wood_bg, fbm, streaks, stone_bg = T2.paper_bg, T2.wood_bg, T2.fbm, T2.streaks, T2.stone_bg
asset_dir, mesh_obj, quad_xz, quad_xy, strip_faces = T2.asset_dir, T2.mesh_obj, T2.quad_xz, T2.quad_xy, T2.strip_faces
REG, BOLD = T2.FACE_REGULAR, T2.FACE_BOLD
LIGHT = 5                     # Songti TC Light（信、照片背面的「手写」）

OLD_INK = "#231d18"           # 旧墨：沉、略褐、吃进纸里
FRESH_INK = "#07090d"         # 新墨：浮在纸面、偏蓝黑、发亮
BOOK = "英橋王氏族譜"
HALL = "永思堂"


def _np():
    import numpy
    return numpy


CN = "〇一二三四五六七八九"


def cn(n):
    if n < 10:
        return CN[n]
    if n < 20:
        return "十" + (CN[n % 10] if n % 10 else "")
    return CN[n // 10] + "十" + (CN[n % 10] if n % 10 else "")


# ====================================================================== 内容（繁体，竖排右起）
PREFACE = [
    "重修英橋王氏族譜序",
    "譜之作所以明世系辨昭穆使",
    "子孫知其所自出也吾王氏自",
    "宋南渡卜居永嘉之英橋歷元",
    "明以迄於今凡二十餘世明嘉",
    "靖間倭寇犯境沛公率子弟禦",
    "之叔杲公倡築城堡以衛鄉里",
    "永昌之名自此始舊譜創修於",
    "萬曆續修於康熙乾隆光緒凡",
    "四次兵燹之餘卷帙散佚今合",
    "族重修存者四卷間有缺葉凡",
    "我子孫披覽是譜當思祖宗創",
    "業之艱守成之不易云爾",
    "民國二十五年歲次丙子仲秋",
    "　　　　　　裔孫秉之謹序",
]
FANLI = ["凡例", "一譜以五世為一圖由近及遠", "一生卒娶葬皆書不知者闕之", "一出繼者書所後歸宗者復書",
         "一子孫有過者不削其名直書其事", "一譜成藏於祠非祭不啟", "一凡三十年一修毋使散佚"]
ZH_PEI = ["十一世", "沛　綱公長子性剛直有膽略", "嘉靖庚申倭寇犯堡公年六十", "有二與子德同守北門力戰歿",
          "族人哀之祀於祠", "", "十二世", "德　沛公子年二十從父守北", "門同日歿"]
ZH_GAO = ["十二世", "叔杲　澈公次子少有大志嘉", "靖間倭患日亟與兄叔果倡議", "築堡捐田助役闔族從之堡成",
          "名曰永昌", "後登進士歷官有聲", "壽八十有四"]
ZH_17 = ["二十二世", "光裕　字敬齋道光間董修族", "譜娶陳氏子三", "", "二十三世", "啟元　光裕公長子生咸豐四",
         "年甲寅娶林氏子二秉忠秉之"]
JITIAN = ["祠產祭田", "一東洋田一十二畝佃陳阿四", "一河頭田八畝五分佃林阿五", "一山後地三畝植竹",
          "一祠前店屋二間歲租錢十千", "以上歲入供春秋二祭及修譜", "之費族長司之不得私售"]
GUIYUE = ["祠規", "一每歲春秋二祭族人齊集", "一祠中不得堆放雜物", "一族譜藏祠族長司鑰", "一有事啟譜必先告祖",
          "一譜不出祠不借外人", "一違者罰銀入祠"]
TIMING = ["民國二十五年重修題名", "主修　　秉之", "纂修　　世澤", "校對　　世清", "謄錄　　世榮", "監印　　世昌",
          "譜師　瑞安東源", "　　　木活字擺印"]
BIO = ["二十四世", "秉忠　字恕齋啟元公長子生", "同治十三年甲戌卒民國十八", "年己巳娶陳氏子二世澤世清", "",
       "秉之　字守愚啟元公次子生", "光緒六年庚辰娶林氏子二世", "榮世昌民國二十五年主修族", "譜現任族長"]
FATHER = ["二十五世", "世澤　字潤之秉忠公長子生", "光緒二十二年丙申娶周氏子", "二磐碩", "",
          "世清　字澄之秉忠公次子生", "光緒二十八年壬寅娶張氏子", "一硯",
          "世榮　字仁甫秉之公長子生", "光緒二十六年庚子娶陳氏子", "一礎", "",
          "世昌　字盛之秉之公次子生", "宣統元年己酉未娶"]
FATHER_SMEAR_COL = 5          # 「世清　字澄之」这一列的头 6 个字被涂
# 世系图：[(代, [(名, 父在上一代的序号, 槽位)])]，槽位 0 = 最右
CHART_EARLY = [("一世", [("伯通", None, 2.5)]), ("二世", [("德遠", 0, 1.0), ("德明", 0, 4.0)]),
               ("三世", [("仲文", 0, 0.3), ("仲武", 0, 1.7), ("仲章", 1, 4.0)])]
CHART_MING = [("十世", [("綱", None, 2.75)]), ("十一世", [("沛", 0, 1.0), ("澈", 0, 4.5)]),
              ("十二世", [("德", 0, 1.0), ("叔果", 1, 3.8), ("叔杲", 1, 5.2)])]
CHART_MODERN = [("二十四世", [("秉忠", None, 1.5), ("秉之", None, 4.75)]),
                ("二十五世", [("世澤", 0, 0.5), ("世清", 0, 2.5), ("世榮", 1, 4.0), ("世昌", 1, 5.5)]),
                ("二十六世", [("磐", 0, 0.0), ("碩", 0, 1.0), ("硯", 1, 2.5), ("礎", 2, 4.0)])]
CHART_BRANCH = [("二十四世", [("秉仁", None, 1.25), ("秉義", None, 4.5)]),
                ("二十五世", [("世英", 0, 0.5), ("世華", 0, 2.0), ("世傑", 1, 4.5)]),
                ("二十六世", [("礪", 0, 0.5), ("磊", 1, 2.0), ("確", 2, 4.0), ("磬", 2, 5.0)])]
SMEARED = {"世清"}           # 世系图上同样被涂黑

# 12 张散页：页号 → (类型, 内容, 卷, 部, 叶)
PAGE_CONTENT = {
    "J1_XU_01": ("text", PREFACE[:7]), "J1_XU_02": ("text", PREFACE[7:]), "J1_FL_03": ("text", FANLI),
    "J2_TU_01": ("chart", CHART_EARLY), "J2_TU_06": ("chart", CHART_MING), "J2_TU_12": ("chart", CHART_MODERN),
    "J3_ZH_04": ("text", ZH_PEI), "J3_ZH_05": ("text", ZH_GAO), "J3_ZH_17": ("text", ZH_17),
    "J4_JT_02": ("text", JITIAN), "J4_GY_01": ("text", GUIYUE), "J4_TM_09": ("text", TIMING),
}

LETTER = ["硯兒如晤", "父此去非避禍亦非事敵山中傷", "者日眾缺醫少藥父略通藥性不", "得不往外間或有惡言汝勿辯亦",
          "勿恨倘有人來問可將父名自譜", "上塗去免累族人譜在則家在汝", "當守之他日太平再為父補一行", "　　　父世清手書　庚辰冬月"]
PHOTO_BACK = ["民國二十八年秋", "攝於永嘉城", "時年三十八", "", "硯兒存念　父世清"]
ENVELOPE = ("王硯吾兒親啓", "父緘")
LEDGER_TITLE = ["押收品目錄", "昭和十六年四月二十九日", "於永嘉英橋王氏祠堂"]
LEDGER_ROWS = [("一", "銅香爐", "壹個", ""), ("二", "燭臺", "貳個", ""), ("三", "古書", "參冊", "神龕下"),
               ("四", "書簡類", "若干", "調查中"), ("五", "族譜", "", "未發見"), ("六", "祠堂", "", "封印ス")]
SEAL_TEXT = "英橋王氏"


# ====================================================================== 排版小工具
def leaf_frame(cv, x0, y0, x1, y1, rgb=(0, 0, 1)):
    """文武边：外粗内细。"""
    cv.frame(x0, y0, x1, y1, 0.0022, rgb)
    cv.frame(x0 + 0.0032, y0 + 0.0032, x1 - 0.0032, y1 - 0.0032, 0.0007, rgb)


def banxin(cv, xc, w, y0, y1, juan, part, leaf, rgb_ink=(1, 0, 0), rgb_rule=(0, 0, 1)):
    """版心：两侧细线、书名、单鱼尾、卷次 + 部名、叶码、堂号。"""
    for sx in (-1, 1):
        cv.rect(xc + sx * w / 2 - 0.0004, y0, xc + sx * w / 2 + 0.0004, y1, rgb_rule)
    s = w * 0.42
    y = cv.column(BOOK, xc, y1 - 0.004, s, rgb_ink, pitch=1.02)
    fy = y - 0.004                                                                   # 鱼尾：黑块 + V 口
    cv.poly([(xc - w / 2, fy), (xc + w / 2, fy), (xc + w / 2, fy - 0.006), (xc, fy - 0.0025), (xc - w / 2, fy - 0.006)], rgb_ink)
    y = cv.column(f"卷{cn(juan)}", xc, fy - 0.012, s * 1.1, rgb_ink, pitch=1.04)
    y = cv.column(part, xc, y - 0.004, s * 1.1, rgb_ink, pitch=1.04)
    cv.column(cn(leaf), xc, y0 + 0.045 + s * 1.1 * max(0, len(cn(leaf)) - 1), s * 1.1, rgb_ink, pitch=1.04)
    cv.column(HALL, xc, y0 + 0.004 + s * 0.9 * 3.1, s * 0.85, rgb_ink, pitch=1.02)


def text_cols(cv, cols, x_right, pitch, ytop, s, rgb=(1, 0, 0), indent_first=False):
    """竖排右起若干列；「一」开头的条目顶格，其余列低一格；空串 = 空一列。返回每列 x。"""
    xs = []
    x = x_right
    for k, t in enumerate(cols):
        xs.append(x)
        if t:
            cv.column(t, x, ytop, s, rgb, pitch=1.06)
        x -= pitch
    return xs


def chart(cv, gens, x_right, slot_w, ytop, band, s, rgb=(1, 0, 0), label_x=None, smear_rgb=None):
    """世系图：每代一横排（代名在最右栏），名字竖写，父子之间折线相连。返回被涂名字的外框列表。"""
    smears = []
    prev = []
    for gi, (lab, names) in enumerate(gens):
        yt = ytop - gi * band
        if label_x is not None:
            cv.column(lab, label_x, yt, s * 0.78, rgb, pitch=1.02)
        cur = []
        for name, par, slot in names:
            x = x_right - slot * slot_w
            yb = cv.column(name, x, yt, s, rgb, pitch=1.05)
            cur.append((x, yt, yb))
            if name in SMEARED:
                smears.append((x - s * 0.62, yb - s * 0.15, x + s * 0.62, yt + s * 0.1))
        if prev:                                                                     # 连线：父名下 → 横线 → 子名上
            kids = {}
            for (name, par, slot), c in zip(names, cur):
                if par is not None:
                    kids.setdefault(par, []).append(c)
            ymid = yt + band * 0.22
            for par, cs in kids.items():
                px, pyt, pyb = prev[par]
                cv.rect(px - 0.0004, ymid, px + 0.0004, pyb - 0.002, rgb)
                xs = [c[0] for c in cs] + [px]
                cv.rect(min(xs) - 0.0004, ymid - 0.0004, max(xs) + 0.0004, ymid + 0.0004, rgb)
                for c in cs:
                    cv.rect(c[0] - 0.0004, c[1] + 0.002, c[0] + 0.0004, ymid, rgb)
        prev = cur
    return smears


def _rng(seed):
    return _np().random.default_rng(seed)


def edge_dist(size):
    np = _np()
    yy, xx = np.mgrid[0:size, 0:size] / (size - 1)
    return xx, yy


def scorch(out, rng, size, side="right", amount=1.0):
    """烧边：从一侧（或角）往里焦黄 → 焦褐 → 炭黑，边沿参差。"""
    np = _np()
    xx, yy = edge_dist(size)
    d = {"right": 1 - xx, "left": xx, "top": 1 - yy, "bottom": yy,
         "corner": np.minimum(1 - xx, 1 - yy) * 0.7 + np.hypot(1 - xx, 1 - yy) * 0.3}[side]
    n = fbm(rng, size, ((6, 0.5), (18, 0.3), (50, 0.2)))
    d = d + (n - 0.5) * 0.12
    w = 0.16 * amount
    yel = np.clip(1 - d / w, 0, 1)
    out = out * (1 - yel[:, :, None] * 0.35) + yel[:, :, None] * hexrgb("#8a6a44") * 0.35
    brn = np.clip(1 - d / (w * 0.45), 0, 1) ** 1.5
    out = out * (1 - brn[:, :, None]) + brn[:, :, None] * hexrgb("#4a3424")
    blk = np.clip(1 - d / (w * 0.18), 0, 1)
    return out * (1 - blk[:, :, None]) + blk[:, :, None] * hexrgb("#1a1512")


def mud(out, rng, size, boot=True, cx=0.55, cy=0.35):
    """泥渍：几块泥斑（水痕外沿深）+ 一个日军钉鞋印（鞋底轮廓 + 两排鞋钉）。"""
    np = _np()
    xx, yy = edge_dist(size)
    n = fbm(rng, size, ((5, 0.6), (15, 0.4)))
    m = np.zeros((size, size))
    for _ in range(3):
        px, py, r = rng.uniform(0.15, 0.85), rng.uniform(0.1, 0.9), rng.uniform(0.07, 0.16)
        d = np.hypot((xx - px) / r, (yy - py) / r) + (n - 0.5) * 0.9
        m = np.maximum(m, np.clip(1.2 - d, 0, 1))
    tide = np.clip(1 - np.abs(m - 0.25) * 8, 0, 1) * (m > 0)
    out = out * (1 - m[:, :, None] * 0.55) + m[:, :, None] * 0.55 * hexrgb("#6a5a44")
    out = out * (1 - tide[:, :, None] * 0.35) + tide[:, :, None] * 0.35 * hexrgb("#3e3326")
    if boot:
        a = math.radians(rng.uniform(-30, 30))
        u = (xx - cx) * math.cos(a) + (yy - cy) * math.sin(a)
        v = -(xx - cx) * math.sin(a) + (yy - cy) * math.cos(a)
        u, v = u / 0.8, v / 0.8
        sole = ((u / 0.17) ** 2 + (v / 0.42) ** 2 < 1) & (v > -0.3) | ((u / 0.13) ** 2 + ((v + 0.33) / 0.12) ** 2 < 1)
        sole = sole.astype(float) * (0.3 + 0.4 * n)
        nails = np.zeros_like(sole)
        for k in range(8):
            for sx in (-1, 1):
                vv = 0.32 - k * 0.075
                uu = sx * 0.11 * math.sqrt(max(0.05, 1 - (vv / 0.45) ** 2))
                nails = np.maximum(nails, (np.hypot(u - uu, v - vv) < 0.015).astype(float))
        out = out * (1 - sole[:, :, None] * 0.4) + sole[:, :, None] * 0.4 * hexrgb("#4a3e30")
        out = out * (1 - nails[:, :, None] * 0.55) + nails[:, :, None] * 0.55 * hexrgb("#2a231c")
    return out


def smear(out, mk_text, rng, size, boxes, W, H):
    """新墨涂抹：在名字上刷两三道（笔触有方向、边缘干笔飞白），墨浮在纸面带一点反光；底下旧字微微透出（哑光）。"""
    np = _np()
    xx, yy = edge_dist(size)
    m = np.zeros((size, size))
    for (x0, y0, x1, y1) in boxes:
        u0, u1 = (x0 + W / 2) / W, (x1 + W / 2) / W
        v0, v1 = (y0 + H / 2) / H, (y1 + H / 2) / H
        for k in range(3):                                                           # 三道竖刷
            c = u0 + (u1 - u0) * (0.2 + 0.3 * k) + rng.uniform(-0.004, 0.004)
            hw = (u1 - u0) * 0.33
            tilt = rng.uniform(-0.06, 0.06)
            cc = c + (yy - v0) * tilt
            body = (np.abs(xx - cc) < hw) & (yy > v0 - 0.006 + 0.004 * k) & (yy < v1 + 0.004 - 0.003 * k)
            m = np.maximum(m, body.astype(float))
    brush = streaks(rng, size, 0, size // 25) * 6
    dry = np.clip(0.75 + brush + (rng.random((size, size)) - 0.5) * 0.3, 0, 1)
    m = m * dry
    m = np.where(m > 0.35, np.clip(m * 1.1, 0, 0.96), m * 0.6)
    out = ink_on(out, m, hexrgb(FRESH_INK))
    sheen = np.clip(streaks(rng, size, 0, size // 30) * 9, 0, 1) * (m > 0.5)
    out = out + (sheen * 0.10)[:, :, None] * np.array([0.8, 0.85, 1.0])
    ghost = mk_text * (m > 0.5)
    return out + (ghost * 0.085)[:, :, None]


def save_to(arr, cat, asset, tex):
    path = os.path.join(asset_dir(cat, asset), f"T_A4_{tex}_D.png")
    return save_tex(arr, path)


_ARR = {}


def arr(key):
    """贴图数组（同一进程只合成一次）。"""
    if key not in _ARR:
        _ARR[key] = MAKERS[key]()
    return _ARR[key]


# ====================================================================== 贴图合成
def _page_canvas(W, H, size):
    return Canvas(W, H, size, face=REG)


def half_leaf(cv, W, H, juan, part, leaf, content, kind):
    """半叶（散页）：版心在左缘（书口），右边 7–8 列正文。返回被涂名字的框。"""
    x0, x1, y0, y1 = -W / 2 + 0.008, W / 2 - 0.006, -H / 2 + 0.02, H / 2 - 0.012
    leaf_frame(cv, x0, y0, x1, y1)
    bw = 0.02
    banxin(cv, x0 + 0.0032 + bw / 2, bw, y0 + 0.0032, y1 - 0.0032, juan, part, leaf)
    tx0, tx1 = x0 + 0.0032 + bw, x1 - 0.0032
    if kind == "chart":
        n_slots = 6
        lab_w = 0.016
        slot_w = (tx1 - tx0 - lab_w) / 6.6
        cv.rect(tx1 - lab_w - 0.0004, y0 + 0.0032, tx1 - lab_w + 0.0004, y1 - 0.0032, (0, 0, 1))
        s = 0.0115
        return chart(cv, content, tx1 - lab_w - slot_w * 0.6, slot_w, y1 - 0.012, (y1 - y0 - 0.02) / 3, s,
                     label_x=tx1 - lab_w / 2)
    n = max(7, len(content))
    pitch = (tx1 - tx0) / n
    for i in range(1, n):
        x = tx1 - pitch * i
        cv.rect(x - 0.0003, y0 + 0.0032, x + 0.0003, y1 - 0.0032, (0, 0, 1))
    s = min(0.0118, pitch * 0.68)
    text_cols(cv, content, tx1 - pitch / 2, pitch, y1 - 0.009, s)
    return []


def full_leaf(cv, W, H, juan, part, leaf, right, left, kind="text", smear_col=None):
    """整叶（摊开的一张）：中间版心，右半叶 right，左半叶 left。返回被涂名字的框。"""
    x0, x1, y0, y1 = -W / 2 + 0.012, W / 2 - 0.012, -H / 2 + 0.024, H / 2 - 0.016
    leaf_frame(cv, x0, y0, x1, y1)
    bw = 0.022
    banxin(cv, 0.0, bw, y0 + 0.0032, y1 - 0.0032, juan, part, leaf)
    smears = []
    for side, content in ((1, right), (-1, left)):
        tx0, tx1 = (bw / 2, x1 - 0.0032) if side > 0 else (x0 + 0.0032, -bw / 2)
        if kind == "chart":
            lab_w = 0.018
            slot_w = (tx1 - tx0 - lab_w) / 6.8
            cv.rect(tx1 - lab_w - 0.0004, y0 + 0.0032, tx1 - lab_w + 0.0004, y1 - 0.0032, (0, 0, 1))
            smears += chart(cv, content, tx1 - lab_w - slot_w * 0.6, slot_w, y1 - 0.014, (y1 - y0 - 0.024) / 3, 0.0125,
                            label_x=tx1 - lab_w / 2)
            continue
        n = 8
        pitch = (tx1 - tx0) / n
        for i in range(1, n):
            x = tx1 - pitch * i
            cv.rect(x - 0.0003, y0 + 0.0032, x + 0.0003, y1 - 0.0032, (0, 0, 1))
        s = 0.0128
        xs = text_cols(cv, content, tx1 - pitch / 2, pitch, y1 - 0.01, s)
        if smear_col is not None and side > 0 and smear_col < len(xs):
            x = xs[smear_col]
            smears.append((x - s * 0.62, y1 - 0.01 - s * 1.06 * 6, x + s * 0.62, y1 - 0.006))
    return smears


def compose_book(mk, rng, size, seed_paper="#d6c6a2", aged=0.12, smears=(), W=0.36, H=0.25):
    np = _np()
    base = paper_bg(rng, size, seed_paper, aged=aged)
    out = ink_on(base, mk[:, :, 2] * 0.75, hexrgb("#5a4632"))                         # 版框界行（印刷，略淡）
    out = ink_on(out, mk[:, :, 0] * 0.95, hexrgb(OLD_INK), rng=rng)
    if smears:
        out = smear(out, mk[:, :, 0], rng, size, smears, W, H)
    xx, yy = edge_dist(size)
    edge = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy))
    out = out * (1 - (np.clip(0.04 - edge, 0, 1) / 0.04 * 0.25)[:, :, None])           # 纸边氧化发暗
    return out


def make_full(content, kind="text", juan=3, part="行傳", leaf=20, smear_col=None, seed=10, size=2048):
    def f():
        W, H = 0.36, 0.25
        cv = _page_canvas(W, H, size)
        sm = full_leaf(cv, W, H, juan, part, leaf, content[0], content[1], kind, smear_col)
        mk = cv.render(f"a4_full_{seed}")
        return compose_book(mk, _rng(seed), size, smears=sm, W=W, H=H)
    return f


def make_page(i):
    """散页 i（0..11）：半叶 0.18 × 0.25，贴在 PROP_ScatteredPages 的 Page_NN 上。"""
    def f():
        pid, juan, part, leaf, _ = E.PAGE_IDS[i]
        kind, content = PAGE_CONTENT[pid]
        W, H = 0.18, 0.25
        cv = _page_canvas(W, H, 1024)
        sm = half_leaf(cv, W, H, juan, part, leaf, content, kind)
        mk = cv.render(f"a4_page_{i + 1:02d}")
        rng = _rng(4100 + i)
        out = compose_book(mk, rng, 1024, "#d9c9a5" if i % 3 else "#e0d3b6", aged=0.14, smears=sm, W=W, H=H)
        dmg = E.PAGE_DAMAGE[i]
        geo = E.PAGE_KINDS[i]
        if "burnt" in dmg:
            out = scorch(out, rng, 1024, "corner" if geo in ("burnt", "torn") else ("top" if i % 2 else "right"),
                         amount=1.3 if geo == "burnt" else 0.8)
        if "mud" in dmg:
            out = mud(out, rng, 1024, boot=(geo == "mud" or i in (4, 10)), cx=0.45 + 0.1 * (i % 3), cy=0.3 + 0.1 * (i % 2))
        return out
    return f


def make_banxin():
    """版心页码条：12 张散页的版心并排（右起 01..12），拼页 UI / 验页对照用。"""
    def f():
        W, H = 0.3, 0.25
        cv = _page_canvas(W, H, 2048)
        bw = 0.022
        for i, (pid, juan, part, leaf, _) in enumerate(E.PAGE_IDS):
            xc = W / 2 - 0.0125 - i * 0.0245
            banxin(cv, xc, bw, -H / 2 + 0.02, H / 2 - 0.012, juan, part, leaf)
            cv.rect(xc - bw / 2, -H / 2 + 0.02, xc + bw / 2, -H / 2 + 0.0215, (0, 0, 1))
            cv.rect(xc - bw / 2, H / 2 - 0.0135, xc + bw / 2, H / 2 - 0.012, (0, 0, 1))
            cv.char(f"{i + 1:02d}"[0], xc - 0.003, -H / 2 + 0.01, 0.007, (0, 1, 0))
            cv.char(f"{i + 1:02d}"[1], xc + 0.003, -H / 2 + 0.01, 0.007, (0, 1, 0))
        mk = cv.render("a4_banxin")
        rng = _rng(77)
        out = compose_book(mk, rng, 2048, "#dccdaa", aged=0.08, W=W, H=H)
        return ink_on(out, mk[:, :, 1], hexrgb("#8a2e26"))
    return f


def make_title_slip():
    """题签：白笺双框，「英橋王氏族譜」+ 小字「民國丙子重修」，笺心略黄。"""
    def f():
        W, H = 0.026, 0.12
        cv = Canvas(W, H, 1024, face=BOLD)
        cv.frame(-W / 2 + 0.0012, -H / 2 + 0.0012, W / 2 - 0.0012, H / 2 - 0.0012, 0.0007, (0, 0, 1))
        cv.frame(-W / 2 + 0.0024, -H / 2 + 0.0024, W / 2 - 0.0024, H / 2 - 0.0024, 0.00025, (0, 0, 1))
        cv.column(BOOK, -0.0012, H / 2 - 0.007, 0.0128, (1, 0, 0), pitch=1.08)
        cv.face = REG
        cv.column("民國丙子重修", 0.0072, -0.006, 0.0042, (0, 1, 0), pitch=1.05)
        mk = cv.render("a4_slip")
        rng = _rng(5)
        out = paper_bg(rng, 1024, "#e3d7bd", aged=0.1)
        out = ink_on(out, mk[:, :, 2] * 0.8, hexrgb("#4a3a2c"))
        out = ink_on(out, mk[:, :, 0], hexrgb(OLD_INK), rng=rng)
        out = ink_on(out, mk[:, :, 1] * 0.85, hexrgb("#3a2e26"), rng=rng)
        return scorch(out, rng, 1024, "bottom", amount=0.35)
    return f


def make_cover():
    """书衣：褪色靛蓝纸，纸纹 + 磨白边角 + 书脊（+X 侧，u 靠右）四眼针孔，水渍晕。无字（题签另贴）。"""
    def f():
        np = _np()
        size = 1024
        rng = _rng(6)
        out = wood_bg(rng, size, "#2f3f54", axis=1, amp=0.03)
        out = out + (streaks(rng, size, 0, size // 50) * 0.08)[:, :, None]
        xx, yy = edge_dist(size)
        n = fbm(rng, size, ((4, 0.5), (16, 0.5)))
        fade = np.clip((n - 0.45) * 2.5, 0, 1) * 0.35
        out = out * (1 - fade[:, :, None]) + fade[:, :, None] * hexrgb("#6a7a84")
        edge = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy))
        wear = np.clip(0.03 - edge + (n - 0.5) * 0.03, 0, 1) / 0.03
        out = out * (1 - wear[:, :, None] * 0.6) + wear[:, :, None] * 0.6 * hexrgb("#8a8a80")
        for y in (0.13, 0.38, 0.62, 0.87):                                           # 针孔
            hole = (np.hypot((xx - 0.935) * 1.44, yy - y) < 0.008).astype(float)
            out = out * (1 - hole[:, :, None] * 0.8)
        return np.clip(out, 0, 1)
    return f


def make_seal():
    """印文「英橋王氏」：朱文方印（字朱、底留纸），边框残破；骑缝 / 书衣用。"""
    def f():
        np = _np()
        S = 0.04
        cv = Canvas(S, S, 1024, face=BOLD)
        s = 0.0165
        cv.column(SEAL_TEXT[:2], 0.0092, S / 2 - 0.003, s, (1, 0, 0), pitch=1.02)
        cv.column(SEAL_TEXT[2:], -0.0092, S / 2 - 0.003, s, (1, 0, 0), pitch=1.02)
        cv.frame(-S / 2 + 0.0008, -S / 2 + 0.0008, S / 2 - 0.0008, S / 2 - 0.0008, 0.0016, (1, 0, 0))
        mk = cv.render("a4_seal")
        rng = _rng(9)
        out = paper_bg(rng, 1024, "#e2d4ba", aged=0.04)
        n = fbm(rng, 1024, ((20, 0.5), (70, 0.5)))
        red = mk[:, :, 0] * (n > 0.22) * (rng.random((1024, 1024)) > 0.05)
        return ink_on(out, red * 0.9, hexrgb("#a8402e"))
    return f


def make_jp_strip():
    """日军封条（0.62 × 0.085，横贴门缝；当时日文横写右起）：「大日本軍永嘉警備隊」「封」「昭和十六年四月廿九日」+ 骑缝检印。"""
    def f():
        W, H = 0.62, 0.085
        cv = Canvas(W, H, 2048, face=BOLD)
        cv.row_rtl("封", 0.0, 0.002, 0.05, (1, 0, 0))
        cv.face = REG
        cv.row_rtl("昭和十六年四月廿九日", 0.16, 0.0, 0.016, (1, 0, 0), pitch=1.08)
        cv.row_rtl("大日本軍永嘉警備隊", -0.17, 0.0, 0.017, (1, 0, 0), pitch=1.08)
        cv.frame(-W / 2 + 0.008, -H / 2 + 0.006, W / 2 - 0.008, H / 2 - 0.006, 0.0012, (0, 0, 1))
        cv.disc(0.05, -0.004, 0.018, rgb=(0, 1, 0))
        cv.disc(0.05, -0.004, 0.0155, rgb=(0, 0, 0), z=0.0015)
        cv.char("檢", 0.05, -0.004, 0.017, (0, 1, 0))
        mk = cv.render("a4_jpstrip")
        rng = _rng(16)
        out = paper_bg(rng, 2048, "#e6dfcf", aged=0.04)
        out = ink_on(out, mk[:, :, 2] * 0.6, hexrgb("#7a2a22"))
        out = ink_on(out, mk[:, :, 0], hexrgb("#141210"), rng=rng)
        n = fbm(rng, 2048, ((30, 1.0),))
        return ink_on(out, mk[:, :, 1] * (n > 0.25) * 0.85, hexrgb("#a83a2c"))
    return f


def make_jp_stamp():
    """红色检印（PROP_A4_SearchSeal 的 Stamp）：圆印「檢査濟」+ 下方「警備隊」。"""
    def f():
        S = 0.048
        cv = Canvas(S, S, 1024, face=BOLD)
        cv.disc(0, 0, S * 0.47, rgb=(1, 0, 0))
        cv.disc(0, 0, S * 0.42, rgb=(0, 0, 0), z=0.0015)
        cv.column("檢査濟", 0, S * 0.36, 0.0085, (1, 0, 0), pitch=1.02)
        cv.rect(-S * 0.3, -S * 0.22, S * 0.3, -S * 0.2, (1, 0, 0), z=0.002)
        cv.row_rtl("警備隊", 0, -S * 0.31, 0.0058, (1, 0, 0), pitch=1.05)
        mk = cv.render("a4_jpstamp")
        rng = _rng(17)
        out = paper_bg(rng, 1024, "#e6dfcf", aged=0.03)
        n = fbm(rng, 1024, ((25, 0.5), (80, 0.5)))
        return ink_on(out, mk[:, :, 0] * (n > 0.2) * 0.92, hexrgb("#a83a2c"))
    return f


def make_ledger():
    """押收品目录（登记簿跨页 0.44 × 0.30）：右页标题 + 竖格表（番號 / 品名 / 數量 / 備考），左页署名栏 + 检印。
    钢笔细字（与毛笔谱页区分），「族譜　未發見」一栏红铅笔圈。"""
    def f():
        W, H = 0.44, 0.30
        cv = Canvas(W, H, 2048, face=REG)
        cv.rect(-0.002, -H / 2, 0.002, H / 2, (0, 0, 1))
        x0, x1, y0, y1 = 0.012, W / 2 - 0.012, -H / 2 + 0.016, H / 2 - 0.016
        cv.frame(x0, y0, x1, y1, 0.0012, (0, 0, 1))
        yt = cv.column(LEDGER_TITLE[0], x1 - 0.016, y1 - 0.012, 0.016, (1, 0, 0), pitch=1.1)
        cv.column(LEDGER_TITLE[1], x1 - 0.04, y1 - 0.012, 0.0085, (1, 0, 0), pitch=1.06)
        cv.column(LEDGER_TITLE[2], x1 - 0.054, y1 - 0.012, 0.0085, (1, 0, 0), pitch=1.06)
        gx1 = x1 - 0.066
        heads = ["番號", "品名", "數量", "備考"]
        rows_y = [y1, y1 - 0.03, y1 - 0.12, y1 - 0.17, y0]
        for y in rows_y[1:-1]:
            cv.rect(x0, y - 0.0005, gx1, y + 0.0005, (0, 0, 1))
        cw = (gx1 - x0) / 8
        for k in range(9):
            x = gx1 - k * cw
            cv.rect(x - 0.0005, y0, x + 0.0005, y1, (0, 0, 1))
        x = gx1 - cw / 2
        for hk, h in enumerate(heads):
            cv.column(h, x, rows_y[hk] - 0.005 if hk else y1 - 0.006, 0.008, (1, 0, 0), pitch=1.04)
        for k, (no, name, qty, note) in enumerate(LEDGER_ROWS):
            x = gx1 - cw * (k + 1.5)
            cv.column(no, x, y1 - 0.008, 0.0095, (1, 0, 0))
            cv.column(name, x, rows_y[1] - 0.006, 0.0095, (1, 0, 0), pitch=1.05)
            if qty:
                cv.column(qty, x, rows_y[2] - 0.006, 0.0085, (1, 0, 0), pitch=1.05)
            if note:
                cv.column(note, x, rows_y[3] - 0.006, 0.0085, (0, 1, 0) if name == "族譜" else (1, 0, 0), pitch=1.05)
            if name == "族譜":
                cv.disc(x, rows_y[3] - 0.022, 0.009, 0.026, rgb=(0, 1, 0))
                cv.disc(x, rows_y[3] - 0.022, 0.0078, 0.0245, rgb=(0, 0, 0), z=0.0015)
                cv.column(note, x, rows_y[3] - 0.006, 0.0085, (0, 1, 0), pitch=1.05)
        lx1 = -0.012                                                                  # 左页：署名栏
        cv.frame(-W / 2 + 0.012, y0, lx1, y1, 0.0012, (0, 0, 1))
        cv.column("右之通押收ス", lx1 - 0.016, y1 - 0.012, 0.011, (1, 0, 0), pitch=1.06)
        cv.column("搜索責任者", lx1 - 0.04, y1 - 0.012, 0.009, (1, 0, 0), pitch=1.06)
        cv.column("陸軍少尉", lx1 - 0.058, y1 - 0.06, 0.009, (1, 0, 0), pitch=1.06)
        cv.column("通譯　趙", lx1 - 0.078, y1 - 0.06, 0.009, (1, 0, 0), pitch=1.06)
        cv.disc(lx1 - 0.058, y1 - 0.15, 0.011, rgb=(0, 1, 0))
        cv.disc(lx1 - 0.058, y1 - 0.15, 0.009, rgb=(0, 0, 0), z=0.0015)
        cv.char("檢", lx1 - 0.058, y1 - 0.15, 0.01, (0, 1, 0))
        mk = cv.render("a4_ledger")
        rng = _rng(18)
        np = _np()
        out = paper_bg(rng, 2048, "#e0d8c4", aged=0.05)
        out = ink_on(out, mk[:, :, 2] * 0.7, hexrgb("#6a8a9a"))                       # 印刷格线（淡蓝）
        out = ink_on(out, mk[:, :, 0] * 0.9, hexrgb("#1c2230"), rng=rng)              # 钢笔蓝黑
        return ink_on(out, mk[:, :, 1] * 0.85, hexrgb("#b0402c"), rng=rng)
    return f


def hand_column(cv, text, x, ytop, s, rgb, rng, pitch=1.05):
    """「手写」竖列：每字略大小不一、左右摆动、微斜。"""
    y = ytop
    for ch in text:
        if ch == "　":
            y -= s * pitch
            continue
        ss = s * rng.uniform(0.9, 1.08)
        ob = cv.char(ch, x + rng.uniform(-0.06, 0.06) * s, y - ss / 2, ss, rgb, sx=rng.uniform(0.92, 1.05))
        ob.rotation_euler = (0, 0, math.radians(rng.uniform(-4, 4)))
        y -= ss * pitch * rng.uniform(0.95, 1.03)


def make_letter():
    """信（八行笺 0.17 × 0.25：朱丝栏八行，信纸淡黄）：父亲王世清手书，庚辰（民国二十九年）冬。"""
    def f():
        W, H = 0.17, 0.25
        cv = Canvas(W, H, 2048, face=LIGHT)
        x0, x1, y0, y1 = -W / 2 + 0.012, W / 2 - 0.012, -H / 2 + 0.018, H / 2 - 0.022
        cv.frame(x0, y0, x1, y1, 0.0011, (0, 1, 0))
        pitch = (x1 - x0) / 8
        for i in range(1, 8):
            x = x1 - pitch * i
            cv.rect(x - 0.0004, y0, x + 0.0004, y1, (0, 1, 0))
        r = random.Random(1940)
        for k, t in enumerate(LETTER):
            hand_column(cv, t, x1 - pitch * (k + 0.5), y1 - 0.004 - (0.0 if k == 0 else 0.0), 0.0138, (1, 0, 0), r)
        mk = cv.render("a4_letter")
        rng = _rng(19)
        np = _np()
        out = paper_bg(rng, 2048, "#e4d8bc", aged=0.1)
        out = ink_on(out, mk[:, :, 1] * 0.8, hexrgb("#b0503a"))
        out = ink_on(out, mk[:, :, 0], hexrgb("#1a1612"), rng=rng)
        xx, yy = edge_dist(2048)                                                    # 三折折痕
        for v in (1 / 3, 2 / 3):
            crease = np.exp(-((yy - v) / 0.004) ** 2)
            out = out * (1 - crease[:, :, None] * 0.12)
        return out
    return f


def make_photo_back():
    """照片背面（0.086 × 0.12，相纸背面米白、相馆蓝章）：父亲钢笔字。"""
    def f():
        W, H = 0.086, 0.12
        cv = Canvas(W, H, 1024, face=LIGHT)
        r = random.Random(1939)
        x = W / 2 - 0.014
        for t in PHOTO_BACK:
            if t:
                hand_column(cv, t, x, H / 2 - 0.012, 0.0085, (1, 0, 0), r)
            x -= 0.0125
        cv.face = BOLD
        cv.frame(-W / 2 + 0.006, -H / 2 + 0.008, -W / 2 + 0.03, -H / 2 + 0.03, 0.0008, (0, 1, 0))
        cv.column("永嘉", -W / 2 + 0.018, -H / 2 + 0.027, 0.006, (0, 1, 0), pitch=1.02)
        cv.column("照相", -W / 2 + 0.0105, -H / 2 + 0.027, 0.0035, (0, 1, 0), pitch=1.0)
        mk = cv.render("a4_photoback")
        rng = _rng(20)
        out = paper_bg(rng, 1024, "#ddd3bc", aged=0.06)
        out = ink_on(out, mk[:, :, 1] * 0.6, hexrgb("#4a5a7a"))
        return ink_on(out, mk[:, :, 0] * 0.92, hexrgb("#1c2028"), rng=rng)
    return f


def make_envelope():
    """信封（牛皮纸 0.12 × 0.17）：中间「王硯吾兒親啓」，左下「父緘」，红框。"""
    def f():
        W, H = 0.12, 0.17
        cv = Canvas(W, H, 1024, face=LIGHT)
        cv.frame(-0.018, -H / 2 + 0.02, 0.018, H / 2 - 0.016, 0.0012, (0, 1, 0))
        r = random.Random(41)
        hand_column(cv, ENVELOPE[0], 0.0, H / 2 - 0.022, 0.0175, (1, 0, 0), r)
        hand_column(cv, ENVELOPE[1], -0.036, -0.02, 0.011, (1, 0, 0), r)
        mk = cv.render("a4_envelope")
        rng = _rng(21)
        out = wood_bg(rng, 1024, "#a08a64", axis=0, amp=0.03)
        out = ink_on(out, mk[:, :, 1] * 0.75, hexrgb("#9a3a2c"))
        out = ink_on(out, mk[:, :, 0], hexrgb("#1a1612"), rng=rng)
        return mud(out, rng, 1024, boot=False)
    return f


MARK_CELLS = ["一", "二", "三", "四", "五", "wall", "well", "plaque"]
MARK_BG = {"wall": "#bdb6a4", "well": "#85847b", "plaque": "#3e2f24"}


def make_marks():
    """藏点暗记图集（4 × 2 格，每格 0.1 m）：上排 一二三 四 / 下排 五 + 夹墙 / 井 / 匾 三种记号。粉笔白，底色 = 所贴表面。"""
    def f():
        np = _np()
        C = 0.1
        cv = Canvas(4 * C, 2 * C, 1024, face=BOLD)
        r = random.Random(7)
        for k, key in enumerate(MARK_CELLS):
            cx = -1.5 * C + (k % 4) * C
            cy = 0.5 * C - (k // 4) * C
            if len(key) == 1:
                ob = cv.char(key, cx, cy, 0.07, (1, 0, 0))
                ob.rotation_euler = (0, 0, math.radians(r.uniform(-8, 8)))
            elif key == "wall":                                                       # 圆圈 + 一竖（「此处有物」）
                cv.disc(cx, cy, 0.03, rgb=(1, 0, 0))
                cv.disc(cx, cy, 0.024, rgb=(0, 0, 0), z=0.0015)
                cv.rect(cx - 0.003, cy - 0.04, cx + 0.003, cy + 0.04, (1, 0, 0), z=0.002)
            elif key == "well":                                                       # 三道短横（三尺下）
                for j in range(3):
                    cv.rect(cx - 0.025 + r.uniform(-0.003, 0.003), cy + 0.02 - j * 0.02, cx + 0.025, cy + 0.025 - j * 0.02, (1, 0, 0))
            else:                                                                     # 匾：上指的折角
                cv.poly([(cx - 0.03, cy - 0.025), (cx, cy + 0.03), (cx + 0.03, cy - 0.025), (cx + 0.022, cy - 0.025),
                         (cx, cy + 0.016), (cx - 0.022, cy - 0.025)], (1, 0, 0))
        mk = cv.render("a4_marks")
        rng = _rng(22)
        size = 1024
        out = np.zeros((size, size, 3))
        h = size // 2
        w = size // 4
        for k, key in enumerate(MARK_CELLS):
            bg = MARK_BG.get(key, "#6c6a63")
            tile = stone_bg(rng, max(h, w), bg, amp=0.05)[:h, :w]
            r0 = h if k < 4 else 0
            c0 = (k % 4) * w
            out[r0:r0 + h, c0:c0 + w] = tile
        chalk = mk[:, :, 0] * np.clip(0.6 + 0.6 * (rng.random((size, size)) - 0.3), 0, 1)
        return ink_on(out, chalk * 0.85, hexrgb("#e0ddd2"))
    return f


MAKERS = {
    "Preface": make_full((PREFACE[:7], PREFACE[7:]), "text", 1, "譜序", 1, seed=11),
    "Lineage": make_full((CHART_MODERN, CHART_BRANCH), "chart", 2, "世系圖", 12, seed=12),
    "Biography": make_full((BIO[:4], BIO[5:]), "text", 3, "行傳", 20, seed=13),
    "FatherPage": make_full((FATHER[:8], FATHER[8:]), "text", 3, "行傳", 21, smear_col=FATHER_SMEAR_COL, seed=14),
    "BanXin": make_banxin(), "TitleSlip": make_title_slip(), "Cover": make_cover(), "SealMark": make_seal(),
    "JpSealStrip": make_jp_strip(), "JpStamp": make_jp_stamp(), "JpLedger": make_ledger(),
    "Letter": make_letter(), "PhotoBack": make_photo_back(), "Envelope": make_envelope(), "HideMarks": make_marks(),
}
for _i in range(12):
    MAKERS[f"Page_{_i + 1:02d}"] = make_page(_i)

# 贴图 → 存放的资产（第一个是主位置；其余是同一张图的副本，给别的资产用）
HOMES = {
    "Preface": [("Props", "PROP_A4_Genealogy_1941")], "Lineage": [("Props", "PROP_A4_Genealogy_1941")],
    "Biography": [("Props", "PROP_A4_Genealogy_1941")], "FatherPage": [("Props", "PROP_A4_Genealogy_1941")],
    "TitleSlip": [("Props", "PROP_A4_Genealogy_1941")], "Cover": [("Props", "PROP_A4_Genealogy_1941")],
    "SealMark": [("Props", "PROP_A4_Genealogy_1941")], "BanXin": [("Props", "PROP_ScatteredPages")],
    "JpSealStrip": [("Props", "PROP_A4_SearchSeal"), ("Props", "PROP_JapaneseSearchKit")],
    "JpStamp": [("Props", "PROP_A4_SearchSeal")], "JpLedger": [("Props", "PROP_JapaneseSearchKit")],
    "Letter": [("Props", "PROP_A4_PhotoEnvelope"), ("Environments", "ENV_Shrine_Ruin_1941")],
    "PhotoBack": [("Props", "PROP_A4_PhotoEnvelope")], "Envelope": [("Props", "PROP_A4_PhotoEnvelope")],
    "HideMarks": [("Environments", "ENV_Hide_Wall"), ("Environments", "ENV_Hide_Well"), ("Environments", "ENV_Hide_Plaque")],
}
for _i in range(12):
    HOMES[f"Page_{_i + 1:02d}"] = [("Props", "PROP_ScatteredPages")]


def tmat(key, cat, asset, rough=0.9):
    """生成（或取缓存）贴图，存进 <cat>/<asset>/T_A4_<key>_D.png，返回材质 M_A4T_<key>。"""
    img = save_to(arr(key), cat, asset, key)
    return tex_mat(f"M_A4T_{key}", img, rough)


def _get(name):
    return bpy.context.scene.objects.get(name)


def set_mat(ob, old, new):
    """把物体里名为 old 的材质槽换成 new；返回是否换到。"""
    me = ob.data
    hit = False
    for i, m in enumerate(me.materials):
        if m is not None and m.name == old:
            me.materials[i] = new
            hit = True
    return hit


def _orig(name):
    return E._orig(name)


def plain_mat(name, hexc):
    K.PALETTE.setdefault(name, hexc)
    return K.get_mat(name)


# ====================================================================== 包装：PROP_ScatteredPages
def wrap_pages(orig):
    def fn():
        orig()
        rots = E.page_rotations()
        W, Hh = 0.09, 0.125
        for i in range(12):
            p = _get(f"Page_{i + 1:02d}")
            if p is None or p.type != "MESH":
                continue
            strip_faces(p, "M_A4_Ink")                                                # 墨行几何换成贴图
            m = tmat(f"Page_{i + 1:02d}", "Props", "PROP_ScatteredPages", 0.92)
            for old in ("M_A4_Paper", "M_A4_PaperOld"):
                set_mat(p, old, m)
            me = p.data
            if not me.uv_layers:
                me.uv_layers.new()
            uvl = me.uv_layers.active.data
            R = Matrix.Rotation(math.radians(-rots[i]), 3, "Z")
            for poly in me.polygons:
                for li in poly.loop_indices:
                    c = R @ me.vertices[me.loops[li].vertex_index].co
                    uvl[li].uv = ((c.x + W) / (2 * W), (c.y + Hh) / (2 * Hh))
            p["texture"] = f"T_A4_Page_{i + 1:02d}_D"
        save_to(arr("BanXin"), "Props", "PROP_ScatteredPages", "BanXin")
    return fn


# ====================================================================== 包装：ENV_Shrine_Ruin_1941（空谱匣里的信）
def letter_mesh(name, W, H, mat, back_mat, fold_deg=28.0):
    """对折的信：下半平放，上半沿折线翘起 fold_deg；UV 0..1 覆盖整张（v=0.5 在折线），背面另一层纸色。"""
    h = H / 2
    a = math.radians(fold_deg)
    top = [(-W / 2, 0, 0), (W / 2, 0, 0), (W / 2, h * math.cos(a), h * math.sin(a)), (-W / 2, h * math.cos(a), h * math.sin(a))]
    bot = [(-W / 2, -h, 0), (W / 2, -h, 0), (W / 2, 0, 0), (-W / 2, 0, 0)]
    verts = bot + top
    faces = [[0, 1, 2, 3], [4, 5, 6, 7]]
    uvs = [[(0, 0), (1, 0), (1, 0.5), (0, 0.5)], [(0, 0.5), (1, 0.5), (1, 1), (0, 1)]]
    ob = mesh_obj(name, verts, faces, uvs, mat)
    off = -0.0006
    bv = [(x, y, z + off) for x, y, z in bot] + [(x, y - off * math.sin(a), z + off * math.cos(a)) for x, y, z in top]
    mesh_obj(name + "_Back", bv, [[3, 2, 1, 0], [7, 6, 5, 4]], [[(0, 0)] * 4, [(0, 0)] * 4], back_mat, parent=ob)
    return ob


def wrap_ruin(orig):
    def fn():
        orig()
        m = tmat("Letter", "Environments", "ENV_Shrine_Ruin_1941", 0.92)
        back = plain_mat("M_A4T_PaperBack", "#d8ccb0")
        ob = letter_mesh("INT_Letter", 0.17 * 0.62, 0.25 * 0.62, m, back)        # 八行笺按比例缩小（信纸较小，折一折塞在匣底）
        a = _get("ANCHOR_search_letter")
        ob.location = tuple(a.location) if a is not None else E.LETTER_POS
        ob.rotation_euler = (0, 0, math.radians(25 + 180))
        ob["interaction"] = "H5"
    return fn


# ====================================================================== 包装：藏点暗记（粉笔编号 + 记号）
def mark_quad(name, cell, x0, x1, z0, z1, y, mat, parent=None):
    k = MARK_CELLS.index(cell)
    u0, u1 = (k % 4) / 4, (k % 4 + 1) / 4
    v0, v1 = (0.5, 1.0) if k < 4 else (0.0, 0.5)
    pad = 0.12 / 4
    return quad_xz(name, x0, x1, z0, z1, y, mat, uv=(u0 + pad, v0 + pad * 2, u1 - pad, v1 - pad * 2), parent=parent)


def wrap_marks(asset):
    def wrap(orig):
        def fn():
            orig()
            m = tmat("HideMarks", "Environments", asset, 0.95)
            if asset == "ENV_Hide_Wall":
                for k in range(5):
                    b = _get(f"INT_Brick_{k + 1:02d}")
                    if b is not None:
                        mark_quad(f"NOCOL_TXT_BrickNo_{k + 1:02d}", "一二三四五"[k], 0.2, 0.25, -0.025, 0.025, -0.0008, m, parent=b)
                mark_quad("NOCOL_TXT_Mark_Wall", "wall", 0.42, 0.52, 1.1, 1.2, -0.4135, m)
            elif asset == "ENV_Hide_Well":
                rs = _get("Rim_Stone")
                if rs is not None:
                    ys = min(v.co.y for v in rs.data.vertices) - 0.0008
                    mark_quad("NOCOL_TXT_Mark_Well", "well", -0.05, 0.05, 0.08, 0.18, ys, m, parent=rs)
            else:
                mark_quad("NOCOL_TXT_Mark_Plaque", "plaque", 1.92, 2.0, 3.003, 3.078, -0.2008, m)
        return fn
    return wrap


# ====================================================================== 包装：第四幕道具（rupu_a4_props，可能还没生成 → 缺什么跳过什么）
def wrap_search_seal(orig):
    def fn():
        orig()
        st = _get("Strip")
        if st is not None:
            set_mat(st, "M_A4P_SealStrip", tmat("JpSealStrip", "Props", "PROP_A4_SearchSeal", 0.95))
        sp = _get("Stamp")
        if sp is not None:
            set_mat(sp, "M_A4P_SealRed", tmat("JpStamp", "Props", "PROP_A4_SearchSeal", 0.9))
    return fn


def wrap_photo_envelope(orig):
    def fn():
        orig()
        a = "PROP_A4_PhotoEnvelope"
        env = _get("Envelope")
        if env is not None:
            set_mat(env, "M_A4P_Kraft", tmat("Envelope", "Props", a, 0.95))
        back = _get("NOCOL_Photo_Back")
        if back is not None:
            set_mat(back, "M_A4P_PhotoBack", tmat("PhotoBack", "Props", a, 0.85))
        front = _get("NOCOL_Photo_Front")
        src = os.path.join(asset_dir("Props", "PROP_FatherPhoto"), "T_FatherPhoto_D.png")
        if front is not None and os.path.exists(src):                                 # 照片正面：复用第一幕父亲照片（拷一份到本资产）
            import shutil
            dst = os.path.join(asset_dir("Props", a), "T_A4_PhotoFront_D.png")
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copyfile(src, dst)
            img = bpy.data.images.load(dst, check_existing=False)
            set_mat(front, "M_A4P_PhotoFront", tex_mat("M_A4T_PhotoFront", img, 0.6))
        # 信：展开平放在信封右边（0..1 UV，背面纸色）；ANCHOR_Letter 读信时拿起的位置
        m = tmat("Letter", "Props", a, 0.92)
        bk = plain_mat("M_A4T_PaperBack", "#d8ccb0")
        L = mesh_obj("Letter", [(-0.085, -0.125, 0.0006), (0.085, -0.125, 0.0006), (0.085, 0.125, 0.0006), (-0.085, 0.125, 0.0006)],
                     [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, 1), (0, 1)]], m)
        mesh_obj("Letter_Back", [(-0.085, 0.125, 0.0001), (0.085, 0.125, 0.0001), (0.085, -0.125, 0.0001), (-0.085, -0.125, 0.0001)],
                 [[0, 1, 2, 3]], [[(0, 1), (1, 1), (1, 0), (0, 0)]], bk, parent=L)
        L.location = (0.25, 0.02, 0.0)
        L["interaction"] = "H5"
    return fn


def wrap_genealogy_1941(orig):
    def fn():
        orig()
        a = "PROP_A4_Genealogy_1941"
        sl = _get("Title_Slip")
        if sl is not None:
            set_mat(sl, "M_A4P_Slip", tmat("TitleSlip", "Props", a, 0.9))
        cov = _get("Cover")
        if cov is not None:                                                           # 书衣贴图：盖在前封上面一层（轮廓同前封，水渍几何仍压在上面）
            W, D, HB = 0.13, 0.09, 0.044
            pts = [(-W + 0.03, -D), (W, -D), (W, D), (-W, D), (-W, -D + 0.025)]
            m = tmat("Cover", "Props", a, 0.9)
            mesh_obj("NOCOL_TXT_Cover", [(x, y, HB + 0.0002) for x, y in pts], [[0, 1, 2, 3, 4]],
                     [[((x + W) / (2 * W), (y + D) / (2 * D)) for x, y in pts]], m, parent=cov)
            sm = tmat("SealMark", "Props", a, 0.9)                                    # B7 钤印位：题签下方书衣上一方朱印
            quad_xy("NOCOL_TXT_SealMark", -0.112, -0.088, -0.07, -0.046, HB + 0.0004, sm, parent=cov)
        pages = [("Preface", 1), ("Lineage", 2), ("FatherPage", 3)]
        for key, k in pages:
            p = _get(f"Page_Loose_0{k}")
            if p is None:
                continue
            co = [v.co for v in p.data.vertices]
            top = max(c.z for c in co)
            m = tmat(key, "Props", a, 0.92)
            # 散页是转过的长方形：用四个最外角点做面片（顶点已带旋转），UV 按页面局部轴
            rz = {1: 6, 2: -4, 3: 3}[k]
            sx, sy = {1: (0.12, 0.08), 2: (0.11, 0.08), 3: (0.11, 0.082)}[k]
            R = Matrix.Rotation(math.radians(rz), 3, "Z")
            pts = [R @ Vector((x, y, top + 0.00005)) for x, y in ((-sx, -sy), (sx, -sy), (sx, sy), (-sx, sy))]
            mesh_obj(f"NOCOL_TXT_Page_Loose_0{k}", [tuple(v) for v in pts], [[0, 1, 2, 3]],
                     [[(0, 0), (1, 0), (1, 1), (0, 1)]], m, parent=p)
        save_to(arr("Biography"), "Props", a, "Biography")
    return fn


def wrap_search_kit(orig):
    def fn():
        orig()
        a = "PROP_JapaneseSearchKit"
        lo = _get("Ledger_Open")
        if lo is not None:
            strip_faces(lo, "M_A4_Ink")
            strip_faces(lo, "M_A4_SealRed")                                           # 检印已画进贴图
            quad_xy("NOCOL_TXT_Ledger", -0.21, 0.21, -0.14, 0.14, 0.01245, tmat("JpLedger", "Props", a, 0.92), parent=lo)
        ss = _get("Seal_Strip")
        if ss is not None:
            m = tmat("JpSealStrip", "Props", a, 0.95)
            for k, rz in enumerate((30, -30)):
                q = quad_xy(f"NOCOL_TXT_SealStrip_{k + 1}", -0.3, 0.3, -0.04, 0.04, 0.0021 + 0.0003 * k, m, parent=ss)
                q.data.transform(Matrix.Rotation(math.radians(rz), 4, "Z"))
    return fn


# ====================================================================== 注册
def recipes():
    R = {}
    wraps = [("PROP_ScatteredPages", wrap_pages), ("ENV_Shrine_Ruin_1941", wrap_ruin),
             ("ENV_Hide_Wall", wrap_marks("ENV_Hide_Wall")), ("ENV_Hide_Well", wrap_marks("ENV_Hide_Well")),
             ("ENV_Hide_Plaque", wrap_marks("ENV_Hide_Plaque")),
             ("PROP_A4_SearchSeal", wrap_search_seal), ("PROP_A4_PhotoEnvelope", wrap_photo_envelope),
             ("PROP_A4_Genealogy_1941", wrap_genealogy_1941), ("PROP_JapaneseSearchKit", wrap_search_kit)]
    for name, wrap in wraps:
        try:
            cat, fn = _orig(name)
        except KeyError:
            print(f"[a4_text] 找不到原配方 {name}（道具模块还没写？），跳过")
            continue
        R[name] = (cat, wrap(fn))
    return R


# ====================================================================== 单独运行：全部贴图 + 总览
def write_all():
    out = {}
    for key, homes in HOMES.items():
        for cat, asset in homes:
            save_to(arr(key), cat, asset, key)
        out[key] = os.path.join(asset_dir(*homes[0]), f"T_A4_{key}_D.png")
    return out


def contact_sheet(path, cols=6, tile=320):
    np = _np()
    keys = list(HOMES.keys())
    rows = (len(keys) + cols - 1) // cols
    lab = 34
    Wp, Hp = cols * tile, rows * (tile + lab)
    sheet = np.full((Hp, Wp, 3), 0.16)
    # 标签遮罩（英文名，左对齐）
    cv = Canvas(Wp / 1000.0, Hp / 1000.0, max(Wp, Hp), face=BOLD)
    cv.W, cv.H = Wp / 1000.0, Hp / 1000.0
    for k, key in enumerate(keys):
        r, c = divmod(k, cols)
        x = -Wp / 2000.0 + c * tile / 1000.0 + 0.008
        y = Hp / 2000.0 - (r * (tile + lab) + tile + lab * 0.5) / 1000.0
        for j, ch in enumerate(f"T_A4_{key}_D"):
            cv.char(ch, x + j * 0.0105, y, 0.018, (1, 1, 1))
    mk = cv.render("a4_sheet_labels")
    S = max(Wp, Hp)
    # Canvas 渲出的是 S×S 方图，按非方形拉伸 → 采回 Wp×Hp
    yi = (np.arange(Hp)[:, None] * S / Hp).astype(int)
    xi = (np.arange(Wp)[None, :] * S / Wp).astype(int)
    labels = mk[yi, xi, 0]
    for k, key in enumerate(keys):
        r, c = divmod(k, cols)
        a = arr(key)
        n = a.shape[0]
        idx = (np.arange(tile) * n / tile).astype(int)
        t = a[idx][:, idx]
        y0 = Hp - (r * (tile + lab) + tile)
        sheet[y0:y0 + tile, c * tile:(c + 1) * tile] = t
    sheet = sheet * (1 - labels[:, :, None]) + labels[:, :, None] * 0.92
    img = bpy.data.images.new("a4_sheet", Wp, Hp, alpha=False)
    px = np.ones((Hp, Wp, 4), dtype=np.float32)
    px[:, :, :3] = np.clip(sheet, 0, 1)
    img.pixels.foreach_set(px.ravel())
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    img.filepath_raw = path
    img.file_format = "JPEG"
    img.save()
    print("[a4_text] 总览", path)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--sheet" in argv:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        write_all()
        contact_sheet(argv[argv.index("--sheet") + 1])
