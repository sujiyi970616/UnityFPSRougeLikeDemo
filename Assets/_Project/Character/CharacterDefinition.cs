using UnityEngine;

namespace FPSRougeLike.Character
{
    /// <summary>角色定义 —— ScriptableObject，描述一个可玩角色/怪物模板。</summary>
    [CreateAssetMenu(menuName = "Game/Character Definition", fileName = "Char_")]
    public class CharacterDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string CharacterId;
        public string DisplayName;
        public string Description;

        [Header("Stats")]
        public float MaxHp = 100f;
        public float MaxShield = 0f;
        public float MoveSpeed = 5f;
        public float JumpHeight = 1.5f;

        [Header("Combat")]
        public float BaseDamageBonus = 0f;      // 全局伤害加成
        public float CritChanceBonus = 0f;       // 全局暴击率加成
        public float CritMultiplierBonus = 0f;   // 全局暴伤加成
        public float FireRateBonus = 0f;         // 全局射速加成

        [Header("Starting Equipment")]
        public Weapon.WeaponDefinition StartingWeapon;

        [Header("Visual")]
        public string PrefabAddress;             // Addressable key
    }
}
