using UnityEngine;

namespace FPSRougeLike.Weapon
{
    /// <summary>
    /// 武器掉落物 —— 悬浮自转，靠近拾取加入库存。
    /// </summary>
    public class WeaponPickup : MonoBehaviour
    {
        private WeaponDefinition _def;
        private float _baseY;
        private float _timer;

        public void Init(WeaponDefinition def)
        {
            _def = def;
            _baseY = transform.position.y;
            BuildVisual();
        }

        private void BuildVisual()
        {
            Destroy(GetComponent<Collider>());

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "WeaponBody";
            body.transform.SetParent(transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.2f, 0.1f, 0.5f);
            body.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(
                _def.Type == WeaponType.Sniper ? Color.blue :
                _def.Type == WeaponType.Shotgun ? new Color(1f, 0.5f, 0f) :
                _def.Type == WeaponType.Pistol ? Color.yellow :
                _def.Type == WeaponType.Rifle ? Color.gray : Color.white);
            Destroy(body.GetComponent<Collider>());
        }

        private void Start()
        {
            _baseY = transform.position.y;
            var trig = gameObject.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(0.8f, 0.8f, 0.8f);
            gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            var pos = transform.position;
            pos.y = _baseY + Mathf.Sin(_timer * 3f) * 0.12f;
            transform.position = pos;
            transform.Rotate(Vector3.up, 40f * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var inv = other.GetComponent<WeaponInventory>();
            if (inv == null) return;

            // 创建武器实例
            var weaponGo = new GameObject(_def.DisplayName);
            var weapon = weaponGo.AddComponent<WeaponBase>();
            weapon.Initialize(_def, other.gameObject);

            inv.AddWeapon(weapon);
            Destroy(gameObject);
        }

        /// <summary>随机生成一把武器定义。</summary>
        public static WeaponDefinition GenerateRandom(int wave)
        {
            var def = ScriptableObject.CreateInstance<WeaponDefinition>();
            float quality = 1f + wave * 0.1f;

            WeaponType[] types = { WeaponType.Pistol, WeaponType.Rifle, WeaponType.Shotgun, WeaponType.Sniper, WeaponType.Rifle };
            def.Type = types[Random.Range(0, types.Length)];

            switch (def.Type)
            {
                case WeaponType.Pistol:
                    def.DisplayName = "精准手枪"; def.BaseDamage = 20f * quality; def.FireRate = 0.3f;
                    def.ReloadTime = 1f; def.MagazineSize = 10; def.MaxAmmo = 80;
                    def.Spread = 0.01f; def.CritChance = 0.25f; def.CritMultiplier = 3f;
                    def.Mode = FireMode.SemiAuto;
                    break;
                case WeaponType.Shotgun:
                    def.DisplayName = "战斗霰弹枪"; def.BaseDamage = 7f * quality; def.FireRate = 0.6f;
                    def.ReloadTime = 1.8f; def.MagazineSize = 6; def.MaxAmmo = 42;
                    def.Spread = 0.08f; def.CritChance = 0.05f; def.CritMultiplier = 2f;
                    def.Mode = FireMode.SemiAuto; def.PelletCount = 6; def.PelletSpread = 6f;
                    break;
                case WeaponType.Sniper:
                    def.DisplayName = "狙击步枪"; def.BaseDamage = 50f * quality; def.FireRate = 1.2f;
                    def.ReloadTime = 2.2f; def.MagazineSize = 5; def.MaxAmmo = 30;
                    def.Spread = 0.005f; def.CritChance = 0.3f; def.CritMultiplier = 4f;
                    def.Mode = FireMode.BoltAction;
                    break;
                default: // Rifle
                    def.DisplayName = "突击步枪"; def.BaseDamage = 14f * quality; def.FireRate = 0.1f;
                    def.ReloadTime = 1.5f; def.MagazineSize = 30; def.MaxAmmo = 210;
                    def.Spread = 0.03f; def.CritChance = 0.1f; def.CritMultiplier = 2.5f;
                    def.Mode = FireMode.FullAuto;
                    break;
            }

            def.Range = 100f;
            return def;
        }
    }
}
