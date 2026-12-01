using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Rupu;

namespace Rupu.Act2
{
    public class Act2Director : MonoBehaviour
    {
        public enum Stage { Council, Explore, Martyr, Ending }
        private enum Mode { None, Sand, Salt, Roster, Courtyard, Covenant, Martyr, DayAction, NightBoard, Persuade, MartyrFight, MartyrBuild, MartyrProtect }

        public Stage stage = Stage.Council;
        public Act2Player player;
        public Act2Interactable sandtable;
        public Act2Interactable courtyard;
        public Act2Interactable saltField;
        public Act2Interactable rosterTable;
        public Act2Interactable covenantStele;
        public Act2Interactable nightTable;
        public Act2Interactable boatPoint;
        public Act2Interactable cannonPoint;
        public Act2SandTable sandTableVisual;
        public Camera sandCamera;
        public Transform elder;
        public Transform wangShugao;
        public Transform wangPei;
        public Transform wangDe;
        public Transform northGate;
        public Transform cannon;
        public Transform guideBeacon;
        public Transform saltFire;
        public Transform saltBrine;
        public Transform saltPan;
        public Transform courtyardIndoor;
        public GameObject worldWallRiver;
        public GameObject worldWallHill;
        public GameObject worldTowerEast;
        public GameObject worldTowerNorth;
        public GameObject worldConstructionCrew;
        public GameObject worldCompleteWall;
        public GameObject worldWangEnclosure;
        public GameObject northGateBuild;
        public GameObject civilianGroup;
        public GameObject wokouA;
        public GameObject wokouB;
        public GameObject wokouC;
        public Transform rosterProp;
        public string Objective { get; private set; } = "进祠堂议事";

        public bool IsSandMode => mode == Mode.Sand;
        public bool BlocksMovement =>
            stage == Stage.Council || stage == Stage.Ending || dialogueActive
            || mode == Mode.Sand || mode == Mode.Roster || mode == Mode.NightBoard
            || mode == Mode.Persuade || mode == Mode.MartyrBuild
            || mode == Mode.MartyrProtect;

        private readonly HashSet<string> completed = new HashSet<string>();
        private readonly Queue<Line> dialogue = new Queue<Line>();
        private Line currentLine;
        private bool dialogueActive;
        private Mode mode;
        private int saltStep;
        private int sandIndex;
        private int sandCameraIndex;
        private int dayActionIndex;
        private string pendingNextMain;
        private int martyrChoice;
        private bool martyrChoiceLocked;
        private int wokouKilled;
        private readonly HashSet<GameObject> deadWokou = new HashSet<GameObject>();
        private readonly int[] wokouHP = { 0, 0, 0 };
        private readonly float[] wokouAttackAt = { 0f, 0f, 0f };
        private float martyrHealth = 100f;
        private float martyrDodgeUntil;
        private int stepIndex;
        private int rosterIndex;
        private static readonly string[] Order = { "sandtable", "salt", "covenant", "courtyard", "roster" };
        private static readonly string[] RosterNames =
        {
            "王汝明", "王大顺", "王阿四", "王叔通", "王二郎", "陈阿福", "王汝良", "王福", "王小乙", "王光祖",
            "林阿七", "王汝贵", "王三官", "王叔远", "王阿狗", "王长春", "王汝成", "周大", "王四九", "王叔达",
            "王细弟", "王汝忠", "王阿保", "王光明", "王大用", "黄阿三", "王五十", "王汝和", "王德", "王沛"
        };
        private static readonly string[] CovenantNames =
        {
            "助筑者免徭役三年", "守城死者，祠中留名", "三更后不得开城门",
            "盐场归公，牙行不得抽", "妇孺先撤", "匠人日给双粮"
        };
        private Transform guideTarget;
        private string guideLabel = "";
        private static int guideFrame = -1;
        private RenderTexture sandRT;
        private int lastSandFrame = -1;
        private float sandEnteredAt;
        private int lastWorldFrame = -1;

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle topStyle;
        private GUIStyle choiceStyle;
        private GUIStyle centerStyle;
        private Font font;
        private string resultText = "";

        private struct Line
        {
            public string speaker;
            public string text;
            public Action done;
            public Line(string s, string t, Action d = null) { speaker = s; text = t; done = d; }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Act2State.Reset();
            if (player == null) player = FindObjectOfType<Act2Player>();
            ShowLine("旁白", "嘉靖三十九年，春。永昌堡开工。族里摊银、摊工、摊命，只差一个会把城墙画在纸上的人。", () =>
            {
                ShowLine("族老", "“筑堡要七千两。王家出三千，其余摊派。墙是死的，人是活的。”", () =>
                {
                    ShowLine("王叔杲", "“先卖我的。”", () =>
                    {
                        ShowLine("王叔杲", "“墙砌起来，名字才留得下。”", () =>
                        {
                            ShowLine("族老", "“砌不起来，人都没了，留名字给谁看？”", BeginExplore);
                        });
                    });
                });
            });
        }

        private void BeginExplore()
        {
            stage = Stage.Explore;
            stepIndex = 0;
            mode = Mode.None;
            Act2State.day = 1;
            Objective = "第1天 · 在沙盘上定下筑堡三事";
            if (player != null) player.LookAt(new Vector3(-20f, 1f, 40f), 2f);
        }

