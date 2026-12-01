using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupu.Act3
{
    /// <summary>
    /// 第三幕八波守城。独立于第一/二幕，只通过 Act3Legacy 接收上一幕结果。
    /// 当前为可玩的战斗/决策纵切片：场景与敌人复用现有 Art，UI 用 IMGUI。
    /// </summary>
    public class Act3Director : MonoBehaviour
    {
        public Act3Player player;
        public Transform[] waveStarts;
        public Act3Enemy[] wokou;
        public Act3Enemy[] bosses;
        public GameObject[] fireShips;
        public Transform cannon;
        public GameObject cannonVfx;
        public GameObject agui;

        public enum Mode { Intro, WaveCard, Council, Action, Command, Suspect, Grain, Aftermath, Repair, Record, Ending }
        private Mode mode = Mode.Intro;

        private int currentWave { get { return Act3State.currentWave; } }
        private int councilStep;
        private int councilA = -1;
        private int councilB = -1;
        private int waveGoal;
        private int waveProgress;
        private int enemiesLeft;
        private int commandIndex = -1;
        private int repairPicks;
        private int attackCombo;
        private float lastAttackAt;
        private bool sortiePhase;
        private int volleyCharges;
        private int oilCharges;
        private readonly bool[] repairChosen = new bool[6];
        private string[] recordChoices = new string[3];
        private string traitorChoice = "";
        private string grainChoice = "";

        private string objective = "";
        private bool dialogueActive;
        private string speaker = "";
        private string line = "";
        private Action afterLine;

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;
        private Font font;

        private static readonly string[] WaveDates =
        {
            "六月初一", "六月初二", "六月初三", "六月初四",
            "六月初五", "六月初六", "六月初七", "六月初八"
        };
        private static readonly string[] WaveTitles =
        {
            "东门火船", "东水门潜入", "北门通市急攻", "城墙火攻 · 赤焰",
            "内应开门 · 愧顽簿", "围城断粮 · 水田分粮", "三处总攻", "决战 · 鬼倭"
        };
        private static readonly string[] WavePlaces =
        {
            "东门码头 / 瓮城", "东水门 / 内塘", "北门 / 通市街", "东墙火段 / 水门",
            "祖祠 / 东门", "粮仓 / 水田", "东门—北门—缺口", "环海楼 / 瓮城"
        };
        private static readonly string[] WaveBriefs =
        {
            "三艘火船趁南风压向码头。先上东墙用火炮/箭雨/火油，炮响后倭寇翻墙，才拔枪。",
            "八个水性好的倭寇从水门潜入，准备从里面开东门。水门闸室，刀战。",
            "东门佯攻，主力突然出现在北门官道。六架云梯，一辆冲车。北门城头，刀战。",
            "赤焰不撞门，专烧水门和城墙连接处。水门绞盘被砸坏。火攻 + Boss。",
            "东门从里面被打开。三个嫌疑人被带到祠堂，愧顽簿摊在供桌上。祠堂刀战。",
            "城外运粮道被烧，城里只剩三天粮。粮仓里还有最后一批种子。粮仓刀战。",
            "倭寇不再分兵：东门火船、北门云梯、东墙缺口，同时压上。三线刀战。",
            "鬼倭亲率最后一批人冲环海门。他不急着进城，他要拆旗。环海楼刀战。"
        };
        private static readonly string[] WaveModes =
        {
            "炮战 → 城墙刀战", "水门刀战", "北门城头刀战", "火攻 + 赤焰 Boss",
            "祠堂刀战", "粮仓刀战", "三线刀战", "环海楼 Boss 刀战"
        };
        private static readonly string[][] WaveRecordNames =
        {
            new[] { "林三", "陈阿福", "无名" },
            new[] { "周水", "王阿水", "无名" },
            new[] { "王三官", "旗手阿贵", "无名" },
            new[] { "炮手老陈", "阿水", "无名" },
            new[] { "王执之子", "阿贵", "无名" },
            new[] { "分粮老妇", "陈盐商", "无名" },
            new[] { "北门旗手", "缺口民壮", "无名" },
            new[] { "环海楼弓手", "补旗人", "王沛" }
        };
        private static readonly Vector3[] DefaultStarts =
        {
            new Vector3(0f, 0.1f, 0f),
            new Vector3(34f, 0.1f, 0f),
            new Vector3(0f, 0.1f, -28f),
            new Vector3(34f, 0.1f, -18f),
            new Vector3(-30f, 0.1f, 14f),
            new Vector3(20f, 0.1f, -18f),
            new Vector3(18f, 0.1f, 0f),
            new Vector3(34f, 0.1f, 18f)
        };
        private static readonly float[] WaveYaw = { 90f, 90f, 180f, 90f, 0f, 90f, 0f, 90f };

        public bool InCombat { get { return mode == Mode.Action; } }
        public Mode CurrentMode { get { return mode; } }
        public bool BlocksMovement
        {
            get
            {
                return dialogueActive || mode == Mode.Intro || mode == Mode.WaveCard
                    || mode == Mode.Council || mode == Mode.Command || mode == Mode.Suspect
                    || mode == Mode.Grain || mode == Mode.Aftermath || mode == Mode.Repair
                    || mode == Mode.Record || mode == Mode.Ending;
            }
        }

        private void Start()
        {
            BeginCampaign();
        }

        // ------------------------------------------------------------ campaign
        public void BeginCampaign()
        {
            Act3Legacy legacy = Act3Handoff.TakeOrDefault();
            Act3State.Reset(legacy);
            mode = Mode.Intro;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            ShowLine("旁白", "1941 年 4 月，雨。谱上这一页还留着 1560 年的墨。", () =>
            {
                ShowLine("旁白", "嘉靖三十九年六月初一，永昌堡。八天，八波。", () => StartWave(1));
            });
        }

        public void StartWave(int wave)
        {
            Act3State.currentWave = Mathf.Clamp(wave, 1, 8);
            Act3State.day = currentWave;
            mode = Mode.WaveCard;
            councilStep = 0;
            councilA = -1;
            councilB = -1;
            waveProgress = 0;
            enemiesLeft = 0;
            Act3State.namesThisWave = 0;
            Act3State.w5FightPhase = false;
            sortiePhase = false;
            volleyCharges = 1;
            oilCharges = 1;
            commandIndex = -1;
            repairPicks = 0;
            for (int i = 0; i < repairChosen.Length; i++) repairChosen[i] = false;
            recordChoices = WaveRecordNames[currentWave - 1];
            objective = "第" + currentWave + "波 · " + WaveTitles[currentWave - 1];
            HideEnemies();
            if (fireShips != null)
                foreach (var s in fireShips) if (s != null) s.SetActive(currentWave == 1);
            if (player != null)
            {
                player.health = 100f;
                player.Teleport(ZoneStart(currentWave) + Vector3.up * 0.1f, WaveYaw[Mathf.Clamp(currentWave - 1, 0, 7)]);
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private Vector3 ZoneStart(int wave)
        {
            if (waveStarts != null && waveStarts.Length >= wave && waveStarts[wave - 1] != null)
                return waveStarts[wave - 1].position;
            return DefaultStarts[Mathf.Clamp(wave - 1, 0, DefaultStarts.Length - 1)];
        }

        private void BeginCouncil()
        {
            mode = Mode.Council;
            councilStep = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            objective = "第" + currentWave + "波军议 · " + WaveTitles[currentWave - 1];
        }

        public void ResolveCouncil(int question, int option)
        {
            if (mode != Mode.Council) return;
            if (question == 0 && councilStep == 0)
            {
                councilA = option;
                councilStep = 1;
                objective = "军议 · " + CouncilQuestion(1);
            }
            else if (question == 1 && councilStep == 1)
            {
                councilB = option;
                ApplyCouncil();
                BeginAction();
            }
        }

        private void ApplyCouncil()
        {
            int a = councilA < 0 ? 0 : councilA;
            int b = councilB < 0 ? 0 : councilB;
            switch (currentWave)
            {
                case 1:
                    Act3State.eastGateWeak = a == 1;
                    Act3State.waterBuckets = b == 1;
                    break;
                case 2:
                    Act3State.watergateFlow = a == 0 ? "Open" : "Closed";
                    if (b == 0) Act3State.fireOil = Mathf.Max(0, Act3State.fireOil - 1);
                    else Act3State.water = Mathf.Min(10, Act3State.water + 1);
                    break;
                case 3:
                    Act3State.northGateHeld = true;
                    if (b == 0) Act3State.arrows = Mathf.Min(16, Act3State.arrows + 4);
                    else Act3State.water = Mathf.Min(10, Act3State.water + 1);
                    break;
                case 4:
                    if (b == 0) Act3State.fireOil = Mathf.Max(0, Act3State.fireOil - 1);
                    else Act3State.arrows = Mathf.Min(16, Act3State.arrows + 3);
                    break;
                case 5:
                    Act3State.clanPrestige = Mathf.Clamp(Act3State.clanPrestige + (a == 0 ? 1 : -1), 1, 10);
                    if (b == 0) Act3State.soldiers = Mathf.Max(1, Act3State.soldiers - 1);
                    else Act3State.clanPrestige = Mathf.Min(10, Act3State.clanPrestige + 1);
                    break;
                case 6:
                    if (a == 0) Act3State.food = Mathf.Max(0, Act3State.food - 1);
                    else Act3State.water = Mathf.Min(10, Act3State.water + 1);
                    break;
                case 7:
                    Act3State.defense = Mathf.Clamp(Act3State.defense + (a == 0 ? 1 : -1), 1, 10);
                    break;
                case 8:
                    Act3State.gunpowder = Mathf.Max(0, Act3State.gunpowder - 1);
                    break;
            }
            Act3State.LogChoice("W" + currentWave + " 军议：" + CouncilOption(0, a) + " / " + CouncilOption(1, b));
            if (currentWave == 1 && b == 1) oilCharges++;          // 水桶：多一次火油
            if (currentWave == 3 && b == 0) volleyCharges++;       // 狼烟：多一次箭雨
            if (currentWave == 4 && b == 0) oilCharges++;          // 侦察：多一次火油
            if (currentWave == 5 && b == 1) oilCharges++;          // 带族约：多一次火油
            if (currentWave == 8 && a == 1) volleyCharges++;       // 散弹：多一次箭雨
        }

        private void BeginAction()
        {
            mode = Mode.Action;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            waveGoal = GoalForWave(currentWave);
            waveProgress = 0;
            objective = ActionObjective(currentWave);
            SpawnEnemies();
        }

        private int GoalForWave(int wave)
        {
            switch (wave)
            {
                case 1: return 3; // 火炮三门
                case 2: return 3; // 水轮三圈
                case 3: return 2; // 推梯/落闩
                case 4: return 3; // 三处火
                case 5: return 3; // 三处取证
                case 6: return 3; // 三处粮仓火
                case 7: return 3; // 三处节点
                default: return 3; // 齐射三步
            }
        }

        private string ActionObjective(int wave)
        {
            switch (wave)
            {
                case 1: return "W1 城墙炮战：火炮三步 / Q 箭雨 / F 火油；炮响后倭寇翻墙再拔枪";
                case 2: return "W2 东水门：转水轮三圈，开门或闭门，清掉闸室倭寇";
                case 3: return "W3 北门：推云梯、落门闩，撑住门洞";
                case 4: return "W4 城墙火攻：灭三处火，击退赤焰";
                case 5: return "W5 内应：三处取证，翻开愧顽簿";
                case 6: return "W6 断粮：抢出三处粮/灭三处火";
                case 7: return "W7 总攻：东门、北门、缺口，三处节点";
                default: return "W8 决战：环海楼炮位三步，击倒鬼倭";
            }
        }

        private string InteractionIdForWave(int wave)
        {
            switch (wave)
            {
                case 1: return "cannon";
                case 2: return "waterwheel";
                case 3: return "ladder";
                case 4: return "fire";
                case 5: return "evidence";
                case 6: return "granary";
                case 7: return "node";
                default: return "volley";
            }
        }

        public bool CanInteract(string id)
        {
            if (mode != Mode.Action || dialogueActive || waveProgress >= waveGoal) return false;
            if (currentWave == 5 && !Act3State.w5FightPhase)
                return id == "evidence_salt" || id == "evidence_roster" || id == "evidence_gate";
            string expected = InteractionIdForWave(currentWave);
            if (currentWave == 7) return id != null && id.StartsWith("node");
            if (currentWave == 5) return false;
            return id == expected;
        }

        public bool CompleteInteraction(string id)
        {
            if (!CanInteract(id)) return false;
            if (currentWave == 5)
            {
                if (id == "evidence_salt") Act3State.evidenceSalt = true;
                else if (id == "evidence_roster") Act3State.evidenceRoster = true;
                else if (id == "evidence_gate") Act3State.evidenceGate = true;
            }
            waveProgress++;
            objective = ActionObjective(currentWave) + "　(" + waveProgress + "/" + waveGoal + ")";
            if (currentWave == 1)
            {
                PlayCannonFx();
                CannonHitOne();
                if (waveProgress >= waveGoal)
                {
                    BeginW1Boarding();
                    return true;
                }
            }
            if (currentWave == 3 && waveProgress >= waveGoal)
            {
                BeginW3Climb();
                return true;
            }
            CheckActionComplete();
            return true;
        }

        private void CannonHitOne()
        {
            if (wokou == null) return;
            foreach (var e in wokou)
            {
                if (e == null || e.dead || !e.gameObject.activeSelf) continue;
                e.CannonKill();
                return;
            }
        }

        private void PlayCannonFx()
        {            if (cannonVfx != null && cannon != null)
            {
                GameObject fx = Instantiate(cannonVfx, cannon.position + cannon.forward * 1.2f, Quaternion.identity);
                Destroy(fx, 2.5f);
            }
            if (fireShips != null)
                foreach (var s in fireShips)
                    if (s != null && s.activeSelf)
                        LoadFire(s.transform);
        }

        private void LoadFire(Transform t)
        {
            if (cannonVfx == null) return;
            GameObject fx = Instantiate(cannonVfx, t.position + Vector3.up * 1.2f, Quaternion.identity);
            Destroy(fx, 2.5f);
        }

        // W1 炮战结束后，只留一个倭寇翻上城墙，进入刀战教学。
        private void BeginW1Boarding()
        {
            if (Act3State.w1Held) return;
            if (wokou != null)
                foreach (var e in wokou) if (e != null) e.gameObject.SetActive(false);
            if (fireShips != null)
                foreach (var s in fireShips) if (s != null) s.SetActive(false);
            Act3Enemy boarder = null;
            if (wokou != null && wokou.Length > 0) boarder = wokou[0];
            if (boarder == null)
            {
                CheckActionComplete();
                return;
            }
            boarder.gameObject.SetActive(true);
            boarder.Configure(this, player, 2, false, "", 1.2f, 7f);
            boarder.Place(new Vector3(52f, 7.25f, 17f), 180f);
            boarder.holdPosition = false;
            enemiesLeft = 1;
            objective = "炮响后倭寇翻上城墙：左键刺 / 右键挡 / 空格闪";
        }

        private void BeginW3Climb()
        {
            Vector3[] wallSpots =
            {
                new Vector3(10f, 7.25f, -38f), new Vector3(14f, 7.25f, -38f),
                new Vector3(12f, 7.25f, -36f), new Vector3(8f, 7.25f, -38f),
                new Vector3(16f, 7.25f, -38f)
            };
            int i = 0;
            if (wokou != null)
                foreach (var e in wokou)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    e.holdPosition = false;
                    e.Place(wallSpots[i % wallSpots.Length], 180f);
                    i++;
                }
            objective = "云梯搭上北门：倭寇翻上墙，左键刺 / 右键挡 / 空格闪";
        }

        private void SpawnEnemies()
        {
            HideEnemies();
            if (currentWave == 5) return; // W5 先在祠堂取证，指认后才去门洞打
            int count = currentWave == 7 ? 7 : 3;
            if (currentWave == 2) count = 4;
            if (currentWave == 3) count = 5;
            if (currentWave == 4) count = 3;
            if (currentWave == 5) count = 4;
            if (currentWave == 6) count = 4;
            if (currentWave == 8) count = 3;

            // 军议/战局修正：选错会多敌人，选对会少敌人。
            if (currentWave == 1 && Act3State.eastGateWeak) count++;
            if (currentWave == 2 && Act3State.watergateFlow == "Open") count++;
            if (currentWave == 3 && councilA == 1) count++;
            if (currentWave == 4 && councilA == 1) count++;
            if (currentWave == 5 && !Act3State.traitorCorrect && Act3State.traitorChoice.Length > 0) count++;
            if (currentWave == 7 && !Act3State.traitorCorrect) count++;
            count = Mathf.Clamp(count, 1, 8);

            Vector3 center = ZoneStart(currentWave);
            enemiesLeft = 0;
            if (wokou != null)
            {
                Vector3[] spots = SpawnSpots(currentWave);
                for (int i = 0; i < count && i < wokou.Length; i++)
                {
                    Act3Enemy e = wokou[i];
                    if (e == null) continue;
                    e.gameObject.SetActive(true);
                    e.Configure(this, player, 3, false, "", 1.35f, currentWave >= 7 ? 11f : 8f);
                    e.Place(spots[i % spots.Length], 180f);
                    if (currentWave == 1 || currentWave == 3) e.holdPosition = true;
                    enemiesLeft++;
                }
            }
            if (currentWave == 4) SpawnBoss(0, center);
            if (currentWave == 8) SpawnBoss(1, center);
        }

        private Vector3[] SpawnSpots(int wave)
        {
            switch (wave)
            {
                case 1: return new[] { new Vector3(56f, 0f, 14f), new Vector3(58f, 0f, 17f), new Vector3(60f, 0f, 20f) };
                case 2: return new[] { new Vector3(52f, 7.25f, 30f), new Vector3(52f, 7.25f, 32f), new Vector3(50f, 7.25f, 28f), new Vector3(52f, 7.25f, 34f) };
                case 3: return new[] { new Vector3(-4f, 0f, -43f), new Vector3(0f, 0f, -45f), new Vector3(4f, 0f, -43f), new Vector3(-2f, 0f, -47f), new Vector3(2f, 0f, -47f) };
                case 4: return new[] { new Vector3(52f, 7.25f, -8f), new Vector3(52f, 7.25f, -10f), new Vector3(52f, 7.25f, -6f) };
                case 5: return new[] { new Vector3(-24f, 0f, 38f), new Vector3(-18f, 0f, 38f), new Vector3(-20f, 0f, 42f), new Vector3(-16f, 0f, 36f) };
                case 6: return new[] { new Vector3(24f, 0f, 12f), new Vector3(28f, 0f, 12f), new Vector3(32f, 0f, 10f), new Vector3(20f, 0f, 8f) };
                case 7: return new[] { new Vector3(52f, 7.25f, 28f), new Vector3(52f, 7.25f, 18f), new Vector3(52f, 7.25f, 8f), new Vector3(52f, 7.25f, 24f), new Vector3(52f, 7.25f, 14f), new Vector3(52f, 7.25f, 6f), new Vector3(52f, 7.25f, 32f) };
                default: return new[] { new Vector3(56f, 0f, 38f), new Vector3(58f, 0f, 40f), new Vector3(60f, 0f, 36f) };
            }
        }

        private void SpawnBoss(int index, Vector3 center)        {
            if (bosses == null || index < 0 || index >= bosses.Length || bosses[index] == null) return;
            Act3Enemy b = bosses[index];
            b.gameObject.SetActive(true);
            b.Configure(this, player, 10, true, index == 0 ? "赤焰" : "鬼倭", 1.1f, 14f);
            b.Place(center + new Vector3(0f, 0f, 8f), 180f);
            enemiesLeft++;
        }

        private void HideEnemies()
        {
            if (wokou != null) foreach (var e in wokou) if (e != null) e.gameObject.SetActive(false);
            if (bosses != null) foreach (var e in bosses) if (e != null) e.gameObject.SetActive(false);
        }

        public void DamagePlayer(float amount)
        {
            if (mode != Mode.Action || player == null) return;
            player.TakeDamage(amount);
            if (player.health <= 0f)
            {
                player.health = 100f;
                player.Teleport(ZoneStart(currentWave) + Vector3.up * 0.2f, 0f);
                player.invulnerableUntil = Time.time + 1.2f;
                objective = "被逼退回城门：左键出枪，空格闪避";
            }
        }

        public void EnemyKilled(Act3Enemy enemy)
        {
            if (mode != Mode.Action) return;
            enemiesLeft = Mathf.Max(0, enemiesLeft - 1);
            CheckActionComplete();
        }

        private void CheckActionComplete()
        {
            if (mode != Mode.Action) return;
            if (waveProgress < waveGoal || enemiesLeft > 0) return;
            if (sortiePhase)
            {
                sortiePhase = false;
                BeginAftermath();
                return;
            }
            if (!(currentWave == 5 && Act3State.w5FightPhase)) MarkWaveWon();
            if (currentWave == 5 && !Act3State.w5FightPhase) BeginSuspect();
            else if (currentWave == 6) BeginGrain();
            else BeginCommand();
        }

        // 编辑器流程探针用：跳过动作输入，验证八波状态机。
        public void DebugCompleteAction()
        {
            if (mode != Mode.Action) return;
            waveProgress = waveGoal;
            if (wokou != null) foreach (var e in wokou) if (e != null) e.gameObject.SetActive(false);
            if (bosses != null) foreach (var e in bosses) if (e != null) e.gameObject.SetActive(false);
            enemiesLeft = 0;
            CheckActionComplete();
        }

        private void MarkWaveWon()
        {
            Act3State.wavesWon++;
            switch (currentWave)
            {
                case 1: Act3State.w1Held = true; break;
                case 2: Act3State.w2Held = true; Act3State.watergateHeld = true; break;
                case 3: Act3State.w3Held = true; Act3State.northGateHeld = true; break;
                case 4: Act3State.w4Won = true; Act3State.chiyanDefeated = true; break;
                case 5: Act3State.w5Solved = true; break;
                case 6: Act3State.w6Solved = true; break;
                case 7: Act3State.w7Held = true; break;
                case 8: Act3State.w8Won = true; Act3State.guiwoDefeated = true; break;
            }
        }

        // ------------------------------------------------------------ special
        private void BeginSuspect()
        {
            mode = Mode.Suspect;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            objective = "W5 内应：三选一指认";
        }

        public void ChooseSuspect(int index)
        {
            if (mode != Mode.Suspect) return;
            traitorChoice = index == 0 ? "陈盐商" : index == 1 ? "王执" : "阿贵";
            Act3State.traitorChoice = traitorChoice;
            Act3State.LogChoice("W5 愧顽簿：指认 " + traitorChoice);
            // 证据链：煮过盐 + 名录全 -> 陈盐商；名录能对上 -> 王执；都没有才落到阿贵。
            int truth = (Act3State.saltDone && Act3State.legacyNames >= 10) ? 0
                : (Act3State.legacyNames >= 10 || Act3State.genealogy >= 5) ? 1 : 2;
            Act3State.traitorCorrect = index == truth;
            if (Act3State.traitorCorrect)
            {
                Act3State.clanPrestige = Mathf.Min(10, Act3State.clanPrestige + 1);
                objective = "指认对了：族望 +1。真内应：" + traitorChoice;
            }
            else
            {
                Act3State.clanPrestige = Mathf.Max(1, Act3State.clanPrestige - 2);
                objective = "指认错了：族望 -2。内应跑了，下一波少一个兵。";
                Act3State.soldiers = Mathf.Max(1, Act3State.soldiers - 1);
            }
            ShowLine("旁白", "东门被人从里面打开了。内应往门洞跑，拔枪追上去。", BeginTraitorFight);
        }

        private void BeginTraitorFight()
        {
            Act3State.w5FightPhase = true;
            mode = Mode.Action;
            waveGoal = 0;
            waveProgress = 0;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (player != null) player.Teleport(new Vector3(0f, 0.15f, -24f), 180f);
            HideEnemies();
            Vector3[] spots =
            {
                new Vector3(0f, 0f, -28f), new Vector3(-2.2f, 0f, -27f), new Vector3(2.2f, 0f, -27f)
            };
            enemiesLeft = 0;
            if (wokou != null)
            {
                for (int i = 0; i < spots.Length && i < wokou.Length; i++)
                {
                    Act3Enemy e = wokou[i];
                    if (e == null) continue;
                    e.gameObject.SetActive(true);
                    e.Configure(this, player, 3, false, "", 1.35f, 9f);
                    e.Place(spots[i], 180f);
                    e.holdPosition = false;
                    enemiesLeft++;
                }
            }
            objective = "东门门洞：清掉内应（左键刺 / 右键挡 / 空格闪）";
        }

        private void BeginGrain()
        {
            mode = Mode.Grain;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            objective = "W6 分粮：留种 / 军粮 / 均分";
        }

        public void ChooseGrain(int index)
        {
            if (mode != Mode.Grain) return;
            if (index == 0)
            {
                grainChoice = "留种";
                Act3State.morale = Mathf.Max(1, Act3State.morale - 1);
                Act3State.soldiers = Mathf.Max(1, Act3State.soldiers - 1);
            }
            else if (index == 1)
            {
                grainChoice = "军粮";
                Act3State.soldiers = Mathf.Min(12, Act3State.soldiers + 2);
                Act3State.morale = Mathf.Max(1, Act3State.morale - 2);
            }
            else
            {
                grainChoice = "均分";
                Act3State.morale = Mathf.Min(10, Act3State.morale + 2);
                Act3State.soldiers = Mathf.Max(1, Act3State.soldiers - 1);
                Act3State.food = Mathf.Max(0, Act3State.food - 2);
            }
            Act3State.grainChoice = grainChoice;
            Act3State.LogChoice("W6 分粮：" + grainChoice);
            BeginCommand();
        }

        // ------------------------------------------------------------ command
        private void BeginCommand()
        {
            mode = Mode.Command;
            commandIndex = -1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            objective = "战中指挥 · " + CommandTitle(currentWave);
        }

        private string CommandTitle(int wave)
        {
            switch (wave)
            {
                case 1: return "先稳住哪一边？";
                case 2: return "水门：开闸、闭闸还是取水？";
                case 3: return "北门告急：调南门、放狼烟还是亲自去？";
                case 4: return "水门火起：开闸、闭闸还是取水？";
                case 5: return "内应开门：追、守还是设伏？";
                case 6: return "粮仓被烧：救粮、救民还是救谱？";
                case 7: return "三处总攻：死守、诱敌还是分兵？";
                default: return "环海楼：齐射、落石还是开瓮城？";
            }
        }

        private string[] CommandOptions(int wave)
        {
            switch (wave)
            {
                case 1: return new[] { "稳住炮位", "先救码头", "清点活口" };
                case 2: return new[] { "开闸放水", "闭闸捉人", "取水" };
                case 3: return new[] { "调南门", "放狼烟", "亲自去" };
                case 4: return new[] { "开闸灭火", "闭闸保人", "取水" };
                case 5: return new[] { "追出城门", "守住门洞", "关门设伏" };
                case 6: return new[] { "救粮", "救民", "救谱" };
                case 7: return new[] { "死守", "诱敌", "分兵" };
                default: return new[] { "环海楼齐射", "落石", "开瓮城" };
            }
        }

        public void ChooseCommand(int index)
        {
            if (mode != Mode.Command) return;
            commandIndex = index;
            string[] opts = CommandOptions(currentWave);
            string choice = opts[Mathf.Clamp(index, 0, opts.Length - 1)];
            Act3State.LogChoice("W" + currentWave + " 指挥：" + choice);
            if (currentWave == 7) Act3State.w7Choice = choice;
            if (currentWave == 8) Act3State.w8Choice = choice;
            ApplyCommand(currentWave, index);
            if (currentWave == 3 && index == 2)
            {
                BeginSortie();
                return;
            }
            BeginAftermath();
        }

        private void BeginSortie()
        {
            sortiePhase = true;
            mode = Mode.Action;
            waveGoal = 0;
            waveProgress = 0;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (player != null) player.Teleport(new Vector3(0f, 0.15f, -44f), 180f);
            HideEnemies();
            Vector3[] spots =
            {
                new Vector3(0f, 0f, -48f), new Vector3(-2.2f, 0f, -49f), new Vector3(2.2f, 0f, -49f)
            };
            enemiesLeft = 0;
            if (wokou != null)
            {
                for (int i = 0; i < spots.Length && i < wokou.Length; i++)
                {
                    Act3Enemy e = wokou[i];
                    if (e == null) continue;
                    e.gameObject.SetActive(true);
                    e.Configure(this, player, 3, false, "", 1.4f, 10f);
                    e.Place(spots[i], 0f);
                    e.holdPosition = false;
                    enemiesLeft++;
                }
            }
            objective = "出城抗敌：你已在北门外（左键刺 / 右键挡 / 空格闪）";
        }

        private void ApplyCommand(int wave, int index)
        {
            switch (wave)
            {
                case 1:
                    if (index == 0) Act3State.defense = Mathf.Min(10, Act3State.defense + 1);
                    else if (index == 1) Act3State.morale = Mathf.Min(10, Act3State.morale + 1);
                    else Act3State.silver += 80;
                    break;
                case 2:
                    if (index == 0) { Act3State.water = Mathf.Max(0, Act3State.water - 2); Act3State.morale = Mathf.Min(10, Act3State.morale + 1); }
                    else if (index == 1) Act3State.defense = Mathf.Min(10, Act3State.defense + 1);
                    else Act3State.water = Mathf.Min(10, Act3State.water + 2);
                    break;
                case 3:
                    if (index == 0) Act3State.soldiers = Mathf.Min(12, Act3State.soldiers + 1);
                    else if (index == 1) Act3State.arrows = Mathf.Min(16, Act3State.arrows + 4);
                    else Act3State.defense = Mathf.Max(1, Act3State.defense - 1);
                    break;
                case 4:
                    if (index == 0) { Act3State.water = Mathf.Max(0, Act3State.water - 2); Act3State.defense = Mathf.Min(10, Act3State.defense + 1); }
                    else if (index == 1) Act3State.defense = Mathf.Max(1, Act3State.defense - 1);
                    else Act3State.water = Mathf.Min(10, Act3State.water + 1);
                    break;
                case 5:
                    if (index == 0) Act3State.clanPrestige = Mathf.Min(10, Act3State.clanPrestige + 1);
                    else if (index == 1) Act3State.morale = Mathf.Max(1, Act3State.morale - 1);
                    else Act3State.clanPrestige = Mathf.Min(10, Act3State.clanPrestige + 2);
                    break;
                case 6:
                    if (index == 0) Act3State.food = Mathf.Min(10, Act3State.food + 2);
                    else if (index == 1) Act3State.morale = Mathf.Min(10, Act3State.morale + 2);
                    else Act3State.genealogy = Mathf.Min(8, Act3State.genealogy + 1);
                    break;
                case 7:
                    if (index == 0) { Act3State.wallBreach = false; Act3State.defense = Mathf.Min(10, Act3State.defense + 1); }
                    else if (index == 1) { Act3State.wallBreach = !Act3State.traitorCorrect; Act3State.fireOil = Mathf.Min(8, Act3State.fireOil + 2); }
                    else { Act3State.wallBreach = Act3State.defense <= 3; Act3State.soldiers = Mathf.Min(12, Act3State.soldiers + 1); }
                    break;
                default:
                    Act3State.flagIntact = index != 2;
                    Act3State.defense = Mathf.Clamp(Act3State.defense + (index == 0 ? 1 : 0), 1, 10);
                    break;
            }
        }

        // ------------------------------------------------------------ aftermath
        private void BeginAftermath()
        {
            mode = Mode.Aftermath;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            objective = "第" + currentWave + "波战后 · 整备";
            string result = WaveResult(currentWave);
            string consequence = ChoiceConsequence(currentWave);
            if (!string.IsNullOrEmpty(consequence)) result += "\n" + consequence;
            ShowLine("旁白", result, () => ShowLine("王叔杲", "“下一波之前，只够补两样。”", BeginRepair));
        }

        private string ChoiceConsequence(int wave)
        {
            switch (wave)
            {
                case 1:
                    return Act3State.eastGateWeak
                        ? "东门只放了一个人：炮装得慢，墙外多冲上来一个。"
                        : "东门放了两个人：炮装得快，北门少了一个人。";
                case 2:
                    return Act3State.watergateFlow == "Open"
                        ? "水门开着：水冲得快，但多放进一个倭寇。"
                        : "水门闭着：人堵在闸室里，下一波调兵会更慢。";
                case 3:
                    return commandIndex == 0 ? "调了南门：北门少一个人，东门变空。"
                        : commandIndex == 1 ? "放了狼烟：援军会慢，北门墙头多掉一截。"
                        : "亲自出城：你在北门外打完这一阵，墙头交给别人。";
                case 4:
                    return councilA == 0 ? "保了水门：城墙火势更大，但水门还能转。"
                        : "保了城墙：水门闸板少一块，瓮城那边会更难。";
                case 5:
                    return Act3State.traitorCorrect
                        ? "指认对了：内应被拔掉，门洞里的刀少了一把。"
                        : "指认错了：真内应跑掉，下一波城防会从里面松一块。";
                case 6:
                    return Act3State.grainChoice == "留种"
                        ? "留了种：这个夏天要挨饿，但田里还有下一季。"
                        : Act3State.grainChoice == "军粮"
                            ? "军粮优先：兵多了，百姓的怨也多了。"
                            : "均分：人人少一口，但没有一个人被丢下。";
                case 7:
                    return Act3State.wallBreach
                        ? "三处节点只守住两处：缺口开了，瓮城必须提前接战。"
                        : "三处节点都守住了：城墙还完整，瓮城可以从容布阵。";
                default:
                    return Act3State.flagIntact
                        ? "旗还在：环海楼的齐射打完了最后一轮。"
                        : "旗烧了：齐射赢了，但旗面没有保住。";
            }
        }

        private string WaveResult(int wave)
        {
            switch (wave)
            {
                case 1: return "火船沉了两艘，最后一艘撞上码头。活口说：初五，水门有人接应。";
                case 2: return "水门保住了。水里漂着断绳和一把没拔出来的刀。";
                case 3: return "北门旗倒了三次，又立起来。最后一次，是阿贵立的。";
                case 4: return "赤焰退进火里。水门还在，水是热的。";
                case 5: return "愧顽簿合上时，族老的手还在抖。东门守住了。";
                case 6: return "粮仓还剩半仓。分粮的人比拿刀的人更难做。";
                case 7: return "三处都守住了，但名字多了四行。";
                default: return "环海楼的旗补了一块。补旗的人没留名字。";
            }
        }

        private void BeginRepair()
        {
            mode = Mode.Repair;
            repairPicks = 0;
            for (int i = 0; i < repairChosen.Length; i++) repairChosen[i] = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            objective = "战后整备 · 六选二";
        }

        public void ChooseRepair(int index)
        {
            if (mode != Mode.Repair || index < 0 || index >= 6) return;
            if (!repairChosen[index])
            {
                if (repairPicks >= 2) return;
                repairChosen[index] = true;
                repairPicks++;
            }
            else
            {
                repairChosen[index] = false;
                repairPicks--;
            }
            if (repairPicks == 2) ApplyRepairs();
        }

        private void ApplyRepairs()
        {
            if (repairChosen[0]) { Act3State.stone = Mathf.Max(0, Act3State.stone - 1); Act3State.defense = Mathf.Min(10, Act3State.defense + 1); }
            if (repairChosen[1]) { Act3State.food = Mathf.Max(0, Act3State.food - 1); Act3State.silver = Mathf.Max(0, Act3State.silver - 50); Act3State.soldiers = Mathf.Min(12, Act3State.soldiers + 1); }
            if (repairChosen[2]) { Act3State.wood = Mathf.Max(0, Act3State.wood - 1); Act3State.silver = Mathf.Max(0, Act3State.silver - 50); Act3State.arrows = Mathf.Min(16, Act3State.arrows + 3); }
            if (repairChosen[3]) { Act3State.food = Mathf.Max(0, Act3State.food - 1); Act3State.salt = Mathf.Max(0, Act3State.salt - 1); Act3State.fireOil = Mathf.Min(8, Act3State.fireOil + 2); }
            if (repairChosen[4]) { Act3State.water = Mathf.Min(10, Act3State.water + 3); }
            if (repairChosen[5]) { Act3State.food = Mathf.Max(0, Act3State.food - 1); Act3State.morale = Mathf.Min(10, Act3State.morale + 1); Act3State.soldiers = Mathf.Min(12, Act3State.soldiers + 1); }
            Act3State.repairsDone = repairPicks;
            BeginRecord();
        }

        private void BeginRecord()
        {
            mode = Mode.Record;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            objective = "战后记谱 · 三个名字，选一个";
        }

        public void ChooseName(int index)
        {
            if (mode != Mode.Record || recordChoices == null || index < 0 || index >= recordChoices.Length) return;
            Act3State.AddName(recordChoices[index]);
            Act3State.LogChoice("W" + currentWave + " 记谱：" + recordChoices[index]);
            if (currentWave >= 8) BeginEnding();
            else StartWave(currentWave + 1);
        }

        private void BeginEnding()
        {
            mode = Mode.Ending;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ResolveEnding();
            objective = Act3State.endingTitle;
            Act3State.Summary();
        }

        private void ResolveEnding()
        {
            int score = Act3State.defense + Act3State.morale + Act3State.clanPrestige + Act3State.genealogy;
            if (Act3State.defense <= 3 || Act3State.wallBreach)
            {
                Act3State.endingId = "Retreat";
                Act3State.endingTitle = "结局 · 退守祠堂";
                Act3State.endingText = "城墙没有全守住。最后一场退到祠堂，谱被族老从火里抢出来。\n"
                    + "你守住了名字，但没有守住墙。";
            }
            else if (!Act3State.flagIntact)
            {
                Act3State.endingId = "FlagBurned";
                Act3State.endingTitle = "结局 · 旗烧了";
                Act3State.endingText = "鬼倭倒在瓮城，环海楼的旗烧掉了半面。\n"
                    + "城还在，补旗的人没有留下名字。";
            }
            else if (Act3State.grainChoice == "留种")
            {
                Act3State.endingId = "Seed";
                Act3State.endingTitle = "结局 · 把种子留下来";
                Act3State.endingText = "你把最后一批种子封进红袋。这个夏天人人挨饿，\n"
                    + "但秋天田里还会有新稻。";
            }
            else if (Act3State.grainChoice == "均分")
            {
                Act3State.endingId = "Shared";
                Act3State.endingTitle = "结局 · 均分";
                Act3State.endingText = "三只斗都见了底。没有人吃饱，但也没有人独自饿死。\n"
                    + "族望和民心留住了，兵员少了一个。";
            }
            else if (!Act3State.traitorCorrect)
            {
                Act3State.endingId = "InnerRot";
                Act3State.endingTitle = "结局 · 城在，内应在";
                Act3State.endingText = "东门守住了，可内应没有被真正拔掉。下一场雨里，门会再开一次。\n"
                    + "你保住了城，却没有保住“谁可以进城”。";
            }
            else if (Act3State.genealogy >= 6 && score >= 24)
            {
                Act3State.endingId = "CityAndRoster";
                Act3State.endingTitle = "结局 · 城在，谱在";
                Act3State.endingText = "八波之后，城墙还在，谱页也还在。\n"
                    + "你守住的不是一座城，是城里每一个能被写下来的名字。";
            }
            else if (Act3State.genealogy <= 4)
            {
                Act3State.endingId = "NamesLost";
                Act3State.endingTitle = "结局 · 城在，谱缺";
                Act3State.endingText = "城守住了，谱只留下几页。\n"
                    + "后来有人问起这一仗，你只能说出几个名字。";
            }
            else
            {
                Act3State.endingId = "Bitter";
                Act3State.endingTitle = "结局 · 惨胜";
                Act3State.endingText = "城还在，旗还在，人少了一半。\n"
                    + "这不是最好的结局，但已经是你当时能守住的东西。";
            }
        }

        // ------------------------------------------------------------ input
        private void Update()
        {
            if (dialogueActive)
            {
                if (Input.GetKeyDown(KeyCode.Space)) Advance();
                return;
            }
            if (mode == Mode.WaveCard)
            {
                if (Input.GetKeyDown(KeyCode.Space)) BeginCouncil();
                return;
            }
            if (mode == Mode.Action)
            {
                if (Input.GetMouseButtonDown(0)) TryStrike();
                if (Input.GetMouseButtonDown(1) && player != null) player.PlayGesture("A2_SpearParry", 0.25f);
                if (Input.GetKeyDown(KeyCode.Space) && player != null) player.Dodge();
                if (Input.GetKeyDown(KeyCode.Q)) UseVolley();
                if (Input.GetKeyDown(KeyCode.F)) UseOil();
            }
            else if (mode == Mode.Ending)
            {
                if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene("Act3_1560");
                if (Input.GetKeyDown(KeyCode.T)) EnterAct4(); // [B] Act4 hook
            }
        }

        // [B] Act4 hook：记下第三幕结局交给第四幕，谱页 match cut 转场（不硬切）进 Act4_1941
        private void EnterAct4()
        {
            if (Rupu.Act4.Act4Transition.Busy) return;
            Rupu.Act4.Act4Handoff.FromAct3(Act3State.endingId, Act3State.endingTitle, Act3State.genealogy, Act3State.namesRecorded);
            Rupu.Act4.Act4State.Reset();
            Rupu.Act4.Act4Transition.Enter(Rupu.CampaignProgress.Act4Scene);
        }

        private void TryStrike()
        {
            if (player == null || Time.time < player.attackReadyAt) return;
            player.attackReadyAt = Time.time + 0.36f;
            if (Time.time - lastAttackAt > 1.15f) attackCombo = 0;
            lastAttackAt = Time.time;
            attackCombo = (attackCombo + 1) % 3;
            int damage = 1;
            if (attackCombo == 0) player.PlayGesture("A2_SpearThrust", 0.42f);
            else if (attackCombo == 1) player.PlayGesture("A2_SpearSweep", 0.5f);
            else { player.PlayGesture("A2_SpearStamp", 0.55f); damage = 2; }

            Act3Enemy nearest = null;
            float best = attackCombo == 2 ? 3.8f : 3.3f;
            FindNearest(wokou, ref nearest, ref best);
            FindNearest(bosses, ref nearest, ref best);
            if (nearest != null) nearest.TakeHit(damage);
        }

        private void UseVolley()
        {
            if (player == null) return;
            if (volleyCharges <= 0)
            {
                objective = "本波箭雨已用完：军议/整备才能补";
                return;
            }
            if (Act3State.arrows < 2)
            {
                objective = "箭不足：需要 2 捆箭";
                return;
            }
            volleyCharges--;
            Act3State.arrows -= 2;
            objective = "箭雨：全屏敌军受创（箭 -2，本波剩 " + volleyCharges + " 次）";
            HitAll(1);
        }

        private void UseOil()
        {
            if (player == null) return;
            if (oilCharges <= 0)
            {
                objective = "本波火油已用完：军议/整备才能补";
                return;
            }
            if (Act3State.fireOil < 1)
            {
                objective = "火油不足：需要 1 坛";
                return;
            }
            oilCharges--;
            Act3State.fireOil--;
            objective = "火油：近身火场（火油 -1，本波剩 " + oilCharges + " 次）";
            HitAll(2);
        }

        private void HitAll(int damage)
        {
            if (wokou != null)
                foreach (var e in wokou)
                    if (e != null && !e.dead && e.gameObject.activeSelf) e.TakeHit(damage);
            if (bosses != null)
                foreach (var e in bosses)
                    if (e != null && !e.dead && e.gameObject.activeSelf) e.TakeHit(damage);
        }

        private void FindNearest(Act3Enemy[] list, ref Act3Enemy nearest, ref float best)
        {
            if (list == null) return;
            foreach (var e in list)
            {
                if (e == null || e.dead || !e.gameObject.activeSelf) continue;
                float d = Vector3.Distance(player.transform.position, e.transform.position);
                if (d < best) { best = d; nearest = e; }
            }
        }

        // ------------------------------------------------------------ dialogue
        private void ShowLine(string who, string text, Action done)
        {
            speaker = who;
            line = text;
            afterLine = done;
            dialogueActive = true;
        }

        private void Advance()
        {
            if (!dialogueActive) return;
            dialogueActive = false;
            Action cb = afterLine;
            afterLine = null;
            if (cb != null) cb();
        }

        private void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ------------------------------------------------------------ UI
        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 20);
            titleStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 24, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.96f, 0.88f, 0.66f);
            bodyStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 18, wordWrap = true };
            bodyStyle.normal.textColor = new Color(0.93f, 0.9f, 0.82f);
            smallStyle = new GUIStyle(bodyStyle) { fontSize = 15 };
            smallStyle.normal.textColor = new Color(0.8f, 0.78f, 0.7f);
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawHud();
            if (dialogueActive) DrawDialogue();
            else if (mode == Mode.WaveCard) DrawWaveCard();
            else if (mode == Mode.Council) DrawCouncil();
            else if (mode == Mode.Command) DrawCommand();
            else if (mode == Mode.Suspect) DrawSuspect();
            else if (mode == Mode.Grain) DrawGrain();
            else if (mode == Mode.Repair) DrawRepair();
            else if (mode == Mode.Record) DrawRecord();
            else if (mode == Mode.Ending) DrawEnding();
            if (mode == Mode.Action) DrawBossBar();
        }

        private void DrawHud()
        {
            Rect p = new Rect(20f, 16f, 560f, 184f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.78f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 16f, p.y + 8f, 508f, 28f),
                "第三幕 · 第" + currentWave + "波 · " + WaveTitles[currentWave - 1], titleStyle);
            GUI.Label(new Rect(p.x + 16f, p.y + 38f, 508f, 44f), objective, bodyStyle);
            GUI.Label(new Rect(p.x + 16f, p.y + 82f, 508f, 22f),
                "堡防 " + Act3State.defense + "　民心 " + Act3State.morale
                + "　族望 " + Act3State.clanPrestige + "　谱 " + Act3State.genealogy + " 页", smallStyle);
            GUI.Label(new Rect(p.x + 16f, p.y + 106f, 508f, 22f),
                "兵 " + Act3State.soldiers + "　药 " + Act3State.gunpowder
                + "　箭 " + Act3State.arrows + "　油 " + Act3State.fireOil
                + "　水 " + Act3State.water + "　粮 " + Act3State.food, smallStyle);
            if (mode == Mode.Action && player != null)
                GUI.Label(new Rect(p.x + 16f, p.y + 130f, 508f, 22f),
                    "体力 " + Mathf.RoundToInt(player.health) + " / 100　右键格挡　Q 箭雨 " + volleyCharges + "　F 火油 " + oilCharges, smallStyle);
            if (mode == Mode.Action) DrawGuide();
        }

        private void DrawGuide()
        {
            if (player == null) return;
            string expected = InteractionIdForWave(currentWave);
            Act3Interactable best = null;
            float bestDist = 999f;
            foreach (var i in UnityEngine.Object.FindObjectsOfType<Act3Interactable>())
            {
                if (i == null || i.director != this) continue;
                bool ok;
                if (currentWave == 5 && !Act3State.w5FightPhase)
                    ok = i.id == "evidence_salt" || i.id == "evidence_roster" || i.id == "evidence_gate";
                else if (currentWave == 7)
                    ok = i.id != null && i.id.StartsWith("node");
                else
                    ok = i.id == expected;
                if (!ok) continue;
                float d = Vector3.Distance(player.transform.position, i.transform.position);
                if (d < bestDist) { bestDist = d; best = i; }
            }
            if (best == null) return;
            Rect p = new Rect(Screen.width - 340f, 24f, 316f, 50f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.74f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 10f, p.y + 5f, 296f, 20f), "目标：" + best.label, smallStyle);
            GUI.Label(new Rect(p.x + 10f, p.y + 25f, 296f, 18f), Mathf.RoundToInt(bestDist) + "m · 走近按 E", smallStyle);
        }

        private void DrawWaveCard()
        {
            Rect p = new Rect(Screen.width * 0.5f - 330f, Screen.height * 0.5f - 150f, 660f, 300f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.9f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 24f, p.y + 18f, 612f, 32f), WaveDates[currentWave - 1] + " · " + WaveTitles[currentWave - 1], titleStyle);
            GUI.Label(new Rect(p.x + 24f, p.y + 58f, 612f, 24f), WavePlaces[currentWave - 1] + "　·　" + WaveModes[currentWave - 1], smallStyle);
            GUI.Label(new Rect(p.x + 24f, p.y + 94f, 612f, 110f), WaveBriefs[currentWave - 1], bodyStyle);
            GUI.Label(new Rect(p.x + 24f, p.y + 230f, 612f, 24f), "空格 · 军议", bodyStyle);
        }

        private void DrawDialogue()
        {
            Rect p = new Rect(24f, Screen.height - 184f, 780f, 156f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.86f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 744f, 26f), speaker, titleStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 40f, 744f, 74f), line, bodyStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 126f, 744f, 20f), "空格 继续", smallStyle);
        }

        private void DrawCouncil()
        {
            Rect p = new Rect(24f, Screen.height - 310f, 680f, 284f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.86f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 644f, 28f), "军议 · " + CouncilQuestion(councilStep), titleStyle);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 56f, 644f, 44f), "甲　" + CouncilOption(councilStep, 0)))
                ResolveCouncil(councilStep, 0);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 112f, 644f, 44f), "乙　" + CouncilOption(councilStep, 1)))
                ResolveCouncil(councilStep, 1);
            GUI.Label(new Rect(p.x + 18f, p.y + 174f, 644f, 24f), "选完进入战场。", smallStyle);
        }

        private string CouncilQuestion(int q)
        {
            switch (currentWave)
            {
                case 1: return q == 0 ? "东门放几个人？" : "先备什么？";
                case 2: return q == 0 ? "水门怎么处理？" : "带什么下去？";
                case 3: return q == 0 ? "预备队放哪？" : "准备什么？";
                case 4: return q == 0 ? "保水门还是保城墙？" : "侦察还是多带火油？";
                case 5: return q == 0 ? "族谱怎么办？" : "带什么去东门？";
                case 6: return q == 0 ? "守哪里？" : "带谁？";
                case 7: return q == 0 ? "总策略？" : "先救哪？";
                default: return q == 0 ? "炮弹？" : "瓮城？";
            }
        }

        private string CouncilOption(int q, int opt)
        {
            if (q == 0)
            {
                switch (currentWave)
                {
                    case 1: return opt == 0 ? "2 义兵 + 阿贵（东门稳，北门少 1 人）" : "1 义兵，省 1 人给北门（装填慢）";
                    case 2: return opt == 0 ? "开闸放水（水 -2，W4 水多）" : "闭闸捉人（W3 调兵慢）";
                    case 3: return opt == 0 ? "北门 +2（东门空）" : "南门 +2（北门掉得快）";
                    case 4: return opt == 0 ? "保水门（城墙火 +1）" : "保城墙（水门板 -1）";
                    case 5: return opt == 0 ? "公开族谱（族望 +1，内应知情）" : "隐瞒（民心 -1，内应放松）";
                    case 6: return opt == 0 ? "守粮仓（水田被踩）" : "守水田（粮仓被烧）";
                    case 7: return opt == 0 ? "死守（堡防 +1，兵 -2）" : "诱敌（堡防 -1，火油 +2）";
                    default: return opt == 0 ? "实弹（P2 易，P3 难）" : "散弹（P2 难，P3 易）";
                }
            }
            switch (currentWave)
            {
                case 1: return opt == 0 ? "实弹 2 发" : "水桶 3 副";
                case 2: return opt == 0 ? "火把 + 火油" : "火把 + 水桶";
                case 3: return opt == 0 ? "狼烟（援军慢）" : "箭矢 +4";
                case 4: return opt == 0 ? "侦察（弱点可见）" : "多带 2 火油";
                case 5: return opt == 0 ? "带刀（多 2 兵）" : "带族约（多一条证据）";
                case 6: return opt == 0 ? "带民壮（人多，战力低）" : "带义兵（能打，城头少人）";
                case 7: return opt == 0 ? "东门" : "北门";
                default: return opt == 0 ? "开瓮城诱敌" : "闭门死守";
            }
        }

        private void DrawCommand()
        {
            Rect p = new Rect(24f, Screen.height - 300f, 680f, 274f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.86f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 644f, 28f), CommandTitle(currentWave), titleStyle);
            string[] opts = CommandOptions(currentWave);
            for (int i = 0; i < opts.Length; i++)
                if (GUI.Button(new Rect(p.x + 18f, p.y + 58f + i * 52f, 644f, 40f), (i + 1) + "　" + opts[i]))
                    ChooseCommand(i);
            GUI.Label(new Rect(p.x + 18f, p.y + 224f, 644f, 22f), "选择后立刻结算这一波。", smallStyle);
        }

        private void DrawSuspect()
        {
            Rect p = new Rect(24f, Screen.height - 390f, 700f, 364f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.9f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 664f, 28f), "愧顽簿 · 指认内应", titleStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 40f, 664f, 22f), "先看证据，再决定指认谁。", bodyStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 68f, 664f, 22f),
                Act3State.evidenceSalt
                    ? (Act3State.saltDone
                        ? "【证一】盐场账：陈盐商亏空二百两，货单对不上。"
                        : "【证一】盐场账：空的。第二幕没煮过盐。")
                    : "【证一】盐场账：还没查。", smallStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 94f, 664f, 22f),
                Act3State.evidenceRoster
                    ? (Act3State.legacyNames >= 10
                        ? "【证二】名录/门籍：王执儿子的名字被划掉，三更门籍有他。"
                        : "【证二】名录/门籍：名字没记全，门籍对不上。")
                    : "【证二】名录/门籍：还没查。", smallStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 120f, 664f, 22f),
                Act3State.evidenceGate
                    ? "【证三】腰牌/血布：阿贵替人开过门，但证据最弱。"
                    : "【证三】腰牌/血布：还没查。", smallStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 150f, 664f, 22f),
                "指认错：族望 -2，下一波少一个兵。", smallStyle);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 188f, 664f, 40f), "1　陈盐商（盐场账 / 银票）")) ChooseSuspect(0);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 236f, 664f, 40f), "2　王执（族约 / 门籍）")) ChooseSuspect(1);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 284f, 664f, 40f), "3　阿贵（腰牌 / 血布）")) ChooseSuspect(2);
        }

        private void DrawGrain()
        {
            Rect p = new Rect(24f, Screen.height - 310f, 680f, 284f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.88f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 644f, 28f), "水田分粮 · 三只斗", titleStyle);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 58f, 644f, 38f), "1　留种：民心 -1，兵员 -1，种子保住")) ChooseGrain(0);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 102f, 644f, 38f), "2　军粮优先：兵员 +2，民心 -2")) ChooseGrain(1);
            if (GUI.Button(new Rect(p.x + 18f, p.y + 146f, 644f, 38f), "3　均分：民心 +2，兵员 -1，粮 -2")) ChooseGrain(2);
            GUI.Label(new Rect(p.x + 18f, p.y + 200f, 644f, 22f), "没有最优解。", smallStyle);
        }

        private void DrawRepair()
        {
            Rect p = new Rect(24f, Screen.height - 360f, 700f, 334f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.88f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 664f, 28f), "战后整备 · 六选二", titleStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 38f, 664f, 20f), "已选 " + repairPicks + "/2", smallStyle);
            string[] labels =
            {
                "修墙　石-1 堡防+1", "募兵　粮-1 银-50 兵+1", "造箭　木-1 银-50 箭+3",
                "熬油　粮-1 盐-1 油+2", "取水　水+3", "分粮　粮-1 民心+1 兵+1"
            };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2, row = i / 2;
                bool sel = repairChosen[i];
                if (GUI.Button(new Rect(p.x + 18f + col * 330f, p.y + 72f + row * 54f, 314f, 40f),
                    (sel ? "✓ " : "　") + labels[i])) ChooseRepair(i);
            }
            GUI.Label(new Rect(p.x + 18f, p.y + 300f, 664f, 20f), "选满两项进入记谱。", smallStyle);
        }

        private void DrawRecord()
        {
            Rect p = new Rect(24f, Screen.height - 300f, 680f, 274f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.88f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 644f, 28f), "战后记谱 · 第" + currentWave + "波", titleStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 40f, 644f, 24f), "只选一个名字。写下的，才会留在谱上。", bodyStyle);
            for (int i = 0; i < recordChoices.Length; i++)
                if (GUI.Button(new Rect(p.x + 18f, p.y + 80f + i * 46f, 644f, 36f), (i + 1) + "　" + recordChoices[i]))
                    ChooseName(i);
        }

        private void DrawBossBar()
        {
            Act3Enemy boss = null;
            if (bosses != null)
                foreach (var b in bosses)
                {
                    if (b == null || b.dead || !b.gameObject.activeSelf) continue;
                    boss = b;
                    break;
                }
            if (boss == null) return;
            Rect p = new Rect(Screen.width * 0.5f - 260f, 20f, 520f, 42f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.8f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.Label(new Rect(p.x + 10f, p.y + 4f, 500f, 20f), "BOSS · " + boss.displayName, smallStyle);
            GUI.color = new Color(0.65f, 0.18f, 0.12f);
            GUI.DrawTexture(new Rect(p.x + 10f, p.y + 26f, 500f * boss.Health01, 8f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawEnding()
        {
            Rect p = new Rect(24f, Screen.height - 496f, 860f, 470f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.92f);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 18f, p.y + 8f, 824f, 28f), Act3State.endingTitle, titleStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 42f, 824f, 74f), Act3State.endingText, bodyStyle);
            var sb = new System.Text.StringBuilder();
            int start = Mathf.Max(0, Act3State.choiceLog.Count - 6);
            for (int i = start; i < Act3State.choiceLog.Count; i++)
                sb.AppendLine("· " + Act3State.choiceLog[i]);
            GUI.Label(new Rect(p.x + 18f, p.y + 124f, 824f, 120f), sb.ToString(), smallStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 256f, 824f, 120f), Act3State.Summary(), smallStyle);
            GUI.Label(new Rect(p.x + 18f, p.y + 430f, 824f, 22f), "按 R 重开八波 · 按 T 进入第四幕（1941 藏谱）", smallStyle); // [B] Act4 hook
        }
    }
}
