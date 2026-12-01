using System.Collections.Generic;

namespace Rupu.Act4
{
    /// <summary>
    /// 40 个互动点的文字与输入方式（策划案 §4）。位置由 Act4SceneBuilder 按 Data/act4_anchors.json 的锚点摆放。
    /// hint = 一行行话（不写百科）；clip = AC_Humanoid_Locomotion 里的状态名（CH_WangYan_1941@&lt;clip&gt;）。
    /// </summary>
    public static class Act4Content
    {
        public class Def
        {
            public string id, group, label, hint, flag, clip, route;
            public Act4InputMode mode;
            public int steps = 1;
            public float hold = 1.2f, clipSeconds = 1.5f;
            public bool optional;
        }

        static Def D(string id, string label, string flag, Act4InputMode mode, int steps, float hold, string clip, float clipSec, string hint,
                     bool optional = false, string route = "")
        {
            return new Def
            {
                id = id, group = id.Substring(0, 1), label = label, flag = flag, mode = mode, steps = steps, hold = hold,
                clip = clip, clipSeconds = clipSec, hint = hint, optional = optional, route = route
            };
        }

        const Act4InputMode P = Act4InputMode.Press, H = Act4InputMode.Hold, S = Act4InputMode.Sequence;

        public static readonly Def[] All =
        {
            // A 入祠 · 告祖
            D("A1", "净手 · 天井水盆", "a4_hands_clean", H, 1, 1.6f, "A4_WashHands", 2.5f, "净手而后触谱：手上不带尘，也不带汗。"),
            D("A2", "点香 · 正厅香案", "a4_incense", S, 3, 0f, "A4_LightIncense", 2.0f, "三炷香，先中间，后左右。"),
            D("A3", "告祖 · 牌位前", "a4_told_ancestors", H, 1, 2.0f, "KneelPray", 2.6f, "跪下报名：二十六世孙王砚，回来了。"),
            D("A4", "请谱 · 供桌", "a4_book_taken", P, 1, 0f, "A4_TakeBook", 1.5f, "双手托底请谱：谱不落地，不反放。"),
            D("A5", "展谱 · 偏厅书案", "a4_book_open", P, 1, 0f, "A4_OpenBook", 1.7f, "铺毡、压尺、翻书衣——手净了才展谱。"),
            D("A6", "读谱序 · 书案", "a4_preface_read", P, 1, 0f, "A4_TurnPage", 1.25f, "谱序三行：这本谱修过四次，缺了几叶。", optional: true),
            // B 验谱 · 修谱
            D("B1", "验页 · 书案", "a4_pages_checked", S, 3, 0f, "A4_TurnPage", 1.25f, "先看版心，再对叶码，最后对世系——缺页夹浮签。"),
            D("B2", "辨墨 · 父亲名字页", "a4_ink_clue", H, 1, 2.4f, "A4_InspectPageLoop", 2.5f, "新墨浮，旧墨沉：父亲的名字是后来涂掉的。", optional: true),
            D("B3", "补纸 · 书案", "a4_patched", S, 3, 0f, "A4_BrushPaste", 2.0f, "选纸、刷浆、贴补：补纸顺帘纹，不能逆纸。"),
            D("B4", "压平 · 压书板", "a4_pressed", H, 1, 2.6f, "A4_PressPage", 1.5f, "纸要压一夜，不能急——今夜只压一炷香。"),
            D("B5", "缝线 · 四眼线装", "a4_sewn", S, 4, 0f, "A4_StitchBook", 3.0f, "四眼打孔、穿线、收线、打结：线不打死结。"),
            D("B6", "题签 · 书衣", "a4_titled", H, 1, 2.4f, "A4_WriteTitleLoop", 2.5f, "题签是谱的脸：英桥王氏族谱。"),
            D("B7", "钤印 · 骑缝", "a4_sealed", S, 3, 0f, "A4_Seal", 2.0f, "取印、蘸泥、落印直提——印盖骑缝，不盖名字。"),
            // C 装匣 · 选藏
            D("C1", "装匣 · 樟木谱匣", "a4_cased", P, 1, 0f, "A4_PressPage", 1.5f, "樟木防虫，垫纸托底，匣盖留一线缝。"),
            D("C2", "包油布 · 后堂", "a4_oiled", H, 1, 1.8f, "A4_WrapCloth", 2.0f, "油布包匣、折角、系绳：防潮，不封死。"),
            D("C3", "选藏点 · 后堂", "a4_hiding_place", P, 1, 0f, "WatchLoop", 1.0f, "夹墙、井、匾后：保纸，还是保人？"),
            // D 夹墙线
            D("D1", "移供桌 · 后堂西墙", "a4_wall_moved", H, 1, 1.4f, "A2_PushLoop", 1.6f, "藏东西先清出操作的地方。", route: "wall"),
            D("D2", "抽松砖 · 夹墙", "a4_wall_open", S, 5, 0f, "A4_PullBrick", 1.5f, "砖有编号：一、二、三、四、五，按序抽，抽错会响。", route: "wall"),
            D("D3", "放谱 · 夹墙", "a4_wall_placed", P, 1, 0f, "A4_PressPage", 1.5f, "匣口朝里，油布朝外：谱不直接贴砖。", route: "wall"),
            D("D4", "封砖 · 夹墙", "a4_wall_sealed", S, 5, 0f, "A4_PullBrick", 1.5f, "反序回砖，抹灰撒灰：封口要和旧墙同色。", route: "wall"),
            // E 井线
            D("E1", "取井绳 · 井台", "a4_well_rope", H, 1, 1.4f, "A2_PullString", 1.5f, "井绳要顺，不能打结。", route: "well"),
            D("E2", "系桶 · 井台", "a4_well_bucket", P, 1, 0f, "A4_WrapCloth", 2.0f, "谱匣入桶，油布包边，桶底垫瓦。", route: "well"),
            D("E3", "放谱 · 摇辘轳", "a4_well_placed", H, 1, 4.0f, "A4_LowerBucketLoop", 2.5f, "慢慢放：不能扔，不能沉底。", route: "well"),
            D("E4", "下井 · 挂暗钩", "a4_well_hook", P, 1, 0f, "A4_ClimbLadderLoop", 2.0f, "井壁有旧脚窝，桶挂在水面上的暗钩。", route: "well"),
            D("E5", "盖井 · 压石做旧", "a4_well_covered", S, 3, 0f, "A2_PushLoop", 1.4f, "盖板、压石、撒土：井台要像没人动过。", route: "well"),
            // F 匾后线
            D("F1", "搬梯 · 正厅", "a4_plaque_ladder", H, 1, 1.4f, "A2_CarryLoop", 1.6f, "梯脚垫布防滑，扶稳再上。", route: "plaque"),
            D("F2", "卸匾 · 上梯托匾", "a4_plaque_off", P, 1, 0f, "A4_LiftPlaque", 2.0f, "匾不能摔：先松榫卯，再托下沿。", route: "plaque"),
            D("F3", "放谱 · 匾后", "a4_plaque_placed", P, 1, 0f, "A4_PressPage", 1.5f, "清槽、侧放、塞纸——槽浅，谱要侧着放。", route: "plaque"),
            D("F4", "复位 · 挂匾落钉", "a4_plaque_back", P, 1, 0f, "A4_LiftPlaque", 2.0f, "钉眼对回旧孔，再扫掉梯下的灰。", route: "plaque"),
            // G 搜祠
            D("G1", "熄灯 · 正厅", "a4_lights_out", P, 1, 0f, "IncenseBow", 1.4f, "灯一灭，祠堂只剩香火。"),
            D("G2", "掩门 · 门厅", "a4_door_half", S, 2, 0f, "A2_PushLoop", 1.4f, "门半掩、落闩不落锁——锁死了，会被砸开。"),
            D("G3", "应答 · 隔门", "a4_answered", H, 1, 2.6f, "AttentionLoop", 2.0f, "隔门回话，声音要稳，不能咳。"),
            D("G4", "引开 · 碰倒竹筐", "a4_distracted", P, 1, 0f, "Push", 1.2f, "用一声响，把搜查引到偏厅去。"),
            D("G5", "回看 · 藏点", "a4_hide_checked", H, 1, 1.6f, "A4_SearchRubbleLoop", 1.6f, "藏完要做旧：抹掉脚印和新灰。"),
            // H 4 月 29 日 · 废墟寻谱
            D("H1", "翻瓦 · 破祠月台", "a4_rubble_moved", S, 3, 0f, "A4_SearchRubbleLoop", 2.0f, "先清危险，再找纸：瓦、断梁、木板。"),
            D("H2", "拾页 · 散页", "a4_pages_found", P, 1, 0f, "A4_PickPage", 1.25f, "纸不能捏，要托。"),
            D("H3", "辨页 · 后堂长案", "a4_pages_sorted", S, 3, 0f, "A4_TurnPage", 1.25f, "散页不按大小拼：看版心、叶码、墨色。"),
            D("H4", "找照片 · 谱柜下", "a4_photo_found", S, 2, 0f, "A4_PickPage", 1.25f, "挪开谱柜，擦掉照片上的灰。"),
            D("H5", "读信 · 空谱匣下", "a4_father_truth", P, 1, 0f, "WatchLoop", 2.0f, "父亲留下的字：他不是逃兵。"),
            D("H6", "收匣 · 告祖", "a4_case_returned", H, 1, 2.0f, "KneelPray", 2.6f, "残谱入匣，再告一次祖：谱残了，但还在。"),
        };

