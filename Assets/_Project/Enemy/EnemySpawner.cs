using UnityEngine;
using FPSRougeLike.Character;

namespace FPSRougeLike.Enemy
{
    /// <summary>
    /// 敌人孵化器 —— 波次生成模式。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private EnemyBase _enemyPrefab;
        [SerializeField] private CharacterDefinition _enemyDefinition;
        [SerializeField] private float _baseHp = 40f;

        private float _hpScale = 1f;
        private Transform _worldRoot;

        public void Setup(CharacterDefinition enemyDef, Transform worldRoot)
        {
            _enemyDefinition = enemyDef;
            _baseHp = enemyDef.MaxHp;
            _worldRoot = worldRoot;
        }

        /// <summary>根据波次调整敌人血量。</summary>
        public void SetupForWave(float hpScale)
        {
            _hpScale = hpScale;
        }

        /// <summary>在指定位置生成一个敌人。</summary>
        public void SpawnOneAt(Vector3 position)
        {
            EnemyBase enemy;
            if (_enemyPrefab != null)
            {
                enemy = Instantiate(_enemyPrefab, position, Quaternion.identity);
            }
            else
            {
                enemy = CreateEnemyFromCode(position);
            }

            // 波次血量加成
            var def = ScriptableObject.CreateInstance<CharacterDefinition>();
            def.CharacterId = _enemyDefinition.CharacterId;
            def.DisplayName = _enemyDefinition.DisplayName;
            def.MaxHp = Mathf.RoundToInt(_baseHp * _hpScale);
            def.MoveSpeed = _enemyDefinition.MoveSpeed * (1f + (_hpScale - 1f) * 0.3f);

            enemy.Initialize(def);
            enemy.gameObject.tag = "Enemy";
            if (_worldRoot != null) enemy.transform.SetParent(_worldRoot);
        }

        private EnemyBase CreateEnemyFromCode(Vector3 position)
        {
            var go = new GameObject("Enemy_Drone");
            go.transform.position = position;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            body.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(new Color(1f, 0.15f, 0.1f));

            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = "Eye";
            eye.transform.SetParent(go.transform);
            eye.transform.localPosition = new Vector3(0f, 1.3f, 0.55f);
            eye.transform.localScale = new Vector3(0.35f, 0.3f, 0.1f);
            eye.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(Color.yellow);

            var controller = go.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 1f, 0f);

            return go.AddComponent<EnemyBase>();
        }

        /// <summary>生成 BOSS（大型敌人）。</summary>
        public void SpawnBossAt(Vector3 position, int wave)
        {
            var go = new GameObject($"Boss_Wave{wave}");
            go.transform.position = position;

            // 巨大身体（紫色）
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BossBody";
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, 2f, 0f);
            body.transform.localScale = new Vector3(2f, 2f, 2f);
            body.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(new Color(0.7f, 0.1f, 0.8f));

            // 巨大独眼（红色）
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "BossEye";
            eye.transform.SetParent(go.transform);
            eye.transform.localPosition = new Vector3(0f, 2.5f, 1.2f);
            eye.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            eye.GetComponent<MeshRenderer>().material = Core.BuildSafeMaterial.MakeLit(Color.red);
            Destroy(eye.GetComponent<Collider>());

            var controller = go.AddComponent<CharacterController>();
            controller.height = 4f;
            controller.radius = 1f;
            controller.center = new Vector3(0f, 2f, 0f);

            var enemy = go.AddComponent<EnemyBase>();
            enemy.gameObject.tag = "Enemy";

            // BOSS 属性：高血量，高攻击
            var def = ScriptableObject.CreateInstance<Character.CharacterDefinition>();
            def.CharacterId = "boss"; def.DisplayName = $"BOSS Lv.{wave}";
            def.MaxHp = 200f + wave * 80f;
            def.MoveSpeed = 2.5f;
            enemy.ScoreValue = 50;
            enemy.Initialize(def);

            if (_worldRoot != null) go.transform.SetParent(_worldRoot);
        }
    }
}
