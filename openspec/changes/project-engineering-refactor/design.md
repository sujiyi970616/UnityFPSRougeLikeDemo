## Context

当前项目为 Unity 2021.3+ FPS Roguelike 原型，共 ~35 个 C# 文件，全部位于 `Assets/_Project/` 下，编译到单一 `Assembly-CSharp` 程序集。详见 proposal.md。

### 当前文件清单（改造输入）

| 文件 | 行数 | 职责 |
|------|------|------|
| `GameLoopManager.cs` | 780 | 状态机 + UI构建 + 世界生成 + 暂停 + 设置 + 菜单 |
| `ServiceLocator.cs` | 79 | 静态 DI 容器（Singleton 模式） |
| `EventBus.cs` | 78 | 泛型事件总线（pub/sub） |
| `InputService.cs` | 112 | WASD/鼠标输入轮询 |
| `ModifiableStat.cs` | 143 | 可修正属性（Flat/Percent/Multiplier） |
| `DamageCalculator.cs` | 68 | 暴击判定 + 伤害计算 |
| `CombatEvents.cs` | 87 | 战斗事件结构体定义 |
| `DebugSettings.cs` | ~30 | 调试开关（GodMode/InstantKill） |
| `BuildSafeMaterial.cs` | 29 | Shader 查找 + Material 创建 |
| `CharacterBase.cs` | 127 | 角色基类（HP/护盾/伤害处理） |
| `CharacterDefinition.cs` | ~40 | ScriptableObject 角色参数 |
| `FPSController.cs` | 183 | WASD移动 + 鼠标视角 |
| `PlayerController.cs` | 70 | 玩家特有逻辑（死亡/复生） |
| `AbilityManager.cs` | 43 | Q键主动技能 + CD管理 |
| `EnemyBase.cs` | 286 | 敌人基类（含巡逻/追击/攻击AI） |
| `EnemySpawner.cs` | 125 | 常规敌人 + BOSS 生成 |
| `MapManager.cs` | 189 | 安全屋/战斗房间/传送门 |
| `WaveManager.cs` | 150 | 波次管理 + 掉落生成 |
| `PickupItem.cs` | 106 | 血包/弹药包拾取物 |
| `Portal.cs` | ~40 | 传送门触发（Hub↔Combat） |
| `RunManager.cs` | 112 | 单局流程（击杀→技能选择） |
| `SkillPool.cs` | 135 | 技能池（加权随机抽卡） |
| `SkillDefinition.cs` | 62 | 技能定义（ID/稀有度/效果） |
| `SkillSelectorUI.cs` | 294 | 三选一技能选择面板 |
| `CharacterClasses.cs` | 162 | 三个预置职业定义 |
| `WeaponBase.cs` | 333 | 射线射击 + 弹道特效 + 换弹 |
| `WeaponDefinition.cs` | 69 | ScriptableObject 武器参数 |
| `WeaponInventory.cs` | 162 | 多武器管理 + 滚轮切换 |
| `WeaponPickup.cs` | ~50 | 可拾取武器掉落 |
| `WeaponReplaceUI.cs` | ~80 | 武器替换面板 |
| `HUDController.cs` | 188 | HUD HP/弹药/击杀/受伤方向显示 |
| `InventoryPanel.cs` | ~150 | 装备/技能/属性浏览面板 |
| `SliderDrag.cs` | ~60 | 设置界面滑动条交互 |
| `UIManager.cs` | ~40 | UI 打开/关闭管理 |

---

## Goals / Non-Goals

**Goals:**
- 建立四层编译边界（Core → Framework → Modules → Application）
- 定义模块接口，使模块可独立开发、独立测试、独立替换
- 设计 IAssetProvider 管线，支持代码生成默认表现 → 真实美术资产的无缝切换
- 拆分 GameLoopManager God Class 为独立的状态机 + 构建器类
- 技能系统改为 ISkillEffect 接口，每个技能为独立类
- 敌人 AI 提取为策略模式

**Non-Goals:**
- 不引入第三方 DI 框架（如 VContainer/Zenject）—— 增强版 ServiceLocator 即可满足当前规模
- 不重写游戏玩法 —— 所有重构保持运行时行为不变
- 不优化性能 —— 纯结构重构，性能优化在后续 change
- 不涉及 Unity 版本升级

---

## Decisions

### D1: 四层模块架构

