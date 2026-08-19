## Purpose

定义 FPS Roguelike 项目的目录结构、命名规范、模块分层规则和代码组织标准，确保所有开发者遵循一致的工程规范，模块间互不干扰，新增功能不影响已有模块。

---

## ADDED Requirements

### Requirement: 四层目录结构

项目 MUST 使用以下四层目录结构组织所有代码，每层有明确的依赖方向：

```
Assets/
├── _Project/
│   ├── Core/                    ← 核心层：零游戏逻辑，纯工具和服务
│   │   ├── FPSRoguelike.Core.asmdef
│   │   ├── ServiceLocator.cs
│   │   ├── EventBus.cs
│   │   ├── InputService.cs
│   │   ├── DebugSettings.cs
│   │   ├── Extensions/         ← Unity 扩展方法
│   │   └── Interfaces/         ← Core 层接口（IEventBus, IInputService）
│   │
│   ├── Framework/               ← 框架层：可复用的游戏系统基础
│   │   ├── FPSRoguelike.Framework.asmdef
│   │   ├── Stats/              ← ModifiableStat, DamageCalculator
│   │   ├── AssetPipeline/      ← IAssetProvider 及其实现
│   │   ├── ObjectPool/         ← 通用对象池
│   │   └── Audio/              ← 音频管理
│   │
│   ├── Modules/                 ← 模块层：独立的游戏功能模块
│   │   ├── Character/          ← FPSRoguelike.Modules.Character.asmdef
│   │   │   ├── Definitions/    ← ScriptableObject 数据定义
│   │   │   ├── Runtime/        ← MonoBehaviour 实现
│   │   │   ├── Interfaces/     ← IPlayerController 等对外接口
│   │   │   └── CharacterEvents.cs
│   │   │
│   │   ├── Weapon/             ← FPSRoguelike.Modules.Weapon.asmdef
│   │   │   ├── Definitions/
│   │   │   ├── Runtime/
│   │   │   └── Interfaces/
│   │   │
│   │   ├── Enemy/              ← FPSRoguelike.Modules.Enemy.asmdef
│   │   │   ├── Definitions/
│   │   │   ├── Runtime/
│   │   │   ├── AI/             ← IEnemyBrain 策略实现
│   │   │   └── Interfaces/
│   │   │
│   │   ├── Level/              ← FPSRoguelike.Modules.Level.asmdef
│   │   │   ├── Runtime/
│   │   │   └── Interfaces/
│   │   │
│   │   ├── Roguelike/          ← FPSRoguelike.Modules.Roguelike.asmdef
│   │   │   ├── Definitions/
│   │   │   ├── Skills/         ← ISkillEffect 实现
│   │   │   ├── Runtime/
│   │   │   └── Interfaces/
│   │   │
│   │   ├── Combat/             ← FPSRoguelike.Modules.Combat.asmdef
│   │   │   ├── Runtime/
│   │   │   ├── Events/
│   │   │   └── Interfaces/
│   │   │
│   │   └── UI/                 ← FPSRoguelike.Modules.UI.asmdef
│   │       ├── Views/          ← I*View 接口实现
│   │       ├── Presenters/     ← Presenter 逻辑
│   │       └── Interfaces/
│   │
│   └── Application/            ← 应用层：组装一切，驱动游戏流程
│       ├── FPSRoguelike.Application.asmdef
│       ├── Bootstrap.cs
│       ├── GameStateMachine/
│       ├── WorldBuilder.cs
│       ├── MenuBuilder.cs
│       └── UIBuilder.cs
│
├── Art/                        ← 美术资产（Addressables 管理）
│   ├── Characters/
│   ├── Weapons/
│   ├── UI/
│   ├── Audio/
│   └── Effects/
│
└── Content/                    ← ScriptableObject 数据资产
    ├── Characters/
    ├── Weapons/
    ├── Skills/
    └── Levels/
```

依赖方向 SHALL 为：`Application → Modules → Framework → Core`。下层 MUST NOT 引用上层。同层模块 MUST NOT 互相引用，所有跨模块通信通过 Core 层的 `IEventBus` 接口或 Framework 层的公共接口完成。

#### Scenario: 新增一个游戏模块

- **WHEN** 开发者要新增一个模块（例如 "Crafting 制作系统"）
- **THEN** 在 `Modules/` 下创建 `Crafting/` 目录，包含独立的 `.asmdef`，只依赖 Core 和 Framework
- **AND** 对外暴露 `Modules/Crafting/Interfaces/` 中的接口
- **AND** 其他模块通过 `ServiceLocator.Get<ICraftingSystem>()` 获取功能，不直接引用实现类
- **AND** 该模块的编译不影响任何已有模块

#### Scenario: 修改一个模块的内部实现

