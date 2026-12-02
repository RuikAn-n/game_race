using Rupu.Act4;

namespace Rupu.Act5
{
    /// <summary>
    /// 第四幕 → 第五幕 → 结局 的静态交接（建模方案 §6.2）。
    /// 进第五幕时 FromAct4() 读 Act4Handoff（第四幕结尾 Commit 过）；直接打开 Act5_1945 单独玩时用缺省值（夹墙、页损 2、只有照片）。
    /// 结局写回 endingId / endingTitle，给片尾 / 存档用。
    /// </summary>
    public static class Act5Handoff
    {
        public static bool fromAct4;
        public static string hidingPlace = "wall";
        public static int pagesLost = 2;
        public static int recoveredPages = 10;
        public static bool fatherTruth;
        public static bool fatherPhoto = true;
        public static bool shrineSealed;
        public static string act3EndingId = "";
        public static string act3EndingTitle = "";
        public static int act3Names = 3;

        // ---- 结局（第五幕写）
        public static string endingId = "";
        public static string endingTitle = "";

        /// <summary>第三幕名录是否够写「嘉靖三十九年守城義兵」：谱页缺失（NamesLost）或名录不足 3 人时只写「無名」。</summary>
        public static bool NamelessKnown => act3EndingId != "NamesLost" && act3Names >= 3;

        public static void FromAct4()
        {
            if (!Act4Handoff.act4Complete) { fromAct4 = false; return; }
            fromAct4 = true;
            hidingPlace = Act4Handoff.hidingPlace;
            pagesLost = Act4Handoff.pagesLost;
            recoveredPages = Act4Handoff.recoveredPages;
            fatherTruth = Act4Handoff.fatherTruth;
            fatherPhoto = Act4Handoff.fatherPhoto;
            shrineSealed = Act4Handoff.shrineSealed;
            act3EndingId = Act4Handoff.act3EndingId;
            act3EndingTitle = Act4Handoff.act3EndingTitle;
            act3Names = Act4Handoff.fromAct3 ? Act4Handoff.act3Names : 3;
        }

        /// <summary>探针 / 调试：直接设第四幕的结果。</summary>
        public static void Debug(string hiding, int lost, bool truth, bool photo, string act3Ending = "", int names = 3)
        {
            fromAct4 = true;
            hidingPlace = hiding; pagesLost = lost; recoveredPages = 12 - lost;
            fatherTruth = truth; fatherPhoto = photo || truth;
            act3EndingId = act3Ending; act3EndingTitle = ""; act3Names = names;
        }

        public static string Describe()
        {
            return "hiding_place=" + hidingPlace + " pages_lost=" + pagesLost + " father_truth=" + fatherTruth + " father_photo=" + fatherPhoto
                   + " act3=" + (string.IsNullOrEmpty(act3EndingId) ? "—" : act3EndingId) + (fromAct4 ? "" : "（缺省）");
        }
    }
}
