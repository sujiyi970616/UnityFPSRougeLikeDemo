## Purpose

定义 UI 层的 MVP（Model-View-Presenter）架构规范，将 UI 显示逻辑与控制逻辑分离，每个面板支持代码生成和 Prefab 双实现，Presenter 可独立于 Unity 进行单元测试。

---

## ADDED Requirements

### Requirement: View 接口隔离

每个 UI 面板 SHALL 定义对应的 `I*View` 接口，描述该面板的显示能力：

- View 接口只包含"显示什么"的方法（SetText、Show、Hide 等）
- View 接口 MUST NOT 包含业务逻辑（条件判断、状态计算等）
- Presenter 操作 View 时 SHALL 依赖接口而非具体实现类

#### Scenario: HUD View 接口

- **WHEN** 定义 HUD 的 View 接口 `IHUDView`
- **THEN** 接口包含：`SetHP(string text)`、`SetAmmo(string text)`、`SetWeaponName(string text)`、`SetKillCount(string text)`、`ShowDamageFlash(float duration)`、`ShowDamageDirection(Vector3 worldDir)`
- **AND** 不包含：`UpdateHP(float current, float max)` 这种需要计算的逻辑

---

### Requirement: Presenter 不依赖 UnityEngine

`Presenter` 类 SHALL 为纯 C# 类（不继承 `MonoBehaviour`），通过构造注入获取依赖。

Presenter SHALL：
- 持有 `I*View` 接口引用
- 从 `ServiceLocator` 获取 Model/Service 依赖
- 包含"更新什么、何时更新"的逻辑
- 可以在 EditMode 下通过注入 Mock View 进行测试

Presenter SHALL NOT：
- 直接持有 `GameObject`、`Transform`、`Text`、`Image` 等 Unity 类型引用
- 在 `Update()` 中执行（如果需要每帧更新，提供 `Tick()` 方法由 View 的 MonoBehaviour 调用）

#### Scenario: HUDPresenter 测试

- **WHEN** 开发者在 EditMode 中测试 `HUDPresenter`
- **THEN** 创建 Mock `IHUDView` 注入 Presenter
- **AND** 模拟 `DamageProcessedEvent` 发布
- **AND** 验证 Mock View 的 `ShowDamageFlash(0.1f)` 被调用
- **AND** 测试不需要启动 Unity Play Mode

---

### Requirement: View 双实现支持

每个 `I*View` 接口 SHALL 至少有一个实现。系统 SHALL 支持两种实现方式并存：

1. **CodeGen 实现**（`CodeGen*View`）：由代码创建 Canvas/UI 元素，不依赖 Prefab
2. **Prefab 实现**（`Prefab*View` 或 `UGUI*View`）：使用 Prefab 和 UGUI 组件

通过 `IAssetProvider` 判断是否存在对应的 UI Prefab，决定使用哪个实现。

#### Scenario: HUD 面板从代码生成切换到 Prefab

- **WHEN** 美术制作了 HUD Prefab 并打上 Addressables 标签 `ui_hud`
- **THEN** `IAssetProvider.HasAsset("ui_hud")` 返回 `true`
- **AND** 系统使用 `PrefabHUDView` 替代 `CodeGenHUDView`
- **AND** `HUDPresenter` 无需任何修改（它只依赖 `IHUDView` 接口）

---

### Requirement: UI Presenter 职责边界

每个 Presenter SHALL 通过 `ServiceLocator.Get<T>()` 或构造注入获取依赖的 Model/Service，SHALL NOT 直接访问另一个 Presenter 或 View 的实现。

Presenter 对 Model 的访问 SHALL 通过模块的公共接口进行，SHALL NOT 直接修改 Model 的内部状态。

#### Scenario: 技能选择面板 Presenter

- **WHEN** 玩家在技能选择面板中点击选择
- **THEN** `SkillSelectPresenter.SelectChoice(2)` 被调用
- **AND** 通过 `IRunManager.CompleteChoice(2)` 通知 Roguelike 模块
- **AND** 通过 `ISkillEffect.Apply(player)` 应用技能效果
- **AND** Presenter 不直接操作 `Time.timeScale`（该操作委托给 `GameStateMachine`）
- **AND** 通过 `_view.Hide()` 隐藏面板
