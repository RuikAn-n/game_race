# 第四幕 · 1941 藏谱

## 当前状态

**40 个互动点、三条藏点线、搜祠成败分支、4/29 废墟寻谱和结局都能玩通，并且已经接到第三幕结尾（按 T 进入）。**

第四幕没有另建一座祠堂：`Act4SceneBuilder` 新建一个场景，祠堂原点就是世界原点。场景里放第一幕同模的 `BLD_INT_AncestralHall`，叠上 `ENV_A4_HallSet` 陈设和三个藏点 `ENV_Hide_Wall / Well / Plaque`，再在同一原点放 1941 冬的破祠 `ENV_Shrine_Ruin_1941`。完整祠和破祠由两个根物体切换，第四幕内部不做第二次场景加载。所有位置都来自 `Data/act4_anchors.json`，不手写坐标。

- 命名空间：`Rupu.Act4`（编辑器部分是 `Rupu.EditorTools`）
- 场景：`Assets/第四幕/Scenes/Act4_1941.unity`（Build Settings 里排在 Act3_1560 后面）
- 生成器：`Assets/第四幕/Editor/Act4SceneBuilder.cs`
- 流程探针：`Assets/第四幕/Editor/Act4FlowProbe.cs`，跑四条路线，加可走性网格检查
- Play 冒烟：`Assets/第四幕/Editor/Act4PlaySmoke.cs`，真正进 Play 模式，走转场，跑完匾后线
- 启动入口：`Assets/第四幕/Editor/Act4Launch.cs`
- 和第三、五幕的交接：`Act4Handoff`（静态）、`Act4Transition`（谱页 match cut + 异步加载）

> 这是可玩的流程版本，不是最终美术版。UI 用 IMGUI 占位，没有音频，人物走位是直线补间。

## 流程

```text
Intro   王砚跪在祠堂里（第三幕结局的最后一笔墨还没干）
Prep    A1 净手 → A2 点香 → A3 告祖 → A4 请谱 → A5 展谱 →（A6 读谱序）→ B1 验页 →（B2 辨墨）
        → B3 补纸 → B4 压平 → B5 缝线 → B6 题签 → B7 钤印 → C1 装匣 → C2 包油布 → C3 选藏点
Hide    夹墙 D1—D4（页损 2）/ 井 E1—E5（页损 4）/ 匾后 F1—F4（页损 1）
Search  G1 熄灯 → G2 掩门 → G3 应答 → G4 引开 → G5 回看
        应答或引开超时 → T1 提前转移（页损 +1）→ 被盘问 → 封条
Ruin    4/29 雪：H1 翻瓦 → H2 拾 12 页 → H3 辨页 →（H4 照片 / H5 信）→ H6 收匣
Ending  三种结局卡 + 交接；按 T 翻到 1945（进入第五幕 Act5_1945），按 R 重来
```

## 操作

| 键 | 功能 |
|---|---|
| WASD / 鼠标 | 移动 / 转镜头 |
| E | 互动：按一下、按住（有进度条）或连按（显示 n/步数） |
| F | 可选的细看（A6 读谱序、B2 辨墨） |
| 1 / 2 / 3 | C3 选藏点：夹墙 / 井 / 匾后 |
| 空格 / E | 推进对白 |
| Tab | 文化词条 |
| V | 俯视（隐藏屋顶） |
| T / R | 结局：翻到 1945 / 重来 |

## 文件结构

```text
Assets/第四幕/
  Scenes/Act4_1941.unity
  Resources/A4_PageCard.png      # 转场用的谱页（T_A4_Lineage_D 的 1024 拷贝）
  Scripts/
    Act4State.cs        # 阶段 / flag / 藏点 / 页损 / 搜祠 / 真相
    Act4Handoff.cs      # 第三幕 → 第四幕 → 第五幕 的静态交接
    Act4Content.cs      # 40 个互动点的文字、输入方式、动作；三条线的页损
    Act4Interactable.cs # 互动点数据（E / 按住 E / 连按 E）
    Act4HidePoint.cs    # 藏点基类 + Act4Util
    Act4HideWall.cs / Act4HideWell.cs / Act4HidePlaque.cs
    Act4Director.cs     # 状态机 / 输入 / 实物反馈 / NPC 演出 / IMGUI
    Act4Player.cs       # 第三人称 + 托物 + 脚本攀爬 + 俯视
    Act4Transition.cs   # 谱页 match cut、场景内黑场
    Act4Tween.cs        # 小补间器（探针里用 SnapAll 走完）
  Editor/
    Act4SceneBuilder.cs # 生成场景
    Act4Launch.cs       # 打开并 Play
    Act4FlowProbe.cs    # 四条路线 + 40 点 + 可走性
    Act4PlaySmoke.cs    # Play 模式冒烟
    Act4LayoutProbe.cs  # 锚点对照自检
    Act4Shots.cs        # 截图 → Docs/images/act4/scene_*.jpg
    Act4Anchors.cs      # 读 Data/act4_anchors.json
```

## 重新生成 / 测试

```bash
T=/Applications/Tuanjie/Hub/Editor/2022.3.62t18/Tuanjie.app/Contents/MacOS/Tuanjie; P="$PWD/Project_rupu"
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act4SceneBuilder.CreateCLI -logFile Builds/logs/a4_build.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act4FlowProbe.ProbeCLI    -logFile Builds/logs/a4_probe.log </dev/null
$T -batchmode -nographics       -projectPath "$P" -executeMethod Rupu.EditorTools.Act4PlaySmoke.RunCLI      -logFile Builds/logs/a4_smoke.log </dev/null   # 不加 -quit
```

菜单在「入谱 > 第四幕」下。

## 和第三幕串联

第三幕结局按 **T**，进入 `Act3Director.EnterAct4()`（标了 `// [B] Act4 hook`）：

```csharp
Act4Handoff.FromAct3(Act3State.endingId, Act3State.endingTitle, Act3State.genealogy, Act3State.namesRecorded);
Act4State.Reset();
Act4Transition.Enter(CampaignProgress.Act4Scene);   // "Act4_1941"
```

第五幕只需要读 `Act4Handoff`：`hidingPlace`、`pagesLost`、`fatherTruth`、`fatherPhoto`、`recoveredPages`、`shrineSealed`、`ruinState`。

## 当前限制

- UI 是 IMGUI，不是 `UI_A4_*` 美术；音频没做（动画事件已经通过 `RupuAnimEventRelay` 发出）。
- 回砖（D4）和匾复位（F4）应该倒放动作，现在是正放；放谱、装匣借用 `A4_PressPage`。
- 搜查队走的是直线路点，转弯处可能穿过柱子；族老换站位时是瞬移。
- 破祠资产的碰撞少了正厅地台，现在由生成器补一块 `COL_A4_RuinHallFloor`，建模侧应该补上。
- 详见 `Docs/act4_assets.md` 第 6 节。