        static Dictionary<string, Def> byId;

        public static Def Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, Def>();
                foreach (var d in All) byId[d.id] = d;
            }
            if (id != null && id.StartsWith("H2_")) id = "H2";
            return id != null && byId.TryGetValue(id, out var r) ? r : null;
        }

        /// <summary>每条路线的操作链（三条路线操作不同，页损不同）。</summary>
        public static readonly Dictionary<string, string[]> Routes = new Dictionary<string, string[]>
        {
            { "wall", new[] { "D1", "D2", "D3", "D4" } },
            { "well", new[] { "E1", "E2", "E3", "E4", "E5" } },
            { "plaque", new[] { "F1", "F2", "F3", "F4" } },
        };

        public static readonly Dictionary<string, int> RouteLoss = new Dictionary<string, int>
        {
            { "wall", 2 }, { "well", 4 }, { "plaque", 1 },
        };

        /// <summary>页损落在哪几张（Page_NN 序号）；搜祠失败再加 TransferLostPage。</summary>
        public static readonly Dictionary<string, int[]> RouteLostPages = new Dictionary<string, int[]>
        {
            { "wall", new[] { 3, 10 } },             // 抽砖起灰、夹墙受潮：烧边页两张
            { "well", new[] { 1, 4, 6, 9 } },        // 泥渍页：水泡了
            { "plaque", new[] { 7 } },
        };
        public const int TransferLostPage = 11;

        public static readonly string[] CorePrep = { "A1", "A2", "A3", "A4", "A5", "B1", "B3", "B4", "B5", "B6", "B7", "C1", "C2", "C3" };
        public static readonly string[] Search = { "G1", "G2", "G3", "G4", "G5" };
    }
}
