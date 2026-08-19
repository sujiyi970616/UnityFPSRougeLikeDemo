using System;
using System.Collections.Generic;

namespace FPSRougeLike.Core
{
    /// <summary>属性修正类型。</summary>
    public enum ModType
    {
        /// <summary>固定值加成</summary>
        Flat,
        /// <summary>百分比加成（多个累加）</summary>
        Percent,
        /// <summary>最终乘算（多个相乘）</summary>
        Multiplier,
    }

    /// <summary>
    /// 可被词缀/技能修正的动态属性。
    /// 计算公式：(baseValue + sumFlat) × (1 + sumPercent) × productMultiplier
    ///
    /// 使用示例：
    ///   public ModifiableStat MaxHp = new(100f);
    ///   MaxHp.AddModifier(ModType.Flat, 25f);     // +25 HP
    ///   MaxHp.AddModifier(ModType.Percent, 0.15f); // +15%
    ///   MaxHp.AddModifier(ModType.Multiplier, 2f); // ×2
    ///   float current = MaxHp.Value;               // (100+25) × 1.15 × 2 = 287.5
    /// </summary>
    [Serializable]
    public class ModifiableStat
    {
        private readonly float _baseValue;
        private readonly List<ModifierEntry> _modifiers = new();

        /// <summary>当前有效值（只读，每次访问重新计算）。</summary>
        public float Value
        {
            get
            {
                float flatBonus = 0f;
                float percentBonus = 0f;
                float multiplier = 1f;

                for (int i = 0; i < _modifiers.Count; i++)
                {
                    var (type, value) = _modifiers[i];
                    switch (type)
                    {
                        case ModType.Flat: flatBonus += value; break;
                        case ModType.Percent: percentBonus += value; break;
                        case ModType.Multiplier: multiplier *= value; break;
                    }
                }

                return (_baseValue + flatBonus) * (1f + percentBonus) * multiplier;
            }
        }

        /// <summary>基础值（无修正时的值）。</summary>
        public float BaseValue => _baseValue;

        /// <summary>当前挂载的修正数量。</summary>
        public int ModifierCount => _modifiers.Count;

        public ModifiableStat(float baseValue)
        {
            _baseValue = baseValue;
        }

        /// <summary>添加一条修正，返回句柄供后续移除。</summary>
        public ModifierHandle AddModifier(ModType type, float value)
        {
            var entry = new ModifierEntry(type, value);
            _modifiers.Add(entry);
            return new ModifierHandle(this, entry);
        }

        /// <summary>移除指定修正。</summary>
        public void RemoveModifier(ModifierEntry entry)
        {
            _modifiers.Remove(entry);
        }

        /// <summary>移除所有修正。</summary>
        public void ClearModifiers()
        {
            _modifiers.Clear();
        }

        /// <summary>获取各层修正的字符串摘要，用于调试 / UI 显示。</summary>
        public string GetBreakdown()
        {
            float flat = 0, percent = 0, mult = 1f;
            foreach (var (type, val) in _modifiers)
            {
                switch (type)
                {
                    case ModType.Flat: flat += val; break;
                    case ModType.Percent: percent += val; break;
                    case ModType.Multiplier: mult *= val; break;
                }
            }
            return $"{_baseValue} +{flat} ×{1 + percent:F2} ×{mult:F2} = {Value:F1}";
        }
    }

    /// <summary>一条修正记录。</summary>
    [Serializable]
    public class ModifierEntry
    {
        public ModType Type;
        public float Value;

        public ModifierEntry(ModType type, float value)
        {
            Type = type;
            Value = value;
        }

        public void Deconstruct(out ModType type, out float value)
        {
            type = Type;
            value = Value;
        }
    }

    /// <summary>修正句柄 —— 用于追踪和移除特定修正。</summary>
    public struct ModifierHandle
    {
        private readonly ModifiableStat _stat;
        private readonly ModifierEntry _entry;

        public ModifierHandle(ModifiableStat stat, ModifierEntry entry)
        {
            _stat = stat;
            _entry = entry;
        }

        public void Remove()
        {
            _stat?.RemoveModifier(_entry);
        }
    }
}
