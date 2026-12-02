# 第四幕 · 1941 藏谱：资产与团结接入

依据：[入谱_第四幕_藏谱_策划案_v1.md](入谱_第四幕_藏谱_策划案_v1.md)（40 个互动点、分支、交接、转场）和 [入谱_第四幕_建模与场景方案_v1.md](入谱_第四幕_建模与场景方案_v1.md)（场景结构、UI/VFX、技术结构、验收）。

这一幕的原则是「先复用，后补件」：祠堂内景 `BLD_INT_AncestralHall`、三处藏点、1941 冬破祠、散页、搜查包都沿用已有资产，只做改造和补件。B 这边做了 16 件新道具、5 处环境改造加 1 套新陈设、4 个冬装人物、35 个动作和 8 个特效。团结侧新建了 `Assets/第四幕/`：一个可玩场景 `Act4_1941.unity`，40 个互动点全部接上，有状态机、转场和流程探针。从第三幕结局按 **T** 可以直接进入第四幕。

| 类别 | 数量 | 生成器 / 位置 |
|---|---:|---|
| 新道具 `PROP_A4_*` | 16 | `Tools/blender/rupu_a4_props.py` → `Assets/Art/Props/` |
| 环境改造 + 新陈设 `ENV_A4_HallSet` | 6 | `Tools/blender/rupu_a4_env.py` → `Assets/Art/Environments/` |
| 文字贴图 `T_A4_*` | 约 30 | `Tools/blender/rupu_a4_text.py` |
| 冬装人物 | 4 | `Tools/blender/rupu_a4_cast.py` → `Assets/Art/Characters/` |
| 动作 `CH_WangYan_1941@A4*` | 35 | 同上，事件写在 `Data/anim_events.json` |
| 特效 `PF_VFX_A4_*` | 8 | `RupuVfx.BuildAct4()` → `Assets/Art/VFX/` |
| 锚点 JSON | 1 | `Data/act4_anchors.json`（`rupu_a4_env.py --anchors` 生成，不要手改） |
| 场景 + 玩法 | 1 场景 / 12 个脚本 | `Project_rupu/Assets/第四幕/` |

**快速运行**：在团结菜单执行「入谱 > 第四幕 > 打开第四幕并开始」。命令行用法见 §4.9。

---

## 1. 新增道具（`PROP_A4_*`）

依据：[`入谱_第四幕_建模与场景方案_v1.md`](入谱_第四幕_建模与场景方案_v1.md) §3（P0 8 件）、§3.1（P1 道具 7 件），以及 §2.2 里的「1941 旧谱版本」。互动编号对应 [`入谱_第四幕_藏谱_策划案_v1.md`](入谱_第四幕_藏谱_策划案_v1.md) 第 4 节。

生成器是 `Tools/blender/rupu_a4_props.py`，材质前缀 `M_A4P_*`。全部是程序化白模，用纯色材质，颜色取自 CLAUDE.md 色板，保持低饱和。§2.1 列出的已有资产（藏点、破祠、散页、搜查工具、文房、宗族印、`PROP_Genealogy_Final` 等）都没有重做。

![第四幕新增道具总览（从左到右、从上到下与下表顺序一致）](images/act4/act4_props.jpg)

**约定**
- 道具原点在底面中心。贴墙或贴门的件（`PROP_A4_HideMarker`、`PROP_A4_SearchSeal`）原点在贴墙面 y=0 的底边中点，几何全部在 -Y 一侧，与 `ENV_Hide_Wall` 的做法一致。
- 子物体原点就是枢轴，物体本身不带旋转：`Lid` 的原点在后沿铰链，`Handle` 在提梁轴，`Flame` 在灯芯顶，手持件在握点。
- `ANCHOR_*` 是站位、手位或放置点，`FX_*` 是特效挂点，`NOCOL_*` 不加碰撞。
- 要贴字或贴图的面使用 0..1 平面 UV，包括封条、题签、照片正反面、粉笔暗记、补纸和浮签。这次只留了 UV，没有生成贴图，文字贴图由 `rupu_a4_text` 另做。

### P0（§3）

| 资产 | 三角面 | 子物体 / 枢轴 | 服务的互动 | 预览 |
|---|---:|---|---|---|
| `PROP_A4_WashBasin` 净手盆 | 592 | `Stand` 四足木盆架，后两足加高做搭巾杆；`Basin` 铜盆，原点在盆底中心，可以端起；`Water` 水面，原点在水面中心，可以隐藏或降低；`Towel` 手巾，原点在搭巾杆上，取下来擦手。`ANCHOR_Use`（盆前 0.55 m）、`ANCHOR_Hands`、`FX_Water` | A1 净手 | [图](images/act4/props/PROP_A4_WashBasin.png) |
| `PROP_A4_ThreadNeedle` 缝谱针线 | 248 | `Tray` 竹针线盘；`Needle` 长针，原点在中心；`Thread` 线板，线头搭向针眼；`Awl` 锥子，原点在柄中；`BoneFolder` 骨刀 | B5 缝线（打孔、穿线、打结） | [图](images/act4/props/PROP_A4_ThreadNeedle.png) |
| `PROP_A4_PaperPatch` 补纸套件 | 428 | `PaperStack` 一叠补纸，顶张错开；`Patch_01..04` 四块撕好的不规则补纸，0..1 UV；`Brush` 浆刷，原点在柄中；`PasteBowl` 青花浆糊碗，里面有浆面。`ANCHOR_Patch` | B3 补纸、B4 前置 | [图](images/act4/props/PROP_A4_PaperPatch.png) |
| `PROP_A4_PressBoard` 压书板 | 116 | `Board` 倒角木压板，原点在板底，盖在谱上；`Weight_L` / `Weight_R` 两块镇石，原点在底面，放在板上；`Ruler` 铜压尺。`ANCHOR_Book` | B4 压平 | [图](images/act4/props/PROP_A4_PressBoard.png) |
| `PROP_A4_OilCloth` 油布 | 422 | `Cloth` 摊开的 0.8 m 方油布，表面微起伏，一角翻起；`Cloth_Wrapped` 包好匣子的状态，按樟木匣外形加布厚，顶面是信封式折角，**与匣共用同一个原点**；`Tie` 十字麻绳加顶结。摊开时显示 `Cloth`，包好后显示 `Cloth_Wrapped` 和 `Tie`。`ANCHOR_Case` | C2 包油布 | [图](images/act4/props/PROP_A4_OilCloth.png) |
| `PROP_A4_CamphorChest` 樟木谱匣 | 516 | 外形 0.34 × 0.26 × 0.12 m，**内腔 0.30 × 0.22 × 0.105 m**。`Chest` 匣身，带铜包角、两侧提环和前锁鼻；`Lid` 盖，原点在后沿铰链轴，绕 X 向后翻开，带铜搭扣；`Pad` 匣底垫纸。`ANCHOR_Book` 放谱位，`ANCHOR_Use` | C1 装匣，D3、E2、F3 放谱，H6 收匣 | [图](images/act4/props/PROP_A4_CamphorChest.png) |
| `PROP_A4_Lamp` 祠堂油灯 | 574 | `Lamp` 锡灯台，由圆座、细柱、铜箍、承油盘、灯盏和灯芯组成，高约 0.3 m；`Flame` 火苗，原点在灯芯顶，缩放或隐藏即熄灯。`FX_Lamp` | 夜搜祠、书案照明，G1 熄灯 | [图](images/act4/props/PROP_A4_Lamp.png) |
| `PROP_A4_SearchSeal` 日军封条 | 48 | 贴门件。`Strip` 是 0.62 × 0.085 m 的纸封条，整条 0..1 UV（u 沿长边，v 沿宽边）；`Stamp` 红方印，0..1 UV，可以单独显隐；`NOCOL_PasteMarks` 是两端的浆痕。`ANCHOR_Use` | 搜祠后封门（G 段结果） | [图](images/act4/props/PROP_A4_SearchSeal.png) |

### P1（§3.1）与 1941 旧谱（§2.2）

| 资产 | 三角面 | 子物体 / 枢轴 | 服务的互动 | 预览 |
|---|---:|---|---|---|
| `PROP_A4_Genealogy_1941` 1941 旧谱 | 492 | 开本 0.26 × 0.18，和 `PROP_Genealogy_Final` 相同，但更厚（0.044），可以放进樟木匣，散页插在书里时也放得下。`Cover` 是褪色靛蓝书衣，前封左下角磨缺，有水渍，书脊两角有褐色包角；`PageBlock` 是发黄的书叶，书口参差；`Title_Slip` 是左上竖题签，0..1 UV，下角撕缺；`Thread` 是四眼线装，书脊在 +X，旧线发黄；`Page_Loose_01..03` 是夹在书里的三张散页，分别从书口、天头、地脚露出，原点在页中心，可以抽出。`ANCHOR_Hold`。**和 1945 新谱的区别**：新谱书衣深靛、题签发白、没有磨损和散页 | A4–A6 请谱、展谱、读谱序，B1–B7 修谱，C1 装匣，H6 收匣 | [图](images/act4/props/PROP_A4_Genealogy_1941.png) |
| `PROP_A4_PhotoEnvelope` 照片纸袋 | 36 | `Envelope` 牛皮纸信封，背面朝上，0..1 UV 写字面，底面 u 镜像；`Flap` 封舌，原点在上沿折线，可以翻开；`Photo` 照片卡，`NOCOL_Photo_Front` 是朝上的正面，`NOCOL_Photo_Back` 是朝下的背面字，各自 0..1 UV，背面翻过来时文字方向正确。`ANCHOR_PhotoSlot` 是信封内的照片位，也可以放第一幕的 `PROP_FatherPhoto` | H4 找照片，H5 读信 | [图](images/act4/props/PROP_A4_PhotoEnvelope.png) |
| `PROP_A4_PageMarker` 验页标记 | 174 | `RedString` 红绳书签，原点在绳头，带穗；`Slip_01..05` 五张浮签纸条，每张 0.02 × 0.1 m，0..1 UV，用来写页码 | B1 验页，H3 辨页 | [图](images/act4/props/PROP_A4_PageMarker.png) |
| `PROP_A4_HideMarker` 藏点暗记 | 274 | 贴墙件。`NOCOL_ChalkMark` 是粉笔画的圈加十字，笔画凸出 0.6 mm，整体 0..1 UV，可以直接换成贴图；`RedKnot` 是墙钉上系的红线结，原点在钉头，两根线头垂下；`Chalk` 是掉在墙脚的一截粉笔。`ANCHOR_Mark` | C3 选藏点，G5 回看藏点 | [图](images/act4/props/PROP_A4_HideMarker.png) |
| `PROP_A4_AshCloth` 扫灰布 / 掸子 | 328 | `DustCloth` 对折的旧布，上层起皱，一角拖地；`Duster` 鸡毛掸子，平放，原点在柄尾握点。`FX_Dust` | D4 抹灰撒灰，F4 扫灰，G5 抹脚印，H4 擦照片 | [图](images/act4/props/PROP_A4_AshCloth.png) |
| `PROP_A4_BrickPile` 五块松砖 | 420 | `Brick_01..05`，每块与 `ENV_Hide_Wall` 里 `Brick_Loose` 的单砖同尺寸（0.312 × 0.12 × 0.072），原点在砖底中心。砖正面（-Y，在墙里时朝外的那面）按「正」字笔顺用粉笔写前 k 笔作编号，第 1 块是「一」，第 5 块是完整的「正」，砖面上还有灰浆残迹。摆法是下三上二，按抽出顺序 | D2 抽松砖（按序抽），D4 封砖（反序回砖） | [图](images/act4/props/PROP_A4_BrickPile.png) |
| `PROP_A4_WaterBucket` 井台吊桶 | 706 | `Bucket` 木吊桶，口径 0.31 m、高 0.3 m，两道铁箍，两侧耳板，桶背有一只铁钩；`Handle` 铁提梁，原点在耳板轴心，绕 X 摆动；`RopeRing` 提梁顶的绳环；`Rope` 绳头，可以沿 Z 拉长接井绳。`ANCHOR_CaseHook` 在桶背铁钩上，用来挂包好油布的谱匣；`ANCHOR_Grab` | E1 取井绳，E2 系桶，E3 放谱，E4 挂暗钩 | [图](images/act4/props/PROP_A4_WaterBucket.png) |
| `PROP_A4_SnowPatch` 破祠雪片 / 灰片 | 228 | `NOCOL_Snow_01` / `NOCOL_Snow_02` 是两片薄雪，中间微隆起；`NOCOL_Ash_01` 是一片冷灰，带焦炭。都不加碰撞，各自原点在底面中心 | H1–H2 废墟寻页（补 `ENV_Shrine_Ruin_1941` 以外的零散处） | [图](images/act4/props/PROP_A4_SnowPatch.png) |

