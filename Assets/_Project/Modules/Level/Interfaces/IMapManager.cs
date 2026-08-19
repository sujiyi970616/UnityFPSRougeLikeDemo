using UnityEngine;

namespace FPSRougeLike.Modules.Level
{
    /// <summary>
    /// 地图管理器公开接口。
    /// </summary>
    public interface IMapManager
    {
        Vector3 HubSpawnPoint { get; }
        Vector3 CombatSpawnPoint { get; }
        int CombatAliveEnemies { get; }
        bool IsInCombat { get; }

        void Init();
        void GenerateHub();
        void GenerateCombatRoom(int wave, bool isBoss = false);
        bool NotifyEnemyKilled();
        void ActivatePortal();
        void NotifyEnemySpawned();
        Vector3 GetCombatSpawnPos();
    }
}
