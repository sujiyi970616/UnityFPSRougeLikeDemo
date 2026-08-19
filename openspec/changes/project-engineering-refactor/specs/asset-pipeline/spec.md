## Purpose

定义资产管线接口 IAssetProvider 及其行为契约，支持代码生成默认表现与真实美术资产的无缝切换，使美术可以渐进式替换游戏中的视觉元素而不影响游戏逻辑。

---

## ADDED Requirements

### Requirement: IAssetProvider 接口

系统 SHALL 提供 `IAssetProvider` 接口作为所有视觉资源获取的统一入口。游戏逻辑层 MUST NOT 直接调用 `GameObject.CreatePrimitive` 或 `Resources.Load`，所有视觉资源 MUST 通过 `IAssetProvider` 获取。

接口定义：
- `GameObject GetEnemyPrefab(string enemyId)` — 加载敌人模型
- `GameObject GetWeaponModel(string weaponId)` — 加载武器模型
- `GameObject GetEffect(string effectId)` — 加载粒子/特效
- `Material GetMaterial(string materialId)` — 加载材质
- `Sprite GetSprite(string spriteId)` — 加载 UI 精灵
- `AudioClip GetSound(string soundId)` — 加载音效
- `bool HasAsset(string assetId)` — 查询是否存在真实资产

#### Scenario: 游戏请求敌人模型

- **WHEN** `EnemySpawner.SpawnOneAt(position)` 需要创建敌人视觉
- **THEN** 调用 `IAssetProvider.GetEnemyPrefab("drone")` 获取敌人模型
- **AND** 如果 `HasAsset("drone")` 返回 true，获取到美术制作的真实模型
- **AND** 如果 `HasAsset("drone")` 返回 false，获取到代码生成的默认模型

#### Scenario: 获取子弹命中特效

- **WHEN** `WeaponBase.ProcessHit(RaycastHit hit)` 需要显示命中特效
- **THEN** 调用 `IAssetProvider.GetEffect("hit_spark")` 获取特效预制体
- **AND** 不直接 `new GameObject("HitFX")` 并用 `CreatePrimitive` 创建几何体

---

### Requirement: CodeGenAssetProvider——默认代码生成提供者

系统 SHALL 提供 `CodeGenAssetProvider` 实现 `IAssetProvider`，将当前所有 `CreatePrimitive` + `BuildSafeMaterial` 的代码生成逻辑封装其中。

所有 `HasAsset(id)` 查询对 CodeGenAssetProvider SHALL 返回 `false`。
所有 `Get*` 方法 SHALL 创建临时代码生成对象，确保调用方始终能获得有效的视觉占位。

#### Scenario: 美术资产完全缺失时游戏仍可运行

- **WHEN** 项目中没有导入任何美术资产
- **THEN** `CodeGenAssetProvider` 为所有请求生成基础几何体占位
- **AND** 游戏逻辑正常运行，敌人可被射击、击杀，UI 正常显示

---

### Requirement: AddressablesAssetProvider——真实资产提供者

系统 SHALL 提供 `AddressablesAssetProvider` 实现 `IAssetProvider`，通过 Unity Addressables 系统加载真实美术资产。

所有 `HasAsset(id)` 查询 SHALL 通过检查 Addressables 资源定位符是否存在来判断。
`Get*` 方法 SHALL 使用 `Addressables.LoadAssetAsync<T>(key)` 同步或异步加载资产。

资产地址 SHALL 遵循命名约定：`{category}_{id}`，例如 `enemy_drone`、`weapon_rifle`、`ui_skill_bg`。

#### Scenario: 美术制作了替换资产

- **WHEN** 美术导入了 `Art/Enemies/Drone/Drone.prefab` 并打上 Addressables 标签 `enemy_drone`
- **THEN** `AddressablesAssetProvider.HasAsset("drone")` 返回 `true`
- **AND** `AddressablesAssetProvider.GetEnemyPrefab("drone")` 返回真实预制体

---

### Requirement: CompositeAssetProvider——合成提供者

系统 SHALL 提供 `CompositeAssetProvider` 作为生产环境使用的 `IAssetProvider`。

行为逻辑：
1. 调用 `AddressablesAssetProvider.HasAsset(id)`
2. 如果返回 `true` → 委托给 `AddressablesAssetProvider.Get*(id)`
3. 如果返回 `false` → 委托给 `CodeGenAssetProvider.Get*(id)`

这确保：**美术资产可用时自动使用，不可用时自动回退到代码生成默认表现**。

#### Scenario: 部分敌人有真实模型，部分没有

- **WHEN** 美术制作了 Drone 的模型但还没做 Boss 的模型
- **THEN** 生成 Drone 时使用真实预制体
- **AND** 生成 Boss 时使用代码生成的默认几何体
- **AND** 两种敌人在游戏逻辑上表现一致（AI、伤害、血量无差别）

---

### Requirement: 美术资产目录规范

所有美术资产 SHALL 放置在 `Assets/Art/` 目录下，按类别组织：

```
Assets/Art/
├── Characters/
│   ├── Player/
│   └── Enemies/
│       ├── Drone/
│       └── Boss/
├── Weapons/
│   ├── Pistol/
│   ├── Rifle/
│   ├── Shotgun/
│   └── Launcher/
├── UI/
│   ├── Sprites/
│   ├── Fonts/
│   └── Panels/
├── Audio/
│   ├── Weapons/
│   ├── Enemies/
│   └── UI/
└── Effects/
    ├── Hit/
    └── Muzzle/
```

每个资产的 Addressables 标签 SHALL 遵循 `{category}_{id}` 格式。
导入设置 SHALL 遵循 Unity 标准最佳实践（纹理压缩格式、音频压缩、模型缩放等）。

#### Scenario: 美术导入新武器模型

- **WHEN** 美术将 Pistol.fbx 导入到 `Assets/Art/Weapons/Pistol/`
- **THEN** 设置 Addressables 标签为 `weapon_pistol`
- **AND** 无需修改任何 C# 代码，游戏自动使用新模型