**检查**：16 件资产全部通过 `rupu_pipeline` 规格检查（Props 上限 3k），已导出 FBX 到 `Project_rupu/Assets/Art/Props/<名>/`。最低点都是 z=0，没有警告。尺寸核对：旧谱连同三张散页，最大外沿约 ±0.144 × ±0.10 m，在匣子内腔 ±0.15 × ±0.11 m 以内；书厚加垫纸约 0.047 m，低于内腔高度 0.105 m。

生成与预览命令：

```bash
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/build_yongchang.py -- \
  --only PROP_A4_WashBasin,PROP_A4_ThreadNeedle,PROP_A4_PaperPatch,PROP_A4_PressBoard,PROP_A4_OilCloth,PROP_A4_CamphorChest,PROP_A4_Lamp,PROP_A4_SearchSeal,PROP_A4_PhotoEnvelope,PROP_A4_PageMarker,PROP_A4_HideMarker,PROP_A4_AshCloth,PROP_A4_BrickPile,PROP_A4_WaterBucket,PROP_A4_SnowPatch,PROP_A4_Genealogy_1941 \
  --force --preview Docs/images/act4/props
```

---

## 2. 藏点 / 破祠 / 散页改造 + 祠堂陈设 + 文字贴图

依据：[`入谱_第四幕_建模与场景方案_v1.md`](入谱_第四幕_建模与场景方案_v1.md) §1.2 锚点、§2.2 改造表、§5.2 文字贴图；互动编号见 [`入谱_第四幕_藏谱_策划案_v1.md`](入谱_第四幕_藏谱_策划案_v1.md) §4（A1..H6）。
生成器：`Tools/blender/rupu_a4_env.py`（改造 + 新陈设）、`Tools/blender/rupu_a4_text.py`（文字贴图）。两者都是**包装配方**：从 `build_yongchang.RECIPES` 取原配方先跑一遍（`rupu_act45.py` / `rupu_a4_props.py` 源码不动），再拆件、加互动件、加锚点、换贴图。原有子物体、锚点、原点全部保留（唯一的例外是 `ENV_Hide_Wall` 的 `Brick_Loose` 拆成五块）。

```bash
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/build_yongchang.py -- \
  --only ENV_Hide_Wall,ENV_Hide_Well,ENV_Hide_Plaque,PROP_ScatteredPages,ENV_Shrine_Ruin_1941,ENV_A4_HallSet,PROP_A4_SearchSeal,PROP_A4_PhotoEnvelope,PROP_A4_Genealogy_1941,PROP_JapaneseSearchKit --force
# 锚点 JSON（不手改）
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/rupu_a4_env.py -- --anchors Data/act4_anchors.json
# 全部文字贴图 + 总览图
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/rupu_a4_text.py -- --sheet Docs/images/act4/text_sheet.jpg
```

| 资产 | 三角面（含碰撞） | 变化 |
|---|---|---|
| `ENV_Hide_Wall` | 1.5k | 改造 |
| `ENV_Hide_Well` | 1.2k | 改造 |
| `ENV_Hide_Plaque` | 0.3k | 改造 |
| `PROP_ScatteredPages` | 0.5k（墨行几何换成贴图，比原来少） | 改造 + 贴图 |
| `ENV_Shrine_Ruin_1941` | 22.3k / 40k | 改造 + 贴图 |
| `ENV_A4_HallSet` | 1.7k | **新** |
| `PROP_JapaneseSearchKit` | 0.3k | 贴图 |
| `PROP_A4_SearchSeal` / `PROP_A4_PhotoEnvelope` / `PROP_A4_Genealogy_1941` | 48 / 40 / 503 | 贴图（道具本体见 rupu_a4_props） |

### 改造：已有资产

![夹墙：抽出 01–03 号砖、供桌推开](images/act4/env/closeup_wall_bricks.jpg)

**`ENV_Hide_Wall`（D1–D4）**
- `Brick_Loose` → `INT_Brick_01..05`：一行一块（两块半砖 + 竖向灰缝，错缝），自上而下编号；枢轴在正面中点，沿 -Y 抽 0.3 m（`ANCHOR_Brick_NN_Out` 是抽出后的位置）。D2 按 01→05 抽，D4 按 05→01 回。每块正面有粉笔编号「一…五」（`NOCOL_TXT_BrickNo_NN`，即「砖有编号」）。自定义属性 `order / pull_axis / pull_dist`（只在 .blend 里，FBX 不带）。
- 洞后补了一块暗灰浆背板 `NOCOL_BrickBacking`（原来跟着 Brick_Loose 走）。
- `INT_Table`：贴夹墙的条案（带 `COL_Table`），挡住松砖；D1 沿 +X 推开 1.9 m。`ANCHOR_Table`（原位）/ `ANCHOR_Table_Pushed`（推开后）/ `ANCHOR_Table_Push`（推的人站位，面向 +X）。
- 夹墙记号 `NOCOL_TXT_Mark_Wall`（洞口右上灰皮上的粉笔圈）。保留 `Wall`、墙洞、`ANCHOR_Hide`、`ANCHOR_Use`、`FX_Dust`、`NOCOL_Crumbs`。

![井：辘轳降到 1.05 m、井盖斜靠、压石](images/act4/env/closeup_well.jpg)
![井筒剖视：脚窝、暗钩、吊桶](images/act4/env/closeup_well_shaft.jpg)

**`ENV_Hide_Well`（E1–E5）**
- **辘轳下移**：配合 `CH_WangYan_1941@A4_LowerBucketLoop`（摇把转心 1.05 m、半径 0.25 m），`Windlass` 轴心从 1.6 m 降到 **1.05 m**，摇把半径 0.29 → **0.25 m**；两根立柱顶截短，`Rope` / `Bucket` / `ANCHOR_Hide_Bucket` 一起下移 0.55 m（绳仍接在鼓下沿和桶提梁之间）。新增 `ANCHOR_Crank_Stand`（1.12, -0.45, 0.05）：站在摇把一侧、面向 +Y，转盘在身前 0.45 m（E3）。
- `INT_Rope`：一盘井绳挂在 -X 立柱上（E1 取绳），`ANCHOR_Rope_Use` 站位。
- `ANCHOR_Bucket_Case`：桶内谱匣挂点，**挂在 `Bucket` 下**，桶怎么动它跟着动（E2/E3）。
- `INT_Footholds`：井壁 ±X 两侧交错的 6 个旧脚窝（暗凹，显示用）+ `COL_Footholds`（伸出 9 cm 的踏步碰撞）；`ANCHOR_Climb_Down_Top / Bottom`（E4 下井）。
- `Hook` + `ANCHOR_Hook`：+Y 井壁、水面上约 0.65 m 的铁暗钩（E4 把桶挂上去）。
- `INT_Lid`：两块半圆木板拼的井盖（穿带、提环），枢轴在底面中心，默认斜靠在井栏后（`ANCHOR_Lid_Stored`，带旋转），盖上 = 移到 `ANCHOR_Lid_Closed`（0, 0, 0.72）；`Lid_Stone` 压石（地上，盖好后放到 `ANCHOR_LidStone_Placed`）（E5）。
- 井记号 `NOCOL_TXT_Mark_Well`（挂在 `Rim_Stone` 正面：三道粉笔短横）。

![匾后：匾掀起、梯子](images/act4/env/closeup_plaque.jpg)

**`ENV_Hide_Plaque`（F1–F4）**
- `INT_Plaque_Lift`：匾下沿正中的托举点（空物体，**挂在 `Plaque` 下**，随匾一起掀）。
- `COL_Ladder`：贴着梯面的薄盒碰撞（0.6 × 0.06，挂在 `Ladder` 下，梯子搬到哪碰撞跟到哪）；`ANCHOR_Ladder_Bottom`（梯脚站位）+ 已有 `ANCHOR_Climb_Top`。
- `ANCHOR_Ladder_Stored`：F1 之前梯子靠在正厅西侧墙（祠堂 x=-6.6 墙皮、y≈5.6，在牌位台和帷幔之间），把 `Ladder` 的位置 + 旋转设成这个锚点即可；`ANCHOR_Ladder_Placed` = 靠匾的原位。
- 匾记号 `NOCOL_TXT_Mark_Plaque`（框底横档右端的粉笔折角，被匾挡住，掀匾才看得到）。

**`PROP_ScatteredPages`（H2/H3）**
- 每张 `Page_NN` 下加 `ANCHOR_Pick_NN`（托起点，箭头 Y = 页面「上」方向）和 `PAGEID_<页号>` 空物体（团结按子物体名读页号）。页号也写进 .blend 自定义属性 `page_id / label / damage / kind`。
- 原来的墨行几何删掉，换成每页一张贴图 `T_A4_Page_NN_D`（版心有书名、卷次、部名、叶码 = 可读页 ID）。原有的折页 / 卷边 / 撕角 / 烧边 / 泥渍几何不变；**没有烧边或泥渍的页在贴图里补上**，12 张都有损伤。

| Page | 页号 | 内容 | 损伤（几何 + 贴图） |
|---|---|---|---|
| 01 | `J1_XU_01` | 卷一 譜序 第一葉 | 平摊 + 泥渍 |
| 02 | `J1_XU_02` | 卷一 譜序 第二葉（民國丙子 裔孫秉之謹序） | 对折 + 烧边 |
| 03 | `J1_FL_03` | 卷一 凡例（「子孫有過者不削其名」） | 烧边 |
| 04 | `J2_TU_01` | 卷二 世系圖 第一葉（一至三世） | 泥渍 + 钉鞋印 |
| 05 | `J2_TU_06` | 卷二 世系圖 第六葉（十至十二世：沛、德、叔杲） | 撕角 + 烧边 + 鞋印 |
| 06 | `J2_TU_12` | 卷二 世系圖 第十二葉（二十四至二十六世：世清被涂黑、硯） | 对折 + 泥渍 |
| 07 | `J3_ZH_04` | 卷三 行傳 第四葉（沛公、德） | 烧边 |
| 08 | `J3_ZH_05` | 卷三 行傳 第五葉（叔杲公築堡） | 平摊 + 烧边 |
| 09 | `J3_ZH_17` | 卷三 行傳 第十七葉（光裕、啟元） | 泥渍 + 鞋印 |
| 10 | `J4_JT_02` | 卷四 祠產祭田 | 卷边 + 烧边 |
| 11 | `J4_GY_01` | 卷四 祠規（「譜不出祠」「有事啟譜必先告祖」） | 烧边 + 泥渍 + 鞋印 |
| 12 | `J4_TM_09` | 卷四 民國重修題名（**校對 世清**——这里的名字没被涂，是线索） | 撕角 + 泥渍 |

![散页（贴图着色）](images/act4/env/closeup_pages.jpg)

