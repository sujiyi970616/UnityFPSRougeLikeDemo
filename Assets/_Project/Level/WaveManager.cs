using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Roguelike;
using FPSRougeLike.Weapon;

namespace FPSRougeLike.Level
{
    /// <summary>
    /// 波次管理器 —— 控制每波敌人数和难度递增。
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        [SerializeField] private int _baseEnemies = 4;    // 第一波敌人数
        [SerializeField] private int _enemiesPerWave = 2; // 每波增加
        [SerializeField] private float _spawnInterval = 0.8f; // 生成间隔

        private int _currentWave;
        private int _enemiesToSpawn;
        private int _enemiesSpawned;
        private int _enemiesKilled;
        private float _spawnTimer;
        private bool _waveActive;
        private MapManager _map;
        private Enemy.EnemySpawner _spawner;
        private IEventBus _eventBus;

        public int CurrentWave => _currentWave;
        public int EnemiesKilledThisWave => _enemiesKilled;
        public int EnemiesRemaining => _enemiesToSpawn - _enemiesKilled;
        public bool IsWaveCleared => _waveActive && _enemiesKilled >= _enemiesToSpawn;
        public bool IsBossWave => _currentWave > 0 && _currentWave % 3 == 0;

        private void SpawnDrop(Vector3 pos)
        {
            var type = Random.value < 0.5f ? PickupType.Health : PickupType.Ammo;
            var go = new GameObject(type == PickupType.Health ? "HealthDrop" : "AmmoDrop");
            go.transform.position = pos + Vector3.up * 0.3f;
            if (_worldRoot != null) go.transform.SetParent(_worldRoot);
            go.AddComponent<PickupItem>().Init(type);
        }

        private void SpawnWeaponDrop(Vector3 pos)
        {
            var def = Weapon.WeaponPickup.GenerateRandom(_currentWave);
            var go = new GameObject("WeaponPickup");
            go.transform.position = pos + Vector3.up * 0.5f;
            if (_worldRoot != null) go.transform.SetParent(_worldRoot);
            go.AddComponent<Weapon.WeaponPickup>().Init(def);
            Debug.Log($"[WaveManager] Weapon dropped: {def.DisplayName}");
        }

        private Transform _worldRoot;
        public void SetWorldRoot(Transform root) { _worldRoot = root; }

        public void Init(MapManager map, Enemy.EnemySpawner spawner)
        {
            _map = map;
            _spawner = spawner;
            ServiceLocator.TryGet<IEventBus>(out _eventBus);
            if (_eventBus != null)
                _eventBus.Subscribe<ActorDeathEvent>(OnActorDeath);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<ActorDeathEvent>(OnActorDeath);
        }

        /// <summary>开始新一波。</summary>
        public void StartWave()
        {
            _currentWave++;
            _waveActive = true;
            _enemiesSpawned = 0;
            _enemiesKilled = 0;
            _spawnTimer = 0f;

            if (IsBossWave)
            {
                _enemiesToSpawn = 1; // BOSS 波只有一个 BOSS
                Debug.Log($"[WaveManager] BOSS Wave {_currentWave}!");
            }
            else
            {
                _enemiesToSpawn = _baseEnemies + (_currentWave - 1) * _enemiesPerWave;
                float hpScale = 1f + (_currentWave - 1) * 0.3f;
                _spawner.SetupForWave(hpScale);
                Debug.Log($"[WaveManager] Wave {_currentWave} start! Enemies: {_enemiesToSpawn}, HP scale: {hpScale:F1}");
            }
        }

        private void Update()
        {
            if (!_waveActive) return;

            // 分批生成敌人（BOSS 波只生成一个 BOSS）
            if (_enemiesSpawned < _enemiesToSpawn)
            {
                _spawnTimer += Time.deltaTime;
                float interval = IsBossWave ? 1.5f : _spawnInterval;
                if (_spawnTimer >= interval)
                {
                    _spawnTimer = 0f;

                    if (IsBossWave)
                    {
                        _spawner.SpawnBossAt(_map.GetCombatSpawnPos(), _currentWave);
                    }
                    else
                    {
                        _spawner.SpawnOneAt(_map.GetCombatSpawnPos());
                    }
                    _enemiesSpawned++;
                    _map.NotifyEnemySpawned();
                }
            }
        }

        private void OnActorDeath(ActorDeathEvent evt)
        {
            if (!_waveActive || evt.IsPlayer) return;
            _enemiesKilled++;
            _map.NotifyEnemyKilled();

            // 30% 概率掉落
            if (Random.value < 0.3f)
            {
                var dropPos = evt.Victim != null ? evt.Victim.transform.position : Vector3.zero;
                SpawnDrop(dropPos);
            }

            // 波次清场 → 触发技能选择（BOSS 波必出史诗+）
            if (IsWaveCleared && _eventBus != null)
            {
                _map.ActivatePortal();

                var pool = new Roguelike.SkillPool();
                pool.Init();
                var minRarity = IsBossWave ? Rarity.Epic : Rarity.Common;
                var choices = pool.RollChoices(3, minRarity);
                _eventBus.Publish(new Roguelike.SkillChoiceEvent { Choices = choices });

                if (IsBossWave && evt.Victim != null)
                {
                    SpawnWeaponDrop(evt.Victim.transform.position);
                }
            }
        }
    }
}
