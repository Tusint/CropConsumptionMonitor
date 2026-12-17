# CropConsumptionMonitor
一款能够监测植物所需材料的总量的mod

## ✨ 功能特性

* **精准排除野生作物**：同时从 `Components.PlantablePlots`（种植盆/土培砖/液培砖，覆盖冰息萝卜等非 `Crop` 组件植物）与 `Components.Crops` 收集植物，并使用 `HashSet` 去重，通过 `ReceptacleMonitor.Replanted` 严格过滤掉野生作物。
* **兼容《眼冒金星》变异植物**：通过反射读取 `FertilizationMonitor.Instance` 上的私有实例字段 `consumedElements`，兼容经 `ScaleConsumedElements` 缩放后的变异植物消耗速率（读取失败时自动回退至 `def.consumedElements`）。
* **双口径消耗统计**：
  * **理论满载消耗**：当前小行星所有已种植驯化作物的满载消耗总和（含暂时枯萎/停产的作物）。
  * **当前实际消耗**：仅统计当前处于活跃吸收状态（`replanted.fertilized.absorbing` / `replanted.irrigated.absorbing`）的作物。
* **库存续航与预警**：将每秒消耗速率（`kg/s`）换算为每周期消耗（`× 600` 秒），结合 `WorldInventory` 计算预计剩余周期，并根据阈值自动标黄预警或标红严重预警。
* **按作物细分消耗**：支持在面板内一键展开/收起按作物种类细分的消耗清单，方便快速排查“吃粮大户”。
* **可交互悬浮面板**：
  * 默认按 `F8` 开关窗口，支持拖拽标题栏移动、实时调节字号（`A-` / `A+`）、切换理论/实耗模式及手动刷新。
  * 自动限制窗口不超出屏幕范围，采用低频定时刷新（仅在面板打开时按间隔刷新），无额外每帧全图扫描开销。

---

## 📦 安装方式

1. 下载 Release 安装包，或使用项目编译 `Release`（`net48`），提取以下文件：
   * `CropConsumptionMonitor.dll`
   * `mod.yaml`
   * `mod_info.yaml`
   * `config.json`（可选，缺失时模组会在首次加载自动生成默认配置）
2. 将上述文件放入游戏本地模组目录：
   * **Windows**：`Documents\Klei\OxygenNotIncluded\mods\local\CropConsumptionMonitor`
   * **macOS / Linux**：`~/.config/unity3d/Klei/Oxygen Not Included/mods/local/CropConsumptionMonitor`
3. 启动《缺氧》，在主菜单 **模组 (Mods)** 中启用 **CropConsumptionMonitor** 并重启游戏。
4. 进入存档后按 **`F8`**（可在 `config.json` 中修改）即可开关统计面板。

---

## ⚙️ 配置说明 (`config.json`)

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

---

## ⚠️ 已知说明

* **`[液]` 液体物资库存口径**：面板中的液体库存读取自原版 `WorldInventory`，仅统计**已装瓶或可搬运的液体**，不包含蓄水池与管道内的散装液体。

---

## ✨ Features

* **Accurate Wild-Plant Exclusion:** Collects plants from both `Components.PlantablePlots` (covering non-`Crop` domesticated plants such as Wheezeworts) and `Components.Crops`, deduplicates with a `HashSet`, and strictly filters out wild plants via `ReceptacleMonitor.Replanted`.
* **Spaced Out! Mutation Support:** Uses reflection to read the private instance field `consumedElements` on `FertilizationMonitor.Instance`, supporting mutated plants whose consumption rates are modified by `ScaleConsumedElements` (automatically falls back to `def.consumedElements` if unavailable).
* **Dual Consumption Modes:**
  * **Theoretical (Full-Load) Consumption:** Sum of all cultivated crops on the active asteroid (including temporarily wilting or idle plants).
  * **Actual (Active) Consumption:** Sum of only actively absorbing plants (`replanted.fertilized.absorbing` / `replanted.irrigated.absorbing`).
* **Inventory Runway & Threshold Alerts:** Converts per-second rates (`kg/s`) into per-cycle consumption (`× 600` seconds), queries `WorldInventory` to estimate remaining cycles, and highlights low-runway resources in yellow (warning) or red (critical).
* **Per-Crop Breakdown:** Toggleable breakdown listing consumption by crop species to quickly spot heavy resource consumers.
* **Interactive Overlay Window:**
  * Toggle with `F8` (configurable), drag the title bar to reposition, adjust font size on the fly (`A-` / `A+`), switch between Theoretical and Actual modes, or trigger a manual refresh.
  * Automatically clamped within screen bounds and refreshed on a configurable timer only while open (no per-frame full-map scanning).

---

## 📦 Installation

1. Download the Release archive, or build the project in `Release` (`net48`) and collect:
   * `CropConsumptionMonitor.dll`
   * `mod.yaml`
   * `mod_info.yaml`
   * `config.json` *(optional; a default config is generated automatically if missing)*
2. Copy the files into your local mods directory:
   * **Windows:** `Documents\Klei\OxygenNotIncluded\mods\local\CropConsumptionMonitor`
   * **macOS / Linux:** `~/.config/unity3d/Klei/Oxygen Not Included/mods/local/CropConsumptionMonitor`
3. Launch *Oxygen Not Included*, enable **CropConsumptionMonitor** in the **Mods** menu, and restart the game.
4. Press **`F8`** in-game (customizable in `config.json`) to toggle the monitor window.

---

## ⚙️ Configuration (`config.json`)

| Key | Type | Default | Description |
| :--- | :--- | :---: | :--- |
| `ToggleKey` | `string` | `"F8"` | Hotkey to toggle the panel (Unity `KeyCode` name) |
| `FontSize` | `int` | `18` | Base UI font size (`10–36`; also adjustable in-panel via `A-`/`A+`) |
| `BackgroundOpacity` | `float` | `0.94` | Dark panel background opacity (`0.3–1.0`) |
| `RefreshIntervalSeconds` | `float` | `1.5` | Auto-refresh interval in seconds while open (minimum `0.5`) |
| `IncludeWiltingInDefaultView` | `bool` | `true` | `true` = calculate remaining cycles using **Theoretical** rate by default; `false` = use **Actual** rate |
| `IncludeUnreachableInventory` | `bool` | `false` | `true` = include unreachable stock (`GetTotalAmount`); `false` = reachable stock only (`GetAmount`, matching the vanilla resource sidebar) |
| `WarningCyclesThreshold` | `float` | `10.0` | Yellow warning threshold (remaining cycles below this value) |
| `CriticalCyclesThreshold` | `float` | `3.0` | Red critical alert threshold (remaining cycles below this value) |
| `ShowCropBreakdownByDefault` | `bool` | `true` | Whether to expand the per-crop breakdown list by default |
| `WindowX` / `WindowY` | `float` | `60.0` / `100.0` | Initial top-left window position (pixels from top-left screen edge) |
| `WindowWidth` / `WindowHeight` | `float` | `900.0` / `680.0` | Initial window width and height (pixels; minimum `500×320`) |

---

## ⚠️ Notes

* **Liquid (`[液]`) Inventory Scope:** Liquid stock values are read from vanilla `WorldInventory`, which counts **bottled/deliverable liquid** only and does not include loose liquid inside pools or pipes.

---
