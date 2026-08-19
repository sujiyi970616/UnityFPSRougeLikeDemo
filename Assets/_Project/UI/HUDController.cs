using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Weapon;
using Image = UnityEngine.UI.Image;
using Text = UnityEngine.UI.Text;

namespace FPSRougeLike.UI
{
    public class HUDController : MonoBehaviour
    {
        private Text _hpText, _ammoText, _weaponText, _killText, _hitMarker;
        private Image _damageFlash;
        private Image[] _dmgSegments;    // 12段圆形方向指示

        private IEventBus _eventBus;
        private Camera _cam;

        private Vector3 _lastDamageSourcePos;
        private float _damageTimer;

        public void Setup(Text hp, Text ammo, Text weapon, Text kill, Text hitMarker,
            Image flash, Image[] dmgSegments)
        {
            _hpText = hp; _ammoText = ammo; _weaponText = weapon;
            _killText = kill; _hitMarker = hitMarker;
            _damageFlash = flash; _dmgSegments = dmgSegments;
        }

        private void Awake() { ServiceLocator.TryGet<IEventBus>(out _eventBus); }

        private void Start()
        {
            _cam = Camera.main;
            _eventBus?.Subscribe<DamageProcessedEvent>(OnDamageProcessed);
            _eventBus?.Subscribe<WeaponHitEvent>(OnWeaponHit);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<DamageProcessedEvent>(OnDamageProcessed);
            _eventBus?.Unsubscribe<WeaponHitEvent>(OnWeaponHit);
        }

        private void Update()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            // HP
            if (_hpText != null)
            {
                var ch = player.GetComponent<Character.CharacterBase>();
                if (ch != null)
                {
                    string dt = "";
                    if (Core.DebugSettings.InstantKill) dt += " [秒杀]";
                    if (Core.DebugSettings.GodMode) dt += " [不死]";
                    _hpText.text = $"HP: {ch.CurrentHp:F0} / {ch.MaxHp.Value:F0}{dt}";
                }
            }

            // 弹药 + 武器名
            var inv = player.GetComponent<WeaponInventory>();
            if (inv != null && inv.HasWeapon)
            {
                var w = inv.CurrentWeapon;
                if (_ammoText != null) _ammoText.text = $"{w.CurrentAmmo} / {w.ReserveAmmo}";
                if (_weaponText != null)
                    _weaponText.text = $"[{inv.CurrentIndex + 1}/{inv.Count}] {w.Definition.DisplayName}";
            }

            // 波次 + 击杀
            if (_killText != null)
            {
                var rm = FindObjectOfType<Roguelike.RunManager>();
                var wm = FindObjectOfType<Level.WaveManager>();
                if (rm != null && rm.IsChoosing)
                {
                    _killText.text = "按 1/2/3 选择技能!";
                }
                else if (wm != null)
                {
                    string bossTag = wm.IsBossWave ? " [BOSS!]" : "";
                    _killText.text = $"波次 {wm.CurrentWave}{bossTag} | 剩余: {wm.EnemiesRemaining} | 总击杀: {rm?.TotalKills ?? 0}";
                }
            }

            // 圆形受伤方向实时更新
            UpdateDamageRing(player.transform);
        }

        #region Damage Ring

        private void OnDamageProcessed(DamageProcessedEvent evt)
        {
            if (!evt.Target.CompareTag("Player")) return;
            if (!isActiveAndEnabled) return; // HUD 被 Fullscreen 层隐藏时跳过闪烁/协程

            if (_damageFlash != null)
                StartCoroutine(DoFlash());

            if (evt.Damage.Source != null)
            {
                _lastDamageSourcePos = evt.Damage.Source.transform.position;
                _damageTimer = 1.5f;
            }
        }

        private void UpdateDamageRing(Transform player)
        {
            if (_dmgSegments == null || _dmgSegments.Length == 0) return;

            _damageTimer -= Time.unscaledDeltaTime;
            bool active = _damageTimer > 0f;
            float alpha = active ? Mathf.Min(1f, _damageTimer / 0.4f) : 0f;

            if (!active && _damageTimer > -1f)
            {
                // 清空所有段
                foreach (var seg in _dmgSegments)
                    if (seg != null) seg.color = Color.clear;
                return;
            }

            // 计算伤害来源相对镜头方向的角度
            if (_cam == null) return;
            Vector3 worldDir = (_lastDamageSourcePos - player.position).normalized;
            Vector3 fwd = _cam.transform.forward;
            Vector3 right = _cam.transform.right;

            // 投影到水平面（忽略 Y 轴，FPS 视角只关心水平方向）
            worldDir.y = 0; worldDir.Normalize();
            fwd.y = 0; fwd.Normalize();
            right.y = 0; right.Normalize();

            float dotFwd = Vector3.Dot(worldDir, fwd);
            float dotRight = Vector3.Dot(worldDir, right);
            float rawAngle = Mathf.Atan2(dotRight, dotFwd) * Mathf.Rad2Deg; // -180 ~ 180
            float angle = ((rawAngle + 360f) % 360f);

            int segCount = _dmgSegments.Length;
            float segWidth = 360f / segCount;

            for (int i = 0; i < segCount; i++)
            {
                if (_dmgSegments[i] == null) continue;

                float segCenter = i * segWidth;
                float diff = Mathf.Abs(Mathf.DeltaAngle(angle, segCenter));

                // 渐变：命中方向段最亮，相邻段递减
                float brightness = 0f;
                if (diff < segWidth * 1.5f)
                    brightness = 1f - (diff / (segWidth * 1.5f));
                brightness = Mathf.Clamp01(brightness);
                if (brightness < 0.05f) brightness = 0f;

                _dmgSegments[i].color = new Color(1f, 0.1f, 0.1f, brightness * alpha);
            }
        }

        private System.Collections.IEnumerator DoFlash()
        {
            if (_damageFlash == null) yield break;
            _damageFlash.color = new Color(1f, 0f, 0f, 0.35f);
            yield return new WaitForSecondsRealtime(0.1f);
            _damageFlash.color = Color.clear;
        }

        #endregion

        #region Hit Marker

        private void OnWeaponHit(WeaponHitEvent evt)
        {
            if (!isActiveAndEnabled) return; // HUD 被隐藏时无法启动协程
            if (_hitMarker != null) StartCoroutine(DoHitMarker());
        }

        private System.Collections.IEnumerator DoHitMarker()
        {
            if (_hitMarker == null) yield break;
            _hitMarker.color = Color.red;
            yield return new WaitForSecondsRealtime(0.1f);
            _hitMarker.color = new Color(1f, 1f, 1f, 0.7f);
        }

        #endregion
    }
}