**`ENV_Shrine_Ruin_1941`（H1–H6）**（分类 Environments，40k 上限，现 22.3k）
- `NOCOL_HL_Page_01..12`：12 个搜页高亮环（纸色薄环 r 0.26–0.31，离地 6 cm，跨过雪 / 灰），位置 = `ANCHOR_search_page_01..12`；`NOCOL_HL_Photo`（`ANCHOR_search_photo`）、`NOCOL_HL_Letter`（火色）。团结里按进度开关。
- `ANCHOR_search_letter` + `INT_Letter`：翻倒的空谱匣（`ANCHOR_search_case`）匣底压着的一封折起的信（H5），贴 `T_A4_Letter_D`。
- `ANCHOR_A4_RuinDesk`（后堂修谱长案，H3 拼页）+ `ANCHOR_A4_RuinDesk_Stand`。
- 特效挂点：`FX_SnowFall_2`（内院露天）、`FX_Ash_01..03`（三堆冷灰）。原有锚点、原点、`FX_*` 全部不变。

![破祠：12 个搜页高亮环](images/act4/env/closeup_ruin_highlights.jpg)
![空谱匣里的信](images/act4/env/closeup_ruin_letter.jpg)

### 新资产 `ENV_A4_HallSet`

与 `BLD_INT_AncestralHall` **同原点同坐标**，在第四幕场景里直接叠放到祠堂上（不旋转不偏移），只放内景里没有的东西：

| 物体 | 位置（祠堂局部 Blender） | 用途 |
|---|---|---|
| `SET_SideDesk` | 西廊北段「偏厅」窗下 (-9.02, 5.0)，案面 1.15 m | 书案 + 毛毡 + 两根铜压尺 + 方凳（A5/A6/B1–B7） |
| `Magnifier` | 书案上，原点 = 握把中点，镜片沿 +Y | `A4_InspectPageLoop` 手持的放大镜（B2 辨墨）；`ANCHOR_A4_Magnifier` 是放回位 |
| `SET_SideScreens` | y=3.4 / 6.6 两扇矮屏风（只占廊子靠外墙一半，留 0.9 m 通道） | 隔出偏厅 |
| `SET_BasinStand` | 内院西侧 (-3.6, -8.2) | 六足盆架（A1；盆本体 `PROP_A4_WashBasin` 放 `ANCHOR_A4_WashBasin`） |
| `SET_IncenseBox` | 内景香案右端 | 香盒 + 香筒 + 一把线香（A2） |
| `INT_Door_L / INT_Door_R` | 正门门洞 x=±1.4、内皮 y=-17.55，枢轴在门轴 | 默认向内开 90°；属性 `closed_rz / open_rz / half_rz`（G2 半掩） |
| `INT_DoorBar` | 门东侧墙边立着 | G2 落闩 → `ANCHOR_A4_DoorBar_Set` |
| `INT_Basket` | 内院西侧 (-6.75, -3.6) | 竹筐（G4 碰倒引开） |
| `SET_Firewood` | 东廊北端 | 柴堆，搜祠时躲在后面（`ANCHOR_A4_HideBreath`） |
| `COL_A4_HallSet` / `COL_Door_L/R` | | 碰撞 |

锚点（站位锚点 `_Stand` 的 rz：0 = 面向 Blender +Y，即往祠堂里走的方向）：`ANCHOR_A4_WashBasin(+_Stand)` A1、`ANCHOR_A4_Incense(+_Box/_Stand)` A2、`ANCHOR_A4_Altar(+_Stand)` A3/A4、`ANCHOR_A4_Desk(+_Stand)` A5/A6/B1/B2、`ANCHOR_A4_Press` B3/B4、`ANCHOR_A4_Stitch` B5、`ANCHOR_A4_Seal` B6/B7、`ANCHOR_A4_Lamp`、`ANCHOR_A4_Magnifier`、`ANCHOR_A4_Case(+_Stand)` C1/C2（后堂修谱长案）、`ANCHOR_A4_HideChoice` C3、`ANCHOR_A4_LightsOut` G1、`ANCHOR_A4_DoorBar_Set/_Stored` G2、`ANCHOR_A4_Answer` G3、`ANCHOR_A4_Basket(+_Stand)` G4、`ANCHOR_A4_SearchDoor`（门外）、`ANCHOR_A4_HideBreath`、`ANCHOR_A4_Searcher_Hall/_Yard`、`ANCHOR_A4_Officer_Yard`、`ANCHOR_A4_RuinDesk` H3。

![偏厅书案](images/act4/env/closeup_hallset_desk.jpg)
![正门两扇门 + 门闩](images/act4/env/closeup_hallset_gate.jpg)
![祠堂 + 第四幕陈设俯视](images/act4/env/closeup_hallset_top.jpg)

### 锚点 JSON 与坐标约定（`Data/act4_anchors.json`）

由 `rupu_a4_env.py --anchors` 按当前配方生成，**不手改**。

- **Blender → 团结**：`(X, Y, Z) → (-X, Z, -Y)`；朝向 `unity_yaw = -blender_rz`（度，绕 +Y）。依据：`rupu_pipeline` 导出 Forward -Z / Up Y / bake_space_transform，FBX 到团结再翻 X；与 `build_yongchang.py` 头注「Blender (X, Y) = (-x, -z)」一致。Blender -Y（资产正面）= 团结 +Z；祠堂正门在 Blender y=-18 → 团结 z=+18。
- `placements`：藏点件放进祠堂的位置（祠堂局部）：`ENV_Hide_Wall` (-9.55, 13.6, 0.6) 转 90°（贴后堂西墙内皮）、`ENV_Hide_Well` (0, 8.4, 0)、`ENV_Hide_Plaque` (0, 6.2, 0.9)、`ENV_Shrine_Ruin_1941` / `ENV_A4_HallSet` 原点。
- `assets.<资产>.objects.<名字>`：`local_blender`（资产局部）、`rz_blender`、`hall_blender` / `hall_unity`（按 placements 换算到祠堂局部；团结里即挂在祠堂根下的 localPosition）、`yaw_unity`、`parent`（挂在会动的部件下的锚点）、`ids`（互动编号）。`PROP_ScatteredPages` 是页组局部坐标，另带 `page_id / label / damage`。

### 文字贴图（`rupu_a4_text.py`）

做法同第二、三幕：宋体（只烘进贴图，不分发字体）+ Workbench 渲遮罩 + numpy 合成纸纹 / 墨色 / 做旧；繁体、竖排右起，线装书版式（文武边、界行、版心单鱼尾 + 书名 / 卷次 / 部名 / 叶码 / 堂号「永思堂」）。日军文书用钢笔蓝黑、日式写法，横写右起。

![第四幕文字贴图总览](images/act4/text_sheet.jpg)

| 贴图 | 尺寸 | 内容 | 用在 |
|---|---|---|---|
| `T_A4_Preface_D` | 2048 | 重修英橋王氏族譜序（民國二十五年丙子，裔孫秉之謹序；修过四次、间有缺葉） | `PROP_A4_Genealogy_1941` `Page_Loose_01` |
| `T_A4_Lineage_D` | 2048 | 世系图二十四至二十六世：啟元→秉忠/秉之→世澤、**世清（涂黑）**、世榮、世昌→磐、碩、**硯**、礎 | `Page_Loose_02` |
| `T_A4_Biography_D` | 2048 | 行傳 卷三 二十：秉忠、秉之 | 备用（UI_A4_PageInspect） |
| `T_A4_FatherPage_D` | 2048 | 行傳 卷三 二十一：世清（字澄之，光緒二十八年壬寅生，娶張氏，子一 硯）——**名字被新墨涂掉**：新墨偏蓝黑、浮在纸面、带反光和飞白，底下旧字以哑光透出（B2「新墨浮、旧墨沉」） | `Page_Loose_03` |
| `T_A4_TitleSlip_D` | 1024 | 题签「英橋王氏族譜」+ 小字「民國丙子重修」 | `Title_Slip` |
| `T_A4_Cover_D` | 1024 | 褪色靛蓝书衣、磨白边角、书脊四眼针孔 | `NOCOL_TXT_Cover` |
| `T_A4_SealMark_D` | 1024 | 朱文方印「英橋王氏」 | `NOCOL_TXT_SealMark`（B7） |
| `T_A4_Page_01..12_D` | 1024 | 见上表 | `PROP_ScatteredPages` |
| `T_A4_BanXin_D` | 2048 | 12 张散页的版心条并排（编号 01–12） | 拼页 / 验页 UI |
| `T_A4_JpSealStrip_D` | 2048 | 封条「封」「大日本軍永嘉警備隊」「昭和十六年四月廿九日」+ 检印 | `PROP_A4_SearchSeal` `Strip`、`PROP_JapaneseSearchKit` `Seal_Strip` |
| `T_A4_JpStamp_D` | 1024 | 圆形检印「檢査濟」「警備隊」 | `PROP_A4_SearchSeal` `Stamp` |
| `T_A4_JpLedger_D` | 2048 | 押收品目錄（昭和十六年四月二十九日，於永嘉英橋王氏祠堂）：銅香爐、燭臺、古書、書簡類、**族譜 未發見**（红铅笔圈）、祠堂 封印ス；左页署名「陸軍少尉」「通譯 趙」 | `PROP_JapaneseSearchKit` `Ledger_Open` |
| `T_A4_Letter_D` | 2048 | 八行笺父亲手书（见下） | `PROP_A4_PhotoEnvelope` `Letter`、破祠 `INT_Letter` |
| `T_A4_PhotoBack_D` | 1024 | 「民國二十八年秋 攝於永嘉城 時年三十八」「硯兒存念 父世清」+ 相馆章 | `NOCOL_Photo_Back` |
| `T_A4_PhotoFront_D` | — | 第一幕 `T_FatherPhoto_D` 的拷贝 | `NOCOL_Photo_Front` |
| `T_A4_Envelope_D` | 1024 | 「王硯吾兒親啓」「父緘」 | `Envelope` |
| `T_A4_HideMarks_D` | 1024 | 4×2 图集：粉笔「一…五」（砖号）+ 夹墙（圈一竖）/ 井（三道横）/ 匾（上指折角） | 三个藏点件的 `NOCOL_TXT_*` |

信（H5，父亲不是逃兵；庚辰 = 民國二十九年冬）：

> 硯兒如晤：父此去，非避禍，亦非事敵。山中傷者日眾，缺醫少藥，父略通藥性，不得不往。外間或有惡言，汝勿辯，亦勿恨。倘有人來問，可將父名自譜上塗去，免累族人。譜在則家在，汝當守之。他日太平，再為父補一行。　父世清手書　庚辰冬月

——解释了第一幕「谱上名字被涂黑、墨还没干」：涂名是父亲自己交代、为免连累族人；第五幕修谱「再為父補一行」接得上。人物世系（秉之是世清的叔父、现任族长、民國二十五年主修）与第一幕人物文本不冲突。

### 修改过的已有资产（manifest 需更新 texturePath / anchorHint）

