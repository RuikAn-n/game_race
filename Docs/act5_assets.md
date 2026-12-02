# 第五幕 · 1945 修谱与巡游：资产与团结接入

依据三份文档（已整理进 `Docs/`）：
[入谱_第五幕_修谱与巡游_策划案_v1.md](入谱_第五幕_修谱与巡游_策划案_v1.md)（50 个互动点里的 36 个主线、三个名字、10 结局、转场）、
[入谱_第五幕_文化场景与人物细化_v1.md](入谱_第五幕_文化场景与人物细化_v1.md)（14 个小人物互动、文化场景五段、P1 道具 / 人物 / 动作）、
[入谱_第五幕_建模与场景方案_v1.md](入谱_第五幕_建模与场景方案_v1.md)（场景四个根、新增模型 / 动作 / UI / VFX、技术结构、验收）。

原则同方案 §0：**第五幕不新建一座城**。祠堂内景、汤和庙、庙前广场、巡游主街、环海楼、城墙、店铺、1945 王砚 / 王秉之 / 巡游群众 A—F、
修谱长案、文房、印、终版族谱、三牲、旗、龙灯、锣鼓、6 个 A45 动作都是已有资产，没有重做；B 这边补的是修谱 / 路祭 / 巡游缺的小件、
把它们拼成一个可走场景的地面与河道、小人物、动作、文字贴图和特效。团结侧新建 `Assets/第五幕/`：一个可玩场景 `Act5_1945.unity`，
50 个互动点全部接上，有状态机、巡游队伍、转场、10 结局和流程探针；第四幕结局按 **T** 直接进入第五幕。

| 类别 | 数量 | 生成器 / 位置 |
|---|---:|---|
| 新道具 `PROP_A5_*` | 32（P0 6 + P1 8 + 文化 P1 12 + 互动补件 6） | `Tools/blender/rupu_a5_props.py` → `Assets/Art/Props/` |
| 场景件 `ENV_A5_*` | 4（地面河道院墙、河埠、旗台、1945 祠堂陈设） | `Tools/blender/rupu_a5_env.py` → `Assets/Art/Environments/` |
| 人物 | 14（小人物 11 + 群众 G/H + 王砚雨戏变体） | `Tools/blender/rupu_a5_cast.py` → `Assets/Art/Characters/` |
| 动作 `CH_WangYan_1941@A5*` | 37（王砚 P0 12 + 文化 12 + 王秉之 4 + 群众 9） | 同上，事件 / 循环写在 `Data/anim_events.json` |
| 文字贴图 `T_A5_*` | 55 | `Tools/blender/rupu_a5_text.py`（包装配方，含 8 个已有资产换字） |
| 特效 `PF_VFX_A5_*` | 8 | `RupuVfx.BuildAct5()` → `Assets/Art/VFX/` |
| 布局 + 锚点 JSON | 1 | `Data/act5_anchors.json`（`rupu_a5_env.py --anchors` 生成，不手改） |
| 场景 + 玩法 | 1 场景 / 9 个运行时脚本 / 6 个编辑器脚本 | `Project_rupu/Assets/第五幕/` |

**快速运行**：团结菜单「入谱 > 第五幕 > 打开第五幕并开始」。完整战役：第四幕结局按 T。命令行见 §5.8。

![第五幕全景俯视：西头汤和庙 + 河埠，中间主街和祠堂，东头城墙上的环海楼](images/act5/scene_topdown_all.jpg)

---

## 1. 新增道具（`PROP_A5_*`）

约定同第四幕：1 unit = 1 m，正面 Blender -Y（团结 +Z），原点在底面中心；贴墙件（`PROP_A5_SeekWall`、`PROP_A5_OldSlogan`）原点在贴墙面
y=0 的底边中点，几何全在 -Y 一侧。会动的部件是固定名字的子物体，子物体原点 = 枢轴（手持件在握点、灯在提钩、旗杆在杆底、梁在中点）。
`ANCHOR_*` 站位 / 手位 / 放置点，`FX_*` 特效挂点，`NOCOL_*` 不加碰撞，`COL_*` 只做碰撞。要贴字的面都是 0..1 平面 UV（字由 `rupu_a5_text` 贴）。
材质前缀 `M_A5P_*`，颜色写在 Base Color，取自 CLAUDE.md 色板、低饱和。三角面都远低于 Props 3k 上限。

![第五幕新增道具（按名字排序）](images/act5/props.jpg)

### 1.1 P0（方案 §3）

| 资产 | 三角面 | 说明（子物体 / 枢轴 / 锚点） | 预览 |
|---|---:|---|---|
| `PROP_A5_RiverLantern` | 240 | B6 / G2 中元河灯（300 面以内）：Base 八瓣莲花纸座（浮在水上，原点 = 底面中心）、Paper 四方纸灯罩（四面 0..1 UV 写字）、Candle 小红烛（原点在烛底）、FX_Candle 烛焰挂点。ANCHOR_Hold 双手捧灯的位置。整盏放上水面即可（底面 = 水面）。 | [图](images/act5/preview/PROP_A5_RiverLantern.png) |
| `PROP_A5_FlagMendKit` | 758 | C2 补旗套件（400 面以内）：Needle 大号缝旗针（原点在针中）、Thread 红线团 + 线头（原点在线团底）、Patch 补布（新布，0..1 UV，平放；补到旗上时整块移过去）、Scissors 剪刀（原点在轴钉）。ANCHOR_Use 站在旗案前的位置（-Y 0.55 m）。 | [图](images/act5/preview/PROP_A5_FlagMendKit.png) |
| `PROP_A5_IncenseTray` | 220 | B2 上香 · 香盘 / 香筒（250 面以内）：Tray 朱漆圆香盘（内置竹香筒、一只小炉），Incense_01..03 三炷线香（原点在香脚，竖立在香筒里，取出插到大香炉 PROP_A5_IncenseBurner 的 ANCHOR_Insert），Ash 小炉里的香灰（可隐藏 / 加厚）。FX_Tip_01..03 香头。 | [图](images/act5/preview/PROP_A5_IncenseTray.png) |
| `PROP_A5_ProcessionPlacard` | 126 | E1 起驾 · 巡游牌 / 引路牌（350 面以内）：Pole 2.6 m 朱杆（原点在杆底），Board 牌面（竖长 0.52 × 1.0，黑底金边框，正面 0..1 UV写「永昌堡 中元巡境」，背面同字镜像），Tassel 牌下两角红穗。ANCHOR_Grip 双手握杆处 1.1 m。 | [图](images/act5/preview/PROP_A5_ProcessionPlacard.png) |
| `PROP_A5_StreetAltar` | 478 | E3 路祭复礼 · 路祭小案（500 面以内）：Table 方桌 0.9 × 0.6 × 0.82，Cloth 红桌围（正面一块 0..1 UV 写「路祭」，原点在桌面前沿），Censer 小铜炉（原点在炉底），Candle_L/R 红烛（原点在烛台底）。ANCHOR_Kneel 跪拜位、ANCHOR_Use 站位、ANCHOR_Eulogy 祭文放置点、ANCHOR_Bowl 空碗位（空椅放在桌左侧，见 PROP_A5_MourningChair）。FX_Incense、FX_Candle_L/R。 | [图](images/act5/preview/PROP_A5_StreetAltar.png) |
| `PROP_A5_GenealogyCloth` | 220 | A3 展谱 / A5 压平 · 修谱垫布（200 面以内）：Felt 深灰毛毡 0.72 × 0.48（铺在 ENV_RepairTable 的毡上再加一层，原点在底面中心），Ruler 铜镇尺（原点在尺底中心），Weight 两块方镇石合成一件（原点在底中心）。ANCHOR_Book 谱摊开的位置（毡中心偏后）。 | [图](images/act5/preview/PROP_A5_GenealogyCloth.png) |

### 1.2 P1（方案 §3.1；`NPC_ParadeCrowd_G/H`、`CH_WangYan_1945_Rain` 在 §3 人物里）

