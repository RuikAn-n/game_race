using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Rupu.Act5
{
    /// <summary>
    /// 第五幕阶段（建模方案 §6.1）：Intro（1945 谱页）→ Shrine（修谱 12）→ Temple（路祭 7）→ Huanhai（旗阵 5）→ Street（龙灯）
    /// → Procession（起驾 / 随队 / 复礼 / 收灯）→ Return（收谱）→ Ending（10 结局）→ Codex（图鉴）。
    /// </summary>
    public enum Act5Phase { Intro, Shrine, Temple, Huanhai, Street, Procession, Return, Ending, Codex }

    /// <summary>
    /// 第五幕运行状态（建模方案 §6.2）：修谱质量 / 三个名字 / 路祭 / 旗阵 / 龙灯 / 巡游 / 小人物，外加 50 个互动点的 flag。
    /// 第四幕交来的账在 Act5Handoff，开场 Reset() 时拷进来。
    /// </summary>
    public static class Act5State
    {
        public static Act5Phase phase = Act5Phase.Intro;
        public static readonly HashSet<string> flags = new HashSet<string>();
        public static readonly List<string> done = new List<string>();
        public static readonly List<string> codex = new List<string>();
        public static readonly List<string> log = new List<string>();

        // ---- 从第四幕继承（Act5Handoff.FromAct4）
        public static int pagesLost;
        public static bool fatherTruth;
        public static bool fatherPhoto;
        public static string hidingPlace = "";
        public static int recoveredPages;

        // ---- 第五幕
        public static int namesWritten;              // 0—3
        public static string fatherVariant = "C";    // A 有名有注 / B 待考 / C 留白
        public static string namelessVariant = "A";  // A 守城义兵 / B 无名 + 空位
        public static int patchesNeeded;             // 补页次数（= 页损）
        public static bool roadSacrifice;
        public static bool flagFormation;
        public static bool dragonLantern;
        public static string processionRole = "";    // follow / lead
        public static string endingId = "";
        public static string endingTitle = "";

        public static void Reset()
        {
            phase = Act5Phase.Intro;
            flags.Clear(); done.Clear(); codex.Clear(); log.Clear();
            pagesLost = Act5Handoff.pagesLost;
            fatherTruth = Act5Handoff.fatherTruth;
            fatherPhoto = Act5Handoff.fatherPhoto;
            hidingPlace = Act5Handoff.hidingPlace;
            recoveredPages = Act5Handoff.recoveredPages;
            namesWritten = 0;
            fatherVariant = fatherTruth ? "A" : fatherPhoto ? "B" : "C";
            namelessVariant = Act5Handoff.NamelessKnown ? "A" : "B";
            patchesNeeded = UnityEngine.Mathf.Clamp(pagesLost, 1, 5);
            roadSacrifice = flagFormation = dragonLantern = false;
            processionRole = ""; endingId = ""; endingTitle = "";
        }

        public static void Set(string flag) { if (!string.IsNullOrEmpty(flag)) flags.Add(flag); }
        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);
        public static bool Done(string id) => done.Contains(id);
        public static void MarkDone(string id) { if (!done.Contains(id)) done.Add(id); }
        public static void Codex(string line) { if (!string.IsNullOrEmpty(line) && !codex.Contains(line)) codex.Add(line); }
        public static void Log(string line) => log.Add(line);

        /// <summary>完成了几个小人物互动（G1—G14）。</summary>
        public static int SmallDone => done.Count(id => id.StartsWith("G"));

        public static string FatherLine()
        {
            switch (fatherVariant)
            {
                case "A": return "王世清　注：民國三十年，上海運輸線";
                case "B": return "王世清　注：待考";
                default: return "王世清　（名下留一行空白，不编造）";
            }
        }

        public static string NamelessLine() => namelessVariant == "A" ? "嘉靖三十九年守城義兵　附已知姓氏" : "無名　（留一个空位）";

        public static string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine("第四幕：藏点 " + (string.IsNullOrEmpty(hidingPlace) ? "—" : hidingPlace) + "　页损 " + pagesLost + "　找回 " + recoveredPages + " 页");
            sb.AppendLine("三个名字：" + FatherLine() + "；" + NamelessLine() + "；王硯（修谱人）");
            sb.AppendLine("路祭 " + (roadSacrifice ? "成礼" : "—") + "　旗阵 " + (flagFormation ? "立起" : "—") + "　龙灯 " + (dragonLantern ? "点亮" : "—")
                          + "　巡游 " + (processionRole == "lead" ? "领队" : processionRole == "follow" ? "随队" : "—"));
            sb.Append("小人物 " + SmallDone + " / 14　互动点完成 " + done.Count + " 个");
            return sb.ToString();
        }
    }
}