- `ENV_Hide_Wall`：+ `Assets/Art/Environments/ENV_Hide_Wall/T_A4_HideMarks_D.png`；Brick_Loose → INT_Brick_01..05、INT_Table。
- `ENV_Hide_Well`：+ `.../ENV_Hide_Well/T_A4_HideMarks_D.png`；辘轳降到 1.05 m，INT_Rope / INT_Footholds / COL_Footholds / Hook / INT_Lid / Lid_Stone / ANCHOR_Crank_Stand。
- `ENV_Hide_Plaque`：+ `.../ENV_Hide_Plaque/T_A4_HideMarks_D.png`；INT_Plaque_Lift、COL_Ladder、梯子锚点。
- `PROP_ScatteredPages`：+ `T_A4_Page_01..12_D.png; T_A4_BanXin_D.png`；ANCHOR_Pick_NN、PAGEID_*。
- `ENV_Shrine_Ruin_1941`：+ `T_A4_Letter_D.png`；NOCOL_HL_*、INT_Letter、ANCHOR_search_letter、ANCHOR_A4_RuinDesk、FX_SnowFall_2、FX_Ash_01..03。
- `PROP_JapaneseSearchKit`：+ `T_A4_JpLedger_D.png; T_A4_JpSealStrip_D.png`（Ledger_Open 墨线 / 红印几何换成贴图）。
- `PROP_A4_SearchSeal`：`T_A4_JpSealStrip_D.png; T_A4_JpStamp_D.png`；`PROP_A4_PhotoEnvelope`：`T_A4_Envelope_D.png; T_A4_Letter_D.png; T_A4_PhotoBack_D.png; T_A4_PhotoFront_D.png`（+ 子物体 `Letter`）；`PROP_A4_Genealogy_1941`：`T_A4_Preface/Lineage/Biography/FatherPage/TitleSlip/Cover/SealMark_D.png`（+ `NOCOL_TXT_Cover / SealMark / Page_Loose_0k`）。

---

## 3. 人物与动作

### 3.1 人物（`rupu_a4_cast.py`，Characters，Humanoid 22 骨）

![第四幕冬装人物：王砚冬装、族老冬装（左手手炉）、搜查兵 A、搜查兵 B](images/act4/chars.jpg)

四个人物都从第一幕的配置派生，脸和身高不变，只改衣服和配件。全部带 `rupu_enemy` 的插槽：`SOCKET_Hand_R/L`、`SOCKET_Back`、`FX_Hit`、`FX_HitHead`。手持件挂在手部插槽下面，局部位置和旋转清零即可。

| 资产 | 策划案 ID | 身高 | 面数 | 外观 | 来源 |
|---|---|---:|---:|---|---|
| `CH_WangYan_1941_Winter` | `CH_WangYan_1941_Winter` | 1.75 | 1344 | 深灰夹棉长衫（前襟有绗线）、灰褐围巾（一头垂在左胸前）、右袖口沾墨，仍斜挎相机包 | `CH_WangYan_1941` |
| `NPC_ClanElder_Winter` | `CHR_Elder_Winter` | 1.68 | 1682 | 黑褐棉袍外罩黑缎棉马褂、深灰围脖、念珠。铜手炉是独立子物体 `Prop_HandWarmer`，骨骼父级为 `LeftHand`，位置在左手插槽，可以单独 `SetActive(false)`（持灯、翻簿时要关掉） | `NPC_ClanElder` |
| `NPC_A4_JpSearcher_A` | `NPC_A4_JapaneseSearcher_A` | 1.66 | 1366 | 步枪兵变体：战斗帽、左臂白臂章（中间一道红条）、三八式斜背。右手持手电 | `NPC_JpSoldier_A` |
| `NPC_A4_JpSearcher_B` | `NPC_A4_JapaneseSearcher_B` | 1.68 | 1456 | 搜捕兵变体：护颈战斗帽、白臂章、右胯图囊。右手撬棍，左手登记簿 | `NPC_JpSoldier_B` |

**手持件**：手电、撬棍、登记簿、封条直接用 `PROP_JapaneseSearchKit` 的子物体 `Flashlight` / `Crowbar` / `Ledger` / `Seal_Strip`，不重复建模。注意它们的原点不在握点：`Flashlight` 的原点在底面，握把中心大约在 +0.07 m，挂到 `SOCKET_Hand_R` 后要把局部 Z 设为 -0.07；灯头朝本地 -Y，正好对着指节方向（往前照）。`Crowbar` 是平放建模的，挂手时要绕 Y 转 90°。

### 3.2 动作（共用骨架，35 个）

所有片段都是 `CH_WangYan_1941@<片段>`，和第三幕一样共用王砚 1941 的 Humanoid 骨架，族老、日军、百姓靠 Humanoid 重定向使用，导入后会自动收进 `AC_Humanoid_Locomotion`。前缀：`A4_` 是王砚（P0，18 个），`A4E_` 是族老（5 个），`A4J_` 是日军搜查兵（8 个），`A4C_` 是百姓和族人（4 个）。循环片段名里都带 `Loop`。帧率 24 fps，原地动作，根运动烘进姿势。

**落地和手的高度**：每个关键帧先按身体姿势量出脚和小腿的最低点，再把手的握点（等于 `SOCKET_Hand_*` 的位置）送到道具的世界高度，最后逐帧贴地。和以前不同的是，长衫下摆不参与落地计算，所以跪姿时膝盖真正着地，代价是下摆会贴地并略微穿进地面（`A4_PickPage` 末帧穿地 2.5 cm，导出时有一条警告）。站位约定如下（脚底原点，人物面朝前）：

| 道具 | 位置（相对角色脚底原点） |
|---|---|
| 书案 `ENV_RepairTable`（0.82 m） | 原点距案前沿 0.25 m（比 `ANCHOR_Writer` 往前挪 0.1 m），书心在前方 0.55 m |
| 净手盆 | 盆口 0.8 m，在前方 0.45 m；布巾在左前 0.3 m、高 1.0 m |
| 供桌、香案 | 桌面 0.9 m，物件在前方 0.4–0.5 m |
| 夹墙松砖 | 砖心高 0.82 m，在前方 0.52 m；砖堆在左 0.32 m、前 0.3 m、高 0.5–0.6 m |
| 竹梯 | 脚踩的那一档在脚掌下方，梯帮在左右 ±0.22 m，每升高 1 m 往前 0.38 m（约 21°） |
| 匾下沿 | 站在梯档 `ANCHOR_Climb_Top`（1.7 m）时，匾下沿在前方 0.6 m、高 1.32 m（世界高度 3.0 m） |
| 辘轳摇把 | 转心在右 0.22 m、前 0.38 m、高 1.05 m，半径 0.25 m |

![王砚 P0：净手、点香、请谱、展谱、翻页、辨墨](images/act4/anim_p0_ritual.jpg)
![王砚 P0：补纸、压平、缝线、题签、钤印、包油布](images/act4/anim_p0_repair.jpg)
![王砚 P0：抽砖、上梯、托匾、摇辘轳、翻瓦、拾页（抽砖和托匾从背后看）](images/act4/anim_p0_hide.jpg)

| 片段 `CH_WangYan_1941@…` | 帧 | 循环 | 事件 | 互动 ID | 配道具 | 内容 |
|---|---:|:-:|---|---|---|---|
| `A4_WashHands` | 60 | 否 | `Splash`@12 `Splash`@30 `Grab`@44 | A1 | PROP_A4_WashBasin（Basin/Water/Towel） | 俯身双手入盆、搓手、再掬水、甩水，左手取布巾擦干 |
| `A4_LightIncense` | 48 | 否 | `Grab`@8 `Ignite`@18 `Plant`@40 | A2 | 香案香筒 / 烛台 / 香炉（BLD_INT_AncestralHall） | 取香→烛火点香→摇灭明火→举到额前→插炉 |
| `A4_TakeBook` | 36 | 否 | `Grab`@12 | A4 | PROP_Genealogy_Final（谱匣/谱册） | 双手掌心朝上托谱底、平举、收到胸前托住（停末帧） |
| `A4_OpenBook` | 40 | 否 | `PageTurn`@20 `Grab`@30 `Plant`@36 | A5 | ENV_RepairTable（Ruler_1/2）+ 谱册 | 双手按谱→左手掀书衣翻到右边→取铜压尺压页 |
| `A4_TurnPage` | 30 | 否 | `PageTurn`@14 | A6 / B1 | ENV_RepairTable + 谱页 | 左手捏起左页、弧线翻到右边 |
| `A4_InspectPageLoop` | 60 | 是 | — | B2 | 放大镜（挂 SOCKET_Hand_R，另做或用 PROP_BrushInk 代替） | 俯低、右手持镜在页面上方慢移，左手按页 |
| `A4_BrushPaste` | 48 | 否 | `Grab`@6 `Plant`@32 `Grab`@38 `Plant`@44 | B3 | PROP_A4_PaperPatch（Brush/PasteBowl/Patch_01..04/PaperStack） | 蘸浆→刷三下→放刷→左手取补纸→贴上 |
| `A4_PressPage` | 36 | 否 | `Grab`@8 `Plant`@22 `PryEffort`@28 | B4 | PROP_A4_PressBoard（Board/Weight_L/R） | 双手端起压书板→放到页上→两掌下压 |
| `A4_StitchBook` | 72 | 否 | `Stitch`@10 `Stitch`@20 `Stitch`@34 `Stitch`@48 `Stitch`@58 `Tie`@66 | B5 | PROP_A4_ThreadNeedle（Awl/Needle/Thread） | 锥子打两眼→穿针抽线三次→书脊处打结 |
| `A4_WriteTitleLoop` | 60 | 是 | — | B6 | PROP_BrushInk（毛笔挂 SOCKET_Hand_R）+ 题签 | 左手按书衣，右手竖笔一笔一笔往下写 |
| `A4_Seal` | 48 | 否 | `Grab`@8 `Stamp`@30 `Plant`@44 | B7 | PROP_Seal（宗族印/印泥） | 取印→蘸泥→对准骑缝→按下→直提→放回 |
| `A4_WrapCloth` | 48 | 否 | `Grab`@8 `Tie`@42 | C2 | PROP_A4_OilCloth（Cloth/Tie）+ PROP_A4_CamphorChest | 前片/左片/右片包到匣顶→收绳→一拉系紧 |
| `A4_PullBrick` | 36 | 否 | `Grab`@8 `PryEffort`@14 `Plant`@28 | D2 / D4（倒放） | ENV_Hide_Wall（INT_Brick_01..05）+ PROP_A4_BrickPile | 半蹲捏砖两侧→拽出→转身放到左侧砖堆；首尾同姿势可连抽 5 块 |
| `A4_ClimbLadderLoop` | 48 | 是 | `Footstep`@0 `Footstep`@24 | F1 / E4 | ENV_Hide_Plaque/Ladder（梯帮 ±0.22） | 手交替抓梯帮、脚交替踩档；根节点每循环上移约 0.6 m、前移 0.23 m |
| `A4_LiftPlaque` | 48 | 否 | `Grab`@10 `PryEffort`@18 `Plant`@38 | F2 / F4（倒放） | ENV_Hide_Plaque/Plaque | 站在梯档上托匾下沿、往上顶起、托住、放回 |
| `A4_LowerBucketLoop` | 60 | 是 | — | E3 / E1 | ENV_Hide_Well/Windlass + Bucket + Rope | 右手摇辘轳一圈，左手攥井绳当刹 |
| `A4_SearchRubbleLoop` | 48 | 是 | `Grab`@0 `Plant`@16 `Grab`@24 `PryEffort`@32 `Plant`@40 | H1 | PROP_SearchDebris（瓦/断梁） | 深蹲扒瓦扔到右后→抓断梁一头抬起挪到左边 |
| `A4_PickPage` | 30 | 否 | `Grab`@12 | H2 | PROP_ScatteredPages（ANCHOR_Pick） | 右膝跪下，两手掌心朝上托起地上散页，跪直托在胸前（停末帧） |

![族老：持灯、翻簿、盖印、指藏点、掩门](images/act4/anim_elder.jpg)
![日军搜查兵：进门、手电扫照、翻谱、掀桌、贴墙听、贴封条、抬头看匾、离开](images/act4/anim_jp.jpg)
![百姓 / 族人：惊慌、躲藏、抱谱匣、哭](images/act4/anim_civ.jpg)

