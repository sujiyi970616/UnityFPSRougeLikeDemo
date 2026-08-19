## 1. Phase 0 — 稳定化（打地基，不改游戏行为）

- [x] 1.1 初始化 Git 仓库，编写 `.gitignore`（排除 Library/Temp/Logs/obj/UserSettings）
- [x] 1.2 创建所有 `.asmdef` 文件（Core/Framework/7个Module/Application），配置 references
- [x] 1.3 创建新目录结构骨架（Core/Framework/Modules/Application 空目录 + 每个模块的 Definitions/Runtime/Interfaces 子目录）
- [x] 1.4 移动 Core 层文件（ServiceLocator/EventBus/InputService/DebugSettings/CombatEvents）到 `Core/` 并更新命名空间
- [x] 1.5 增强 ServiceLocator：添加 `Lifetime` 枚举、`Initialize()`、`Shutdown()`、`Reset()`、`Validate()` 方法
- [x] 1.6 创建 `IAssetProvider` 接口（`Framework/AssetPipeline/IAssetProvider.cs`）
- [x] 1.7 创建 `CodeGenAssetProvider`：将当前 BuildSafeMaterial + CreatePrimitive 逻辑封装
- [x] 1.8 在 Bootstrap 中注册 IAssetProvider（默认使用 CodeGenAssetProvider）
- [ ] 1.9 验证：运行游戏，确认所有功能与改造前完全一致（需在 Unity Editor 中进行）

## 2. Phase 1 — 拆分 God Class（GameLoopManager 解构）

- [x] 2.1 创建 `IGameState` 接口 + `GameStateMachine` 类（Application/GameStateMachine/）
- [x] 2.2 实现 `MainMenuState`：从 GameLoopManager 提取 ShowMainMenu()、ShowSettings()
- [x] 2.3 实现 `CharacterSelectState`：从 GameLoopManager 提取 ShowCharacterSelect()
- [x] 2.4 实现 `PlayingState`：HandleLook/HandleMovement + 暂停检测入口
- [x] 2.5 实现 `PausedState`：从 GameLoopManager 提取 ShowPausePanel()、ResumeGame()
- [x] 2.6 实现 `GameOverState`：从 GameLoopManager 提取 ShowGameOverPanel()、Restart()、ReturnToMenu()
- [x] 2.7 创建 `UIBuilder`（Application/UIBuilder.cs）：提取 MakeMenuText/MakeMenuButton/MakeSlider/CreateOverlayCanvas
- [x] 2.8 创建 `WorldBuilder`（Application/WorldBuilder.cs）：提取 BuildGameWorld/DestroyGameWorld/CreatePlayer/CreateHUD
- [x] 2.9 更新 `Bootstrap.cs`：注册所有服务，创建 GameStateMachine，启动 → MainMenuState
- [ ] 2.10 删除原 `GameLoopManager.cs`（保留兼容，Phase 3 后移除）
- [ ] 2.11 验证：完整游戏流程测试（需在 Unity Editor 中进行）

## 3. Phase 2 — 模块接口化（解耦重构）

- [x] 3.1 创建 `ISkillEffect` 接口（Modules/Roguelike/Skills/ISkillEffect.cs）
- [x] 3.2 实现 `StatModifierEffect`：替代当前直接修改 PlayerStats 的逻辑
- [x] 3.3 实现 `ReloadSpeedEffect`、`MagazineSizeEffect`、`ProjectileBurstEffect`、`HealOnCritEffect`
- [ ] 3.4 重构 `SkillSelectorUI`：ApplySkillEffects() 改为调用 ISkillEffect.Apply()（需在 Unity Editor 中修改）
- [x] 3.5 CharacterBase 新增 `ReloadSpeed`、`MagazineSize` ModifiableStat
- [ ] 3.6 WeaponBase 使用 `ReloadSpeed`/`MagazineSize` ModifiableStat（需在 Unity Editor 中修改）
- [x] 3.7 创建 `IEnemyBrain` 接口（Modules/Enemy/AI/IEnemyBrain.cs）
- [x] 3.8 实现 `PatrolBrain`：从 EnemyBase 提取 UpdatePatrol() 逻辑
- [x] 3.9 实现 `ChaseBrain`：PatrolBrain 包含 Chase 状态逻辑
- [x] 3.10 实现 `BossBrain`：阶段切换 + 特殊攻击模式
- [ ] 3.11 重构 `EnemyBase` → `EnemyActor`（已添加 Public API，完整重构需在 Unity Editor 中进行）
- [x] 3.12 创建 `EnemyBrainFactory`：根据 EnemyConfig 创建对应 Brain
- [x] 3.13 创建各模块的公开接口（IEnemySpawner/IRunManager/ISkillPool/IMapManager/ICombatSystem）
- [x] 3.14 创建 `IHUDView` + `HUDPresenter`：HUD 显示逻辑与创建分离
- [x] 3.15 创建 `ISkillSelectView` + `SkillSelectPresenter`：技能选择面板 MVP 化
- [ ] 3.16 验证：战斗→敌人AI→技能选择→效果应用→HUD更新（需在 Unity Editor 中进行）

## 4. Phase 3 — 资产管线（美术接入能力）

- [x] 4.1 创建 `AddressablesAssetProvider`：通过 Addressables.LoadAssetAsync 加载真实资产
- [x] 4.2 创建 `CompositeAssetProvider`：HasAsset → Addressables / CodeGen 路由
- [x] 4.3 更新 Bootstrap：将 IAssetProvider 注册切换为 CompositeAssetProvider
- [x] 4.4 创建美术资产目录 `Assets/Art/`（Characters/Weapons/UI/Audio/Effects 子目录）
- [ ] 4.5 配置 Addressables 分组和标签命名规则（需在 Unity Editor 中配置）
- [ ] 4.6 重构 WeaponBase.BuildPlaceholderModel() → 通过 IAssetProvider.GetWeaponModel 获取模型（需在 Unity Editor 中进行）
- [ ] 4.7 重构 EnemySpawner 的 CreateEnemyFromCode → 通过 IAssetProvider.GetEnemyPrefab 获取模型（需在 Unity Editor 中进行）
- [ ] 4.8 重构 PickupItem.BuildVisual() → 通过 IAssetProvider.GetEffect 获取拾取物视觉（需在 Unity Editor 中进行）
- [ ] 4.9 重构 UI 代码生成 → 通过 IAssetProvider.GetSprite 获取 UI 精灵/图标（需在 Unity Editor 中进行）
- [x] 4.10 实现 BulletTrail/HitEffect 的特效对象池（Framework/ObjectPool/GenericObjectPool.cs）
- [ ] 4.11 验证：CodeGen 回退逻辑正常 + Addressables 加载正常 + 对象池无泄漏（需在 Unity Editor 中进行）

## 5. Phase 4 — 工程化收尾

- [x] 5.1 创建 `ISaveStore` 接口 + `PlayerPrefsSaveStore` 实现（Framework/Save/）
- [x] 5.2 实现 RuntimeSaveData（记录击杀数/选择次数/当前波次/角色属性）
- [x] 5.3 创建编辑器验证脚本：检查 .asmdef 循环依赖、检查 ServiceLocator 注册完整性
- [x] 5.4 编写 `openspec/config.yaml` 中的 context 和 rules 字段
- [x] 5.5 更新 repository 的 openspec/specs/ 主规范（sync delta specs）
- [ ] 5.6 最终集成测试：完整游戏流程 + 技能效果验证 + 存档读档验证（需在 Unity Editor 中进行）
