using UnityEngine;

namespace FPSRougeLike.Weapon
{
    /// <summary>武器类型。</summary>
    public enum WeaponType
    {
        Pistol,         // 手枪（半自动）
        Rifle,          // 步枪（全自动）
        Shotgun,        // 霰弹枪（多弹丸）
        Sniper,         // 狙击枪（高伤害，单发）
        Launcher,       // 发射器（抛射物）
    }

    /// <summary>射击模式。</summary>
    public enum FireMode
    {
        SemiAuto,       // 半自动（每次点击一发）
        FullAuto,       // 全自动（按住连射）
        Burst,          // 三连发
        BoltAction,     // 栓动（每发后需拉栓）
    }

    /// <summary>
    /// 武器定义 —— ScriptableObject，用代码或编辑器创建。
    /// 在 Assets 中右键 Create → Game → Weapon Definition 创建资产。
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Weapon Definition", fileName = "Weapon_")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string WeaponId;
        public string DisplayName;
        public WeaponType Type;

        [Header("Stats")]
        public float BaseDamage = 10f;
        public float FireRate = 0.1f;       // 射击间隔（秒）
        public float ReloadTime = 1.5f;
        public int MagazineSize = 30;
        public int MaxAmmo = 210;
        public float Range = 100f;
        public float Spread = 0.02f;         // 基础散布（0 = 精确）

        [Header("Critical")]
        public float CritChance = 0.05f;      // 基础暴击率
        public float CritMultiplier = 2f;      // 暴击倍率

        [Header("Recoil")]
        public float RecoilVertical = 1f;
        public float RecoilHorizontal = 0.3f;
        public float RecoilRecoverySpeed = 5f;

        [Header("Fire Mode")]
        public FireMode Mode = FireMode.SemiAuto;
        public int BurstCount = 3;            // 三连发时的弹数
        public int PelletCount = 1;           // 霰弹枪弹丸数（1 = 普通子弹）
        public float PelletSpread = 5f;       // 霰弹散布角度

        [Header("Projectile (Launcher)")]
        public bool UseProjectile = false;
        public float ProjectileSpeed = 50f;

        [Header("Visual (由 Addressables 加载)")]
        public string PrefabAddress;          // 武器模型 Addressable key
        public string MuzzleFlashAddress;
        public string HitEffectAddress;
        public string FireSoundAddress;
    }
}
