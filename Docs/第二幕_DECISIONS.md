# 第二幕决策记录

## 靠山案墙线（2026-11-26 确认）

**决定：B 案，保南岸粮道。**

```text
西墙：x = -140（推至罗山脚，圈进西郊水田）
南墙：z = -185（保持原南墙，不北缩）
北墙：z = 185
东墙：x = 113
```

靠山案的墙线：

```text
(113, -140)
→ (113, -185)
→ (-140, -185)
→ (-140, 185)
→ (-113, 185)
```

代价：

- 西墙变长，但圈进 `FD_OutW_N / FD_OutW_S` 西郊水田
- 南墙维持 `z=-185`，保住南岸河岸与粮道
- 比贴河案多一段西墙，银耗与工期更高

以下位置随之改为南墙 `z=-185`：

- `GateTower_S_Hill`: `(-12, -185)`
- `WaterGate_S1_Hill`: `(-40, -185)`
- `WaterGate_S2_Hill`: `(48, -185)`

不再使用原来的 `z=-140` 北缩南墙。

## 资产生成

对应修改在：

```text
Tools/blender/rupu_act2.py
WALL_HILL
CORNERS["Wall_Hill"]
GATES["GateTower_S_Hill"]
WATERGATES["WaterGate_S1_Hill" / "S2_Hill"]
```

重新生成沙盘：

```bash
Blender -b --factory-startup -P Tools/blender/build_yongchang.py -- --only ENV_SandTable,PROP_Sand_Wall,PROP_Sand_Gate,PROP_Sand_WaterGate --force
```
