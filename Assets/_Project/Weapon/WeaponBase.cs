using UnityEngine;
using System.Collections;
using FPSRougeLike.Core;

namespace FPSRougeLike.Weapon
{
    /// <summary>
    /// 武器基类 —— 射线检测（hitscan）+ 抛射物支持。
    /// 挂载到武器 Prefab/GameObject 上。
    /// </summary>
    public class WeaponBase : MonoBehaviour
    {
        [SerializeField] protected WeaponDefinition _definition;

        // 运行时状态
        protected int _currentAmmo;
        protected int _currentReserve;
        protected float _lastFireTime;
        protected bool _isReloading;
        protected int _burstShotsFired;

        // 动态散布
        protected float _currentSpread;
        protected float _spreadIncreasePerShot = 0.015f;  // 每发增加量
        protected float _spreadRecoveryRate = 0.03f;      // 每秒恢复量

        // 组件
        protected Transform _firePoint;       // 子对象，枪口位置
        protected IEventBus _eventBus;
        protected GameObject _owner;

        public WeaponDefinition Definition => _definition;
        public int CurrentAmmo => _currentAmmo;
        public int ReserveAmmo => _currentReserve;
        public bool IsReloading => _isReloading;
        public bool CanFire => !_isReloading
                               && _currentAmmo > 0
                               && Time.time >= _lastFireTime + _definition.FireRate;

        public void AddReserveAmmo(int amount)
        {
            _currentReserve = Mathf.Min(_currentReserve + amount, _definition.MaxAmmo);
        }

        protected virtual void Update()
        {
            // 停火后散布逐渐恢复
            if (Time.time >= _lastFireTime + 0.15f)
                _currentSpread = Mathf.Max(0f, _currentSpread - _spreadRecoveryRate * Time.deltaTime);
        }

        /// <summary>初始化（由 WeaponHolder 调用）。</summary>
        public virtual void Initialize(WeaponDefinition def, GameObject owner)
        {
            _definition = def;
            _owner = owner;
            _currentAmmo = def.MagazineSize;
            _currentReserve = def.MaxAmmo;
            _lastFireTime = -def.FireRate;
            _eventBus = ServiceLocator.TryGet<IEventBus>(out var bus) ? bus : null;

            // 创建占位武器模型（后续可用 Addressables 替换）
            BuildPlaceholderModel();

            // 枪口位置
            _firePoint = transform.Find("FirePoint");
            if (_firePoint == null)
            {
                var fp = new GameObject("FirePoint");
                fp.transform.SetParent(transform);
                fp.transform.localPosition = new Vector3(0f, 0.05f, 0.6f);
                _firePoint = fp.transform;
            }
        }

        /// <summary>创建简单的占位武器模型（Block-out）。</summary>
        private void BuildPlaceholderModel()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "GunBody";
            body.transform.SetParent(transform);
            body.transform.localPosition = new Vector3(0f, -0.03f, 0.3f);
            body.transform.localScale = new Vector3(0.06f, 0.1f, 0.35f);
            body.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(new Color(0.2f, 0.2f, 0.25f));

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "GunBarrel";
            barrel.transform.SetParent(transform);
            barrel.transform.localPosition = new Vector3(0f, 0.02f, 0.55f);
            barrel.transform.localScale = new Vector3(0.03f, 0.04f, 0.25f);
            barrel.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(new Color(0.1f, 0.1f, 0.12f));

            var grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            grip.name = "GunGrip";
            grip.transform.SetParent(transform);
            grip.transform.localPosition = new Vector3(0f, -0.12f, 0.25f);
            grip.transform.localScale = new Vector3(0.04f, 0.12f, 0.08f);
            grip.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(new Color(0.25f, 0.2f, 0.15f));
        }

