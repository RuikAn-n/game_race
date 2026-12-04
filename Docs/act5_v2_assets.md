# 第五幕 · 1945 巡游版：建模补缺完成情况

依据（已整理进 `Docs/`）：[入谱_第五幕_1945巡游版_策划案_v2.md](入谱_第五幕_1945巡游版_策划案_v2.md)、
[入谱_第五幕_1945巡游版_建模清单_v2.md](入谱_第五幕_1945巡游版_建模清单_v2.md)、
[入谱_前四幕_攻击与过场补做表.md](入谱_前四幕_攻击与过场补做表.md)。

本次只做**建模清单里还缺的模型**，其余（场景迁移 §6、UI §5、音频、团结侧玩法）不在范围内。
原则同 v1（[act5_assets.md](act5_assets.md)）：**先复用，不重画已有的模型**——已有道具原样并入场景组，只做摆放 + 缺的小件。

| 类别 | 数量 | 生成器 / 位置 |
|---|---:|---|
| 路线件 `PROP_A5_*` | 6（新做 4 + 别名 2） | `Tools/blender/rupu_a5_v2.py` → `Assets/Art/Props/` |
| 光复层场景组 `ENV_A5_*` | 10 | 同上 → `Assets/Art/Environments/` |
| 1945 服装人物 | 4 | 同上 → `Assets/Art/Characters/` |
| 文字贴图 `T_A5_*` | 17 | 同上（`T5.Canvas` 排字） |

重新生成：`Blender -b --factory-startup -P Tools/blender/build_yongchang.py -- --force --only <资产名,逗号分隔> --preview Docs/images/act5/preview`。
`rupu_a5_v2` 在 `build_yongchang.py` 里排在 `rupu_a5_text` **之后**导入：并入已有资产时取到的是带文字贴图的配方。

---

## 1. 清单逐项对照

| 清单条目 | 结论 | 说明 |
|---|---|---|
| §2.1 街景 P0 `ENV_A5_*` × 10 | **新做** | 见 §3 |
| §2.2 路线 P0 `RouteMarker / RouteBanner / RoadAltar / ParadeBarrier / WaypointFlag / MapBoard` | **补做** | 见 §2；其中 2 件是已有模型的别名 |
| §2.2 `RiverLantern / SewingBasket / ChildLantern / ReturnBundle / NewTileStack / MourningChair` | v1 已有 | 不重做；其中 4 件已并入下面的场景组 |
| §2.3 道具 P1 × 12 | v1 已有 | 全部在 `Assets/Art/Props/`，不重做 |
| §3.1 `CH_WangYan_1945`、`NPC_WangBingzhi_1945` | v1 已有 | 不重做 |
| §3.1 `NPC_ClanElder`（改冬装 / 夏装） | 冬装 v1 已有（`NPC_ClanElder_Winter`），**夏装新做** | `NPC_ClanElder_Summer` |
| §3.1 `NPC_TownWoman / TownOldMan / ClanBoy`（改 1945 服装） | **新做** | 同脸同高，只换衣服 |
| §3.2 新增 P0 × 8 | v1 已有 | `NPC_A5_*`；清单里 `NPC_A5_Alian` 实际叫 `NPC_A5_Aliang` |
| §4.4 巡游动画 × 12 | **未做**（不在建模范围） | 见 §6 |
| §5 UI / 地图 / 声音、§6 场景迁移 | **未做**（不在建模范围） | — |
| 前四幕补做表 | 可用资产全部已有 | 不需要建模 |

复用清单 §1.1 里有几个名字在仓库里不存在，对应的实际资产（没有重做，这里只是对照）：

| 清单写的 | 实际 |
|---|---|
| `ENV_Town_Kit` / `ENV_Street` | `BLD_ROC_*` 民国街屋 + `ENV_Yongchang_Ground`（总地图，`Data/map/yongchang_layout.json`） |
| `ENV_Ruin` | `ENV_Ruin_A / B / C`（另有 `ENV_A3_*` 战损件） |
| `ENV_Shrine_Kit` / `ENV_Shrine_Altar` | `ENV_A5_ShrineSet`（1945 祠堂陈设） |
| `PROP_Incense` | `PROP_A5_IncenseTray` / `PROP_A5_IncenseBurner` |

