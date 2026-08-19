## 1. Framework 层：UI 栈核心

- [x] 1.1 定义 `UIType` 枚举与 `UILayerDef` 描述符（`Id` / `Type` / `BlockInput` / `PauseGame` / `Persistent`）
- [x] 1.2 实现 `UILayerStack` 类：内部有序栈 + 按深度分配 `sortingOrder`（`base + depth`）
- [x] 1.3 实现 `Open(def, pauseOverride?, blockInputOverride?)`：入栈、Fullscreen 隐藏下层、Floating 叠加
- [x] 1.4 实现 `Close()`（弹顶）、`Close(id)`（级联弹到含 id）、`ClearAll()`（弹到 Persistent 层）
- [x] 1.5 实现派生状态：`IsInputBlocked`（任一有效 `BlockInput=true`）与 `pauseCount`（有效 `PauseGame=true` 层数）
- [x] 1.6 实现暂停事件发布：`pauseCount` 0→1 发 `PauseRequested`，1→0 发 `PauseReleased`
- [x] 1.7 在 `Bootstrap.RegisterFrameworkServices` 中注册 `UILayerStack` 到 `ServiceLocator`

## 2. Application 层：协调器与状态机

- [x] 2.1 定义 `StateChanged` 事件（含游戏状态字段），由 `GameStateMachine.SetState` 发布
- [x] 2.2 实现 `UICoordinator`：集中订阅 `StateChanged`，映射「游戏状态 → 开关哪些面板」
- [x] 2.3 改造 `GameStateMachine`：删除 `PausedState`，暂停改为栈事件驱动的 `IsPaused` 标志
- [x] 2.4 让状态机订阅 `PauseRequested` / `PauseReleased`，切换 `IsPaused` 与 `Time.timeScale`
- [x] 2.5 更新 `GameState` 枚举与 `State` 属性，使暂停不再改变当前状态

## 3. 面板迁移

- [x] 3.1 迁移 HUD 面板：注册为 `Floating, Persistent=true`，去掉手写 canvas 排序逻辑
- [x] 3.2 迁移暂停菜单面板：注册为 `Fullscreen, BlockInput=true, PauseGame=true`
- [x] 3.3 迁移 `InventoryPanel`：去掉手写 `Time.timeScale` / `UIManager.Open` / `GameObject.Find("PauseCanvas")`
- [x] 3.4 迁移 `SkillSelectorUI`：改为通过栈打开/关闭，去掉手写 timeScale 与光标逻辑
- [x] 3.5 迁移 `WeaponReplaceUI`：同上
- [x] 3.6 迁移主菜单 / 角色选择 / 游戏结束面板：注册各自 `UILayerDef`，由 `UICoordinator` 统一开关

## 4. 清理与调试

- [x] 4.1 删除或改造 `UIManager` 静态计数器（其职责由 `UILayerStack` 派生状态取代）
- [x] 4.2 新增 HUD 调试管理器：独立控制 HUD 显隐开关
- [x] 4.3 移除 `InputManager` 中被栈取代的旧阻断路径，保留兼容层（如 `ForceUnblock`）

## 5. 验证

- [x] 5.1 回归「暂停菜单 → 详细信息 → 关闭」：关闭详情后回到有按钮的暂停菜单，可继续/重开/返回菜单
- [x] 5.2 回归「暂停 → 重新开始」：角色从出生点落地并可正常移动/射击
- [x] 5.3 回归「暂停 → 返回主菜单」：清空栈并显示主菜单
- [x] 5.4 回归完整游戏流程：MainMenu → CharacterSelect → Playing → GameOver → MainMenu
- [x] 5.5 快捷键打开背包：本变更不包含该功能，暂缓实现（后续作为独立变更验证「不暂停、吞输入、关闭后回游戏」）
