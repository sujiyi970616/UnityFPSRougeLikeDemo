## Purpose

定义重构后的技能系统行为契约，每个技能作为独立的 ISkillEffect 实现，通过 ModifiableStat 系统作用于角色，技能效果可追踪、可移除，不再直接修改 ScriptableObject 共享数据。

---

## ADDED Requirements

### Requirement: ISkillEffect 接口

每个技能 SHALL 实现 `ISkillEffect` 接口：

- `void Apply(CharacterBase target)` — 应用技能效果，返回可追踪的 ModifierHandle 集合
- `void Remove(CharacterBase target)` — 移除技能效果，撤销所有 ModifierHandle
- `string Description { get; }` — 技能效果描述文本

技能效果 MUST 通过 `ModifiableStat.AddModifier()` 实现，MUST NOT 直接修改 `ScriptableObject` 字段。

#### Scenario: 选择"生命强化"技能

- **WHEN** 玩家选择 `hp_up` 技能
- **THEN** 创建 `StatModifierEffect` 实例，调用 `Apply()` 
- **AND** Apply 内部通过 `character.MaxHp.AddModifier(ModType.Flat, 20f)` 增加生命值
- **AND** 返回一个 `ModifierHandle`，技能选择面板保存此句柄
- **AND** `character.MaxHp.Value` 增加 20

#### Scenario: 技能效果撤销（后续洗点功能）

- **WHEN** 需要移除已应用的技能效果
- **THEN** 调用 `skillEffect.Remove(character)` 
- **AND** 所有之前 `AddModifier` 返回的 `ModifierHandle` 被 `.Remove()`
- **AND** `character.MaxHp.Value` 恢复到应用前的值

---

### Requirement: 技能不再修改 ScriptableObject

`ISkillEffect.Apply()` MUST NOT 访问或修改任何 `ScriptableObject` 的字段。所有效果 SHALL 作用在运行时的 `ModifiableStat` 或 `MonoBehaviour` 实例上。

`WeaponDefinition`（ScriptableObject）实例 SHALL 在游戏运行期间保持只读。

#### Scenario: 选择"快速换弹"技能

- **WHEN** 玩家选择增加换弹速度的技能
- **THEN** 效果作用在 `WeaponBase` 新增的 `ReloadSpeed` ModifiableStat 上
- **AND** `WeaponDefinition.ReloadTime` 字段保持不变
- **AND** 之后拾取的新武器不受影响

---

### Requirement: 技能类型支持

系统 SHALL 支持以下技能效果类型：

| 类型 | 描述 | 示例 |
|------|------|------|
| `StatModifierEffect` | 修正一项角色属性 | HP+20, 伤害+15% |
| `ReloadSpeedEffect` | 修正换弹速度 | 换弹速度+15% |
| `MagazineSizeEffect` | 修正弹匣容量 | 弹匣+20% |
| `ProjectileBurstEffect` | 增加弹丸数量 | 双倍射击 |
| `HealOnCritEffect` | 暴击时恢复生命 | 生命汲取 |
| `CompositeEffect` | 组合多个子效果 | 终极进化 |

每增加一种新效果类型 SHALL 只需新增一个实现 `ISkillEffect` 的类，不改动已有技能代码。

#### Scenario: 新增一种技能效果类型

- **WHEN** 设计者想要一种"击杀后短暂加速"的效果
- **THEN** 创建 `KillSpeedBoostEffect : ISkillEffect` 类
- **AND** 在 `Apply()` 中订阅 `ActorDeathEvent`，在回调里添加临时速度 buff
- **AND** 已有技能（如生命强化、伤害增强等）完全不受影响

---

### Requirement: SkillPool 与技能选择

`SkillPool` SHALL 按稀有度权重提供 N 个不重复的技能选项。

权重规则：
- Common：权重 5
- Rare：权重 3
- Epic：权重 2
- Legendary：权重 1

`Rarity` 枚举 SHALL 包含四个级别：`Common`, `Rare`, `Epic`, `Legendary`。

#### Scenario: 触发技能选择

- **WHEN** 玩家击杀数达到 5 的倍数
- **THEN** `RunManager` 调用 `SkillPool.RollChoices(3, minRarity)` 
- **AND** 返回 3 个不重复的技能定义
- **AND** 高稀有度技能出现概率低于低稀有度
- **AND** 游戏暂停，等待玩家选择
