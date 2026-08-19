## Purpose

定义独立的游戏状态机系统，每个游戏状态为独立类文件，状态机负责状态切换和生命周期管理，替代当前 GameLoopManager 中单一 God Class 承载全部状态逻辑的架构。

---

## ADDED Requirements

### Requirement: IGameState 接口

每个游戏状态 SHALL 实现 `IGameState` 接口：

- `void Enter()` — 进入状态时调用一次
- `void Exit()` — 离开状态时调用一次
- `void Update()` — 每帧由状态机调用（仅在当前激活状态下执行）

状态 SHALL NOT 直接管理 UI 显示、`Time.timeScale` 或光标状态；这些关注点由 UI 层级栈与 UI 协调器负责。

#### Scenario: 状态不再拥有 UI

- **WHEN** 一个游戏状态进入或退出
- **THEN** 该状态只处理游戏流程逻辑
- **AND** UI 面板的开关由 UI 栈/协调器响应状态变化事件完成

---

### Requirement: GameStateMachine 状态调度

`GameStateMachine` SHALL 作为轻量级状态调度器：

- 持有当前激活状态引用 `IGameState Current`
- `SetState(IGameState next)` → 调用 `Current.Exit()` → `next.Enter()` → 更新 `Current`
- `Update()` → 委托给 `Current?.Update()`

状态机 SHALL NOT 包含任何状态具体的逻辑代码，只负责调度。

#### Scenario: 状态正常切换

- **WHEN** `SetState(newGameState)` 被调用
- **THEN** 旧状态的 `Exit()` 先于新状态的 `Enter()` 执行
- **AND** `Current` 引用更新为新状态
- **AND** 后续 `Update()` 调用转发给新状态

---

### Requirement: 必有的游戏状态

系统 SHALL 提供以下状态实现：

| 状态类 | 对应游戏阶段 |
|--------|-------------|
| `MainMenuState` | 主菜单（开始/设置/退出） |
| `CharacterSelectState` | 角色选择（三个职业卡片） |
| `PlayingState` | 游戏进行中（HUD、战斗、暂停检测） |
| `GameOverState` | 游戏结束（统计、重开/返回菜单） |

暂停 SHALL NOT 作为独立状态存在；暂停由 UI 层级栈通过事件驱动 `PlayingState` 内部的 `isPaused` 标志，不改变状态机的当前状态。

#### Scenario: 完整游戏流程

- **WHEN** 玩家走完一次完整游戏流程
- **THEN** 状态机经历：MainMenu → CharacterSelect → Playing → GameOver → MainMenu
- **AND** 暂停与恢复由 UI 栈事件驱动，不产生状态切换
