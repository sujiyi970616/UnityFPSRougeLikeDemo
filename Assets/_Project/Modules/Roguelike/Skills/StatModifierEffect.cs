using System.Collections.Generic;
using FPSRougeLike.Character;
using FPSRougeLike.Core;
using FPSRougeLike.Roguelike;

namespace FPSRougeLike.Modules.Roguelike.Skills
{
    /// <summary>
    /// 属性修正技能效果 —— 修正一项角色属性（HP/伤害/速度/暴击等）。
    /// </summary>
    public class StatModifierEffect : ISkillEffect
    {
        private readonly StatType _stat;
        private readonly ModType _modType;
        private readonly float _value;
        private readonly string _desc;
        private readonly List<ModifierHandle> _handles = new();

        public string Description => _desc;

        public StatModifierEffect(StatType stat, ModType modType, float value, string description)
        {
            _stat = stat;
            _modType = modType;
            _value = value;
            _desc = description;
        }

        public List<ModifierHandle> Apply(CharacterBase target)
        {
            _handles.Clear();
            var handle = GetTargetStat(target)?.AddModifier(_modType, _value);
            if (handle.HasValue)
            {
                var h = handle.Value;
                _handles.Add(h);

                // 如果是 MaxHp 的 Flat 加成，同时治疗等量 HP
                if (_stat == StatType.MaxHp && _modType == ModType.Flat)
                    target.Heal(_value);
            }
            return _handles;
        }

        public void Remove(CharacterBase target)
        {
            foreach (var h in _handles)
                h.Remove();
            _handles.Clear();
        }

        private ModifiableStat GetTargetStat(CharacterBase target)
        {
            return _stat switch
            {
                StatType.MaxHp => target.MaxHp,
                StatType.MoveSpeed => target.MoveSpeed,
                StatType.Damage => target.DamageBonus,
                StatType.CritChance => target.CritChance,
                StatType.CritMultiplier => target.CritMultiplier,
                StatType.FireRate => target.FireRateBonus,
                StatType.ReloadSpeed => target.ReloadSpeed,
                StatType.MagazineSize => target.MagazineSize,
                _ => null,
            };
        }
    }
}