---

## 2. 巡游路线件（`PROP_A5_*`）

约定同 v1：1 unit = 1 m，正面 Blender -Y（团结 +Z），原点在地面中心；`ANCHOR_*` 站位，`FX_*` 特效挂点，`NOCOL_*` 不加碰撞，`COL_*` 只做碰撞。
要贴字的面都是 0..1 平面 UV。

| 资产 | 三角面 | 说明 | 预览 |
|---|---:|---|---|
| `PROP_A5_RouteBanner` | 312 | 巡游横幅：两根 3.4 m 竹杆（杆距 4 m、石座，有碰撞），杆顶拉绳；中间挂红布横幅 3.2 × 0.7（上沿中间下垂，写「中元巡境 · 闔境平安」）；两侧斜拉绳 + 地锚。横幅 / 绳 / 地锚不加碰撞。 | [图](images/act5/preview/PROP_A5_RouteBanner.png) |
| `PROP_A5_ParadeBarrier` | 236 | 观礼线，2 m 一段、可首尾相接：三根 1.05 m 竹柱（石座）+ 上下两道下垂麻绳 + 四面红黄三角旗。`COL_Barrier` 碰撞；`ANCHOR_Join_L / R` 是首尾接点，观众站 -Y 一侧。 | [图](images/act5/preview/PROP_A5_ParadeBarrier.png) |
| `PROP_A5_WaypointFlag` | 156 | 六个巡游节点的节点旗：石座 + 2.9 m 竹杆横臂 + 旗面 0.86 × 0.62 + 穗。一面旗配六张贴图 `T_A5_Waypoint_01..06_D`（起駕 / 路祭 / 旗陣 / 龍燈 / 齊鳴 / 收譜），模型默认贴第 1 张，**其余五个节点在团结里换贴图**。`ANCHOR_Use`。 | [图](images/act5/preview/PROP_A5_WaypointFlag.png) |
| `PROP_A5_MapBoard` | 98 | 街口路线图木牌：两根 2.1 m 木柱 + 木牌 1.3 × 0.86（高 1.0—1.86 m）+ 小瓦檐。牌面写标题「中元巡境路線」、一条主街上五个节点（自南向北，旁边注地名）、右侧永昌堡城郭方框和「回祠收譜」。`ANCHOR_Use` 看图站位。 | [图](images/act5/preview/PROP_A5_MapBoard.png) |
| `PROP_A5_RouteMarker` | 81 | **别名**：`PROP_A5_RoadMark`（石墩 + 竹签 +「巡」字三角路旗）原样再导出一份，子物体名不变，贴图另存到本文件夹。清单里的名字和 v1 不同、内容相同。 | [图](images/act5/preview/PROP_A5_RouteMarker.png) |
| `PROP_A5_RoadAltar` | 478 | **别名**：`PROP_A5_StreetAltar`（供桌 +「路祭」桌围 + 香炉蜡烛）原样再导出一份。带 `ANCHOR_Use / Kneel / Bowl / Eulogy`、`FX_Incense / Candle_L / R`。 | [图](images/act5/preview/PROP_A5_RoadAltar.png) |

新增文字贴图：`T_A5_RouteBanner_D`、`T_A5_RouteMap_D`、`T_A5_Waypoint_01..06_D`。

---

## 3. 1945 光复层场景组（`ENV_A5_*`）

做法：**已有道具用 `use(资产名)` 原样并入**（整体挪位 / 转向，网格加前缀），只新做摆放用的小件。
并入的道具用到的贴图另存一份到本组文件夹（FBX 贴图是相对路径，不能指向别的资产文件夹）。
每个 build 函数的 docstring 里逐条列了「复用」和「新做」。

挂点命名：本组自己的挂点名字不变（`ANCHOR_Use` 等）；**并入的道具自带的挂点改名成「原名_来源」**
（如 `ANCHOR_Use_OldSlogan`、`FX_Lantern_RiverLantern_2`），避免重名。