- **WHEN** 开发者修改 `Modules/Enemy/Runtime/EnemySpawner.cs` 的内部逻辑
- **THEN** 只重新编译 `FPSRoguelike.Modules.Enemy.asmdef` 和依赖它的 `Application.asmdef`
- **AND** 不触发 `Modules/Weapon`、`Modules/UI` 等无关模块的编译

---

### Requirement: C# 命名规范

项目 MUST 遵循以下 C# 命名约定：

| 类别 | 规范 | 示例 |
|------|------|------|
| 命名空间 | `FPSRougeLike.{Layer}[.{Module}]` | `FPSRougeLike.Modules.Enemy.AI` |
| 接口 | `I` 前缀 | `IEnemyBrain`, `IAssetProvider`, `IHUDView` |
| 基类 | `Base` 后缀 | `CharacterBase` |
| MonoBehaviour | 功能名称（无后缀） | `FPSController`, `EnemySpawner` |
| ScriptableObject | `Definition` / `Config` 后缀 | `WeaponDefinition`, `EnemyConfig` |
| 事件结构体 | `Event` 后缀 | `ActorDeathEvent`, `ScoreEvent` |
| Presenter 类 | `Presenter` 后缀 | `HUDPresenter`, `SkillSelectPresenter` |
| 工厂类 | `Factory` 后缀 | `EnemyBrainFactory` |
| private 字段 | `_camelCase` | `_currentHp`, `_eventBus` |
| 公共属性 | `PascalCase` | `CurrentHp`, `MaxHp` |
| 局部变量 | `camelCase` | `spawnPos`, `hitCount` |
| 常量 | `UPPER_SNAKE` 或 `PascalCase` | `MAX_ENEMIES` |
| bool 变量 | `is/has/can` 前缀 | `isDead`, `hasWeapon`, `canFire` |

#### Scenario: 新增类时检查命名

- **WHEN** 开发者创建新的 C# 文件
- **THEN** 类名遵循上述规范，命名空间反映模块层级
- **AND** Code Review 时命名不符的将被标记为需要修改

---

### Requirement: MonoBehaviour 编写规范

任何继承 `MonoBehaviour` 的类 SHALL 遵守以下规则：

1. **禁止在 `Update` 中使用 `FindObjectOfType<T>()`** —— 通过 `ServiceLocator.TryGet<T>()` 或构造注入获取依赖
2. **禁止公开 `public` 字段做 Inspector 依赖** —— 使用 `[SerializeField] private` 代替
3. **`Awake` 用于获取自身组件**（`GetComponent`），`Start` 用于获取外部依赖并初始化
4. **`OnDestroy` / `OnDisable` 中取消所有事件订阅** —— 避免内存泄漏和 zombie handler
5. **空引用检查** —— 对通过 `ServiceLocator.TryGet` 获取的服务，在使用前检查是否为 null

#### Scenario: 编写新的 MonoBehaviour

- **WHEN** 开发者编写一个 EnemyActor 类
- **THEN** `Awake()` 中调用 `GetComponent<CharacterController>()`
- **AND** `Start()` 中调用 `ServiceLocator.TryGet<IEventBus>(out _eventBus)` 并订阅事件
- **AND** 在 `OnDestroy()` 中取消所有事件订阅
- **AND** 不存在 `FindObjectOfType<PlayerController>()` 调用

---

### Requirement: Assembly Definition 规范

每个模块目录 SHALL 包含一个 `.asmdef` 文件：

- **文件名**：`FPSRoguelike.{Layer}[.{Module}]`
- **allowUnsafeCode**: `false`（除非性能关键路径）
- **autoReferenced**: `true`
- **overrideReferences**: `false`
- **rootNamespace**: 与目录层级对应
- **includePlatforms**: 至少包含 `Editor` 和 `Standalone`

Application 层 SHALL 引用所有 Module + Core + Framework。
Core 层 SHALL NOT 引用任何其他 .asmdef。

#### Scenario: 验证编译边界

- **WHEN** 运行 CI 检查或 Editor 验证脚本
- **THEN** 任何 Core 层 asmdef 引用 Modules 层 asmdef 的行为被检测为错误
- **AND** 任何 Module A 引用 Module B 的行为被检测为警告（应通过 Core 接口通信）

---

### Requirement: 事件通信规范

跨模块通信 SHALL 使用 `IEventBus` 的 `Publish<T>(T evt) where T : struct`。

- 事件定义为 `struct`（零 GC 分配）
- 事件结构体命名以 `Event` 结尾
- 发布方不关心订阅方是否存在
- 订阅方在 `OnDestroy`/`OnDisable` 中取消订阅

#### Scenario: Enemy 死亡后通知 UI 更新分数

- **WHEN** `EnemyActor.OnDeath()` 执行
- **THEN** 发布 `ScoreEvent { Score = 10, Reason = "击杀 无人机" }`
- **AND** `HUDPresenter` 订阅该事件并更新分数显示
- **AND** `EnemyActor` 不持有任何 UI 类的引用