| 资产 | 三角面 | 说明（子物体 / 枢轴 / 锚点） | 预览 |
|---|---:|---|---|
| `PROP_A5_LanternString` | 916 | 跨街灯笼串（模块化，跨 6.4 m 街）：Line 两端钩 + 下垂麻绳，Lantern_01..05 五盏红灯笼（各自原点在提钩，可单独亮灭），FX_Lantern_01..05 灯心。原点在跨中地面；两端挂点在 x = ±3.2、高 4.4 m，中点垂到 4.0 m。整件 NOCOL_ 不加碰撞。 | [图](images/act5/preview/PROP_A5_LanternString.png) |
| `PROP_A5_Firecracker` | 572 | E1 起驾鞭炮挂点：Pole 3.0 m 竹竿斜插在石墩里（原点在墩底），String 一挂鞭炮（原点在竿梢挂钩，1.4 m 长，红纸卷两列交错），Fuse 引线（String 末端），FX_Firecracker 鞭炮中段（炸响 / 烟），FX_Fuse 引线头。ANCHOR_Light 点引线的站位。 | [图](images/act5/preview/PROP_A5_Firecracker.png) |
| `PROP_A5_FlagPatch` | 164 | C2 / G11 残旗补丁 · 姓氏贴布：Patch_01..03 三块不同颜色的方补（新红 / 旧红 / 靛蓝，平放，0..1 UV），Patch_Name 圆形姓氏贴布（白底，0..1 UV 写「王」），NOCOL_Thread 两段散线。原点在叠放处地面（放旗案上用）。 | [图](images/act5/preview/PROP_A5_FlagPatch.png) |
| `PROP_A5_DragonSpare` | 276 | 龙灯备用节 / 灯面换字：Stand 竹木架（两个 Y 形叉），Seg_Spare 一节备用龙身（与 PROP_DragonLantern 的节同尺寸：直径 0.6、长 0.64，原点在提杆底，平放在架上时杆朝下斜插地），Face_Spare_01..02 两块待换的灯面（0..1 UV，平靠在架边）。D2 接灯 / D3 拼字。 | [图](images/act5/preview/PROP_A5_DragonSpare.png) |
| `PROP_A5_OfferingCover` | 134 | 路祭供桌红围 / 桌裙：套在 PROP_Offering 的 Table（1.6 × 0.7 × 0.86）上。Skirt 三面桌裙（正面下摆分三幅、带黄边，正中一块 0..1 UV 的绣片 Skirt_Face），Runner 桌面红布条（从桌面中线垂到前沿）。原点 = 供桌原点（地面中心）。 | [图](images/act5/preview/PROP_A5_OfferingCover.png) |
| `PROP_A5_RoadMark` | 81 | 巡游路线地标 / 路旗：Stone 方石墩（原点地面，墩顶有插孔），Stake 1.6 m 竹签插在墩里，Flag 三角路旗（0..1 UV 写「巡」，背面镜像）。沿主街每隔 9 m 一件，团结里按 ANCHOR_A5_Route_NN 摆。 | [图](images/act5/preview/PROP_A5_RoadMark.png) |
| `PROP_A5_IncenseBurner` | 782 | B2 上香 · 庙前大香炉（三足双耳鼎式，高 1.25 m）：Burner 炉身 + 三足 + 双耳 + 炉盖狮钮（原点地面），Ash 炉口香灰面（原点在灰面，可升高），ANCHOR_Insert 插香点（灰面中心），FX_Smoke 炉口烟，ANCHOR_Use 上香站位（-Y 0.9 m）。 | [图](images/act5/preview/PROP_A5_IncenseBurner.png) |
| `PROP_A5_CrowdProp` | 245 | 群众手持件（三件并排平放，各自原点在握点，挂 SOCKET_Hand_R 零变换即可：握点在原点、物件朝 +Z）：SmallFlag 小三角旗（0.7 m 竹杆，0..1 UV），HandLantern 提灯（0.8 m 竹竿 + 竿头圆灯笼，FX_HandLantern），PaperFan 蒲扇。 | [图](images/act5/preview/PROP_A5_CrowdProp.png) |

### 1.3 文化场景 P1（文化细化 §7.1）

| 资产 | 三角面 | 说明（子物体 / 枢轴 / 锚点） | 预览 |
|---|---:|---|---|
| `PROP_A5_SewingBasket` | 528 | G1 林阿婆穿针补旗 · 针线篮：Basket 竹编圆篮（敞口，原点地面），Cloth_01 叠好的红布、Cloth_02 搭在篮沿的旧旗角，Scissors 剪刀、Spool 线板（缠白线）、Needle 针（原点在针中）。ANCHOR_Sit 林阿婆坐门槛的位置（+Y 0.45 m，面朝 -Y）。 | [图](images/act5/preview/PROP_A5_SewingBasket.png) |
| `PROP_A5_CarpenterBench` | 472 | G3 陈师傅 · 木匠凳 / 锯 / 凿 / 墨斗：Bench 长条木马凳（1.6 m，原点地面），Plank 凳上一块待刨的新木板，Saw 中式框锯（原点在把手），Chisel 凿子、InkLine 墨斗（原点底面），NOCOL_Shavings 地上的刨花。ANCHOR_Use 站位（-Y 0.6 m）。 | [图](images/act5/preview/PROP_A5_CarpenterBench.png) |
| `PROP_A5_NewTileStack` | 1334 | 祠堂补瓦 · 新瓦 / 旧瓦：Stack_New 一垛新小青瓦（浅灰，侧立码放），Stack_Old 一垛拆下的旧瓦（深、带缺口、歪），Tile_Loose 单片新瓦（原点在瓦中，搬瓦 / 递瓦用）。新旧颜色不一样（文化细化 §2.1）。 | [图](images/act5/preview/PROP_A5_NewTileStack.png) |
| `PROP_A5_ScaffoldSmall` | 1376 | G3 抬梁 · 祠堂小脚手架（竹竿绑扎，2.4 × 1.2 × 3.2 m）：Frame 竖竿 + 横杆 + 斜撑 + 绑绳，Plank_01（1.6 m 高）/ Plank_02（2.8 m 高）两层踏板，Ladder 靠架竹梯，Beam 新梁（4.2 m 杉木，原点在梁中，搁在两只三脚木马 Trestle 上，抬梁时整根升到 ANCHOR_Beam_Up）。ANCHOR_Lift_L/R 两人抬梁站位，ANCHOR_Beam_Up 梁装上去的位置（高 3.4 m）。COL_Scaffold 立杆碰撞。 | [图](images/act5/preview/PROP_A5_ScaffoldSmall.png) |
| `PROP_A5_WaterQueue` | 1324 | G7 递水 / G13 分水 · 排队水桶 / 扁担：Bucket_01..03 三只木桶（原点桶底，01 装满水 Water_01），Pole 扁担（原点在中点，挑水时上肩），Bowl 粗瓷碗（原点碗底，递水时上手），Ladle 竹舀子（搭在 01 桶沿）。ANCHOR_Use 舀水站位。 | [图](images/act5/preview/PROP_A5_WaterQueue.png) |
| `PROP_A5_SeekWall` | 209 | G8 / 文化细化 §2.2 · 寻人墙 / 告示 / 浆糊（贴墙件：原点在墙面 y=0 底边中点，几何在 y<0）：Board 墙上一块旧木告示板（2.4 × 1.4，带小檐），Notice_01..06 寻人启事（0..1 UV，大小不一、有的翘角），Notice_Zhongyuan 中元告示（新贴，一角被雨打湿下垂），PasteBucket 浆糊桶 + Brush 刷子（原点在柄中，放在桶沿）。ANCHOR_Use 站位（-Y 0.8 m）。 | [图](images/act5/preview/PROP_A5_SeekWall.png) |
| `PROP_A5_MourningChair` | 424 | G14 / B5 空椅 · 空碗：Chair 一把旧靠背椅（面朝 -Y，原点地面，椅面 0.46 m），Bowl_01..03 三只空碗（原点碗底；01 在椅面上，02、03 放进 PROP_A5_StreetAltar 或侧案），Chopsticks 一双筷子横在 01 碗口。ANCHOR_Stand 在椅前站一会儿的位置（-Y 0.9 m）。 | [图](images/act5/preview/PROP_A5_MourningChair.png) |
| `PROP_A5_SaltBasket` | 590 | G5 阿秀 · 盐筐 / 秤：Basket_01..02 两只浅竹筐（盛盐，各带盐堆，原点筐底），Scale 杆秤（原点在提纽，秤盘、秤砣是子物体Scale_Pan / Scale_Weight，秤砣可沿杆滑），Scoop 木瓢，SaltPack 一小包盐（草纸包 + 麻绳，原点包底；结局回响里塞给孩子）。ANCHOR_Use 看秤站位、ANCHOR_Hang 秤挂的高度（1.4 m）。 | [图](images/act5/preview/PROP_A5_SaltBasket.png) |
| `PROP_A5_ReturnBundle` | 452 | 返乡铺盖 / 担子（文化细化 §2.2，地上歇着的一副担子）：Pole 扁担（原点中点，上肩时整副抬起），Bundle_F 前头的铺盖卷 + 包袱，Bundle_B 后头的竹筐（锅、碗、破伞），Shoes 一双磨穿的布鞋（沾泥）。原点 = 扁担中点正下方地面。 | [图](images/act5/preview/PROP_A5_ReturnBundle.png) |
| `PROP_A5_Radio` | 254 | 文化细化 §2.1 收音机 / 电池：Radio 1940 年代拱顶木壳台式收音机（布面喇叭、调台窗 Dial 0..1 UV、两只旋钮 Knob_L/R 原点在轴心可转），Battery 一块大干电池（「甲电」）+ Wire 两根线。FX_Sound 喇叭位（断断续续的「日本投降」）。原点地面 / 桌面。 | [图](images/act5/preview/PROP_A5_Radio.png) |
| `PROP_A5_OldSlogan` | 138 | G8 刷旧标语（贴墙件：原点墙面 y=0 底边中点，几何在 y<0）：Slogan_Old 墙上一段日军占领时刷的横标语（2.8 × 0.6，0..1 UV），Lime_Cover_01..03 三段石灰覆盖（每段 1/3 宽、分步显示：刷三下，石灰薄、底下旧字透出），Notice_Red 「慶祝光復」红纸（贴正前歪着，原点在纸中，贴正 = 转回 0°），Bucket 石灰桶 + Brush 长柄石灰刷（原点在握点）。ANCHOR_Use 站位（-Y 0.9 m）。 | [图](images/act5/preview/PROP_A5_OldSlogan.png) |
| `PROP_A5_ChildLantern` | 404 | G12 分灯 / D1 小满点龙珠 · 小灯 / 竹竿：Pole_01 / Pole_02 两根 0.9 m 小竹竿（原点在握点），Lantern_01 圆红灯（挂在 Pole_01 竿头，原点在提钩），Lantern_02 小兔子灯（挂 Pole_02），FX_Light_01/02 灯心。两根并排靠在原点两侧，分给孩子时整组挂 SOCKET_Hand_R。 | [图](images/act5/preview/PROP_A5_ChildLantern.png) |

### 1.4 互动补件（方案没单列，但 50 个互动点要用）