| 资产 | 三角面 | 复用 | 新做 | 挂点 / 碰撞 | 预览 |
|---|---:|---|---|---|---|
| `ENV_A5_PeaceNoticeWall` | 198 | `PROP_A5_OldSlogan`（旧标语被石灰刷掉 +「慶祝光復」红纸） | 告示板 + 光复告示 `T_A5_Surrender_D` + 两张红纸告示 | `ANCHOR_Use_Notice`、`ANCHOR_Use_OldSlogan`；贴墙件 | [图](images/act5/preview/ENV_A5_PeaceNoticeWall.png) |
| `ENV_A5_ReturnQueue` | 2840 | `PROP_A5_ReturnBundle` × 2、`PROP_A5_WaterQueue` | 铺盖卷、两个包袱、竹筐、板凳 | `ANCHOR_Spot_01..05` 排队站位 | [图](images/act5/preview/ENV_A5_ReturnQueue.png) |
| `ENV_A5_MissingWall` | 329 | `PROP_A5_SeekWall`（寻人墙 + 浆糊桶刷子） | 檐下六块寻人木牌 `Tag_01..06`（`T_A5_SeekTag_01..06_D`） | `ANCHOR_Use_SeekWall`；`COL_SeekWall`；贴墙件 | [图](images/act5/preview/ENV_A5_MissingWall.png) |
| `ENV_A5_RepairShop` | 1892 | `PROP_A5_ScaffoldSmall` | 6 × 3.3 m 半截铺面墙（砖下碱、门洞窗洞、封门新板、斜钉窗板、门洞烟熏）、一垛新木板、一堆旧砖 | `COL_Facade`、`COL_Scaffold`；`ANCHOR_Use`、`ANCHOR_Beam_Up / Lift_L / Lift_R` | [图](images/act5/preview/ENV_A5_RepairShop.png) |
| `ENV_A5_SaltShop` | 1470 | `PROP_A5_SaltBasket` | 铺面骨架 + 招牌「鹽」、卸下的门板、柜台 + 秤、三层货架 + 货 | `ANCHOR_Use`、`ANCHOR_Hang_SaltBasket` | [图](images/act5/preview/ENV_A5_SaltShop.png) |
| `ENV_A5_RiceQueue` | 1744 | `PROP_A3_GrainMeasure` | 铺面骨架 + 招牌「米」、货架 + 货、敞口米箱、三只米袋、排队绳 | `ANCHOR_Queue_01..04`、`ANCHOR_Use` | [图](images/act5/preview/ENV_A5_RiceQueue.png) |
| `ENV_A5_PaperShop` | 2306 | `PROP_A5_RiverLantern` × 3、`PROP_A5_ChildLantern` | 竹架 + 四只纸灯笼、纸扎屋、一篮纸元宝 | `FX_Lantern_01..04`；河灯 / 小灯各自的 `ANCHOR_Hold_*`、`FX_*` | [图](images/act5/preview/ENV_A5_PaperShop.png) |
| `ENV_A5_EmptyPost` | 1080 | — | 空岗亭（木墙铁皮顶、门窗洞敞着）、半截沙袋垛 + 散落的沙袋、一卷旧绳、降了旗的 5 m 光旗杆 | `ANCHOR_Use` | [图](images/act5/preview/ENV_A5_EmptyPost.png) |
| `ENV_A5_ShrineRepair` | 2834 | `PROP_A5_ScaffoldSmall`、`PROP_A5_NewTileStack` | 拆下来的发黑旧梁（搁在垫木上，和待上的新梁新旧对照）、地上几片旧瓦 | `COL_Scaffold`、`COL_Tiles`；`ANCHOR_Use` | [图](images/act5/preview/ENV_A5_ShrineRepair.png) |
| `ENV_A5_HuanhaiRepair` | 638 | `PROP_A5_FlagPoleSet`（旗杆斜放在木马上）、`PROP_A5_FlagPatch` | 旗案 + 一叠新旗布 | `COL_FlagBase`；`ANCHOR_Mend` 补旗站位 | [图](images/act5/preview/ENV_A5_HuanhaiRepair.png) |