| 片段 `CH_WangYan_1941@…` | 帧 | 循环 | 事件 | 互动 ID | 配道具 | 内容 |
|---|---:|:-:|---|---|---|---|
| `A4E_HoldLampLoop` | 48 | 是 | — | G1 / 夜搜祠 | PROP_A4_Lamp（挂 SOCKET_Hand_R） | 右手提灯在胸前，左手拢焰挡风，头左右看 |
| `A4E_FlipLedger` | 48 | 否 | `PageTurn`@24 `PageTurn`@34 | A6 / C3（族老陪读） | 族谱 / 账簿（双手） | 捧簿到胸前，右手翻两页 |
| `A4E_Seal` | 40 | 否 | `Stamp`@16 | B7（族老代钤） | PROP_Seal | 俯身对准、按下、提起 |
| `A4E_PointHide` | 40 | 否 | — | C3 | — | 转头看左前下方，右手横过身前指两下，背手 |
| `A4E_CloseDoor` | 48 | 否 | `Plant`@18 `Plant`@38 | G2 | 门扇 + 门闩（BLD_INT_AncestralHall 门厅） | 双手推合门扇→取门闩→架上→落闩 |

| 片段 `CH_WangYan_1941@…` | 帧 | 循环 | 事件 | 互动 ID | 配道具 | 内容 |
|---|---:|:-:|---|---|---|---|
| `A4J_EnterDoor` | 40 | 否 | `PryEffort`@12 `Footstep`@20 `Footstep`@28 | G1–G3 搜祠开场 | 门扇；手电 PROP_JapaneseSearchKit/Flashlight | 右手猛推门→跨进两步→举手电照屋里 |
| `A4J_FlashSweepLoop` | 48 | 是 | — | G 搜祠 | Flashlight（SOCKET_Hand_R） | 平举手电，上身带着左右扫 ±28° |
| `A4J_FlipBook` | 48 | 否 | `Grab`@8 `PageTurn`@22 `PageTurn`@28 `Plant`@38 | G 搜祠 | 谱册 / Ledger_Open | 抓起谱册→胸前乱翻两页→往右下甩掉 |
| `A4J_FlipTable` | 36 | 否 | `Grab`@8 `PryEffort`@18 `Plant`@26 | G 搜祠 | 书案 / 供桌（物理或预制倒桌） | 半蹲抄住桌沿→猛起掀翻→往前推倒 |
| `A4J_ListenWallLoop` | 48 | 是 | `Knock`@12 `Knock`@20 | G 搜祠（夹墙前） | ENV_Hide_Wall | 前倾、左耳贴墙、左掌按墙，右手指节敲两下再听 |
| `A4J_PasteSeal` | 40 | 否 | `Plant`@16 `Plant`@28 | G 搜祠后封门 | PROP_A4_SearchSeal / Seal_Strip | 两手捏封条两端→斜按门上→抹平→拍一下 |
| `A4J_LookUpPlaque` | 48 | 否 | — | G 搜祠（匾下） | Flashlight；ENV_Hide_Plaque | 停步仰头，手电往上照，盯着看（停末帧） |
| `A4J_Leave` | 40 | 否 | `Footstep`@20 `Footstep`@30 | G 搜祠收尾 | — | 回头摆手→转身 180°（烘在髋旋转里）走开 |

| 片段 `CH_WangYan_1941@…` | 帧 | 循环 | 事件 | 互动 ID | 配道具 | 内容 |
|---|---:|:-:|---|---|---|---|
| `A4C_PanicLoop` | 32 | 是 | — | G 搜祠群像 | — | 两手捂到嘴边，往后缩，头在门口和身后来回看 |
| `A4C_HideLoop` | 48 | 是 | — | G4 / 搜祠躲藏 | 桌 / 箱（顶高 0.85、前 0.4） | 躲在遮挡后深蹲，左手扒沿，探头再缩回 |
| `A4C_HugChestLoop` | 48 | 是 | — | C1 / 搜祠 | PROP_A4_CamphorChest（0.4×0.3×0.25，胸前） | 谱匣紧抱胸前、缩肩低头前后轻摇 |
| `A4C_CryLoop` | 48 | 是 | — | H6 / 破祠 | — | 站着右手背捂眼、左手抱右肘，肩膀一抽一抽 |

**动画事件**：数据写在 `Data/anim_events.json`，共 35 条，其中 24 条带事件；12 个循环片段都写了 `"loop": true`。`Grab`、`Plant`、`Splash`、`Ignite`、`PryEffort`、`Footstep` 是已有的事件名。新增了 5 个：`PageTurn`（翻页声）、`Stitch`（锥子扎眼和抽线）、`Tie`（打结、系绳）、`Stamp`（盖印）、`Knock`（敲墙）。这 5 个需要在 `Rupu.RupuAnimEventRelay` 里各加一个同名方法，否则团结会报 “AnimationEvent has no receiver”。

**使用提示**：
- `A4_PullBrick` 和 `A4_LiftPlaque` 倒着播就是回砖和匾复位（D4、F4）。
- `A4_TakeBook`、`A4_PickPage`、`A4J_LookUpPlaque` 停在末帧，播完后由脚本交叉淡入待机。
- `A4J_Leave` 的 180° 转身烘在髋的旋转里。片段结束后，脚本把物体绕 Y 转 180° 再切回待机。
- `A4_ClimbLadderLoop` 是原地动作，攀爬位移由脚本控制：每个循环（48 帧）把根节点上移约 0.6 m、前移约 0.23 m。

**待确认**：
- 现有 `ENV_Hide_Well` 的辘轳轴高 1.6 m，摇把转动范围在 1.31–1.89 m，摇的时候手会举过头顶。动作按辘轳转心 1.05 m 来做，所以模型这边需要把 `Windlass` 降到约 1.05 m，或者另做一个井台交互点，否则手对不上摇把。
- `A4_InspectPageLoop` 用的放大镜现在没有模型，右手是竖握的姿势，需要补一个小道具，或者暂时用毛笔代替。

---

## 4. 团结侧接入

### 4.1 导入、动画控制器、动画事件

- **导入**：用 batchmode 打开工程，所有 A4 资产导入时没有报错。
- **控制器**：执行 `RupuCharacters.ControllersCLI`。`AC_Humanoid_Locomotion` 会自动收进 `Assets/Art/Characters/CH_WangYan_1941@*` 下的所有片段（第三幕的 A3 片段也是这样进来的），现在一共 **145 个状态**，其中 A4 / A4E / A4J / A4C 的 **35 个**都在。`AC_Combat` 不受影响，仍是 39 个。
- **动画事件**：执行 `RupuAnimEvents.ApplyCLI`，结果是「写入 114 / 114」，第四幕的 35 条都包含在内。`Rupu.RupuAnimEventRelay`（源码在 `Tools/unity_seed`，已用 `seed_unity_project.sh` 同步）新增了 5 个接收方法：`PageTurn`、`Stitch`、`Tie`、`Stamp`、`Knock`。第四幕场景里的王砚、族老、搜查兵、军官都挂了 Relay，所以不会出现「AnimationEvent has no receiver」。
- **Humanoid**：执行 `RupuCharacters.AvatarsCLI`，结果是「有效 93 个，无效 0 个」。4 个新人物 `CH_WangYan_1941_Winter`、`NPC_ClanElder_Winter`、`NPC_A4_JpSearcher_A`、`NPC_A4_JpSearcher_B` 都是有效的 Humanoid。
- **手持件**：搜查兵 A 的右手 `SOCKET_Hand_R` 挂 `Flashlight`，局部 Z 设为 -0.07。搜查兵 B 右手挂 `Crowbar`（绕 Y 转 90°），左手挂 `Ledger`。这三件都从 `PROP_JapaneseSearchKit` 里拆出来，没有重复建模。族老右手挂一盏 `PROP_A4_Lamp`，只在搜祠时显示，这时会关掉手炉 `Prop_HandWarmer`。

### 4.2 特效 `PF_VFX_A4_*`（§5.3）

做法和 `BuildAct3()` 相同：用 URP `Particles/Unlit` 材质，存成 `M_VFX_Alpha` / `M_VFX_Add` 资产，所以打包时一定会带上着色器。有两种生成方式：菜单「入谱 > 特效 > 生成全部特效」（`Build()` 末尾会调用 `BuildAct4()`），或者只生成这 8 个：菜单「入谱 > 特效 > 只生成第四幕特效」，命令行 `-executeMethod Rupu.EditorTools.RupuVfx.BuildAct4CLI`。

| 预制体 | 类型 | 在第四幕的用法 |
|---|---|---|
| `PF_VFX_A4_IncenseSmoke` | 循环，向上，细烟 | A2 每点一炷香，就在香头生成一个 |
| `PF_VFX_A4_InkBleed` | 一次，水平铺开（`HorizontalBillboard`） | B6 题签落墨 |
| `PF_VFX_A4_PaperDust` | 一次，灰团 + 纸屑（带碰撞） | 抽砖 / 回砖、掀匾 / 落匾、井台做旧、翻瓦、回看抹灰 |
| `PF_VFX_A4_LampFlicker` | 循环，火苗 + 粒子灯光模块闪烁 + 一盏点光 | 挂在三盏 `PROP_A4_Lamp` 的 `FX_Lamp` 上，G1 熄灯时关掉 |
| `PF_VFX_A4_SnowFall` | 循环，本地 20×20 m | 破祠 `FX_SnowFall` 和 `FX_SnowFall_2` |
| `PF_VFX_A4_Ash` | 循环，冷灰 + 余烬 | 破祠 `FX_Ash_01..03` |
| `PF_VFX_A4_RainWindow` | 循环，3 m 宽的雨帘 + 溅点 | 正厅檐口 4 个（4/28 雨） |
| `PF_VFX_A4_Flashlight` | 循环，聚光灯 + 光柱浮尘 | 挂在搜查兵 A 的手电上，导演每帧让光朝向他的前方并压低 14° |

另外还复用了已有特效：`PF_VFX_WaterSplash`（A1）、`PF_VFX_StampPuff`（B7）、`PF_VFX_A3_RainSplash`（天井溅雨）、`PF_VFX_Dust`（破祠浮尘）。

### 4.3 场景结构 `Assets/第四幕/Scenes/Act4_1941.unity`

生成器是 `Act4SceneBuilder.Create`。场景是新建的，不读旧场景。祠堂原点放在世界原点，所以 `act4_anchors.json` 里的 `hall_unity` 坐标就是世界坐标。藏点件和陈设按 JSON 的 `placements` 摆放，没有重新推算。

```text
A4_Intact_Root（4/28 完整祠，默认开）
  BLD_INT_AncestralHall      INT_Well 隐藏（由 ENV_Hide_Well 替换）
  ENV_A4_HallSet             SET_BasinStand 隐藏（用 PROP_A4_WashBasin 自带的盆架）
  ENV_Hide_Wall  + Act4HideWall     含 A4_BrickPile、A4_HideMarker_Wall、A4_Stand_Wall
  ENV_Hide_Well  + Act4HideWell     补了一个 COL_WellRim，防止走进井口
  ENV_Hide_Plaque + Act4HidePlaque  梯子开局在 ANCHOR_Ladder_Stored（西墙）
  A4_Props       A4_WashBasin、A4_Book（PROP_A4_Genealogy_1941，在供桌上）、A4_IncenseSticks（3 炷）、
                 书案上：A4_PaperPatch / A4_PressBoard / A4_ThreadNeedle / A4_BrushInk / A4_Seal / A4_PageMarker / A4_Lamp_Desk，
                 A4_Lamp_Hall（香案），A4_Bundle（樟木匣 + 油布，同一原点）、A4_AshCloth、A4_SearchSeal（封条，默认关），雨帘 ×4
  A4_Cast        A4_Officer（NPC_JpOfficer）、A4_SearcherA / B（搜祠时才出现）
  A4_Points      39 个互动点（A1—G5）+ T1（提前转移）+ 站位标记
  A4_Light_*     暖色点光（正厅、偏厅、后堂、门厅、后天井）
A4_Ruin_Root（4/29 破祠，默认关）
  ENV_Shrine_Ruin_1941 + COL_A4_RuinHallFloor（见 §6 遗留问题 1）
  A4_RuinProps   A4_Pages（12 张散页拆开，逐张放到 ANCHOR_search_page_NN，贴着瓦砾或地面）、A4_Debris（PROP_SearchDebris，断梁压着第 5 张）、
                 A4_PhotoEnvelope（谱柜下）、A4_RuinCase（空樟木匣）、A4_RuinSeal（有封条时才显示）、雪片 ×3、落雪 ×2、冷灰 ×3、浮尘
  A4_RuinPoints  H1、H2_01..12、H3—H6
A4_Systems
  Act4Director、A4_Sun、A4_Camera（MainCamera）、A4_Player（CharacterController + CH_WangYan_1941_Winter + A4_Carry 托物点）、
  A4_Elder（NPC_ClanElder_Winter，两个时段共用）、出生点 / 族老站位标记
```

