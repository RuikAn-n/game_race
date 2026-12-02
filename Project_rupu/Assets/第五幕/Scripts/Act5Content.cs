using System.Collections.Generic;
using System.Linq;
using Rupu.Act4;

namespace Rupu.Act5
{
    /// <summary>
    /// 50 个互动点的文字与输入方式（策划案 §4：A 修谱 12、B 路祭 7、C 旗阵 5、D 龙灯 6、E 巡游 4、F 图鉴 / 结局 2；
    /// 文化细化 §4：G 小人物 14）。位置由 Act5SceneBuilder 按 Data/act5_anchors.json 的 points 摆放。
    /// hint = 一行文化说明（不写百科、≤ 40 字）；clip = AC_Humanoid_Locomotion 里的状态名；npc = G 段对应的小人物。
    /// </summary>
    public static class Act5Content
    {
        public class Def
        {
            public string id, group, label, hint, flag, clip, npc;
            public Act4InputMode mode;
            public int steps = 1;
            public float hold = 1.2f, clipSeconds = 1.5f;
            public bool optional;
            public Act5Phase[] phases;
        }

        const Act4InputMode P = Act4InputMode.Press, H = Act4InputMode.Hold, S = Act4InputMode.Sequence;
        static readonly Act5Phase[] SH = { Act5Phase.Shrine }, TE = { Act5Phase.Temple }, HU = { Act5Phase.Huanhai },
            ST = { Act5Phase.Street }, PR = { Act5Phase.Procession }, RE = { Act5Phase.Return };

        static Def D(string id, string label, string flag, Act4InputMode mode, int steps, float hold, string clip, float sec, string hint,
                     Act5Phase[] phases, bool optional = false, string npc = "")
        {
            return new Def { id = id, group = id.Substring(0, 1), label = label, flag = flag, mode = mode, steps = steps, hold = hold,
                             clip = clip, clipSeconds = sec, hint = hint, optional = optional, npc = npc, phases = phases };
        }

        static Act5Phase[] Ph(params Act5Phase[] p) => p;

