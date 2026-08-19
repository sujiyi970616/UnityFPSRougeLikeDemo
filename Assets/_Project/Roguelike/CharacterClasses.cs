using UnityEngine;
using FPSRougeLike.Character;
using FPSRougeLike.Core;
using FPSRougeLike.Weapon;

namespace FPSRougeLike.Roguelike
{
    /// <summary>
    /// 预置角色类 —— 三个可选职业。
    /// </summary>
    public static class CharacterClasses
    {
        public class ClassDef
        {
            public string Id;
            public string Name;
            public string Description;
            public CharacterDefinition CharDef;
            public WeaponDefinition WeaponDef;
            public System.Action<GameObject> OnAbility; // Q 技能逻辑
        }

        public static ClassDef[] All { get; } = { CreateSoldier(), CreateAssassin(), CreateEngineer() };

        private static ClassDef CreateSoldier()
        {
            var wpn = ScriptableObject.CreateInstance<WeaponDefinition>();
            wpn.WeaponId = "rifle"; wpn.DisplayName = "突击步枪"; wpn.Type = WeaponType.Rifle;
            wpn.BaseDamage = 16f; wpn.FireRate = 0.11f; wpn.ReloadTime = 1.6f;
            wpn.MagazineSize = 35; wpn.MaxAmmo = 245;
            wpn.Range = 150f; wpn.Spread = 0.03f; wpn.CritChance = 0.08f; wpn.CritMultiplier = 2f;
            wpn.Mode = FireMode.FullAuto;

            var ch = ScriptableObject.CreateInstance<CharacterDefinition>();
            ch.CharacterId = "soldier"; ch.DisplayName = "突击兵";
            ch.Description = "均衡型战士，适应各种战况。";
            ch.MaxHp = 130f; ch.MaxShield = 30f;
            ch.MoveSpeed = 5f; ch.JumpHeight = 1.5f;
            ch.StartingWeapon = wpn;

            return new ClassDef
            {
                Id = "soldier", Name = "突击兵",
                Description = "均衡全能 | 步枪 | Q: 伤害爆发 +50% 5秒",
                CharDef = ch, WeaponDef = wpn,
                OnAbility = (player) => {
                    var ab = player.GetComponent<Character.AbilityManager>();
                    if (ab != null) ab.StartCoroutine(ApplyDmgBoost(player, 0.5f, 5f));
                }
            };
        }

        private static ClassDef CreateAssassin()
        {
            var wpn = ScriptableObject.CreateInstance<WeaponDefinition>();
            wpn.WeaponId = "pistol"; wpn.DisplayName = "精准手枪"; wpn.Type = WeaponType.Pistol;
            wpn.BaseDamage = 25f; wpn.FireRate = 0.35f; wpn.ReloadTime = 1.0f;
            wpn.MagazineSize = 12; wpn.MaxAmmo = 96;
            wpn.Range = 100f; wpn.Spread = 0.01f; wpn.CritChance = 0.2f; wpn.CritMultiplier = 3f;
            wpn.Mode = FireMode.SemiAuto;

            var ch = ScriptableObject.CreateInstance<CharacterDefinition>();
            ch.CharacterId = "assassin"; ch.DisplayName = "暗影刺客";
            ch.Description = "高暴击、低血量，一击致命。";
            ch.MaxHp = 80f; ch.MaxShield = 15f;
            ch.MoveSpeed = 6.5f; ch.JumpHeight = 1.8f;
            ch.StartingWeapon = wpn;

            return new ClassDef
            {
                Id = "assassin", Name = "暗影刺客",
                Description = "高暴击低血量 | 手枪 | Q: 闪现突进",
                CharDef = ch, WeaponDef = wpn,
                OnAbility = (player) => {
                    var cc = player.GetComponent<CharacterController>();
                    if (cc != null) {
                        var cam = Camera.main;
                        Vector3 dir = cam != null ? cam.transform.forward : player.transform.forward;
                        cc.enabled = false;
                        player.transform.position += dir * 8f + Vector3.up * 0.5f;
                        cc.enabled = true;
                    }
                }
            };
        }

        private static ClassDef CreateEngineer()
        {
            var wpn = ScriptableObject.CreateInstance<WeaponDefinition>();
            wpn.WeaponId = "shotgun"; wpn.DisplayName = "战斗霰弹枪"; wpn.Type = WeaponType.Shotgun;
            wpn.BaseDamage = 8f; wpn.FireRate = 0.7f; wpn.ReloadTime = 2.0f;
            wpn.MagazineSize = 8; wpn.MaxAmmo = 56;
            wpn.Range = 40f; wpn.Spread = 0.08f; wpn.CritChance = 0.05f; wpn.CritMultiplier = 2f;
            wpn.Mode = FireMode.SemiAuto;
            wpn.PelletCount = 8; wpn.PelletSpread = 6f;

            var ch = ScriptableObject.CreateInstance<CharacterDefinition>();
            ch.CharacterId = "engineer"; ch.DisplayName = "工程师";
            ch.Description = "高血量、擅防守，部署炮台支援。";
            ch.MaxHp = 160f; ch.MaxShield = 50f;
            ch.MoveSpeed = 4.2f; ch.JumpHeight = 1.2f;
            ch.StartingWeapon = wpn;

            return new ClassDef
            {
                Id = "engineer", Name = "工程师",
                Description = "高血量慢速 | 霰弹枪 | Q: 部署炮台",
                CharDef = ch, WeaponDef = wpn,
                OnAbility = (player) => {
                    var ab = player.GetComponent<Character.AbilityManager>();
                    if (ab != null) ab.StartCoroutine(SpawnTurret(player));
                }
            };
        }

        // ── 技能效果辅助 ──

        private static System.Collections.IEnumerator ApplyDmgBoost(GameObject player, float pct, float duration)
        {
            var ch = player.GetComponent<CharacterBase>();
            if (ch != null)
            {
                var h = ch.DamageBonus.AddModifier(ModType.Percent, pct);
                yield return new WaitForSeconds(duration);
                h.Remove();
            }
        }

        private static System.Collections.IEnumerator SpawnTurret(GameObject player)
        {
            var turret = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            turret.name = "Turret";
            turret.transform.position = player.transform.position + player.transform.forward * 3f + Vector3.up * 0.5f;
            turret.transform.localScale = new Vector3(0.4f, 0.8f, 0.4f);
            var mat = Core.BuildSafeMaterial.MakeLit(new Color(0.2f, 0.6f, 1f));
            mat.color = new Color(0.2f, 0.6f, 1f);
            turret.GetComponent<MeshRenderer>().material = mat;

            float elapsed = 0f;
            while (elapsed < 8f && turret != null)
            {
                elapsed += 0.25f;
                // 自动瞄准最近敌人射击
                var enemies = GameObject.FindGameObjectsWithTag("Enemy");
                GameObject closest = null;
                float minDist = 20f;
                foreach (var e in enemies)
                {
                    float d = Vector3.Distance(turret.transform.position, e.transform.position);
                    if (d < minDist) { minDist = d; closest = e; }
                }
                if (closest != null)
                {
                    var dmg = closest.GetComponent<CharacterBase>();
                    if (dmg != null) dmg.TakeDamage(new DamageInfo { Amount = 15f, Source = turret, Instigator = player });
                }
                yield return new WaitForSeconds(0.25f);
            }
            if (turret != null) Object.Destroy(turret);
        }
    }
}
