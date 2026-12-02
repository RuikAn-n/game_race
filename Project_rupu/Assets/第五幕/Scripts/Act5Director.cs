using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Rupu.Act4;

namespace Rupu.Act5
{
    /// <summary>
    /// 第五幕 · 1945 修谱与巡游 导演（建模方案 §6.1）：
    ///   Intro → Shrine（A1—A12 修谱）→ Temple（B1—B7 路祭）→ Huanhai（C1—C5 旗阵）→ Street（D1—D5 龙灯）
    ///   → Procession（E1 起驾 → E2 随队 → E3 路祭复礼 → D6 收灯）→ Return（E4 收谱，F1 图鉴可选）→ F2 结局。
    ///   G1—G14 小人物互动全程可选，不锁主线，只影响巡游画面和结局「后来」。
    /// 一个场景只加载一次：祠堂 → 庙 → 环海楼 → 主街全部步行；只有「收谱回祠堂」用 1.2 s 黑场；结局不换场景（镜头拉远 + 结局页）。
    /// 每个互动点：王砚到站位 → 播动作 → 实物反馈（子物体移动 / 显隐 / 换贴图 + 特效 + 小人物演出）→ 记 flag → 一行文化说明。
    /// 没有战斗。UI 是 IMGUI 占位。
    /// </summary>
    public class Act5Director : MonoBehaviour
    {
        // ---- 由 Act5SceneBuilder 填
        public Act5Player player;
        public GameObject shrineRoot, templeRoot, streetRoot, huanhaiRoot;
        public Act5Crowd crowd;
        public Light sun;
        public Light[] nightLights;
        public GameObject[] vfxPrefabs;
        public Texture2D[] textures;
        public Material blankFace;
        public Transform playerStart, returnStart, endingCam;
        public float altarStop = 68f;

        public enum Proc { None, Choosing, Ready, Walking, AtAltar, Walking2, AtEnd, Done }

        public Act4Tween Tween { get; private set; } = new Act4Tween();
        public Act5Phase Phase => Act5State.phase;
        public Proc Stage => stage;
        public IList<Act5Interactable> Points => points;

        readonly List<Act5Interactable> points = new List<Act5Interactable>();
        readonly Dictionary<string, Act5Interactable> byId = new Dictionary<string, Act5Interactable>();
        readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>();
        readonly Dictionary<string, GameObject> cast = new Dictionary<string, GameObject>();
        readonly Dictionary<Renderer, Material> faceMats = new Dictionary<Renderer, Material>();
        Proc stage = Proc.None;
        bool bound;
        float busyUntil;
        Act5Interactable current, secondary, holdingIt;
        Transform carried;
        string timeOfDay = "";

        // UI
        bool dialogueActive;
        string speaker = "", line = "";
        Action afterLine;
        string subSpeaker = "", subText = "";
        float subUntil;
        string toast = "";
        float toastUntil;
        Texture2D pageShown;
        string pageCaption = "";
        float pageUntil;
        bool showCodex;
        Act5Endings.Ending ending;
        List<string> afterwards = new List<string>();
        float endingAt;
        GUIStyle titleStyle, bodyStyle, smallStyle, hintStyle, bigStyle;
        Font font;

        public bool BlocksMovement => dialogueActive || stage == Proc.Choosing || Act4Transition.Busy || Time.time < busyUntil
                                      || Phase == Act5Phase.Intro || Phase == Act5Phase.Ending || (player != null && player.Scripted);
        bool BlocksInteraction => dialogueActive || stage == Proc.Choosing || Act4Transition.Busy || Time.time < busyUntil
                                  || Phase == Act5Phase.Intro || Phase == Act5Phase.Ending || stage == Proc.Walking || stage == Proc.Walking2;

        // ============================================================ 启动
        private void Start()
        {
            Act5Handoff.FromAct4();
            Init();
            BeginAct();
            if (Act4Transition.Current == null) Act5Transition.FadeInFromBlack(0.8f);
        }

        /// <summary>按名字绑定场景物件（Play 与编辑器探针共用），并摆好开场状态。</summary>
        public void Init()
        {
            if (bound) return;
            bound = true;
            points.Clear(); byId.Clear(); named.Clear(); cast.Clear();
            foreach (var it in GetComponentsInChildren<Act5Interactable>(true).Concat(Roots().SelectMany(r => r.GetComponentsInChildren<Act5Interactable>(true))))
                if (!byId.ContainsKey(it.id)) { points.Add(it); byId[it.id] = it; }
            foreach (var a in FindObjectsOfType<Act1ClanActor>(true)) if (a.name.StartsWith("A5_")) cast[a.name] = a.gameObject;

            // 门：开场关着（A1 推门）
            DoorTo(0f, 0f, 0f);
            // 樟木匣里装着 1941 旧谱（一起搬）
            var chest = N("A5_OldChest"); var oldBook = N("A5_OldBook");
            if (chest != null && oldBook != null) oldBook.SetParent(chest, true);
            // 修好的谱：先藏起来（A7 换书衣后出现），三个名字页槽先是空格
            Show("A5_FinalBook", false);
            Show("A5_FinalBook/Book_Open", false);
            Show("A5_FinalBook/Ribbon", false);
            foreach (var n in new[] { "Slot_6", "Slot_7", "Slot_8" }) SetTex("A5_FinalBook/" + n, "T_A5_Slot_Blank_D");
            Show("A5_Seal/Stamp_Mark", false);
            // 庙：三牲、面桃、侧案空碗、焚纸灰先不显示；河灯收在岸上
            foreach (var n in new[] { "A5_Offering/Pig", "A5_Offering/Chicken", "A5_Offering/Fish", "A5_Offering/Peaches", "A5_PaperBurner/Ash",
                                      "A5_SideChair/Bowl_02", "A5_SideChair/Bowl_03", "A5_StreetChair/Bowl_01", "A5_StreetChair/Chopsticks",
                                      "A5_Eulogy/Scroll_Open", "A5_StreetEulogy/Scroll_Open" })
                Show(n, false);
            // 环海楼：残旗在木匣里，展开的旗面、补丁都还没有；旗阵 8 面旗先收着
            Show("A5_OldFlag/Cloth", false); Show("A5_OldFlag/Patch_Applied", false);
            for (int i = 1; i <= 8; i++) Show("A5_ArrayFlag_" + i.ToString("00"), false);
            // 主街：龙灯灯面空白（D3 拼字）、灯火未点；石灰没刷；红纸是歪的
            foreach (var r in Faces()) { if (!faceMats.ContainsKey(r)) faceMats[r] = r.sharedMaterial; if (blankFace != null) r.sharedMaterial = blankFace; }
            foreach (var n in new[] { "A5_OldSlogan/Lime_Cover_01", "A5_OldSlogan/Lime_Cover_02", "A5_OldSlogan/Lime_Cover_03" }) Show(n, false);
            foreach (var f in FindObjectsOfType<Transform>(true).Where(t => t.name.StartsWith("A5_DragonFx_"))) f.gameObject.SetActive(false);
            foreach (var f in FindObjectsOfType<Transform>(true).Where(t => t.name.StartsWith("A5_LanternFx_"))) f.gameObject.SetActive(false);
            Show("A5_Procession", false);
            if (crowd != null) crowd.members.Clear();
        }

        IEnumerable<GameObject> Roots() => new[] { shrineRoot, templeRoot, streetRoot, huanhaiRoot }.Where(r => r != null);

        public void BeginAct()
        {
            Act5State.Reset();
            stage = Proc.None;
            SetTime("morning", 0f);
            if (player != null && playerStart != null) { player.Teleport(playerStart.position, playerStart.eulerAngles.y); player.Hold("WatchLoop"); }
            Actor("A5_LinApo", "A5_SewFlag");
            Actor("A5_ChenShifu", "A5_SawWood");
            Actor("A5_Xianghuo", "A5E_WatchLoop");
            Actor("A5_Bingzhi", "A5E_WatchLoop");
            Actor("A5_Aliang", "A5_QueueWater");
            Actor("A5_Axiu", "A5_WeighSalt");
            Actor("A5_ZhouShui", "A5_RowBoat");
            Actor("A5_Akun", "A5E_WatchLoop");
            string from = Act5Handoff.fromAct4 ? "民国三十年四月，谱从" + HideName(Act5Handoff.hidingPlace) + "里取出来，少了 " + Act5Handoff.pagesLost + " 叶。"
                                              : "民国三十年四月藏起来的谱，少了几叶。";
            Line("旁白", "民国三十四年八月，中元。收音机里断断续续：日本投降了。", () =>
            Line("旁白", from, () =>
            Line("王秉之", "砚儿，谱是给后人看的，不是给活人争的。先净手，再开匣。", () =>
            {
                if (player != null) player.Release();
                Act5State.phase = Act5Phase.Shrine;
                Subtitle("提示", "WASD 走动 · E 互动 · 按住 E 做长动作 · F 可选（小人物）· Tab 图鉴 · V 俯视", 6f);
            })));
        }

        static string HideName(string h) => h == "well" ? "井" : h == "plaque" ? "匾后" : "夹墙";

