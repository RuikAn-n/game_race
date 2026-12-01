using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Rupu.Act2
{
    public enum WallLine { None, River, Hill }
    public enum TowerChoice { None, East, North }
    public enum WaterGateChoice { None, Open, Closed }
    public enum CourtyardChoice { None, Inside, Outside, Self }
    public enum RosterChoice { None, Full, Partial, NoneRecorded }

    /// <summary>
    /// 第二幕的唯一状态源。第一幕/第三幕只通过这里读 flag，不直接改场景物体。
    /// </summary>
    public static class Act2State
    {
        public static WallLine wall = WallLine.None;
        public static TowerChoice tower = TowerChoice.None;
        public static WaterGateChoice watergate = WaterGateChoice.None;
        public static CourtyardChoice courtyard = CourtyardChoice.None;
        public static RosterChoice roster = RosterChoice.None;
        public static readonly List<int> covenantTerms = new List<int>();

        public static int silver = 3000;
        public static int stone = 2;
        public static int wood = 2;
        public static int labor = 6;
        public static int food = 5;
        public static int defense = 5;
        public static int morale = 5;
        public static int genealogy = 1;
        public static int salt = 0;
        public static int recordedNames = 0;
        public static int trustPei = 1;
        public static int trustShugao = 1;
        public static bool saltDone;
        public static bool rosterDone;
        public static bool boatSeen;
        public static bool cannonSeen;
        public static bool facilityArrow;
        public static bool facilityOil;
        public static bool facilityGrain;
        public static bool facilitySignal;
        public static int arrows;
        public static int oil;

        public static int day = 1;
        public static string martyrChoice = "";
        public static bool namedPei;
        public static bool namedDe;
        public static bool nameless;
        public static bool spearPei;
        public static bool tagDe;

        public static int Pages => Mathf.Clamp(1 + recordedNames / 5, 1, 7);

        public static void Reset()
        {
            wall = WallLine.None;
            tower = TowerChoice.None;
            watergate = WaterGateChoice.None;
            courtyard = CourtyardChoice.None;
            roster = RosterChoice.None;
            covenantTerms.Clear();
            silver = 3000;
            stone = 2;
            wood = 2;
            labor = 6;
            food = 5;
            defense = 5;
            morale = 5;
            genealogy = 1;
            salt = 0;
            recordedNames = 0;
            trustPei = 1;
            trustShugao = 1;
            saltDone = false;
            rosterDone = false;
            boatSeen = false;
            cannonSeen = false;
            facilityArrow = false;
            facilityOil = false;
            facilityGrain = false;
            facilitySignal = false;
            arrows = 0;
            oil = 0;
            day = 1;
            martyrChoice = "";
            namedPei = false;
            namedDe = false;
            nameless = false;
            spearPei = false;
            tagDe = false;
        }

        public static string WallText
        {
            get
            {
                if (wall == WallLine.River) return "贴河";
                if (wall == WallLine.Hill) return "靠山";
                return "未定";
            }
        }

        public static string TowerText
        {
            get
            {
                if (tower == TowerChoice.East) return "东台";
                if (tower == TowerChoice.North) return "北台";
                return "未定";
            }
        }

        public static string WaterText
        {
            get
            {
                if (watergate == WaterGateChoice.Open) return "开";
                if (watergate == WaterGateChoice.Closed) return "闭";
                return "未定";
            }
        }

        public static string CourtyardText
        {
            get
            {
                if (courtyard == CourtyardChoice.Inside) return "圈进墙内";
                if (courtyard == CourtyardChoice.Outside) return "留在墙外";
                if (courtyard == CourtyardChoice.Self) return "让他自己定";
                return "未定";
            }
        }

        public static string RosterText
        {
            get
            {
                if (roster == RosterChoice.Full) return "记名";
                if (roster == RosterChoice.Partial) return "只记死者";
                if (roster == RosterChoice.NoneRecorded) return "赶工，未记";
                return "未定";
            }
        }

        public static string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine("嘉靖三十九年 · 永昌堡");
            sb.AppendLine("墙线：" + WallText + "　敌台：" + TowerText + "　水门：" + WaterText);
            sb.AppendLine("宅院：" + CourtyardText + "　义师名录：" + RosterText);
            sb.AppendLine("族约：" + (covenantTerms.Count == 0 ? "未刻" : string.Join(" / ", covenantTerms.ConvertAll(i => "第" + (i + 1) + "条").ToArray())));
            sb.AppendLine("银：" + silver + "　石：" + stone + "　木：" + wood + "　工：" + labor + "　粮：" + food);
            sb.AppendLine("堡防：" + defense + "　民心：" + morale + "　谱全：" + Pages + " 页");
            sb.AppendLine("王沛信任：" + trustPei + "/3　王叔杲信任：" + trustShugao + "/3");
            if (recordedNames > 0) sb.AppendLine("记住的名字：" + recordedNames + " / 30 个");
            if (!string.IsNullOrEmpty(martyrChoice)) sb.AppendLine("殉难：" + martyrChoice);
            if (namedPei) sb.AppendLine("王沛的名字，记下了。");
            if (namedDe) sb.AppendLine("王德的名字，记下了。");
            if (nameless) sb.AppendLine("还有两个名字，只能写“无名”。");
            if (spearPei) sb.AppendLine("王沛的枪，留在你手里。");
            if (tagDe) sb.AppendLine("王德的腰牌，留在你手里。");
            if (boatSeen) sb.AppendLine("北门看船：王沛让你记住潮水。");
            if (cannonSeen) sb.AppendLine("试炮：你亲手点过一次火。");
            sb.AppendLine("第三幕设施："
                + (facilityArrow ? "箭楼 " : "")
                + (facilityOil ? "油坊 " : "")
                + (facilityGrain ? "粮仓 " : "")
                + (facilitySignal ? "旗台 " : "")
                + (facilityArrow || facilityOil || facilityGrain || facilitySignal ? "" : "未建"));
            if (arrows > 0) sb.AppendLine("储备箭矢：" + arrows);
            if (oil > 0) sb.AppendLine("储备火油：" + oil);
            return sb.ToString();
        }
    }
}
