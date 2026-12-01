using System.Collections.Generic;
using UnityEngine;

namespace Rupu.Act3
{
    /// <summary>
    /// 第三幕自己的运行时状态。全部 public static，方便独立场景/探针修改。
    /// 不读写 Act2State。
    /// </summary>
    public static class Act3State
    {
        public static int day = 1;
        public static int defense = 4;
        public static int morale = 4;
        public static int clanPrestige = 3;
        public static int genealogy = 3;

        public static int soldiers = 6;
        public static int gunpowder = 2;
        public static int arrows = 6;
        public static int fireOil = 2;
        public static int water = 4;
        public static int food = 5;
        public static int stone = 4;
        public static int wood = 3;
        public static int silver = 300;
        public static int salt = 2;

        public static bool eastGateWeak;
        public static bool waterBuckets;
        public static bool waveWon;
        public static int namesRecorded;
        public static int namesThisWave;
        public static string chosenName = "";
        public static int repairsDone;

        public static int currentWave = 1;
        public static int wavesWon;
        public static bool w1Held;
        public static bool w2Held;
        public static bool w3Held;
        public static bool w4Won;
        public static bool w5Solved;
        public static bool w6Solved;
        public static bool w7Held;
        public static bool w8Won;
        public static bool northGateHeld;
        public static bool watergateHeld;
        public static bool wallBreach;
        public static bool flagIntact = true;
        public static bool chiyanDefeated;
        public static bool guiwoDefeated;
        public static string watergateFlow = "Closed";
        public static string traitorChoice = "";
        public static bool traitorCorrect;
        public static string grainChoice = "";
        public static int inkLines;

        public static bool facilityArrow;
        public static bool facilityOil;
        public static bool facilityGrain;
        public static bool facilitySignal;
        public static bool saltDone;
        public static int legacyNames;
        public static int covenantCount;
        public static bool evidenceSalt;
        public static bool evidenceRoster;
        public static bool evidenceSignal;
        public static bool evidenceGate;
        public static bool w5FightPhase;
        public static readonly List<string> choiceLog = new List<string>();
        public static string endingId = "";
        public static string endingTitle = "";
        public static string endingText = "";
        public static string w7Choice = "";
        public static string w8Choice = "";

        public static string LastSummary = "";

        public static void Reset(Act3Legacy legacy)
        {
            legacy = legacy ?? Act3Legacy.Default();
            day = 1;
            defense = Mathf.Clamp(legacy.defense, 1, 10);
            morale = Mathf.Clamp(legacy.morale, 1, 10);
            clanPrestige = Mathf.Clamp(legacy.clanPrestige, 1, 10);
            genealogy = Mathf.Clamp(legacy.genealogy, 1, 8);

            soldiers = Mathf.Clamp(legacy.soldiers, 3, 12);
            gunpowder = Mathf.Clamp(legacy.gunpowder, 0, 8);
            arrows = Mathf.Clamp(legacy.arrows, 0, 16);
            fireOil = Mathf.Clamp(legacy.fireOil, 0, 8);
            water = Mathf.Clamp(legacy.water, 0, 10);
            food = Mathf.Clamp(legacy.food, 0, 10);
            stone = Mathf.Clamp(legacy.stone, 0, 10);
            wood = Mathf.Clamp(legacy.wood, 0, 10);
            silver = Mathf.Max(0, legacy.silver);
            salt = Mathf.Max(0, legacy.salt);

            eastGateWeak = false;
            waterBuckets = false;
            waveWon = false;
            namesRecorded = 0;
            namesThisWave = 0;
            chosenName = "";
            repairsDone = 0;
            currentWave = 1;
            wavesWon = 0;
            w1Held = false;
            w2Held = false;
            w3Held = false;
            w4Won = false;
            w5Solved = false;
            w6Solved = false;
            w7Held = false;
            w8Won = false;
            northGateHeld = false;
            watergateHeld = false;
            wallBreach = false;
            flagIntact = true;
            chiyanDefeated = false;
            guiwoDefeated = false;
            watergateFlow = "Closed";
            traitorChoice = "";
            traitorCorrect = false;
            grainChoice = "";
            inkLines = 0;
            facilityArrow = legacy.facilityArrow;
            facilityOil = legacy.facilityOil;
            facilityGrain = legacy.facilityGrain;
            facilitySignal = legacy.facilitySignal;
            saltDone = legacy.saltDone;
            legacyNames = Mathf.Max(0, legacy.recordedNames);
            covenantCount = Mathf.Clamp(legacy.covenantCount, 0, 6);
            evidenceSalt = false;
            evidenceRoster = false;
            evidenceSignal = false;
            evidenceGate = false;
            w5FightPhase = false;
            choiceLog.Clear();
            endingId = "";
            endingTitle = "";
            endingText = "";
            w7Choice = "";
            w8Choice = "";
            LastSummary = "";
        }

        public static void LogChoice(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            choiceLog.Add(text);
            if (choiceLog.Count > 24) choiceLog.RemoveAt(0);
        }

        public static void AddName(string name)
        {            if (string.IsNullOrEmpty(name)) return;
            chosenName = name;
            namesRecorded++;
            namesThisWave++;
            inkLines++;
            genealogy = Mathf.Clamp(3 + namesRecorded / 5, 1, 8);
        }

        public static string Summary()
        {
            LastSummary = "第三幕 · 守城 完\n"
                + "堡防 " + defense + "　民心 " + morale + "　族望 " + clanPrestige + "　谱 " + genealogy + " 页\n"
                + "兵员 " + soldiers + "　火药 " + gunpowder + "　箭 " + arrows + "　火油 " + fireOil + "　水 " + water + "　粮 " + food + "\n"
                + "八波：W1" + (w1Held ? "✓" : "×") + " W2" + (w2Held ? "✓" : "×")
                + " W3" + (w3Held ? "✓" : "×") + " W4" + (w4Won ? "✓" : "×")
                + " W5" + (w5Solved ? "✓" : "×") + " W6" + (w6Solved ? "✓" : "×")
                + " W7" + (w7Held ? "✓" : "×") + " W8" + (w8Won ? "✓" : "×") + "\n"
                + "记名 " + namesRecorded + " 个" + (chosenName.Length > 0 ? "（最后：" + chosenName + "）" : "");
            return LastSummary;
        }
    }
}
