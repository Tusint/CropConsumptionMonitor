# CropConsumptionMonitor
一款能够监测植物所需材料的总量的mod

---

**兼容DLC**
**兼容带有植物标签的模组**
*tip: 面板中的液体库存读取自原版 WorldInventory，仅统计已装瓶或可搬运的液体，不包含蓄水池与管道内的散装液体。*

表格:
| 配置项 | 类型 | 默认值 | 说明 |
| :--- | :--- | :---: | :--- |
| `ToggleKey` | `string` | `"F8"` | 开关统计面板的快捷键（Unity `KeyCode` 名称） |
| `FontSize` | `int` | `18` | 界面基础字号（范围 `10~36`，面板内也可实时 `A-`/`A+` 调节） |
| `BackgroundOpacity` | `float` | `0.94` | 面板深色背景不透明度（范围 `0.3~1.0`） |
| `RefreshIntervalSeconds` | `float` | `1.5` | 面板打开时的自动刷新间隔（秒，最小 `0.5`） |
| `IncludeWiltingInDefaultView` | `bool` | `true` | `true` = 默认按**理论满载**计算剩余周期；`false` = 默认按**当前实耗**计算 |
| `IncludeUnreachableInventory` | `bool` | `false` | `true` = 含暂不可达库存（`GetTotalAmount`）；`false` = 仅可达可用库存（`GetAmount`，与右侧资源栏一致） |
| `WarningCyclesThreshold` | `float` | `10.0` | 黄色预警阈值（预计剩余周期低于此值标黄） |
| `CriticalCyclesThreshold` | `float` | `3.0` | 红色严重预警阈值（预计剩余周期低于此值标红） |
| `ShowCropBreakdownByDefault` | `bool` | `true` | 是否默认展开“按作物细分”列表 |
| `WindowX` / `WindowY` | `float` | `60.0` / `100.0` | 窗口初始左上角坐标（像素，相对屏幕左上角） |
| `WindowWidth` / `WindowHeight` | `float` | `900.0` / `680.0` | 窗口初始宽度与高度（像素，最小 `500×320`） |
