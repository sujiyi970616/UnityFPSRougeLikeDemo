using UnityEngine;

namespace FPSRougeLike.Level
{
    /// <summary>
    /// 传送门触发器 —— 玩家踩上去传送到另一个房间。
    /// </summary>
    public class Portal : MonoBehaviour
    {
        private MapManager _map;
        private bool _isCombatPortal;
        private bool _triggered;

        public void Init(MapManager map, bool isCombat)
        {
            _map = map;
            _isCombatPortal = isCombat;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player") || _triggered) return;
            _triggered = true;
            TriggerTeleport();
        }

        private void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player") || _triggered) return;
            _triggered = true;
            TriggerTeleport();
        }

        private void TriggerTeleport()
        {
            if (_map == null) return;

            if (_isCombatPortal)
            {
                // 战斗房间 → 安全屋
                TeleportPlayerTo(_map.HubSpawnPoint);
                _map.GenerateHub();
            }
            else
            {
                // 安全屋 → 战斗房间
                var wm = FindObjectOfType<WaveManager>();
                int wave = wm != null ? wm.CurrentWave + 1 : 1;
                bool isBoss = wave % 3 == 0;
                _map.GenerateCombatRoom(wave, isBoss);
                TeleportPlayerTo(_map.CombatSpawnPoint);
                if (wm != null) wm.StartWave();
            }
        }

        private void TeleportPlayerTo(Vector3 pos)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = pos + Vector3.up * 2f;
            if (cc != null) cc.enabled = true;

            // 重置速度
            var fps = player.GetComponent<Character.FPSController>();
            // FPSController doesn't have a public reset, but gravity will pull down
        }
    }
}
