using UnityEngine;
using FPSRougeLike.Enemy;

namespace FPSRougeLike.Modules.Enemy.AI
{
    /// <summary>
    /// BOSS AI —— 两阶段战斗，50% HP 以下进入狂暴模式。
    /// </summary>
    public class BossBrain : IEnemyBrain
    {
        public EnemyState CurrentState { get; private set; } = EnemyState.Chase;

        private EnemyBase _actor;
        private Transform _player;
        private float _lastAttackTime;
        private float _attackCooldown = 1.2f;
        private float _moveSpeed = 3f;
        private float _attackRange = 10f;
        private bool _isEnraged;

        public void Initialize(EnemyBase actor, Transform player)
        {
            _actor = actor;
            _player = player;
        }

        public void UpdateBrain()
        {
            if (CurrentState == EnemyState.Dead || _player == null) return;

            // 阶段检测：HP < 50% → 狂暴
            if (!_isEnraged && _actor.CurrentHp <= _actor.MaxHp.BaseValue * 0.5f)
            {
                _isEnraged = true;
                _attackCooldown = 0.6f;
                _moveSpeed = 5f;
                Debug.Log("[BossBrain] ENRAGED! Faster attacks and movement.");
            }

            float dist = Vector3.Distance(_actor.transform.position, _player.position);

            // 向玩家移动
            Vector3 dir = (_player.position - _actor.transform.position).normalized;
            dir.y = 0;
            _actor.Move(dir * _moveSpeed * Time.deltaTime);

            // 面向玩家
            if (dir.magnitude > 0.1f)
                _actor.transform.rotation = Quaternion.LookRotation(dir);

            // 攻击
            if (Time.time >= _lastAttackTime + _attackCooldown)
            {
                _actor.PerformAttack(_player.gameObject);

                // 狂暴模式：范围攻击模拟（高伤害）
                if (_isEnraged)
                {
                    // 对周围敌人也造成伤害的溅射效果
                    var targets = Object.FindObjectsOfType<Character.CharacterBase>();
                    foreach (var t in targets)
                    {
                        if (t.IsPlayer) continue;
                        float d = Vector3.Distance(_actor.transform.position, t.transform.position);
                        if (d < 5f)
                            t.TakeDamage(new Core.DamageInfo { Amount = 10f, Source = _actor.gameObject, Instigator = _actor.gameObject });
                    }
                }

                _lastAttackTime = Time.time;
            }

            _actor.ApplyGravity();
        }

        public void OnHurt(Vector3 damageSourcePos)
        {
            // BOSS 被攻击时转向攻击者
            Vector3 dir = (damageSourcePos - _actor.transform.position).normalized;
            dir.y = 0;
            if (dir.magnitude > 0.1f)
                _actor.transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
