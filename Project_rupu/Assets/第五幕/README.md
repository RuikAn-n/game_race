# 第五幕 · 1945 修谱与巡游

## 当前状态

**50 个互动点（修谱 12、路祭 7、旗阵 5、龙灯 6、巡游 4、图鉴 / 结局 2、小人物 14）、三个名字的不同写法、巡游队伍沿主街真走、10 结局都能玩通，
并且已经接到第四幕结尾（按 T 翻到民國三十四年）。**

第五幕不新建一座城：`Act5SceneBuilder` 按 `Data/act5_anchors.json` 把已有的祠堂内景、汤和庙、庙前广场、巡游主街、店铺、城墙和环海楼拼成一个场景，
加上第五幕的新道具和 `ENV_A5_Town`（地面、河道、院墙）。一个场景、四个根（Shrine / Temple / Street / Huanhai）+ Systems，只加载一次。

- 命名空间：`Rupu.Act5`（编辑器部分 `Rupu.EditorTools`）
- 场景：`Assets/第五幕/Scenes/Act5_1945.unity`（Build Settings 里排在 Act4_1941 后面）
- 生成器：`Editor/Act5SceneBuilder.cs`；流程探针：`Editor/Act5FlowProbe.cs`；Play 冒烟：`Editor/Act5PlaySmoke.cs`；截图：`Editor/Act5Shots.cs`
- 交接：`Act5Handoff`（读 `Act4Handoff`，写结局）、`Act5Transition`（复用 `Act4Transition` 的谱页转场）
- 详细说明（资产、50 个点、状态机、结局、探针结果、遗留问题）：`Docs/act5_assets.md`

> 这是可玩的流程版本，不是最终美术版。UI 用 IMGUI 占位，没有音频，人物和巡游走位是直线补间。

## 流程

```text
Intro      民国三十四年八月，中元
Shrine     清晨：A1 开门净手 → A2 取谱匣 → A3 开匣 → A4 验页 → A5 补页压平 → A6 缝线 → A7 题签
           → A8 父亲 → A9 无名义兵 → A10 自己 → A11 钤印写跋 → A12 装匣告祖
Temple     午后：B1 净手 → B2 上香 → B3 三牲 → B4 祭文 → B5 祭无名者 → B6 焚纸放河灯 → B7 锣鼓
Huanhai    黄昏：C1 寻残旗 → C2 补旗 → C3 立杆 → C4 升旗布阵 → C5 旗语鸣号
Street     夜：D1 点灯 → D2 接灯 → D3 拼字 → D4 起龙 → D5 舞龙
Procession E1 起驾（1 随队 / 2 领队）→ E2 随队 → E3 路祭复礼 → D6 收灯
Return     短黑场回祠堂：E4 收谱 →（F1 图鉴）→ F2 结局
G1—G14     小人物互动，F 键，可选
```

## 操作

| 键 | 功能 |
|---|---|
| WASD / 鼠标 | 移动 / 转镜头 |
| E | 互动：按一下、按住（进度条）、连按（n / 步数） |
| F | 小人物互动（可选） |
| 1 / 2 | 起驾：随队 / 领队 |
| Tab | 谱 · 图鉴 |
| V | 俯视 |
| C / R | 结局页：图鉴 / 重来 |