| 资产 | 三角面 | 说明（子物体 / 枢轴 / 锚点） | 预览 |
|---|---:|---|---|
| `PROP_A5_OldFlag` | 234 | C1 / C2 / C4 · 1941 残旗：Cloth 展开的旧旗面（1.0 × 1.4，褪红，旧血渍 + 两处弹孔 + 下角撕缺，0..1 UV；原点在旗面靠杆的上角，挂到旗杆顶的 ANCHOR_Flag 即可），Cloth_Folded 叠成方块的状态（原点底面），Patch_Applied 补上去的新布（默认隐藏，C2 后显示；颜色比旧布鲜，新旧不一样），Box 收旗的旧木匣（原点底面，C1 从旗杆下的匣子里取出）+ Box_Lid（枢轴在后沿）。 | [图](images/act5/preview/PROP_A5_OldFlag.png) |
| `PROP_A5_FlagPoleSet` | 366 | C3 立杆 / C4 升旗 · 旗杆套件：Base 一对夹杆石（1.3 m 高，中间夹缝 0.2 m，两道铁箍孔，原点地面），Pole 6.5 m 新杉木旗杆（原点在杆底；默认斜放在两只木马 Rest 上，立杆 = 移到 ANCHOR_Socket 并转正），Wedge_01/02 两块木楔（原点在楔底，楔紧时打进夹缝），Mallet 木槌（原点在握点），Halyard 升旗绳（原点在杆顶滑轮，立杆后随杆），Flag_Ring 杆顶滑轮环。ANCHOR_Socket 杆底落座点，ANCHOR_Flag 旗面挂点（立杆后杆顶下 0.3 m），ANCHOR_Lift 抬杆站位，ANCHOR_Use 楔紧 / 升旗站位。 | [图](images/act5/preview/PROP_A5_FlagPoleSet.png) |
| `PROP_A5_SignalSet` | 240 | C5 旗语 / 鸣号：Rack 小木旗架（三个插孔，原点地面），Flag_Red / Flag_Yellow / Flag_Blue 三面方令旗（0.9 m 杆，原点在握点，挂 SOCKET_Hand_R），Horn 长铜号（喇叭口朝 -Y，原点在吹口握点）。ANCHOR_Use 站位。 | [图](images/act5/preview/PROP_A5_SignalSet.png) |
| `PROP_A5_Eulogy` | 134 | B4 读祭文 / E3 复礼 · 祭文：Scroll_Rolled 卷好的祭文（黄纸卷 + 红绳，原点卷底），Scroll_Open 展开的祭文（0.5 × 0.3，两端木轴，0..1 UV 竖排祭文；原点在纸中心，双手捧读时挂到两手之间），Tray 托盘（原点底面）。 | [图](images/act5/preview/PROP_A5_Eulogy.png) |
| `PROP_A5_NamelessTablet` | 94 | B5 祭无名者 / G9 擦无名牌位 · 无名牌位：Base 牌座（原点底面），Tablet 新做的木牌（正面 0..1 UV 写「無名義士之位」，原点在牌底），NOCOL_Dust 牌面一层灰（擦拭时逐步隐藏 / 缩小），Cloth 擦布（原点在布中，挂 SOCKET_Hand_R 擦拭）。ANCHOR_Use 站位（-Y 0.55 m）。 | [图](images/act5/preview/PROP_A5_NamelessTablet.png) |
| `PROP_A5_PaperBurner` | 396 | B6 焚纸 · 化纸炉：Basin 铁盆架（三足铁圈 + 铁盆，原点地面），Paper 一摞纸钱 / 元宝（原点在盆底，焚完隐藏），Ash 盆底纸灰（焚后显示），FX_Fire 盆中火 / 烟。ANCHOR_Use 站位（-Y 0.7 m）。 | [图](images/act5/preview/PROP_A5_PaperBurner.png) |

`PROP_A5_LanternString` 是挂件，原点在跨中地面、几何在 3.45—4.4 m 高，导出时会报「最低点不在地面」，属预期；`PROP_A5_OfferingCover`
同理（套在供桌原点上，桌裙下摆离地 6 cm）。

---

## 2. 场景件与布局（`rupu_a5_env.py`）

![四个场景件：地面河道院墙、河埠、旗台、1945 祠堂陈设](images/act5/env.jpg)

| 资产 | 三角面 | 内容 |
|---|---:|---|
| `ENV_A5_Town` | 3.6k（含碰撞） | 整片场景的「胶水」：土地（挖开祠堂地面 x ±10 / z ±18 和河道）、石板铺地（主街 6 m 宽 + 路沿石、祠前、庙前广场、河沿步道、环海门校场）、河道（驳岸、河床 -1.5、水面 `NOCOL_Water` -0.75、青苔线）、北岸石栏（河埠处断开）、外围粉墙黛瓦院墙 + 主街北侧两段院墙（寻人墙 / 旧标语贴在上面）。碰撞 `COL_Town`：地面、河床、石栏、院墙、东城门洞外挡板。原点 = 世界原点 |
| `ENV_A5_RiverBank` | 0.5k | 汤和庙南的河埠头：五级石阶下到比水面高 0.3 m 的踏步平台、两根系船石桩、乌篷小船 `Boat`（原点在水面，G4 拉船整条移动）、缆绳；`ANCHOR_Launch_01..06` 放灯点、`ANCHOR_Use`、`ANCHOR_Boat_Pull / _Moored`、`FX_Water`；平台和台阶两侧有挡人碰撞 |
| `ENV_A5_FlagPlatform` | 0.6k | 环海楼前旗台：8 × 10 m、高 0.45 m 石台 + 正面 / 两侧台阶（斜坡碰撞）、旗座孔 `Socket`、旗案 `FlagTable`、1941 旧旗杆断桩 `OldStump`、四周 8 个旗阵插座；`ANCHOR_Array_01..08`、`ANCHOR_Socket`、`ANCHOR_Table`、`ANCHOR_Muster`、`ANCHOR_Crowd_01..08` |
| `ENV_A5_ShrineSet` | 1.3k | 叠在 `BLD_INT_AncestralHall` 上（同原点）：正厅前檐四条新幡（白「慎終追遠」、红「重光」、红「河清海晏」、白「祭如在」）、东侧新木牌桌（六块浅色新牌 + 无名牌位空位，新旧颜色不一样）、天井 / 正厅地上的香灰木屑纸边、门厅墙角旧砖、前檐梁烟熏；祠堂里全部第五幕锚点 |

**布局**（`rupu_a5_env.py` 的 `PLACEMENTS`，团结世界坐标，x = 东、z = 北）：祠堂在原点、正门朝北（z = 18）；祠前空地往北接东西向主街
（z 28—34，x -47—47，10 段 `ENV_Street_Parade` 转 90° 顺街）；主街两侧 18 间民国店铺和盐铺 `BLD_ROC_SaltShed`；西头 `ENV_TempleFront`（中心 -56, 31，
彩门朝东）+ `BLD_ROC_Temple`，南面河道和河埠；东头城墙（`BLD_Wall_GateBaseL` 城台 + 5 段 `BLD_Wall_Seg`）上坐着 `BLD_ROC_HuanhaiLou`（走道面 7.08 m），
城台前是旗台和校场。全图约 166 × 76 m，外围院墙封闭。祠堂 → 庙 → 环海楼 → 主街全部步行可达（§5.9 可走性）。

**锚点 JSON**（`Data/act5_anchors.json`，不手改）：`placements`（122 个场景件 / 建筑 / 道具：asset、pos、yaw、root）、`objects`（10 个资产里
`ANCHOR_* / FX_* / INT_*` 换算到世界）、`points`（50 个互动点：anchor 名、位置、站位、站位朝向）、`cast`（人物开场站位）、`regions`。
换算同第四幕：Blender (X, Y, Z) → 团结 (-X, Z, -Y)，yaw_unity = -rz_blender。

```bash
# 场景件 + 锚点
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/build_yongchang.py -- \
  --only ENV_A5_Town,ENV_A5_RiverBank,ENV_A5_FlagPlatform,ENV_A5_ShrineSet --force
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/rupu_a5_env.py -- --anchors Data/act5_anchors.json
```

---

## 3. 人物与动作（`rupu_a5_cast.py`）

### 3.1 人物（Characters，Humanoid 22 骨）

![第五幕人物：小人物 11 + 群众 G/H + 王砚雨戏变体](images/act5/chars.jpg)

全部从已有配置派生（`_from`），不新增骨骼；都带 `rupu_enemy` 插槽 `SOCKET_Hand_R/L`、`SOCKET_Back`、`FX_Hit`、`FX_HitHead`。
新配件钩子：`a5_rolled_pants`（卷裤脚露小腿）、`a5_wrist_marks`（手腕绳痕）、`a5_student`（立领 + 铜扣）、`a5_pocket_paper`（衣兜里的鞭炮纸）、
`a5_dudou`（红肚兜）、`a5_ash_sleeves`（袖口香灰）、`a5_notebook`（小布包 + 纸 + 铅笔）、发型 `a5_bob`（齐耳短发）；其余复用第二、四、4/5 幕的钩子（蓑衣、斗笠、木匠、袖套、围裙……）。