```
依赖方向：Application → Modules → Framework → Core
         （上层依赖下层，下层绝不引用上层）

┌─────────────────────────────────────────────────────────────────┐
│                    Application（应用层）                         │
│                                                                  │
│  Bootstrap.cs              程序入口，服务注册                     │
│  GameStateMachine.cs       状态机调度器                          │
│  WorldBuilder.cs           游戏世界构建（玩家/敌人/地图/HUD）     │
│  MenuBuilder.cs            主菜单/暂停/角色选择/游戏结束 UI       │
│  UIBuilder.cs              通用 UI 工具方法                      │
│  SaveManager.cs            存档管理                              │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                     Modules（模块层）                             │
│                                                                  │
│  Character/   Weapon/    Enemy/    Level/                        │
│  Roguelike/   UI/        Combat/                                 │
│                                                                  │
│  互不依赖，通过 Core 的 EventBus 和 Framework 的接口通信           │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                    Framework（框架层）                             │
│                                                                  │
│  ModifiableStat          可修正属性系统                          │
│  DamageCalculator        伤害公式                                │
│  AssetPipeline/          IAssetProvider + 双实现                 │
│  ObjectPool/             通用对象池                              │
│  AudioManager            音频管理                                │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                      Core（核心层）                               │
│                                                                  │
│  ServiceLocator.cs        DI 容器                                │
│  EventBus.cs              事件总线                               │
│  InputService.cs          输入抽象                               │
│  Extensions/              扩展方法                               │
│  DebugSettings.cs         调试工具                               │
└─────────────────────────────────────────────────────────────────┘
```

**替代方案被拒绝**：Flat 结构（所有模块平铺）—— 没有编译边界，模块间随意引用，无法实现"改模块不影响其他"

### D2: Assembly Definition 规则

每个模块创建 `.asmdef`，规则如下：

```
.asmdef 命名：FPSRoguelike.{Layer}[.{Module}]
示例：FPSRoguelike.Core / FPSRoguelike.Modules.Enemy

referenes 规则：
  Core.asmdef           → []                           （零依赖）
  Framework.asmdef      → ["FPSRoguelike.Core"]        （只依赖 Core）
  每个 Module.asmdef    → ["FPSRoguelike.Core",         （依赖 Core + Framework）
                           "FPSRoguelike.Framework"]
  Application.asmdef    → 所有 Module + Core + Framework

includePlatforms: 全部为 ["Editor", "Standalone"]
```

**替代方案被拒绝**：每个子文件夹一个 .asmdef（过于细碎）—— 当前约 35 个文件不需要那么细的粒度，10 个 asmdef 足以覆盖编译隔离需求

### D3: 模块接口策略

模块对外暴露的最小接口，内部实现可自由替换：

```
模块         对外接口                      内部实现
══════════════════════════════════════════════════════════
Character  IPlayerController            FPSController + PlayerController
Enemy      IEnemySpawner                EnemySpawner + 各种 Brain
Weapon     IWeaponHolder                WeaponInventory
Level      IMapManager, IPortalSystem   MapManager + WaveManager + Portal
Roguelike  IRunManager, ISkillPool      RunManager + SkillPool
Combat     ICombatSystem                DamageCalculator
UI         各面板的 I*View 接口          代码生成 / Prefab 双实现
```

**模块通信规则**：
1. 数据流向（直接引用）：Application → ModuleA → ModuleB 的接口（通过 ServiceLocator 解析）
2. 事件流向（间接通知）：任何模块 → EventBus.Publish → 任何模块订阅
3. 模块间不直接持有另一个模块的 MonoBehaviour/具体实现类引用

### D4: 资产管线设计

```
                    ┌─────────────────────────┐
                    │     IAssetProvider       │
                    │                          │
                    │ GameObject GetEnemy(id)  │
                    │ GameObject GetWeapon(id) │
                    │ Material   GetMaterial() │
                    │ bool       HasAsset(id)  │
                    └───────────┬──────────────┘
                                │
              ┌─────────────────┴──────────────────┐
              │                                    │
    ┌─────────▼──────────┐              ┌──────────▼─────────┐
    │ CodeGenAsset        │              │ AddressablesAsset   │
    │ Provider            │              │ Provider            │
    │                     │              │                     │
    │ 复制当前所有        │              │ Addressables.Load    │
    │ CreatePrimitive     │              │ AssetAsync(key)     │
    │ + BuildSafeMaterial │              │                     │
    │ 逻辑                │              │ 标签：enemies/      │
    │                     │              │       weapons/      │
    │ 永远可用（默认）    │              │       ui/           │
    └────────────────────┘              └─────────────────────┘
              │                                    │
              └─────────────────┬──────────────────┘
                       ┌────────▼─────────┐
                       │ CompositeAsset    │
                       │ Provider          │
                       │                   │
                       │ if HasAsset(id):  │
                       │   → Addressables  │
                       │ else:             │
                       │   → CodeGen       │
                       └───────────────────┘
```

**资产回退的原则**：每一个 GameObject 获取点，都用 `HasAsset(id)` 判断。美术后续只需：
1. 导入资源到 `Assets/Art/` 对应目录
2. 打上 Addressables 标签（如 `enemy_drone`）
3. 游戏自动使用新资源，无需改代码

### D5: 技能系统重构 — 从直接修改到接口化

