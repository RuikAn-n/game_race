using System;

namespace Rupu.Act3
{
    /// <summary>
    /// 第三幕的独立入口数据。第三幕不直接引用 Act1/Act2 的类；
    /// 以后由桥接层把第二幕结果转换成 Act3Legacy 再 Push 进来。
    /// </summary>
    [Serializable]
    public class Act3Legacy
    {
        public int defense = 4;
        public int morale = 4;
        public int clanPrestige = 3;
        public int genealogy = 3;

        public int soldiers = 6;
        public int gunpowder = 2;
        public int arrows = 6;
        public int fireOil = 2;
        public int water = 4;
        public int food = 5;
        public int stone = 4;
        public int wood = 3;
        public int silver = 300;
        public int salt = 2;

        public bool wallRiver = true;
        public bool towerEast = true;
        public bool watergateOpen = true;
        public bool courtyardInside;
        public string rosterChoice = "Partial";
        public string martyrChoice = "Follow";

        public bool facilityArrow;
        public bool facilityOil;
        public bool facilityGrain;
        public bool facilitySignal;
        public bool saltDone;
        public int recordedNames;
        public int covenantCount;

        public static Act3Legacy Default()
        {
            return new Act3Legacy();
        }
    }

    /// <summary>
    /// 第三幕的唯一外部入口。第二幕/第一幕的桥接代码只需要构造 Act3Legacy，
    /// 不依赖第三幕内部流程；第三幕也不依赖它们。
    /// </summary>
    public static class Act3Handoff
    {
        private static Act3Legacy pending;

        public static void Push(Act3Legacy legacy)
        {
            pending = legacy;
        }

        public static bool HasPending
        {
            get { return pending != null; }
        }

        public static Act3Legacy TakeOrDefault()
        {
            Act3Legacy data = pending;
            pending = null;
            return data ?? Act3Legacy.Default();
        }
    }
}