| 资产 | 文化细化 | 来源配置 | 造型 |
|---|---|---|---|
| `NPC_A5_LinApo` | §3.1 林阿婆 72 | `NPC_ClanGranny` | 灰蓝大襟衫、黑裙、黑头巾、背驼 |
| `NPC_A5_Xiaoman` | §3.2 小满 9 | `NPC_ClanBoy` | 大一码的旧短褂（袖子盖过手背）、补丁、赤脚、衣兜塞满鞭炮纸 |
| `NPC_A5_ChenShifu` | §3.3 陈师傅 50 | `NPC_ClanUncle` | 旧围裙、袖套、背插曲尺、胯挂墨斗、耳夹铅笔、晒黑 |
| `NPC_A5_ZhouShui` | §3.4 周水 35 | `NPC_ClanGirl` | 靛蓝布衫、裤脚卷到膝盖、低髻 |
| `NPC_A5_Axiu` | §3.5 阿秀 28 | `NPC_ClanGirl` | 粗布衫 + 粗布围裙、袖套、蓝布包头、手臂晒黑 |
| `NPC_A5_Akun` | §3.6 阿坤 65 | `NPC_ClanUncle` | 旧毡帽、灰短褂、灰短须、微驼（鼓槌用 `PROP_DrumGong` 的子物体） |
| `NPC_A5_Aliang` | §3.7 阿良 22 | `NPC_ClanShao` | 瘦，旧学生装（立领铜扣）、手腕两道绳痕 |
| `NPC_A5_Xianghuo` | §3.9 香火伯 60 | `NPC_ClanElder` | 灰袍、袖口一圈香灰、白短发短须 |
| `NPC_A5_Aqin` | §3.10 阿琴 16 | `NPC_ClanGirl` | 蓝布旗袍、齐耳短发、腰间小布包（纸、铅笔） |
| `NPC_A5_Shitou` | §3.11 小石头 7 | `NPC_ClanBoy` | 光头、红肚兜、破鞋 |
| `NPC_A5_OldBoatman` | §3.12 老船工 60 | `NPC_TownOldMan` | 蓑衣、斗笠、驼背（场景里也当「墙下的老兵」用） |
| `NPC_ParadeCrowd_G` | 方案 §3.1 老年 | `NPC_ParadeCrowd_E` | 灰褐袄黑裙、白发低髻、背驼 |
| `NPC_ParadeCrowd_H` | 方案 §3.1 孩童 | `NPC_ParadeCrowd_F` | 6 岁女童，旧红袄蓝裤、一根小辫 |
| `CH_WangYan_1945_Rain` | 方案 §3.1（可选） | `CH_WangYan_1945` | 加斗笠、短蓑衣 |

王秉之 1945（§3.8）、王砚 1945 用已有的 `NPC_WangBingzhi_1945`、`CH_WangYan_1945`。

### 3.2 动作（共用骨架，37 个）

![动作关键帧](images/act5/anims.jpg)

写法同第四幕：每个关键帧给「身体」+「手的目标点」（脚底原点坐标系，面朝 -Y，左 = +X），`_solved` 解手、`_grounded` 贴地。手目标就是场景里道具的高度
（修谱长案面 0.826、谱心在前 0.55 m；河埠平台比水面高 0.3 m；坐凳 0.42 m；旗案面 0.82……）。全部 37 个片段的握点误差都在 6 cm 以内。
方案表里要循环但名字不带 Loop 的 10 个（`A5_InspectPage / WriteName / WriteColophon / CarryGenealogy / SewFlag / SawWood / RowBoat / QueueWater /
SupportElder / SitSilent`）在 `Data/anim_events.json` 里写 `loop: true`。

| 组 | 片段（帧数） |
|---|---|
| 王砚 P0（方案 §4.2） | `A5_OpenCase`(36) 开谱匣 · `A5_InspectPage`(60 循环) 验残页迎光看帘纹 · `A5_PatchPage`(60) 蘸浆刷三下贴补纸抹平 · `A5_PressPage`(36) 压书板 + 两块镇石 · `A5_StitchBook`(72) 四眼打孔穿线打结 · `A5_WriteName`(60 循环) 竖写名字 + 舔墨 · `A5_WriteColophon`(60 循环) 写谱跋、停笔想 · `A5_CloseCase`(36) 谱入匣合盖 · `A5_LightRiverLantern`(48) 跪点河灯推入水 · `A5_RaiseFlag`(48) 交替拉升旗绳 + 系绳 · `A5_MendFlag`(60) 扎针抽线咬线头 · `A5_CarryGenealogy`(48 循环) 捧谱小步走 |
| 文化 P1（细化 §7.3） | `A5_SewFlag`(48 循环，坐) · `A5_SawWood`(32 循环) · `A5_CarryBeam`(48) 抓梁举过头 · `A5_RowBoat`(48 循环) 摇橹 · `A5_WeighSalt`(48) 提秤拨砣 · `A5_QueueWater`(48 循环) 捧碗排队 · `A5_PastePoster`(48) 刷墙贴纸 · `A5_CleanTablet`(48) 擦牌位 · `A5_SupportElder`(32 循环) 扶老人慢走 · `A5_DistributeLantern`(36) 弯腰递灯 · `A5_PourWater`(36) 舀水倒碗递出 · `A5_SitSilent`(72 循环，坐) |
| 王秉之（方案 §4.3） | `A5E_HoldCaseLoop`(48) 捧匣 · `A5E_TellAncestors`(48) 作揖躬身告祖 · `A5E_RaiseHand`(36) 起驾抬手 · `A5E_WatchLoop`(72) 拄杖看巡游 |
| 群众（方案 §4.3，A—H 共用） | `A5C_ReceiveLantern`(30) 接灯 · `A5C_HoldFlagLoop`(48) 举旗 · `A5C_DragonDanceLoop`(32) 舞龙 · `A5C_GongWalkLoop`(24) 边走边敲锣 · `A5C_DrumBeatLoop`(24) 擂鼓 · `A5C_CheerLoop`(24) 欢呼 · `A5C_KowtowLoop`(60) 跪拜 · `A5C_WatchLoop`(72) 观望 · `A5C_WipeTearsLoop`(48) 抹眼泪 |

新事件名 `Gong`、`Brush`、`Needle`、`Saw` 已加进 `RupuAnimEventRelay`（`Tools/unity_seed` 同步）。`A5C_KowtowLoop` 跪地时长衫下摆略穿地、
`A5_LightRiverLantern` 跪姿最低点 -0.04 m，导出时的「最低点」警告属预期（同第四幕跪姿）。

---

## 4. 文字贴图（`rupu_a5_text.py`，55 张）

![第五幕文字贴图总览](images/act5/text_sheet.jpg)

做法同第四幕（宋体只烘进贴图、不分发字体；竖排右起，门额横排右起；做旧、湿角、石灰刷痕用 numpy 合成）。包装配方：先跑原配方，再换材质 / 加贴片。

| 资产 | 贴图 |
|---|---|
| `PROP_Genealogy_Final` | `Slot_1..5` 已有世系（十一世沛、十二世德、十二世叔杲、二十四世秉之、二十五世世澤），`Slot_6..8` 开场是空格 `Slot_Blank`；三个名字的写法（策划案 §5）：`Name_Father_A`「王世清」注「民國三十年 上海運輸線」/ `_B` 注「待考」/ `_C` 名下留空框；`Name_Nameless_A`「嘉靖三十九年守城義兵」注已知姓氏 / `_B`「無名」+ 空位；`Name_WangYan`「王硯」注「民國三十四年修譜」（三条都用新墨、手写抖动）；新题签 `TitleSlip`「英橋王氏族譜 民國乙酉重修」（贴在书衣和匣盖签条上）；`Colophon` 谱跋整叶；`NameSlip` 林阿婆儿子的名签 |
| `PROP_Seal` | `SealMark` 朱文「英橋王氏」（`Stamp_Mark`） |
| `PROP_A5_Eulogy` / `PROP_A5_StreetAltar` / `PROP_A5_OfferingCover` | `Eulogy` 祭文（九列，「名在譜者名不在譜者同此一盞尚饗」）/ `RoadAltar`「路祭」/ `SkirtFace`「奠」 |
| `PROP_ParadeFlag_A/B/C` | `Flag_A`「王」/ `Flag_B` 牙旗「湯」/ `Flag_C` 长幡「中元普渡」 |
| `PROP_DragonLantern` | `DragonFace_01..08`「國泰民安風調雨順」（一节一字，D3 拼字前场景里换成空白灯面） |
| `PROP_A5_ProcessionPlacard` / `PROP_A5_RoadMark` | `Placard`「永昌堡中元巡境」/ `RoadFlag`「巡」 |
| `ENV_TempleFront` / `ENV_Street_Parade` | `Caimen`「中元巡境」/ `StreetBanner_L`「慶祝抗戰勝利」、`_R`「中元普渡 闔境平安」 |
| `PROP_A5_SeekWall` | `Seek_01..06` 六张寻人启事（林阿生、周大水、陈小虎……）、`ZhongyuanNotice` 中元告示（右下角被雨打湿） |
| `PROP_A5_OldSlogan` | `Slogan` 占领时期的旧标语「東亞新秩序建設」、`LimeCover_01..03` 三段石灰（刷得薄，旧字透出来）、`Guangfu`「慶祝光復」红纸 |
| 其他 | `NamelessTablet`「無名義士之位」、`RiverLantern`「平安」、`PatchName` 姓氏贴布「王」、`OldFlag` 1941 残旗（褪红、旧血、弹孔焦边）、`RadioDial` 收音机刻度、`Banner_01..04` 祠堂新幡 |

```bash
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/rupu_a5_text.py -- --sheet Docs/images/act5/text_sheet.jpg
```

---

## 5. 团结侧接入

### 5.1 导入、控制器、动画事件、特效

1. `Tools/mac/seed_unity_project.sh`（`_Rupu` 有改动：`RupuVfx.BuildAct5`、`RupuAnimEventRelay` 新事件名）。
2. `RupuAnimEvents.ApplyCLI`：151 个片段写入事件 / 循环。
3. `RupuCharacters.ControllersCLI`：`AC_Humanoid_Locomotion` 自动收进 37 个 A5 动作（共 182 个状态）。
4. `RupuVfx.BuildAct5CLI`：8 个特效。