```
改造前（当前代码 SkillSelectorUI.cs:274-283）:
  w.Definition.ReloadTime *= (1f - effect.Value);  ← 污染共享的 ScriptableObject
  w.Definition.MagazineSize += bonus;               ← 新武器也会被影响

改造后:
  ISkillEffect 接口
  ├── Apply(CharacterBase target)      返回 ModifierHandle
  └── Description { get; }
  
  具体实现:
  ├── StatModifierEffect      属性修正（HP/伤害/速度）
  ├── ReloadSpeedEffect       换弹速度（作用在 WeaponBase.ModifiableStat）
  ├── MagazineSizeEffect      弹匣容量
  ├── ProjectileBurstEffect   弹丸数量+1
  ├── HealOnCritEffect        暴击回血（Vampire 技能）
  └── CompositeEffect         组合效果（终极进化 = 多个子效果）
```

`CharacterBase` 新增 ModifiableStat：`ReloadSpeed`、`MagazineSize`，使得所有技能效果都走 `AddModifier` → `ModifierHandle.Remove()` 路径，可追踪、可回滚。

### D6: 敌人 AI 策略模式

```
EnemyActor.cs（生命周期 + 属性）                ← 代替当前 EnemyBase
  └── _brain: IEnemyBrain                        ← 策略对象

IEnemyBrain 接口:
  ├── void Initialize(EnemyActor actor, Transform player)
  ├── void UpdateBrain()                          ← 每帧决策
  └── EnemyState CurrentState { get; }

具体策略:
  ├── PatrolBrain      巡逻 + 发现 → Chase
  ├── ChaseBrain       追击 + 进入范围 → Attack
  ├── SniperBrain      保持距离，远程射击
  ├── SuicideBrain     冲向玩家，近身自爆
  └── BossBrain        阶段切换 + 特殊攻击
```

当前 EnemyBase 的 AI（约 150 行）提取为 `PatrolBrain` + `ChaseBrain`，不再与渲染/物理混在一起。

---

## Risks / Trade-offs

| 风险 | 缓解措施 |
|------|----------|
| **重构引入新 bug**：移动代码时可能破坏原有逻辑 | Phase 0 先建 git 仓库；每 Phase 完成后手动验证：走一遍完整游戏流程（主菜单→选角色→打一波→进传送门→选技能→死亡→重开） |
| **.asmdef 循环依赖**：模块间未严格遵守依赖方向 | 在 CI 中添加 `AssemblyDefinitionChecker` 编辑器脚本，构建时自动检测循环引用 |
| **资产管线空引用**：Addressables 加载失败时游戏崩溃 | CompositeAssetProvider 保证 CodeGen 回退永远可用；Addressables load 加 try-catch |
| **过度抽象**：接口太多，小模块也强加接口 | 只在模块边界创建接口；模块内部的 Helper 类不需要接口 |
| **ServiceLocator 全局可变状态**：测试间污染 | 添加 `ServiceLocator.Reset()` 方法，Editor 测试模式下手动调用 |

---

## Migration Plan

### Phase 0: 稳定化（预计 1-2 天）
1. 初始化 git 仓库，创建 `.gitignore`
2. 创建所有 `.asmdef` 文件（暂时不移动文件，先让编译通过）
3. 创建 `IAssetProvider` 接口 + `CodeGenAssetProvider`（封装当前代码生成逻辑）
4. 在 `ServiceLocator` 中注册默认 Provider
5. 创建 `openspec/specs/` 下的规范文件
6. 验证：游戏完全正常运行，无任何行为变化

### Phase 1: 拆分 God Class（预计 2-3 天）
1. 从 `GameLoopManager` 提取 `GameStateMachine` + 状态类
2. 提取 `MenuBuilder` — 所有菜单 UI 构建
3. 提取 `UIBuilder` — 通用 UI 工具方法
4. 提取 `WorldBuilder` — 游戏世界构建
5. 验证：游戏正常运行，菜单和 HUD 显示正确

### Phase 2: 模块接口化（预计 3-5 天）
1. 技能系统重构（ISkillEffect）
2. Enemy AI 策略化（IEnemyBrain）
3. UI MVP 化（每个面板拆 View + Presenter）
4. 验证：技能选择效果正确，敌人 AI 行为不变，UI 显示不变

### Phase 3: 资产管线（预计 2-3 天）
1. 创建 AddressablesAssetProvider
2. 创建 CompositeAssetProvider
3. 建立 `Assets/Art/` 目录结构
4. 逐个替换视觉表现（武器模型 → 敌人外观 → UI 贴图）
5. 验证：Addressables 加载正确，回退逻辑工作

### Phase 4: 工程化收尾（预计 1-2 天）
1. 存档系统（ISaveStore + PlayerPrefs 实现）
2. 编辑器验证工具
3. 代码模板生成器
