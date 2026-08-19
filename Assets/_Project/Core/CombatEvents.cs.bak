using UnityEngine;

namespace FPSRougeLike.Core
{
    /// <summary>可受伤害接口 —— 所有能接受伤害的对象实现此接口。</summary>
    public interface IDamageable
    {
        void TakeDamage(DamageInfo damageInfo);
    }

    /// <summary>伤害信息。</summary>
    public struct DamageInfo
    {
        public float Amount;
        public float CritMultiplier;
        public bool IsCrit;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public GameObject Source;   // 伤害来源（武器/技能）
        public GameObject Instigator; // 造成伤害的角色
        public DamageType Type;
    }

    public enum DamageType
    {
        Normal,     // 普通子弹
        Fire,       // 火焰
        Lightning,  // 雷电
        Poison,     // 毒素
        Explosive,  // 爆炸
    }

    // ===== 战斗事件（全部为 struct，通过 EventBus 传递） =====

    /// <summary>伤害被处理（在受击者上触发）。</summary>
    public struct DamageProcessedEvent
    {
        public GameObject Target;
        public DamageInfo Damage;
        public float ActualDamage;    // 经过减伤后的实际伤害
        public float HpBefore;
        public float HpAfter;
        public bool IsDead;
    }

    /// <summary>角色死亡。</summary>
    public struct ActorDeathEvent
    {
        public GameObject Victim;
        public GameObject Killer;
        public bool IsPlayer;
    }

    /// <summary>武器开火。</summary>
    public struct WeaponFiredEvent
    {
        public GameObject Weapon;
        public GameObject Owner;
        public Vector3 Origin;
        public Vector3 Direction;
    }

    /// <summary>武器命中。</summary>
    public struct WeaponHitEvent
    {
        public GameObject Weapon;
        public GameObject Owner;
        public GameObject Target;
        public Vector3 HitPoint;
        public bool IsCrit;
        public float Damage;
    }

    /// <summary>换弹开始/结束。</summary>
    public struct ReloadEvent
    {
        public GameObject Weapon;
        public bool IsReloading;
    }

    /// <summary>分数变化（击杀敌人等）。</summary>
    public struct ScoreEvent
    {
        public int Score;
        public string Reason;
    }
}