| 特效 | 用途 |
|---|---|
| `PF_VFX_A5_IncenseSmoke` | 庙前大香炉 / 香亭的粗香烟（循环） |
| `PF_VFX_A5_Candle` | 烛火 + 暖点光（灯笼串、供桌、路祭桌、焚纸炉） |
| `PF_VFX_A5_RiverLantern` | 河灯烛火 + 水面光晕 + 涟漪，挂在河灯上随灯漂（B6 / G2 / G4） |
| `PF_VFX_A5_FlagWave` | 杆顶旗布碎屑 + 尘（C4） |
| `PF_VFX_A5_DragonLight` | 龙珠 / 龙头 / 八节的暖光 + 点光（D1 / D2 逐节亮，D6 逐节灭） |
| `PF_VFX_A5_Confetti` | 彩纸屑（D5、E1） |
| `PF_VFX_A5_Firecracker` | 起驾鞭炮：火花 + 红纸屑 + 硝烟，约 3 s（E1） |
| `PF_VFX_A5_InkDry` | 写完名字 / 谱跋时墨迹收干的一缕水汽（A7—A11） |

### 5.2 场景 `Assets/第五幕/Scenes/Act5_1945.unity`（方案 §1：一个场景、四个根、只加载一次）

```text
A5_Shrine_Root    BLD_INT_AncestralHall + ENV_A4_HallSet（门）+ ENV_A5_ShrineSet + 修谱长案与小件 + 樟木谱匣里的 1941 旧谱 + 修好的谱
                  + 净手盆、针线篮、脚手架 / 新梁、木匠凳、新旧瓦、旧砖、无名牌位、收音机 + 王秉之、林阿婆、陈师傅、香火伯 + 互动点
A5_Temple_Root    ENV_TempleFront + BLD_ROC_Temple + ENV_A5_RiverBank + 净手盆、大香炉、香盘、三牲供桌 + 桌裙、祭文、侧案 + 无名牌 + 空椅、
                  焚纸炉、锣鼓、8 盏河灯 + 小满、周水、老船工、扶上台阶的老人 + 庙前群众
A5_Street_Root    ENV_Street_Parade × 10 + 店铺 18 间 + 盐铺 + 寻人墙、旧标语、路祭小案 + 空椅 + 祭文、盐筐秤、两处水桶、小灯、返乡担子、
                  踩倒的牙旗、9 个路旗、5 串跨街灯笼 + 龙灯 + 备用节 + 10 个龙灯手 + 阿秀、阿良、阿琴、小石头、女童 + 群众
A5_Huanhai_Root   东城门城台 + 环海楼 + 5 段城墙 + ENV_A5_FlagPlatform + 残旗木匣、补旗套件、补丁、旗杆套件、令旗号角、旗阵 8 面旗、
                  引路牌、鞭炮 + A5_Procession（引路牌手、4 个旗手、锣手；E1 前收着）
A5_Systems        ENV_A5_Town、Act5Director、A5_Crowd（Act5Crowd）、A5_Player（CH_WangYan_1945）、A5_Camera、A5_Sun、9 棵樟树 / 小树
```

51 个人物（小人物 12、巡游队 6、龙灯手 10、群众 20、王秉之、女童、老兵），4 段 14 盏夜灯（入夜打开）。修谱长案的长凳藏掉（王砚站着修谱）。

### 5.3 脚本（`Assets/第五幕/`，命名空间 `Rupu.Act5`，编辑器 `Rupu.EditorTools`）

| 文件 | 作用 |
|---|---|
| `Scripts/Act5State.cs` | 阶段、50 个 flag、修谱质量 / 三个名字的写法 / 路祭 / 旗阵 / 龙灯 / 巡游角色 / 结局（方案 §6.2 的 `Act5State`） |
| `Scripts/Act5Handoff.cs` | 交接：`FromAct4()` 读 `Act4Handoff`（藏点、页损、找回页、照片、真相、第三幕结局）；直接打开时用缺省值；写回结局 |
| `Scripts/Act5Content.cs` | 50 个互动点：名称、一行文化说明、flag、输入方式、步数、动作、可用阶段、对应小人物；各阶段主线顺序 |
| `Scripts/Act5Endings.cs` | 10 结局判定、标题、三行短诗、「后来」（小人物回响） |
| `Scripts/Act5Interactable.cs` | 互动点数据（E / 按住 E / 连按 E、站位、朝向） |
| `Scripts/Act5Director.cs` | 状态机、输入、50 个点的实物反馈、人物演出、巡游、光照（清晨 → 午后 → 黄昏 → 夜）、IMGUI 占位 UI、结局镜头 |
| `Scripts/Act5Crowd.cs` | 巡游队伍：沿主街折线真的走，成员按「在队首后几米 + 左右偏移」站位，举旗走 / 舞龙 / 敲锣循环；龙灯各节摆 S 形、随鼓点起伏；路祭点停下，回调后继续 |
| `Scripts/Act5Player.cs` | 第三人称（沿用 Act4Player），加结局镜头覆盖、户外俯视高度 |
| `Scripts/Act5Transition.cs` | 转场：复用 `Act4Transition`（谱页 + 墨迹 + 异步加载），本幕内唯一的短黑场（收谱回祠堂 1.2 s） |
| `Editor/Act5SceneBuilder.cs` | 按 `Data/act5_anchors.json` 生成场景，加进 Build Settings（Act4_1941 后面） |
| `Editor/Act5Anchors.cs` | 读锚点 JSON（带最小 JSON 解析器） |
| `Editor/Act5FlowProbe.cs` | 流程探针：四条路线 + 50 点覆盖 + 可走性 |
| `Editor/Act5PlaySmoke.cs` | Play 模式冒烟：真正进 Play、走第四幕 → 第五幕转场、实时跑完主线 |
| `Editor/Act5Shots.cs` | 截图 → `Docs/images/act5/scene_*.jpg` |
| `Editor/Act5Launch.cs` | 菜单：打开并 Play / 只打开 |

### 5.4 状态机（方案 §6.1）

```text
Intro      民国三十四年八月，中元。收音机：日本投降了。（引用第四幕：谱从夹墙 / 井 / 匾后取出来，少了几叶）
Shrine     清晨：A1 开门净手 → A2 取谱匣 → A3 开匣铺毡 → A4 验页 → A5 补页压平 → A6 缝线 → A7 题签换书衣
           → A8 父亲 → A9 无名义兵 → A10 自己 → A11 钤印写跋 → A12 装匣告祖（谱匣放上供桌）
Temple     午后：B1 入庙净手 → B2 上香 → B3 摆三牲 → B4 读祭文 → B5 祭无名者 → B6 焚纸放河灯 → B7 锣三下鼓三下
Huanhai    黄昏：C1 寻残旗 → C2 补旗 → C3 立杆 → C4 升旗布阵 → C5 旗语鸣号
Street     夜：D1 点龙珠龙头 → D2 接灯（按住，八节逐节亮）→ D3 拼字 → D4 起龙 → D5 舞龙
Procession E1 起驾（族长抬手、鞭炮）→ 选 1 随队 / 2 领队（王砚捧谱）→ E2 随队：队伍从东口沿主街往西走
           → 停在路祭桌前 → E3 路祭复礼 → 队伍走到街尾 → D6 收灯（逐节灭，龙头最后灭）
Return     1.2 s 黑场「收谱 · 回祠堂」→ E4 收谱（谱匣回供桌、告祖）→（F1 翻谱 / 图鉴，可选）→ F2 结局
Ending     镜头从供桌拉远到祠堂前檐（不黑屏）→ 结局页：标题 + 三行短诗 + 「后来」；C 图鉴、R 重来
```

小人物互动 G1—G14 在各自场景可选（F 键），不锁主线；它们决定巡游队伍里多出谁（林阿婆、小满、阿琴、孩子提灯、阿良走在最后）、
小互动 ≥ 10 时队伍多 4 个人，并决定结局「后来」的句子。

**三个名字**（策划案 §5）：父亲 = 照片 + 信 → `A`「王世清 民國三十年 上海運輸線」；只有照片 → `B`「待考」；都没有 → `C` 名下留空框。
无名义兵 = 第三幕谱页缺失（`NamesLost` 或名录不足 3 人）→ `B`「無名」+ 空位，否则 `A`。修谱补页次数 = 第四幕页损。

**10 结局**（策划案 §6.3，判定顺序）：第三幕已定的 退守祠堂 / 城在内应在 / 旗烧了 / 把种子留下来 / 均分 → 父亲的名字（照片 + 信、三名写全、页损 ≤ 2）
→ 无名者（B5 + G9 + G14）→ 城在谱缺（页损 ≥ 4）→ 城在谱在（路祭、旗阵、龙灯都完成且小人物 ≥ 6）→ 惨胜。结局页不显示编号和条件。

### 5.5 50 个互动点

坐标是团结世界坐标（m）。「站位」是做动作时王砚被放到的位置。G 段可选，按 F。连按 E 的每一步都有单独的实物反馈。

