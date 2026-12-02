"""
《入谱》第五幕 · 1945 修谱与巡游 · 文字贴图（Docs/入谱_第五幕_建模与场景方案_v1.md §5.2，约 20 张 → 实做 45 张）
（Blender bpy；由 build_yongchang.py 在 rupu_a5_props / rupu_a5_env / rupu_a5_cast 之后导入，recipes() 里同名配方覆盖原配方 = 「包装配方」）

做法同 rupu_a4_text：Blender 文字对象（宋体，只烘进贴图、不分发字体）+ Workbench 平光渲遮罩（R / G / B 三个通道 = 三种墨），
numpy 合成纸 / 布 / 木 / 石灰底色、墨色、做旧。文字只进贴图，不进网格。竖排右起（谱、祭文、告示、竖幅），门额横排右起。

贴图（T_A5_*_D.png，存在使用它的资产文件夹里）：
  PROP_Genealogy_Final：Slot_1..5 已有世系（沛 / 德 / 叔杲 / 秉之 / 世澤），Slot_Blank 空格；三个名字的写法（建模方案 §6.2，策划案 §5）
      Name_Father_A「王世清」注「民國三十年上海運輸線」（找到照片 + 信）/ _B 注「待考」（只有照片）/ _C 名下留一行空白（都没找到）；
      Name_Nameless_A「嘉靖三十九年守城義兵」注已知姓氏 / _B「無名」+ 空位；Name_WangYan「王硯」注「民國三十四年修譜」；
      TitleSlip 新题签「英橋王氏族譜 民國乙酉重修」；Colophon 谱跋 / 年款（整叶，UI 页面也用）；NameSlip 林阿婆儿子的名签（UI）
  PROP_Seal：SealMark 朱文「英橋王氏」（Stamp_Mark）
  PROP_A5_Eulogy：Eulogy 祭文；PROP_A5_StreetAltar：RoadAltar「路祭」；PROP_A5_OfferingCover：SkirtFace「奠」
  PROP_ParadeFlag_A/B/C：Flag_A「王」、Flag_B 牙旗「湯」、Flag_C 长幡「中元普渡」；PROP_DragonLantern：DragonFace_01..08「國泰民安風調雨順」
  PROP_A5_ProcessionPlacard：Placard「永昌堡中元巡境」；PROP_A5_RoadMark：RoadFlag「巡」；ENV_TempleFront：Caimen「中元巡境」；
  ENV_Street_Parade：StreetBanner_L「慶祝抗戰勝利」/ _R「中元普渡闔境平安」
  PROP_A5_SeekWall：Seek_01..06 寻人启事、ZhongyuanNotice 中元告示（右下角被雨打湿、字洇开）
  PROP_A5_OldSlogan：Slogan 日军占领时的旧标语「東亞新秩序建設」、LimeCover_01..03 石灰覆盖（旧字透出来）、Guangfu「慶祝光復」红纸
  PROP_A5_NamelessTablet：NamelessTablet「無名義士之位」；PROP_A5_RiverLantern：RiverLantern「平安」；
  PROP_A5_FlagPatch：PatchName「王」；PROP_A5_OldFlag：OldFlag 1941 残旗（褪红、旧血、弹孔焦边）；PROP_A5_Radio：RadioDial
  ENV_A5_ShrineSet：Banner_01..04 正厅新幡「慎終追遠」「重光」「河清海晏」「祭如在」

单独运行（全部贴图写进各资产文件夹 + 出贴图总览）：
  Blender -b --factory-startup -P Tools/blender/rupu_a5_text.py -- --sheet Docs/images/act5/text_sheet.jpg
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import rupu_kit as K           # noqa: E402
import rupu_a2_text as T2      # noqa: E402
import rupu_a4_text as T4      # noqa: E402

Canvas, save_tex, tex_mat, hexrgb, ink_on = T2.Canvas, T2.save_tex, T2.tex_mat, T2.hexrgb, T2.ink_on
paper_bg, wood_bg, fbm, streaks, stone_bg = T2.paper_bg, T2.wood_bg, T2.fbm, T2.streaks, T2.stone_bg
asset_dir, mesh_obj, quad_xy = T2.asset_dir, T2.mesh_obj, T2.quad_xy
REG, BOLD = T2.FACE_REGULAR, T2.FACE_BOLD
OLD_INK, FRESH_INK, BOOK, HALL = T4.OLD_INK, T4.FRESH_INK, T4.BOOK, T4.HALL
hand_column, leaf_frame, banxin, text_cols, compose_book, scorch = (T4.hand_column, T4.leaf_frame, T4.banxin, T4.text_cols,
                                                                   T4.compose_book, T4.scorch)


def _np():
    import numpy
    return numpy


def _rng(seed):
    return _np().random.default_rng(seed)


# ====================================================================== 内容（繁体）
SLOTS = ["十一世沛", "十二世德", "十二世叔杲", "二十四世秉之", "二十五世世澤"]
FATHER = {"A": ("王世清", "民國三十年", "上海運輸線"), "B": ("王世清", "待考", ""), "C": ("王世清", "", "")}
NAMELESS = {"A": ("嘉靖三十九年守城義兵", "陳林周", "鄭諸姓"), "B": ("無名", "", "")}
WANGYAN = ("王硯", "民國三十四年", "修譜")
COLOPHON = ["重修英橋王氏族譜跋", "辛巳兵燹祠毀譜散幸藏得全", "今歲光復合族重修補殘葉", "增入亡者之名以慰先靈",
            "世清公事有待考者闕之", "不敢妄書嘉靖守城義兵", "無名者留一行以俟後人", "民國三十四年歲次乙酉中元",
            "　裔孫硯謹跋　族長秉之鈐"]
EULOGY = ["維", "民國三十四年歲次乙酉七月", "十五日英橋王氏合族謹以", "剛鬣柔毛清酌庶饈致祭於", "守城殉難諸先靈及無名", "義士之前曰兵燹八載室廬",
          "為墟今幸光復重整祠宇名", "在譜者名不在譜者同此一", "盞尚饗"]
SEEK = [("尋人", "林阿生", "年二十二民國三十一年", "被抓夫未歸知其下落者", "請告永昌堡林氏"),
        ("尋夫", "周大水", "船戶民國三十年", "船被征未歸", "周氏泣告"),
        ("尋子", "陳小虎", "年九歲逃難失散", "左耳有痣", "陳宅重謝"),
        ("尋夫", "張阿明", "民國三十二年", "被拉去修工事", "妻張氏"),
        ("尋兄", "鄭阿四", "民國三十二年", "被抓去寧波", "弟鄭阿五"),
        ("尋人", "李秀英", "年十六逃難", "至今無音信", "李家")]
NOTICE = ["告示", "本年七月十五中元", "恢復巡境舊例", "路祭設於主街", "各家備燈隨隊", "闔境平安", "永昌堡同人公啓", "民國三十四年八月"]
SLOGAN = "東亞新秩序建設"
BANNERS = [("慎終追遠", "#e6e0d2", "#1a1714"), ("重光", "#9a3a2c", "#e2c88a"), ("河清海晏", "#9a3a2c", "#e2c88a"),
           ("祭如在", "#e6e0d2", "#1a1714")]
DRAGON = "國泰民安風調雨順"
NAME_SLIP = ("林阿生", "林阿婆之子", "民國三十一年被抓夫未歸")


# ====================================================================== 合成小工具
def compose(mk, bg, rng, size, inks):
    """mk 三通道遮罩 → 底色 bg（数组）上按 inks = [(通道, 颜色, 浓度), ...] 依次上墨。"""
    out = bg
    for ch, col, a in inks:
        out = ink_on(out, mk[:, :, ch] * a, hexrgb(col), rng=rng)
    return out


def cloth_bg(rng, size, hexc, amp=0.025):
    np = _np()
    base = wood_bg(rng, size, hexc, axis=0, amp=amp)
    base = base + (streaks(rng, size, 1, size // 50) * 0.12)[:, :, None]
    return np.clip(base, 0, 1)


def lacquer_bg(rng, size, hexc):
    np = _np()
    base = wood_bg(rng, size, hexc, axis=1, amp=0.02)
    return np.clip(base + (fbm(rng, size, ((6, 1.0),)) - 0.5)[:, :, None] * 0.04, 0, 1)


def wet_corner(out, rng, size, corner=(1.0, 0.0), r=0.32):
    """右下角雨水洇湿：颜色加深 + 一道水痕边。"""
    np = _np()
    yy, xx = np.mgrid[0:size, 0:size] / (size - 1)
    d = np.hypot(xx - corner[0], yy - corner[1]) + (fbm(rng, size, ((8, 0.6), (24, 0.4))) - 0.5) * 0.12
    m = np.clip((r - d) / 0.06, 0, 1)
    tide = np.clip(1 - np.abs(d - r) * 60, 0, 1)
    out = out * (1 - m[:, :, None] * 0.28)
    return out * (1 - tide[:, :, None] * 0.25)


_ARR = {}


def arr(key):
    if key not in _ARR:
        _ARR[key] = MAKERS[key]()
    return _ARR[key]


# ====================================================================== 贴图
def make_slot(lines, seed, fresh=False, blank=False, empty_box=False):
    """谱上一条竖格（0.022 × 0.14）：上大字（名 / 世次），下面双行小注（雙行小注）；fresh = 新墨（修谱人这次写的）。"""
    def f():
        W, H = 0.022, 0.14
        cv = Canvas(W, H, 1024, face=REG)
        rng = _rng(seed)
        cv.rect(-W / 2, -H / 2, -W / 2 + 0.0004, H / 2, (0, 0, 1))                        # 界行
        cv.rect(W / 2 - 0.0004, -H / 2, W / 2, H / 2, (0, 0, 1))
        if not blank:
            main, n1, n2 = lines
            s = min(0.0125, (H * 0.56) / max(1, len(main)) / 1.06)
            if fresh:
                y = H / 2 - 0.016
                hand_column(cv, main, 0.0, y, s, (1, 0, 0), rng, pitch=1.04)
                y -= s * 1.04 * len(main) + 0.004
            else:
                y = cv.column(main, 0.0, H / 2 - 0.016, s, (1, 0, 0), pitch=1.04) - 0.004
            ss = s * 0.45
            for x, t in ((0.0045, n1), (-0.0045, n2)):
                if t:
                    if fresh:
                        hand_column(cv, t, x, y, ss, (1, 0, 0), rng, pitch=1.02)
                    else:
                        cv.column(t, x, y, ss, (1, 0, 0), pitch=1.02)
            if empty_box:                                                                    # 空位：一个淡墨方框
                cv.frame(-0.006, -H / 2 + 0.012, 0.006, y - 0.004, 0.0004, (0, 1, 0))
        mk = cv.render(f"a5_slot_{seed}")
        out = paper_bg(rng, 1024, "#e6dcc4", aged=0.04)
        out = ink_on(out, mk[:, :, 2] * 0.5, hexrgb("#8a2e26"))
        out = ink_on(out, mk[:, :, 1] * 0.6, hexrgb("#5a4632"))
        out = ink_on(out, mk[:, :, 0], hexrgb(FRESH_INK if fresh else OLD_INK), rng=rng)
        return out
    return f


def make_title_slip():
    """新题签：白笺双框，「英橋王氏族譜」+ 小字「民國乙酉重修」（新墨）。"""
    def f():
        W, H = 0.026, 0.12
        cv = Canvas(W, H, 1024, face=BOLD)
        cv.frame(-W / 2 + 0.0012, -H / 2 + 0.0012, W / 2 - 0.0012, H / 2 - 0.0012, 0.0007, (0, 0, 1))
        cv.frame(-W / 2 + 0.0024, -H / 2 + 0.0024, W / 2 - 0.0024, H / 2 - 0.0024, 0.00025, (0, 0, 1))
        cv.column(BOOK, -0.0012, H / 2 - 0.007, 0.0128, (1, 0, 0), pitch=1.08)
        cv.face = REG
        cv.column("民國乙酉重修", 0.0072, -0.006, 0.0042, (0, 1, 0), pitch=1.05)
        mk = cv.render("a5_slip")
        rng = _rng(45)
        out = paper_bg(rng, 1024, "#efe8d8", aged=0.03)
        return compose(mk, out, rng, 1024, [(2, "#4a3a2c", 0.8), (0, FRESH_INK, 1.0), (1, "#2a2420", 0.9)])
    return f


def make_colophon():
    """谱跋 / 年款（整叶 0.36 × 0.25）：右半叶跋文、左半叶年款与署名，末尾一方朱印「英橋王氏」。新墨（手写）。"""
    def f():
        W, H = 0.36, 0.25
        cv = Canvas(W, H, 2048, face=REG)
        x0, x1, y0, y1 = -W / 2 + 0.012, W / 2 - 0.012, -H / 2 + 0.024, H / 2 - 0.016
        leaf_frame(cv, x0, y0, x1, y1)
        bw = 0.022
        banxin(cv, 0.0, bw, y0 + 0.0032, y1 - 0.0032, 4, "跋", 12)
        rng = _rng(34)
        for side, lines in ((1, COLOPHON[:5]), (-1, COLOPHON[5:])):
            tx0, tx1 = (bw / 2, x1 - 0.0032) if side > 0 else (x0 + 0.0032, -bw / 2)
            n = 8
            pitch = (tx1 - tx0) / n
            for i in range(1, n):
                x = tx1 - pitch * i
                cv.rect(x - 0.0003, y0 + 0.0032, x + 0.0003, y1 - 0.0032, (0, 0, 1))
            for i, t in enumerate(lines):
                hand_column(cv, t, tx1 - pitch * (i + 0.5), y1 - 0.01, 0.0124, (1, 0, 0), rng)
        cv.rect(-0.12, -0.085, -0.1, -0.065, (0, 1, 0))                                     # 朱印
        mk = cv.render("a5_colophon")
        out = compose_book(mk * _np().array([0, 0, 1]), rng, 2048, "#e2d6ba", aged=0.06)
        out = ink_on(out, mk[:, :, 0], hexrgb(FRESH_INK), rng=rng)
        return ink_on(out, mk[:, :, 1] * 0.9, hexrgb("#a8402e"))
    return f


def make_name_slip():
    """名签（UI / 名墙）：窄长白签，「林阿生」+ 两行小字。林阿婆不识谱，只认得儿子的名字。"""
    def f():
        W, H = 0.05, 0.2
        cv = Canvas(W, H, 1024, face=REG)
        rng = _rng(31)
        hand_column(cv, NAME_SLIP[0], 0.004, H / 2 - 0.02, 0.02, (1, 0, 0), rng)
        cv.column(NAME_SLIP[1], -0.012, H / 2 - 0.03, 0.0065, (1, 0, 0), pitch=1.04)
        cv.column(NAME_SLIP[2], 0.018, -0.0, 0.0055, (1, 0, 0), pitch=1.04)
        mk = cv.render("a5_nameslip")
        out = paper_bg(rng, 1024, "#ece4d2", aged=0.05)
        return ink_on(out, mk[:, :, 0], hexrgb(FRESH_INK), rng=rng)
    return f


def make_seal():
    def f():
        np = _np()
        S = 0.04
        cv = Canvas(S, S, 1024, face=BOLD)
        s = 0.0165
        cv.column("英橋", 0.0092, S / 2 - 0.003, s, (1, 0, 0), pitch=1.02)
        cv.column("王氏", -0.0092, S / 2 - 0.003, s, (1, 0, 0), pitch=1.02)
        cv.frame(-S / 2 + 0.0008, -S / 2 + 0.0008, S / 2 - 0.0008, S / 2 - 0.0008, 0.0016, (1, 0, 0))
        mk = cv.render("a5_seal")
        rng = _rng(19)
        out = paper_bg(rng, 1024, "#e8dcc4", aged=0.03)
        n = fbm(rng, 1024, ((20, 0.5), (70, 0.5)))
        red = mk[:, :, 0] * (n > 0.18) * (rng.random((1024, 1024)) > 0.03)
        return ink_on(out, red * 0.95, hexrgb("#b0402e"))
    return f


def make_columns(key, W, H, lines, bg, bgc, ink, s, size=1024, seed=0, face=REG, top=None, hand=False, rule=None,
                 frame=None, post=None, red_lines=()):
    """通用竖排右起：lines 每行一列。bg = paper / redpaper / cloth / lacquer / wood / lime / plaster。"""
    def f():
        cv = Canvas(W, H, size, face=face)
        rng = _rng(seed)
        n = len(lines)
        pitch = W * 0.86 / max(n, 1)
        x = W * 0.43 - pitch / 2
        for i, t in enumerate(lines):
            if t:
                ss = s * (1.25 if i in red_lines else 1.0)
                ch = (0, 1, 0) if i in red_lines else (1, 0, 0)
                yt = (H / 2 - H * 0.08) if top is None else top
                if hand:
                    hand_column(cv, t, x, yt, ss, ch, rng)
                else:
                    cv.column(t, x, yt, ss, ch, pitch=1.08)
            if rule and i < n - 1:
                cv.rect(x - pitch / 2 - 0.0005 * W / 0.1, -H / 2 + H * 0.04, x - pitch / 2 + 0.0005 * W / 0.1, H / 2 - H * 0.04, (0, 0, 1))
            x -= pitch
        if frame:
            cv.frame(-W / 2 + W * 0.03, -H / 2 + H * 0.03, W / 2 - W * 0.03, H / 2 - H * 0.03, min(W, H) * frame, (0, 0, 1))
        mk = cv.render(f"a5_{key}")
        base = BG[bg](rng, size, bgc)
        out = compose(mk, base, rng, size, [(2, rule or "#5a4632", 0.6), (0, ink, 1.0), (1, "#a8402e" if bg != "redpaper" else "#1a1512", 1.0)])
        return post(out, rng, size) if post else out
    return f


def make_big(key, W, H, text, bg, bgc, ink, size=1024, seed=0, face=BOLD, rtl=False, frame=None, frame_col=None, scale=0.8,
             small=None, post=None, at=None):
    """一个或一行大字（门额 / 灯面 / 旗 / 桌围）。rtl = 横排右起；否则多字竖排一列。small = (字, x, y, 字号) 落款。"""
    def f():
        cv = Canvas(W, H, size, face=face)
        rng = _rng(seed)
        n = len(text)
        cx, cy = at or (0.0, 0.0)
        if rtl:
            s = min(H * scale, W * 0.86 / (n * 1.12))
            cv.row_rtl(text, cx, cy, s, (1, 0, 0))
        elif n == 1:
            cv.char(text, cx, cy, min(W, H) * scale, (1, 0, 0))
        else:
            s = min(W * scale, H * 0.88 / (n * 1.1))
            cv.column(text, cx, cy + n * s * 1.1 / 2, s, (1, 0, 0), pitch=1.1)
        if small:
            t, x, y, ss = small
            cv.face = REG
            cv.column(t, x, y, ss, (0, 1, 0), pitch=1.05)
        if frame:
            b = min(W, H) * frame
            cv.frame(-W / 2 + b, -H / 2 + b, W / 2 - b, H / 2 - b, b * 0.6, (0, 0, 1))
        mk = cv.render(f"a5_{key}")
        base = BG[bg](rng, size, bgc)
        out = compose(mk, base, rng, size, [(2, frame_col or ink, 0.9), (0, ink, 1.0), (1, ink, 0.85)])
        return post(out, rng, size) if post else out
    return f


BG = {
    "paper": lambda rng, n, c: paper_bg(rng, n, c, aged=0.06),
    "redpaper": lambda rng, n, c: paper_bg(rng, n, c, aged=0.03),
    "cloth": lambda rng, n, c: cloth_bg(rng, n, c),
    "lacquer": lambda rng, n, c: lacquer_bg(rng, n, c),
    "wood": lambda rng, n, c: wood_bg(rng, n, c, axis=0, amp=0.05),
    "lime": lambda rng, n, c: paper_bg(rng, n, c, aged=0.1),
    "plaster": lambda rng, n, c: stone_bg(rng, n, c, amp=0.05),
}


def make_slogan():
    """旧标语（2.8 × 0.6 灰墙）：占领时期刷的大字「東亞新秩序建設」，黑字红边框，墙皮剥落、雨水流痕。"""
    def f():
        W, H = 2.8, 0.6
        cv = Canvas(W, H, 2048, face=BOLD)
        n = len(SLOGAN)
        s = min(H * 0.72, W * 0.92 / (n * 1.1))
        for i, ch in enumerate(SLOGAN):
            cv.char(ch, -W / 2 + W * 0.04 + s * 0.55 + i * s * 1.1, 0.0, s, (1, 0, 0))     # 横排左起（日本当时的写法）
        cv.frame(-W / 2 + 0.03, -H / 2 + 0.03, W / 2 - 0.03, H / 2 - 0.03, 0.025, (0, 1, 0))
        mk = cv.render("a5_slogan")
        rng = _rng(37)
        out = stone_bg(rng, 2048, "#b8b2a2", amp=0.06)
        np = _np()
        peel = (fbm(rng, 2048, ((10, 0.6), (40, 0.4))) > 0.62).astype(float)
        drip = streaks(rng, 2048, 0, 2048 // 6) * 4
        out = ink_on(out, mk[:, :, 0] * (1 - peel) * 0.92, hexrgb("#1e1c1a"), rng=rng)
        out = ink_on(out, mk[:, :, 1] * (1 - peel) * 0.85, hexrgb("#7a3226"))
        return np.clip(out - np.clip(drip, 0, 0.12)[:, :, None], 0, 1)
    return f


def make_lime(i):
    """石灰覆盖第 i 段（0.98 × 0.72）：石灰刷得薄，刷痕横向，底下旧字（对应那三分之一）淡淡透出——光复不是覆盖，是留下痕迹。"""
    def f():
        np = _np()
        full = arr("Slogan")
        S = full.shape[0]
        a, b = int(S * (0.0 + i / 3.0 * 0.995)), int(S * min(1.0, (i + 1) / 3.0 * 0.995 + 0.01))
        part = full[:, a:b]
        yi = (np.arange(1024) * part.shape[0] / 1024).astype(int)
        xi = (np.arange(1024) * part.shape[1] / 1024).astype(int)
        part = part[yi][:, xi]
        rng = _rng(60 + i)
        lime = paper_bg(rng, 1024, "#ece9e0", aged=0.04)
        strokes = np.clip(streaks(rng, 1024, 1, 1024 // 12) * 5 + 0.55, 0, 1)            # 横向刷痕：薄的地方透底
        cover = np.clip(0.72 + 0.25 * strokes, 0, 0.97)
        return lime * cover[:, :, None] + part * (1 - cover[:, :, None])
    return f


def make_old_flag():
    """1941 残旗（1.0 × 1.4）：褪红布、靠杆一侧黑旗袖、纸色圆心「王」，旧血渍（深褐）、两处弹孔四周焦黑、下角磨烂。"""
    def f():
        np = _np()
        W, H = 1.0, 1.4
        cv = Canvas(W, H, 1024, face=BOLD)
        cv.rect(-W / 2, -H / 2, -W / 2 + 0.07, H / 2, (0, 0, 1))
        cv.disc(0.03, 0.12, 0.28, rgb=(0, 1, 0))
        cv.char("王", 0.03, 0.12, 0.4, (1, 0, 0), z=0.003)
        mk = cv.render("a5_oldflag")
        rng = _rng(41)
        out = cloth_bg(rng, 1024, "#7e4a3a", amp=0.03)
        out = ink_on(out, mk[:, :, 2], hexrgb("#24211e"))
        out = ink_on(out, mk[:, :, 1], hexrgb("#c8bca2"))
        out = ink_on(out, mk[:, :, 0], hexrgb("#1a1714"))
        yy, xx = np.mgrid[0:1024, 0:1024] / 1023.0
        for hx, hz, r in ((0.35, -0.45, 0.05), (0.62, -0.9, 0.035)):                       # 弹孔焦边（贴图坐标）
            u, v = hx / W, 1 + hz / H
            d = np.hypot(xx - u, (yy - v) * H / W)
            out = out * (1 - np.clip(1 - (d - r * 2.2) / 0.05, 0, 1)[:, :, None] * 0.7)
        n = fbm(rng, 1024, ((5, 0.6), (15, 0.4)))
        blood = np.clip(1.0 - np.hypot(xx - 0.62, yy - 0.3) / 0.22 + (n - 0.5) * 0.8, 0, 1) ** 1.5
        out = out * (1 - blood[:, :, None] * 0.55) + blood[:, :, None] * 0.55 * hexrgb("#3a2420")
        fade = fbm(rng, 1024, ((3, 0.7), (9, 0.3)))
        return np.clip(out * (0.85 + 0.25 * fade[:, :, None]), 0, 1)
    return f


def make_flag_b():
    """牙旗 B（三角，画布 1.15 × 1.6，杆在左）：黄底、黑「湯」（汤和巡境），靠杆一侧红旗袖。"""
    def f():
        W, H = 1.15, 1.6
        cv = Canvas(W, H, 1024, face=BOLD)
        cv.rect(-W / 2, -H / 2, -W / 2 + 0.06, H / 2, (0, 0, 1))
        cv.char("湯", -W / 2 + 0.36, 0.08, 0.42, (1, 0, 0))
        mk = cv.render("a5_flagb")
        rng = _rng(43)
        out = cloth_bg(rng, 1024, "#b0904a")
        out = ink_on(out, mk[:, :, 2], hexrgb("#8c3a2e"))
        return ink_on(out, mk[:, :, 0], hexrgb("#1a1714"), rng=rng)
    return f


def make_radio_dial():
    def f():
        W, H = 0.16, 0.035
        cv = Canvas(W, H, 1024, face=REG)
        for i, t in enumerate(("55", "60", "70", "80", "100", "120", "140", "160")):
            x = -W / 2 + 0.012 + i * 0.019
            cv.rect(x - 0.0003, -0.004, x + 0.0003, 0.006, (0, 0, 1))
            for j, ch in enumerate(t):
                cv.char(ch, x + (j - (len(t) - 1) / 2) * 0.004, -0.01, 0.005, (1, 0, 0))
        cv.rect(0.02 - 0.0004, -H / 2, 0.02 + 0.0004, H / 2, (0, 1, 0))                     # 指针
        mk = cv.render("a5_dial")
        rng = _rng(47)
        out = paper_bg(rng, 1024, "#d8c9a0", aged=0.05)
        return compose(mk, out, rng, 1024, [(2, "#3a2e22", 0.9), (0, "#2a2018", 1.0), (1, "#a8402e", 1.0)])
    return f


def make_patch_name():
    return make_big("PatchName", 0.15, 0.15, "王", "cloth", "#d8d0c0", "#1a1714", scale=0.62)


def _river_post(out, rng, size):
    np = _np()
    yy, xx = np.mgrid[0:size, 0:size] / (size - 1)
    glow = np.clip(1 - np.hypot(xx - 0.5, (yy - 0.35) * 1.4) / 0.7, 0, 1)
    return np.clip(out + glow[:, :, None] * np.array([0.08, 0.05, 0.0]), 0, 1)


MAKERS = {
    # 谱
    **{f"Slot_{i + 1}": make_slot((t, "", ""), 500 + i) for i, t in enumerate(SLOTS)},
    "Slot_Blank": make_slot(("", "", ""), 510, blank=True),
    "Name_Father_A": make_slot(FATHER["A"], 520, fresh=True), "Name_Father_B": make_slot(FATHER["B"], 521, fresh=True),
    "Name_Father_C": make_slot(FATHER["C"], 522, fresh=True, empty_box=True),
    "Name_Nameless_A": make_slot(NAMELESS["A"], 523, fresh=True), "Name_Nameless_B": make_slot(NAMELESS["B"], 524, fresh=True, empty_box=True),
    "Name_WangYan": make_slot(WANGYAN, 525, fresh=True),
    "TitleSlip": make_title_slip(), "Colophon": make_colophon(), "NameSlip": make_name_slip(), "SealMark": make_seal(),
    # 路祭 / 巡游
    "Eulogy": make_columns("Eulogy", 0.5, 0.3, EULOGY, "paper", "#d8b866", "#1a1512", 0.019, seed=71, hand=True, rule="#8a2e26",
                           frame=0.012),
    "RoadAltar": make_big("RoadAltar", 0.6, 0.48, "路祭", "cloth", "#8c3a2e", "#d8b866", rtl=True, frame=0.04, scale=0.62,
                          seed=72),
    "SkirtFace": make_big("SkirtFace", 0.48, 0.42, "奠", "cloth", "#8c3a2e", "#d8b866", frame=0.05, scale=0.66, seed=73),
    "Flag_A": None, "Flag_B": make_flag_b(),
    "Flag_C": make_big("Flag_C", 0.54, 2.0, "中元普渡", "cloth", "#d8c89a", "#1a1714", scale=0.72, seed=74, frame=0.04,
                       frame_col="#8c3a2e"),
    **{f"DragonFace_{i + 1:02d}": make_big(f"DragonFace_{i + 1:02d}", 0.4, 0.34, DRAGON[i], "paper", "#ecdcb0", "#9a2e22",
                                           scale=0.78, seed=80 + i, frame=0.04, frame_col="#a8894a") for i in range(8)},
    "Placard": make_big("Placard", 0.5, 1.0, "永昌堡中元巡境", "lacquer", "#1e1a18", "#c8a860", scale=0.56, seed=75, frame=0.03),
    "RoadFlag": make_big("RoadFlag", 0.54, 0.5, "巡", "cloth", "#b0904a", "#8c3a2e", scale=0.5, seed=76, at=(-0.08, 0.0)),
    "Caimen": make_big("Caimen", 2.8, 0.7, "中元巡境", "lacquer", "#3a2618", "#c8a860", rtl=True, scale=0.62, frame=0.06,
                       frame_col="#8f7a44", seed=77),
    "StreetBanner_L": make_big("StreetBanner_L", 0.9, 1.82, "慶祝抗戰勝利", "cloth", "#9a3a2c", "#e2c88a", scale=0.6, seed=78),
    "StreetBanner_R": make_columns("StreetBanner_R", 0.9, 1.82, ["中元普渡", "闔境平安"], "cloth", "#d8c89a", "#1a1714", 0.22,
                                   seed=79, face=BOLD),
    # 街市
    **{f"Seek_0{i + 1}": make_columns(f"Seek_0{i + 1}", 0.34, 0.46, [s[0], s[1], s[2], s[3], s[4]], "paper", "#e4dac4", "#1a1512",
                                      0.034, seed=90 + i, hand=True, red_lines=(0,)) for i, s in enumerate(SEEK)},
    "ZhongyuanNotice": make_columns("ZhongyuanNotice", 0.8, 0.76, NOTICE, "redpaper", "#a8402e", "#1a1512", 0.05, seed=97,
                                    face=BOLD, post=lambda o, r, n: wet_corner(o, r, n)),
    "Slogan": make_slogan(), "LimeCover_01": make_lime(0), "LimeCover_02": make_lime(1), "LimeCover_03": make_lime(2),
    "Guangfu": make_columns("Guangfu", 0.6, 0.84, ["慶祝", "光復"], "redpaper", "#b0402e", "#1a1512", 0.2, seed=98, face=BOLD),
    "NamelessTablet": make_big("NamelessTablet", 0.1, 0.31, "無名義士之位", "wood", "#a8865e", "#1a1512", scale=0.8, seed=99),
    "RiverLantern": make_big("RiverLantern", 0.13, 0.13, "平安", "paper", "#efe2d6", "#a8402e", scale=0.42, seed=100,
                             post=_river_post),
    "PatchName": make_patch_name(), "OldFlag": make_old_flag(), "RadioDial": make_radio_dial(),
    **{f"Banner_0{i + 1}": make_big(f"Banner_0{i + 1}", 0.44, 2.4, t, "cloth", bgc, ink, scale=0.66, seed=110 + i, frame=0.03)
       for i, (t, bgc, ink) in enumerate(BANNERS)},
}
del MAKERS["Flag_A"]

HOMES = {k: [("Props", "PROP_Genealogy_Final")] for k in
         ["Slot_1", "Slot_2", "Slot_3", "Slot_4", "Slot_5", "Slot_Blank", "Name_Father_A", "Name_Father_B", "Name_Father_C",
          "Name_Nameless_A", "Name_Nameless_B", "Name_WangYan", "TitleSlip", "Colophon", "NameSlip"]}
HOMES.update({
    "SealMark": [("Props", "PROP_Seal")], "Eulogy": [("Props", "PROP_A5_Eulogy")], "RoadAltar": [("Props", "PROP_A5_StreetAltar")],
    "SkirtFace": [("Props", "PROP_A5_OfferingCover")], "Flag_B": [("Props", "PROP_ParadeFlag_B")],
    "Flag_C": [("Props", "PROP_ParadeFlag_C")], "Placard": [("Props", "PROP_A5_ProcessionPlacard")],
    "RoadFlag": [("Props", "PROP_A5_RoadMark")], "Caimen": [("Environments", "ENV_TempleFront")],
    "StreetBanner_L": [("Environments", "ENV_Street_Parade")], "StreetBanner_R": [("Environments", "ENV_Street_Parade")],
    "ZhongyuanNotice": [("Props", "PROP_A5_SeekWall")], "Slogan": [("Props", "PROP_A5_OldSlogan")],
    "LimeCover_01": [("Props", "PROP_A5_OldSlogan")], "LimeCover_02": [("Props", "PROP_A5_OldSlogan")],
    "LimeCover_03": [("Props", "PROP_A5_OldSlogan")], "Guangfu": [("Props", "PROP_A5_OldSlogan")],
    "NamelessTablet": [("Props", "PROP_A5_NamelessTablet")], "RiverLantern": [("Props", "PROP_A5_RiverLantern")],
    "PatchName": [("Props", "PROP_A5_FlagPatch")], "OldFlag": [("Props", "PROP_A5_OldFlag")],
    "RadioDial": [("Props", "PROP_A5_Radio")],
})
for i in range(8):
    HOMES[f"DragonFace_{i + 1:02d}"] = [("Props", "PROP_DragonLantern")]
for i in range(6):
    HOMES[f"Seek_0{i + 1}"] = [("Props", "PROP_A5_SeekWall")]
for i in range(4):
    HOMES[f"Banner_0{i + 1}"] = [("Environments", "ENV_A5_ShrineSet")]


def save_to(a, cat, asset, key):
    return save_tex(a, os.path.join(asset_dir(cat, asset), f"T_A5_{key}_D.png"))


def tmat(key, cat, asset, rough=0.9):
    img = save_to(arr(key), cat, asset, key)
    return tex_mat(f"M_A5T_{key}", img, rough)


def _get(name):
    return bpy.context.scene.objects.get(name)


def set_all(ob, mat):
    """物体所有材质槽换成 mat。"""
    if ob is None:
        return False
    me = ob.data
    for i in range(len(me.materials)):
        me.materials[i] = mat
    if not me.materials:
        me.materials.append(mat)
    return True


def set_slot(ob, old, mat):
    if ob is None:
        return False
    hit = False
    for i, m in enumerate(ob.data.materials):
        if m is not None and m.name.startswith(old):
            ob.data.materials[i] = mat
            hit = True
    return hit


def _orig(name):
    for modname in ("__main__", "build_yongchang"):
        R = getattr(sys.modules.get(modname), "RECIPES", None)
        if isinstance(R, dict) and name in R:
            return R[name]
    raise KeyError(name)


# ====================================================================== 包装
def wrap_simple(asset, cat, pairs, extra=None):
    """pairs = [(物体名, 贴图键), ...]：物体所有材质槽换成该贴图。extra(asset) 额外处理。"""
    def wrap(orig):
        def fn():
            orig()
            for obn, key in pairs:
                if not set_all(_get(obn), tmat(key, cat, asset)):
                    print(f"[a5_text] {asset} 里没有 {obn}")
            if extra:
                extra(asset)
        return fn
    return wrap


def _genealogy_extra(asset):
    # 题签贴片：书衣（Book_Closed）左上题签块上面一层；谱匣盖上的签条也用同一张
    bc = _get("Book_Closed")
    if bc is not None:
        m = tmat("TitleSlip", "Props", asset)
        quad_xy("NOCOL_TXT_TitleSlip", -0.12, -0.08, -0.075, 0.075, 0.0356, m, parent=bc)
    lid = _get("Case_Lid")
    if lid is not None:
        m = tmat("TitleSlip", "Props", asset)
        quad_xy("NOCOL_TXT_CaseSlip", -0.08, 0.08, -0.17, -0.075, 0.0356, m, uv=(0, 0, 1, 1), parent=lid)
    for key in ("Name_Father_A", "Name_Father_B", "Name_Father_C", "Name_Nameless_A", "Name_Nameless_B", "Name_WangYan",
                "Colophon", "NameSlip"):
        save_to(arr(key), "Props", asset, key)                                               # 变体只存贴图，团结里按状态换


def _seek_extra(asset):
    set_all(_get("Notice_Zhongyuan"), tmat("ZhongyuanNotice", "Props", asset))


def _slogan_extra(asset):
    for i in range(3):
        set_all(_get(f"Lime_Cover_0{i + 1}"), tmat(f"LimeCover_0{i + 1}", "Props", asset))
    set_all(_get("Notice_Red"), tmat("Guangfu", "Props", asset))


def wrap_flag_a(orig):
    def fn():
        orig()
        path = os.path.join(asset_dir("Props", "PROP_ParadeFlag_A"), "T_A5_Flag_A_D.png")
        img = T2.flag_tex(path, 1.0, 2.2, "王", field="#9a3a2c", seed=44)
        set_all(_get("Cloth"), tex_mat("M_A5T_Flag_A", img, 0.9))
    return fn


def recipes():
    R = {}
    G = "PROP_Genealogy_Final"
    plan = [
        (G, "Props", [(f"Slot_{i + 1}", f"Slot_{i + 1}") for i in range(5)] + [(f"Slot_{i}", "Slot_Blank") for i in (6, 7, 8)],
         _genealogy_extra),
        ("PROP_Seal", "Props", [("Stamp_Mark", "SealMark")], None),
        ("PROP_A5_Eulogy", "Props", [("Scroll_Open", "Eulogy")], None),
        ("PROP_A5_StreetAltar", "Props", [("Cloth_Face", "RoadAltar")], None),
        ("PROP_A5_OfferingCover", "Props", [("Skirt_Face", "SkirtFace")], None),
        ("PROP_ParadeFlag_B", "Props", [("Cloth", "Flag_B")], None),
        ("PROP_ParadeFlag_C", "Props", [("Cloth", "Flag_C")], None),
        ("PROP_DragonLantern", "Props", [(f"Seg_{i + 1:02d}_Face", f"DragonFace_{i + 1:02d}") for i in range(8)], None),
        ("PROP_A5_ProcessionPlacard", "Props", [("Board_Face", "Placard")], None),
        ("PROP_A5_RoadMark", "Props", [("Flag", "RoadFlag")], None),
        ("ENV_TempleFront", "Environments", [("Caimen_Board", "Caimen")], None),
        ("ENV_Street_Parade", "Environments", [("Banner_L", "StreetBanner_L"), ("Banner_R", "StreetBanner_R")], None),
        ("PROP_A5_SeekWall", "Props", [(f"Notice_0{i + 1}", f"Seek_0{i + 1}") for i in range(6)], _seek_extra),
        ("PROP_A5_OldSlogan", "Props", [("Slogan_Old", "Slogan")], _slogan_extra),
        ("PROP_A5_NamelessTablet", "Props", [("Tablet_Face", "NamelessTablet")], None),
        ("PROP_A5_RiverLantern", "Props", [("Paper", "RiverLantern")], None),
        ("PROP_A5_FlagPatch", "Props", [("Patch_Name", "PatchName")], None),
        ("PROP_A5_OldFlag", "Props", [("Cloth", "OldFlag")], None),
        ("PROP_A5_Radio", "Props", [("Dial", "RadioDial")], None),
        ("ENV_A5_ShrineSet", "Environments", [(f"NOCOL_Banner_0{i + 1}", f"Banner_0{i + 1}") for i in range(4)], None),
    ]
    for asset, cat, pairs, extra in plan:
        try:
            c, fn = _orig(asset)
        except KeyError:
            print(f"[a5_text] 找不到原配方 {asset}，跳过")
            continue
        R[asset] = (c, wrap_simple(asset, cat, pairs, extra)(fn))
    try:
        c, fn = _orig("PROP_ParadeFlag_A")
        R["PROP_ParadeFlag_A"] = (c, wrap_flag_a(fn))
    except KeyError:
        pass
    return R


# ====================================================================== 单独运行：全部贴图 + 总览
def write_all():
    for key, homes in HOMES.items():
        for cat, asset in homes:
            save_to(arr(key), cat, asset, key)


def contact_sheet(path, cols=8, tile=240):
    np = _np()
    keys = list(HOMES.keys())
    rows = (len(keys) + cols - 1) // cols
    Wp, Hp = cols * tile, rows * tile
    sheet = np.full((Hp, Wp, 3), 0.16)
    for i, key in enumerate(keys):
        r, c = divmod(i, cols)
        a = arr(key)
        n = a.shape[0]
        idx = (np.arange(tile - 8) * n / (tile - 8)).astype(int)
        t = a[idx][:, idx]
        y0 = Hp - (r + 1) * tile + 4
        sheet[y0:y0 + tile - 8, c * tile + 4:c * tile + tile - 4] = t
    img = bpy.data.images.new("a5_sheet", Wp, Hp, alpha=False)
    px = np.ones((Hp, Wp, 4), dtype=np.float32)
    px[:, :, :3] = np.clip(sheet, 0, 1)
    img.pixels.foreach_set(px.ravel())
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    img.filepath_raw = path
    img.file_format = "JPEG"
    img.save()
    print("[a5_text] 总览", path, len(keys))


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--sheet" in argv:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        write_all()
        contact_sheet(argv[argv.index("--sheet") + 1])