场景组里**不包含人物**：排队、看告示、补旗的人都由 NPC 挂到 `ANCHOR_*` 上。`ENV_A5_RepairShop` 清单要 3 组，模型只做一份，在团结里摆三次（可换转向）。
三角面都远低于 Environments 40k 上限。

新增文字贴图：`T_A5_Surrender_D`、`T_A5_SeekTag_01..06_D`、`T_A5_ShopSign_Salt_D`、`T_A5_ShopSign_Rice_D`。

---

## 4. 1945 服装人物

用 `rupu_a5_cast._from` 从已有配置派生，同脸同高，只换衣服和发色；骨架、挂点同基础人物（Humanoid + `SOCKET_Hand_R/L / SOCKET_Back`），共用动画直接可用。

| 资产 | 三角面 | 由谁改 | 换了什么 | 预览 |
|---|---:|---|---|---|
| `NPC_TownWoman_1945` | 1140 | `NPC_TownWoman` | 靛蓝布衫 + 深色长裙 + 蓝布包头 | [图](images/act5/preview/NPC_TownWoman_1945.png) |
| `NPC_TownOldMan_1945` | 1112 | `NPC_TownOldMan` | 长衫改浅灰短褂 + 深色裤，裤脚卷到膝盖（小腿露肉），白发白须不变 | [图](images/act5/preview/NPC_TownOldMan_1945.png) |
| `NPC_ClanBoy_1945` | 1052 | `NPC_ClanBoy` | 浅色短褂 + 靛蓝短裤，赤脚 | [图](images/act5/preview/NPC_ClanBoy_1945.png) |
| `NPC_ClanElder_Summer` | 1196 | `NPC_ClanElder` | 灰褐长衫、不罩马褂、留念珠（冬装是 v1 的 `NPC_ClanElder_Winter`） | [图](images/act5/preview/NPC_ClanElder_Summer.png) |

预览图里的白色胶囊是 `ANCHOR_Use` 空物体（站位参考），不是模型的一部分；预览用 Workbench 渲染，不显示贴图。

---

## 5. 团结侧接入要点（给 A）

- FBX、贴图、`.meta` 都已入库；所有新资产登记在 `Data/asset_manifest.csv`。
- 节点旗六张贴图都在 `Assets/Art/Props/PROP_A5_WaypointFlag/`，六个节点各换一张。
- 场景组是「一件模型 + 多个挂点」，按 `ANCHOR_*` 摆 NPC；并入的挂点带 `_来源` 后缀。
- 场景往民国街上的迁移（清单 §6）没有做，`Act5SceneBuilder` 也没有改。

---

## 6. 没做的（需要确认）

| 项 | 状态 | 说明 |
|---|---|---|
| §4.4 巡游动画 × 12 | **未做** | 按名字只有 `A5_RaiseFlag` 已有。其余 11 个库里已有近似的共用动作（见下表），是直接用近似动作还是新做，需要定。 |
| §5 UI / 地图 / 声音 | 未做 | 不在建模范围 |
| §6 场景迁移 | 未做 | `Act5SceneBuilder` 只读 `Data/act5_anchors.json`，新场景组要摆进场景得加锚点和布局，属于团结侧工作 |

| 清单要的 | 库里近似的 |
|---|---|
| `A5_ParadeStop` | 通用 Idle |
| `A5_FlagCarryLoop` | `A5C_HoldFlagLoop`（王砚） |
| `A5_DragonCarryLoop` | `A5C_DragonDanceLoop` |
| `A5_DrumWalkLoop` | `A5C_GongWalkLoop` / `A5C_DrumBeatLoop` |
| `A5_RoadBow` | `A5C_KowtowLoop` |
| `A5_LightLantern` | `A5_LightRiverLantern` |
| `A5_ParadeWalk` / `A5_ElderWalk` / `A5_ChildRun` | 通用 Walk / Run（没有队列和年龄差异） |
| `A5_RefugeeCarry` / `A5_DragonStart` | 没有近似的 |
