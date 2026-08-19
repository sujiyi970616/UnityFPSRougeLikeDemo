## Purpose

定义增强版 ServiceLocator 的行为契约，管理全局服务的注册、生命周期、发现和验证，同时保持与当前静态访问模式的兼容性。

---

## ADDED Requirements

### Requirement: 服务注册支持生命周期

`ServiceLocator` SHALL 支持两种服务生命周期：

- **Singleton**：全局唯一实例，首次注册后持续存在直到 `Shutdown()`
- **Transient**：每次 `Get<T>()` 返回新实例

注册 API：
- `ServiceLocator.Register<T>(T instance)` — 将已有实例注册为 Singleton
- `ServiceLocator.Register<T>(Lifetime.Singleton, Func<T> factory)` — 惰性创建
- `ServiceLocator.Register<T>(Lifetime.Transient, Func<T> factory)` — 每次新建

#### Scenario: 注册 EventBus 为 Singleton

- **WHEN** Bootstrap 调用 `ServiceLocator.Register<IEventBus>(new EventBus())`
- **THEN** 后续所有 `ServiceLocator.Get<IEventBus>()` 返回同一个实例
- **AND** 所有模块共享同一个事件总线

#### Scenario: 注册 Transient 服务

- **WHEN** 注册了 `ServiceLocator.Register<ISkillPool>(Lifetime.Transient, () => new SkillPool())`
- **THEN** 每次 `ServiceLocator.Get<ISkillPool>()` 返回新实例
- **AND** 不同调用者拥有独立的技能池

---

### Requirement: 服务初始化与销毁

`ServiceLocator` SHALL 提供生命周期钩子：

- `ServiceLocator.Initialize()` — 按注册顺序创建所有标记为 Singleton 的惰性服务
- `ServiceLocator.Shutdown()` — 按注册的逆序调用所有 IDisposable 服务的 `Dispose()`，然后清空容器
- `ServiceLocator.Reset()` — 立即清空所有服务（Editor 测试模式专用）

#### Scenario: 游戏正常退出

- **WHEN** 游戏退出时调用 `ServiceLocator.Shutdown()`
- **THEN** 所有实现了 `IDisposable` 的服务按注册逆序执行 `Dispose()`
- **AND** 所有事件订阅被清理
- **AND** 不会出现"服务已被销毁但仍被引用"的错误

---

### Requirement: 依赖验证

`ServiceLocator` SHALL 提供 `Validate()` 方法，检查所有已注册接口的依赖完整性：

- 检查是否有接口已注册但无实现
- 检查循环依赖（A → B → A）
- 在 Unity Editor 的 Play Mode 进入前自动触发（可选）

#### Scenario: 开发阶段发现缺失的服务注册

- **WHEN** 开发者新增了 `IAudioManager` 接口但忘记在 Bootstrap 中注册
- **THEN** `Validate()` 输出警告：`IAudioManager has no implementation registered`
- **AND** 在 Editor 控制台中显示警告而非静默失败

---

### Requirement: 向后兼容

`ServiceLocator.TryGet<T>(out T service)` 方法 SHALL 保持与当前相同的签名和行为：

- 服务已注册 → `out` 返回服务实例，返回 `true`
- 服务未注册 → `out` 返回 `null`，返回 `false`，不抛出异常

`ServiceLocator.Get<T>()` SHALL 保持一致：未注册时抛出 `InvalidOperationException`。

#### Scenario: 现有代码迁移

- **WHEN** 将当前 `EnemyBase.cs` 中的 `ServiceLocator.TryGet<IEventBus>(out _eventBus)` 迁移到新项目结构
- **THEN** 该行代码保持不变即可正常工作
- **AND** 不需要修改任何调用方代码