| ID | 互动 | 输入 | 位置 | 站位 | flag | 动作 `CH_WangYan_1941@` | 文化说明 |
|---|---|---|---|---|---|---|---|
| A1 | 开祠门 · 净手 | 连按 2 步 | `ANCHOR_A5_ShrineGate` (0, 1.2, 17.9) | (0, 0, 19) | `a5_hands_clean` | `A4_WashHands` | 推开祠门，先净手：修谱的手不带尘，也不带汗。 |
| A2 | 取谱匣 · 后堂 | 按 E | `ANCHOR_A5_GenealogyCase` (-1, 1.5, -13.5) | (-1, 0.6, -12.55) | `a5_case_taken` | `A4_TakeBook` | 双手捧匣：谱匣不落地。 |
| A3 | 开匣 · 取谱 · 铺毡 | 按 E | `ANCHOR_A5_RepairDesk` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_case_open` | `A5_OpenCase` | 匣开、谱出、铺毛毡：谱不反放。 |
| A4 | 验残页 · 对版心 | 连按 3 步 | `ANCHOR_A5_Desk_Inspect` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_pages_checked` | `A5_InspectPage` | 先数页，再对版心叶码，再迎光看帘纹配纸。 |
| A5 | 补页 · 压平 | 连按 2 步 | `ANCHOR_A5_Desk_Patch` (-4.7, 0.846, 8.86) | (-4.2, 0, 9.25) | `a5_patched` | `A5_PatchPage` | 补纸顺帘纹，不逆纸；压一夜，今天只压一炷香。 |
| A6 | 四眼缝线 | 连按 4 步 | `ANCHOR_A5_Desk_Stitch` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_sewn` | `A5_StitchBook` | 打四孔、穿线、收线、打结：线装谱可以拆开再修。 |
| A7 | 题签 · 换书衣 | 按住 2.4 s | `ANCHOR_A5_Desk_Title` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_titled` | `A4_WriteTitleLoop` | 题签是谱的脸：英桥王氏族谱，民国乙酉重修。 |
| A8 | 写父亲的名字 | 按住 2.6 s | `ANCHOR_A5_Desk_Name1` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_name_father` | `A5_WriteName` | 有证据才加注；没有的，留一行空白，不编。 |
| A9 | 写无名义兵 | 按住 2.6 s | `ANCHOR_A5_Desk_Name2` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_name_nameless` | `A5_WriteName` | 嘉靖三十九年守城的人，没有名字也要有一个位置。 |
| A10 | 写自己 | 按住 2.2 s | `ANCHOR_A5_Desk_Name3` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_name_self` | `A5_WriteName` | 修谱人入谱：不是自夸，是署名。 |
| A11 | 钤印 · 写跋 | 连按 2 步 | `ANCHOR_A5_Desk_Seal` (-3.25, 0.846, 8.75) | (-4.2, 0, 9.25) | `a5_sealed` | `A45_Stamp` | 印盖书衣与骑缝，不盖名字；跋记下这次修谱的人和年。 |
| A12 | 装匣 · 告祖 | 按住 2.4 s | `ANCHOR_A5_Tablet` (0, 1.9, -3.4) | (0, 0.9, -0.6) | `a5_told_ancestors` | `KneelPray` | 谱归匣，捧到牌位前：二十六世孙砚，修谱毕。 |
| B1 | 入庙 · 净手 | 连按 2 步 | `ANCHOR_A5_TempleGate` (-50, 0.8, 35) | (-49.25, 0, 35) | `a5_temple_hands` | `A4_WashHands` | 跨门槛不踩槛，入庙先净手。 |
| B2 | 上香 | 连按 3 步 | `ANCHOR_A5_Incense` (-57, 1, 31) | (-56.1, 0, 31) | `a5_temple_incense` | `A4_LightIncense` | 三炷香：先中，后左右，插正。 |
| B3 | 摆三牲 | 连按 3 步 | `ANCHOR_A5_Offering` (-53.8, 0.95, 31) | (-53.05, 0, 31) | `a5_three_offerings` | `A4_PressPage` | 猪、鸡、鱼三牲成礼；今年的猪头比往年小。 |
| B4 | 读祭文 | 按住 3.0 s | `ANCHOR_A5_Eulogy` (-53.8, 0.95, 30.45) | (-53.05, 0, 30.55) | `a5_eulogy_read` | `A4E_FlipLedger` | 祭文不是字幕，是念出来给听得见的人和听不见的人。 |
| B5 | 祭无名者 | 连按 2 步 | `ANCHOR_A5_SideAltar` (-55, 0.95, 25.8) | (-55, 0, 26.45) | `a5_nameless_rite` | `IncenseBow` | 侧案摆空碗、点香：给没有名字的人留个位。 |
| B6 | 焚纸 · 放河灯 | 连按 2 步 | `ANCHOR_A5_RiverBank` (-56, -0.3, 10.5) | (-56, -0.45, 11) | `a5_river_lantern` | `A5_LightRiverLantern` | 中元河灯不是表演，是给水里的人指路。 |
| B7 | 鸣锣 · 击鼓 | 连按 6 步 | `ANCHOR_A5_Drum` (-52, 1, 27.8) | (-52, 0, 28.55) | `a5_gong_drum` | `A45_GongLoop` | 锣三下、鼓三下：这是起驾的信号，不是热闹。 |
| C1 | 寻残旗 | 按 E | `ANCHOR_A5_HuanhaiFlag` (57.4, 0.3, 34.6) | (56.75, 0, 34.6) | `a5_old_flag` | `A4_PickPage` | 1941 年那面旗，从旧旗杆下的木匣里取出来。 |
| C2 | 补旗 | 连按 3 步 | `ANCHOR_A5_FlagTable` (51.8, 1.3, 28.1) | (51.05, 0.45, 28.1) | `a5_flag_mended` | `A5_MendFlag` | 残旗不扔：新布补在旧布上，颜色不一样也要补。 |
| C3 | 立杆 | 连按 3 步 | `ANCHOR_A5_FlagBase` (54.5, 1.2, 31) | (53.75, 0.45, 31) | `a5_pole_up` | `A5_CarryBeam` | 抬杆、落座、楔紧：旗杆要正。 |
| C4 | 升旗 · 布阵 | 按住 3.0 s | `ANCHOR_A5_FlagRaise` (54.5, 1.6, 31) | (53.75, 0.45, 31.35) | `a5_flag_raised` | `A5_RaiseFlag` | 旗升起来，旗阵排开：旗阵是巡游的秩序。 |
| C5 | 旗语 · 鸣号 | 连按 2 步 | `ANCHOR_A5_Signal` (53.2, 1, 33.8) | (52.5, 0.45, 33.8) | `a5_signal` | `A3_RaiseFlag` | 三色旗语调队，一声号令：各队就位。 |
| D1 | 点龙珠 · 点龙头 | 连按 2 步 | `ANCHOR_A5_DragonHead` (40.6, 2, 31.6) | (40.6, 0, 30.4) | `a5_dragon_lit` | `A4_LightIncense` | 龙灯先点珠，再点头。 |
| D2 | 接灯 | 按住 3.2 s | `ANCHOR_A5_DragonBody` (35, 2, 31.6) | (35, 0, 30.4) | `a5_dragon_joined` | `A5C_ReceiveLantern` | 节与节相接，一节一节亮下去。 |
| D3 | 拼字 | 连按 4 步 | `ANCHOR_A5_DragonWords` (32.5, 2, 31.6) | (32.5, 0, 30.4) | `a5_dragon_words` | `A5C_ReceiveLantern` | 八节灯面拼一句：国泰民安，风调雨顺。 |
| D4 | 起龙 | 按住 2.2 s | `ANCHOR_A5_DragonRaise` (36, 1.2, 30.2) | (36, 0, 29.4) | `a5_dragon_up` | `A5C_CheerLoop` | 起龙要等鼓：鼓一响，十个人一起举杆。 |
| D5 | 舞龙 | 连按 6 步 | `ANCHOR_A5_DragonDance` (24, 1.2, 31) | — | `a5_dragon_dance` | `A5C_DragonDanceLoop` | 跟着鼓点走位、摆尾：舞龙是集体动作。 |
| D6 | 收灯 | 连按 3 步 | `ANCHOR_A5_StreetExit` (-44, 1.2, 31) | — | `a5_dragon_down` | `A5C_ReceiveLantern` | 落杆、收灯、灭烛：收灯有序，龙头最后灭。 |
| E1 | 起驾 | 按 E | `ANCHOR_A5_StreetStart` (48.4, 1.2, 30) | (47.7, 0, 30) | `a5_set_off` | `A5E_RaiseHand` | 族长抬手、鞭炮一响：巡游开始。 |
| E2 | 随队 | 按 E | `ANCHOR_A5_StreetMid` (0, 1.2, 31) | — | `a5_follow` | `A5_CarryGenealogy` | 巡游不是看，是走：会停、会让、会等老人。 |
| E3 | 路祭复礼 | 按住 2.6 s | `ANCHOR_A5_RoadAltar` (-12, 0.95, 34.6) | (-12, 0, 33.95) | `a5_road_rite` | `KneelPray` | 队伍在路祭桌前停下，上香、读祭文：巡游中复礼。 |
| E4 | 收谱 | 按住 2.4 s | `ANCHOR_A5_ReturnAltar` (0, 1.9, -3.4) | (0, 0.9, -0.6) | `a5_returned` | `KneelPray` | 巡游结束，谱归原位，告祖。 |
| F1 | 翻谱 · 图鉴 | 按 E | `ANCHOR_A5_Codex` (-4.2, 0.846, 8.7) | (-4.2, 0, 9.25) | `a5_codex` | `A4_TurnPage` | 翻开已写下的名字、物件和词条。 |
| F2 | 结局 | 按 E | `ANCHOR_A5_EndingCam` (0, 0.9, -1.6) | — | `a5_ending` | `WatchLoop` | 谱合上，镜头从谱页拉远。 |
| G1 | 林阿婆 · 穿针补旗 | 连按 2 步 | `ANCHOR_A5_G1_LinApo` (-2.4, 0.5, 19.6) | (-2.4, 0, 20.5) | `a5_g_linapo` | `A5_DistributeLantern` | 老人的手抖：针线是她的等待。 |
| G2 | 小满 · 点第一盏灯 | 按 E | `ANCHOR_A5_G2_Xiaoman` (-57.1, -0.3, 10.5) | (-57.1, -0.45, 11) | `a5_g_xiaoman` | `WatchLoop` | 孩子第一次参与祭礼：孩子不是观众。 |
| G3 | 陈师傅 · 抬梁 | 按住 2.6 s | `ANCHOR_A5_G3_Beam` (4.4, 1, 9) | (5.4, 0, 9.65) | `a5_g_beam` | `A5_CarryBeam` | 重建不是换新，是旧料新料一起用。 |
| G4 | 周水 · 拉船系灯 | 连按 2 步 | `ANCHOR_A5_G4_Boat` (-53.6, -0.5, 10.3) | (-54.9, -0.45, 10.65) | `a5_g_boat` | `A4_WrapCloth` | 水里的事，问水：水里的人也要一盏灯。 |
| G5 | 阿秀 · 挑盐看秤 | 按住 2.2 s | `ANCHOR_A5_G5_Salt` (-10, 1, 34.6) | (-10, 0, 33.75) | `a5_g_salt` | `A5_WeighSalt` | 盐是咸的，日子也得过下去。 |
| G6 | 阿坤 · 试鼓接鼓 | 连按 3 步 | `ANCHOR_A5_G6_Drum` (-52, 1, 27.8) | (-51.25, 0, 27.8) | `a5_g_drum` | `A5C_DrumBeatLoop` | 鼓一响，人就齐了。 |
| G7 | 阿良 · 递一碗水 | 按 E | `ANCHOR_A5_G7_Water` (3.8, 0.6, 26.2) | (3.8, 0, 25.45) | `a5_g_water` | `A5_PourWater` | 「我没有替他们开过门。」先递一碗水。 |
| G8 | 刷旧标语 · 贴告示 | 连按 4 步 | `ANCHOR_A5_G8_Slogan` (18, 1.8, 35) | (18, 0, 34) | `a5_g_slogan` | `A5_PastePoster` | 光复不是覆盖：刷到看得见旧痕，再把红纸贴正。 |
| G9 | 香火伯 · 擦无名牌位 | 按住 2.4 s | `ANCHOR_A5_G9_Tablet` (3.55, 1.9, -4.25) | (3.55, 0.9, -3.6) | `a5_g_tablet` | `A5_CleanTablet` | 香火断了可以再接；无名者也要有位置。 |
| G10 | 扶老人上台阶 | 按住 2.4 s | `ANCHOR_A5_G10_Steps` (-63, 0.3, 33) | (-62.3, 0, 33) | `a5_g_elder` | `A5_SupportElder` | 巡游要等走得慢的人。 |
| G11 | 拾旗 · 补一角 | 连按 2 步 | `ANCHOR_A5_G11_Flag` (-30, 0.3, 29.4) | (-30, 0, 30.2) | `a5_g_flag` | `A4_PickPage` | 旗不是道具，是秩序：踩倒的要扶起来。 |
| G12 | 分灯 | 连按 2 步 | `ANCHOR_A5_G12_Lantern` (-3.8, 0.8, 26.4) | (-3.8, 0, 25.7) | `a5_g_lantern` | `A5_DistributeLantern` | 快乐很小，但真实：今晚有灯。 |
| G13 | 给巡游队分水 | 按 E | `ANCHOR_A5_G13_WaterTeam` (-20, 0.6, 28.2) | (-20, 0, 29) | `a5_g_team` | `A5_PourWater` | 巡游是集体劳动：有人举旗，就有人递水。 |
| G14 | 空椅前停一停 | 按住 3.0 s | `ANCHOR_A5_G14_Chair` (-13, 0.6, 34.5) | (-13, 0, 33.6) | `a5_g_chair` | `WatchLoop` | 放一碗饭，站一会儿：不忘记没回来的人。 |

**实物反馈要点**：A1 两扇门转开、净手溅水；A3 樟木匣落到案上、盖子往外翻开、旧谱滑到毛毡上；A4 三张散页依次掀起、显示版心条；A5 按页损数贴补纸、压书板和镇石盖上；
A6 拆旧线、针走四眼、新线；A7 旧谱换成新书衣的修好的谱；A8—A10 摊开谱、对应页槽换成写好的名字贴图并显示页面；A11 印落下出现朱印、写跋；
A12 谱匣放上供桌、族长告祖；B2 三炷香插进大香炉、起烟；B3 三牲和面桃一件件长出来；B4 祭文展开、显示祭文页；B5 侧案摆空碗、点香点烛；
B6 纸钱烧成灰、河灯推到水面后带着光晕漂走；C1 匣盖打开、残旗上手；C2 补布、针、姓氏贴布落到旗上；C3 旗杆抬起、落座、两块木楔打进夹缝；
C4 残旗随进度升到杆顶，旗阵 8 面旗排开；D2 八节逐节亮；D3 灯面两字两字显出来；D4 龙身抬起 0.9 m、龙灯手舞起来、阿坤擂鼓；
E1 鞭炮 + 彩纸；E2—E3 队伍真的沿主街走、在路祭桌前停；D6 逐节熄灯、龙身落地；E4 谱匣回供桌；F2 结局镜头。
G 段：林阿婆缝旗 + 名签、小满放灯、陈师傅抬梁（新梁升到脚手架上）、周水拉船系灯、阿秀看秤、阿坤教鼓、给阿良递水、石灰三段刷上 + 红纸转正、
擦无名牌位（灰层随按住进度变薄）、扶老人走上台阶、扶起踩倒的牙旗、给孩子分灯（灯挂到孩子手上）、给巡游队分水、空椅上放一碗饭。

### 5.6 转场与第四幕接入

- 第四幕结局卡按 **T**：`Act4Transition.Enter("Act5_1945", "民国三十四年", "民國三十四年")`（第四幕原有），谱页墨迹洇出「民國三十四年」，异步加载本场景，
  1.8 s 激活后淡入。第四幕结局卡的提示改为「进入第五幕 · 修谱与巡游」。
- 第五幕 `Start()`：`Act5Handoff.FromAct4()` 读交接，转场物体还在时等它淡完，否则从黑淡入。
- 本幕内部：祠堂 → 庙 → 环海楼 → 主街都是步行（光照用 3 s 渐变换时段），只有收谱回祠堂用 1.2 s 黑场；结局不换场景、不黑屏。
- `Act5_1945` 加进 Build Settings，排在 `Act4_1941` 后面。

### 5.7 操作

| 键 | 功能 |
|---|---|
| WASD / 鼠标 | 移动 / 转镜头 |
| E | 互动：按一下、按住（进度条）、连按（显示 n / 步数） |
| F | 可选的小人物互动 |
| 1 / 2 | 起驾时选随队 / 领队 |
| 空格 / E | 推进对白 |
| Tab | 谱 · 图鉴（已解锁的名字、物件、文化词条） |
| V | 俯视（隐藏屋顶） |
| C / R | 结局页：图鉴 / 重来 |

### 5.8 运行

菜单：入谱 > 第五幕 > 生成第五幕场景 / 打开第五幕并开始 / 只打开场景 / 流程探针 / 场景截图；入谱 > 特效 > 只生成第五幕特效。

```bash
T=/Applications/Tuanjie/Hub/Editor/2022.3.62t18/Tuanjie.app/Contents/MacOS/Tuanjie; P="$PWD/Project_rupu"
# Blender 侧（全部第五幕资产 + 被包装的 8 个已有资产；--preview 出预览图）
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/blender/build_yongchang.py -- --only "$(cat Builds/logs/a5_names.txt)" --force
Tools/mac/seed_unity_project.sh
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.RupuAnimEvents.ApplyCLI -logFile Builds/logs/a5_events.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.RupuCharacters.ControllersCLI -logFile Builds/logs/a5_ac.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.RupuVfx.BuildAct5CLI -logFile Builds/logs/a5_vfx.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act5SceneBuilder.CreateCLI -logFile Builds/logs/a5_build.log </dev/null
$T -batchmode -nographics -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act5FlowProbe.ProbeCLI -logFile Builds/logs/a5_probe.log </dev/null
$T -batchmode -projectPath "$P" -executeMethod Rupu.EditorTools.Act5PlaySmoke.RunCLI -logFile Builds/logs/a5_smoke.log </dev/null   # 不加 -quit
$T -batchmode -quit -projectPath "$P" -executeMethod Rupu.EditorTools.Act5Shots.CaptureCLI -logFile Builds/logs/a5_shots.log </dev/null  # 不加 -nographics
```

`Builds/logs/a5_names.txt` 是 94 个资产名的列表（可以用 `build_yongchang.py --list | grep A5` 重新得到，另加 `PROP_Genealogy_Final, PROP_Seal,
PROP_ParadeFlag_A/B/C, PROP_DragonLantern, ENV_TempleFront, ENV_Street_Parade`）。

### 5.9 探针结果（`Act5FlowProbe.ProbeCLI`，2026-12-03）

```text
== 夹墙 · 照片 + 信 · 全部小人物 · 领队        本周目 50 个（小人物 14）  巡游队伍 47 个成员  结局：父亲的名字
== 井 · 只有照片 · 不做小人物 · 随队            本周目 35 个（小人物 0）   巡游队伍 37 个成员  结局：城在，谱缺
== 匾后 · 什么都没找到 · 无名者线 · 随队        本周目 39 个（小人物 4）   巡游队伍 38 个成员  结局：无名者
== 第三幕旗烧了 · 夹墙 · 半数小人物 · 领队      本周目 43 个（小人物 7）   巡游队伍 41 个成员  结局：旗烧了
✓ 50 个互动点（A12 B7 C5 D6 E4 F2 G14）全覆盖　✓ 每个点有 flag 和一行文化说明（≤40 字）　✓ 控制器里 37 个 A5 动作齐全
✓ 三个名字页槽贴图随第四幕结果不同（A / B / C）　✓ 队伍沿主街走 40 m 停在路祭点，复礼后走到街尾
== 可走性（0.35 m 网格，胶囊 r0.3 h1.75，台阶 0.42）：可站格 91457，从起点走得到 76664；走不出外围院墙；
   全部站位都走得到；主街中线全程可走
