using UnityEngine;
using FPSRougeLike.Enemy;

namespace FPSRougeLike.Modules.Enemy.AI
{
    /// <summary>敌人 AI 状态枚举。</summary>
    public enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Dead,
    }

    /// <summary>
    /// 敌人 AI 策略接口 —— 每个敌人类通过实现此接口定义其 AI 行为。
    /// 决策逻辑与渲染/物理代码完全解耦。
    /// </summary>
    public interface IEnemyBrain
    {
        /// <summary>初始化策略，注入宿主引用。</summary>
        void Initialize(EnemyBase actor, Transform player);

        /// <summary>每帧决策（由 EnemyBase.Update 调用）。</summary>
        void UpdateBrain();

        /// <summary>当前 AI 状态。</summary>
        EnemyState CurrentState { get; }

        /// <summary>收到伤害时的反应。</summary>
        void OnHurt(Vector3 damageSourcePos);
    }
}
