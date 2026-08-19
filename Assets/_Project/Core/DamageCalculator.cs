using UnityEngine;

namespace FPSRougeLike.Core
{
    /// <summary>
    /// 伤害计算器 —— 集中处理所有伤害公式。
    /// 暴击 = 随机判定，受角色 CritChance 影响。
    /// </summary>
    public static class DamageCalculator
    {
        /// <summary>是否暴击。</summary>
        public static bool RollCrit(float critChance)
        {
            return Random.value < Mathf.Clamp01(critChance);
        }

        /// <summary>计算最终伤害（含暴击、距离衰减等）。</summary>
        public static float Calculate(
            float baseDamage,
            float critChance,
            float critMultiplier,
            float distance = 0f,
            float damageBonus = 0f)
        {
            bool isCrit = RollCrit(critChance);
            float damage = baseDamage + damageBonus;

            // 距离衰减（暂时不启用，后续可扩展）
            // if (distance > falloffStart)
            //     damage *= Mathf.Lerp(1f, 0.3f, (distance - falloffStart) / (falloffEnd - falloffStart));

            if (isCrit)
                damage *= critMultiplier;

            return Mathf.Max(0f, damage);
        }

        /// <summary>生成 DamageInfo。</summary>
        public static DamageInfo CreateDamage(
            float baseDamage,
            float critChance,
            float critMultiplier,
            Vector3 hitPoint,
            Vector3 hitNormal,
            GameObject source,
            GameObject instigator,
            DamageType type = DamageType.Normal)
        {
            bool isCrit = RollCrit(critChance);
            float damage = baseDamage;

            if (isCrit)
                damage *= critMultiplier;

            return new DamageInfo
            {
                Amount = damage,
                CritMultiplier = critMultiplier,
                IsCrit = isCrit,
                HitPoint = hitPoint,
                HitNormal = hitNormal,
                Source = source,
                Instigator = instigator,
                Type = type,
            };
        }
    }
}
