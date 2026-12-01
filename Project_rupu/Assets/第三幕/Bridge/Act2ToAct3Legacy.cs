using UnityEngine;
using Rupu.Act2;

namespace Rupu.Act3
{
    /// <summary>
    /// 第二幕 → 第三幕的唯一适配器。
    /// 它认识 Act2State，但第三幕核心仍然只认 Act3Legacy。
    /// </summary>
    public class Act2ToAct3Legacy : IAct3LegacySource
    {
        public Act3Legacy BuildLegacy()
        {
            int roster = Act2State.roster == RosterChoice.Full ? 2
                : Act2State.roster == RosterChoice.Partial ? 1 : 0;
            int defense = Act2State.defense
                + (Act2State.tower == TowerChoice.East ? 1 : 0)
                + (Act2State.watergate == WaterGateChoice.Closed ? 1 : 0);
            int morale = Act2State.morale
                + (Act2State.tower == TowerChoice.North ? 1 : 0)
                + (Act2State.facilitySignal ? 1 : 0)
                + (Act2State.martyrChoice == "护民撤祠堂" ? 1 : 0);
            int clan = 3 + Act2State.covenantTerms.Count + roster
                + (Act2State.courtyard == CourtyardChoice.Outside ? 1 : 0);

            Act3Legacy data = new Act3Legacy
            {
                defense = Mathf.Clamp(defense, 1, 10),
                morale = Mathf.Clamp(morale, 1, 10),
                clanPrestige = Mathf.Clamp(clan, 1, 10),
                genealogy = Mathf.Clamp(Act2State.genealogy, 1, 8),

                soldiers = Mathf.Clamp(6 + roster
                    + (Act2State.martyrChoice == "护民撤祠堂" ? 1 : 0)
                    + Mathf.FloorToInt(morale / 4f), 3, 12),
                gunpowder = Mathf.Clamp(2 + (Act2State.tower == TowerChoice.East ? 1 : 0), 0, 8),
                arrows = Mathf.Clamp(6 + (Act2State.tower == TowerChoice.North ? 3 : 0)
                    + (Act2State.facilityArrow ? 4 : 0) + Act2State.arrows, 0, 16),
                fireOil = Mathf.Clamp(2 + (Act2State.saltDone ? 1 : 0)
                    + (Act2State.facilityOil ? 2 : 0) + Act2State.oil, 0, 8),
                water = Mathf.Clamp(4 + (Act2State.watergate == WaterGateChoice.Open ? 2 : 0), 0, 10),
                food = Mathf.Clamp(5 + (Act2State.saltDone ? 1 : 0)
                    + (Act2State.wall == WallLine.Hill ? 1 : 0)
                    + (Act2State.facilityGrain ? 2 : 0), 0, 10),
                stone = Mathf.Clamp(4 + (Act2State.wall == WallLine.River ? 1 : 0), 0, 10),
                wood = 3,
                silver = Act2State.silver,
                salt = Act2State.salt,

                wallRiver = Act2State.wall == WallLine.River,
                towerEast = Act2State.tower == TowerChoice.East,
                watergateOpen = Act2State.watergate == WaterGateChoice.Open,
                courtyardInside = Act2State.courtyard == CourtyardChoice.Inside,
                rosterChoice = Act2State.roster.ToString(),
                martyrChoice = Act2State.martyrChoice,

                facilityArrow = Act2State.facilityArrow,
                facilityOil = Act2State.facilityOil,
                facilityGrain = Act2State.facilityGrain,
                facilitySignal = Act2State.facilitySignal,
                saltDone = Act2State.saltDone,
                recordedNames = Act2State.recordedNames,
                covenantCount = Act2State.covenantTerms.Count
            };
            return data;
        }

        public static Act3Legacy Build()
        {
            return new Act2ToAct3Legacy().BuildLegacy();
        }

        public static void Enter()
        {
            Act3Bridge.EnterFrom(new Act2ToAct3Legacy());
        }
    }
}
