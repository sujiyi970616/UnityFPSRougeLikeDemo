using UnityEngine;
using FPSRougeLike.Enemy;

namespace FPSRougeLike.Modules.Enemy.AI
{
    /// <summary>
    /// 巡逻型 AI —— 在出生点附近巡逻，发现玩家后追击，进入范围后攻击。
    /// </summary>
    public class PatrolBrain : IEnemyBrain
    {
        public EnemyState CurrentState { get; private set; } = EnemyState.Patrol;

        private EnemyBase _actor;
        private Transform _player;
        private Vector3 _spawnPoint;
        private Vector3 _patrolTarget;
        private float _patrolTimer;
        private float _lastAttackTime;

        // 参数（从配置读取，此处为默认值）
        private float _detectRange = 15f;
        private float _attackRange = 8f;
        private float _attackCooldown = 1.5f;
        private float _patrolSpeed = 2f;
        private float _chaseSpeed = 5f;
        private float _patrolWaitTime = 2f;
        private float _patrolRadius = 5f;

        public void Initialize(EnemyBase actor, Transform player)
        {
            _actor = actor;
            _player = player;
            _spawnPoint = actor.transform.position;
            _patrolTarget = GetRandomPatrolPoint();
        }

        public void UpdateBrain()
        {
            if (CurrentState == EnemyState.Dead) return;

            float distToPlayer = _player != null
                ? Vector3.Distance(_actor.transform.position, _player.position)
                : float.MaxValue;

            switch (CurrentState)
            {
                case EnemyState.Patrol:
                    UpdatePatrol(distToPlayer);
                    break;
                case EnemyState.Chase:
                    UpdateChase(distToPlayer);
                    break;
                case EnemyState.Attack:
                    UpdateAttack(distToPlayer);
                    break;
            }

            ApplyGravity();
        }

        public void OnHurt(Vector3 damageSourcePos)
        {
            // 面向攻击者
            Vector3 dir = (damageSourcePos - _actor.transform.position).normalized;
            dir.y = 0;
            if (dir.magnitude > 0.1f)
                _actor.transform.rotation = Quaternion.LookRotation(dir);

            // 未发现玩家时被攻击 → 进入追击
            if (CurrentState == EnemyState.Patrol)
                TransitionTo(EnemyState.Chase);
        }

        private void UpdatePatrol(float distToPlayer)
        {
            if (distToPlayer <= _detectRange)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            Vector3 dir = (_patrolTarget - _actor.transform.position).normalized;
            dir.y = 0;
            _actor.Move(dir * _patrolSpeed * Time.deltaTime);

            if (dir.magnitude > 0.1f)
                _actor.transform.rotation = Quaternion.LookRotation(dir);

            if (Vector3.Distance(_actor.transform.position, _patrolTarget) < 1f)
            {
                _patrolTimer += Time.deltaTime;
                if (_patrolTimer >= _patrolWaitTime)
                {
                    _patrolTarget = GetRandomPatrolPoint();
                    _patrolTimer = 0f;
                }
            }
        }

        private void UpdateChase(float distToPlayer)
        {
            if (_player == null) return;

            if (distToPlayer <= _attackRange)
            {
                TransitionTo(EnemyState.Attack);
                return;
            }

            if (distToPlayer > _detectRange * 1.5f)
            {
                TransitionTo(EnemyState.Patrol);
                return;
            }

            Vector3 dir = (_player.position - _actor.transform.position).normalized;
            dir.y = 0;
            _actor.Move(dir * _chaseSpeed * Time.deltaTime);

            if (dir.magnitude > 0.1f)
                _actor.transform.rotation = Quaternion.LookRotation(dir);
        }

        private void UpdateAttack(float distToPlayer)
        {
            if (_player == null) return;

            if (distToPlayer > _attackRange * 1.5f)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            Vector3 lookDir = (_player.position - _actor.transform.position).normalized;
            lookDir.y = 0;
            if (lookDir.magnitude > 0.1f)
                _actor.transform.rotation = Quaternion.LookRotation(lookDir);

            if (Time.time >= _lastAttackTime + _attackCooldown)
            {
                _actor.PerformAttack(_player.gameObject);
                _lastAttackTime = Time.time;
            }
        }

        private void TransitionTo(EnemyState newState)
        {
            CurrentState = newState;
        }

        private Vector3 GetRandomPatrolPoint()
        {
            Vector2 circle = Random.insideUnitCircle * _patrolRadius;
            return _spawnPoint + new Vector3(circle.x, 0f, circle.y);
        }

        private void ApplyGravity()
        {
            _actor.ApplyGravity();
        }
    }
}