完整祠和破祠同原点。切换时一个根开、一个根关，玩家位置和交互状态由导演重置，不做第二次场景加载。

**场景侧补丁**（都写在生成器里，重新生成时会自动加上）：
- 后天井井台前只有约 0.3 m 的空地：正厅后廊是 0.9 m 高的地台，边缘直接落到天井地面，`ANCHOR_Use`（0, 0, -7.0）正好落在这道地台边上。所以 E2 / E5 的站位改到井的东侧 (1.3, 0, -8.4)。
- `ANCHOR_A4_LightsOut` 夹在香案和供桌之间，胶囊体站不下。G1 熄灯改为站在 `ANCHOR_A4_Incense_Stand`。
- 印盒原来放在 `ANCHOR_A4_Seal`，会悬出书案边缘，现在往里挪了 0.1 m。

### 4.4 脚本（`Assets/第四幕/`，命名空间 `Rupu.Act4` / 编辑器 `Rupu.EditorTools`）

| 文件 | 作用 |
|---|---|
| `Scripts/Act4State.cs` | 阶段（Intro / Prep / Hide / Search / Ruin / Ending）、40 个 flag、藏点、页损、搜祠结果、封条、照片 / 信 / 真相、找回页数、文化词条 |
| `Scripts/Act4Handoff.cs` | 静态交接：`hidingPlace`、`pagesLost`、`fatherTruth`、`fatherPhoto`、`recoveredPages`、`shrineSealed`、`ruinState`，以及从第三幕带进来的 `act3EndingId / Title / Genealogy / Names` |
| `Scripts/Act4Content.cs` | 40 个互动点的名称、一行行话、flag、输入方式、步数、动作片段；三条路线的操作链、页损（2 / 4 / 1）和页损落在哪几张散页 |
| `Scripts/Act4Interactable.cs` | 互动点数据：E / 按住 E / 连按 E、站位、朝向、高亮环 |
| `Scripts/Act4HidePoint.cs` | 三个藏点的共用基类（按名字找子物体、谱包入藏、回看位置）和 `Act4Util` |
| `Scripts/Act4HideWall.cs` / `Act4HideWell.cs` / `Act4HidePlaque.cs` | 三条线各自的实物反馈（见 §4.6） |
| `Scripts/Act4Director.cs` | 状态机、输入、实物反馈、NPC 演出、光照切换、IMGUI 占位 UI |
| `Scripts/Act4Player.cs` | 第三人称移动和镜头碰撞（沿用 Act3Player 的做法），外加 Speed 参数、托物点、脚本位移（爬梯 / 下井），V 键切换俯视 |
| `Scripts/Act4Transition.cs` | 转场：黑场 → 谱页特写 + 墨迹 → `LoadSceneAsync(allowSceneActivation=false)` 在 1.8 s 激活 → 淡入；本幕内部的「完整祠 → 破祠」2 s 黑场；转场期间锁输入 |
| `Scripts/Act4Tween.cs` | 小补间器（移动、旋转、缩放、延时回调）；探针里用 `SnapAll()` 立即走完 |
| `Resources/A4_PageCard.png` | 转场用的谱页贴图，是 `T_A4_Lineage_D` 缩到 1024 的拷贝 |
| `Editor/Act4SceneBuilder.cs` | 生成场景，并把它加进 Build Settings（放在 Act3_1560 后面） |
| `Editor/Act4Launch.cs` | 菜单：打开并 Play / 只打开 |
| `Editor/Act4FlowProbe.cs` | 流程探针，跑四条路线，并做可走性网格检查 |
| `Editor/Act4Anchors.cs` | 读 `Data/act4_anchors.json`，内含一个最小 JSON 解析器 |
| `Editor/Act4LayoutProbe.cs` | 锚点对照自检：FBX 子物体的世界位置与 JSON 的 `hall_unity` 比较，误差超过 3 cm 报警。目前 0 处不一致 |
| `Editor/Act4Shots.cs` | 截图，输出到 `Docs/images/act4/scene_*.jpg` |

### 4.5 状态机与分支

```text
Intro：王砚跪在祠堂里（KneelPray），三句旁白 / 族老
→ Prep：A1 净手 → A2 点香 → A3 告祖 → A4 请谱 → A5 展谱 →（A6 读谱序，可选）→ B1 验页 →（B2 辨墨，可选）
         → B3 补纸 → B4 压平 → B5 缝线 → B6 题签 → B7 钤印 → C1 装匣 → C2 包油布 → C3 选藏点（三选一面板）
→ Hide：夹墙 D1—D4 / 井 E1—E5 / 匾后 F1—F4（只能走选定的那条，其他两条锁住）
→ Search：入夜 → G1 熄灯 → G2 掩门（日军到门外，30 s）→ G3 应答（日军进天井，30 s）→ G4 引开 → 日军离开 → G5 回看
          计时到了没应答 / 没引开 → 日军往后堂走 → T1 提前转移（页损 +1）→ 被盘问三句 → 祠门贴封条 → G5 回看
→ Ruin：黑场「民国三十年四月二十九日 · 清晨 · 雪」→ H1 翻瓦 → H2 拾 12 页 → H3 辨页 →（H4 照片、H5 信，可选）→ H6 收匣
→ Ending：结局卡（三种）+ 交接摘要；按 T 翻到 1945（进入第五幕，见 [act5_assets.md](act5_assets.md)），按 R 重来
```

- **页损**：夹墙 2 页（散页 03、10），井 4 页（01、04、06、09，泥渍页被水泡烂），匾后 1 页（07）。提前转移再加 1 页（11）。废墟里 12 张都能拾起，损坏的那几张颜色压暗，拾起时提示「泡烂了」或「烧得只剩一角」。`recoveredPages` 等于 12 减去页损。
- **父亲真相**：照片加信记为 `fatherTruth = true`；只有照片记为 `fatherPhoto = true`，真相留到第五幕；两样都没有就是「谱缺一段」。
- **G3 咳嗽**：按住 E 应答时，如果超过 0.3 s 后松手，就记一次疑心并提示「咳了一声」。不会直接判失败，失败只由计时决定。

### 4.6 40 个互动点

坐标是祠堂局部的团结坐标（等于世界坐标），单位米。「站位」是做动作时王砚被放到的位置。连按 E 的每一步都有单独的实物反馈。

