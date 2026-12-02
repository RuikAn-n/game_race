using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupu.Act4
{
    /// <summary>
    /// 第四幕 · 1941 藏谱 导演：Intro → Prep → Hide → Search → Ruin → Ending（建模方案 §6.1）。
    /// 同一场景内切换 A4_Intact_Root（4/28 完整祠）与 A4_Ruin_Root（4/29 破祠），不做第二次场景加载。
    /// 互动统一在这里处理（E / 按住 E / 连按 E；可选互动按 F），每个互动点：王砚到站位 → 播 CH_WangYan_1941@A4_* →
    /// 实物反馈（子物体滑动/转动/显隐 + 特效）→ 记 flag → 一行行话。没有战斗。UI 是 IMGUI 占位。
    /// </summary>
    public class Act4Director : MonoBehaviour
    {
        // ---- 由 Act4SceneBuilder 填
        public Act4Player player;
        public GameObject intactRoot;
        public GameObject ruinRoot;
        public Act4HidePoint[] hides;
        public GameObject elder;
        public GameObject searcherA;
        public GameObject searcherB;
        public GameObject officer;
        public Light sun;
        public Light[] hallLights;
        public Light[] ruinLights;
        public GameObject[] vfxPrefabs;
        public Texture2D[] pageTextures;
        public Transform playerStart;
        public Transform ruinStart;

        public enum SearchStage { None, Waiting, AwaitAnswer, Entering, AwaitDistract, Leaving, AwaitTransfer, Questioned, AwaitCheck, Done }

        public Act4Tween Tween { get; private set; } = new Act4Tween();
        public Transform Bundle { get; private set; }
        public Act4Phase Phase => Act4State.phase;
        public SearchStage Stage => stage;
        public float SearchTimer => searchTimer;
        public Act4HidePoint ChosenHide => chosen;
        public IList<Act4Interactable> Points => points;

        // ---- 运行时
        readonly List<Act4Interactable> points = new List<Act4Interactable>();
        readonly Dictionary<string, Act4Interactable> byId = new Dictionary<string, Act4Interactable>();
        readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>();
        Act4HidePoint chosen;
        SearchStage stage = SearchStage.None;
        float searchTimer;
        float busyUntil;
        bool bound;
        bool choosingHide;
        Act4Interactable current, secondary, holdingIt;
        Transform book, flashA;
        GameObject flashFxA;
        readonly List<GameObject> stickFx = new List<GameObject>();
        int pagesPicked;
        readonly List<Transform> pickedPages = new List<Transform>();

        // 对白 / 字幕 / 页面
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

        GUIStyle titleStyle, bodyStyle, smallStyle, hintStyle;
        Font font;

        public bool BlocksMovement => dialogueActive || choosingHide || Act4Transition.Busy || Time.time < busyUntil
                                      || Phase == Act4Phase.Intro || Phase == Act4Phase.Ending || (player != null && player.Scripted);

        bool BlocksInteraction => dialogueActive || choosingHide || Act4Transition.Busy || Time.time < busyUntil
                                  || Phase == Act4Phase.Intro || Phase == Act4Phase.Ending;

        // ============================================================ 启动
        private void Start()
        {
            Init();
            BeginAct();
            if (Act4Transition.Current == null) Act4Transition.FadeInFromBlack(0.8f);
        }

        /// <summary>按名字绑定场景物件（Play 与编辑器探针共用）。</summary>
        public void Init()
        {
            if (bound) return;
            bound = true;
            points.Clear(); byId.Clear(); named.Clear();
            foreach (var root in new[] { intactRoot, ruinRoot })
                if (root != null)
                    foreach (var it in root.GetComponentsInChildren<Act4Interactable>(true))
                    {
                        points.Add(it);
                        byId[it.id] = it;
                    }
            if (hides != null) foreach (var h in hides) if (h != null) h.Bind(this);
            Bundle = N("A4_Bundle");
            book = N("A4_Book");
            if (searcherA != null) flashA = Act4Util.FindDeep(searcherA.transform, "Flashlight");
            // 初始状态
            Show("Cloth_Wrapped", false); Show("Tie", false);
            Show("A4_Lamp_Elder", false);
            Show("A4_SearchSeal", false);
            foreach (var n in new[] { "Slip_01", "Slip_02", "Slip_03", "Slip_04", "Slip_05", "RedString" }) Show(n, false);
            Show("NOCOL_TXT_SealMark", false);
            Show("A4_IncenseSticks", true);
            for (int i = 1; i <= 3; i++) Show("A4_Stick_" + i, false);
            foreach (var a in new[] { searcherA, searcherB, officer }) if (a != null) a.SetActive(false);
            if (ruinRoot != null) ruinRoot.SetActive(false);
            if (intactRoot != null) intactRoot.SetActive(true);
        }

        public void BeginAct()
        {
            Act4State.Reset();
            Act4State.phase = Act4Phase.Intro;
            stage = SearchStage.None;
            SetLighting("rain");
            if (player != null && playerStart != null)
            {
                player.Teleport(playerStart.position, playerStart.eulerAngles.y);
                player.Hold("KneelPray");
            }
            string from = Act4Handoff.fromAct3 && !string.IsNullOrEmpty(Act4Handoff.act3EndingTitle)
                ? "（" + Act4Handoff.act3EndingTitle + "）谱上最后一笔墨，还没干。"
                : "谱上最后一笔墨，还没干。";
            Line("旁白", from, () =>
            Line("旁白", "民国三十年四月二十八日，雨。日军明天要来搜祠。", () =>
            Line("族老", "砚儿，谱不是塞进墙里就保住了。先净手，再告祖，再请谱。", () =>
            {
                if (player != null) player.Release();
                Act4State.phase = Act4Phase.Prep;
                Subtitle("提示", "WASD 走动 · E 互动 · 按住 E 做长动作 · F 可选细看 · Tab 文化词条 · V 俯视", 6f);
            })));
        }

        // ============================================================ 每帧
        private void Update()
        {
            Tween.Tick(Time.deltaTime);
            UpdateFlashlights();
            if (Input.GetKeyDown(KeyCode.Tab)) showCodex = !showCodex;
            if (Input.GetKeyDown(KeyCode.V) && player != null) SetTopDown(!player.topDown);
            if (Act4Transition.Busy) return;      // 转场期间锁输入（不锁音频）

            if (dialogueActive)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) Advance();
                return;
            }
            if (choosingHide)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ChooseHide("wall");
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ChooseHide("well");
                else if (Input.GetKeyDown(KeyCode.Alpha3)) ChooseHide("plaque");
                return;
            }
            if (Phase == Act4Phase.Ending)
            {
                if (Input.GetKeyDown(KeyCode.T)) GoToAct5();
                if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }
            UpdateSearchTimer(Time.deltaTime);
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

            if (secondary != null && Input.GetKeyDown(KeyCode.F)) { Press(secondary, true); return; }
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
                        if (holdingIt == null)
                        {
                            holdingIt = c;
                            Approach(c);
                            player.Hold(c.clip);
                            OnHoldBegin(c);
                        }
                        c.hold += Time.deltaTime;
                        float t = Mathf.Clamp01(c.hold / Mathf.Max(0.05f, c.holdSeconds));
                        HoldProgress(c, t);
                        if (t >= 1f) { holdingIt = null; player.Release(); Complete(c, true); }
                    }
                    else if (holdingIt != null)
                    {
                        if (holdingIt.id == "G3" && holdingIt.hold > 0.3f)
                        {
                            Act4State.suspicion++;
                            Toast("咳了一声——门外的人停了一下。（声音要稳）");
                        }
                        CancelHold();
                    }
                    break;
            }
        }

        void CancelHold()
        {
            if (holdingIt == null) return;
            holdingIt.hold = 0f;
            holdingIt = null;
            if (player != null) player.Release();
        }

        // ============================================================ 规则
        public bool CanInteract(Act4Interactable it)
        {
            if (it == null || it.completed) return false;
            string id = it.id;
            switch (Phase)
            {
                case Act4Phase.Prep:
                    if (id == "A6") return Act4State.Done("A5") && !Act4State.Done("C1");
                    if (id == "B2") return Act4State.Done("B1") && !Act4State.Done("C1");
                    return id == NextCore();
                case Act4Phase.Hide:
                    if (chosen == null || it.route != chosen.route) return false;
                    return id == NextInList(Act4Content.Routes[chosen.route]);
                case Act4Phase.Search:
                    switch (id)
                    {
                        case "G1": return stage == SearchStage.Waiting;
                        case "G2": return stage == SearchStage.Waiting && Act4State.Done("G1");
                        case "G3": return stage == SearchStage.AwaitAnswer;
                        case "G4": return stage == SearchStage.AwaitDistract;
                        case "T1": return stage == SearchStage.AwaitTransfer;
                        case "G5": return stage == SearchStage.AwaitCheck;
                    }
                    return false;
                case Act4Phase.Ruin:
                    if (id == "H1") return true;
                    if (id.StartsWith("H2_")) return Act4State.Done("H1");
                    if (id == "H3") return Act4State.Done("H2");
                    if (id == "H4" || id == "H5") return Act4State.Done("H1");
                    if (id == "H6") return Act4State.Done("H3");
                    return false;
            }
            return false;
        }

        string NextCore() => NextInList(Act4Content.CorePrep);

        static string NextInList(string[] list)
        {
            foreach (var id in list) if (!Act4State.Done(id)) return id;
            return "";
        }

        // ============================================================ 执行
        /// <summary>编辑器探针 / 调试：立刻完成某个互动（连按的全部步骤；按住的直接满进度）。H2 = 拾起全部散页。</summary>
        public bool Interact(string id)
        {
            if (id == "H2")
            {
                bool any = false;
                foreach (var it in points.Where(x => x.id.StartsWith("H2_")).ToList())
                    if (!it.completed) { if (!Interact(it.id)) return false; any = true; }
                return any;
            }
            if (!byId.TryGetValue(id, out var p)) { Debug.LogWarning("[Act4] 没有互动点 " + id); return false; }
            if (!CanInteract(p)) { Debug.LogWarning("[Act4] 现在不能做 " + id + "（阶段 " + Phase + " / 搜祠 " + stage + "）"); return false; }
            busyUntil = 0f;
            switch (p.mode)
            {
                case Act4InputMode.Sequence:
                    while (!p.completed) Step(p, false);
                    break;
                case Act4InputMode.Hold:
                    Approach(p);
                    OnHoldBegin(p);
                    p.hold = p.holdSeconds;
                    HoldProgress(p, 1f);
                    Complete(p, false);
                    break;
                default:
                    Press(p, false);
                    break;
            }
            busyUntil = 0f;
            return p.completed;
        }

        void Press(Act4Interactable it, bool live)
        {
            Approach(it);
            if (player != null && !string.IsNullOrEmpty(it.clip) && !player.Scripted) player.Gesture(it.clip, it.clipSeconds);
            Complete(it, live);
        }

        void Step(Act4Interactable it, bool live)
        {
            Approach(it);
            it.step++;
            if (player != null && !string.IsNullOrEmpty(it.clip)) player.Gesture(it.clip, it.clipSeconds);
            if (live) busyUntil = Time.time + Mathf.Min(it.clipSeconds, 1.2f);
            OnStep(it, it.step);
            if (chosen != null && it.route == chosen.route) chosen.OnStep(it, it.step);
            if (it.step >= it.steps) Complete(it, live);
        }

        /// <summary>王砚走到站位并面向互动物件（Act3 的做法：直接放到站位）。</summary>
        void Approach(Act4Interactable it)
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

        /// <summary>按住 E 开始：手上的小道具（放大镜 / 毛笔）挂到右手插槽。</summary>
        void OnHoldBegin(Act4Interactable it)
        {
            if (it.id == "B2") ToHand(N("Magnifier"), 2.8f);
            else if (it.id == "B6") ToHand(N("A4_BrushInk/Brush"), 2.8f);
        }

        void ToHand(Transform prop, float seconds)
        {
            if (prop == null || player == null) return;
            var sock = Act4Util.FindDeep(player.transform, "SOCKET_Hand_R");
            if (sock == null) return;
            Transform home = prop.parent; Vector3 lp = prop.localPosition; Quaternion lr = prop.localRotation;
            prop.SetParent(sock, false);
            prop.localPosition = Vector3.zero; prop.localRotation = Quaternion.identity;
            Tween.After(seconds, () => { prop.SetParent(home, false); prop.localPosition = lp; prop.localRotation = lr; });
        }

        void HoldProgress(Act4Interactable it, float t)
        {
            if (chosen != null && it.route == chosen.route) chosen.OnHold(it, t);
        }

        void Complete(Act4Interactable it, bool live)
        {
            if (it.completed) return;
            it.completed = true;
            if (it.ring != null) it.ring.SetActive(false);
            if (live) busyUntil = Time.time + Mathf.Min(it.clipSeconds, 1.6f);
            if (!it.id.StartsWith("H2_") && it.group != "T")
            {
                Act4State.MarkDone(it.id);
                Act4State.Set(it.flag);
                Act4State.Codex(it.id + " " + it.label + "：" + it.hint);
                if (!string.IsNullOrEmpty(it.hint)) Toast(it.hint);
            }
            Act4State.Log(it.id);
            if (chosen != null && it.route == chosen.route) chosen.OnComplete(it);
            OnComplete(it);
        }

        // ============================================================ 实物反馈：A/B/C、G、H
        void OnStep(Act4Interactable it, int k)
        {
            switch (it.id)
            {
                case "A2":
                    {
                        // 三炷香：先中间，后左右
                        int[] order = { 2, 1, 3 };
                        var stick = N("A4_Stick_" + order[Mathf.Clamp(k - 1, 0, 2)]);
                        if (stick != null)
                        {
                            Tween.After(0.8f, () =>
                            {
                                stick.gameObject.SetActive(true);
                                var fx = PlayVfx("PF_VFX_A4_IncenseSmoke", stick.position + stick.up * 0.14f, false);
                                if (fx != null) stickFx.Add(fx);
                            });
                        }
                        break;
                    }
                case "B1":
                    {
                        var slip = N("Slip_0" + k);
                        if (slip != null && book != null)
                        {
                            slip.gameObject.SetActive(true);
                            Tween.Move(slip, book.position + book.right * (0.1f - 0.05f * k) + Vector3.up * 0.048f + book.forward * 0.06f, 0.5f, 0.4f);
                        }
                        if (k == 3) { Show("RedString", true); ShowPage("T_A4_BanXin_D", "版心 · 叶码 · 世系：缺叶夹浮签", 6f); }
                        break;
                    }
                case "B3":
                    {
                        var patch = N("Patch_0" + k);
                        if (patch != null && book != null)
                            Tween.Move(patch, book.position + Vector3.up * 0.047f + book.right * (-0.06f + 0.05f * k), 0.5f, 0.9f);
                        if (k == 1) Show("A4_Book/Thread", false);   // 拆旧线
                        break;
                    }
                case "B5":
                    {
                        var tool = N(k == 1 ? "Awl" : k == 2 ? "Needle" : "Thread_Spool");
                        if (k == 4)
                        {
                            Show("A4_Book/Thread", true);
                            var board = N("A4_PressBoard");
                            var rest = N("A4_PressRest");
                            if (board != null && rest != null) Tween.Move(board, rest.position, 0.6f, 0.2f);
                            ShowPage("T_A4_Cover_D", "四眼线装：线不打死结", 5f);
                        }
                        else if (tool != null && book != null) Tween.Move(tool, book.position + book.right * -0.11f + Vector3.up * 0.06f, 0.5f, 0.3f);
                        break;
                    }
                case "B7":
                    {
                        var seal = N("A4_Seal/Seal");
                        var pad = N("A4_Seal/SealPad_Box");
                        if (k == 1 && seal != null && pad != null) Tween.Move(seal, pad.position + Vector3.up * 0.04f, 0.5f, 0.3f);
                        if (k == 2 && seal != null && book != null)
                            Tween.Move(seal, book.position + Vector3.up * 0.05f, 0.4f, 0.2f, () =>
                            {
                                Show("NOCOL_TXT_SealMark", true);
                                PlayVfx("PF_VFX_StampPuff", book.position + Vector3.up * 0.05f);
                            });
                        if (k == 3 && seal != null) Tween.Move(seal, seal.position + Vector3.up * 0.12f, 0.3f, 0.1f,
                            () => { var home = N("A4_SealHome"); if (home != null) Tween.Move(seal, home.position, 0.5f); });
                        break;
                    }
                case "E5": case "D2": case "D4":
                    break;
                case "G2":
                    {
                        if (k == 1) { DoorTo(-35f, 35f, 0.9f); }
                        if (k == 2)
                        {
                            DoorTo(-4f, 4f, 0.6f);
                            var bar = N("INT_DoorBar"); var set = N("ANCHOR_A4_DoorBar_Set");
                            if (bar != null && set != null) Tween.MoveRotate(bar, set.position, set.rotation, 0.7f, 0.6f);
                        }
                        break;
                    }
                case "H1":
                    {
                        string piece = k == 1 ? "Tiles_Scatter" : k == 2 ? "Beam_Broken" : "Planks";
                        var t = N("A4_Debris/" + piece);
                        if (t != null)
                        {
                            Vector3 away = (t.position - (player != null ? player.transform.position : t.position)); away.y = 0f;
                            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
                            Tween.MoveRotate(t, t.position + away * 0.9f + Vector3.right * 0.4f, t.rotation * Quaternion.Euler(0f, 25f, 0f), 0.8f, 0.5f,
                                () => PlayVfx("PF_VFX_A4_PaperDust", t.position));
                        }
                        break;
                    }
                case "H3":
                    {
                        // 按版心/叶码把拾回的散页排到长案上：每步排三分之一
                        var desk = N("ANCHOR_A4_RuinDesk");
                        if (desk == null) break;
                        var sorted = pickedPages.OrderBy(p => p.name, StringComparer.Ordinal).ToList();
                        int per = Mathf.CeilToInt(sorted.Count / 3f);
                        for (int i = (k - 1) * per; i < Mathf.Min(sorted.Count, k * per); i++)
                        {
                            var pg = sorted[i];
                            pg.gameObject.SetActive(true);
                            pg.SetParent(null, true);
                            int col = i % 6, row = i / 6;
                            Vector3 pos = desk.position + new Vector3(-0.8f + 0.32f * col, 0.005f, -0.18f + 0.34f * row);
                            Tween.MoveRotate(pg, pos, Quaternion.identity, 0.5f, 0.1f * (i % per));
                        }
                        if (k == 1) ShowPage("T_A4_BanXin_D", "散页按版心、叶码、墨色拼回，不按大小", 7f);
                        break;
                    }
                case "H4":
                    {
                        var env = N("A4_PhotoEnvelope");
                        if (k == 1) PlayVfx("PF_VFX_A4_PaperDust", env != null ? env.position : player.transform.position);
                        if (k == 2 && env != null)
                        {
                            Tween.Move(env, player.carry != null ? player.carry.position : env.position + Vector3.up, 0.6f, 0.4f,
                                () => env.gameObject.SetActive(false));
                            ShowPage("T_A4_PhotoBack_D", "「硯兒存念　父世清」——照片背面", 8f);
                        }
                        break;
                    }
            }
        }

        void OnComplete(Act4Interactable it)
        {
            switch (it.id)
            {
                case "A1":
                    {
                        PlayVfx("PF_VFX_WaterSplash", N("A4_WashBasin/Water") != null ? N("A4_WashBasin/Water").position : it.transform.position);
                        var towel = N("A4_WashBasin/Towel");
                        if (towel != null)
                        {
                            Vector3 home = towel.position;
                            Tween.Move(towel, home + Vector3.down * 0.25f + (player.transform.position - home).normalized * 0.25f, 0.4f, 1.6f,
                                () => Tween.Move(towel, home, 0.5f, 0.6f));
                        }
                        break;
                    }
                case "A2":
                    Tween.After(1.2f, () => Toast("香烟直上——三炷香都点着了。"));
                    break;
                case "A3":
                    Subtitle("王砚", "列祖在上：二十六世孙王砚，回来了。", 4f);
                    ActorPlay(elder, "A4E_PointHide", 0f);
                    break;
                case "A4":
                    if (book != null) CarryBook();
                    break;
                case "A5":
                    PutBook(N("ANCHOR_A4_Desk"));
                    {
                        var loose = N("A4_Book/Page_Loose_01");
                        if (loose != null) Tween.Move(loose, loose.position + (book != null ? -book.forward : Vector3.forward) * 0.16f, 0.5f, 1.2f);
                    }
                    break;
                case "A6":
                    ShowPage("T_A4_Preface_D", "重修英桥王氏族谱序：修过四次，间有缺叶", 8f);
                    ActorPlay(elder, "A4E_FlipLedger", 2f);
                    break;
                case "B2":
                    ShowPage("T_A4_FatherPage_D", "行传 · 世清：新墨浮在纸面，旧字在底下", 8f);
                    Subtitle("王砚", "这墨还亮着……是后来涂上去的。", 4f);
                    break;
                case "B4":
                    {
                        var board = N("A4_PressBoard");
                        if (board != null && book != null) Tween.Move(board, book.position + Vector3.up * 0.046f, 0.7f, 0.4f);
                        break;
                    }
                case "B6":
                    {
                        var slip = N("A4_Book/Title_Slip");
                        if (slip != null)
                        {
                            Vector3 s = slip.localScale;
                            slip.localScale = s * 0.01f;
                            Tween.Scale(slip, s, 0.8f, 0.6f);
                            PlayVfx("PF_VFX_A4_InkBleed", slip.position + Vector3.up * 0.002f);
                        }
                        ShowPage("T_A4_TitleSlip_D", "题签：英桥王氏族谱", 5f);
                        break;
                    }
                case "B7":
                    ShowPage("T_A4_SealMark_D", "宗族印盖在骑缝，不盖在名字上", 5f);
                    Tween.After(1.5f, () => { if (book != null) CarryBook(); });
                    // 族老先去后堂等
                    PlaceActor(elder, N("A4_ElderRear"), "WatchLoop");
                    break;
                case "C1":
                    {
                        var lid = N("A4_Bundle/Lid");
                        var slot = N("A4_Bundle/ANCHOR_Book");
                        if (lid != null)
                        {
                            Quaternion closed = lid.rotation;
                            Quaternion open = Quaternion.AngleAxis(-105f, lid.right) * closed;
                            // 盖子要往后翻（离开站位一侧）
                            Vector3 c0 = lid.GetComponent<Renderer>() != null ? lid.GetComponent<Renderer>().bounds.center : lid.position;
                            Vector3 c1 = lid.position + open * Quaternion.Inverse(closed) * (c0 - lid.position);
                            var use = it.stand != null ? it.stand.position : player.transform.position;
                            if (Vector3.Distance(c1, use) < Vector3.Distance(c0, use)) open = Quaternion.AngleAxis(105f, lid.right) * closed;
                            Tween.Rotate(lid, open, 0.5f, 0.2f);
                            if (book != null && slot != null)
                                Tween.After(0.8f, () => { book.SetParent(null, true); Tween.MoveRotate(book, slot.position, slot.rotation, 0.6f, 0f, () => book.SetParent(Bundle, true)); });
                            Tween.Rotate(lid, closed, 0.5f, 1.8f);
                        }
                        break;
                    }
                case "C2":
                    {
                        Show("A4_Bundle/Cloth", false);
                        foreach (var n in new[] { "A4_Bundle/Cloth_Wrapped", "A4_Bundle/Tie" })
                        {
                            var t = N(n);
                            if (t == null) continue;
                            t.gameObject.SetActive(true);
                            Vector3 s = t.localScale;
                            t.localScale = new Vector3(s.x * 1.6f, s.y * 0.1f, s.z * 1.6f);
                            Tween.Scale(t, s, 0.9f, 0.5f);
                        }
                        break;
                    }
                case "C3":
                    choosingHide = true;
                    ActorPlay(elder, "A4E_PointHide", 0f);
                    SetCursor(false);
                    break;
                case "G1":
                    LightsOut();
                    PlaceActor(elder, N("ANCHOR_A4_HideBreath"), "A4C_HideLoop");
                    break;
                case "G2":
                    stage = SearchStage.AwaitAnswer;
                    searchTimer = 30f;
                    SpawnSearchers();
                    Subtitle("门外", "砰、砰——开门！搜查！", 4f);
                    break;
                case "G3":
                    Subtitle("王砚", "来了——祠堂守夜的。门，这就开。", 4f);
                    SearchEnter();
                    break;
                case "G4":
                    {
                        var basket = N("INT_Basket");
                        if (basket != null)
                            Tween.Rotate(basket, Quaternion.AngleAxis(-80f, Vector3.forward) * basket.rotation, 0.35f, 0.3f,
                                () => PlayVfx("PF_VFX_A4_PaperDust", basket.position + Vector3.up * 0.2f));
                        Subtitle("族老", "（偏厅里，一只猫窜了出去——）", 3f);
                        SearchDistracted();
                        break;
                    }
                case "T1":
                    DoTransfer();
                    break;
                case "G5":
                    PlayVfx("PF_VFX_A4_PaperDust", it.transform.position);
                    stage = SearchStage.Done;
                    Tween.After(1.5f, StartRuin);
                    break;
                case "H5":
                    Act4State.letterRead = true;
                    Show("INT_Letter", false);
                    ShowPage("T_A4_Letter_D", "父世清手书：「父此去，非避禍，亦非事敵……譜在則家在」", 12f);
                    Subtitle("王砚", "……爹不是逃兵。名字是他自己让涂的。", 5f);
                    break;
                case "H4":
                    Act4State.photoFound = true;
                    break;
                case "H6":
                    FinishRuin();
                    break;
                default:
                    if (it.id.StartsWith("H2_")) PickPage(it);
                    break;
            }
            AdvanceFlow(it);
        }

        /// <summary>阶段推进：核心工序做完 → 选藏点；藏点线做完 → 搜祠；回看完 → 4/29 废墟；收匣 → 结局。</summary>
        void AdvanceFlow(Act4Interactable it)
        {
            if (Phase == Act4Phase.Hide && chosen != null && it.route == chosen.route && NextInList(Act4Content.Routes[chosen.route]) == "")
                Tween.After(2.5f, StartSearch);
        }

        // ============================================================ C3 选藏点
        public void ChooseHide(string route)
        {
            if (Phase != Act4Phase.Prep || !Act4State.Done("C3")) return;
            choosingHide = false;
            SetCursor(true);
            chosen = hides != null ? hides.FirstOrDefault(h => h != null && h.route == route) : null;
            Act4State.hidingPlace = route;
            Act4State.pagesLost = Act4Content.RouteLoss[route];
            Act4State.phase = Act4Phase.Hide;
            Act4State.Log("选藏点：" + Act4State.RouteName(route));
            if (chosen != null) chosen.OnChosen();
            CarryBundle();
            Subtitle("族老", route == "wall" ? "后堂西墙，墙里有墙。抽砖有声，手要轻。"
                         : route == "well" ? "沉井保得住人，保不住纸。桶要挂在水面上。"
                         : "匾后最险，也最省页——日本人个子高，会抬头。", 5f);
        }

        // ============================================================ 搜祠
        void StartSearch()
        {
            if (Phase != Act4Phase.Hide) return;
            Act4State.phase = Act4Phase.Search;
            stage = SearchStage.Waiting;
            SetLighting("night");
            if (player != null) player.Release();
            Show("A4_Lamp_Elder", true);
            var warmer = elder != null ? Act4Util.FindDeep(elder.transform, "Prop_HandWarmer") : null;
            if (warmer != null) warmer.gameObject.SetActive(false);
            PlaceActor(elder, N("A4_ElderHall"), "A4E_HoldLampLoop");
            var g5 = Point("G5");
            if (g5 != null && chosen != null) g5.transform.position = chosen.CheckPosition;
            Subtitle("旁白", "入夜。巷口传来皮靴声——他们今晚就来。", 5f);
        }

        void UpdateSearchTimer(float dt)
        {
            if (Phase != Act4Phase.Search) return;
            if (stage != SearchStage.AwaitAnswer && stage != SearchStage.AwaitDistract) return;
            searchTimer -= dt;
            if (searchTimer <= 0f) FailSearch();
        }

        /// <summary>探针用：让搜祠计时立刻到点（应答 / 引开没来得及）。</summary>
        public void DebugExpireSearch()
        {
            if (stage == SearchStage.AwaitAnswer || stage == SearchStage.AwaitDistract) FailSearch();
        }

        void SpawnSearchers()
        {
            var door = N("ANCHOR_A4_SearchDoor");
            Vector3 c = door != null ? door.position : new Vector3(0, 0, 18.8f);
            PlaceActorAt(officer, c + new Vector3(0f, 0f, 0.9f), 180f, "");
            PlaceActorAt(searcherA, c + new Vector3(0.7f, 0f, 0.2f), 180f, "A4J_FlashSweepLoop");
            PlaceActorAt(searcherB, c + new Vector3(-0.7f, 0f, 0.2f), 180f, "");
            if (flashFxA == null && flashA != null) flashFxA = PlayVfx("PF_VFX_A4_Flashlight", flashA.position, false, flashA);
        }

        void SearchEnter()
        {
            stage = SearchStage.Entering;
            DoorTo(-90f, 90f, 0.5f, 0.3f);
            var bar = N("INT_DoorBar"); var stored = N("ANCHOR_A4_DoorBar_Stored");
            if (bar != null && stored != null) Tween.MoveRotate(bar, new Vector3(stored.position.x, 0.05f, stored.position.z - 0.3f), Quaternion.Euler(0, 0, 0), 0.4f, 0.3f);
            ActorPlay(searcherB, "A4J_EnterDoor", 1.7f);
            var yard = N("ANCHOR_A4_Searcher_Yard"); var oy = N("ANCHOR_A4_Officer_Yard");
            Walk(searcherA, new[] { new Vector3(0.6f, 0f, 14f), yard != null ? yard.position : new Vector3(3, 0, 5) }, 1.6f, null, 0.6f);
            Walk(searcherB, new[] { new Vector3(-0.6f, 0f, 14f), new Vector3(-3f, 0f, 6f) }, 1.6f, null, 1.8f);
            Walk(officer, new[] { oy != null ? oy.position : new Vector3(0, 0, 9.6f) }, 1.4f, () =>
            {
                Subtitle("军官", "……我喜爱中国文化。谱，在哪里？", 5f);
                stage = SearchStage.AwaitDistract;
                searchTimer = 30f;
            }, 1.0f);
        }

        void SearchDistracted()
        {
            stage = SearchStage.Leaving;
            Act4State.searchResult = "success";
            Vector3 deskA = new Vector3(7.9f, 0.35f, -4.2f), deskB = new Vector3(7.9f, 0.35f, -5.8f);
            var desk = N("ANCHOR_A4_Desk");
            if (desk != null) { deskA = desk.position + new Vector3(-1.1f, -0.8f, 0.9f); deskB = desk.position + new Vector3(-1.1f, -0.8f, -0.8f); }
            Walk(searcherA, new[] { new Vector3(6.6f, 0f, 3.4f), new Vector3(7.9f, 0.35f, 1.0f), deskA }, 2.2f, () => ActorPlay(searcherA, "A4J_FlipTable", 1.5f), 0.4f);
            Walk(searcherB, new[] { new Vector3(6.2f, 0f, 4.4f), new Vector3(7.9f, 0.35f, 1.0f), deskB }, 2.2f, () => ActorPlay(searcherB, "A4J_FlipBook", 2f), 0.6f);
            Tween.After(9f, () =>
            {
                Subtitle("军官", "……只有猫。走。", 3f);
                if (chosen != null && chosen.route == "plaque") ActorPlay(searcherA, "A4J_LookUpPlaque", 2f);
                LeaveAll(false);
            });
        }

        void FailSearch()
        {
            if (stage != SearchStage.AwaitAnswer && stage != SearchStage.AwaitDistract) return;
            bool inside = stage == SearchStage.AwaitDistract;
            stage = SearchStage.AwaitTransfer;
            Act4State.searchResult = "transfer";
            if (!inside)
            {
                Subtitle("门外", "砰！——门闩被撞断了。", 3f);
                DoorTo(-90f, 90f, 0.3f);
                var bar = N("INT_DoorBar");
                if (bar != null) Tween.Move(bar, bar.position + new Vector3(0f, -1.3f, -0.4f), 0.3f);
            }
            Subtitle("族老", "他们往后堂去了！谱——得挪一挪！", 5f);
            var hideP = chosen != null ? chosen.CheckPosition : Vector3.zero;
            var tp = Point("T1");
            if (tp != null) tp.transform.position = hideP;
            // 日军沿东廊往后堂走（慢）
            Vector3 rear = new Vector3(4.5f, 0.6f, -12.5f);
            Vector3 gateIn = new Vector3(0.5f, 0f, 14.5f), yard = new Vector3(6.5f, 0f, 8f);
            var pa = new List<Vector3>(); var pb = new List<Vector3>();
            if (!inside) { pa.Add(gateIn); pb.Add(gateIn); }
            pa.AddRange(new[] { yard, new Vector3(7.9f, 0.35f, 2f), new Vector3(7.9f, 0.35f, -9.5f), rear });
            pb.AddRange(new[] { yard, new Vector3(7.5f, 0.35f, 2f), new Vector3(7.5f, 0.35f, -9.5f), rear + new Vector3(-1f, 0, 0.6f) });
            Walk(searcherA, pa.ToArray(), 1.0f, null, 0.5f);
            Walk(searcherB, pb.ToArray(), 1.0f, null, 1.0f);
            if (chosen != null && chosen.route == "wall") Tween.After(6f, () => ActorPlay(searcherB, "A4J_ListenWallLoop", 3f));
        }

        void DoTransfer()
        {
            // 提前转移：把谱包从藏点挪到东廊柴堆后（ANCHOR_A4_HideBreath），页损 +1
            Act4State.pagesLost += 1;
            Act4State.Log("提前转移：页损 +1");
            var breath = N("ANCHOR_A4_HideBreath");
            if (Bundle != null && breath != null) DropBundle(breath.position + new Vector3(0.4f, 0.0f, 0.3f), Quaternion.identity, 0.8f, null);
            var g5 = Point("G5");
            if (g5 != null && breath != null) g5.transform.position = breath.position + new Vector3(0.4f, 0.3f, 0.3f);
            stage = SearchStage.Questioned;
            Line("军官", "你，是什么人？", () =>
            Line("王砚", "我是祠堂的人，回来看看。", () =>
            Line("军官", "……祠堂，封起来。", () =>
            {
                Act4State.shrineSealed = true;
                LeaveAll(true);
            })));
        }

        void LeaveAll(bool seal)
        {
            var door = N("ANCHOR_A4_SearchDoor");
            Vector3 c = door != null ? door.position : new Vector3(0, 0, 18.8f);
            Vector3 gateIn = new Vector3(0f, 0f, 15.5f);
            Walk(officer, new[] { gateIn, c + Vector3.forward * 1.5f }, 1.6f, () => Hide(officer), 0.2f);
            Walk(searcherB, new[] { new Vector3(7.6f, 0.35f, 1.0f), new Vector3(1.0f, 0f, 14.5f), c + new Vector3(-0.8f, 0, 0.5f) }, 1.8f, () =>
            {
                if (seal)
                {
                    ActorPlay(searcherB, "A4J_PasteSeal", 1.7f);
                    Tween.After(1.0f, () => Show("A4_SearchSeal", true));
                }
                Tween.After(seal ? 2.2f : 0.3f, () => { ActorPlay(searcherB, "A4J_Leave", 1.6f); Tween.After(1.6f, () => Hide(searcherB)); });
            }, 0.4f);
            Walk(searcherA, new[] { new Vector3(7.9f, 0.35f, 1.0f), new Vector3(-1.0f, 0f, 14.5f), c + new Vector3(0.8f, 0, 0.5f) }, 1.8f, () =>
            {
                ActorPlay(searcherA, "A4J_Leave", 1.6f);
                Tween.After(1.6f, () => Hide(searcherA));
            }, 0.8f);
            Tween.After(seal ? 16f : 12f, () =>
            {
                stage = SearchStage.AwaitCheck;
                Subtitle("族老", seal ? "门上贴了封条……去看看谱。" : "走了。去看看藏点——别留脚印。", 5f);
            });
        }

        void Hide(GameObject a) { if (a != null) a.SetActive(false); }

        // ============================================================ 4/29 破祠
        void StartRuin()
        {
            if (Phase != Act4Phase.Search) return;
            if (Application.isPlaying) Act4Transition.Fade("民国三十年四月二十九日 · 清晨 · 雪", SwapToRuin, 1.6f);
            else SwapToRuin();
        }

        void SwapToRuin()
        {
            if (Phase == Act4Phase.Ruin) return;
            Act4State.phase = Act4Phase.Ruin;
            foreach (var a in new[] { searcherA, searcherB, officer }) Hide(a);
            if (intactRoot != null) intactRoot.SetActive(false);
            if (ruinRoot != null) ruinRoot.SetActive(true);
            SetLighting("snow");
            Show("A4_RuinSeal", Act4State.shrineSealed);
            // 页损：哪几张散页泡烂/烧焦（拾起时只剩残页），颜色压暗
            Act4State.lostPageIds.Clear();
            var lost = new List<int>(Act4Content.RouteLostPages.TryGetValue(Act4State.hidingPlace, out var l) ? l : new int[0]);
            if (Act4State.searchResult == "transfer") lost.Add(Act4Content.TransferLostPage);
            foreach (int n in lost)
            {
                var pg = N("A4_Pages/Page_" + n.ToString("00"));
                if (pg == null) continue;
                Act4State.lostPageIds.Add(pg.name);
                var mpb = new MaterialPropertyBlock();
                foreach (var r in pg.GetComponentsInChildren<Renderer>(true))
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", Act4State.hidingPlace == "well" ? new Color(0.45f, 0.42f, 0.36f) : new Color(0.32f, 0.27f, 0.22f));
                    r.SetPropertyBlock(mpb);
                }
            }
            if (player != null && ruinStart != null)
            {
                if (player.Scripted) player.SetScripted(false);
                player.Teleport(ruinStart.position, ruinStart.eulerAngles.y);
            }
            if (Bundle != null) Bundle.gameObject.SetActive(false);
            PlaceActor(elder, N("A4_ElderRuin"), "A4C_CryLoop");
            var warmer = elder != null ? Act4Util.FindDeep(elder.transform, "Prop_HandWarmer") : null;
            if (warmer != null) warmer.gameObject.SetActive(true);
            Show("A4_Lamp_Elder", false);
            Subtitle("族老", "谱匣被翻出来了……匣是空的。纸，都在瓦底下。", 6f);
        }

        void PickPage(Act4Interactable it)
        {
            var pg = it.look;
            pagesPicked++;
            Act4State.pagesFound = pagesPicked;
            bool lost = pg != null && Act4State.lostPageIds.Contains(pg.name);
            if (pg != null)
            {
                pickedPages.Add(pg);
                Vector3 to = player != null && player.carry != null ? player.carry.position : pg.position + Vector3.up;
                Tween.Move(pg, to, 0.5f, 0.6f, () => pg.gameObject.SetActive(false));
            }
            string pid = PageId(pg);
            Toast(lost ? "第 " + pid + " 叶：" + (Act4State.hidingPlace == "well" ? "泡烂了，字洇成一片。" : "烧得只剩一角。") + "（残页）"
                       : "第 " + pid + " 叶，托起来了。");
            if (pagesPicked >= 12)
            {
                Act4State.recoveredPages = 12 - Act4State.lostPageIds.Count;
                Act4State.MarkDone("H2");
                Act4State.Set("a4_pages_found");
                Act4State.Codex("H2 拾页：纸不能捏，要托。");
                Subtitle("王砚", "十二张都在这儿了。能用的，" + Act4State.recoveredPages + " 张。", 4f);
            }
        }

        static string PageId(Transform pg)
        {
            if (pg == null) return "?";
            foreach (Transform c in pg) if (c.name.StartsWith("PAGEID_")) return c.name.Substring(7);
            return pg.name;
        }

        void FinishRuin()
        {
            var cas = N("A4_RuinCase");
            if (cas != null)
            {
                var desk = N("ANCHOR_search_case");
                Tween.MoveRotate(cas, desk != null ? desk.position : cas.position, Quaternion.Euler(0f, cas.eulerAngles.y, 0f), 0.8f, 0.2f);
            }
            foreach (var pg in pickedPages)
            {
                if (pg == null || cas == null) continue;
                var p = pg;
                Tween.Move(p, cas.position + Vector3.up * 0.05f, 0.5f, 1.0f, () => p.gameObject.SetActive(false));
            }
            Act4State.fatherPhoto = Act4State.photoFound;
            Act4State.fatherTruth = Act4State.photoFound && Act4State.letterRead;
            if (Act4State.recoveredPages == 0 && pagesPicked < 12)
                Act4State.recoveredPages = pickedPages.Count(p => !Act4State.lostPageIds.Contains(p.name));
            Act4State.ruinState = Act4State.shrineSealed ? "前堂焚毁、屋顶半塌，祠门有日军封条" : "前堂焚毁、屋顶半塌";
            Act4Handoff.Commit();
            Tween.After(Application.isPlaying ? 3f : 0f, () =>
            {
                Act4State.phase = Act4Phase.Ending;
                SetCursor(false);
            });
        }

        void GoToAct5()
        {
            Act4Handoff.Commit();
            Act4Transition.Enter("Act5_1945", "民国三十四年", "民國三十四年");
        }

        // ============================================================ 谱、谱包、王砚
        void CarryBook()
        {
            if (book == null || player == null || player.carry == null) return;
            book.SetParent(null, true);
            Tween.MoveRotate(book, player.carry.position, player.carry.rotation, 0.5f, 0.5f, () =>
            {
                book.SetParent(player.carry, true);
                book.localPosition = Vector3.zero; book.localRotation = Quaternion.identity;
            });
        }

        void PutBook(Transform at)
        {
            if (book == null || at == null) return;
            book.SetParent(null, true);
            Tween.MoveRotate(book, at.position, Quaternion.Euler(0f, at.eulerAngles.y + 90f, 0f), 0.6f, 0.6f, () => book.SetParent(intactRoot != null ? intactRoot.transform : null, true));
        }

        void CarryBundle()
        {
            if (Bundle == null || player == null || player.carry == null) return;
            Bundle.SetParent(null, true);
            Tween.MoveRotate(Bundle, player.carry.position, player.carry.rotation, 0.5f, 0.3f, () =>
            {
                Bundle.SetParent(player.carry, true);
                Bundle.localPosition = Vector3.zero; Bundle.localRotation = Quaternion.identity;
            });
        }

        /// <summary>谱包离手放到某处（夹墙洞 / 吊桶 / 匾后槽 / 柴堆后）；parent 不为空时挂在它下面（桶下放时跟着走）。</summary>
        public void DropBundle(Vector3 pos, Quaternion rot, float dur, Transform parent)
        {
            if (Bundle == null) return;
            Bundle.SetParent(null, true);
            Tween.MoveRotate(Bundle, pos, rot, dur, 0.4f, () =>
            {
                if (parent != null) Bundle.SetParent(parent, true);
                else if (intactRoot != null) Bundle.SetParent(intactRoot.transform, true);
            });
        }

        public void PlayerGesture(string clip, float seconds)
        {
            if (player != null) player.Gesture(clip, seconds);
        }

        /// <summary>脚本攀爬（梯子 / 井壁）：A4_ClimbLadderLoop 原地循环，根节点每 48 帧（2 秒）移 0.6 m。</summary>
        public void ScriptedClimb(Vector3 from, Vector3 to, bool down, Action done)
        {
            if (player == null) { done?.Invoke(); return; }
            player.SetScripted(true);
            Vector3 d0 = to - from; d0.y = 0f;
            float yaw = d0.sqrMagnitude > 0.001f ? Mathf.Atan2(d0.x, d0.z) * Mathf.Rad2Deg + (down ? 180f : 0f) : player.Yaw;
            player.Teleport(from, yaw);
            player.Hold("A4_ClimbLadderLoop");
            float cycles = Mathf.Max(0.5f, Mathf.Abs(to.y - from.y) / 0.6f);
            Tween.Custom(cycles * 2f, k =>
            {
                if (player != null) player.transform.position = Vector3.Lerp(from, to, k);
            }, 0f, () =>
            {
                if (player != null) player.Release();
                done?.Invoke();
            });
        }

        public void EndScripted(Vector3 standAt)
        {
            if (player == null) return;
            player.SetScripted(false);
            player.Release();
            player.Teleport(standAt, player.Yaw);
        }

        // ============================================================ NPC
        void PlaceActor(GameObject a, Transform at, string ambient)
        {
            if (a == null || at == null) return;
            PlaceActorAt(a, at.position, at.eulerAngles.y, ambient);
        }

        void PlaceActorAt(GameObject a, Vector3 pos, float yaw, string ambient)
        {
            if (a == null) return;
            a.SetActive(true);
            a.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var act = a.GetComponent<Act1ClanActor>();
            if (act != null) { act.ambient = ambient ?? ""; act.Release(); }
        }

        void ActorPlay(GameObject a, string state, float seconds)
        {
            if (a == null || !a.activeInHierarchy) return;
            var act = a.GetComponent<Act1ClanActor>();
            if (act == null) return;
            if (seconds <= 0f) act.PlayFor(state, 2.2f); else act.PlayFor(state, seconds);
        }

        void Walk(GameObject a, Vector3[] path, float speed, Action done, float delay = 0f)
        {
            if (a == null) { done?.Invoke(); return; }
            Tween.After(delay, () =>
            {
                Vector3 prev = a.transform.position;
                float total = 0f;
                foreach (var p in path) { total += Vector3.Distance(prev, p); prev = p; }
                Vector3 start = a.transform.position;
                Tween.Custom(Mathf.Max(0.3f, total / Mathf.Max(0.2f, speed)), k =>
                {
                    float dist = k * total;
                    Vector3 s = start;
                    foreach (var p in path)
                    {
                        float seg = Vector3.Distance(s, p);
                        if (dist <= seg || seg < 1e-4f)
                        {
                            Vector3 pos = seg < 1e-4f ? p : Vector3.Lerp(s, p, dist / seg);
                            a.transform.position = pos;
                            return;
                        }
                        dist -= seg; s = p;
                    }
                    a.transform.position = path[path.Length - 1];
                }, 0f, done);
            });
        }

        void UpdateFlashlights()
        {
            if (flashFxA != null && searcherA != null)
                flashFxA.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(14f, searcherA.transform.eulerAngles.y, 0f) * Vector3.forward);
        }

        // ============================================================ 门、灯、光照
        void DoorTo(float yawL, float yawR, float dur, float delay = 0f)
        {
            var l = N("INT_Door_L"); var r = N("INT_Door_R");
            if (l != null) Tween.Rotate(l, Quaternion.Euler(0f, yawL, 0f), dur, delay);
            if (r != null) Tween.Rotate(r, Quaternion.Euler(0f, yawR, 0f), dur, delay);
        }

        void LightsOut()
        {
            foreach (var n in new[] { "A4_Lamp_Desk", "A4_Lamp_Hall", "A4_Lamp_Elder" })
            {
                var lamp = N(n);
                if (lamp == null) continue;
                Act4Util.SetActive(lamp, "Flame", false);
                foreach (var ps in lamp.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                foreach (var lt in lamp.GetComponentsInChildren<Light>(true)) lt.enabled = false;
            }
            SetLighting("dark");
        }

        public void SetLighting(string mode)
        {
            Color amb; float sunI; Color sunC; float hall;
            switch (mode)
            {
                case "night": amb = new Color(0.24f, 0.25f, 0.3f); sunI = 0.12f; sunC = new Color(0.55f, 0.6f, 0.75f); hall = 1.0f; break;
                case "dark": amb = new Color(0.14f, 0.15f, 0.19f); sunI = 0.08f; sunC = new Color(0.5f, 0.55f, 0.7f); hall = 0f; break;
                case "snow": amb = new Color(0.5f, 0.52f, 0.55f); sunI = 0.9f; sunC = new Color(0.86f, 0.89f, 0.95f); hall = 0f; break;
                default: amb = new Color(0.52f, 0.52f, 0.53f); sunI = 0.6f; sunC = new Color(0.8f, 0.82f, 0.84f); hall = 1f; break;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = amb;
            DynamicGI.UpdateEnvironment();
            if (sun != null) { sun.intensity = sunI; sun.color = sunC; }
            if (hallLights != null) foreach (var l in hallLights) if (l != null) { l.enabled = hall > 0f; }
            if (ruinLights != null) foreach (var l in ruinLights) if (l != null) l.enabled = mode == "snow";
        }

        void SetTopDown(bool on)
        {
            if (player == null) return;
            player.topDown = on;
            foreach (var root in new[] { intactRoot, ruinRoot })
                if (root != null)
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name.StartsWith("ROOF_")) t.gameObject.SetActive(!on);
        }

        // ============================================================ 特效、查找
        public GameObject PlayVfx(string name, Vector3 pos, bool oneShot = true, Transform parent = null)
        {
            if (vfxPrefabs == null) return null;
            var prefab = vfxPrefabs.FirstOrDefault(v => v != null && v.name == name);
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, prefab.transform.rotation, parent);
            if (parent != null) go.transform.localPosition = parent.InverseTransformPoint(pos);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Play();
            if (oneShot && Application.isPlaying) Destroy(go, 8f);
            return go;
        }

        /// <summary>按名字找场景物件：「A/B」= 在 A 物体下找 B；先找完整祠，再找破祠，再找 A4_Systems。</summary>
        public Transform N(string path)
        {
            if (named.TryGetValue(path, out var t) && t != null) return t;
            t = null;
            string[] parts = path.Split('/');
            foreach (var root in new[] { intactRoot, ruinRoot, gameObject })
            {
                if (root == null) continue;
                Transform r = root.transform;
                foreach (var p in parts) { r = Act4Util.FindDeep(r, p); if (r == null) break; }
                if (r != null) { t = r; break; }
            }
            named[path] = t;
            return t;
        }

        void Show(string path, bool on)
        {
            var t = N(path);
            if (t != null) t.gameObject.SetActive(on);
        }

        public Act4Interactable Point(string id) => byId.TryGetValue(id, out var p) ? p : null;

        // ============================================================ 对白 / 字幕
        void Line(string who, string text, Action next)
        {
            speaker = who; line = text; afterLine = next; dialogueActive = true;
        }

        public void Advance()
        {
            if (!dialogueActive) return;
            dialogueActive = false;
            var cb = afterLine; afterLine = null;
            cb?.Invoke();
        }

        /// <summary>探针：把所有阻塞对白和补间一口气走完。</summary>
        public void Pump()
        {
            for (int i = 0; i < 50; i++)
            {
                Tween.SnapAll();
                if (dialogueActive) { Advance(); continue; }
                if (Tween.Count == 0) break;
            }
        }

        public bool DialogueActive => dialogueActive;
        public bool ChoosingHide => choosingHide;

        void Subtitle(string who, string text, float seconds)
        {
            subSpeaker = who; subText = text; subUntil = Time.time + seconds;
        }

        void Toast(string text)
        {
            toast = text; toastUntil = Time.time + 4.5f;
        }

        void ShowPage(string tex, string caption, float seconds)
        {
            pageShown = pageTextures != null ? pageTextures.FirstOrDefault(p => p != null && p.name == tex) : null;
            pageCaption = caption;
            pageUntil = Time.time + seconds;
        }

        void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ============================================================ IMGUI（UI_A4_* 占位）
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
            if (Phase == Act4Phase.Ending) { DrawEnding(); return; }
            DrawObjective();
            if (dialogueActive) DrawDialogue();
            else if (choosingHide) DrawHideChoice();
            else DrawPrompt();
            DrawSubtitle();
            DrawPage();
            if (showCodex) DrawCodex();
        }

        string ObjectiveText()
        {
            switch (Phase)
            {
                case Act4Phase.Intro: return "1941 · 四月二十八日 · 雨";
                case Act4Phase.Prep:
                    {
                        var next = NextCore();
                        var d = Act4Content.Get(next);
                        return "下一步：" + (d != null ? d.label : "—");
                    }
                case Act4Phase.Hide:
                    {
                        var next = chosen != null ? NextInList(Act4Content.Routes[chosen.route]) : "";
                        var d = Act4Content.Get(next);
                        return "藏谱 · " + Act4State.RouteName(Act4State.hidingPlace) + "：" + (d != null ? d.label : "—");
                    }
                case Act4Phase.Search:
                    switch (stage)
                    {
                        case SearchStage.Waiting: return Act4State.Done("G1") ? "掩门（门厅）" : "熄灯（正厅香案）";
                        case SearchStage.AwaitAnswer: return "隔门应答（门厅）：按住 E，声音要稳";
                        case SearchStage.Entering: return "日军进门了——别出声";
                        case SearchStage.AwaitDistract: return "引开：碰倒天井东侧的竹筐";
                        case SearchStage.Leaving: return "等他们走";
                        case SearchStage.AwaitTransfer: return "提前转移：把谱从藏点挪走！";
                        case SearchStage.Questioned: return "被盘问";
                        case SearchStage.AwaitCheck: return "回看藏点：抹掉脚印和新灰";
                        default: return "";
                    }
                case Act4Phase.Ruin:
                    if (!Act4State.Done("H1")) return "翻瓦：先清危险，再找纸（月台）";
                    if (!Act4State.Done("H2")) return "拾页：散页 " + pagesPicked + " / 12（看高亮的纸色圆环）";
                    if (!Act4State.Done("H3")) return "辨页：到后堂长案拼页";
                    return "收匣：残谱入匣、告祖（正厅空谱匣）" + (Act4State.photoFound ? "" : " · 谱柜下也许还有东西") + (Act4State.letterRead ? "" : " · 空谱匣下压着什么");
            }
            return "";
        }

        void DrawObjective()
        {
            var r = new Rect(16, 16, 460, 92);
            Panel(r);
            string title = Phase == Act4Phase.Ruin ? "第四幕 · 4 月 29 日 · 废墟寻谱"
                         : Phase == Act4Phase.Search ? "第四幕 · 搜祠"
                         : "第四幕 · 1941 藏谱";
            GUI.Label(new Rect(r.x + 12, r.y + 6, 436, 28), title, titleStyle);
            GUI.Label(new Rect(r.x + 12, r.y + 36, 436, 24), ObjectiveText(), bodyStyle);
            GUI.Label(new Rect(r.x + 12, r.y + 62, 436, 22),
                "互动 " + Act4State.done.Count + " / 40　页损 " + Act4State.pagesLost + "　" + (Act4State.hidingPlace != "" ? "藏点：" + Act4State.RouteName(Act4State.hidingPlace) : ""), smallStyle);
            if (Phase == Act4Phase.Search && (stage == SearchStage.AwaitAnswer || stage == SearchStage.AwaitDistract))
            {
                var b = new Rect(16, 114, 460, 30);
                Panel(b);
                GUI.Label(new Rect(b.x + 12, b.y + 4, 220, 22), stage == SearchStage.AwaitAnswer ? "门外在等回话" : "手电在天井里扫", smallStyle);
                GUI.color = new Color(0.77f, 0.33f, 0.18f);
                GUI.DrawTexture(new Rect(b.x + 200, b.y + 12, 240f * Mathf.Clamp01(searchTimer / 30f), 6), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        void DrawPrompt()
        {
            var c = holdingIt != null ? holdingIt : current;
            if (c == null && secondary == null) return;
            var r = new Rect(Screen.width / 2f - 260f, Screen.height - 150f, 520f, 96f);
            Panel(r);
            if (c != null)
            {
                GUI.Label(new Rect(r.x + 14, r.y + 6, 492, 26), c.id + "  " + c.label + (c.optional ? "（可选）" : ""), titleStyle);
                GUI.Label(new Rect(r.x + 14, r.y + 36, 492, 22), c.PromptVerb + (secondary != null && secondary != c ? "　　F：" + secondary.label + "（可选）" : ""), bodyStyle);
                GUI.Label(new Rect(r.x + 14, r.y + 60, 492, 22), c.hint, hintStyle);
                float fill = c.mode == Act4InputMode.Hold ? Mathf.Clamp01(c.hold / Mathf.Max(0.05f, c.holdSeconds))
                           : c.mode == Act4InputMode.Sequence ? (float)c.step / Mathf.Max(1, c.steps) : 0f;
                GUI.color = new Color(0.85f, 0.68f, 0.28f);
                GUI.DrawTexture(new Rect(r.x + 14, r.y + 88, 492f * fill, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        void DrawSubtitle()
        {
            if (Time.time < subUntil && !string.IsNullOrEmpty(subText))
            {
                var r = new Rect(Screen.width / 2f - 360f, Screen.height - 220f, 720f, 56f);
                Panel(r, 0.6f);
                GUI.Label(new Rect(r.x + 14, r.y + 6, 692, 46), (string.IsNullOrEmpty(subSpeaker) ? "" : subSpeaker + "：") + subText, bodyStyle);
            }
            if (Time.time < toastUntil && !string.IsNullOrEmpty(toast))
            {
                var r = new Rect(Screen.width - 476f, 16f, 460f, 52f);
                Panel(r, 0.7f);
                GUI.Label(new Rect(r.x + 12, r.y + 6, 436, 42), toast, hintStyle);
            }
        }

        void DrawDialogue()
        {
            var r = new Rect(Screen.width / 2f - 380f, Screen.height - 170f, 760f, 120f);
            Panel(r, 0.9f);
            GUI.Label(new Rect(r.x + 16, r.y + 8, 728, 28), speaker, titleStyle);
            GUI.Label(new Rect(r.x + 16, r.y + 40, 728, 52), line, bodyStyle);
            GUI.Label(new Rect(r.x + 16, r.y + 94, 728, 20), "空格 / E 继续", smallStyle);
        }

        void DrawHideChoice()
        {
            var r = new Rect(Screen.width / 2f - 360f, Screen.height / 2f - 150f, 720f, 300f);
            Panel(r, 0.92f);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 688, 30), "选藏点 · 保纸，还是保人？", titleStyle);
            string[] keys = { "wall", "well", "plaque" };
            string[] desc =
            {
                "夹墙 · 后堂西墙　页损 2　风险：中——抽砖有声，日军会贴墙听。「墙里有墙」",
                "井 · 后天井　页损 4　风险：高——日军会打水，湿气伤纸。「沉井」保得住人，保不住纸",
                "匾后 · 正厅大匾　页损 1　风险：高——要上梯，日军人高会抬头。「匾后有谱」最险也最省页",
            };
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 16, r.y + 52 + i * 76, 688, 66);
                if (GUI.Button(b, "")) ChooseHide(keys[i]);
                GUI.Label(new Rect(b.x + 10, b.y + 6, 668, 56), (i + 1) + "　" + desc[i], bodyStyle);
            }
        }

        void DrawPage()
        {
            if (pageShown == null || Time.time > pageUntil) return;
            float h = Mathf.Min(Screen.height * 0.6f, 520f);
            var r = new Rect(Screen.width - h - 24f, Screen.height * 0.5f - h * 0.5f, h, h + 34f);
            Panel(r, 0.85f);
            GUI.DrawTexture(new Rect(r.x + 6, r.y + 6, h - 12, h - 12), pageShown, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(r.x + 10, r.y + h, h - 20, 30), pageCaption, smallStyle);
        }

        void DrawCodex()
        {
            var r = new Rect(16, 160, 520, Mathf.Min(Screen.height - 200, 40 + 22 * Mathf.Max(1, Act4State.codex.Count)));
            Panel(r, 0.9f);
            GUI.Label(new Rect(r.x + 12, r.y + 6, 496, 26), "文化词条（Tab 关闭）", titleStyle);
            for (int i = 0; i < Act4State.codex.Count; i++)
                GUI.Label(new Rect(r.x + 12, r.y + 36 + i * 22, 496, 22), Act4State.codex[i], smallStyle);
        }

        void DrawEnding()
        {
            var r = new Rect(Screen.width / 2f - 420f, Screen.height / 2f - 230f, 840f, 460f);
            Panel(r, 0.93f);
            string title = Act4State.fatherTruth ? "结局 · 谱残了，但还在" : Act4State.fatherPhoto ? "结局 · 照片还在，真相留给 1945" : "结局 · 谱缺一段";
            GUI.Label(new Rect(r.x + 20, r.y + 12, 800, 30), title, titleStyle);
            string body = Act4State.fatherTruth
                ? "残谱入匣，告祖。父亲的信压在匣底：他不是逃兵，名字是他自己让涂的。\n「他日太平，再为父补一行。」"
                : Act4State.fatherPhoto
                    ? "残谱入匣，告祖。父亲的照片找到了，背面写着「硯兒存念」。\n他去了哪里，要等到 1945 年修谱时才说得清。"
                    : "残谱入匣，告祖。父亲那一行，仍旧是一团墨。\n第五幕修谱时，这一页会空着。";
            GUI.Label(new Rect(r.x + 20, r.y + 50, 800, 70), body, bodyStyle);
            GUI.Label(new Rect(r.x + 20, r.y + 130, 800, 110), Act4State.Summary(), smallStyle);
            GUI.Label(new Rect(r.x + 20, r.y + 250, 800, 120),
                "交给第五幕：\n" + Act4Handoff.Describe(), smallStyle);
            GUI.Label(new Rect(r.x + 20, r.y + 420, 800, 24), "按 T 翻到 1945 年那一页（进入第五幕 · 修谱与巡游）· 按 R 重来", smallStyle);
        }
    }
}
