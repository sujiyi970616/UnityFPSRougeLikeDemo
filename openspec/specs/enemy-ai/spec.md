## Purpose

定义敌人 AI 的策略模式架构，将 AI 决策逻辑从渲染/物理代码中解耦，支持不同敌人类型使用不同的行为策略，且新增策略类型不影响已有敌人。

---

## ADDED Requirements

### Requirement: IEnemyBrain 策略接口

每个敌人的 AI 行为 SHALL 通过实现 `IEnemyBrain` 接口的策略对象驱动：

- `void Initialize(EnemyActor actor, Transform player)` — 初始化，注入宿主和玩家引用
- `void UpdateBrain()` — 每帧调用，决策当前行为
- `EnemyState CurrentState { get; }` — 当前 AI 状态

`EnemyActor`（原 `EnemyBase`）SHALL 持有 `IEnemyBrain` 引用，在 `Update()` 中调用 `_brain.UpdateBrain()`。所有 AI 逻辑 SHALL 位于策略类中，EnemyActor 只负责：属性管理、伤害处理、物理移动（CharacterController.Move）、死亡销毁。

#### Scenario: 创建巡逻型敌人

- **WHEN** 通过 EnemySpawner 生成一只普通 Drone
- **THEN** 使用 `EnemyBrainFactory.CreateBrain("patrol")` 创建 PatrolBrain
- **AND** PatrolBrain.UpdateBrain() 检测玩家距离
- **AND** 距离 > 检测范围时执行巡逻
- **AND** 距离 ≤ 检测范围时切换到 Chase 状态

#### Scenario: 创建 BOSS 敌人

- **WHEN** 通过 EnemySpawner 生成一只 BOSS
- **THEN** 使用 `EnemyBrainFactory.CreateBrain("boss")` 创建 BossBrain
- **AND** BossBrain.UpdateBrain() 实现阶段切换逻辑（50% HP 进入狂暴阶段）
- **AND** BossBrain 可以调用特殊攻击模式（范围攻击、召唤小怪等）

---

### Requirement: AI 状态定义

`EnemyState` 枚举 SHALL 包含以下状态：

| 状态 | 含义 |
|------|------|
| `Idle` | 待机，原地不动 |
| `Patrol` | 在出生点附近的巡逻范围内随机移动 |
| `Chase` | 向玩家移动（追击速度 > 巡逻速度） |
| `Attack` | 到达攻击范围，执行攻击 |
| `Dead` | 死亡状态，不响应任何 AI 逻辑 |

状态转换逻辑 SHALL 完全由 `IEnemyBrain` 实现决定，EnemyActor 不参与 AI 决策。

#### Scenario: AI 状态转换

- **WHEN** 巡逻中的敌人发现玩家进入检测范围
- **THEN** 状态从 `Patrol` 转换为 `Chase`
- **AND** 移动速度从 `patrolSpeed` 切换到 `chaseSpeed`
- **AND** 当玩家脱离检测范围 1.5 倍时，状态从 `Chase` 恢复到 `Patrol`

---

### Requirement: EnemyBrain 可替换性

`EnemyActor` 的 AI 策略 SHALL 可在运行时替换。`EnemyActor.SetBrain(IEnemyBrain)` 方法 SHALL 支持切换策略。

#### Scenario: 敌人被激怒后切换 AI 策略

- **WHEN** 实现了"激怒"机制
- **THEN** 调用 `enemy.SetBrain(new BerserkBrain())` 
- **AND** 新 Brain 在 `Initialize()` 中读取当前 EnemyActor 状态
- **AND** 之后每帧执行狂暴 AI 逻辑（更高移速、更短攻击间隔）
