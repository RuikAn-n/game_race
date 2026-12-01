# 第三幕 · 守城

## 当前状态

**W1—W8 八波流程已可玩，并以第二幕已经建成的永昌堡为场景底。**

第三幕不是另建一座城：`Act3SceneBuilder` 打开 `Act2_1560.unity`，保留第二幕的城墙、城门、祖祠、街道、王宅，清除第二幕玩法物件，再在城堡内外加八个战场锚点与第三幕机关。

- 独立源码命名空间：`Rupu.Act3`
- 独立场景：`Assets/第三幕/Scenes/Act3_1560.unity`
- 独立生成器：`Assets/第三幕/Editor/Act3SceneBuilder.cs`
- 独立流程探针：`Assets/第三幕/Editor/Act3FlowProbe.cs`
- 独立启动入口：`Assets/第三幕/Editor/Act3Launch.cs`
- 与第一/二幕的桥：`Act3Legacy` / `Act3Handoff` / `Act3Bridge`
- 第二幕→第三幕适配器：`Assets/第三幕/Bridge/Act2ToAct3Legacy.cs`
- 第二幕可选设施：`Assets/第二幕/Scripts/Act2Facility.cs`

> 这是“可玩八波流程”，不是最终美术版：场景复用第二幕灰盒，UI 仍为 IMGUI，敌人/Boss 是轻量战斗 AI。

## 第二幕设施与数据交接

第二幕可在四个实体点选择建设第三幕设施（一次性、有资源代价）：

| 设施 | 代价 | 第三幕效果 |
|---|---|---|
| 箭楼 | 银 150 / 木 1 | 初始箭 +4 |
| 油坊 | 银 150 / 木 1 | 初始火油 +2 |
| 粮仓 | 银 200 / 石 1 | 初始粮 +2 |
| 旗台 | 银 150 / 木 1 | 族望 +1 |

第二幕结尾按 **T** 调用 `Act2ToAct3Legacy`，把墙线、敌台、水门、族约、名录、殉难、设施全部喂给第三幕。第三幕核心仍然只认 `Act3Legacy`。


## 八波

| 波 | 日期 | 战场 | 核心动作 |
|---|---|---|---|
| W1 | 六月初一 | 东门城墙 | 城墙上炮战：炮/箭/油打墙外火船，炮响后倭寇翻墙，拔枪刀战 |
| W2 | 六月初二 | 东水门 | 转水轮，开/闭水门 |
| W3 | 六月初三 | 北门 | 推云梯、落门闩 |
| W4 | 六月初四 | 东墙火段 | 灭三处火，击退赤焰 |
| W5 | 六月初五 | 祖祠 | 三处取证，愧顽簿指认 |
| W6 | 六月初六 | 粮仓/水田 | 抢粮、灭火、分粮 |
| W7 | 六月初七 | 三处节点 | 东门/北门/缺口三线守城 |
| W8 | 六月初八 | 环海楼/瓮城 | 火炮三步，击倒鬼倭 |

每波固定：

```text
波次卡
→ 军议两问
→ 战场动作（机关 + 清敌）
→ 战中指挥三选一
→ 战后六选二整备
→ 记一个名字
→ 下一波
```

W5 额外有愧顽簿三选一；W6 额外有留种/军粮/均分；W8 有环海楼火炮与鬼倭。

### W1 的城墙与刀战引导

W1 玩家站在第二幕已经建好的东墙走道上，墙外是火船和倭寇：

1. 先用火炮三步、Q 箭雨、F 火油清墙外目标；
2. 炮响后，只留一个倭寇翻上城墙；
3. 这时才进入刀战教学：左键刺 / 右键挡 / 空格闪。

后续刀战波次在波次卡上明确标出：

- W2 水门刀战
- W3 北门城头刀战
- W5 祠堂刀战
- W6 粮仓刀战
- W7 三线刀战
- W8 环海楼 Boss 刀战


## 战斗与资源

