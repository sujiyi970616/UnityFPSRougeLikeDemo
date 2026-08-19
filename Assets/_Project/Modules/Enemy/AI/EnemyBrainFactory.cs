using UnityEngine;

namespace FPSRougeLike.Modules.Enemy.AI
{
    /// <summary>
    /// 敌人 AI 策略工厂 —— 根据敌人 ID 或配置创建对应的 IEnemyBrain 实例。
    /// </summary>
    public static class EnemyBrainFactory
    {
        /// <summary>根据敌人类型创建对应的 AI 策略。</summary>
        public static IEnemyBrain Create(string enemyType)
        {
            return enemyType switch
            {
                "patrol" => new PatrolBrain(),
                "chase" => new PatrolBrain(), // Chase 模式目前复用 PatrolBrain 的 Chase 状态
                "boss" => new BossBrain(),
                "suicide" => new PatrolBrain(), // TODO: 后续实现自爆 Brain
                _ => new PatrolBrain(),
            };
        }

        /// <summary>根据敌人 ID 创建默认 AI 策略。</summary>
        public static IEnemyBrain CreateForEnemy(string enemyId)
        {
            return enemyId switch
            {
                "drone" => new PatrolBrain(),
                "boss" => new BossBrain(),
                _ => new PatrolBrain(),
            };
        }
    }
}
