using FPSRougeLike.Core;
using FPSRougeLike.Modules.UI.Interfaces;

namespace FPSRougeLike.Modules.UI.Presenters
{
    /// <summary>
    /// HUD Presenter —— 处理 HUD 更新逻辑，不依赖 UnityEngine.UI 类型。
    /// 可在 EditMode 中通过注入 Mock IHUDView 进行测试。
    /// </summary>
    public class HUDPresenter
    {
        private readonly IHUDView _view;
        private IEventBus _eventBus;

        public HUDPresenter(IHUDView view)
        {
            _view = view;
            ServiceLocator.TryGet<IEventBus>(out _eventBus);

            if (_eventBus != null)
            {
                _eventBus.Subscribe<DamageProcessedEvent>(OnDamageProcessed);
                _eventBus.Subscribe<WeaponHitEvent>(OnWeaponHit);
            }
        }

        public void Dispose()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<DamageProcessedEvent>(OnDamageProcessed);
                _eventBus.Unsubscribe<WeaponHitEvent>(OnWeaponHit);
            }
        }

        public void UpdateDisplay(
            float currentHp, float maxHp,
            int currentAmmo, int reserveAmmo,
            string weaponName, int weaponIndex, int weaponCount,
            int currentWave, int enemiesRemaining, int totalKills,
            bool isChoosing)
        {
            _view.SetHP($"HP: {currentHp:F0} / {maxHp:F0}");

            _view.SetAmmo($"{currentAmmo} / {reserveAmmo}");

            _view.SetWeaponName($"[{weaponIndex}/{weaponCount}] {weaponName}");

            if (isChoosing)
                _view.SetKillInfo("按 1/2/3 选择技能!");
            else
                _view.SetKillInfo($"波次 {currentWave} | 剩余: {enemiesRemaining} | 总击杀: {totalKills}");
        }

        private void OnDamageProcessed(DamageProcessedEvent evt)
        {
            if (!evt.Target.CompareTag("Player")) return;

            _view.ShowDamageFlash(0.1f);

            if (evt.Damage.Source != null)
            {
                var player = UnityEngine.GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    var dir = (evt.Damage.Source.transform.position - player.transform.position).normalized;
                    _view.ShowDamageDirection(dir);
                }
            }
        }

        private void OnWeaponHit(WeaponHitEvent evt)
        {
            _view.SetHitMarkerVisible(true);
        }
    }
}