- 左键：三段枪招（刺 / 扫 / 重劈），第三段伤害更高；
- 右键：格挡，减伤 70%；
- 空格：闪避；
- **Q 箭雨**：消耗 2 捆箭，全屏敌人受伤；
- **F 火油**：消耗 1 坛火油，近身火场。
- 箭、火油、粮、石、银、盐现在都有实际来源和消耗，不再只是 HUD 数字。

W5 愧顽簿会显示三条证据：
- 盐场账（第二幕煮过盐才有）；
- 名录/门籍（第二幕记名越多越硬）；
- 腰牌/血布（阿贵，证据最弱）。

指认结果按证据链判定，不再是毫无理由的三选一。


## 操作

| 键 | 功能 |
|---|---|
| WASD | 移动 |
| 鼠标 | 视角 |
| E | 机关互动：火炮/水轮/云梯/灭火/取证/粮仓/节点/齐射 |
| 左键 | 出枪 |
| 空格 | 闪避 / 推进对白 / 开始军议 |
| R | 结束后重开八波 |

## 文件结构

```text
Assets/第三幕/
  Scenes/Act3_1560.unity
  Scripts/
    Act3Legacy.cs        # 上一幕→第三幕的数据契约
    Act3Bridge.cs        # 第一/二幕接入入口
    Act3State.cs         # 四状态/六资源/八波 flag
    Act3Player.cs        # 移动/镜头/受击/闪避
    Act3Enemy.cs         # 倭寇/Boss 轻量战斗单位
    Act3Interactable.cs  # 八波机关互动
    Act3Director.cs      # 八波状态机/军议/指挥/整备/记谱
  Editor/
    Act3SceneBuilder.cs  # 压缩城 + 八个战场锚点
    Act3Launch.cs        # 打开并 Play
    Act3FlowProbe.cs     # W1—W8 状态机自检
  Docs/
    第三幕_守城_策划案_v1.md
    第三幕_建模清单.md
    第三幕_库内建模盘点.md
```

## 重新生成/启动

```powershell
Tuanjie.exe -batchmode -nographics -projectPath "D:\太平日月\太平守望" `
  -executeMethod Rupu.EditorTools.Act3SceneBuilder.Create -quit `
  -logFile D:\太平日月\act3_campaign_build.log

Tuanjie.exe -batchmode -nographics -projectPath "D:\太平日月\太平守望" `
  -executeMethod Rupu.EditorTools.Act3FlowProbe.ProbeCLI `
  -logFile D:\太平日月\act3_campaign_flow.log
```

## 与第一/二幕串联

第三幕只认：

```csharp
Act3Legacy
```

第二幕结尾只需要构造：

```csharp
Act3Bridge.EnterWith(new Act3Legacy
{
    defense = 5,
    morale = 4,
    genealogy = 7,
    wallRiver = true,
    towerEast = true,
    watergateOpen = true,
    rosterChoice = "Full",
    martyrChoice = "Follow"
});
```

或者实现 `IAct3LegacySource`：

```csharp
public class Act2ToAct3Legacy : IAct3LegacySource
{
    public Act3Legacy BuildLegacy()
    {
        return new Act3Legacy { /* 从 Act2State 读取 */ };
    }
}

Act3Bridge.EnterFrom(new Act2ToAct3Legacy());
```

## 当前限制

- 场景是压缩城灰盒，未放 `ENV_A3_*` 专用 overlay；
- 玩家仍借用 A2 枪动作，未做 16 个 `A3_*` 动作；
- 敌人/Boss 用轻量追击 AI，不是正式战斗 AI；
- UI 是 IMGUI，不是 `UI_A3_*` 美术；
- 记谱当前每波 1 个名字，共 8 行；策划案的 30 名字/22 来源仍是后续扩展；
- 愧顽簿、名墙、信号旗等 P0 专用模型仍未建。

## 下一步

1. 先实际从 W1 玩到 W8，检查每波传送点、机关位置和敌人路线；
2. 补 `A3_*` 玩家动作和 W1/W4/W8 场景 overlay；
3. W5/W6 的愧顽簿、粮斗、名墙做成专用模型；
4. 用 `Act3Bridge` 接第二幕结尾，串成完整流程。
