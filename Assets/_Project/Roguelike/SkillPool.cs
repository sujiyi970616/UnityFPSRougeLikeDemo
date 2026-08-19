using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Roguelike
{
    /// <summary>
    /// 技能池 —— 管理所有技能，按权重抽卡。
    /// </summary>
    public class SkillPool
    {
        private List<SkillDefinition> _allSkills = new();
        private System.Random _rng = new();

        public void Init()
        {
            _allSkills.Clear();
            _allSkills.AddRange(CreateAllSkills());
            Debug.Log($"[SkillPool] Initialized with {_allSkills.Count} skills.");
        }

        /// <summary>根据稀有度权重返回 N 个可选技能。</summary>
        public List<SkillDefinition> RollChoices(int count = 3, Rarity minRarity = Rarity.Common)
        {
            var pool = _allSkills
                .Where(s => s.Rarity >= minRarity)
                .ToList();

            if (pool.Count < count)
                pool = _allSkills.ToList();

            // 按稀有度加权随机（高稀有度权重低，出现概率小）
            var weighted = new List<SkillDefinition>();
            foreach (var s in pool)
            {
                int copies = s.Rarity switch
                {
                    Rarity.Common => 5,
                    Rarity.Rare => 3,
                    Rarity.Epic => 2,
                    Rarity.Legendary => 1,
                    _ => 1,
                };
                for (int i = 0; i < copies; i++)
                    weighted.Add(s);
            }

            // 不重复抽取
            var result = new List<SkillDefinition>();
            var used = new HashSet<string>();
            int attempts = 0;
            while (result.Count < count && attempts < 100)
            {
                var pick = weighted[_rng.Next(weighted.Count)];
                if (!used.Contains(pick.Id))
                {
                    used.Add(pick.Id);
                    result.Add(pick);
                }
                attempts++;
            }

            // 补足
            while (result.Count < count && pool.Count > 0)
            {
                var pick = pool[result.Count % pool.Count];
                if (!used.Contains(pick.Id))
                {
                    used.Add(pick.Id);
                    result.Add(pick);
                }
            }

            return result;
        }

        /// <summary>预置所有技能。</summary>
        private List<SkillDefinition> CreateAllSkills()
        {
            var list = new List<SkillDefinition>();

            // ── Common 技能 ──
            list.Add(SkillDefinition.Create("hp_up", "生命强化", "最大生命值 +20", Rarity.Common,
                new StatEffect { Stat = StatType.MaxHp, Type = ModType.Flat, Value = 20f }));
            list.Add(SkillDefinition.Create("spd_up", "移速提升", "移动速度 +12%", Rarity.Common,
                new StatEffect { Stat = StatType.MoveSpeed, Type = ModType.Percent, Value = 0.12f }));
            list.Add(SkillDefinition.Create("dmg_up", "伤害增强", "武器伤害 +8%", Rarity.Common,
                new StatEffect { Stat = StatType.Damage, Type = ModType.Percent, Value = 0.08f }));
            list.Add(SkillDefinition.Create("mag_up", "扩容弹匣", "弹匣容量 +20%", Rarity.Common,
                new StatEffect { Stat = StatType.MagazineSize, Type = ModType.Percent, Value = 0.20f }));
            list.Add(SkillDefinition.Create("reload_up", "快速换弹", "换弹速度 +15%", Rarity.Common,
                new StatEffect { Stat = StatType.ReloadSpeed, Type = ModType.Percent, Value = 0.15f }));

            // ── Rare 技能 ──
            list.Add(SkillDefinition.Create("crit_up", "精准射击", "暴击率 +10%", Rarity.Rare,
                new StatEffect { Stat = StatType.CritChance, Type = ModType.Flat, Value = 0.10f }));
            list.Add(SkillDefinition.Create("critdmg_up", "弱点打击", "暴击伤害 +40%", Rarity.Rare,
                new StatEffect { Stat = StatType.CritMultiplier, Type = ModType.Flat, Value = 0.40f }));
            list.Add(SkillDefinition.Create("firerate_up", "火力全开", "射速 +18%", Rarity.Rare,
                new StatEffect { Stat = StatType.FireRate, Type = ModType.Percent, Value = 0.18f }));
            list.Add(SkillDefinition.Create("hp_big", "体能飞跃", "最大生命值 +40", Rarity.Rare,
                new StatEffect { Stat = StatType.MaxHp, Type = ModType.Flat, Value = 40f }));
            list.Add(SkillDefinition.Create("dmg_big", "力量暴涨", "武器伤害 +15%", Rarity.Rare,
                new StatEffect { Stat = StatType.Damage, Type = ModType.Percent, Value = 0.15f }));
            list.Add(SkillDefinition.Create("spd_big", "疾步如风", "移动速度 +20%", Rarity.Rare,
                new StatEffect { Stat = StatType.MoveSpeed, Type = ModType.Percent, Value = 0.20f }));

            // ── Epic 技能 ──
            list.Add(SkillDefinition.Create("double_shot", "双倍射击", "射弹数量 +1", Rarity.Epic,
                new StatEffect { Stat = StatType.ProjectileCount, Type = ModType.Flat, Value = 1f }));
            list.Add(SkillDefinition.Create("crit_boost", "必杀直觉", "暴击率 +20%", Rarity.Epic,
                new StatEffect { Stat = StatType.CritChance, Type = ModType.Flat, Value = 0.20f }));
            list.Add(SkillDefinition.Create("firerate_monster", "子弹风暴", "射速 +30%", Rarity.Epic,
                new StatEffect { Stat = StatType.FireRate, Type = ModType.Percent, Value = 0.30f }));
            list.Add(SkillDefinition.Create("dmg_epic", "毁灭之力", "武器伤害 +25%", Rarity.Epic,
                new StatEffect { Stat = StatType.Damage, Type = ModType.Percent, Value = 0.25f }));

            // ── Legendary 技能 ──
            list.Add(SkillDefinition.Create("omega", "终极进化", "伤害+40%, 射速+25%, 移速+20%", Rarity.Legendary,
                new StatEffect { Stat = StatType.Damage, Type = ModType.Percent, Value = 0.40f },
                new StatEffect { Stat = StatType.FireRate, Type = ModType.Percent, Value = 0.25f },
                new StatEffect { Stat = StatType.MoveSpeed, Type = ModType.Percent, Value = 0.20f }));
            list.Add(SkillDefinition.Create("crit_god", "弱点洞察", "暴击率 +25%, 暴击伤害 +80%", Rarity.Legendary,
                new StatEffect { Stat = StatType.CritChance, Type = ModType.Flat, Value = 0.25f },
                new StatEffect { Stat = StatType.CritMultiplier, Type = ModType.Flat, Value = 0.80f }));
            list.Add(SkillDefinition.Create("vampire", "生命汲取", "最大HP+60, 暴击时恢复5HP", Rarity.Legendary,
                new StatEffect { Stat = StatType.MaxHp, Type = ModType.Flat, Value = 60f },
                new StatEffect { Stat = StatType.CritChance, Type = ModType.Flat, Value = 0.15f }));

            return list;
        }
    }
}