        public static readonly Def[] All =
        {
            // A 祠堂 · 修谱（12）
            D("A1", "开祠门 · 净手", "a5_hands_clean", S, 2, 0f, "A4_WashHands", 2.4f, "推开祠门，先净手：修谱的手不带尘，也不带汗。", SH),
            D("A2", "取谱匣 · 后堂", "a5_case_taken", P, 1, 0f, "A4_TakeBook", 1.5f, "双手捧匣：谱匣不落地。", SH),
            D("A3", "开匣 · 取谱 · 铺毡", "a5_case_open", P, 1, 0f, "A5_OpenCase", 1.5f, "匣开、谱出、铺毛毡：谱不反放。", SH),
            D("A4", "验残页 · 对版心", "a5_pages_checked", S, 3, 0f, "A5_InspectPage", 1.6f, "先数页，再对版心叶码，再迎光看帘纹配纸。", SH),
            D("A5", "补页 · 压平", "a5_patched", S, 2, 0f, "A5_PatchPage", 2.0f, "补纸顺帘纹，不逆纸；压一夜，今天只压一炷香。", SH),
            D("A6", "四眼缝线", "a5_sewn", S, 4, 0f, "A5_StitchBook", 2.4f, "打四孔、穿线、收线、打结：线装谱可以拆开再修。", SH),
            D("A7", "题签 · 换书衣", "a5_titled", H, 1, 2.4f, "A4_WriteTitleLoop", 2.5f, "题签是谱的脸：英桥王氏族谱，民国乙酉重修。", SH),
            D("A8", "写父亲的名字", "a5_name_father", H, 1, 2.6f, "A5_WriteName", 2.5f, "有证据才加注；没有的，留一行空白，不编。", SH),
            D("A9", "写无名义兵", "a5_name_nameless", H, 1, 2.6f, "A5_WriteName", 2.5f, "嘉靖三十九年守城的人，没有名字也要有一个位置。", SH),
            D("A10", "写自己", "a5_name_self", H, 1, 2.2f, "A5_WriteName", 2.5f, "修谱人入谱：不是自夸，是署名。", SH),
            D("A11", "钤印 · 写跋", "a5_sealed", S, 2, 0f, "A45_Stamp", 2.0f, "印盖书衣与骑缝，不盖名字；跋记下这次修谱的人和年。", SH),
            D("A12", "装匣 · 告祖", "a5_told_ancestors", H, 1, 2.4f, "KneelPray", 2.6f, "谱归匣，捧到牌位前：二十六世孙砚，修谱毕。", SH),
            // B 汤和庙 · 路祭（7）
            D("B1", "入庙 · 净手", "a5_temple_hands", S, 2, 0f, "A4_WashHands", 2.4f, "跨门槛不踩槛，入庙先净手。", TE),
            D("B2", "上香", "a5_temple_incense", S, 3, 0f, "A4_LightIncense", 2.0f, "三炷香：先中，后左右，插正。", TE),
            D("B3", "摆三牲", "a5_three_offerings", S, 3, 0f, "A4_PressPage", 1.5f, "猪、鸡、鱼三牲成礼；今年的猪头比往年小。", TE),
            D("B4", "读祭文", "a5_eulogy_read", H, 1, 3.0f, "A4E_FlipLedger", 2.0f, "祭文不是字幕，是念出来给听得见的人和听不见的人。", TE),
            D("B5", "祭无名者", "a5_nameless_rite", S, 2, 0f, "IncenseBow", 1.8f, "侧案摆空碗、点香：给没有名字的人留个位。", TE),
            D("B6", "焚纸 · 放河灯", "a5_river_lantern", S, 2, 0f, "A5_LightRiverLantern", 2.0f, "中元河灯不是表演，是给水里的人指路。", TE),
            D("B7", "鸣锣 · 击鼓", "a5_gong_drum", S, 6, 0f, "A45_GongLoop", 0.6f, "锣三下、鼓三下：这是起驾的信号，不是热闹。", TE),
            // C 环海楼 · 旗阵（5）
            D("C1", "寻残旗", "a5_old_flag", P, 1, 0f, "A4_PickPage", 1.3f, "1941 年那面旗，从旧旗杆下的木匣里取出来。", HU),
            D("C2", "补旗", "a5_flag_mended", S, 3, 0f, "A5_MendFlag", 2.5f, "残旗不扔：新布补在旧布上，颜色不一样也要补。", HU),
            D("C3", "立杆", "a5_pole_up", S, 3, 0f, "A5_CarryBeam", 2.0f, "抬杆、落座、楔紧：旗杆要正。", HU),
            D("C4", "升旗 · 布阵", "a5_flag_raised", H, 1, 3.0f, "A5_RaiseFlag", 2.0f, "旗升起来，旗阵排开：旗阵是巡游的秩序。", HU),
            D("C5", "旗语 · 鸣号", "a5_signal", S, 2, 0f, "A3_RaiseFlag", 1.6f, "三色旗语调队，一声号令：各队就位。", HU),
            // D 主街 · 龙灯（6）
            D("D1", "点龙珠 · 点龙头", "a5_dragon_lit", S, 2, 0f, "A4_LightIncense", 1.6f, "龙灯先点珠，再点头。", ST),
            D("D2", "接灯", "a5_dragon_joined", H, 1, 3.2f, "A5C_ReceiveLantern", 1.2f, "节与节相接，一节一节亮下去。", ST),
            D("D3", "拼字", "a5_dragon_words", S, 4, 0f, "A5C_ReceiveLantern", 1.0f, "八节灯面拼一句：国泰民安，风调雨顺。", ST),
            D("D4", "起龙", "a5_dragon_up", H, 1, 2.2f, "A5C_CheerLoop", 1.0f, "起龙要等鼓：鼓一响，十个人一起举杆。", ST),
            D("D5", "舞龙", "a5_dragon_dance", S, 6, 0f, "A5C_DragonDanceLoop", 0.9f, "跟着鼓点走位、摆尾：舞龙是集体动作。", ST),
            D("D6", "收灯", "a5_dragon_down", S, 3, 0f, "A5C_ReceiveLantern", 1.2f, "落杆、收灯、灭烛：收灯有序，龙头最后灭。", PR),
            // E 巡游（4）
            D("E1", "起驾", "a5_set_off", P, 1, 0f, "A5E_RaiseHand", 1.5f, "族长抬手、鞭炮一响：巡游开始。", PR),
            D("E2", "随队", "a5_follow", P, 1, 0f, "A5_CarryGenealogy", 1.0f, "巡游不是看，是走：会停、会让、会等老人。", PR),
            D("E3", "路祭复礼", "a5_road_rite", H, 1, 2.6f, "KneelPray", 2.6f, "队伍在路祭桌前停下，上香、读祭文：巡游中复礼。", PR),
            D("E4", "收谱", "a5_returned", H, 1, 2.4f, "KneelPray", 2.6f, "巡游结束，谱归原位，告祖。", RE),
            // F 图鉴 / 结局（2）
            D("F1", "翻谱 · 图鉴", "a5_codex", P, 1, 0f, "A4_TurnPage", 1.2f, "翻开已写下的名字、物件和词条。", RE, optional: true),
            D("F2", "结局", "a5_ending", P, 1, 0f, "WatchLoop", 1.0f, "谱合上，镜头从谱页拉远。", RE),
            // G 小人物 / 文化（14，可选，不锁主线）
            D("G1", "林阿婆 · 穿针补旗", "a5_g_linapo", S, 2, 0f, "A5_DistributeLantern", 1.4f, "老人的手抖：针线是她的等待。", Ph(Act5Phase.Shrine, Act5Phase.Temple), true, "A5_LinApo"),
            D("G2", "小满 · 点第一盏灯", "a5_g_xiaoman", P, 1, 0f, "WatchLoop", 1.5f, "孩子第一次参与祭礼：孩子不是观众。", TE, true, "A5_Xiaoman"),
            D("G3", "陈师傅 · 抬梁", "a5_g_beam", H, 1, 2.6f, "A5_CarryBeam", 2.0f, "重建不是换新，是旧料新料一起用。", SH, true, "A5_ChenShifu"),
            D("G4", "周水 · 拉船系灯", "a5_g_boat", S, 2, 0f, "A4_WrapCloth", 1.5f, "水里的事，问水：水里的人也要一盏灯。", TE, true, "A5_ZhouShui"),
            D("G5", "阿秀 · 挑盐看秤", "a5_g_salt", H, 1, 2.2f, "A5_WeighSalt", 2.0f, "盐是咸的，日子也得过下去。", Ph(Act5Phase.Temple, Act5Phase.Huanhai, Act5Phase.Street), true, "A5_Axiu"),
            D("G6", "阿坤 · 试鼓接鼓", "a5_g_drum", S, 3, 0f, "A5C_DrumBeatLoop", 0.8f, "鼓一响，人就齐了。", TE, true, "A5_Akun"),
            D("G7", "阿良 · 递一碗水", "a5_g_water", P, 1, 0f, "A5_PourWater", 1.5f, "「我没有替他们开过门。」先递一碗水。", Ph(Act5Phase.Shrine, Act5Phase.Temple, Act5Phase.Huanhai, Act5Phase.Street), true, "A5_Aliang"),
            D("G8", "刷旧标语 · 贴告示", "a5_g_slogan", S, 4, 0f, "A5_PastePoster", 1.5f, "光复不是覆盖：刷到看得见旧痕，再把红纸贴正。", Ph(Act5Phase.Shrine, Act5Phase.Temple, Act5Phase.Huanhai, Act5Phase.Street), true),
            D("G9", "香火伯 · 擦无名牌位", "a5_g_tablet", H, 1, 2.4f, "A5_CleanTablet", 2.0f, "香火断了可以再接；无名者也要有位置。", SH, true, "A5_Xianghuo"),
            D("G10", "扶老人上台阶", "a5_g_elder", H, 1, 2.4f, "A5_SupportElder", 1.5f, "巡游要等走得慢的人。", TE, true, "A5_OldWoman"),
            D("G11", "拾旗 · 补一角", "a5_g_flag", S, 2, 0f, "A4_PickPage", 1.3f, "旗不是道具，是秩序：踩倒的要扶起来。", Ph(Act5Phase.Huanhai, Act5Phase.Street), true),
            D("G12", "分灯", "a5_g_lantern", S, 2, 0f, "A5_DistributeLantern", 1.5f, "快乐很小，但真实：今晚有灯。", Ph(Act5Phase.Street, Act5Phase.Procession), true, "A5_Shitou"),
            D("G13", "给巡游队分水", "a5_g_team", P, 1, 0f, "A5_PourWater", 1.5f, "巡游是集体劳动：有人举旗，就有人递水。", Ph(Act5Phase.Street, Act5Phase.Procession), true, "A5_Aqin"),
            D("G14", "空椅前停一停", "a5_g_chair", H, 1, 3.0f, "WatchLoop", 1.0f, "放一碗饭，站一会儿：不忘记没回来的人。", Ph(Act5Phase.Temple, Act5Phase.Huanhai, Act5Phase.Street, Act5Phase.Procession), true),
        };

