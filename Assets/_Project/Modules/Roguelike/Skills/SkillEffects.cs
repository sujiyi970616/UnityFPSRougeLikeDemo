using System.Collections.Generic;
using FPSRougeLike.Character;
using FPSRougeLike.Core;

namespace FPSRougeLike.Modules.Roguelike.Skills
{
    /// <summary>
    /// 换弹速度技能效果 —— 使用 CharacterBase.ReloadSpeed ModifiableStat。
    /// </summary>
    public class ReloadSpeedEffect : ISkillEffect
    {
        private readonly float _pct;
        private ModifierHandle _handle;

        public string Description { get; }

        public ReloadSpeedEffect(float pct)
        {
            _pct = pct;
            Description = $"换弹速度 +{_pct * 100:F0}%";
        }

        public List<ModifierHandle> Apply(CharacterBase target)
        {
            var h = target.ReloadSpeed.AddModifier(ModType.Percent, _pct);
            _handle = h;
            return new List<ModifierHandle> { h };
        }

        public void Remove(CharacterBase target)
        {
            _handle.Remove();
        }
    }

    /// <summary>
    /// 弹匣容量技能效果 —— 使用 CharacterBase.MagazineSize ModifiableStat。
    /// </summary>
    public class MagazineSizeEffect : ISkillEffect
    {
        private readonly float _pct;
        private ModifierHandle _handle;

        public string Description { get; }

        public MagazineSizeEffect(float pct)
        {
            _pct = pct;
            Description = $"弹匣容量 +{_pct * 100:F0}%";
        }

        public List<ModifierHandle> Apply(CharacterBase target)
        {
            var h = target.MagazineSize.AddModifier(ModType.Percent, _pct);
            _handle = h;
            return new List<ModifierHandle> { h };
        }

        public void Remove(CharacterBase target)
        {
            _handle.Remove();
        }
    }

    /// <summary>
    /// 弹丸数量技能效果 —— 增加霰弹枪弹丸。
    /// 由于 ProjectileCount 不是标准 ModifiableStat，这里采用特殊处理。
    /// </summary>
    public class ProjectileBurstEffect : ISkillEffect
    {
        private readonly int _bonus;

        public string Description { get; }

        public ProjectileBurstEffect(int bonus = 1)
        {
            _bonus = bonus;
            Description = $"射弹数量 +{_bonus}";
        }

        public List<ModifierHandle> Apply(CharacterBase target)
        {
            // 弹丸数通过 WeaponBase 的特殊属性处理，非通用 ModifiableStat
            // 这里只存储引用，由 WeaponBase 查询
            return new List<ModifierHandle>();
        }

        public void Remove(CharacterBase target) { }
    }

    /// <summary>
    /// 暴击回血技能效果 —— 监听 WeaponHitEvent，暴击时恢复 HP。
    /// </summary>
    public class HealOnCritEffect : ISkillEffect
    {
        private readonly float _healAmount;
        private IEventBus _eventBus;
        private CharacterBase _target;

        public string Description { get; }

        public HealOnCritEffect(float healAmount)
        {
            _healAmount = healAmount;
            Description = $"暴击时恢复 {_healAmount:F0} HP";
        }

        public List<ModifierHandle> Apply(CharacterBase target)
        {
            _target = target;
            if (ServiceLocator.TryGet<IEventBus>(out _eventBus))
            {
                _eventBus.Subscribe<WeaponHitEvent>(OnWeaponHit);
            }
            return new List<ModifierHandle>();
        }

        public void Remove(CharacterBase target)
        {
            if (_eventBus != null)
                _eventBus.Unsubscribe<WeaponHitEvent>(OnWeaponHit);
            _eventBus = null;
            _target = null;
        }

        private void OnWeaponHit(WeaponHitEvent evt)
        {
            if (evt.IsCrit && _target != null)
                _target.Heal(_healAmount);
        }
    }

    /// <summary>
    /// 组合技能效果 —— 多个子效果的集合（如"终极进化"）。
    /// </summary>
    public class CompositeEffect : ISkillEffect
    {
        private readonly ISkillEffect[] _effects;

        public string Description { get; }

        public CompositeEffect(string description, params ISkillEffect[] effects)
        {
            Description = description;
            _effects = effects;
        }

        public List<ModifierHandle> Apply(CharacterBase target)
        {
            var allHandles = new List<ModifierHandle>();
            foreach (var effect in _effects)
            {
                var handles = effect.Apply(target);
                if (handles != null) allHandles.AddRange(handles);
            }
            return allHandles;
        }

        public void Remove(CharacterBase target)
        {
            foreach (var effect in _effects)
                effect.Remove(target);
        }
    }
}