| ID | 互动 | 输入 | 位置（锚点） | 站位 | flag | 动作 `CH_WangYan_1941@` | 实物反馈 |
|---|---|---|---|---|---|---|---|
| A1 | 净手 | 按住 1.6 s | `A4_WashBasin/Basin` (3.6, 0.6, 8.2) | 盆的 `ANCHOR_Use` (3.6, 0, 8.75) | `a4_hands_clean` | `A4_WashHands` | 水花，手巾取下擦手再挂回 |
| A2 | 点香 | 连按 3 | `ANCHOR_A4_Incense` (0, 1.9, -1.9) | `ANCHOR_A4_Incense_Stand` | `a4_incense` | `A4_LightIncense` | 三炷香按中、左、右顺序出现，每炷一缕 `IncenseSmoke` |
| A3 | 告祖 | 按住 2 s | 牌位前 (0, 1.2, -1.1) | `ANCHOR_pray` (0, 0.9, -0.5) | `a4_told_ancestors` | `KneelPray` | 字幕「二十六世孙王砚，回来了」，族老抬手 |
| A4 | 请谱 | E | `ANCHOR_A4_Altar` (-1.05, 2.04, -3.38) | `ANCHOR_A4_Altar_Stand` | `a4_book_taken` | `A4_TakeBook` | 旧谱从供桌移到王砚胸前（`A4_Carry`） |
| A5 | 展谱 | E | `ANCHOR_A4_Desk` (9.02, 1.16, -5.0) | `ANCHOR_A4_Desk_Stand` (8.27, 0.35, -5.0) | `a4_book_open` | `A4_OpenBook` | 谱落到书案，谱序页 `Page_Loose_01` 滑出 |
| A6 | 读谱序（可选，F） | E / F | 书案 | 同 A5 | `a4_preface_read` | `A4_TurnPage` | 页面面板显示 `T_A4_Preface_D`，族老 `A4E_FlipLedger` |
| B1 | 验页 | 连按 3 | 书案 | 同 A5 | `a4_pages_checked` | `A4_TurnPage` | 浮签 `Slip_01..03` 夹上，红绳出现，面板显示 `T_A4_BanXin_D` |
| B2 | 辨墨（可选，F） | 按住 2.4 s | 书案 | 同 A5 | `a4_ink_clue` | `A4_InspectPageLoop` | 放大镜挂到右手，面板显示 `T_A4_FatherPage_D` |
| B3 | 补纸 | 连按 3 | `ANCHOR_A4_Press` (9.02, 1.16, -5.42) | (8.27, 0.35, -5.35) | `a4_patched` | `A4_BrushPaste` | 第 1 步拆旧线（谱的 `Thread` 隐藏），`Patch_01..03` 贴到谱上 |
| B4 | 压平 | 按住 2.6 s | 同 B3 | 同 B3 | `a4_pressed` | `A4_PressPage` | 压书板和两块镇石盖到谱上 |
| B5 | 缝线 | 连按 4 | `ANCHOR_A4_Stitch` (9.02, 1.16, -4.62) | (8.27, 0.35, -4.7) | `a4_sewn` | `A4_StitchBook` | 锥子、针、线板依次到书脊；第 4 步新线出现，压书板放回 |
| B6 | 题签 | 按住 2.4 s | `ANCHOR_A4_Seal` (8.9, 1.16, -4.38) | (8.27, 0.35, -4.55) | `a4_titled` | `A4_WriteTitleLoop` | 毛笔挂到右手，题签从无到有，`InkBleed` |
| B7 | 钤印 | 连按 3 | 同 B6 | 同 B6 | `a4_sealed` | `A4_Seal` | 印蘸泥，落到谱上（印痕出现，`StampPuff`），再提起放回；之后谱回到手上 |
| C1 | 装匣 | E | `ANCHOR_A4_Case` (-1.0, 1.45, -13.5) | `ANCHOR_A4_Case_Stand` | `a4_cased` | `A4_PressPage` | 匣盖绕后沿铰链翻开 105°，谱放进 `ANCHOR_Book`，盖合上 |
| C2 | 包油布 | 按住 1.8 s | 同 C1 | 同 C1 | `a4_oiled` | `A4_WrapCloth` | `Cloth`（摊开）换成 `Cloth_Wrapped` 和 `Tie`（包好） |
| C3 | 选藏点 | E，然后按 1 / 2 / 3 | `ANCHOR_A4_HideChoice` (0, 0.6, -11.6) | — | `a4_hiding_place` | `WatchLoop` | 三选一面板（风险 / 页损），族老 `A4E_PointHide`；谱包上手，暗记出现 |
| D1 | 移供桌 | 按住 1.4 s | `INT_Table` (8.83, 0.6, -13.6) | `ANCHOR_Table_Push` | `a4_wall_moved` | `A2_PushLoop` | 条案推到 `ANCHOR_Table_Pushed`（-Z 方向 1.9 m） |
| D2 | 抽松砖 | 连按 5 | `INT_Brick_03` (9.14, 1.42, -13.6) | `A4_Stand_Wall` (8.62, 0.6, -13.6) | `a4_wall_open` | `A4_PullBrick` | 第 k 块砖滑到 `ANCHOR_Brick_0k_Out`（0.3 m），扬灰，再落到砖堆 |
| D3 | 放谱 | E | 夹墙 `ANCHOR_Hide` (9.4, 1.23, -13.6) | 同 D2 | `a4_wall_placed` | `A4_PressPage` | 谱包滑进墙洞 |
| D4 | 封砖 | 连按 5 | 同 D2 | 同 D2 | `a4_wall_sealed` | `A4_PullBrick` | 按 05 到 01 回砖，撒灰，条案推回原位挡住 |
| E1 | 取井绳 | 按住 1.4 s | `INT_Rope` (0.9, 0.85, -8.28) | `ANCHOR_Rope_Use` | `a4_well_rope` | `A2_PullString` | 立柱上的绳盘收走 |
| E2 | 系桶 | E | `Bucket` (0, 0.43, -8.3) | `A4_Stand_Well` (1.3, 0, -8.4) | `a4_well_bucket` | `A4_WrapCloth` | 谱包挂到 `ANCHOR_Bucket_Case`，成为吊桶的子物体 |
| E3 | 放谱 | 按住 4 s | 辘轳摇把 (-1.0, 1.05, -8.4) | `ANCHOR_Crank_Stand` | `a4_well_placed` | `A4_LowerBucketLoop` | 下放进度跟着按住进度走：桶降到暗钩高度，井绳拉长，辘轳转 900° |
| E4 | 下井 | E | `ANCHOR_Climb_Down_Top` (0, 0.72, -8.2) | 脚本攀爬 | `a4_well_hook` | `A4_ClimbLadderLoop` | 下到 `Climb_Down_Bottom`，桶挂上 `ANCHOR_Hook`，再爬回井台 |
| E5 | 盖井 | 连按 3 | `ANCHOR_Lid_Closed` (0, 0.72, -8.4) | 同 E2 | `a4_well_covered` | `A2_PushLoop` | 井盖从斜靠转到盖好，压石到 `ANCHOR_LidStone_Placed`，撒土 |
| F1 | 搬梯 | 按住 1.4 s | `ANCHOR_Ladder_Stored` (6.82, 0.9, -5.6) | (6.02, 0.9, -5.6) | `a4_plaque_ladder` | `A2_CarryLoop` | 梯子从西墙移到匾下（位置和旋转一起变） |
| F2 | 卸匾 | E | `ANCHOR_Ladder_Bottom` (-0.9, 0.9, -4.45) | 脚本攀爬 | `a4_plaque_off` | `A4_ClimbLadderLoop`，然后 `A4_LiftPlaque` | 爬到 `ANCHOR_Climb_Top`（2.6 m），匾绕上沿掀起 28°，扬灰 |
| F3 | 放谱 | E（在梯上） | 匾后 `ANCHOR_Hide` (0, 4.0, -6.05) | 梯上 | `a4_plaque_placed` | `A4_PressPage` | 谱包侧放（绕 Z 转 90°）进匾后槽 |
| F4 | 复位 | E（在梯上） | `INT_Plaque_Lift` (0, 3.88, -5.9) | 梯上 | `a4_plaque_back` | `A4_LiftPlaque` | 匾落回，扫灰，下梯，梯子搬回西墙 |
| G1 | 熄灯 | E | 香案油灯 `A4_Lamp_Hall` | `ANCHOR_A4_Incense_Stand` | `a4_lights_out` | `IncenseBow` | 三盏灯的火苗、粒子和点光全灭，光照切到「暗」，族老躲到柴堆后 |
| G2 | 掩门 | 连按 2 | 门内 (0, 1.5, 17.35) | `ANCHOR_A4_Answer` (0, 0, 16.6) | `a4_door_half` | `A2_PushLoop` | 门扇从 -90° 转到 -35°（半掩），再到 -4°，门闩落到 `ANCHOR_A4_DoorBar_Set`；日军到门外 |
| G3 | 应答 | 按住 2.6 s | 同 G2 | 同 G2 | `a4_answered` | `AttentionLoop` | 门被推开，门闩落地，`A4J_EnterDoor`，三人走进天井，手电扫照（`A4J_FlashSweepLoop` 和 `Flashlight`） |
| G4 | 引开 | E | `INT_Basket` (6.75, 0, 3.6) | `ANCHOR_A4_Basket_Stand` | `a4_distracted` | `Push` | 竹筐倒地，扬灰；日军去偏厅 `A4J_FlipTable` / `A4J_FlipBook`（匾后线另加 `A4J_LookUpPlaque`），然后 `A4J_Leave` |
| G5 | 回看 | 按住 1.6 s | 所选藏点的 `ANCHOR_Use`（失败时在柴堆后） | — | `a4_hide_checked` | `A4_SearchRubbleLoop` | 抹灰，黑场转到 4/29 |
| T1 | 提前转移（分支，不计入 40） | 按住 2 s | 所选藏点的 `ANCHOR_Use` | — | `a4_transfer` | `A4_SearchRubbleLoop` | 谱包移到 `ANCHOR_A4_HideBreath`，页损 +1；被盘问；`A4J_PasteSeal`，封条出现 |
| H1 | 翻瓦 | 连按 3 | `A4_Debris/Beam_Broken`（月台，压着散页 05） | — | `a4_rubble_moved` | `A4_SearchRubbleLoop` | 瓦片、断梁、木板依次挪开，扬尘 |
| H2 | 拾页 ×12 | 每张按 E | `ANCHOR_search_page_01..12` | — | `a4_pages_found` | `A4_PickPage` | 散页托到胸前，高亮环 `NOCOL_HL_Page_NN` 熄灭；损坏的页拾起时有提示 |
| H3 | 辨页 | 连按 3 | `ANCHOR_A4_RuinDesk` (0, 1.46, -13.5) | `ANCHOR_A4_RuinDesk_Stand` | `a4_pages_sorted` | `A4_TurnPage` | 拾回的散页按页号分三批排到长案上，面板显示 `T_A4_BanXin_D` |
| H4 | 找照片 | 连按 2 | `ANCHOR_search_photo` (6.2, 0.6, -16.6) | — | `a4_photo_found` | `A4_PickPage` | 擦灰后取起纸袋，面板显示 `T_A4_PhotoBack_D` |
| H5 | 读信 | E | `ANCHOR_search_letter` (-2.1, 1.05, -2.6) | — | `a4_father_truth` | `WatchLoop` | 信被拿起，高亮熄灭，面板显示 `T_A4_Letter_D`，配字幕 |
| H6 | 收匣 | 按住 2 s | `A4_RuinCase`（信旁的樟木匣） | — | `a4_case_returned` | `KneelPray` | 长案上的散页回到匣里，进入结局 |

**输入**：WASD 移动，鼠标转镜头，E 互动；按住 E 时屏幕上有进度条，松手进度会回退。连按 E 的提示里显示「n/步数」。F 用来做可选的细看（A6、B2），Tab 打开文化词条，V 切换俯视（同时隐藏 `ROOF_*`）。行话提示只占一行：靠近互动点时显示，完成后在右上角停 4.5 s，不弹窗，也不打断操作。

### 4.7 人物演出

人物摆放和动作播放都复用 A 的 `Act1ClanActor`：`PlayFor` / `Hold` 播放动作，位移时自动驱动 Speed 参数并转向；导演通过补间来移动人物。

- **族老**（冬装）：开局站在香案旁。A6 时播 `A4E_FlipLedger`，B7 之后到后堂等候，C3 时播 `A4E_PointHide`。搜祠时提灯（`A4E_HoldLampLoop`），熄灯后躲到柴堆后（`A4C_HideLoop`）。4/29 在月台上哭（`A4C_CryLoop`）。
- **搜查兵 A / B + 军官**：G2 之后出现在门外。G3 进门：B 播 `A4J_EnterDoor`，A 一边扫手电一边走到天井，军官说出第一幕那句「我喜爱中国文化」。G4 之后两人去偏厅，分别 `A4J_FlipTable`、`A4J_FlipBook`，匾后线时 A 加播 `A4J_LookUpPlaque`；最后 `A4J_Leave`。搜祠失败时，他们沿东廊往后堂走，夹墙线时 B 还会贴墙听（`A4J_ListenWallLoop`），走时贴封条（`A4J_PasteSeal`）。
- **爬梯和下井**：`A4_ClimbLadderLoop` 是原地动作。脚本会关掉 CharacterController，按每 48 帧（2 s）0.6 m 的速度在两个锚点之间移动根节点，到了再交还控制。

### 4.8 转场与第三幕接入（A 代码里的改动，都标了 `// [B] Act4 hook`）

| 文件 | 改动 |
|---|---|
| `Assets/_Project/Scripts/Story/Act1Director.cs` | `CampaignProgress` 加 `public const string Act4Scene = "Act4_1941";` |
| `Assets/第三幕/Scripts/Act3Director.cs` | 结局模式按 **T** 调用新方法 `EnterAct4()`：`Act4Handoff.FromAct3(endingId, endingTitle, genealogy, namesRecorded)`、`Act4State.Reset()`、`Act4Transition.Enter(CampaignProgress.Act4Scene)`；结局面板的提示改为「按 R 重开八波 · 按 T 进入第四幕（1941 藏谱）」 |
| `ProjectSettings/EditorBuildSettings.asset` | 在 `Act3_1560` 后面插入 `Assets/第四幕/Scenes/Act4_1941.unity` |

`Act4Transition.Enter` 的时间轴（策划案 §7.1）：0—0.4 s 黑场；0.6—1.8 s 全屏显示 1941 谱页 `A4_PageCard`，墨迹从页面中间洇开；1.8 s 激活异步加载好的 `Act4_1941`；之后 0.6 s 谱页淡出，再淡入 0.5 s。转场期间 `Act4Transition.Busy` 为真，第三幕和第四幕都不接收输入。进入第四幕后，Intro 第一句旁白会引用第三幕的结局标题。

第四幕到第五幕：结局卡上按 **T** 调用 `Act4Transition.Enter("Act5_1945", "民国三十四年", "民國三十四年")`。谱页上墨迹洇出「民國三十四年」，异步加载 `Act5_1945`（2026-12-03 第五幕已接入，见 [act5_assets.md](act5_assets.md)）；第五幕开场 `Act5Handoff.FromAct4()` 读 `Act4Handoff.Commit()` 写好的交接。

### 4.9 运行

菜单：
- 入谱 > 第四幕 > 生成第四幕场景（1941 藏谱）
- 入谱 > 第四幕 > 打开第四幕并开始 / 只打开场景
- 入谱 > 第四幕 > 流程探针（四条路线 + 可走性）
- 入谱 > 第四幕 > 场景截图（Docs/images/act4）
- 入谱 > 第四幕 > 锚点对照自检
- 入谱 > 特效 > 只生成第四幕特效

命令行（编辑器关着时用；`T` 是团结可执行文件，见 CLAUDE.md）：

```bash
T=/Applications/Tuanjie/Hub/Editor/2022.3.62t18/Tuanjie.app/Contents/MacOS/Tuanjie; P="$PWD/Project_rupu"
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.RupuVfx.BuildAct4CLI -logFile Builds/logs/a4_vfx.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act4SceneBuilder.CreateCLI -logFile Builds/logs/a4_build.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act4FlowProbe.ProbeCLI -logFile Builds/logs/a4_probe.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act4LayoutProbe.DumpCLI -logFile Builds/logs/a4_layout.log </dev/null
$T -batchmode -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act4Shots.CaptureCLI -logFile Builds/logs/a4_shots.log </dev/null   # 截图不要加 -nographics
```

