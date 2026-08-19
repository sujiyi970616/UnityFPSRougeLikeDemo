using System;
using System.Collections.Generic;
using FPSRougeLike.Core;

namespace FPSRougeLike.Roguelike
{
    /// <summary>技能稀有度。</summary>
    public enum Rarity { Common, Rare, Epic, Legendary }

    /// <summary>可被技能修正的属性类型。</summary>
    public enum StatType
    {
        MaxHp, MoveSpeed, Damage, FireRate, CritChance,
        CritMultiplier, ReloadSpeed, MagazineSize, ProjectileCount
    }

    /// <summary>一条属性修正效果。</summary>
    [Serializable]
    public struct StatEffect
    {
        public StatType Stat;
        public ModType Type;
        public float Value;
    }

    /// <summary>
    /// 技能定义 —— 纯代码创建，不依赖 ScriptableObject 文件。
    /// </summary>
    public class SkillDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public Rarity Rarity;
        public List<StatEffect> Effects = new();
        public List<string> Tags = new(); // 用于协同效果

        /// <summary>快速构建一个技能。</summary>
        public static SkillDefinition Create(string id, string name, string desc, Rarity rarity,
            params StatEffect[] effects)
        {
            return new SkillDefinition
            {
                Id = id, Name = name, Description = desc, Rarity = rarity,
                Effects = new List<StatEffect>(effects),
            };
        }

        /// <summary>生成描述文本。</summary>
        public string GetEffectText()
        {
            var parts = new List<string>();
            foreach (var e in Effects)
            {
                string sign = e.Value >= 0 ? "+" : "";
                string pct = e.Type == ModType.Percent ? "%" : "";
                parts.Add($"{e.Stat} {sign}{e.Value}{pct}");
            }
            return string.Join(", ", parts);
        }
    }
}