        public static readonly Dictionary<string, Def> ById = All.ToDictionary(d => d.id);
        public static Def Get(string id) => ById.TryGetValue(id, out var d) ? d : null;

        /// <summary>各阶段必须按顺序做的主线（可选的 F1、G* 不在里面）。</summary>
        public static readonly Dictionary<Act5Phase, string[]> Core = new Dictionary<Act5Phase, string[]>
        {
            { Act5Phase.Shrine, new[] { "A1", "A2", "A3", "A4", "A5", "A6", "A7", "A8", "A9", "A10", "A11", "A12" } },
            { Act5Phase.Temple, new[] { "B1", "B2", "B3", "B4", "B5", "B6", "B7" } },
            { Act5Phase.Huanhai, new[] { "C1", "C2", "C3", "C4", "C5" } },
            { Act5Phase.Street, new[] { "D1", "D2", "D3", "D4", "D5" } },
            { Act5Phase.Procession, new[] { "E1", "E2", "E3", "D6" } },
            { Act5Phase.Return, new[] { "E4", "F2" } },
        };

        /// <summary>阶段目标（右上角一行）。</summary>
        public static string Objective(Act5Phase p)
        {
            switch (p)
            {
                case Act5Phase.Shrine: return "清晨 · 祠堂：修谱";
                case Act5Phase.Temple: return "午后 · 汤和庙（主街西头）：路祭";
                case Act5Phase.Huanhai: return "黄昏 · 环海楼（主街东头）：寻残旗、立旗阵";
                case Act5Phase.Street: return "入夜 · 主街东口：点龙灯";
                case Act5Phase.Procession: return "夜 · 巡游：起驾、随队、路祭复礼、收灯";
                case Act5Phase.Return: return "夜 · 回祠堂：收谱";
                default: return "";
            }
        }
    }
}
