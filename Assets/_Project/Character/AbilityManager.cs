using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Character
{
    /// <summary>
    /// 主动技能管理器 —— Q 键触发，带冷却。
    /// </summary>
    public class AbilityManager : MonoBehaviour
    {
        [SerializeField] private float _cooldown = 8f;
        [SerializeField] private float _cooldownRemaining;

        private System.Action<GameObject> _onAbility;
        private IInputService _input;

        public float CooldownRemaining => _cooldownRemaining;
        public bool IsReady => _cooldownRemaining <= 0f;

        public void Setup(System.Action<GameObject> ability, float cooldown = 8f)
        {
            _onAbility = ability;
            _cooldown = cooldown;
            _cooldownRemaining = 0f;
            ServiceLocator.TryGet<IInputService>(out _input);
        }

        private void Update()
        {
            if (_cooldownRemaining > 0f)
                _cooldownRemaining -= Time.deltaTime;

            if (Core.InputManager.IsGameInputBlocked) return;

            if (_input != null && _input.Current.AbilityPressed && IsReady && _onAbility != null)
            {
                _onAbility.Invoke(gameObject);
                _cooldownRemaining = _cooldown;
            }
        }
    }
}
