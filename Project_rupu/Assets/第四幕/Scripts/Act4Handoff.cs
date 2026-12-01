namespace Rupu.Act4
{
    /// <summary>
    /// 第三幕 → 第四幕 → 第五幕 的静态交接（策划案 §1.3 / 建模方案 §6.2）。
    /// 第三幕结尾按 T：FromAct3(...) 记下第三幕结局，再 Act4Transition.Enter()。
    /// 第四幕结尾：Commit() 把 Act4State 拷进来，第五幕只读这里。
    /// </summary>
    public static class Act4Handoff
    {
        // ---- 交给第五幕
        public static string hidingPlace = "";   // wall / well / plaque
        public static int pagesLost;             // 2 / 4 / 1（搜祠失败 +1）
        public static bool fatherTruth;
        public static bool fatherPhoto;
        public static int recoveredPages;        // 0—12
        public static bool shrineSealed;
        public static string ruinState = "";
        public static bool act4Complete;

        // ---- 从第三幕带进来
        public static bool fromAct3;
        public static string act3EndingId = "";
        public static string act3EndingTitle = "";
        public static int act3Genealogy;
        public static int act3Names;

        public static void FromAct3(string endingId, string endingTitle, int genealogy, int names)
        {
            fromAct3 = true;
            act3EndingId = endingId ?? "";
            act3EndingTitle = endingTitle ?? "";
            act3Genealogy = genealogy;
            act3Names = names;
        }

        public static void Commit()
        {
            hidingPlace = Act4State.hidingPlace;
            pagesLost = Act4State.pagesLost;
            fatherTruth = Act4State.fatherTruth;
            fatherPhoto = Act4State.fatherPhoto;
            recoveredPages = Act4State.recoveredPages;
            shrineSealed = Act4State.shrineSealed;
            ruinState = Act4State.ruinState;
            act4Complete = true;
        }

        public static string Describe()
        {
            return "hiding_place=" + hidingPlace + " pages_lost=" + pagesLost + " father_truth=" + fatherTruth
                + " father_photo=" + fatherPhoto + " recovered_pages=" + recoveredPages + " shrine_sealed=" + shrineSealed
                + " ruin_state=" + ruinState + (fromAct3 ? " (第三幕：" + act3EndingTitle + ")" : "");
        }
    }
}