[A5FlowProbe] PASS 四条路线 + 50 点 + 可走性（389 项检查）
```

每一步除了 flag，还检查实物：旧谱换新谱、三个页槽贴图、谱匣在手上 / 在供桌上、三牲、河灯在水面、旗杆立正（偏差 < 2°）、残旗到杆顶、旗阵、
灯面空白 → 全部显字、八节都亮、巡游角色、队伍成员数、队伍移动距离、阶段与时段切换、结局 ID。

**Play 模式冒烟**（`Act5PlaySmoke.RunCLI`）：进 Play，模拟第四幕结尾（井线、页损 4、只有照片），走 `Act5Transition.Enter` 谱页转场 + 异步加载，
然后实时跑主线 37 个互动（巡游队伍按真实速度走完主街，约 30 s）到结局「城在，谱缺」，控制台 **0 个错误**，用时约 2.5 分钟。

### 5.10 截图（`Act5Shots`）

| | |
|---|---|
| ![清晨 · 天井修谱长案](images/act5/scene_shrine_desk.jpg) | ![清晨 · 门厅看天井：新幡、脚手架、修谱长案](images/act5/scene_shrine_courtyard.jpg) |
| ![写名字（页槽）](images/act5/scene_shrine_names.jpg) | ![祠堂正厅：告祖](images/act5/scene_shrine_hall.jpg) |
| ![午后 · 汤和庙前：彩门「中元巡境」、香炉、三牲、锣鼓](images/act5/scene_temple_afternoon.jpg) | ![河埠：河灯、小满、周水和船](images/act5/scene_river_lanterns.jpg) |
| ![黄昏 · 环海楼前旗台：残旗升起、旗阵](images/act5/scene_huanhai_dusk.jpg) | ![夜 · 主街东口：龙灯点亮、灯面拼字](images/act5/scene_street_night_dragon.jpg) |
| ![旧标语刷上石灰、「慶祝光復」红纸贴正](images/act5/scene_street_slogan.jpg) | ![巡游：引路牌、旗手「王」「湯」「中元普渡」、龙灯、人群](images/act5/scene_procession_night.jpg) |
| ![巡游俯视](images/act5/scene_procession_topdown.jpg) | ![路祭点：空椅、空碗](images/act5/scene_road_altar.jpg) |
| ![结局镜头：祠堂前檐与新幡](images/act5/scene_ending_cam.jpg) | ![清晨 · 祠门外](images/act5/scene_shrine_gate_morning.jpg) |

### 5.11 Windows 构建

`Tools/mac/build_win.sh`：构建 Succeeded，错误 0，警告 35，大小 328 MB。场景顺序：Act1_ROC、Act2_1560、Act3_1560、Act4_1941、**Act5_1945**、
Map_Yongchang_ROC、Act1_1941、Map_Yongchang_MING。还没有在 VM 里冒烟。

---

## 6. 验收

✅ 已做到且探针 / 冒烟 / 截图验证过，⚠️ 有占位或打了折扣，⏸ 没做。

**策划案 §8**
- ✅ 50 个互动点都有位置、动作、文化说明和 flag（§5.5）。
- ✅ 单周目可触发数随玩法 35—50：只做主线 35 个（F1 可选另加 1），做部分小人物 38—43 个，全收集 50 个。
- ✅ 修谱工序完整：开匣 → 验页（配纸）→ 补页 → 压平 → 缝线 → 题签 → 写名 → 钤印 → 写跋 → 装匣，按顺序做，跳不过去。
- ✅ 三个名字都能写，父亲（A / B / C）、无名义兵（A / B）随第四幕和第三幕结果不同，探针逐路线验证页槽贴图。
- ✅ 路祭、旗阵、龙灯、起驾、随队、收谱都可玩。
- ✅ 第四幕 → 第五幕无硬切（谱页 match cut + 异步加载，冒烟测试验证）。
- ✅ 10 结局都可进入（判定见 §5.4；探针覆盖其中 4 种），结局页只有标题、短诗、「后来」，不剧透。
- ✅ 没有八波战斗，也没有任何战斗。
- ✅ 文化说明一行、≤ 40 字，只出现在提示条和右上角，不弹窗；只有起驾选随队 / 领队会停下来等选择。

**文化细化 §9**
- ✅ 50 个互动点；14 个小人物互动全部可选，不锁主线（探针第 2 条路线一个都不做也能到结局）。
- ✅ 五段有新旧对照：祠堂新瓦旧瓦、新牌旧牌、新幡；街市旧标语刷石灰透旧字、寻人墙、湿了一角的中元告示；庙前猪头小了、空桌空碗；环海楼新布补旧旗；夜街暖灯与空椅。
- ✅ 小人物有名字、外形、动作、口头禅（对白里）、结局回响（「后来」）。
- ✅ 巡游队伍实际沿主街移动；孩子（G2 / G6 / G12）、老人（林阿婆、王秉之）、返乡者（阿良，G7）按完成情况进队。
- ✅ 空椅 / 空碗 / 无名牌位在庙前侧案和路祭点持续可见。
- ✅ 没有大合唱 / 慢动作（也还没有音频）。

**建模与场景方案 §8**
- ✅ `Act5_1945.unity` 从头走到尾，不读旧场景；可走性网格确认所有站位走得到、主街 6 m 全程可走。
- ✅ 修谱 12 个互动完整（同上）。✅ 三个名字随第四幕不同。✅ 路祭 7、旗阵 5、龙灯 6 全部可触发。✅ 起驾 / 随队 / 复礼 / 收谱可玩。
- ✅ 第五幕内部不 Loading（只有 1.2 s 黑场）。✅ 巡游不是纯文字，队伍实际在主街移动。
- ✅ 方案 §3 P0 6 件、§3.1 P1 8 件道具 + 3 个人物变体、§4.2 动作 12 个、§4.3 其他角色动作 13 个、§5.2 文字贴图（55 张 ≥ 20）、§5.3 VFX 8 个都已做；
  文化细化 §7.1 道具 12 件、§7.2 人物 6 个（另改装 5 个）、§7.3 动作 12 个都已做。

**其他说明**
- ⚠️ **UI**：§5.1 的 8 套 UI（修谱工序、写名、路祭、旗、龙、巡游、图鉴、结局）现在都是 IMGUI 占位：目标栏、提示条、进度条、页面面板、对白、
  随队 / 领队二选一、图鉴、结局页（标题 + 短诗 + 后来），没有美术。
- ⏸ **音频**：§5.4 的 10 种声音没做。动画事件（`Gong`、`DrumHit`、`Brush`、`Needle`、`Stitch`、`Stamp`、`Splash`、`Ignite`、`Footstep`……）已从
  `RupuAnimEventRelay.OnEvent` 发出，接 AudioSource 就能用。收音机有 `FX_Sound` 挂点。
- ⚠️ **手动通关**：方案 §7 第五步要求手动通关 2 次。目前是编辑器探针 4 条路线 + Play 模式冒烟 1 条，还需要人在编辑器和 Windows 包里各玩一遍。

---

## 7. 遗留问题

1. **托物不跟手骨**：谱匣、残旗、祭文托在胸前的空物体 `A5_Carry` 上（同第四幕），走路时会和摆臂穿插；毛笔、擦布、令旗、号角是真的挂在 `SOCKET_Hand_R`，没为握姿调旋转。
2. **巡游走位是折线补间**：队伍沿主街中线走，成员直线插值，不走导航网格；龙灯手没有和龙灯提杆真正握在一起（站在杆旁播舞龙循环）。旗手的旗、引路牌是挂在人物根上，不跟手。
3. **阶段之间人物是瞬移的**：王秉之、林阿婆在换阶段时直接出现在下一处（玩家都在别处）。
4. **夜景光照**：主街 10 盏点光 + 灯笼串烛火，URP 每物体 4 盏附加光的限制下店铺墙面明暗会跳；建议以后改烘焙光照 / 光照探针（同第四幕遗留 7）。
5. **清晨祠门外偏暗**：早晨太阳从西北低角度照，祠门外被南侧店铺挡住阴影，截图里门外偏暗。可以把清晨太阳 yaw 调大或加一盏补光。
6. **D5 舞龙**：连按 6 下每下龙身整体前移 2 m，是位移 + 左右摆，不是逐节跟随的舞龙轨迹；正式版应该用 `Act5Crowd` 的路径逻辑。
7. **借用的动作**：A1 推门借 `A2_PushLoop`，A2 取匣借 `A4_TakeBook`，A7 题签借 `A4_WriteTitleLoop`，A12 / E3 / E4 告祖借 `KneelPray`，B4 读祭文借 `A4E_FlipLedger`，
   C3 楔紧借 `A3_PlantFlag`，C5 旗语借 `A3_RaiseFlag`，G4 系灯借 `A4_WrapCloth`；`A5_CloseCase` 做了但收谱时目前用 `KneelPray`。
8. **河灯漂流**：放到水面后用 40 s 的直线补间漂走，不随水流转向；漂出河道西端前没有回收。
9. **`CH_WangYan_1945_Rain`**：方案标「可选」，模型和斗笠蓑衣做了，第五幕流程里没有雨戏，没用上。
