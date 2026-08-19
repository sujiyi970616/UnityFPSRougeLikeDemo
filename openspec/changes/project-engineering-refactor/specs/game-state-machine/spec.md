## Purpose

定义独立的游戏状态机系统，每个游戏状态为独立类文件，状态机负责状态切换和生命周期管理，替代当前 GameLoopManager 中单一 God Class 承载全部状态逻辑的架构。

---

## ADDED Requirements

### Requirement: IGameState 接口

每个游戏状态 SHALL 实现 `IGameState` 接口：

- `void Enter()` — 进入状态时调用一次，初始化 UI、设置 Time.timeScale
- `void Exit()` — 离开状态时调用一次，清理 UI、取消订阅
- `void Update()` — 每帧由状态机调用（仅在当前激活状态下执行）

#### Scenario: MainMenuState 进入

- **WHEN** 游戏启动后 Bootstrap 调用 `GameStateMachine.SetState(new MainMenuState())`
- **THEN** `MainMenuState.Enter()` 被调用
- **AND** `Time.timeScale = 0`
- **AND** 光标解锁，显示主菜单 UI
- **AND** 菜单按钮点击后触发 `GameStateMachine.SetState(new CharacterSelectState())`

#### Scenario: 从 Playing 切换到 GameOver

- **WHEN** 玩家死亡后 `ActorDeathEvent(IsPlayer=true)` 被发布
- **THEN** `PlayingState` 订阅该事件，调用 `GameStateMachine.SetState(new GameOverState())`
- **AND** `PlayingState.Exit()` 清理战斗 UI
- **AND** `GameOverState.Enter()` 显示 Game Over 面板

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
| `PausedState` | 暂停（暂停面板、设置面板、物品栏） |
| `GameOverState` | 游戏结束（统计、重开/返回菜单） |

#### Scenario: 完整游戏流程

- **WHEN** 玩家走完一次完整游戏流程
- **THEN** 状态机经历：MainMenu → CharacterSelect → Playing → Paused（暂停）→ Playing → GameOver → MainMenu
- **AND** 每个状态的 Enter/Exit 正确管理了 Time.timeScale 和光标状态