        /// <summary>尝试开火。</summary>
        public virtual bool TryFire()
        {
            if (!CanFire) return false;

            _lastFireTime = Time.time;

            // 调试模式：无限弹药
            if (Core.DebugSettings.GodMode)
            {
                _currentAmmo = _definition.MagazineSize;
                _currentReserve = _definition.MaxAmmo;
            }
            else
            {
                _currentAmmo--;
            }

            FireShot();

            // 开火后增加散布（保证第一发精准）
            _currentSpread = Mathf.Min(_definition.Spread, _currentSpread + _spreadIncreasePerShot);

            if (_currentAmmo <= 0)
                StartCoroutine(ReloadRoutine());

            return true;
        }

        /// <summary>执行射击射线检测 + 弹道表现 + 命中特效。</summary>
        protected virtual void FireShot()
        {
            var cam = Camera.main;
            if (cam == null) return;

            // 射线检测：从摄像机中心发出（精准对齐准星中心）
            Vector3 camOrigin = cam.transform.position;
            Vector3 aimDir = GetFireDirection(cam.transform.forward);
            Vector3 trailOrigin = _firePoint != null ? _firePoint.position : camOrigin;

            // 多弹丸（霰弹枪）
            int pellets = Mathf.Max(1, _definition.PelletCount);
            for (int i = 0; i < pellets; i++)
            {
                Vector3 dir = pellets > 1
                    ? GetPelletDirection(aimDir, _definition.PelletSpread)
                    : aimDir;

                RaycastHit hit;
                bool didHit = Physics.Raycast(camOrigin, dir, out hit, _definition.Range);
                Vector3 endPoint = didHit ? hit.point : camOrigin + dir * _definition.Range;

                StartCoroutine(ShowBulletTrail(trailOrigin, endPoint, Vector3.up));

                if (didHit)
                {
                    ProcessHit(hit);
                    StartCoroutine(ShowHitEffect(hit.point, hit.normal, hit.collider != null &&
                        hit.collider.GetComponentInParent<IDamageable>() != null));
                }
            }

            _eventBus?.Publish(new WeaponFiredEvent
            {
                Weapon = gameObject, Owner = _owner,
                Origin = camOrigin, Direction = aimDir,
            });
        }

