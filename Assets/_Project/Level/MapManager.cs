using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Level
{
    /// <summary>
    /// 地图管理器 —— 安全屋 + 战斗房间 + 传送门系统。
    /// 替代原来的 DungeonGenerator。
    /// </summary>
    public class MapManager : MonoBehaviour
    {
        [Header("Room Sizes")]
        [SerializeField] private float _hubSize = 20f;
        [SerializeField] private float _combatSize = 16f;
        [SerializeField] private float _wallHeight = 2.5f;
        [SerializeField] private float _wallThickness = 0.4f;
        [SerializeField] private float _portalSize = 3f;

        private Material _floorMat, _wallMat, _portalMat;
        private GameObject _currentRoom;       // Hub 或 Combat
        private Portal _hubPortal;             // 安全屋里的传送门
        private Portal _combatPortal;          // 战斗房间里的传送门（清场后激活）
        private bool _isInCombat;
        private int _combatAliveEnemies;

        public Vector3 HubSpawnPoint { get; private set; }
        public Vector3 CombatSpawnPoint { get; private set; }
        public int CombatAliveEnemies => _combatAliveEnemies;
        public bool IsInCombat => _isInCombat;

        public void Init()
        {
            _floorMat = Core.BuildSafeMaterial.MakeLit(new Color(0.38f, 0.35f, 0.32f));
            _wallMat = Core.BuildSafeMaterial.MakeLit(new Color(0.25f, 0.22f, 0.2f));
            _portalMat = Core.BuildSafeMaterial.MakeLit(new Color(0f, 1f, 0.2f));
        }

        /// <summary>生成安全屋。</summary>
        public void GenerateHub()
        {
            DestroyRoom();
            _isInCombat = false;
            _currentRoom = new GameObject("HubRoom");
            _currentRoom.transform.SetParent(transform);

            float half = _hubSize / 2f;
            BuildBoxRoom(_currentRoom, Vector3.zero, _hubSize, half);

            // 玩家出生点在房间中央偏后
            HubSpawnPoint = new Vector3(0f, 0f, -half * 0.5f);

            // 绿色传送门在房间北端
            var portalPos = new Vector3(0f, 0.02f, half * 0.6f);
            _hubPortal = CreatePortal(_currentRoom, portalPos, _portalSize);
            _hubPortal.gameObject.SetActive(true);
            _hubPortal.Init(this, isCombat: false);

            Debug.Log($"[MapManager] Hub room created. Portal at {portalPos}");
        }

        /// <summary>生成战斗房间（wave 越大房间越大，BOSS 波用红色门）。</summary>
        public void GenerateCombatRoom(int wave, bool isBoss = false)
        {
            DestroyRoom();
            _isInCombat = true;
            float size = _combatSize + wave * 2f;
            float half = size / 2f;

            _currentRoom = new GameObject($"CombatRoom_Wave{wave}");
            _currentRoom.transform.SetParent(transform);

            BuildBoxRoom(_currentRoom, Vector3.zero, size, half);

            CombatSpawnPoint = new Vector3(0f, 0f, -half * 0.5f);

            // BOSS 房间用红色门
            var portalMat = isBoss
                ? Core.BuildSafeMaterial.MakeLit(Color.red)
                : Core.BuildSafeMaterial.MakeLit(new Color(0f, 1f, 0.2f));

            var portalPos = new Vector3(0f, 0.02f, 0f);
            _combatPortal = CreatePortal(_currentRoom, portalPos, _portalSize, portalMat);
            _combatPortal.gameObject.SetActive(false);
            _combatPortal.Init(this, isCombat: true);

            Debug.Log($"[MapManager] Combat room (wave {wave}) created, size={size}");
        }

        /// <summary>通知地图：一个敌人被杀。返回是否清场。</summary>
        public bool NotifyEnemyKilled()
        {
            _combatAliveEnemies = Mathf.Max(0, _combatAliveEnemies - 1);
            return _combatAliveEnemies <= 0;
        }

        /// <summary>由 WaveManager 清场后调用，激活传送门。</summary>
        public void ActivatePortal()
        {
            if (_combatPortal != null)
            {
                _combatPortal.gameObject.SetActive(true);
                Debug.Log("[MapManager] Portal activated!");
            }
        }

        /// <summary>通知地图：已生成一个敌人。</summary>
        public void NotifyEnemySpawned()
        {
            _combatAliveEnemies++;
        }

        /// <summary>获取战斗房间内的随机可生成位置。</summary>
        public Vector3 GetCombatSpawnPos()
        {
            float half = (_combatSize + 2f) / 2f; // 大致范围
            float x = Random.Range(-half + 2f, half - 2f);
            float z = Random.Range(-half + 2f, half - 2f);
            return new Vector3(x, 0.5f, z);
        }

        private void DestroyRoom()
        {
            if (_currentRoom != null) { Destroy(_currentRoom); _currentRoom = null; }
            _hubPortal = null;
            _combatPortal = null;
            _combatAliveEnemies = 0;
        }

        private void BuildBoxRoom(GameObject root, Vector3 center, float size, float half)
        {
            float hw = _wallThickness / 2f;
            float wh = _wallHeight / 2f;

            // 地板
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform);
            floor.transform.position = center + Vector3.down * 0.05f;
            floor.transform.localScale = new Vector3(size, 0.1f, size);
            var floorRend = floor.GetComponent<MeshRenderer>();
            floorRend.material = _floorMat;
            floorRend.enabled = true;
            Debug.Log($"[MapManager] Floor created. Renderer enabled={floorRend.enabled}, material={floorRend.material?.name}, shader={floorRend.material?.shader?.name}");

            // 四面墙
            BuildWall(root, "Wall_N", new Vector3(center.x, wh, center.z + half + hw), new Vector3(size + _wallThickness * 2f, _wallHeight, _wallThickness));
            BuildWall(root, "Wall_S", new Vector3(center.x, wh, center.z - half - hw), new Vector3(size + _wallThickness * 2f, _wallHeight, _wallThickness));
            BuildWall(root, "Wall_E", new Vector3(center.x + half + hw, wh, center.z), new Vector3(_wallThickness, _wallHeight, size));
            BuildWall(root, "Wall_W", new Vector3(center.x - half - hw, wh, center.z), new Vector3(_wallThickness, _wallHeight, size));
        }

        private void BuildWall(GameObject parent, string name, Vector3 pos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent.transform);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<MeshRenderer>().material = _wallMat;
        }

        private Portal CreatePortal(GameObject parent, Vector3 pos, float size, Material mat = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Portal";
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size, 0.08f, size);
            Destroy(go.GetComponent<BoxCollider>());
            go.GetComponent<MeshRenderer>().material = mat ?? _portalMat;

            // 触发器（略大于视觉）
            var trigGo = new GameObject("PortalTrigger");
            trigGo.transform.SetParent(go.transform);
            trigGo.transform.localPosition = Vector3.zero;
            var trig = trigGo.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(1.5f, 2f, 1.5f);

            // Build 中触发器需要 Rigidbody 才能正常接收 CharacterController 触发
            var rb = trigGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var portal = trigGo.AddComponent<Portal>();
            return portal;
        }
    }
}
