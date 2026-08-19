using UnityEngine;

namespace FPSRougeLike.Modules.Enemy
{
    /// <summary>
    /// 敌人孵化器公开接口 —— 其他模块通过此接口操作敌人生成。
    /// </summary>
    public interface IEnemySpawner
    {
        void Setup(Character.CharacterDefinition enemyDef, Transform worldRoot);
        void SetupForWave(float hpScale);
        void SpawnOneAt(Vector3 position);
        void SpawnBossAt(Vector3 position, int wave);
    }
}
