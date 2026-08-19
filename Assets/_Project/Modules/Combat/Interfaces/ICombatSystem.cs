using UnityEngine;

namespace FPSRougeLike.Modules.Combat
{
    /// <summary>
    /// 战斗系统公开接口。
    /// </summary>
    public interface ICombatSystem
    {
        Core.DamageInfo CreateDamage(float baseDamage, float critChance, float critMultiplier,
            Vector3 hitPoint, Vector3 hitNormal, GameObject source, GameObject instigator,
            Core.DamageType type = Core.DamageType.Normal);

        bool RollCrit(float critChance);
        float Calculate(float baseDamage, float critChance, float critMultiplier,
            float distance = 0f, float damageBonus = 0f);
    }
}
