## Why

当前全屏 UI 面板（暂停菜单、背包、技能选择、游戏结束等）各自直接操作 `Time.timeScale`、`InputManager` 输入阻断、`Cursor` 状态，并通过 `FindObjectOfType` / `GameObject.Find` 反向耦合到其它面板。这已导致一类软锁死缺陷（「暂停菜单 → 详细信息 → 关闭」后输入被永久阻断、空画布无法恢复）。同时，未来需要「快捷键打开背包」等按场景差异化暂停的需求，现有 `UIManager` 的单一计数器无法表达「类型 / 输入阻断 / 暂停 / 层级」这些正交属性。因此需要引入一个统一的 UI 层级栈管理器，把这些关注点收口到一处。

## What Changes

- 新增 `UILayerStack` 服务：统一管理所有 UI 面板的打开/关闭、排序、层级覆盖/叠加关系。
- 新增 `UILayerDef` 描述符：每个面板声明 `Type`(Floating/Fullscreen)、`BlockInput`、`PauseGame`、`Persistent` 四个正交属性。
- 暂停语义改为「计数」驱动：栈中有效暂停层数 0↔1 变化时发布 `PauseRequested` / `PauseReleased`。
- 输入阻断 `BlockInput` 与暂停 `PauseGame` 均支持 `Open` 时按参数覆盖（未传则用面板默认值）。
- 新增 `UICoordinator`：集中订阅 `StateChanged`，映射「游戏状态 → 开关哪些面板」，取代各状态自建 UI。
- HUD 作为唯一 `Persistent=true` 层，`ClearAll()` 停于 HUD；HUD 的显隐开关交给独立调试管理器。
- **BREAKING**：`GameStateMachine` 不再拥有 UI，删除 `PausedState`；暂停降级为 `PlayingState` 内部 `isPaused` 标志，由栈事件驱动。
- **BREAKING**：移除/重构现有 `UIManager` 静态计数器，以及各面板手写的 `Time.timeScale` / 光标 / 输入阻断逻辑。

## Capabilities

### New Capabilities
- `ui-layer-stack`: UI 层级栈管理系统——面板注册、栈操作（Open/Close/Close(id)/ClearAll）、输入阻断、暂停计数、排序与覆盖/叠加关系。

### Modified Capabilities
- `game-state-machine`: 移除 `PausedState`，暂停改为由 UI 栈驱动的 `PlayingState` 内部标志；状态机不再直接管理 UI 显示。

## Impact

- **受影响代码**：`UIManager.cs`（替换）、`InventoryPanel.cs`、`HUDController.cs`、`SkillSelectorUI.cs`、`WeaponReplaceUI.cs`、`GameStateMachine` 及全部状态类（`PlayingState` / `PausedState` / `MainMenuState` / `GameOverState` / `CharacterSelectState`）。
- **新增**：`UILayerStack`（Framework）、`UILayerDef`、`UICoordinator`（Application）、HUD 调试管理器。
- **依赖**：Core（`EventBus`、`ServiceLocator`）、Framework（新增栈服务）、Application（状态机与协调器）。
- **关联能力**：与 `ui-mvp`（面板 View/Presenter 分离）、`asset-pipeline`（面板 CodeGen/Prefab 双实现）互补，不改变其需求。
