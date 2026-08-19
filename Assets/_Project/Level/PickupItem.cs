using UnityEngine;

namespace FPSRougeLike.Level
{
    public enum PickupType { Health, Ammo }

    /// <summary>
    /// 可拾取掉落物 —— 悬浮动画 + 触发器拾取。
    /// </summary>
    public class PickupItem : MonoBehaviour
    {
        private PickupType _type;
        private float _baseY;
        private float _timer;

        public void Init(PickupType type)
        {
            _type = type;
            _baseY = transform.position.y;
            BuildVisual();
        }

        private void BuildVisual()
        {
            Destroy(GetComponent<Collider>());

            var shader = Shader.Find("Universal Render Pipeline/Lit")
                      ?? Shader.Find("Standard")
                      ?? Shader.Find("Unlit/Color");

            if (_type == PickupType.Health)
            {
                // 红色十字：一横一竖两个红方块
                var horiz = GameObject.CreatePrimitive(PrimitiveType.Cube);
                horiz.name = "H";
                horiz.transform.SetParent(transform);
                horiz.transform.localPosition = Vector3.zero;
                horiz.transform.localScale = new Vector3(0.5f, 0.1f, 0.15f);
                horiz.GetComponent<MeshRenderer>().material = new Material(shader) { color = Color.red };
                Destroy(horiz.GetComponent<Collider>());

                var vert = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vert.name = "V";
                vert.transform.SetParent(transform);
                vert.transform.localPosition = Vector3.zero;
                vert.transform.localScale = new Vector3(0.15f, 0.1f, 0.5f);
                vert.GetComponent<MeshRenderer>().material = new Material(shader) { color = Color.red };
                Destroy(vert.GetComponent<Collider>());
            }
            else
            {
                // 黄色弹药箱
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "AmmoBox";
                box.transform.SetParent(transform);
                box.transform.localPosition = Vector3.zero;
                box.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
                box.GetComponent<MeshRenderer>().material = new Material(shader) { color = Color.yellow };
                Destroy(box.GetComponent<Collider>());
            }
        }

        private void Start()
        {
            _baseY = transform.position.y;
            // 挂触发器
            var trig = gameObject.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(1f, 1f, 1f);
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }

        private void Update()
        {
            // 上下悬浮
            _timer += Time.deltaTime;
            var pos = transform.position;
            pos.y = _baseY + Mathf.Sin(_timer * 3f) * 0.15f;
            transform.position = pos;
            transform.Rotate(Vector3.up, 60f * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            var player = other.gameObject;
            if (_type == PickupType.Health)
            {
                var ch = player.GetComponent<Character.CharacterBase>();
                if (ch != null) ch.Heal(ch.MaxHp.Value * 0.25f);
            }
            else
            {
                var wh = player.GetComponent<Weapon.WeaponInventory>();
                if (wh != null && wh.HasWeapon)
                {
                    wh.CurrentWeapon.AddReserveAmmo(wh.CurrentWeapon.Definition.MagazineSize);
                }
            }

            Destroy(gameObject);
        }
    }
}
