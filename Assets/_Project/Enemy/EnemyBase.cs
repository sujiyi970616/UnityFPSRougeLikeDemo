using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Character;

namespace FPSRougeLike.Enemy
{
    /// <summary>敌人 AI 状态。</summary>
    public enum EnemyState
    {
        Idle,       // 待机
        Patrol,     // 巡逻
        Chase,      // 追击
        Attack,     // 攻击
        Dead,       // 死亡
    }

    /// <summary>
    /// 敌人基类 —— 带基本巡逻/追击 AI。
    /// 挂载到敌人 Prefab/GameObject 上。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyBase : CharacterBase
    {
        [Header("AI Settings")]
        [SerializeField] private float _detectRange = 15f;
        [SerializeField] private float _attackRange = 8f;
        [SerializeField] private float _attackCooldown = 1.5f;
        [SerializeField] private float _patrolSpeed = 2f;
        [SerializeField] private float _chaseSpeed = 5f;
        [SerializeField] private float _patrolWaitTime = 2f;
        [SerializeField] private float _patrolRadius = 5f;
        [SerializeField] private int _scoreValue = 10;

        protected EnemyState _state = EnemyState.Patrol;
        protected CharacterController _controller;
        protected Transform _player;
        protected Transform _playerCamera;
        protected float _lastAttackTime;
        protected float _patrolTimer;
        protected Vector3 _patrolTarget;
        protected Vector3 _spawnPoint;

        public EnemyState CurrentState => _state;
        public int ScoreValue { get => _scoreValue; set => _scoreValue = value; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        protected virtual void Start()
        {
            _spawnPoint = transform.position;
            _patrolTarget = GetRandomPatrolPoint();

            // 查找玩家
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null)
            {
                _player = playerGo.transform;
                _playerCamera = _player.GetComponentInChildren<Camera>()?.transform;
            }
        }

        public override void Initialize(CharacterDefinition def)
        {
            base.Initialize(def);
        }

        protected virtual void Update()
        {
            if (IsDead) return;

            UpdateState();
            ApplyGravity();
        }

        #region AI State Machine

        protected virtual void UpdateState()
        {
            float distToPlayer = _player != null
                ? Vector3.Distance(transform.position, _player.position)
                : float.MaxValue;

            switch (_state)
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
        }

        protected virtual void UpdatePatrol(float distToPlayer)
        {
            // 检测到玩家 → 追击
            if (distToPlayer <= _detectRange)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            // 移向巡逻点
            Vector3 dir = (_patrolTarget - transform.position).normalized;
            dir.y = 0;
            _controller.Move(dir * _patrolSpeed * Time.deltaTime);

            // 面向移动方向
            if (dir.magnitude > 0.1f)
                transform.rotation = Quaternion.LookRotation(dir);

            // 到达巡逻点
            if (Vector3.Distance(transform.position, _patrolTarget) < 1f)
            {
                _patrolTimer += Time.deltaTime;
                if (_patrolTimer >= _patrolWaitTime)
                {
                    _patrolTarget = GetRandomPatrolPoint();
                    _patrolTimer = 0f;
                }
            }
        }

        protected virtual void UpdateChase(float distToPlayer)
        {
            if (_player == null) return;

            // 进入攻击范围
            if (distToPlayer <= _attackRange)
            {
                TransitionTo(EnemyState.Attack);
                return;
            }

            // 脱离侦查范围
            if (distToPlayer > _detectRange * 1.5f)
            {
                TransitionTo(EnemyState.Patrol);
                return;
            }

            // 追向玩家
            Vector3 dir = (_player.position - transform.position).normalized;
            dir.y = 0;
            _controller.Move(dir * _chaseSpeed * Time.deltaTime);

            if (dir.magnitude > 0.1f)
                transform.rotation = Quaternion.LookRotation(dir);
        }

        protected virtual void UpdateAttack(float distToPlayer)
        {
            if (_player == null) return;

            // 脱离攻击范围
            if (distToPlayer > _attackRange * 1.5f)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            // 面向玩家
            Vector3 lookDir = (_player.position - transform.position).normalized;
            lookDir.y = 0;
            if (lookDir.magnitude > 0.1f)
                transform.rotation = Quaternion.LookRotation(lookDir);

            // 攻击冷却
            if (Time.time >= _lastAttackTime + _attackCooldown)
            {
                PerformAttack();
                _lastAttackTime = Time.time;
            }
        }

        protected virtual void TransitionTo(EnemyState newState)
        {
            _state = newState;
        }

        #endregion

        #region Public API（供 IEnemyBrain 策略调用）

        /// <summary>移动（供 Brain 调用）。</summary>
        public void Move(Vector3 motion) => _controller?.Move(motion);

        /// <summary>施加重力（供 Brain 调用）。</summary>
        public void ApplyGravity()
        {
            if (_controller.isGrounded)
                _controller.Move(new Vector3(0f, -0.1f, 0f));
            else
                _controller.Move(new Vector3(0f, -9.8f * Time.deltaTime, 0f));
        }

        /// <summary>指向目标的攻击（供 Brain 调用）。</summary>
        public void PerformAttack(GameObject target)
        {
            _player = target?.transform;
            PerformAttack();
        }

        #endregion

        #region Combat

        /// <summary>执行攻击（子类覆写以定义具体攻击方式）。</summary>
        protected virtual void PerformAttack()
        {
            if (_player == null) return;

            // 视线检测：必须在攻击者和玩家之间没有阻挡
            Vector3 eyePos = transform.position + Vector3.up * 1f;
            Vector3 playerPos = _player.position + Vector3.up * 1f;
            Vector3 toPlayer = playerPos - eyePos;

            if (Physics.Raycast(eyePos, toPlayer.normalized, out var hit, toPlayer.magnitude))
            {
                // 射线打到了墙而不是玩家 → 不攻击
                if (!hit.collider.CompareTag("Player"))
                    return;
            }

            // 对玩家造成伤害
            var damageable = _player.GetComponent<IDamageable>();
            if (damageable != null)
            {
                var dmg = new DamageInfo
                {
                    Amount = 10f,
                    CritMultiplier = 1f,
                    IsCrit = false,
                    HitPoint = _player.position,
                    HitNormal = Vector3.up,
                    Source = gameObject,
                    Instigator = gameObject,
                };
                damageable.TakeDamage(dmg);
            }
        }

        protected override void OnDeath(DamageInfo killingBlow)
        {
            _state = EnemyState.Dead;
            _controller.enabled = false;

            // 通知记分
            _eventBus?.Publish(new ScoreEvent
            {
                Score = _scoreValue,
                Reason = $"击杀 {(_definition != null ? _definition.DisplayName : "敌人")}",
            });

            // 秒杀模式下立即销毁，普通模式 2 秒清理
            float delay = Core.DebugSettings.InstantKill ? 0f : 2f;
            Destroy(gameObject, delay);
            Debug.Log($"[Enemy] {name} 死亡 (delay={delay})");
        }

        protected override void OnHurt(DamageInfo damageInfo)
        {
            // 被攻击时转向攻击者
            if (damageInfo.Instigator != null)
            {
                Vector3 dir = (damageInfo.Instigator.transform.position - transform.position).normalized;
                dir.y = 0;
                if (dir.magnitude > 0.1f)
                    transform.rotation = Quaternion.LookRotation(dir);
            }

            // 未发现玩家时被攻击 → 进入追击
            if (_state == EnemyState.Patrol)
            {
                TransitionTo(EnemyState.Chase);
            }
        }

        #endregion

        #region Helpers

        protected Vector3 GetRandomPatrolPoint()
        {
            Vector2 circle = Random.insideUnitCircle * _patrolRadius;
            return _spawnPoint + new Vector3(circle.x, 0f, circle.y);
        }

        // ApplyGravity 已移至上方 Public API 区域（public 可见性）

        #endregion
    }
}