        // ============================================================ 每帧
        private void Update()
        {
            Tween.Tick(Time.deltaTime);
            if (crowd != null && (stage == Proc.Walking || stage == Proc.Walking2)) { crowd.Tick(Time.deltaTime); FollowCrowd(); }
            else if (crowd != null && crowd.members.Count > 0) crowd.Place(Time.time);
            if (Input.GetKeyDown(KeyCode.Tab)) showCodex = !showCodex;
            if (Input.GetKeyDown(KeyCode.V) && player != null) SetTopDown(!player.topDown);
            if (Act4Transition.Busy) return;
            if (dialogueActive)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) Advance();
                return;
            }
            if (stage == Proc.Choosing)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ChooseRole("follow");
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ChooseRole("lead");
                return;
            }
            if (Phase == Act5Phase.Ending || Phase == Act5Phase.Codex)
            {
                if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                if (Input.GetKeyDown(KeyCode.C)) Act5State.phase = Phase == Act5Phase.Codex ? Act5Phase.Ending : Act5Phase.Codex;
                return;
            }
            UpdateInteraction();
        }

        void UpdateInteraction()
        {
            current = null; secondary = null;
            if (player == null || BlocksInteraction) { CancelHold(); return; }
            float best = float.MaxValue, best2 = float.MaxValue;
            Vector3 p = player.transform.position;
            foreach (var it in points)
            {
                if (it == null || !it.isActiveAndEnabled || it.completed || !CanInteract(it)) continue;
                Vector3 d = it.transform.position - p;
                float v = Mathf.Abs(d.y); d.y = 0f;
                float h = d.magnitude;
                if (h > it.radius || v > it.verticalReach) continue;
                if (it.optional) { if (h < best2) { best2 = h; secondary = it; } }
                else if (h < best) { best = h; current = it; }
            }
            if (current == null && secondary != null && holdingIt == null) { current = secondary; secondary = null; }
            if (secondary != null && Input.GetKeyDown(KeyCode.F)) { Run(secondary, true); return; }
            var c = holdingIt != null ? holdingIt : current;
            if (c == null) { CancelHold(); return; }
            switch (c.mode)
            {
                case Act4InputMode.Press:
                    if (Input.GetKeyDown(KeyCode.E)) Press(c, true);
                    break;
                case Act4InputMode.Sequence:
                    if (Input.GetKeyDown(KeyCode.E)) Step(c, true);
                    break;
                case Act4InputMode.Hold:
                    if (Input.GetKey(KeyCode.E))
                    {
                        if (holdingIt == null) { holdingIt = c; Approach(c); player.Hold(c.clip); OnHoldBegin(c); }
                        c.hold += Time.deltaTime;
                        float t = Mathf.Clamp01(c.hold / Mathf.Max(0.05f, c.holdSeconds));
                        HoldProgress(c, t);
                        if (t >= 1f) { holdingIt = null; player.Release(); Complete(c, true); }
                    }
                    else CancelHold();
                    break;
            }
        }

        /// <summary>F 键：可选互动按它自己的输入方式走（连按的每按一次 F 一步；按住的直接完成——F 是「细看」，不考验手速）。</summary>
        void Run(Act5Interactable it, bool live)
        {
            if (it.mode == Act4InputMode.Sequence) Step(it, live);
            else if (it.mode == Act4InputMode.Hold) { Approach(it); OnHoldBegin(it); HoldProgress(it, 1f); player.Gesture(it.clip, it.clipSeconds); Complete(it, live); }
            else Press(it, live);
        }

        void CancelHold()
        {
            if (holdingIt == null) return;
            holdingIt.hold = 0f;
            holdingIt = null;
            if (player != null) player.Release();
        }

        // ============================================================ 规则
        public bool CanInteract(Act5Interactable it)
        {
            if (it == null || it.completed) return false;
            var def = Act5Content.Get(it.id);
            if (def == null || def.phases == null || !def.phases.Contains(Phase)) return false;
            if (it.id.StartsWith("G"))
            {
                switch (it.id)
                {
                    case "G14": return Phase != Act5Phase.Procession || stage == Proc.AtAltar;
                    case "G12":
                    case "G13": return stage != Proc.Walking && stage != Proc.Walking2;
                }
                return true;
            }
            if (it.id == "F1") return Act5State.Done("E4");
            if (!Act5Content.Core.TryGetValue(Phase, out var list)) return false;
            if (NextInList(list) != it.id) return false;
            switch (it.id)
            {
                case "E2": return stage == Proc.Ready;
                case "E3": return stage == Proc.AtAltar;
                case "D6": return stage == Proc.AtEnd;
            }
            return true;
        }

        static string NextInList(string[] list)
        {
            foreach (var id in list) if (!Act5State.Done(id)) return id;
            return "";
        }

        public string NextCore() => Act5Content.Core.TryGetValue(Phase, out var l) ? NextInList(l) : "";

        // ============================================================ 执行
        /// <summary>编辑器探针 / 调试：立刻完成某个互动（连按的全部步骤；按住的直接满进度）。</summary>
        public bool Interact(string id)
        {
            if (!byId.TryGetValue(id, out var p)) { Debug.LogWarning("[Act5] 没有互动点 " + id); return false; }
            if (!CanInteract(p)) { Debug.LogWarning("[Act5] 现在不能做 " + id + "（阶段 " + Phase + " / 巡游 " + stage + " / 下一个 " + NextCore() + "）"); return false; }
            busyUntil = 0f;
            switch (p.mode)
            {
                case Act4InputMode.Sequence: while (!p.completed) Step(p, false); break;
                case Act4InputMode.Hold: Approach(p); OnHoldBegin(p); p.hold = p.holdSeconds; HoldProgress(p, 1f); Complete(p, false); break;
                default: Press(p, false); break;
            }
            busyUntil = 0f;
            return p.completed;
        }

        void Press(Act5Interactable it, bool live)
        {
            Approach(it);
            if (player != null && !string.IsNullOrEmpty(it.clip) && !player.Scripted) player.Gesture(it.clip, it.clipSeconds);
            Complete(it, live);
        }

        void Step(Act5Interactable it, bool live)
        {
            Approach(it);
            it.step++;
            string clip = StepClip(it, it.step);
            if (player != null && !string.IsNullOrEmpty(clip)) player.Gesture(clip, it.clipSeconds);
            if (live) busyUntil = Time.time + Mathf.Min(it.clipSeconds, 1.2f);
            OnStep(it, it.step);
            if (it.step >= it.steps) Complete(it, live);
        }

        /// <summary>连按互动里，个别步骤换动作（A1 第 1 步推门、A5 第 2 步压平、B6 第 1 步焚纸、B7 后三下击鼓……）。</summary>
        string StepClip(Act5Interactable it, int k)
        {
            switch (it.id)
            {
                case "A1": return k == 1 ? "A2_PushLoop" : "A4_WashHands";
                case "A5": return k == 1 ? "A5_PatchPage" : "A5_PressPage";
                case "A11": return k == 1 ? "A45_Stamp" : "A5_WriteColophon";
                case "B6": return k == 1 ? "IncenseBow" : "A5_LightRiverLantern";
                case "B7": return k <= 3 ? "A45_GongLoop" : "A5C_DrumBeatLoop";
                case "C3": return k == 1 ? "A5_CarryBeam" : k == 2 ? "A2_PushLoop" : "A3_PlantFlag";
                case "C5": return k == 1 ? "A3_RaiseFlag" : "A5E_RaiseHand";
                case "G8": return "A5_PastePoster";
                case "G11": return k == 1 ? "A4_PickPage" : "A5_MendFlag";
                default: return it.clip;
            }
        }

        void Approach(Act5Interactable it)
        {
            if (player == null || player.Scripted) return;
            if (it.stand != null)
            {
                Vector3 d = it.LookPoint - it.stand.position; d.y = 0f;
                float yaw = d.sqrMagnitude > 0.0004f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : player.Yaw;
                if (Vector3.Distance(player.transform.position, it.stand.position) > 0.05f) player.Teleport(it.stand.position, yaw);
                else player.Face(it.LookPoint);
            }
            else player.Face(it.LookPoint);
        }

        void Complete(Act5Interactable it, bool live)
        {
            if (it.completed) return;
            it.completed = true;
            if (it.ring != null) it.ring.SetActive(false);
            if (live) busyUntil = Time.time + Mathf.Min(it.clipSeconds, 1.6f);
            Act5State.MarkDone(it.id);
            Act5State.Set(it.flag);
            Act5State.Codex(it.id + " " + it.label + "：" + it.hint);
            if (!string.IsNullOrEmpty(it.hint)) Toast(it.hint);
            Act5State.Log(it.id);
            OnComplete(it);
            AdvancePhase();
        }

        // ============================================================ 按住开始 / 进度
        void OnHoldBegin(Act5Interactable it)
        {
            switch (it.id)
            {
                case "A7": case "A8": case "A9": case "A10": ToHand(N("A5_BrushInk/Brush"), 2.8f); break;
                case "A12": case "E4": PutCarried(N("A5_AltarSpot"), 0.6f); break;
                case "B4": Show("A5_Eulogy/Scroll_Rolled", false); Show("A5_Eulogy/Scroll_Open", true); Carry(N("A5_Eulogy/Scroll_Open"), 0.4f); break;
                case "G3": Actor("A5_ChenShifu", "A5_CarryBeam"); break;
                case "G5": Actor("A5_Axiu", "A5_WeighSalt"); break;
                case "G9": ToHand(N("A5_NamelessTablet/Cloth"), 2.6f); Actor("A5_Xianghuo", "IncenseBow"); break;
                case "G10":
                    {
                        var w = Cast("A5_OldWoman");
                        if (w != null && player != null)
                            Walk(w, new[] { w.transform.position + new Vector3(-1.6f, 0f, 0f) }, 0.6f, () => Actor("A5_OldWoman", "A5C_WatchLoop"));
                        break;
                    }
                case "E3": Actor("A5_Bingzhi", "A5E_TellAncestors"); break;
            }
        }

        void HoldProgress(Act5Interactable it, float t)
        {
            switch (it.id)
            {
                case "D2":
                    {
                        int n = Mathf.Clamp(Mathf.FloorToInt(t * 8.999f), 0, 8);
                        for (int i = 1; i <= 8; i++) Show("A5_DragonFx_Seg_" + i.ToString("00"), i <= n);
                        break;
                    }
                case "C4":
                    {
                        var cloth = N("A5_OldFlag/Cloth"); var top = N("A5_FlagPole/ANCHOR_Flag");
                        if (cloth != null && top != null && Application.isPlaying)
                            cloth.position = Vector3.Lerp(top.position - Vector3.up * 4.2f, top.position, t);
                        break;
                    }
                case "G9":
                    {
                        var dust = N("A5_NamelessTablet/NOCOL_Dust");
                        if (dust != null) dust.localScale = new Vector3(1f, 1f - t * 0.98f, 1f);
                        break;
                    }
            }
        }

        // ============================================================ 实物反馈：连按的每一步
        void OnStep(Act5Interactable it, int k)
        {
            switch (it.id)
            {
                case "A1":
                    if (k == 1) { DoorTo(90f, -90f, 1.0f); Line("王秉之", "门轴锈了。推慢点，祠堂里的东西都还怕响。", null); }
                    else
                    {
                        var use = N("A5_WashBasin/ANCHOR_Use");
                        if (use != null && player != null) player.Teleport(use.position, Yaw(use.position, N("A5_WashBasin").position));
                        Fx("PF_VFX_WaterSplash", W("A5_WashBasin/Basin") + Vector3.up * 0.15f);
                    }
                    break;
                case "A4":
                    {
                        var pg = N("A5_OldBook/Page_Loose_0" + Mathf.Clamp(k, 1, 3));
                        if (pg != null) Tween.Move(pg, pg.position + Vector3.up * 0.08f + Vector3.forward * 0.05f, 0.4f, 0.2f);
                        if (k == 3) ShowPage("T_A4_BanXin_D", "版心叶码对齐；缺 " + Act5State.pagesLost + " 叶，配同帘纹的新纸。", 3.5f);
                        break;
                    }
                case "A5":
                    if (k == 1)
                    {
                        int i = 0;
                        foreach (var n in new[] { "Patch_01", "Patch_02", "Patch_03", "Patch_04" })
                        {
                            var p = N("A5_PaperPatch/" + n);
                            if (p == null || i >= Act5State.patchesNeeded) { i++; continue; }
                            Tween.Move(p, W("A5_DeskBook") + new Vector3(-0.06f + 0.04f * i, 0.05f + 0.002f * i, 0.02f * (i % 2)), 0.5f, 0.3f + 0.15f * i);
                            i++;
                        }
                    }
                    else
                    {
                        var b = N("A5_PressBoard/Board");
                        if (b != null) Tween.Move(b, W("A5_DeskBook") + Vector3.up * 0.06f, 0.6f, 0.4f);
                        foreach (var n in new[] { "Weight_L", "Weight_R" }) { var w = N("A5_PressBoard/" + n); if (w != null) Tween.Move(w, W("A5_DeskBook") + new Vector3(n.EndsWith("L") ? 0.08f : -0.08f, 0.09f, 0f), 0.6f, 0.8f); }
                    }
                    break;
                case "A6":
                    {
                        if (k == 1)
                        {
                            var b = N("A5_PressBoard/Board"); var home = N("A5_PressHome");
                            if (b != null && home != null) Tween.Move(b, home.position, 0.5f);
                            Show("A5_OldBook/Thread", false);
                        }
                        var ndl = N("A5_ThreadNeedle/Needle");
                        if (ndl != null) Tween.Move(ndl, W("A5_DeskBook") + new Vector3(-0.11f, 0.06f, -0.07f + 0.045f * k), 0.3f);
                        if (k == 4) Show("A5_OldBook/Thread", true);
                        break;
                    }
                case "A11":
                    if (k == 1)
                    {
                        var seal = N("A5_Seal/Seal");
                        if (seal != null)
                        {
                            Vector3 home = seal.position;
                            Tween.Move(seal, W("A5_DeskBook") + new Vector3(0.1f, 0.12f, 0f), 0.4f, 0.2f);
                            Tween.Move(seal, W("A5_DeskBook") + new Vector3(0.1f, 0.035f, 0f), 0.2f, 0.7f, () =>
                            {
                                var mark = N("A5_Seal/Stamp_Mark");
                                if (mark != null) { mark.gameObject.SetActive(true); mark.position = W("A5_DeskBook") + new Vector3(0.1f, 0.022f, 0f); }
                                Fx("PF_VFX_StampPuff", W("A5_DeskBook") + Vector3.up * 0.04f);
                            });
                            Tween.Move(seal, home, 0.4f, 1.2f);
                        }
                    }
                    else
                    {
                        ToHand(N("A5_BrushInk/Brush"), 2.4f);
                        ShowPage("T_A5_Colophon_D", "谱跋：民国三十四年岁次乙酉中元，裔孙砚谨跋。", 4.5f);
                        Fx("PF_VFX_A5_InkDry", W("A5_DeskBook") + Vector3.up * 0.03f);
                    }
                    break;
                case "B1":
                    if (k == 2) Fx("PF_VFX_WaterSplash", W("A5_TempleBasin/Basin") + Vector3.up * 0.15f);
                    else Line("香火伯", "门槛是庙的肩膀，跨过去，别踩。", null);
                    break;
                case "B2":
                    {
                        var stick = N("A5_IncenseTray_Temple/Incense_0" + (k == 1 ? 2 : k == 2 ? 1 : 3));
                        var ins = N("A5_IncenseBurner/ANCHOR_Insert");
                        if (stick != null && ins != null) Tween.Move(stick, ins.position + new Vector3((k - 2) * 0.06f, 0f, 0f), 0.6f, 0.4f);
                        if (k == 1) Fx("PF_VFX_A5_IncenseSmoke", W("A5_IncenseBurner/FX_Smoke"), false);
                        break;
                    }
                case "B3":
                    {
                        string n = k == 1 ? "Pig" : k == 2 ? "Chicken" : "Fish";
                        Grow(N("A5_Offering/" + n));
                        if (k == 3) { Grow(N("A5_Offering/Peaches")); Line("王秉之", "猪头小了点。这几年，能摆出三牲就是好年。", null); }
                        break;
                    }
                case "B5":
                    if (k == 1) { Grow(N("A5_SideChair/Bowl_02")); Grow(N("A5_SideChair/Bowl_03")); }
                    else { Fx("PF_VFX_A4_IncenseSmoke", W("A5_SideAltar/FX_Incense"), false); Fx("PF_VFX_A5_Candle", W("A5_SideAltar/FX_Candle_L"), false); Fx("PF_VFX_A5_Candle", W("A5_SideAltar/FX_Candle_R"), false); }
                    break;
                case "B6":
                    if (k == 1)
                    {
                        Show("A5_PaperBurner/Paper", false); Show("A5_PaperBurner/Ash", true);
                        Fx("PF_VFX_A4_Ash", W("A5_PaperBurner/FX_Fire"));
                        Fx("PF_VFX_A5_Candle", W("A5_PaperBurner/FX_Fire"));
                    }
                    else FloatLanterns(1, 6);
                    break;
                case "B7":
                    if (k == 3) Actor("A5_Akun", "A5C_DrumBeatLoop");
                    break;
                case "C2":
                    if (k == 1) { var p = N("A5_FlagMendKit/Patch"); if (p != null) Tween.Move(p, W("A5_FlagOnTable") + Vector3.up * 0.07f, 0.5f, 0.3f); }
                    else if (k == 2) { var nd = N("A5_FlagMendKit/Needle"); if (nd != null) Tween.Move(nd, W("A5_FlagOnTable") + new Vector3(0f, 0.09f, 0.05f), 0.4f); }
                    else { var pn = N("A5_FlagPatch/Patch_Name"); if (pn != null) Tween.Move(pn, W("A5_FlagOnTable") + new Vector3(0.05f, 0.075f, -0.04f), 0.5f); }
                    break;
                case "C3":
                    {
                        var pole = N("A5_FlagPole/Pole"); var sock = N("A5_FlagPole/ANCHOR_Socket");
                        if (pole == null || sock == null) break;
                        Quaternion up = Quaternion.Euler(0f, N("A5_FlagPole").eulerAngles.y, 0f);
                        if (k == 1) Tween.MoveRotate(pole, sock.position + Vector3.up * 0.9f, Quaternion.Slerp(pole.rotation, up, 0.75f), 1.0f, 0.2f);
                        else if (k == 2) { Tween.MoveRotate(pole, sock.position, up, 0.6f, 1.25f); Tween.After(1.85f, () => Fx("PF_VFX_A4_PaperDust", sock.position)); }   // 等第 1 步抬杆补间走完
                        else
                        {
                            for (int i = 1; i <= 2; i++) { var w = N("A5_FlagPole/Wedge_0" + i); if (w != null) Tween.MoveRotate(w, sock.position + new Vector3(i == 1 ? 0.12f : -0.12f, 0.6f, 0f), up, 0.4f, 1.9f + 0.15f * i); }
                            Line("老兵", "正了。", null);
                        }
                        break;
                    }
                case "C5":
                    if (k == 1) ToHand(N("A5_SignalSet/Flag_Red"), 1.6f);
                    else { ToHand(N("A5_SignalSet/Horn"), 1.6f); Subtitle("号", "呜——", 2f); }
                    break;
                case "D1":
                    if (k == 1) { Show("A5_DragonFx_Pearl", true); if (Act5State.Done("G2")) Line("小满", "这个灯，我能点吗？……亮了！", null); }
                    else Show("A5_DragonFx_Head", true);
                    break;
                case "D3":
                    {
                        int a = (k - 1) * 2 + 1;
                        for (int i = a; i <= a + 1; i++)
                            foreach (var r in Faces().Where(r => r.name == "Seg_" + i.ToString("00") + "_Face"))
                                if (faceMats.TryGetValue(r, out var m)) r.sharedMaterial = m;
                        if (k == 4) ShowPage("T_A5_DragonFace_01_D", "国泰民安　风调雨顺", 2.5f);
                        break;
                    }
                case "D5":
                    {
                        float x = 40f - 2.0f * k;
                        foreach (var t in DragonParts())
                        {
                            var tt = t;
                            Tween.Move(tt, new Vector3(tt.position.x - 2.0f, tt.position.y, 31.6f + Mathf.Sin(k * 1.3f + tt.position.x) * 0.8f), 0.8f);
                        }
                        foreach (var c in Carriers()) { var cc = c; Tween.Move(cc.transform, cc.transform.position + Vector3.left * 2.0f, 0.8f); }
                        if (player != null && !player.Scripted) player.Teleport(new Vector3(x - 3f, 0f, 29.4f), 0f);
                        break;
                    }
                case "D6":
                    {
                        int from = (k - 1) * 3 + 1;
                        for (int i = from; i < from + 3 && i <= 8; i++) Show("A5_DragonFx_Seg_" + i.ToString("00"), false);
                        if (k == 3) { Show("A5_DragonFx_Head", false); Show("A5_DragonFx_Pearl", false); }
                        foreach (var t in DragonParts()) { var tt = t; Tween.Move(tt, new Vector3(tt.position.x, 0f, tt.position.z), 0.6f); }
                        break;
                    }
                case "G1":
                    if (k == 1) Line("林阿婆", "针眼小，我眼花了。你帮我穿上。", null);
                    else { ShowPage("T_A5_NameSlip_D", "「我不识谱，我只认得我儿的名字。」——林阿生", 3.5f); Actor("A5_LinApo", "A5_SewFlag"); }
                    break;
                case "G4":
                    if (k == 1) { var boat = N("A5_RiverBank/Boat"); var moor = N("A5_RiverBank/ANCHOR_Boat_Moored"); if (boat != null && moor != null) Tween.Move(boat, moor.position, 1.2f); }
                    else { FloatLanterns(7, 7); Line("周水", "水里的事，问水。灯放到河心，他就看得见。", null); }
                    break;
                case "G6":
                    if (k == 3) { Actor("A5_Akun", "A5C_DrumBeatLoop"); Line("阿坤", "鼓一响，人就齐了。小满，你也来一下。", null); }
                    break;
                case "G8":
                    if (k <= 3) Show("A5_OldSlogan/Lime_Cover_0" + k, true);
                    else { var red = N("A5_OldSlogan/Notice_Red"); if (red != null) Tween.Rotate(red, Quaternion.Euler(0f, N("A5_OldSlogan").eulerAngles.y, 0f), 0.5f); }
                    break;
                case "G11":
                    {
                        var f = N("A5_TrampledFlag");
                        if (f != null && k == 1) Tween.Rotate(f, Quaternion.Euler(0f, f.eulerAngles.y, 0f), 0.8f);
                        if (k == 2) Line("孩子", "旗角破了……你会补吗？", null);
                        break;
                    }
                case "G12":
                    if (k == 1) { Carry(N("A5_ChildLantern/Pole_01"), 0.4f); }
                    else
                    {
                        var kid = Cast("A5_Shitou"); var pole = N("A5_ChildLantern/Pole_01"); var lan = N("A5_ChildLantern/Lantern_01");
                        if (kid != null) { ToSocket(pole, kid, "SOCKET_Hand_R"); ToSocket(lan, kid, "SOCKET_Hand_R", new Vector3(0f, 0f, 0.8f)); Actor("A5_Shitou", "A5C_ReceiveLantern"); }
                        var girl = Cast("A5_Girl");
                        if (girl != null) { ToSocket(N("A5_ChildLantern/Pole_02"), girl, "SOCKET_Hand_R"); ToSocket(N("A5_ChildLantern/Lantern_02"), girl, "SOCKET_Hand_R", new Vector3(0f, 0f, 0.8f)); Actor("A5_Girl", "A5C_ReceiveLantern"); }
                        Line("小石头", "今晚有灯！", null);
                    }
                    break;
            }
        }

        // ============================================================ 实物反馈：完成
        void OnComplete(Act5Interactable it)
        {
            switch (it.id)
            {
                // ---------------- A 修谱
                case "A1":
                    Line("王砚", "（门厅里有人在扫地。正厅的梁还是黑的，新瓦和旧瓦颜色不一样。）", null);
                    break;
                case "A2":
                    Carry(N("A5_OldChest"), 0.5f);
                    if (Act5State.hidingPlace == "well") Line("王秉之", "井里泡过，匣子还潮。慢点开。", null);
                    break;
                case "A3":
                    {
                        var chest = N("A5_OldChest");
                        PutCarried(N("A5_DeskCase"), 0.6f);
                        var lid = N("A5_OldChest/Lid");
                        if (lid != null) Tween.After(0.9f, () => OpenLid(lid, 105f, player != null ? player.transform.position : Vector3.zero));
                        var book = N("A5_OldBook");
                        if (book != null) Tween.After(1.3f, () => { book.SetParent(shrineRoot.transform, true); Tween.MoveRotate(book, W("A5_DeskBook"), Quaternion.Euler(0f, 0f, 0f), 0.6f); });
                        break;
                    }
                case "A4":
                    Line("王秉之", Act5State.pagesLost >= 4 ? "缺得多了。补不回的，就空着，别拿新纸冒充旧字。" : "缺的不多。版心对得上，就补得上。", null);
                    break;
                case "A5":
                    Fx("PF_VFX_A4_PaperDust", W("A5_DeskBook"));
                    break;
                case "A6":
                    foreach (var n in new[] { "Needle" }) { var nd = N("A5_ThreadNeedle/" + n); var h = N("A5_NeedleHome"); if (nd != null && h != null) Tween.Move(nd, h.position, 0.4f); }
                    break;
                case "A7":
                    {
                        Show("A5_OldBook", false);
                        Show("A5_FinalBook", true);
                        Show("A5_FinalBook/Case", false); Show("A5_FinalBook/Case_Lid", false);
                        foreach (var n in new[] { "Patch_01", "Patch_02", "Patch_03", "Patch_04" }) Show("A5_PaperPatch/" + n, false);
                        Fx("PF_VFX_A5_InkDry", W("A5_DeskBook") + Vector3.up * 0.04f);
                        ShowPage("T_A5_TitleSlip_D", "英橋王氏族譜　民國乙酉重修", 3f);
                        break;
                    }
                case "A8":
                    OpenFinal();
                    SetTex("A5_FinalBook/Slot_6", "T_A5_Name_Father_" + Act5State.fatherVariant + "_D");
                    Act5State.namesWritten++;
                    Fx("PF_VFX_A5_InkDry", W("A5_FinalBook/Slot_6"));
                    ShowPage("T_A5_Name_Father_" + Act5State.fatherVariant + "_D", Act5State.FatherLine(), 3.5f);
                    if (Act5State.fatherVariant != "A") Line("王砚", Act5State.fatherVariant == "B" ? "照片上是他。可他去了哪里，我还说不清——写「待考」。" : "我只记得他的名字。下面空一行，不编。", null);
                    else Line("王砚", "民国三十年，上海运输线。他不是逃兵。", null);
                    break;
                case "A9":
                    OpenFinal();
                    SetTex("A5_FinalBook/Slot_7", "T_A5_Name_Nameless_" + Act5State.namelessVariant + "_D");
                    Act5State.namesWritten++;
                    Fx("PF_VFX_A5_InkDry", W("A5_FinalBook/Slot_7"));
                    ShowPage("T_A5_Name_Nameless_" + Act5State.namelessVariant + "_D", Act5State.NamelessLine(), 3.5f);
                    break;
                case "A10":
                    OpenFinal();
                    SetTex("A5_FinalBook/Slot_8", "T_A5_Name_WangYan_D");
                    Act5State.namesWritten++;
                    Fx("PF_VFX_A5_InkDry", W("A5_FinalBook/Slot_8"));
                    ShowPage("T_A5_Name_WangYan_D", "王硯　注：民國三十四年修譜", 3f);
                    Subtitle("旁白", "1560、1941、1945，三条线合到同一页上。", 4f);
                    break;
                case "A11":
                    {
                        // 收谱入匣：合上、绸带、谱匣出现在案上，王砚捧起
                        Show("A5_FinalBook/Book_Open", false); Show("A5_FinalBook/Book_Closed", true); Show("A5_FinalBook/Ribbon", true);
                        Show("A5_FinalBook/Case", true); Show("A5_FinalBook/Case_Lid", true);
                        var cs = MakeCaseGroup();
                        if (cs != null) Carry(cs, 0.6f);
                        Line("王秉之", "印盖在书衣和骑缝上。名字，不盖。", null);
                        break;
                    }
                case "A12":
                    Actor("A5_Bingzhi", "A5E_TellAncestors");
                    Line("王秉之", "列祖列宗在上：谱修好了。没回来的，也写上了。", () =>
                    {
                        Act5State.phase = Act5Phase.Temple;
                        SetTime("afternoon", 3f);
                        StageTemple();
                        Subtitle("目标", Act5Content.Objective(Act5Phase.Temple), 5f);
                    });
                    break;
                // ---------------- B 路祭
                case "B4":
                    ShowPage("T_A5_Eulogy_D", "……名在譜者，名不在譜者，同此一盞。尚饗。", 5f);
                    {
                        var sc = N("A5_Eulogy/Scroll_Open"); var home = N("A5_EulogyHome");
                        if (sc != null && home != null) { sc.SetParent(templeRoot.transform, true); Tween.MoveRotate(sc, home.position, home.rotation, 0.5f, 0.6f); }
                    }
                    break;
                case "B5":
                    Line("香火伯", "这一桌，是给没有名字的人摆的。", null);
                    break;
                case "B6":
                    Act5State.roadSacrifice = true;
                    break;
                case "B7":
                    Line("阿坤", "锣鼓都响过了。黄昏，去环海楼，把旗找出来。", () =>
                    {
                        Act5State.phase = Act5Phase.Huanhai;
                        SetTime("dusk", 3f);
                        Subtitle("目标", Act5Content.Objective(Act5Phase.Huanhai), 5f);
                    });
                    break;
                // ---------------- C 旗阵
                case "C1":
                    {
                        var lid = N("A5_OldFlag/Box_Lid");
                        if (lid != null) OpenLid(lid, 100f, player != null ? player.transform.position : Vector3.zero);
                        Carry(N("A5_OldFlag/Cloth_Folded"), 0.5f);
                        ShowPage("T_A5_OldFlag_D", "1941 年的旗：旧血、两个弹孔，下角磨烂了。", 3.5f);
                        break;
                    }
                case "C2":
                    PutCarried(N("A5_FlagOnTable"), 0.5f);
                    Show("A5_OldFlag/Patch_Applied", true);
                    break;
                case "C3":
                    Fx("PF_VFX_A4_PaperDust", W("A5_FlagPole/ANCHOR_Socket"));
                    break;
                case "C4":
                    {
                        var cloth = N("A5_OldFlag/Cloth"); var top = N("A5_FlagPole/ANCHOR_Flag"); var patch = N("A5_OldFlag/Patch_Applied");
                        var folded = N("A5_OldFlag/Cloth_Folded");
                        if (folded != null) folded.gameObject.SetActive(false);
                        if (cloth != null && top != null)
                        {
                            cloth.gameObject.SetActive(true);
                            cloth.SetParent(huanhaiRoot.transform, true);
                            cloth.SetPositionAndRotation(top.position, Quaternion.Euler(0f, N("A5_FlagPole").eulerAngles.y + 180f, 0f));
                            if (patch != null) { patch.gameObject.SetActive(true); patch.SetParent(cloth, true); patch.SetPositionAndRotation(cloth.position, cloth.rotation); }
                            Fx("PF_VFX_A5_FlagWave", top.position + Vector3.down * 0.7f, false);
                        }
                        for (int i = 1; i <= 8; i++) Grow(N("A5_ArrayFlag_" + i.ToString("00")));
                        Act5State.flagFormation = true;
                        Line("老兵", "（站在墙下，没有上去。孩子仰着头看旗。）", null);
                        break;
                    }
                case "C5":
                    Line("王秉之", "天黑了。去主街东口，把龙灯点起来。", () =>
                    {
                        Act5State.phase = Act5Phase.Street;
                        SetTime("night", 3f);
                        Subtitle("目标", Act5Content.Objective(Act5Phase.Street), 5f);
                    });
                    break;
                // ---------------- D 龙灯
                case "D4":
                    foreach (var t in DragonParts()) { var tt = t; Tween.Move(tt, tt.position + Vector3.up * 0.9f, 0.6f); }
                    foreach (var c in Carriers()) Actor(c.name, "A5C_DragonDanceLoop");
                    Actor("A5_Akun", "A5C_DrumBeatLoop");
                    break;
                case "D5":
                    Act5State.dragonLantern = true;
                    Fx("PF_VFX_A5_Confetti", new Vector3(30f, 4f, 31f));
                    Line("王秉之", "去环海楼前。起驾。", () => { Act5State.phase = Act5Phase.Procession; Subtitle("目标", Act5Content.Objective(Act5Phase.Procession), 5f); });
                    break;
                case "D6":
                    stage = Proc.Done;
                    foreach (var c in Carriers()) Actor(c.name, "A5C_WatchLoop");
                    Line("旁白", "龙头最后灭。街上的人没有散，有人笑，有人抹眼泪。", () =>
                        Act5Transition.Short("收谱 · 回祠堂", () =>
                        {
                            Act5State.phase = Act5Phase.Return;
                            SetTime("night_hall", 0f);
                            if (player != null && returnStart != null) { player.SetScripted(false); player.Teleport(returnStart.position, returnStart.eulerAngles.y); }
                            PlaceActorAt("A5_Bingzhi", W("A5_BingzhiAltar"), 180f, "A5E_WatchLoop");
                            Subtitle("目标", Act5Content.Objective(Act5Phase.Return), 5f);
                        }));
                    break;
                // ---------------- E 巡游
                case "E1":
                    Actor("A5_Bingzhi", "A5E_RaiseHand");
                    Fx("PF_VFX_A5_Firecracker", W("A5_Firecracker/FX_Firecracker"));
                    Fx("PF_VFX_A5_Confetti", W("A5_Firecracker/FX_Firecracker") + Vector3.up);
                    Show("A5_Firecracker/String", false);
                    stage = Proc.Choosing;
                    break;
                case "E2":
                    BeginWalk();
                    break;
                case "E3":
                    {
                        Fx("PF_VFX_A4_IncenseSmoke", W("A5_StreetAltar/FX_Incense"), false);
                        Fx("PF_VFX_A5_Candle", W("A5_StreetAltar/FX_Candle_L"), false);
                        Fx("PF_VFX_A5_Candle", W("A5_StreetAltar/FX_Candle_R"), false);
                        Grow(N("A5_StreetChair/Bowl_01"));
                        Line("王秉之", "维民国三十四年……名在谱者，名不在谱者，同此一盏。", () =>
                        {
                            stage = Proc.Walking2;
                            if (crowd != null) crowd.Resume();
                        });
                        break;
                    }
                case "E4":
                    Actor("A5_Bingzhi", "A5E_TellAncestors");
                    Line("王秉之", "谱回来了。今年的中元，过完了。", null);
                    break;
                case "F1":
                    showCodex = true;
                    break;
                case "F2":
                    StartEnding();
                    break;
                // ---------------- G 小人物
                case "G2":
                    Actor("A5_Xiaoman", "A5_LightRiverLantern");
                    FloatLanterns(8, 8);
                    Line("小满", "这个灯，我能点吗？……它漂走了！", null);
                    break;
                case "G3":
                    {
                        var beam = N("A5_Scaffold/Beam"); var upA = N("A5_Scaffold/ANCHOR_Beam_Up");
                        if (beam != null && upA != null) Tween.Move(beam, upA.position, 1.0f);
                        Actor("A5_ChenShifu", "A5_SawWood");
                        Line("陈师傅", "梁不正，屋就歪。人也是。", null);
                        break;
                    }
                case "G5":
                    Line("阿秀", "盐是咸的，日子也得过下去。称足了，一两不少。", null);
                    break;
                case "G7":
                    Actor("A5_Aliang", "A5C_ReceiveLantern");
                    Line("阿良", "……我没有替他们开过门。谢谢你的水。", null);
                    break;
                case "G9":
                    Fx("PF_VFX_A4_IncenseSmoke", W("A5_NamelessTablet/Tablet") + Vector3.forward * 0.3f, false);
                    Line("香火伯", "香火断了，可以再接。", null);
                    break;
                case "G10":
                    Line("老人", "慢点好，慢点好。巡游等我。", null);
                    break;
                case "G13":
                    Actor("A5_Aqin", "A5_PourWater");
                    Line("阿琴", "我写给你看：今晚分了四十碗水。", null);
                    break;
                case "G14":
                    Grow(N("A5_StreetChair/Bowl_01")); Grow(N("A5_StreetChair/Chopsticks"));
                    Subtitle("", "（放一碗饭，站一会儿。）", 3f);
                    break;
            }
        }

        void AdvancePhase() { }

        // ============================================================ 阶段布置
        void StageTemple()
        {
            PlaceActorAt("A5_LinApo", W("A5_LinApoTemple"), -90f, "A5C_WatchLoop");
            PlaceActorAt("A5_Bingzhi", W("A5_BingzhiTemple"), -90f, "A5E_WatchLoop");
        }

        void ChooseRole(string role)
        {
            Act5State.processionRole = role;
            stage = Proc.Ready;
            BuildProcession();
            // 族长把谱匣交到王砚手里
            var cs = N("A5_CaseGroup");
            if (cs != null && player != null && player.carry != null) { cs.position = player.carry.position; Carry(cs, 0.05f); }
            Subtitle("", role == "lead" ? "你捧谱，走在引路牌和旗手后面。" : "你捧谱，跟在队伍里，和街坊走在一起。", 3.5f);
        }

        /// <summary>编辑器探针：选巡游角色。</summary>
        public void DebugChooseRole(string role) { if (stage == Proc.Choosing) ChooseRole(role); }

        void BuildProcession()
        {
            if (crowd == null) return;
            Show("A5_Procession", true);
            crowd.members.Clear();
            crowd.head = 30f;
            crowd.Add(Cast("A5_PlacardBearer")?.transform, 0f, 0f, "A45_FlagWalkLoop", "A5C_HoldFlagLoop");
            for (int i = 1; i <= 4; i++) crowd.Add(Cast("A5_FlagBearer_" + i.ToString("00"))?.transform, 2f + 1.5f * ((i - 1) / 2), (i % 2 == 0 ? 1.2f : -1.2f), "A45_FlagWalkLoop", "A5C_HoldFlagLoop");
            crowd.Add(Cast("A5_Gong")?.transform, 5.5f, -0.8f, "A5C_GongWalkLoop", "A5C_WatchLoop");
            crowd.Add(Cast("A5_Akun")?.transform, 5.5f, 0.8f, "", "A5C_WatchLoop");
            if (Act5State.Done("G2") || Act5State.Done("G6")) crowd.Add(Cast("A5_Xiaoman")?.transform, 7.5f, 1.4f, "", "A5C_CheerLoop");
            string[] parts = { "Pearl", "Head", "Seg_01", "Seg_02", "Seg_03", "Seg_04", "Seg_05", "Seg_06", "Seg_07", "Seg_08", "Tail" };
            for (int i = 0; i < parts.Length; i++)
            {
                float back = i == 0 ? 7f : 8.5f + 1.25f * (i - 1);
                var m = crowd.Add(N("A5_Dragon/" + parts[i]), back, 0f, isPart: true);
                if (m != null) m.lift = 0.9f;
                if (i < 10) crowd.Add(Cast("A5_Carrier_" + i.ToString("00"))?.transform, back, 0.45f, "A5C_DragonDanceLoop", "A5C_DragonDanceLoop");
            }
            crowd.Add(Cast("A5_Bingzhi")?.transform, 22.5f, 0.6f, "", "A5E_WatchLoop");
            if (Act5State.Done("G1")) crowd.Add(Cast("A5_LinApo")?.transform, 23f, -0.8f, "", "A5C_WatchLoop");
            if (Act5State.Done("G12")) { crowd.Add(Cast("A5_Shitou")?.transform, 24f, 1.2f, "", "A5C_CheerLoop"); crowd.Add(Cast("A5_Girl")?.transform, 24.2f, -1.2f, "", "A5C_CheerLoop"); }
            if (Act5State.Done("G13")) crowd.Add(Cast("A5_Aqin")?.transform, 25f, 0.9f, "", "A5C_WatchLoop");
            int extra = Act5State.SmallDone >= 10 ? 12 : 8;
            for (int i = 0; i < extra; i++) crowd.Add(Cast("A5_Crowd_" + i.ToString("00"))?.transform, 26f + 0.9f * (i / 3), -1.6f + 1.6f * (i % 3), "", "A5C_WatchLoop");
            if (Act5State.Done("G7")) crowd.Add(Cast("A5_Aliang")?.transform, 30f, 0f, "", "A5C_WatchLoop");
            crowd.members.RemoveAll(m => m == null || m.t == null);
            foreach (var m in crowd.members) m.t.gameObject.SetActive(true);
            crowd.Place(0f);
            crowd.Stop(altarStop, () =>
            {
                stage = Proc.AtAltar;
                if (player != null) player.SetScripted(false);
                if (player != null) player.Release();
                Subtitle("", "队伍在路祭桌前停下。空椅放在桌旁。", 3f);
            });
            crowd.OnEnd(() =>
            {
                stage = Proc.AtEnd;
                if (player != null) { player.SetScripted(false); player.Release(); }
                var d6 = Point("D6"); var seg = N("A5_Dragon/Seg_04");
                if (d6 != null && seg != null) d6.transform.position = new Vector3(seg.position.x, 1.2f, seg.position.z - 1.2f);
                if (d6 != null && d6.stand != null && seg != null) d6.stand.position = new Vector3(seg.position.x, 0f, seg.position.z - 1.8f);
                Subtitle("目标", "街尾：收灯", 4f);
            });
        }

        void BeginWalk()
        {
            if (crowd == null) return;
            stage = Proc.Walking;
            if (player != null) { player.SetScripted(true); player.Hold("A5_CarryGenealogy"); }
            crowd.Begin(crowd.head);
            FollowCrowd();
        }

        /// <summary>随队：王砚按角色站在队伍里（领队在旗手后，随队在族长后面的人群里）。</summary>
        void FollowCrowd()
        {
            if (player == null || crowd == null || !player.Scripted) return;
            float back = Act5State.processionRole == "lead" ? 4.5f : 24.5f;
            Vector3 p = crowd.At(crowd.head - back, out var dir);
            p += Vector3.Cross(Vector3.up, dir).normalized * (Act5State.processionRole == "lead" ? 0f : -0.9f);
            player.transform.position = p;
            player.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>探针：随队走到路祭点 / 走到街尾。</summary>
        public void DebugWalkTo(string where)
        {
            if (crowd == null) return;
            crowd.SnapTo(where == "altar" ? altarStop : crowd.Length);
            FollowCrowd();
        }

        void StartEnding()
        {
            ending = Act5Endings.Decide();
            afterwards = Act5Endings.Afterwards();
            endingAt = Time.time;
            if (player != null && endingCam != null)
            {
                player.cameraOverride = endingCam.position;
                player.cameraOverrideRot = endingCam.rotation;
            }
            Tween.After(Application.isPlaying ? 1.5f : 0f, () => Act5State.phase = Act5Phase.Ending);
            SetCursor(false);
        }

        // ============================================================ 谱 / 托物
        void OpenFinal()
        {
            Show("A5_FinalBook/Book_Closed", false);
            Show("A5_FinalBook/Book_Open", true);
        }

        /// <summary>A11 之后把修好的谱 + 新谱匣组成一组（谱放进匣里，盖合上），巡游时捧着走。</summary>
        Transform MakeCaseGroup()
        {
            var g = N("A5_CaseGroup");
            if (g != null) return g;
            var cas = N("A5_FinalBook/Case"); var lid = N("A5_FinalBook/Case_Lid"); var book = N("A5_FinalBook/Book_Closed"); var rib = N("A5_FinalBook/Ribbon");
            if (cas == null) return null;
            var go = new GameObject("A5_CaseGroup");
            go.transform.SetParent(shrineRoot.transform, false);
            go.transform.SetPositionAndRotation(cas.position, cas.rotation);
            cas.SetParent(go.transform, true);
            if (lid != null) lid.SetParent(go.transform, true);
            if (book != null) { book.SetParent(go.transform, true); book.position = cas.position + Vector3.up * 0.015f; book.rotation = cas.rotation; }
            if (rib != null) { rib.SetParent(go.transform, true); rib.position = book != null ? book.position : cas.position; rib.rotation = cas.rotation; }
            named["A5_CaseGroup"] = go.transform;
            return go.transform;
        }

        void Carry(Transform t, float dur)
        {
            if (t == null || player == null || player.carry == null) return;
            if (carried != null && carried != t) PutCarried(null, 0f);
            carried = t;
            t.SetParent(null, true);
            Tween.MoveRotate(t, player.carry.position, player.carry.rotation, dur, 0.2f, () =>
            {
                if (carried != t) return;
                t.SetParent(player.carry, true);
                t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity;
            });
        }

        void PutCarried(Transform at, float dur)
        {
            var t = carried;
            carried = null;
            if (t == null) return;
            var root = Roots().FirstOrDefault(r => at != null && at.IsChildOf(r.transform)) ?? shrineRoot;
            t.SetParent(root != null ? root.transform : null, true);
            if (at == null) return;
            Tween.MoveRotate(t, at.position, at.rotation, Mathf.Max(0.01f, dur), 0.2f);
        }

        void ToHand(Transform prop, float seconds) => ToSocketTemp(prop, player != null ? player.gameObject : null, "SOCKET_Hand_R", seconds);

        void ToSocketTemp(Transform prop, GameObject who, string socket, float seconds)
        {
            if (prop == null || who == null) return;
            var sock = Act4Util.FindDeep(who.transform, socket);
            if (sock == null) return;
            Transform home = prop.parent; Vector3 lp = prop.localPosition; Quaternion lr = prop.localRotation;
            prop.SetParent(sock, false);
            prop.localPosition = Vector3.zero; prop.localRotation = Quaternion.identity;
            Tween.After(seconds, () => { prop.SetParent(home, false); prop.localPosition = lp; prop.localRotation = lr; });
        }

        void ToSocket(Transform prop, GameObject who, string socket, Vector3 local = default)
        {
            if (prop == null || who == null) return;
            var sock = Act4Util.FindDeep(who.transform, socket);
            if (sock == null) return;
            prop.SetParent(sock, false);
            prop.localPosition = local; prop.localRotation = Quaternion.identity;
        }

        void OpenLid(Transform lid, float deg, Vector3 awayFrom)
        {
            Quaternion closed = lid.rotation;
            Quaternion open = Quaternion.AngleAxis(-deg, lid.right) * closed;
            var r = lid.GetComponent<Renderer>();
            Vector3 c0 = r != null ? r.bounds.center : lid.position;
            Vector3 c1 = lid.position + open * Quaternion.Inverse(closed) * (c0 - lid.position);
            if (Vector3.Distance(c1, awayFrom) < Vector3.Distance(c0, awayFrom)) open = Quaternion.AngleAxis(deg, lid.right) * closed;
            Tween.Rotate(lid, open, 0.5f);
        }

        void FloatLanterns(int from, int to)
        {
            var launch = new List<Transform>();
            for (int i = 1; i <= 6; i++) { var a = N("A5_RiverBank/ANCHOR_Launch_" + i.ToString("00")); if (a != null) launch.Add(a); }
            for (int i = from; i <= to; i++)
            {
                var l = N("A5_RiverLantern_" + i.ToString("00"));
                if (l == null || launch.Count == 0) continue;
                var a = launch[(i - 1) % launch.Count];
                var start = a.position;
                var drift = start + new Vector3(-3f - 1.5f * i, 0f, -1.2f + 0.4f * (i % 3));
                var ll = l;
                Tween.Move(ll, start, 0.8f, 0.3f * (i - from), () =>
                {
                    Fx("PF_VFX_A5_RiverLantern", ll.position, false, ll);
                    if (Application.isPlaying) Tween.Move(ll, drift, 40f + 4f * i);
                });
            }
        }

        // ============================================================ 人物
        GameObject Cast(string n) => cast.TryGetValue(n, out var g) ? g : null;

        void Actor(string n, string state, float seconds = 0f)
        {
            var g = Cast(n);
            if (g == null) return;
            var a = g.GetComponent<Act1ClanActor>();
            if (a == null) return;
            if (seconds > 0f) a.PlayFor(state, seconds); else a.Hold(state);
        }

        void PlaceActorAt(string n, Vector3 pos, float yaw, string ambient)
        {
            var g = Cast(n);
            if (g == null) return;
            g.SetActive(true);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var a = g.GetComponent<Act1ClanActor>();
            if (a != null) { a.ambient = ambient ?? ""; a.Release(); }
        }

        void Walk(GameObject a, Vector3[] path, float speed, Action done)
        {
            if (a == null) { done?.Invoke(); return; }
            Vector3 start = a.transform.position;
            float total = 0f; Vector3 prev = start;
            foreach (var p in path) { total += Vector3.Distance(prev, p); prev = p; }
            Tween.Custom(Mathf.Max(0.3f, total / Mathf.Max(0.2f, speed)), k =>
            {
                float dist = k * total; Vector3 s = start;
                foreach (var p in path)
                {
                    float seg = Vector3.Distance(s, p);
                    if (dist <= seg || seg < 1e-4f) { a.transform.position = seg < 1e-4f ? p : Vector3.Lerp(s, p, dist / seg); return; }
                    dist -= seg; s = p;
                }
                a.transform.position = path[path.Length - 1];
            }, 0f, done);
        }

        IEnumerable<Transform> DragonParts()
        {
            foreach (var n in new[] { "Pearl", "Head", "Seg_01", "Seg_02", "Seg_03", "Seg_04", "Seg_05", "Seg_06", "Seg_07", "Seg_08", "Tail" })
            {
                var t = N("A5_Dragon/" + n);
                if (t != null) yield return t;
            }
        }

        IEnumerable<GameObject> Carriers()
        {
            for (int i = 0; i < 10; i++) { var g = Cast("A5_Carrier_" + i.ToString("00")); if (g != null) yield return g; }
        }

        IEnumerable<Renderer> Faces()
        {
            var d = N("A5_Dragon");
            if (d == null) yield break;
            foreach (var r in d.GetComponentsInChildren<Renderer>(true)) if (r.name.EndsWith("_Face")) yield return r;
        }

        // ============================================================ 光照（清晨 → 午后 → 黄昏 → 夜）
        public void SetTime(string mode, float seconds)
        {
            timeOfDay = mode;
            Color amb, sunC, fog; float sunI, pitch, yawS, fogEnd; bool lamps;
            switch (mode)
            {
                case "afternoon": amb = new Color(0.56f, 0.55f, 0.52f); sunC = new Color(1f, 0.93f, 0.82f); sunI = 1.0f; pitch = 48f; yawS = -60f; fog = new Color(0.72f, 0.7f, 0.66f); fogEnd = 150f; lamps = false; break;
                case "dusk": amb = new Color(0.46f, 0.4f, 0.38f); sunC = new Color(1f, 0.66f, 0.42f); sunI = 0.75f; pitch = 12f; yawS = -95f; fog = new Color(0.62f, 0.5f, 0.44f); fogEnd = 120f; lamps = false; break;
                case "night": amb = new Color(0.27f, 0.28f, 0.36f); sunC = new Color(0.55f, 0.62f, 0.8f); sunI = 0.18f; pitch = 50f; yawS = 30f; fog = new Color(0.1f, 0.11f, 0.15f); fogEnd = 90f; lamps = true; break;
                case "night_hall": amb = new Color(0.32f, 0.3f, 0.32f); sunC = new Color(0.55f, 0.62f, 0.8f); sunI = 0.15f; pitch = 50f; yawS = 30f; fog = new Color(0.1f, 0.11f, 0.15f); fogEnd = 90f; lamps = true; break;
                default: amb = new Color(0.58f, 0.6f, 0.62f); sunC = new Color(0.95f, 0.92f, 0.86f); sunI = 0.8f; pitch = 22f; yawS = 120f; fog = new Color(0.74f, 0.76f, 0.76f); fogEnd = 110f; lamps = false; break;
            }
            Color amb0 = RenderSettings.ambientLight, fog0 = RenderSettings.fogColor;
            float i0 = sun != null ? sun.intensity : 0f; Color c0 = sun != null ? sun.color : Color.white;
            Quaternion r0 = sun != null ? sun.transform.rotation : Quaternion.identity, r1 = Quaternion.Euler(pitch, yawS, 0f);
            float e0 = RenderSettings.fogEndDistance;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 25f;
            void Apply(float t)
            {
                RenderSettings.ambientLight = Color.Lerp(amb0, amb, t);
                RenderSettings.fogColor = Color.Lerp(fog0, fog, t);
                RenderSettings.fogEndDistance = Mathf.Lerp(e0, fogEnd, t);
                if (sun != null) { sun.intensity = Mathf.Lerp(i0, sunI, t); sun.color = Color.Lerp(c0, sunC, t); sun.transform.rotation = Quaternion.Slerp(r0, r1, t); }
                if (player != null && player.Cam != null) player.Cam.backgroundColor = RenderSettings.fogColor;
            }
            if (seconds <= 0f || !Application.isPlaying) Apply(1f); else Tween.Custom(seconds, Apply);
            if (nightLights != null) foreach (var l in nightLights) if (l != null) l.enabled = lamps;
            foreach (var f in FindObjectsOfType<Transform>(true).Where(t => t.name.StartsWith("A5_LanternFx_"))) f.gameObject.SetActive(lamps);
        }

        public string TimeOfDay => timeOfDay;

        void SetTopDown(bool on)
        {
            if (player == null) return;
            player.topDown = on;
            foreach (var root in Roots())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("ROOF_")) t.gameObject.SetActive(!on);
        }

        void DoorTo(float yawL, float yawR, float dur)
        {
            var l = N("INT_Door_L"); var r = N("INT_Door_R");
            if (dur <= 0f)
            {
                if (l != null) l.rotation = Quaternion.Euler(0f, yawL, 0f);
                if (r != null) r.rotation = Quaternion.Euler(0f, yawR, 0f);
                return;
            }
            if (l != null) Tween.Rotate(l, Quaternion.Euler(0f, yawL, 0f), dur);
            if (r != null) Tween.Rotate(r, Quaternion.Euler(0f, yawR, 0f), dur);
        }

        // ============================================================ 工具
        public GameObject Fx(string name, Vector3 pos, bool oneShot = true, Transform parent = null)
        {
            if (vfxPrefabs == null) return null;
            var prefab = vfxPrefabs.FirstOrDefault(v => v != null && v.name == name);
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, prefab.transform.rotation, parent);
            if (parent != null) go.transform.position = pos;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Play();
            if (oneShot && Application.isPlaying) Destroy(go, 8f);
            return go;
        }

        void Grow(Transform t)
        {
            if (t == null) return;
            t.gameObject.SetActive(true);
            Vector3 s = t.localScale;
            t.localScale = s * 0.01f;
            Tween.Scale(t, s, 0.4f);
        }

        void SetTex(string path, string tex)
        {
            var t = N(path);
            var r = t != null ? t.GetComponent<Renderer>() : null;
            var tx = Tex(tex);
            if (r == null || tx == null) return;
            var m = new Material(r.sharedMaterial) { name = "M_A5_" + tex };
            m.SetTexture("_BaseMap", tx); m.mainTexture = tx;
            m.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = m;
        }

        public Texture2D Tex(string n) => textures?.FirstOrDefault(t => t != null && t.name == n);

        static float Yaw(Vector3 from, Vector3 to) { Vector3 d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        Vector3 W(string path) { var t = N(path); return t != null ? t.position : Vector3.zero; }

        public Transform N(string path)
        {
            if (named.TryGetValue(path, out var t) && t != null) return t;
            t = null;
            string[] parts = path.Split('/');
            foreach (var root in Roots().Concat(new[] { gameObject }))
            {
                Transform r = root.transform;
                foreach (var p in parts) { r = Act4Util.FindDeep(r, p); if (r == null) break; }
                if (r != null) { t = r; break; }
            }
            named[path] = t;
            return t;
        }

        void Show(string path, bool on) { var t = N(path); if (t != null) t.gameObject.SetActive(on); }

        public Act5Interactable Point(string id) => byId.TryGetValue(id, out var p) ? p : null;

        void Line(string who, string text, Action next)
        {
            if (next == null) { Subtitle(who, text, 4.5f); return; }
            speaker = who; line = text; afterLine = next; dialogueActive = true;
        }

        public void Advance()
        {
            if (!dialogueActive) return;
            dialogueActive = false;
            var cb = afterLine; afterLine = null;
            cb?.Invoke();
        }

        /// <summary>探针：把阻塞对白和补间一口气走完。</summary>
        public void Pump()
        {
            for (int i = 0; i < 60; i++)
            {
                Tween.SnapAll();
                if (dialogueActive) { Advance(); continue; }
                if (Tween.Count == 0) break;
            }
        }

        public bool DialogueActive => dialogueActive;
        public Act5Endings.Ending Ending => ending;
        public Transform Carried => carried;

        void Subtitle(string who, string text, float seconds) { subSpeaker = who; subText = text; subUntil = Time.time + seconds; }
        void Toast(string text) { toast = text; toastUntil = Time.time + 4.5f; }
        void ShowPage(string tex, string caption, float seconds) { pageShown = Tex(tex); pageCaption = caption; pageUntil = Time.time + seconds; }

        void SetCursor(bool locked)
        {
            if (!Application.isPlaying) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ============================================================ IMGUI 占位
        void EnsureStyles()
        {
            if (titleStyle != null) return;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Songti SC", "SimSun" }, 18);
            titleStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = true };
            titleStyle.normal.textColor = new Color(0.96f, 0.88f, 0.66f);
            bodyStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 17, wordWrap = true };
            bodyStyle.normal.textColor = new Color(0.93f, 0.9f, 0.82f);
            smallStyle = new GUIStyle(bodyStyle) { fontSize = 14 };
            smallStyle.normal.textColor = new Color(0.8f, 0.78f, 0.7f);
            hintStyle = new GUIStyle(bodyStyle) { fontSize = 15, fontStyle = FontStyle.Italic };
            hintStyle.normal.textColor = new Color(0.86f, 0.76f, 0.58f);
            bigStyle = new GUIStyle(titleStyle) { fontSize = 46, alignment = TextAnchor.MiddleCenter };
        }

        static void Panel(Rect r, float a = 0.82f)
        {
            GUI.color = new Color(0.05f, 0.04f, 0.03f, a);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (Phase == Act5Phase.Ending) { DrawEnding(); return; }
            if (Phase == Act5Phase.Codex) { DrawCodex(true); return; }
            DrawObjective();
            if (dialogueActive) DrawDialogue();
            else if (stage == Proc.Choosing) DrawRoleChoice();
            else DrawPrompt();
            DrawSubtitle();
            DrawPage();
            if (showCodex) DrawCodex(false);
        }

        void DrawObjective()
        {
            string obj = Act5Content.Objective(Phase);
            if (string.IsNullOrEmpty(obj)) return;
            var r = new Rect(Screen.width - 430f, 16f, 414f, Time.time < toastUntil ? 96f : 46f);
            Panel(r, 0.6f);
            GUI.Label(new Rect(r.x + 12, r.y + 8, 392, 26), obj + "　（" + NextCore() + "）", bodyStyle);
            if (Time.time < toastUntil) GUI.Label(new Rect(r.x + 12, r.y + 40, 392, 50), toast, hintStyle);
        }

        void DrawPrompt()
        {
            var c = holdingIt != null ? holdingIt : current;
            if (c == null && secondary == null) return;
            var r = new Rect(Screen.width / 2f - 270f, Screen.height - 150f, 540f, 96f);
            Panel(r);
            if (c == null) return;
            GUI.Label(new Rect(r.x + 14, r.y + 6, 512, 26), c.id + "  " + c.label + (c.optional ? "（可选）" : ""), titleStyle);
            GUI.Label(new Rect(r.x + 14, r.y + 36, 512, 22), c.PromptVerb + (secondary != null && secondary != c ? "　　F：" + secondary.label + "（可选）" : ""), bodyStyle);
            GUI.Label(new Rect(r.x + 14, r.y + 60, 512, 22), c.hint, hintStyle);
            float fill = c.mode == Act4InputMode.Hold ? Mathf.Clamp01(c.hold / Mathf.Max(0.05f, c.holdSeconds))
                       : c.mode == Act4InputMode.Sequence ? (float)c.step / Mathf.Max(1, c.steps) : 0f;
            GUI.color = new Color(0.85f, 0.68f, 0.28f);
            GUI.DrawTexture(new Rect(r.x + 14, r.y + 88, 512f * fill, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawSubtitle()
        {
            if (Time.time > subUntil || string.IsNullOrEmpty(subText)) return;
            var r = new Rect(Screen.width / 2f - 360f, Screen.height - 240f, 720f, 60f);
            Panel(r, 0.55f);
            GUI.Label(new Rect(r.x + 14, r.y + 8, 692, 50), (string.IsNullOrEmpty(subSpeaker) ? "" : subSpeaker + "：") + subText, bodyStyle);
        }

        void DrawDialogue()
        {
            var r = new Rect(Screen.width / 2f - 380f, Screen.height - 190f, 760f, 120f);
            Panel(r);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 728, 28), speaker, titleStyle);
            GUI.Label(new Rect(r.x + 16, r.y + 42, 728, 60), line, bodyStyle);
            GUI.Label(new Rect(r.x + 16, r.y + 96, 728, 20), "空格 / E 继续", smallStyle);
        }

        void DrawRoleChoice()
        {
            var r = new Rect(Screen.width / 2f - 300f, Screen.height / 2f - 90f, 600f, 180f);
            Panel(r, 0.88f);
            GUI.Label(new Rect(r.x + 18, r.y + 12, 564, 30), "起驾了。你走在哪里？", titleStyle);
            GUI.Label(new Rect(r.x + 18, r.y + 56, 564, 26), "1　随队：捧谱走在族人中间，和街坊一起走。", bodyStyle);
            GUI.Label(new Rect(r.x + 18, r.y + 90, 564, 26), "2　领队：捧谱走在引路牌和旗手后面。", bodyStyle);
            GUI.Label(new Rect(r.x + 18, r.y + 134, 564, 26), "巡游不是看，是走。", hintStyle);
        }

        void DrawPage()
        {
            if (Time.time > pageUntil || pageShown == null) return;
            float h = Screen.height * 0.5f, w = h * 1.1f;
            var r = new Rect(Screen.width - w - 24f, Screen.height * 0.18f, w, h + 50f);
            Panel(r, 0.7f);
            GUI.DrawTexture(new Rect(r.x + 10, r.y + 10, w - 20, h - 10), pageShown, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(r.x + 12, r.y + h + 4, w - 24, 44), pageCaption, smallStyle);
        }

        void DrawCodex(bool full)
        {
            var r = full ? new Rect(60f, 50f, Screen.width - 120f, Screen.height - 100f) : new Rect(40f, 70f, 560f, Screen.height - 140f);
            Panel(r, 0.9f);
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 32, 30), "谱 · 图鉴（已解锁的名字、物件、文化词条）", titleStyle);
            float y = r.y + 50f;
            GUI.Label(new Rect(r.x + 16, y, r.width - 32, 70), Act5State.Summary(), smallStyle);
            y += 76f;
            foreach (var c in Act5State.codex)
            {
                if (y > r.yMax - 30f) break;
                GUI.Label(new Rect(r.x + 16, y, r.width - 32, 22), c, smallStyle);
                y += 22f;
            }
            if (full) GUI.Label(new Rect(r.x + 16, r.yMax - 30, r.width - 32, 22), "C 返回结局页 · R 重来", smallStyle);
        }

        void DrawEnding()
        {
            if (ending == null) return;
            float a = Application.isPlaying ? Mathf.Clamp01((Time.time - endingAt - 1.5f) / 2f) : 1f;
            GUI.color = new Color(0, 0, 0, 0.55f * a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(0, Screen.height * 0.16f, Screen.width, 70), ending.title, bigStyle);
            float y = Screen.height * 0.3f;
            foreach (var p in ending.poem) { GUI.Label(new Rect(Screen.width / 2f - 260f, y, 520f, 30f), p, titleStyle); y += 34f; }
            y += 24f;
            GUI.Label(new Rect(Screen.width / 2f - 340f, y, 680f, 26f), "后来——", bodyStyle);
            y += 30f;
            foreach (var l in afterwards) { GUI.Label(new Rect(Screen.width / 2f - 340f, y, 680f, 24f), l, smallStyle); y += 24f; }
            GUI.Label(new Rect(0, Screen.height - 50f, Screen.width, 24f), "C 图鉴 · R 重来", new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter });
            GUI.color = Color.white;
        }
    }
}
