using System.Collections.Generic;
using System.Text;

namespace Rupu.Act4
{
    public enum Act4Phase { Intro, Prep, Hide, Search, Ruin, Ending }

    /// <summary>
    /// 第四幕运行状态：藏点 / 页损 / 搜祠结果 / 废墟寻谱 / 父亲真相，外加 40 个互动点的 flag。
    /// 只在本幕内用；交给第五幕的东西由 Act4Handoff.Commit() 拷出去。
    /// </summary>
    public static class Act4State
    {
        public static Act4Phase phase = Act4Phase.Intro;
        public static readonly HashSet<string> flags = new HashSet<string>();
        public static readonly List<string> done = new List<string>();      // 已完成互动点 ID（按顺序）
        public static readonly List<string> codex = new List<string>();     // 文化词条（行话一行）
        public static readonly List<string> log = new List<string>();

        public static string hidingPlace = "";      // wall / well / plaque
        public static int pagesLost;                // 夹墙 2 / 井 4 / 匾后 1，搜祠失败 +1
        public static string searchResult = "";     // success / transfer
        public static int suspicion;                // 应答时咳了几声
        public static bool shrineSealed;
        public static bool photoFound, letterRead, fatherTruth, fatherPhoto;
        public static int pagesFound;               // 废墟里拾起的散页（含残页）
        public static int recoveredPages;           // 可用的散页 = 12 - 页损
        public static readonly List<string> lostPageIds = new List<string>();
        public static string ruinState = "";        // 祠堂毁损程度（交给第五幕）

        public static void Reset()
        {
            phase = Act4Phase.Intro;
            flags.Clear(); done.Clear(); codex.Clear(); log.Clear(); lostPageIds.Clear();
            hidingPlace = ""; pagesLost = 0; searchResult = ""; suspicion = 0; shrineSealed = false;
            photoFound = false; letterRead = false; fatherTruth = false; fatherPhoto = false;
            pagesFound = 0; recoveredPages = 0; ruinState = "";
        }

        public static void Set(string flag)
        {
            if (!string.IsNullOrEmpty(flag)) flags.Add(flag);
        }

        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

        public static bool Done(string id) => done.Contains(id);

        public static void MarkDone(string id)
        {
            if (!done.Contains(id)) done.Add(id);
        }

        public static void Codex(string line)
        {
            if (!string.IsNullOrEmpty(line) && !codex.Contains(line)) codex.Add(line);
        }

        public static void Log(string line) => log.Add(line);

        public static string RouteName(string place)
        {
            switch (place)
            {
                case "wall": return "夹墙";
                case "well": return "井";
                case "plaque": return "匾后";
                default: return "未选";
            }
        }

        public static string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine("藏点：" + RouteName(hidingPlace) + "　页损：" + pagesLost + " 页　搜祠：" + (searchResult == "success" ? "只搜了前堂" : searchResult == "transfer" ? "被迫提前转移" : "—"));
            sb.AppendLine("找回散页：" + recoveredPages + " / 12（拾起 " + pagesFound + " 张）　祠堂封条：" + (shrineSealed ? "有" : "无"));
            sb.AppendLine("父亲照片：" + (photoFound ? "找到" : "没找到") + "　父亲的信：" + (letterRead ? "读过" : "没找到") + "　父亲真相：" + (fatherTruth ? "父亲不是逃兵" : fatherPhoto ? "留到第五幕" : "谱缺一段"));
            sb.Append("互动点完成 " + done.Count + " 个");
            return sb.ToString();
        }
    }
}