        /// <summary>弹道尾迹（短暂发光线段）。</summary>
        private System.Collections.IEnumerator ShowBulletTrail(Vector3 start, Vector3 end, Vector3 normal)
        {
            var trailGo = new GameObject("BulletTrail");
            var lr = trailGo.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.015f;
            lr.endWidth = 0.005f;
            lr.material = Core.BuildSafeMaterial.MakeUnlit(Color.white);
            lr.material.color = new Color(1f, 0.85f, 0.2f, 0.8f);
            lr.startColor = new Color(1f, 0.9f, 0.3f, 0.9f);
            lr.endColor = new Color(1f, 0.4f, 0f, 0.3f);

            float duration = 0.06f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                lr.startColor = new Color(1f, 0.9f, 0.3f, 0.9f * (1f - t));
                lr.endColor = new Color(1f, 0.4f, 0f, 0.3f * (1f - t));
                yield return null;
            }
            Destroy(trailGo);
        }

        /// <summary>命中火花特效（闪光球 + 粒子模拟）。</summary>
        private System.Collections.IEnumerator ShowHitEffect(Vector3 point, Vector3 normal, bool hitEnemy)
        {
            var fxGo = new GameObject("HitFX");
            fxGo.transform.position = point + normal * 0.05f;
            fxGo.transform.rotation = Quaternion.LookRotation(normal);

            // 闪光球
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(fxGo.transform);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localScale = Vector3.one * 0.08f;
            Destroy(sphere.GetComponent<Collider>());
            var mat = Core.BuildSafeMaterial.MakeUnlit(Color.white);
            mat.color = hitEnemy ? new Color(1f, 0.2f, 0.1f) : new Color(1f, 0.8f, 0.2f);
            sphere.GetComponent<MeshRenderer>().material = mat;

            // 外扩光环
            var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ring.transform.SetParent(fxGo.transform);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localScale = Vector3.one * 0.02f;
            Destroy(ring.GetComponent<Collider>());
            var ringMat = Core.BuildSafeMaterial.MakeUnlit(Color.white);
            ringMat.color = new Color(1f, 0.9f, 0.2f, 0.7f);
            ring.GetComponent<MeshRenderer>().material = ringMat;

            float duration = 0.15f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = Mathf.Lerp(0.08f, 0.35f, t);
                ring.transform.localScale = Vector3.one * scale;
                ringMat.color = new Color(1f, 0.9f, 0.2f, 0.7f * (1f - t));
                mat.color = new Color(mat.color.r, mat.color.g, mat.color.b, 1f - t);
                yield return null;
            }
            Destroy(fxGo);
        }

        /// <summary>霰弹散布方向。</summary>
        protected Vector3 GetPelletDirection(Vector3 baseDir, float spreadAngle)
        {
            Vector3 right = Vector3.Cross(baseDir, Vector3.up).normalized;
            if (right.magnitude < 0.1f) right = Vector3.Cross(baseDir, Vector3.forward).normalized;
            Vector3 up = Vector3.Cross(right, baseDir).normalized;
            float angle = Random.Range(0f, spreadAngle * Mathf.Deg2Rad);
            float rot = Random.Range(0f, 360f * Mathf.Deg2Rad);
            Vector3 cone = baseDir * Mathf.Cos(angle)
                         + right * Mathf.Sin(angle) * Mathf.Cos(rot)
                         + up * Mathf.Sin(angle) * Mathf.Sin(rot);
            return cone.normalized;
        }

        /// <summary>计算含动态散布的射击方向。</summary>
        protected Vector3 GetFireDirection(Vector3 baseDirection)
        {
            float spread = _currentSpread;
            Vector3 dir = baseDirection;
            if (spread > 0f)
            {
                dir.x += Random.Range(-spread, spread);
                dir.y += Random.Range(-spread, spread);
                dir.z += Random.Range(-spread, spread);
            }
            return dir.normalized;
        }

        /// <summary>处理射线命中。</summary>
        protected virtual void ProcessHit(RaycastHit hit)
        {
            var target = hit.collider.gameObject;
            var damageable = target.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                // 合并玩家属性加成
                float bonusDamage = 0f;
                float bonusCritChance = 0f;
                float bonusCritMultiplier = 0f;

                if (_owner != null)
                {
                    var charBase = _owner.GetComponent<Character.CharacterBase>();
                    if (charBase != null)
                    {
                        bonusDamage = charBase.DamageBonus.Value;
                        bonusCritChance = charBase.CritChance.Value;
                        bonusCritMultiplier = charBase.CritMultiplier.Value;
                    }
                }

                float rawDamage = _definition.BaseDamage + bonusDamage;
                if (Core.DebugSettings.InstantKill)
                    rawDamage = 9999f;

                var damageInfo = DamageCalculator.CreateDamage(
                    rawDamage,
                    _definition.CritChance + bonusCritChance,
                    _definition.CritMultiplier + bonusCritMultiplier,
                    hit.point, hit.normal, gameObject, _owner);

                damageable.TakeDamage(damageInfo);

                _eventBus?.Publish(new WeaponHitEvent
                {
                    Weapon = gameObject, Owner = _owner, Target = target,
                    HitPoint = hit.point, IsCrit = damageInfo.IsCrit, Damage = damageInfo.Amount,
                });
            }
        }

        /// <summary>换弹协程。</summary>
        public IEnumerator ReloadRoutine()
        {
            if (_isReloading) yield break;
            if (_currentReserve <= 0) yield break;
            if (_currentAmmo >= _definition.MagazineSize) yield break;

            _isReloading = true;
            _eventBus?.Publish(new ReloadEvent { Weapon = gameObject, IsReloading = true });

            yield return new WaitForSeconds(_definition.ReloadTime);

            int needed = _definition.MagazineSize - _currentAmmo;
            int toLoad = Mathf.Min(needed, _currentReserve);
            _currentAmmo += toLoad;
            _currentReserve -= toLoad;

            _isReloading = false;
            _eventBus?.Publish(new ReloadEvent { Weapon = gameObject, IsReloading = false });
        }
    }

}
