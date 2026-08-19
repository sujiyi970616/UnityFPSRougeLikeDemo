## Why

当前 FPS Roguelike 项目处于原型阶段，所有代码位于单一 Assembly-CSharp 程序集，GameLoopManager 承载了状态机、UI构建、世界生成、暂停系统等全部职责（780行），各模块通过 `FindObjectOfType`、静态 `ServiceLocator`、以及直接修改 ScriptableObject 字段进行紧耦合通信。美术表现全部硬编码在 C# 中（`GameObject.CreatePrimitive`），无法接入外部资产。随着功能持续增长，改一行代码可能触发连锁 bug，新增一个模块需要改动核心类，风险越来越高。现在进行工程化改造，建立模块边界和资产管线，让后续迭代速度和稳定性大幅提升。

## What Changes

### 架构层
- **引入 Assembly Definition**：每个模块独立编译，修改一处只重编译依赖项
- **拆分 GameLoopManager**：提取 GameStateMachine、WorldBuilder、MenuBuilder、UIBuilder 四个独立类
- **ServiceLocator 增强**：增加 Lifetime 管理、工厂注册、Validate 验证、生命周期钩子
- **模块接口化**：每个模块对外暴露接口（IEnemySpawner、ISkillEffect 等），内部实现自由替换

### 资产管线
- **新增 IAssetProvider 接口**：抽象所有视觉资源获取
- **CodeGenAssetProvider**：将当前硬编码几何体封装为 Provider 默认实现
- **AddressablesAssetProvider**：支持加载美术制作的真实模型/贴图/音效
- **CompositeAssetProvider**：优先真实资产 → 回退代码生成，美术可渐进式替换

### 模块解耦
- **技能系统重构**：每个技能独立实现 `ISkillEffect`，不再直接修改 `WeaponDefinition` 实例
- **AI 策略化**：Enemy AI 提取为 `IEnemyBrain` 接口，支持 Patrol/Chase/Boss 不同策略
- **UI MVP 化**：每个面板拆分为 View（`IView` 接口）+ Presenter（纯逻辑），支持代码生成/Prefab 双实现

### 工程规范
- **新增四层项目规范**：命名规范、架构规范、代码规范、资产规范

## Capabilities

### New Capabilities
- `project-structure`: 项目目录结构与模块分层（Core/Framework/Modules/Application）
- `asset-pipeline`: 资产管线，IAssetProvider 接口与双 Provider 实现
- `skill-system`: 技能系统重构，ISkillEffect 接口与独立技能类
- `enemy-ai`: 敌人 AI 策略模式，IEnemyBrain 接口
- `di-service-locator`: 增强版 ServiceLocator，生命周期管理与验证
- `game-state-machine`: 独立的状态机系统，每个状态独立文件
- `ui-mvp`: UI MVP 模式，View 接口 + Presenter 分离

### Modified Capabilities
- （此变更尚未修改任何已存在的 spec，所有能力均为新增）

## Impact

- **影响文件数**：全部 ~35 个 .cs 文件需要移动/重组织
- **编译边界**：从 1 个 Assembly-CSharp → 10+ 个 .asmdef
- **外部依赖**：Addressables（资产管线），无需第三方 DI 框架
- **游戏行为**：Phase 0-1 不改变任何运行时行为（纯结构重组）; Phase 2-3 重构内部实现但保持外部行为一致
- **迁移策略**：4 个 Phase 渐进式，每 Phase 产出可独立运行的游戏
