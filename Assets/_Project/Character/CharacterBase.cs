using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Character
{
    /// <summary>
    /// 角色基类 —— 玩家和敌人的共同基类。
    /// 管理生命值、护盾、受击、死亡。
    /// </summary>
    public abstract class CharacterBase : MonoBehaviour, IDamageable
    {
        [SerializeField] protected CharacterDefinition _definition;

        // 可修正属性（供词缀系统使用）
        public ModifiableStat MaxHp          { get; private set; }
        public ModifiableStat MaxShield      { get; private set; }
        public ModifiableStat MoveSpeed      { get; private set; }
        public ModifiableStat DamageBonus    { get; private set; }
        public ModifiableStat CritChance     { get; private set; }
        public ModifiableStat CritMultiplier { get; private set; }
        public ModifiableStat FireRateBonus  { get; private set; }
        public ModifiableStat ReloadSpeed    { get; private set; } // 换弹速度修正（1x 基准）
        public ModifiableStat MagazineSize   { get; private set; } // 弹匣容量修正（1x 基准）

        // 运行时状态
        public float CurrentHp { get; protected set; }
        public float CurrentShield { get; protected set; }
        public bool IsDead { get; protected set; }
        public bool IsPlayer => gameObject.CompareTag("Player");

        protected IEventBus _eventBus;

        public CharacterDefinition Definition => _definition;

        /// <summary>用定义初始化角色。</summary>
        public virtual void Initialize(CharacterDefinition def)
        {
            _definition = def;

            MaxHp          = new ModifiableStat(def.MaxHp);
            MaxShield      = new ModifiableStat(def.MaxShield);
            MoveSpeed      = new ModifiableStat(def.MoveSpeed);
            DamageBonus    = new ModifiableStat(def.BaseDamageBonus);
            CritChance     = new ModifiableStat(def.CritChanceBonus);
            CritMultiplier = new ModifiableStat(def.CritMultiplierBonus);
            FireRateBonus  = new ModifiableStat(def.FireRateBonus);
            ReloadSpeed    = new ModifiableStat(1f);
            MagazineSize   = new ModifiableStat(1f);

            CurrentHp = MaxHp.Value;
            CurrentShield = MaxShield.Value;
            IsDead = false;

            ServiceLocator.TryGet<IEventBus>(out _eventBus);
        }

        /// <summary>受到伤害。</summary>
        public virtual void TakeDamage(DamageInfo damageInfo)
        {
            if (IsDead) return;

            float remaining = damageInfo.Amount;

            // 先扣护盾
            if (CurrentShield > 0f)
            {
                float shieldDmg = Mathf.Min(CurrentShield, remaining);
                CurrentShield -= shieldDmg;
                remaining -= shieldDmg;
            }

            float hpBefore = CurrentHp;
            CurrentHp -= remaining;
            CurrentHp = Mathf.Max(0f, CurrentHp);

            // 调试模式：玩家最低维持 1HP
            bool godMode = IsPlayer && Core.DebugSettings.GodMode;
            if (godMode && CurrentHp <= 0f)
                CurrentHp = 1f;

            float actualDamage = hpBefore - CurrentHp + (damageInfo.Amount - remaining);

            bool dead = CurrentHp <= 0f;
            if (godMode) dead = false;

            if (dead)
            {
                IsDead = true;
                OnDeath(damageInfo);
            }
            else
            {
                OnHurt(damageInfo);
            }

            // 发布事件
            _eventBus?.Publish(new DamageProcessedEvent
            {
                Target = gameObject,
                Damage = damageInfo,
                ActualDamage = actualDamage,
                HpBefore = hpBefore,
                HpAfter = CurrentHp,
                IsDead = dead,
            });

            if (dead)
            {
                _eventBus?.Publish(new ActorDeathEvent
                {
                    Victim = gameObject,
                    Killer = damageInfo.Instigator,
                    IsPlayer = IsPlayer,
                });
            }
        }

        /// <summary>治疗。</summary>
        public virtual void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHp = Mathf.Min(CurrentHp + amount, MaxHp.Value);
        }

        /// <summary>死亡回调（子类覆写）。</summary>
        protected abstract void OnDeath(DamageInfo killingBlow);

        /// <summary>受击回调（子类覆写）。</summary>
        protected abstract void OnHurt(DamageInfo damageInfo);
    }
}
