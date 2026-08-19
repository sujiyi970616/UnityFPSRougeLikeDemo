using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Weapon;

namespace FPSRougeLike.Character
{
    /// <summary>
    /// 玩家控制器 —— 继承 CharacterBase，处理玩家特有的死亡/重生/UI更新。
    /// </summary>
    public class PlayerController : CharacterBase
    {
        private WeaponInventory _weaponHolder;
        private FPSController _fpsController;

        private void Start()
        {
            _weaponHolder = GetComponent<WeaponInventory>();
            _fpsController = GetComponent<FPSController>();
        }

        private void OnEnable()
        {
            // 监听 HUD 相关事件
            if (_eventBus != null)
                _eventBus.Subscribe<ScoreEvent>(OnScoreChanged);
        }

        private void OnDisable()
        {
            if (_eventBus != null)
                _eventBus.Unsubscribe<ScoreEvent>(OnScoreChanged);
        }

        public override void Initialize(CharacterDefinition def)
        {
            base.Initialize(def);
            // 起始武器由 GameLoopManager.CreatePlayer 直接加入 WeaponInventory
        }

        protected override void OnDeath(DamageInfo killingBlow)
        {
            Debug.Log("[Player] 玩家死亡！");

            // 禁用移动和武器
            if (_fpsController != null)
                _fpsController.enabled = false;
            if (_weaponHolder != null)
                _weaponHolder.enabled = false;

            // 恢复光标
            if (ServiceLocator.TryGet<IInputService>(out var input))
                input.SetCursorLocked(false);

            // TODO: 显示死亡画面 / 重新开始
        }

        protected override void OnHurt(DamageInfo damageInfo)
        {
            // 受伤闪红 / 震动反馈（后续扩展）
            Debug.Log($"[Player] 受到 {damageInfo.Amount:F0} 点伤害 " +
                      $"({CurrentHp:F0}/{MaxHp.Value:F0})");
        }

        private void OnScoreChanged(ScoreEvent evt)
        {
            // TODO: 更新 HUD 分数
            Debug.Log($"[Score] +{evt.Score} ({evt.Reason})");
        }
    }
}