        private void Update()
        {
            UpdateGuideTarget();

            if (dialogueActive)
            {
                if (Input.GetKeyDown(KeyCode.Space)) Advance();
                return;
            }

            if (mode == Mode.Sand)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) CycleSandCamera();
                return;
            }
            if (mode == Mode.Roster)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) RosterChoose(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) RosterChoose(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) RosterChoose(2);
                return;
            }
            if (mode == Mode.NightBoard)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ResolveDayAction(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ResolveDayAction(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) ResolveDayAction(2);
                else if (Input.GetKeyDown(KeyCode.Alpha4)) ResolveDayAction(3);
                return;
            }
            if (mode == Mode.Persuade)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ResolvePersuade(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ResolvePersuade(1);
                return;
            }
            if (mode == Mode.MartyrFight)
            {
                if (Input.GetMouseButtonDown(0)) TryStrike();
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    martyrDodgeUntil = Time.time + 0.35f;
                    if (player != null) player.PlayGesture("A2_SpearParry", 0.35f);
                }
                UpdateWokou();
                return;
            }
            if (mode == Mode.Courtyard || mode == Mode.Covenant || mode == Mode.Martyr
                || mode == Mode.MartyrBuild || mode == Mode.MartyrProtect) return;

            if (stage == Stage.Ending && Input.GetKeyDown(KeyCode.R))
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            if (stage == Stage.Ending && Input.GetKeyDown(KeyCode.T))
            {
                CampaignProgress.MarkAct2Complete();
                var data = Rupu.Act3.Act2ToAct3Legacy.Build();
                Rupu.Act3.Act3Bridge.EnterWith(data);
            }
        }

        public bool CanInteract(string id)
        {
            if (id == "night") return stage == Stage.Explore && mode == Mode.DayAction && !dialogueActive;
            if (stage != Stage.Explore || mode != Mode.None || dialogueActive) return false;
            if (completed.Contains(id)) return false;
            if (id == "boat" || id == "cannon") return stepIndex <= 3;
            if (id == "roster") return stepIndex == 4;
            if (stepIndex < 0 || stepIndex >= 4) return false;
            return id == Order[stepIndex];
        }

        public bool CompleteInteraction(string id)
        {
            if (!CanInteract(id)) return false;
            if (id == "night") { BeginNightBoard(); return true; }
            if (id == "boat") { BeginBoat(); return true; }
            if (id == "cannon") { BeginCannon(); return true; }
            if (id == "sandtable") { BeginSand(); return true; }
            if (id == "salt") { BeginSalt(); return true; }
            if (id == "roster") { BeginRoster(); return true; }
            if (id == "courtyard") { BeginCourtyard(); return true; }
            if (id == "covenant") { BeginCovenant(); return true; }
            return false;
        }

        // ------------------------------------------------------------ 第三幕设施
        public bool FacilityBuilt(string id)
        {
            switch (id)
            {
                case "arrow": return Act2State.facilityArrow;
                case "oil": return Act2State.facilityOil;
                case "grain": return Act2State.facilityGrain;
                case "signal": return Act2State.facilitySignal;
                default: return false;
            }
        }

        public bool CanBuildFacility(string id, int silverCost, int woodCost, int stoneCost)
        {
            if (stage != Stage.Explore || mode != Mode.None || dialogueActive) return false;
            if (FacilityBuilt(id)) return false;
            if (Act2State.silver < silverCost || Act2State.wood < woodCost || Act2State.stone < stoneCost) return false;
            return true;
        }

        public bool BuildFacility(string id, int silverCost, int woodCost, int stoneCost)
        {
            if (!CanBuildFacility(id, silverCost, woodCost, stoneCost)) return false;
            Act2State.silver -= silverCost;
            Act2State.wood -= woodCost;
            Act2State.stone -= stoneCost;
            switch (id)
            {
                case "arrow":
                    Act2State.facilityArrow = true;
                    Act2State.arrows += 4;
                    Objective = "已建箭楼：第三幕多 4 捆箭";
                    break;
                case "oil":
                    Act2State.facilityOil = true;
                    Act2State.oil += 2;
                    Objective = "已建油坊：第三幕多 2 坛火油";
                    break;
                case "grain":
                    Act2State.facilityGrain = true;
                    Act2State.food += 2;
                    Objective = "已建粮仓：第三幕多 2 粮";
                    break;
                case "signal":
                    Act2State.facilitySignal = true;
                    Act2State.morale = Mathf.Min(10, Act2State.morale + 1);
                    Objective = "已建旗台：第三幕族望 +1";
                    break;
            }
            return true;
        }

        // ------------------------------------------------------------ 场景实体选择
        public bool CanChoose(string id)
        {
            if (dialogueActive || stage == Stage.Council || stage == Stage.Ending) return false;
            if (mode == Mode.Salt && stepIndex == 1)
            {
                if (saltStep == 0) return id == "salt_fire";
                if (saltStep == 1) return id == "salt_brine";
                if (saltStep == 2) return id == "salt_pan";
            }
            if (mode == Mode.Courtyard)
            {
                if (id == "courtyard_self") return Act2State.trustShugao >= 2;
                return id == "courtyard_in" || id == "courtyard_out";
            }
            if (mode == Mode.Covenant)
            {
                if (id == "covenant_confirm") return Act2State.covenantTerms.Count == 3;
                return id != null && id.StartsWith("term_");
            }
            if (stage == Stage.Martyr && mode == Mode.Martyr && !martyrChoiceLocked)
                return id == "martyr_follow" || id == "martyr_stay" || id == "martyr_protect";
            return false;
        }

        public void Choose(string id, int option)
        {
            if (!CanChoose(id)) return;
            if (lastWorldFrame == Time.frameCount) return;
            lastWorldFrame = Time.frameCount;
            if (id == "salt_fire" || id == "salt_brine" || id == "salt_pan") { SaltStep(); return; }
            if (id == "courtyard_in") { CourtyardChoose(CourtyardChoice.Inside); return; }
            if (id == "courtyard_out") { CourtyardChoose(CourtyardChoice.Outside); return; }
            if (id == "courtyard_self") { CourtyardChoose(CourtyardChoice.Self); return; }
            if (id == "covenant_confirm") { if (Act2State.covenantTerms.Count == 3) CovenantConfirm(); return; }
            if (id != null && id.StartsWith("term_"))
            {
                int index;
                if (!int.TryParse(id.Substring(5), out index)) return;
                if (Act2State.covenantTerms.Contains(index)) Act2State.covenantTerms.Remove(index);
                else if (Act2State.covenantTerms.Count < 3) Act2State.covenantTerms.Add(index);
                Objective = "族约：" + Act2State.covenantTerms.Count + "/3 条，选满后到碑前按 E 刻碑";
                return;
            }
            if (id == "martyr_follow") ResolveMartyr(0);
            else if (id == "martyr_stay") ResolveMartyr(1);
            else if (id == "martyr_protect") ResolveMartyr(2);
        }

        // ------------------------------------------------------------ 沙盘
        private void BeginSand()
        {
            mode = Mode.Sand;
            sandIndex = 0;
            sandCameraIndex = 0;
            sandEnteredAt = Time.unscaledTime;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Objective = "沙盘：定墙线、敌台、水门 · Tab 切换机位";
            if (sandTableVisual != null) sandTableVisual.ResetVisual();
            if (sandCamera != null)
            {
                sandRT = new RenderTexture(1280, 720, 16, RenderTextureFormat.ARGB32);
                sandRT.Create();
                sandCamera.targetTexture = sandRT;
                sandCamera.gameObject.SetActive(true);
                sandCamera.enabled = true;
                sandCamera.cullingMask = 1 << 31;
                if (player != null && player.PlayerCamera != null) player.PlayerCamera.enabled = true;
                SetSandCamera(0);
            }
        }

        private void CycleSandCamera()
        {
            sandCameraIndex = (sandCameraIndex + 1) % 3;
            SetSandCamera(sandCameraIndex);
        }

        private void SetSandCamera(int index)
        {
            if (sandCamera == null || sandTableVisual == null) return;
            string[] names = { "Overview", "East", "North" };
            Transform cam = FindDeep(sandTableVisual.transform, "CAM_" + names[index]);
            Transform look = FindDeep(sandTableVisual.transform, "LOOK_" + names[index]);
            if (cam == null || look == null) return;
            sandCamera.transform.position = cam.position;
            sandCamera.transform.LookAt(look.position);
            Objective = "沙盘：" + new[] { "全景", "东墙", "北墙" }[index] + " · Tab 切换机位";
        }

        public void ChooseSand(string decision, int option)
        {
            if (!IsSandMode || lastSandFrame == Time.frameCount || Time.unscaledTime < sandEnteredAt + 0.35f) return;
            lastSandFrame = Time.frameCount;
            int index = decision == "wall" ? 0 : decision == "tower" ? 1 : decision == "water" ? 2 : -1;
            if (index < 0 || index != sandIndex) return;
            SandChoose(option);
        }

        private void SandChoose(int side)
        {
            if (sandIndex == 0)
            {
                Act2State.wall = side == 0 ? WallLine.River : WallLine.Hill;
                Act2State.silver -= side == 0 ? 200 : 100;
                if (side == 0) { Act2State.defense += 1; Act2State.trustPei = Mathf.Min(3, Act2State.trustPei + 1); }
                else { Act2State.morale += 1; Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1); }
            }
            else if (sandIndex == 1)
            {
                Act2State.tower = side == 0 ? TowerChoice.East : TowerChoice.North;
                if (side == 0) Act2State.trustPei = Mathf.Min(3, Act2State.trustPei + 1);
                else Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1);
            }
            else if (sandIndex == 2)
            {
                Act2State.watergate = side == 0 ? WaterGateChoice.Open : WaterGateChoice.Closed;
                if (side == 0) { Act2State.silver -= 100; Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1); }
                else { Act2State.morale += 1; Act2State.trustPei = Mathf.Min(3, Act2State.trustPei + 1); }
            }
            sandIndex++;
            if (sandTableVisual != null)
            {
                if (sandIndex == 1) sandTableVisual.PlayRise(Act2State.wall);
                else sandTableVisual.Apply();
            }
            ApplyWorldState();
            if (player != null) player.PlayGesture(sandIndex == 3 ? "A2_PullString" : "A2_PlantStake", 1.2f);
            if (sandIndex >= 3)
            {
                ShowLine("王沛", "“打偏一尺，死的是墙下的人。”", () =>
                {
                    FinishPoint("sandtable", "沙盘定案：墙线 " + Act2State.WallText + " / 敌台 " + Act2State.TowerText + " / 水门 " + Act2State.WaterText);
                });
            }
        }

        private void ApplyWorldState()
        {
            if (worldWallRiver != null) worldWallRiver.SetActive(Act2State.wall == WallLine.River);
            if (worldWallHill != null) worldWallHill.SetActive(Act2State.wall == WallLine.Hill);
            if (worldTowerEast != null) worldTowerEast.SetActive(Act2State.tower == TowerChoice.East);
            if (worldTowerNorth != null) worldTowerNorth.SetActive(Act2State.tower == TowerChoice.North);
            if (worldWangEnclosure != null) worldWangEnclosure.SetActive(Act2State.courtyard == CourtyardChoice.Inside);
        }

        // ------------------------------------------------------------ 盐场
        private void BeginSalt()
        {
            mode = Mode.Salt;
            saltStep = 0;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Objective = "第2天 · 盐场：火塘 → 卤缸 → 盐盘";
        }

        private void SaltStep()
        {
            saltStep++;
            if (saltStep == 1) Objective = "盐场：去卤缸，按 E 下卤水";
            else if (saltStep == 2) Objective = "盐场：去盐盘，按 E 起盐";
            if (saltStep >= 3)
            {
                Act2State.salt += 2;
                Act2State.silver += 150;
                Act2State.food = Mathf.Max(0, Act2State.food - 1);
                Act2State.saltDone = true;
                FinishPoint("salt", "盐场起盐：银 +150，盐 +2，粮 -1。");
            }
        }

        // ------------------------------------------------------------ 日间行动
        private void BeginDayAction(int number, string nextMain)
        {
            mode = Mode.DayAction;
            dayActionIndex = number;
            pendingNextMain = nextMain;
            Act2State.day = number;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (player != null) player.ClearFocus();
            Objective = "第" + number + "天 · 入夜：回祠堂夜议";
            ShowLine("旁白", "第" + number + "天入夜。回祠堂，桌上的账、墙上的图、门口的人，只能选一样。");
        }

        private void BeginNightBoard()
        {
            mode = Mode.NightBoard;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Objective = "第" + dayActionIndex + "天 · 夜议：只够做一件事";
        }

        private void ResolveDayAction(int choice)
        {
            if (mode != Mode.NightBoard || dialogueActive) return;
            mode = Mode.None;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (choice == 0)
            {
                Act2State.stone += 1;
                Act2State.defense += 1;
                Act2State.labor = Mathf.Max(0, Act2State.labor - 1);
                ShowLine("旁白", "巡工：你在北墙抓到一处偷工，拆了重砌。石 +1，堡防 +1，工 -1。", AfterDayAction);
            }
            else if (choice == 1)
            {
                int before = Act2State.recordedNames;
                Act2State.recordedNames = Mathf.Min(30, Act2State.recordedNames + 3);
                Act2State.genealogy = Act2State.Pages;
                ShowLine("旁白", "记名：你就着油灯写了 " + Mathf.Min(3, Act2State.recordedNames - before)
                    + " 个名字。记住 " + Act2State.recordedNames + "/30；这一夜没有巡工。", AfterDayAction);
            }
            else if (choice == 2)
            {
                Act2State.silver += 150;
                Act2State.salt += 2;
                Act2State.food = Mathf.Max(0, Act2State.food - 1);
                ShowLine("旁白", "筹银：你把盐场的账翻了一遍，凑出一百五十两。银 +150，盐 +2。", AfterDayAction);
            }
            else
            {
                mode = Mode.Persuade;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Objective = "第" + dayActionIndex + "天 · 劝人：劝王沛，还是劝王叔杲？";
                ShowLine("旁白", "劝人不能靠空话。你只能去一个人那里，听他把话说完。");
            }
        }

        private void ResolvePersuade(int target)
        {
            if (mode != Mode.Persuade || dialogueActive) return;
            mode = Mode.None;
            Act2State.food = Mathf.Max(0, Act2State.food - 1);
            Act2State.morale += 1;
            if (target == 0)
            {
                Act2State.trustPei = Mathf.Min(3, Act2State.trustPei + 1);
                if (wangPei != null) { var a = wangPei.GetComponent<Act2Actor>(); if (a != null) a.Play("A2_SpearStamp", 2f); }
                ShowLine("王沛", "“你肯听我把话说完，就够了。墙要留人守，不是留下来看。”", AfterDayAction);
            }
            else
            {
                Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1);
                if (wangShugao != null) { var a = wangShugao.GetComponent<Act2Actor>(); if (a != null) a.Play("A2_Abacus", 2f); }
                ShowLine("王叔杲", "“你肯听账，我就敢把最后一段墙交给你。”", AfterDayAction);
            }
        }

        private void AfterDayAction()
        {
            mode = Mode.None;
            if (pendingNextMain == "day5")
            {
                BeginDayAction(5, null);
                return;
            }
            if (!string.IsNullOrEmpty(pendingNextMain))
            {
                BeginNextMain(pendingNextMain);
                return;
            }
            BeginMartyr();
        }

        private void BeginNextMain(string id)
        {
            mode = Mode.None;
            stage = Stage.Explore;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (id == "salt") { stepIndex = 1; Act2State.day = 2; Objective = "第2天 · 去盐场煮盐"; }
            else if (id == "covenant") { stepIndex = 2; Act2State.day = 3; Objective = "第3天 · 去族约碑，挑三条刻上"; }
            else if (id == "courtyard") { stepIndex = 3; Act2State.day = 4; Objective = "第4天 · 去王叔杲宅，定宅院"; }
        }

        // ------------------------------------------------------------ 名录
        private void BeginRoster()
        {
            mode = Mode.Roster;
            rosterIndex = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Objective = "第5天 · 战后名录：全记 / 只记死者 / 收起";
            ResetRosterVisual(0);
        }

        private void RosterChoose(int choice)
        {
            if (mode != Mode.Roster) return;
            mode = Mode.None;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            int count = choice == 0 ? 30 : choice == 1 ? 12 : 0;
            Act2State.recordedNames = count;
            Act2State.roster = choice == 0 ? RosterChoice.Full : choice == 1 ? RosterChoice.Partial : RosterChoice.NoneRecorded;
            Act2State.rosterDone = true;
            Act2State.genealogy = Act2State.Pages;
            string message;
            if (choice == 0)
            {
                Act2State.morale += 1;
                Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1);
                ResetRosterVisual(RosterNames.Length);
                message = "你把三十个名字都写上了。谱 7 页，民心 +1。";
            }
            else if (choice == 1)
            {
                Act2State.morale = Mathf.Max(0, Act2State.morale - 1);
                Act2State.defense += 1;
                ResetRosterVisual(12);
                message = "你只记了十二个战死者，省下的时间去修墙。谱 3 页，堡防 +1，民心 -1。";
            }
            else
            {
                Act2State.morale = Mathf.Max(0, Act2State.morale - 1);
                Act2State.defense += 1;
                Act2State.silver += 100;
                ResetRosterVisual(0);
                message = "你合上名录去赶工。谱只留 1 页，银 +100、堡防 +1，民心 -1。";
            }
            FinishPoint("roster", message);
        }

        private void ResetRosterVisual(int visible)
        {
            if (rosterProp == null) return;
            for (int i = 0; i < RosterNames.Length; i++)
            {
                Transform row = FindDeep(rosterProp, "InkRow_" + (i + 1).ToString("00"));
                if (row != null) row.gameObject.SetActive(i < visible);
            }
        }

        private void SetRosterVisual(int index)
        {
            if (rosterProp == null || index < 0) return;
            Transform row = FindDeep(rosterProp, "InkRow_" + (index + 1).ToString("00"));
            if (row != null)
            {
                row.gameObject.SetActive(true);
                foreach (Transform t in row.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true);
            }
        }

        // ------------------------------------------------------------ 王宅 / 族约
        private void BeginCourtyard()
        {
            mode = Mode.Courtyard;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Objective = "王宅：田契 / 门洞 / 梁木，三选一";
            ShowLine("王叔杲", "“圈进来，多三百两。”", () =>
            {
                ShowLine("王叔杲", "“墙是给族里砌的，不是给我砌的。”", () =>
                {
                    ShowLine("旁白", "田契在桌上，门洞在身后，梁木在屋角。", () =>
                    {
                        Objective = "王宅：田契 / 门洞 / 梁木";
                    });
                });
            });
        }

        private void CourtyardChoose(CourtyardChoice choice)
        {
            if (choice == CourtyardChoice.Self && Act2State.trustShugao < 2)
            {
                ShowLine("王叔杲", "“你还没跟我算过账。梁木不能交给你。”");
                return;
            }
            Act2State.courtyard = choice;
            if (choice == CourtyardChoice.Inside)
            {
                Act2State.silver -= 300;
                Act2State.defense += 1;
                Act2State.trustShugao = Mathf.Max(0, Act2State.trustShugao - 1);
                if (wangShugao != null) { var a = wangShugao.GetComponent<Act2Actor>(); if (a != null) a.Play("A2_SlamDeed", 2f); }
            }
            else if (choice == CourtyardChoice.Outside)
            {
                Act2State.morale += 1;
                Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1);
            }
            else
            {
                Act2State.morale += 1;
                Act2State.defense += 1;
                Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 2);
                if (wangShugao != null) { var a = wangShugao.GetComponent<Act2Actor>(); if (a != null) a.Play("A2_PryBeam", 3f); }
                if (player != null) player.PlayGesture("A2_PryBeam", 3f);
                SetWangHouseBeamRemoved();
            }
            ApplyWorldState();
            FinishPoint("courtyard", "王宅：" + Act2State.CourtyardText);
        }

        private void SetWangHouseBeamRemoved()
        {
            GameObject wh = GameObject.Find("Act2_WangHouse");
            if (wh == null) return;
            Transform intact = FindDeep(wh.transform, "State_Beam_Intact");
            Transform removed = FindDeep(wh.transform, "State_Beam_Removed");
            if (intact != null) intact.gameObject.SetActive(false);
            if (removed != null) removed.gameObject.SetActive(true);
        }

        private void BeginCovenant()
        {
            mode = Mode.Covenant;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Objective = "族约：六条里挑三条刻碑";
        }

        private void CovenantConfirm()
        {
            foreach (int term in Act2State.covenantTerms)
            {
                switch (term)
                {
                    case 0: // 助筑者免徭役三年
                        Act2State.silver = Mathf.Max(0, Act2State.silver - 150);
                        Act2State.morale += 2;
                        break;
                    case 1: // 守城死者，祠中留名
                        Act2State.genealogy += 1;
                        Act2State.morale += 1;
                        break;
                    case 2: // 三更后不得开城门
                        Act2State.defense += 1;
                        Act2State.morale = Mathf.Max(0, Act2State.morale - 1);
                        break;
                    case 3: // 盐场归公，牙行不得抽
                        Act2State.silver += 200;
                        Act2State.trustShugao = Mathf.Max(0, Act2State.trustShugao - 1);
                        break;
                    case 4: // 妇孺先撤
                        Act2State.morale += 2;
                        Act2State.defense = Mathf.Max(0, Act2State.defense - 1);
                        break;
                    case 5: // 匠人日给双粮
                        Act2State.food = Mathf.Max(0, Act2State.food - 2);
                        Act2State.trustShugao = Mathf.Min(3, Act2State.trustShugao + 1);
                        break;
                }
            }
            if (player != null) player.PlayGesture("A2_ChiselLoop", 2f);
            FinishPoint("covenant", "族约刻碑：三条。");
        }

        // ------------------------------------------------------------ 可选：看船 / 试炮
        private void BeginBoat()
        {
            completed.Add("boat");
            Act2State.boatSeen = true;
            Act2State.trustPei = Mathf.Min(3, Act2State.trustPei + 1);
            if (wangPei != null)
            {
                var a = wangPei.GetComponent<Act2Actor>();
                if (a != null) a.Play("A2_LookOutLoop", 4f);
            }
            ShowLine("王沛", "“看船，不要看帆。看它吃水多深，就知道它载的是货，还是人。”", () =>
            {
                ShowLine("旁白", "你在北门站了一会儿。王沛没有回头，但把望远镜往你这边偏了半寸。", () =>
                {
                    Objective = stepIndex == 0 ? "第1天 · 回沙盘，定下筑堡三事" : "继续当前筑堡任务";
                });
            });
        }

        private void BeginCannon()
        {
            completed.Add("cannon");
            Act2State.cannonSeen = true;
            Act2State.trustPei = Mathf.Min(3, Act2State.trustPei + 1);
            Act2State.defense += 1;
            if (wangPei != null)
            {
                var a = wangPei.GetComponent<Act2Actor>();
                if (a != null) a.Play("A2_FireCannon", 3f);
            }
            if (player != null) player.PlayGesture("A2_LoadCannon", 2f);
            ShowLine("王沛", "“打偏一尺，死的是墙下的人。你来点这一次。”", () =>
            {
                ShowLine("旁白", "炮响的时候，城墙上的灰落了你一身。王沛第一次没有骂你。", () =>
                {
                    Objective = stepIndex == 0 ? "第1天 · 回沙盘，定下筑堡三事" : "继续当前筑堡任务";
                });
            });
        }

        // ------------------------------------------------------------ 殉难
        private void BeginMartyr()
        {
            stage = Stage.Martyr;
            mode = Mode.None;
            martyrChoiceLocked = false;
            wokouKilled = 0;
            Objective = "第5天 · 北门殉难：跟出去 / 守工地 / 护民撤祠";
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (player != null && northGate != null)
            {
                player.Teleport(northGate.position + new Vector3(0f, 0.1f, -10.5f), 180f);
                player.LookAt(northGate.position + new Vector3(0f, 1f, -18f), 2f);
            }
            if (wangPei != null && northGate != null) wangPei.position = northGate.position + new Vector3(-2f, 0f, -12f);
            if (wangDe != null && northGate != null) wangDe.position = northGate.position + new Vector3(2f, 0f, -11.5f);
            SetWokou(false);
            ShowLine("旁白", "北门急报：三十余倭自官道压来，最后一段墙还没合龙。", () =>
            {
                ShowLine("王沛", "“枪留下。人出去。”", () =>
                {
                    ShowLine("王德", "“叔，我走前面。”", () =>
                    {
                        ShowLine("旁白", MartyrSituation(), () =>
                        {
                            ShowLine("旁白", "三个站位，选一个。", () =>
                            {
                                mode = Mode.Martyr;
                            });
                        });
                    });
                });
            });
        }

        private string MartyrSituation()
        {
            string wall = Act2State.wall == WallLine.River
                ? "东墙贴着河，水门还在；北门是唯一的缺口。"
                : "西墙靠着山，北门是最后一道门。";
            string gate = Act2State.watergate == WaterGateChoice.Open
                ? "水门开着，百姓还能从水路走。"
                : "水门闭着，所有人都得走北门。";
            string house = Act2State.courtyard == CourtyardChoice.Inside
                ? "王宅圈在墙里，能收伤兵。"
                : Act2State.courtyard == CourtyardChoice.Outside
                    ? "王宅留在墙外，王叔杲把门闩留给了族人。"
                    : "王叔杲拆了自家梁木，水门多了一道撑木。";
            return wall + gate + house;
        }

        private void ResolveMartyr(int choice)
        {
            if (martyrChoiceLocked) return;
            martyrChoiceLocked = true;
            mode = Mode.Martyr;
            martyrChoice = choice;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            StartCoroutine(MartyrSequence(choice));
        }

        private IEnumerator MartyrSequence(int choice)
        {
            if (choice == 0)
            {
                Act2State.martyrChoice = "跟王沛出城";
                Objective = "北门外 · 左键出枪，空格闪避";
                mode = Mode.MartyrFight;
                if (player != null) player.Teleport(northGate.position + new Vector3(0f, 0.1f, -16f), 0f);
                PlaceWokou(3);
                while (wokouKilled < 3) yield return null;
                if (wangPei != null)
                {
                    var a = wangPei.GetComponent<Act2Actor>();
                    if (a != null) a.Play("A2_KneelDie", 3f);
                }
                yield return new WaitForSeconds(1.4f);
                Act2State.namedPei = true;
                Act2State.spearPei = true;
                Act2State.trustPei = 3;
                ShowLine("旁白", "王沛中矢，拄枪跪着没有倒。你把他的枪拔出来，枪缨是褪红的。", BeginFinalRoster);
            }
            else if (choice == 1)
            {
                Act2State.martyrChoice = "守工地合龙";
                mode = Mode.MartyrBuild;
                Objective = "北门工地 · 把最后一段墙合上";
                if (player != null) player.Teleport(northGate.position + new Vector3(0f, 0.1f, 3f), 180f);
                ActivateCrew(true);
                if (wangDe != null)
                {
                    var a = wangDe.GetComponent<Act2Actor>();
                    if (a != null) a.Play("A2_CloseGap", 3f);
                }
                if (player != null) player.PlayGesture("A2_PushLoop", 3f);
                yield return new WaitForSeconds(1.6f);
                ActivateClosure();
                yield return new WaitForSeconds(1.4f);
                SetWokou(false);
                Act2State.namedDe = true;
                Act2State.tagDe = true;
                Act2State.trustShugao = 3;
                ShowLine("旁白", "最后一块合龙石落下去，墙合上了。王沛和王德没有回来，只找回王德的腰牌。", BeginFinalRoster);
            }
            else
            {
                Act2State.martyrChoice = "护民撤祠堂";
                mode = Mode.MartyrProtect;
                Objective = "北门 · 带百姓撤回祠堂";
                ActivateCivilians(true);
                if (civilianGroup != null)
                {
                    foreach (var a in civilianGroup.GetComponentsInChildren<Act2Actor>(true)) a.Play("A2_FleeLoop", 5f);
                }
                if (wangDe != null)
                {
                    var a = wangDe.GetComponent<Act2Actor>();
                    if (a != null) a.Play("A2_GuideCrowdLoop", 3f);
                }
                if (civilianGroup != null)
                {
                    Vector3 from = civilianGroup.transform.position;
                    Vector3 to = new Vector3(-16f, 0f, 28f);
                    for (float t = 0f; t < 2.5f; t += Time.deltaTime)
                    {
                        civilianGroup.transform.position = Vector3.Lerp(from, to, t / 2.5f);
                        yield return null;
                    }
                }
                SetWokou(false);
                Act2State.nameless = true;
                Act2State.morale += 2;
                ShowLine("旁白", "百姓撤进祠堂，两具遗体都没抢回来。名录上只能写“无名”。", BeginFinalRoster);
            }
        }

        private void PlaceWokou(int count)
        {
            deadWokou.Clear();
            SetWokou(false);
            wokouKilled = 0;
            GameObject[] all = { wokouA, wokouB, wokouC };
            martyrHealth = 100f;
            for (int i = 0; i < all.Length && i < count; i++)
            {
                GameObject w = all[i];
                if (w == null) continue;
                w.SetActive(true);
                w.transform.position = northGate.position + new Vector3(-4f + i * 3.5f, 0f, -12f + (i % 2) * 2f);
                wokouHP[i] = 3;
                wokouAttackAt[i] = Time.time + 1.2f + i * 0.4f;
                var a = w.GetComponent<Act2Actor>();
                if (a != null) a.Play("EN_SwordIdleLoop", 99f);
            }
        }

        private void UpdateWokou()
        {
            if (mode != Mode.MartyrFight || player == null) return;
            GameObject[] all = { wokouA, wokouB, wokouC };
            for (int i = 0; i < all.Length; i++)
            {
                GameObject w = all[i];
                if (w == null || !w.activeSelf || deadWokou.Contains(w)) continue;
                Vector3 to = player.transform.position - w.transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > 0.01f)
                    w.transform.rotation = Quaternion.RotateTowards(w.transform.rotation, Quaternion.LookRotation(to), 300f * Time.deltaTime);
                if (dist > 2.0f)
                {
                    w.transform.position += to.normalized * 1.35f * Time.deltaTime;
                }
                else if (Time.time >= wokouAttackAt[i])
                {
                    wokouAttackAt[i] = Time.time + 1.9f;
                    var a = w.GetComponent<Act2Actor>();
                    if (a != null) a.Play("EN_SwordAttack1", 1f);
                    if (Time.time > martyrDodgeUntil)
                    {
                        martyrHealth = Mathf.Max(0f, martyrHealth - 9f);
                        if (martyrHealth <= 0f)
                        {
                            martyrHealth = 100f;
                            martyrDodgeUntil = Time.time + 1.2f;
                        }
                    }
                }
            }
        }

        private void TryStrike()
        {
            if (mode != Mode.MartyrFight || player == null) return;
            GameObject[] all = { wokouA, wokouB, wokouC };
            int nearest = -1;
            float best = 3.4f;
            for (int i = 0; i < all.Length; i++)
            {
                GameObject w = all[i];
                if (w == null || !w.activeSelf || deadWokou.Contains(w)) continue;
                float d = Vector3.Distance(player.transform.position, w.transform.position);
                if (d < best) { best = d; nearest = i; }
            }
            if (nearest < 0) return;
            wokouHP[nearest]--;
            var actor = all[nearest].GetComponent<Act2Actor>();
            if (wokouHP[nearest] <= 0)
            {
                deadWokou.Add(all[nearest]);
                wokouKilled++;
                if (actor != null) actor.Play("EN_SwordDeath", 2f);
                StartCoroutine(HideWokouAfter(all[nearest], 2f));
            }
            else if (actor != null)
            {
                actor.Play("EN_SwordHit", 0.5f);
            }
            player.PlayGesture("A2_SpearThrust", 0.45f);
        }

        private IEnumerator HideWokouAfter(GameObject w, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (w != null) w.SetActive(false);
        }

        private void SetWokou(bool active)
        {
            if (wokouA != null) wokouA.SetActive(active);
            if (wokouB != null) wokouB.SetActive(active);
            if (wokouC != null) wokouC.SetActive(active);
        }

        private void ActivateCrew(bool active)
        {
            if (worldConstructionCrew != null) worldConstructionCrew.SetActive(active);
        }

        private void ActivateCivilians(bool active)
        {
            if (civilianGroup != null) civilianGroup.SetActive(active);
        }

        private void ActivateClosure()
        {
            if (northGateBuild == null) return;
            Transform closure = FindDeep(northGateBuild.transform, "Closure");
            if (closure != null) closure.gameObject.SetActive(true);
            Transform barricade = FindDeep(northGateBuild.transform, "Gap_Barricade");
            if (barricade != null) barricade.gameObject.SetActive(false);
        }

        private void CloseTheWall()
        {
            if (worldCompleteWall != null) worldCompleteWall.SetActive(true);
            if (northGateBuild != null) northGateBuild.SetActive(false);
            if (worldConstructionCrew != null) worldConstructionCrew.SetActive(false);
        }

        private void BeginFinalRoster()
        {
            stage = Stage.Explore;
            stepIndex = 4;
            mode = Mode.None;
            wokouKilled = 0;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Objective = "第5天 · 战后义师名录：记全 / 只记死者 / 收起";
            CloseTheWall();
            if (player != null && rosterTable != null)
            {
                player.Teleport(rosterTable.transform.position + new Vector3(0f, 0.1f, -2f), 0f);
                player.LookAt(rosterTable.transform.position + Vector3.up * 1.1f, 2f);
            }
            if (rosterTable != null) rosterTable.gameObject.SetActive(true);
        }

        private void FinishPoint(string id, string message)
        {
            completed.Add(id);
            mode = Mode.None;
            if (player != null) player.ClearFocus();
            if (sandCamera != null)
            {
                sandCamera.enabled = false;
                sandCamera.targetTexture = null;
                sandCamera.gameObject.SetActive(false);
            }
            if (sandRT != null)
            {
                sandRT.Release();
                Destroy(sandRT);
                sandRT = null;
            }
            if (player != null && player.PlayerCamera != null)
            {
                player.PlayerCamera.enabled = true;
                player.PlayerCamera.tag = "MainCamera";
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            ShowLine("旁白", message, () =>
            {
                if (id == "sandtable")
                {
                    if (worldConstructionCrew != null) worldConstructionCrew.SetActive(true);
                    ShowLine("王沛", "“墙线定了。动工。”", () => BeginDayAction(1, "salt"));
                    return;
                }
                if (id == "salt") { BeginDayAction(2, "covenant"); return; }
                if (id == "covenant") { BeginDayAction(3, "courtyard"); return; }
                if (id == "courtyard") { BeginDayAction(4, "day5"); return; }
                if (id == "roster") { ShowSummary(); return; }
                stepIndex = Mathf.Clamp(stepIndex + 1, 0, Order.Length - 1);
            });
        }

        private void ShowSummary()
        {
            stage = Stage.Ending;
            Objective = "";
            ApplyWorldState();
            CloseTheWall();
            Act2State.genealogy = Act2State.Pages;
            resultText = Act2State.Summary();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // ------------------------------------------------------------ 对话
        private void ShowLine(string speaker, string text, Action done = null)
        {
            dialogue.Enqueue(new Line(speaker, text, done));
            if (!dialogueActive)
            {
                dialogueActive = true;
                Next();
            }
        }

        private void Next()
        {
            if (dialogue.Count == 0)
            {
                dialogueActive = false;
                currentLine = default(Line);
                return;
            }
            currentLine = dialogue.Dequeue();
            if (currentLine.speaker == "族老" && elder != null) Face(elder);
            else if (currentLine.speaker == "王叔杲" && wangShugao != null) Face(wangShugao);
            else if (currentLine.speaker == "王沛" && wangPei != null) Face(wangPei);
        }

        private void Advance()
        {
            if (currentLine.done != null) currentLine.done();
            Next();
        }

        private void Face(Transform actor)
        {
            if (player != null && actor != null) player.LookAt(actor.position + Vector3.up * 1.4f, 2f);
        }

        // ------------------------------------------------------------ 指引
        private void UpdateGuideTarget()
        {
            if (mode == Mode.Salt)
            {
                if (saltStep == 0) { guideTarget = saltFire; guideLabel = "盐场 · 火塘"; }
                else if (saltStep == 1) { guideTarget = saltBrine; guideLabel = "盐场 · 卤缸"; }
                else { guideTarget = saltPan; guideLabel = "盐场 · 盐盘"; }
            }
            else if (mode == Mode.Courtyard) { guideTarget = courtyard != null ? courtyard.transform : null; guideLabel = "王宅 · 田契 / 门洞 / 梁木"; }
            else if (mode == Mode.Covenant) { guideTarget = covenantStele != null ? covenantStele.transform : null; guideLabel = "族约 · 供桌木牌 / 碑"; }
            else if (mode == Mode.Martyr) { guideTarget = northGate; guideLabel = "北门 · 出城 / 工地 / 祠堂"; }
            else if (mode == Mode.MartyrFight) { guideTarget = wokouA != null ? wokouA.transform : null; guideLabel = "左键出枪"; }
            else if (mode == Mode.DayAction) { guideTarget = nightTable != null ? nightTable.transform : null; guideLabel = "祠堂 · 夜议"; }
            else if (mode == Mode.NightBoard || mode == Mode.Persuade) { guideTarget = null; }
            else if (stage != Stage.Explore || stepIndex < 0 || stepIndex >= Order.Length)
            {
                guideTarget = null;
            }
            else
            {
                string id = Order[stepIndex];
                Act2Interactable target = null;
                if (id == "sandtable") target = sandtable;
                else if (id == "salt") target = saltField;
                else if (id == "covenant") target = covenantStele;
                else if (id == "courtyard") target = courtyard;
                else if (id == "roster") target = rosterTable;
                guideTarget = target != null ? target.transform : null;
                guideLabel = target != null ? target.label : "";
            }

            if (guideBeacon != null)
            {
                bool show = guideTarget != null && !dialogueActive;
                guideBeacon.gameObject.SetActive(show);
                if (show) guideBeacon.position = guideTarget.position + Vector3.up * 1.8f;
            }
        }

        // ------------------------------------------------------------ GUI
        private void OnGUI()
        {
            EnsureStyles();
            if (mode == Mode.Sand && sandRT != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), sandRT, ScaleMode.ScaleToFit);
            }
            if (!string.IsNullOrEmpty(Objective))
            {
                Rect top = new Rect(24f, 22f, 820f, 108f);
                GUI.color = new Color(0.04f, 0.03f, 0.02f, 0.72f);
                GUI.DrawTexture(top, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(top.x + 14f, top.y + 7f, 792f, 26f), "第二幕 · 筑堡", topStyle);
                GUI.Label(new Rect(top.x + 14f, top.y + 31f, 792f, 26f), "当前任务：" + Objective, topStyle);
                GUI.Label(new Rect(top.x + 14f, top.y + 55f, 792f, 24f),
                    "银 " + Act2State.silver + "　石 " + Act2State.stone + "　木 " + Act2State.wood
                    + "　工 " + Act2State.labor + "　粮 " + Act2State.food
                    + "　| 王沛 " + Act2State.trustPei + "/3　王叔杲 " + Act2State.trustShugao + "/3", topStyle);
                if (guideTarget != null && !dialogueActive)
                {
                    float d = player != null ? Vector3.Distance(player.transform.position, guideTarget.position) : 0f;
                    GUI.Label(new Rect(top.x + 14f, top.y + 79f, 792f, 24f), "目标：" + guideLabel + "　" + d.ToString("0") + "m", topStyle);
                }
            }

            if (!dialogueActive && guideTarget != null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 v = cam.WorldToViewportPoint(guideTarget.position + Vector3.up * 1.2f);
                    bool behind = v.z <= 0f;
                    if (behind) { v.x = 1f - v.x; v.y = 1f - v.y; }
                    float sx = Mathf.Clamp(v.x * Screen.width, 80f, Screen.width - 80f);
                    float sy = Mathf.Clamp((1f - v.y) * Screen.height, 80f, Screen.height - 80f);
                    string arrow = Arrow(sx, sy);
                    float d = player != null ? Vector3.Distance(player.transform.position, guideTarget.position) : 0f;
                    GUI.color = new Color(1f, 0.82f, 0.25f, 0.95f);
                    GUI.Label(new Rect(Screen.width - 340f, 126f, 316f, 32f), arrow + " " + guideLabel + "  " + d.ToString("0") + "m", topStyle);
                    GUI.color = Color.white;
                }
            }

            if (dialogueActive)
            {
                Rect panel = new Rect(24f, Screen.height - 220f, 620f, 160f);
                GUI.color = new Color(0.04f, 0.03f, 0.02f, 0.78f);
                GUI.DrawTexture(panel, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(panel.x + 20f, panel.y + 12f, 580f, 28f), currentLine.speaker, titleStyle);
                GUI.Label(new Rect(panel.x + 20f, panel.y + 44f, 580f, 78f), currentLine.text, bodyStyle);
                GUI.Label(new Rect(panel.x + 20f, panel.y + 128f, 580f, 22f), "空格 继续", topStyle);
            }

            if (!dialogueActive)
            {
                if (mode == Mode.Sand) DrawSand();
                else if (mode == Mode.Salt) DrawSalt();
                else if (mode == Mode.Roster) DrawRoster();
                else if (mode == Mode.Covenant) DrawCovenantLegend();
                else if (mode == Mode.Martyr) DrawMartyr();
                else if (mode == Mode.NightBoard) DrawDayAction();
                else if (mode == Mode.Persuade) DrawPersuade();
                else if (mode == Mode.MartyrFight) DrawMartyrFight();
            }

            if (stage == Stage.Ending)
            {
                GUI.color = new Color(0.02f, 0.018f, 0.015f, 0.93f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0f, 80f, Screen.width, 46f), "第二幕 · 筑堡 · 完", centerStyle);
                GUI.Label(new Rect(Screen.width / 2f - 380f, 150f, 760f, 360f), resultText, bodyStyle);
                GUI.Label(new Rect(0f, Screen.height - 90f, Screen.width, 28f), "按 T 进入第三幕 · 守城　　R 重看第二幕", centerStyle);
            }
        }

        private void DrawSand()
        {
            string[] question = { "一、城墙走向", "二、敌台", "三、水门" };
            string[] optionA =
            {
                "贴河：护码头/水门　堡防+1　银-200",
                "东台：对海口　第1/8波火炮",
                "开：通舟楫　工期-1　第2波潜入难"
            };
            string[] optionB =
            {
                "靠山：护田/粮道　民心+1　银-100",
                "北台：对官道　第3/7波箭塔",
                "闭：防内应　民心+1　第2波易"
            };
            int i = Mathf.Clamp(sandIndex, 0, 2);
            Rect panel = new Rect(28f, 140f, 430f, 230f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.62f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 14f, panel.y + 7f, 402f, 28f), "沙盘 · " + question[i] + "　(" + (i + 1) + "/3)", titleStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 38f, 402f, 24f), "Tab 切换全景 / 东墙 / 北墙机位", topStyle);
            string decision = sandIndex == 0 ? "wall" : sandIndex == 1 ? "tower" : "water";
            if (GUI.Button(new Rect(panel.x + 14f, panel.y + 72f, 402f, 34f), "甲　" + optionA[i])) ChooseSand(decision, 0);
            if (GUI.Button(new Rect(panel.x + 14f, panel.y + 112f, 402f, 34f), "乙　" + optionB[i])) ChooseSand(decision, 1);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 154f, 402f, 24f), "布局：靠山 B 案（西 -140 / 南 -185）", topStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 180f, 402f, 22f), "沙盘窗实时变化；不是 2D 城图。", topStyle);
        }

        private void DrawSalt()
        {
            string[] steps = { "火塘：走近按 E，看火色。", "卤缸：走近按 E，下卤水。", "盐盘：走近按 E，起盐。" };
            DrawChoicePanel("盐场煮盐 · " + (saltStep + 1) + "/3",
                steps[Mathf.Clamp(saltStep, 0, 2)],
                "火塘、卤缸、盐盘，走近操作。",
                "银 +150 / 盐 +2 / 粮 -1");
        }

        private void DrawDayAction()
        {
            Rect panel = new Rect(28f, Screen.height - 350f, 640f, 310f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.76f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 10f, 604f, 30f), "第" + dayActionIndex + "天 · 祠堂夜议", titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 42f, 604f, 24f), "只够做一件事，另一个方向就会缺人。", topStyle);
            string[] labels =
            {
                "1　巡工　石 +1 / 堡防 +1 / 工 -1",
                "2　记名　记 3 个名字，谱上多 3 行",
                "3　筹银　银 +150 / 盐 +2 / 粮 -1",
                "4　劝人　民心 +1 / 信任 +1 / 粮 -1"
            };
            for (int i = 0; i < 4; i++)
            {
                if (GUI.Button(new Rect(panel.x + 18f, panel.y + 82f + i * 44f, 604f, 36f), labels[i]))
                    ResolveDayAction(i);
            }
            GUI.Label(new Rect(panel.x + 18f, panel.y + 266f, 604f, 24f),
                "银 " + Act2State.silver + "　石 " + Act2State.stone + "　木 " + Act2State.wood
                + "　工 " + Act2State.labor + "　粮 " + Act2State.food, topStyle);
        }

        private void DrawPersuade()
        {
            Rect panel = new Rect(28f, Screen.height - 250f, 560f, 210f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.76f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 10f, 524f, 30f), "劝人 · 只能去一个地方", titleStyle);
            if (GUI.Button(new Rect(panel.x + 18f, panel.y + 56f, 524f, 36f), "1　劝王沛：听他讲北门看船")) ResolvePersuade(0);
            if (GUI.Button(new Rect(panel.x + 18f, panel.y + 100f, 524f, 36f), "2　劝王叔杲：听他算一笔账")) ResolvePersuade(1);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 150f, 524f, 24f), "民心 +1，粮 -1；对应信任 +1。", topStyle);
        }

        private void DrawRoster()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < RosterNames.Length; i++)
            {
                sb.Append(RosterNames[i].PadRight(4));
                if ((i + 1) % 3 == 0) sb.AppendLine();
                else sb.Append("　");
            }
            Rect panel = new Rect(24f, 10f, 780f, Mathf.Min(600f, Screen.height - 20f));
            float h = panel.height;
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.84f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 8f, 744f, 30f), "义师名录 · 三十个名字", titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 40f, 744f, h - 238f), sb.ToString(), bodyStyle);
            float btn = panel.y + h - 200f;
            if (GUI.Button(new Rect(panel.x + 18f, btn, 744f, 36f), "1　全记：三十个名字，谱 7 页，民心 +1")) RosterChoose(0);
            if (GUI.Button(new Rect(panel.x + 18f, btn + 44f, 744f, 36f), "2　只记死者：十二个名字，谱 3 页，堡防 +1")) RosterChoose(1);
            if (GUI.Button(new Rect(panel.x + 18f, btn + 88f, 744f, 36f), "3　收起名录去赶工：谱 1 页，银 +100，堡防 +1")) RosterChoose(2);
            GUI.Label(new Rect(panel.x + 18f, panel.y + h - 56f, 744f, 24f), "这一笔会写进 1941 的谱页。", topStyle);
        }

        private void DrawCourtyard()
        {
            Rect panel = new Rect(28f, Screen.height - 270f, 560f, 226f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.62f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 10f, 524f, 30f), "王叔杲宅 · 没有正确答案", titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 42f, 524f, 24f), "“墙是给族里砌的，不是给我砌的。”", topStyle);
            if (GUI.Button(new Rect(panel.x + 18f, panel.y + 76f, 524f, 30f), "田契 · 圈进墙内（银-300，堡防+1）")) Choose("courtyard_in", 0);
            if (GUI.Button(new Rect(panel.x + 18f, panel.y + 112f, 524f, 30f), "门洞 · 留在墙外（族望+1）")) Choose("courtyard_out", 0);
            GUI.enabled = Act2State.trustShugao >= 2;
            if (GUI.Button(new Rect(panel.x + 18f, panel.y + 148f, 524f, 30f), "梁木 · 让他自己拆梁修水门（信任≥2）")) Choose("courtyard_self", 0);
            GUI.enabled = true;
        }

        private void DrawCovenantLegend()
        {
            Rect panel = new Rect(24f, Screen.height - 306f, 430f, 282f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.78f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, 402f, 26f), "族约 · 六条里挑三条", titleStyle);
            for (int i = 0; i < CovenantNames.Length; i++)
            {
                bool selected = Act2State.covenantTerms.Contains(i);
                string text = (selected ? "✓ " : "　") + (i + 1) + "　" + CovenantNames[i];
                if (GUI.Button(new Rect(panel.x + 14f, panel.y + 38f + i * 29f, 402f, 26f), text))
                    Choose("term_" + i, 0);
            }
            GUI.Label(new Rect(panel.x + 14f, panel.y + 218f, 220f, 22f), "已选 " + Act2State.covenantTerms.Count + "/3", topStyle);
            GUI.enabled = Act2State.covenantTerms.Count == 3;
            if (GUI.Button(new Rect(panel.x + 250f, panel.y + 214f, 166f, 28f), "到碑前确认")) Choose("covenant_confirm", 0);
            GUI.enabled = true;
            GUI.Label(new Rect(panel.x + 14f, panel.y + 246f, 402f, 20f), "也可以走到木牌/碑前按 E", topStyle);
        }

        private void DrawCovenant()
        {
            Rect panel = new Rect(28f, Screen.height - 344f, 560f, 300f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.62f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 10f, 524f, 30f), "族约：六条里挑三条", titleStyle);
            for (int i = 0; i < CovenantNames.Length; i++)
            {
                bool selected = Act2State.covenantTerms.Contains(i);
                string text = (selected ? "✓ " : "　") + (i + 1) + "　" + CovenantNames[i];
                if (GUI.Button(new Rect(panel.x + 18f, panel.y + 46f + i * 31f, 524f, 28f), text))
                    Choose("term_" + i, 0);
            }
            if (Act2State.covenantTerms.Count >= 3)
            {
                if (GUI.Button(new Rect(panel.x + 18f, panel.y + 236f, 180f, 32f), "凿碑 · 确认三条")) Choose("covenant_confirm", 0);
            }
            GUI.Label(new Rect(panel.x + 208f, panel.y + 242f, 330f, 24f), "已选 " + Act2State.covenantTerms.Count + "/3", topStyle);
        }

        private void DrawMartyr()
        {
            DrawChoicePanel("北门殉难",
                "出城：跟王沛走\n工地：守最后一段墙\n祠堂：护民撤回去",
                "走近一个站位，按 E。", "");
        }

        private void DrawMartyrFight()
        {
            Rect panel = new Rect(24f, Screen.height - 110f, 520f, 70f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.78f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 8f, 484f, 28f), "北门外 · 左键出枪，空格闪避", titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 40f, 484f, 22f), "还剩 " + Mathf.Max(0, 3 - wokouKilled) + " 个。体力 " + Mathf.RoundToInt(martyrHealth) + "。", topStyle);
        }

        private void DrawChoicePanel(string title, string left, string right, string hint)
        {
            Rect panel = new Rect(24f, Screen.height - 296f, 560f, 260f);
            GUI.color = new Color(0.03f, 0.025f, 0.02f, 0.58f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, 524f, 30f), title, titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 50f, 524f, 100f), left, bodyStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 152f, 524f, 62f), right, bodyStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 224f, 524f, 24f), hint, topStyle);
        }

        private static string Arrow(float x, float y)
        {
            float angle = Mathf.Atan2(y - Screen.height * 0.5f, x - Screen.width * 0.5f) * Mathf.Rad2Deg;
            int idx = Mathf.RoundToInt(angle / 45f);
            if (idx < 0) idx += 8;
            idx %= 8;
            return new[] { "→", "↘", "↓", "↙", "←", "↖", "↑", "↗" }[idx];
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 20);
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.font = font;
            titleStyle.fontSize = 24;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(0.96f, 0.88f, 0.70f);
            bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.font = font;
            bodyStyle.fontSize = 19;
            bodyStyle.wordWrap = true;
            bodyStyle.normal.textColor = new Color(0.92f, 0.88f, 0.78f);
            topStyle = new GUIStyle(bodyStyle);
            topStyle.fontSize = 17;
            centerStyle = new GUIStyle(titleStyle);
            centerStyle.alignment = TextAnchor.MiddleCenter;
            centerStyle.fontSize = 34;
            choiceStyle = new GUIStyle(bodyStyle);
            choiceStyle.fontSize = 20;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