完整战役流程：第三幕结局按 T → 第四幕。也可以直接打开 `Act4_1941` 单独玩，这时 Intro 不显示第三幕的结局。

### 4.10 探针结果（`Act4FlowProbe.ProbeCLI`，2026-12-01；Play 模式冒烟见 §4.12）

```text
== 路线 wall / 搜祠 success / 照片 True / 信 True        本周目互动 31 个
   交接：hiding_place=wall pages_lost=2 father_truth=True father_photo=True recovered_pages=10 shrine_sealed=False
== 路线 well / 搜祠 fail_inside（应答后、引开前到时）/ 照片 True / 信 True   本周目互动 31 个
   交接：hiding_place=well pages_lost=5 father_truth=True father_photo=True recovered_pages=7 shrine_sealed=True
== 路线 plaque / 搜祠 success / 照片 True / 信 False      本周目互动 30 个
   交接：hiding_place=plaque pages_lost=1 father_truth=False father_photo=True recovered_pages=11 shrine_sealed=False
== 路线 wall / 搜祠 fail_door（门外就到时）/ 照片 False / 信 False   本周目互动 27 个
   交接：hiding_place=wall pages_lost=3 father_truth=False father_photo=False recovered_pages=9 shrine_sealed=True
✓ 40 个互动点全覆盖　✓ 场景互动点 39 + 12 张散页 + T1　✓ 35 个 A4 动作状态齐全　✓ 每个点一行行话（≤40 字）
== 可走性（0.25 m 网格，胶囊 r0.3 h1.75，台阶 0.42）
   完整祠：可站格 7640，从起点走得到 7526；破祠：可站格 7886，走得到 7717；两处都走不出外墙；所有站位 / 互动范围都走得到
[A4FlowProbe] PASS 四条路线 + 40 点 + 可走性（366 项检查）
```

每一步除了检查 flag，还检查实物状态：谱在手上 / 书案上 / 匣里，压书板的位置，印痕，油布包好，5 块砖抽出后又回位，条案推开后又推回，谱包在墙洞里，井绳收走，谱包在吊桶里，桶放下后挂上暗钩，井盖盖上，梯子靠到匾下后又搬回，匾掀起后复位，灯灭，门半掩，竹筐倒下，封条有无，搜查队离开，高亮环全熄，12 页拾起，找回页数等于 12 减页损，以及交接字段。可走性检查同时生成调试图 `Builds/logs/a4_walk_{intact,ruin}.png`（绿 = 走得到，红 = 站得下但走不到）。

### 4.11 截图（`Act4Shots`，第三人称 + 俯视，完整祠 + 破祠）

截图在编辑器里拍，Animator 手动推一帧，所以人物有姿势；粒子预先模拟 3 s。

| | |
|---|---|
| ![完整祠 · 第三人称：王砚跪在香案前，族老在旁](images/act4/scene_intact_thirdperson.jpg) | ![完整祠 · 俯视（屋顶隐藏）](images/act4/scene_intact_topdown.jpg) |
| ![破祠 · 第三人称：4/29 清晨从门厅进来](images/act4/scene_ruin_thirdperson.jpg) | ![破祠 · 俯视](images/act4/scene_ruin_topdown.jpg) |
| ![偏厅书案：补纸、压书板、针线、文房、印、浮签、油灯](images/act4/scene_intact_desk.jpg) | ![后堂西墙夹墙 + 条案](images/act4/scene_intact_rear_wall.jpg) |
| ![后天井：井、辘轳、斜靠的井盖](images/act4/scene_intact_well.jpg) | ![正厅大匾；西墙靠着竹梯](images/act4/scene_intact_plaque.jpg) |
| ![门厅看天井](images/act4/scene_intact_courtyard.jpg) | ![破祠正厅前](images/act4/scene_ruin_hall.jpg) |

### 4.12 Windows 构建

用 `Tools/mac/build_win.sh` 打 Windows x64 Mono 开发包，结果「构建 Succeeded　错误 0　警告 32　大小 278 MB」，输出到 `Builds/Windows/Rupu.exe`。`build_info.txt` 里的场景顺序是：Act1_ROC、Act2_1560、Act3_1560、**Act4_1941**、Map_Yongchang_ROC、Act1_1941、Map_Yongchang_MING。还没有在 VM 里冒烟测试。

**Play 模式冒烟**（`Act4PlaySmoke.RunCLI`）：在编辑器里真正进入 Play，用 `Act4Transition.Enter("Act4_1941")` 走一遍谱页转场和异步加载，然后实时跑匾后线（补间按真实时间计时，搜祠时等日军走完），一直到结局。结果是 `PASS`，控制台 **0 个错误**。第一次跑的时候报了几千条「Particle Velocity curves must all be in the same mode」，原因是已有特效 `PF_VFX_StampPuff / RamDust / Snow / WaterFlow` 的速度曲线三轴模式不一致。已在 `RupuVfx.cs` 里改成同一模式并重新生成，这 4 个预制体有变动。

---

## 5. 验收

对照两份文档的 §8。✅ 表示已做到且探针或截图验证过，⚠️ 表示有占位或打了折扣，⏸ 表示没做或依赖后续。

**策划案 §8**

- ✅ 40 个互动点都有位置、动作、文化说明（一行行话）和 flag（§4.6，场景里每个点都是一个 `Act4Interactable`）。
- ✅ 单周目至少能触发 22 个互动：探针四条路线分别是 31、31、30、27 个。
- ✅ 净手→告祖→请谱→验页→补纸→缝线→题签→钤印→装匣这条链完整，必须按顺序做，跳不过去；只有 A6 读谱序、B2 辨墨两步「细看」可以跳过。
- ✅ 三条藏点线的操作不同（推桌抽砖 / 系桶摇辘轳下井 / 搬梯上梯托匾），页损分别是 2、4、1。
- ✅ 搜祠有失败、提前转移和被盘问的分支，失败会贴封条、页损 +1。探针覆盖了门外失败、进门后失败两种情况。
- ✅ 废墟里 12 张散页、照片、信都能找到，并有高亮环。
- ⚠️ 第三幕到第四幕没有硬切：谱页 match cut 加墨迹，异步加载并在 1.8 s 激活。但谱页和墨迹是 IMGUI 全屏贴图，不是 3D 镜头拉远；转场里的雨声、翻纸声、皮靴声还没有做。
- ⚠️ 第四幕给第五幕留下了页损、照片、真相、找回页、封条和毁损程度（`Act4Handoff`）。「翻到 1945 那一页」的转场已经做了；2026-12-03 起会真正加载第五幕 `Act5_1945`。
- ✅ 没有八波战斗，也没有任何战斗。
- ✅ 文化说明不写成百科、不打断操作：每条一行，不超过 40 字，只出现在提示条和右上角，不弹窗。只有 C3 选藏点和被盘问会停下来等玩家选择或继续。

**建模与场景方案 §8**

- ✅ `Act4_1941.unity` 可以从头走到尾，不读旧场景：探针四条路线都跑到了 Ending；可走性网格检查确认所有站位都走得到。
- ✅ 净手到装匣的链完整（同上）。
- ✅ 夹墙、井、匾后三条线操作不同，页损 2、4、1。
- ✅ 搜祠有成功、失败和提前转移三种结果。
- ✅ 12 张散页、照片、信都能找到。
- ✅ 40 个互动点都有 ID、位置、文化说明和 flag。
- ✅ 第三幕到第四幕没有硬切；第四幕到第五幕有谱页翻页并异步加载第五幕（2026-12-03 接入）。
- ✅ 没有八波战斗。
- ✅ 所有文化提示都不打断操作。
- ✅ 1941 冬季人物、日军搜查、雪 / 灰特效至少有 P0 占位：4 个冬装人物都已放进场景并有演出，8 个特效都在用。

**其他说明**

- ⚠️ **UI**：§5.1 的 9 套 UI（Ritual、PageInspect、Binding、HideChoice、Search、Ruin、Photo、Codex、Transition）现在都是 IMGUI 占位，有目标栏、提示条、进度条、页面面板、三选一、搜祠计时条、词条和结局卡，但没有美术。
- ⏸ **音频**：§5.4 的 10 种声音（雨、风、纸翻、墨滴、穿线、落印、砖石、井水、皮靴、枪栓）都没做。动画事件（`PageTurn`、`Stitch`、`Tie`、`Stamp`、`Knock`、`Splash` 等）已经通过 `RupuAnimEventRelay.OnEvent` 发出，接上 AudioSource 就能用。
- ⚠️ **手动通关**：方案 §7 第五步要求「手动通关 2 次，确认不穿模」。目前只做了编辑器探针和截图，还需要在编辑器 Play 和 Windows 包里各实际玩一遍。

---

## 6. 遗留问题

1. **`ENV_Shrine_Ruin_1941` 的碰撞缺正厅地台**：破祠的 `COL_Hall` 在正厅范围（x ±7.4，z -6.9..2.4）只有 0 m 的地面，没有 +0.9 m 的地台。玩家会陷进正厅地面，月台和正厅之间也走不通。场景生成器现在对照完整祠的地面高度，自动补一块顶面 0.9 m 的盒子碰撞 `COL_A4_RuinHallFloor`（日志会打印补了多少格）。建模侧应该在 `rupu_a4_env.py` / `rupu_act45.py` 的破祠碰撞里补上正厅地台，补好之后生成器检测到没有差异，就不会再补。
2. **后天井太窄**：井台前只有约 0.3 m 空地（正厅后廊 0.9 m 地台的边缘直接落到天井），`ENV_Hide_Well` 的 `ANCHOR_Use`、`ANCHOR_Climb_Down_Top` 一带几乎站不下人。E2 / E5 的站位已经改到井东侧。如果要让井台前能站人，需要建模侧把井往后挪，或者给后廊地台加台阶。
3. **倒放动作**：`A4_PullBrick` 和 `A4_LiftPlaque` 本应倒放来表示回砖和匾复位（D4、F4）。现在正放代替：Animator 的状态没有速度参数，脚本也不能对单个 CrossFade 设负速度。要倒放，可以在控制器里给这两个状态加 speed = -1 的副本状态（例如 `A4_PullBrick_Rev`）。
4. **放谱、装匣没有专门动作**：C1、D3、F3 借用 `A4_PressPage`（双手往下放），E2 借用 `A4_WrapCloth`，F1 借用 `A2_CarryLoop`，G1 借用 `IncenseBow`，G3 借用 `AttentionLoop`。
5. **托物**：谱和谱包托在胸前的一个空物体 `A4_Carry` 上，不跟手骨，走路时会和摆臂有些穿插。放大镜和毛笔是真的挂在 `SOCKET_Hand_R` 上，但没有为握姿调局部旋转。
6. **人物移动是直线补间**：搜查队和族老在路点之间直线插值，不走导航网格，转弯处可能穿过柱子或屏风。族老在阶段切换时是瞬移到下一个站位的（瞬移时玩家都在别处）。
7. **完整祠的光照**：室内只靠环境光和几盏点光；URP 每个物体最多受 4 盏附加光，祠堂外壳是一整块网格，所以不同地方的明暗会跳。截图里正厅偏暗、偏暖，以后建议改成烘焙光照或光照探针。
8. **`A4_RuinCase` 的位置**：破祠里匣子放在 `ANCHOR_search_case` 旁边 0.7 m，没有用破祠资产里自带的翻倒空匣（那个是静态网格，不能动）。H6 收匣时散页飞进这个新放的匣子。
9. 门闩落地、被撞断都只是简单位移；`A4J_FlipTable` 只播动作，书案不会真的翻倒。
