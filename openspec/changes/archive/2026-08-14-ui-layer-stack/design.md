## Context

当前 UI 面板（暂停菜单、背包、技能选择、游戏结束等）各自直接操作 `Time.timeScale`、`InputManager`、`Cursor`，并通过 `FindObjectOfType` / `GameObject.Find` 反向耦合。现有 [UIManager.cs](../../Assets/_Project/UI/UIManager.cs) 只是一个 `_openCount` 静态计数器，无法表达「类型 / 输入阻断 / 暂停 / 层级」这些正交属性。动机详见 proposal.md - Why。

约束：四层架构（Core → Framework → Modules → Application 单向依赖）；跨模块通信只走 EventBus 或公开接口；MVP 模式下 Presenter 不直接操作 `Time.timeScale`。

## Goals / Non-Goals

**Goals:**
- 用一个 `UILayerStack` 服务统一管理 UI 面板的注册、栈操作、排序、输入阻断与暂停计数。
- 把「暂停」从状态机剥离，改为由 UI 栈通过事件驱动。
- 支持「同一面板按场景差异化暂停/输入阻断」（快捷键打开背包 vs 暂停菜单打开背包）。

**Non-Goals:**
- 不改动 `ui-mvp` 的 View/Presenter 分离需求（本变更只引入栈管理，面板内部 MVP 结构由 `project-engineering-refactor` 继续推进）。
- 不引入第三方 UI 框架（继续用 UGUI + 代码生成）。
- 不处理 Addressables 资源加载（由 `asset-pipeline` 能力负责）。

## Decisions

### D1: 栈作为 Framework 服务，注册进 ServiceLocator

`UILayerStack` 放在 Framework 层，只依赖 Core（`EventBus`、`ServiceLocator`、`GameObject`）。它不引用 Application 的状态机。

- **理由**：状态机在 Application、栈在 Framework，二者不该互相引用；通过 EventBus 解耦符合项目规则。
- **备选**：把栈放在 Application —— 被否，因为 UI 面板可能在 Modules 层也需要（未来背包/技能选择等属于 Modules），栈应在更底层。

### D2: 描述符四属性正交（Type / BlockInput / PauseGame / Persistent）

`UILayerDef` 的四个字段彼此独立，不互相推导：

- `Type`（Floating/Fullscreen）只决定视觉层级关系：Fullscreen 覆盖（隐藏）下层，Floating 叠加（渲染在上、不隐藏）。
- `BlockInput` 独立决定是否吞游戏输入 —— **不再由 Type 推导**（用户明确要求）。
- `PauseGame` 独立决定是否暂停，可被 `Open` 覆盖。
- `Persistent` 决定 `ClearAll` 是否保留（HUD 唯一为 true）。

- **理由**：用户明确「是否吞输入也是注册属性，并非悬浮与否决定」；未来可能有「悬浮但吞输入」的模态小窗或「全屏但不吞输入」的展示面板。
- **备选**：`BlockInput` 由 `Type=Fullscreen` 推导 —— 被否，无法表达上述混合场景。

### D3: 覆盖/叠加由 Type 决定，排序由打开顺序决定

- Fullscreen 打开 → 隐藏其下所有层；关闭 → 还原。
- Floating 打开 → 不隐藏任何层，按排序渲染在最上。
- 每个层 `sortingOrder = base + 栈深度`，由栈自动分配。

- **理由**：符合用户对「覆盖（暂时隐藏）vs 叠加（同时显示、渲染在上）」的描述，且无需额外 `CoverBelow` 字段。

### D4: 暂停用「计数」而非布尔，经 EventBus 桥接状态机

栈维护 `pauseCount`（有效 `PauseGame=true` 的层数）。`0→1` 发布 `PauseRequested`，`1→0` 发布 `PauseReleased`，其余变化不发。

状态机订阅这两个事件，在 `PlayingState` 内部切换 `isPaused` 与 `Time.timeScale`。`PausedState` 被移除。

- **理由**：支持「暂停菜单 → 背包 → 关背包」这类嵌套暂停，避免关闭一个暂停面板就错误恢复。
- **备选**：暂停用布尔标志 —— 被否，嵌套暂停时布尔会在关第一层时就错误恢复。
- **备选**：状态机直接调用栈 —— 被否，会形成 Application → Framework 的反向依赖。

### D5: 集中式 UICoordinator 映射状态 → 面板

`UICoordinator`（Application）集中订阅 `StateChanged` 事件，映射「游戏状态 → 开关哪些面板」，而非让各状态或各 Presenter 各自订阅。

- **理由**：用户选择「集中处理」；避免每个 Presenter 都去理解状态机，也避免状态类里残留 UI 逻辑。
- **备选**：每个 Presenter 各自订阅 `StateChanged` —— 被否，UI 开关逻辑散落、易重复。

### D6: HUD 为唯一 Persistent 层，调试管理器单独控制

HUD 入栈且 `Persistent=true`，`ClearAll()` 停在它；HUD 只被「隐藏」不被「关闭」。其显隐由独立的调试管理器控制。

- **理由**：用户明确「悬浮也进栈」「ClearAll 清除到 HUD」「HUD 由单独调试管理控制开关」。
- **注意**：所有 UI（含悬浮）都进栈，允许存在多个悬浮层，各自按打开顺序定排序。

### D7: Open 支持覆盖参数

`Open(def, pauseOverride?, blockInputOverride?)`：未传参用描述符默认，传参覆盖。

- **理由**：用户明确「暂停属于面板层面，但也可打开时传参覆盖」；`BlockInput` 同样支持覆盖。

## Risks / Trade-offs

- **[迁移风险]** 现有 `InventoryPanel`/`SkillSelectorUI`/`WeaponReplaceUI` 等都手写了 timeScale/光标逻辑，重构时容易遗漏某处 → 迁移时用 `UILayerStack` 派生状态替换所有手写点，并以「暂停菜单→详细信息→关闭」这条回归路径做验证。
- **[排序冲突]** 多个层共用 `sortingOrder` 需保证唯一且递增 → 统一由栈按深度分配，禁止面板自设 sortingOrder。
- **[事件时序]** `PauseRequested`/`PauseReleased` 与 `StateChanged` 的先后顺序可能造成 timeScale 抖动 → 暂停事件只改 `isPaused`，状态切换事件只改 UI，二者正交、互不覆盖。
- **[兼容现有 GameState 枚举]** 外部代码仍查询 `GameState.Playing` 判断「是否在游戏」→ 保留该枚举，暂停作为 Playing 子状态（现已有此约定，见 GameStateMachine.State 属性）。

## Migration Plan

1. 新增 `UILayerStack` + `UILayerDef`（Framework），注册进 `ServiceLocator`。
2. 新增 `UICoordinator`（Application），接管状态 → 面板映射。
3. 迁移各面板：去掉手写 `Time.timeScale` / `InputManager` / `Cursor` 逻辑，改为在栈中注册 `UILayerDef`。
4. 改造 `GameStateMachine`：删除 `PausedState`，`PlayingState` 增加 `isPaused`，订阅暂停事件。
5. 删除 `UIManager` 静态计数器（或改造为栈的薄包装）。
6. 回归验证：暂停菜单 → 详细信息 → 关闭；暂停 → 重新开始；快捷键打开背包（若已实现）。

## Open Questions

无 —— 所有会影响 spec、方案或任务拆分的决策均已在本轮确定。
