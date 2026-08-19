using UnityEngine;
using UnityEngine.UI;
using FPSRougeLike.Core;
using FPSRougeLike.Character;
using FPSRougeLike.Enemy;
using FPSRougeLike.Level;
using FPSRougeLike.Roguelike;
using FPSRougeLike.UI;
using FPSRougeLike.Weapon;
using FPSRougeLike.Framework.AssetPipeline;
using FPSRougeLike.Framework.UI;

namespace FPSRougeLike.Application
{
    /// <summary>
    /// 游戏世界构建器 —— 负责创建/销毁游戏世界中的所有对象。
    /// 从原 GameLoopManager 提取 BuildGameWorld / DestroyGameWorld 逻辑。
    /// </summary>
    public class WorldBuilder
    {
        /// <summary>HUD 层：Floating、不吞输入、不暂停、Persistent（ClearAll 时保留，仅 Reset 时清除）。</summary>
        private static readonly UILayerDef HudLayerDef = new("hud", UIType.Floating, blockInput: false, pauseGame: false, persistent: true);

        public GameObject WorldRoot { get; private set; }
        public Transform Player { get; private set; }
        public RunManager RunManager { get; private set; }
        public GameObject HUDCanvas { get; private set; }
        public MapManager Map { get; private set; }
        public WaveManager WaveManager { get; private set; }

        private IEventBus _eventBus;
        private IAssetProvider _assets;
        private Roguelike.CharacterClasses.ClassDef _selectedClass;

        public WorldBuilder(IEventBus eventBus, IAssetProvider assets)
        {
            _eventBus = eventBus;
            _assets = assets;
        }

        /// <summary>构建完整的游戏世界。</summary>
        public void Build(Roguelike.CharacterClasses.ClassDef selectedClass)
        {
            _selectedClass = selectedClass;
            WorldRoot = new GameObject("[WorldRoot]");

            CreateLighting();

            // 地图系统
            Map = WorldRoot.AddComponent<MapManager>();
            Map.Init();
            Map.GenerateHub();

            // 敌人孵化器
            var spawnerGo = new GameObject("EnemySpawner");
            spawnerGo.transform.SetParent(WorldRoot.transform);
            var spawner = spawnerGo.AddComponent<EnemySpawner>();
            var enemyDef = ScriptableObject.CreateInstance<CharacterDefinition>();
            enemyDef.CharacterId = "drone"; enemyDef.DisplayName = "无人机";
            enemyDef.MaxHp = 40f; enemyDef.MoveSpeed = 3f;
            spawner.Setup(enemyDef, WorldRoot.transform);

            // 波次管理器
            var waveGo = new GameObject("WaveManager");
            waveGo.transform.SetParent(WorldRoot.transform);
            WaveManager = waveGo.AddComponent<WaveManager>();
            WaveManager.Init(Map, spawner);
            WaveManager.SetWorldRoot(WorldRoot.transform);

            // 玩家
            Player = CreatePlayer(Map.HubSpawnPoint);
            RunManager = CreateRunManager();
            HUDCanvas = CreateHUD();

            _eventBus?.Subscribe<ActorDeathEvent>(OnActorDeath);
        }

        /// <summary>销毁游戏世界，清理所有对象和事件订阅。</summary>
        public void Destroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<ActorDeathEvent>(OnActorDeath);

                // 清理旧 WaveManager 的残留订阅
                var oldWm = Object.FindObjectOfType<Level.WaveManager>();
                if (oldWm != null) Object.DestroyImmediate(oldWm.gameObject);
            }

            // 同步销毁整个世界：各面板/系统的 OnDestroy 立即执行并解除事件订阅，
            // 避免 Object.Destroy（延迟到帧末）期间残留引用（如 SkillSelectorUI 订阅）在后续事件中触发 MissingReferenceException。
            if (WorldRoot != null) { Object.DestroyImmediate(WorldRoot); WorldRoot = null; }
            HUDCanvas = null;
            Player = null;
            RunManager = null;
        }

        private void OnActorDeath(ActorDeathEvent evt)
        {
            if (evt.IsPlayer)
            {
                // 通知状态机切换到 GameOver
                var sm = Object.FindObjectOfType<GameStateMachine>();
                if (sm != null)
                    sm.SetState(new GameOverState());
            }
        }

        #region Internal Builders

        private void CreateLighting()
        {
            var lightGo = new GameObject("DirectionalLight");
            lightGo.transform.SetParent(WorldRoot.transform);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.4f, 0.5f, 0.7f);
        }

        private Transform CreatePlayer(Vector3 spawnPos)
        {
            var cls = _selectedClass;
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.SetParent(WorldRoot.transform);
            go.transform.position = spawnPos + Vector3.up * 2f;

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);
            var fps = go.AddComponent<FPSController>();
            fps.RawSensitivity = PlayerPrefs.GetFloat("Settings_Sensitivity", 0.15f);
            fps.RawWalkSpeed = PlayerPrefs.GetFloat("Settings_WalkSpeed", 4f);
            go.AddComponent<WeaponInventory>();
            var player = go.AddComponent<PlayerController>();

            var ab = go.AddComponent<AbilityManager>();
            ab.Setup(cls.OnAbility);

            player.Initialize(cls.CharDef);

            var inv = go.GetComponent<WeaponInventory>();
            if (inv != null)
            {
                var startWpnGo = new GameObject(cls.WeaponDef.DisplayName);
                var startWpn = startWpnGo.AddComponent<WeaponBase>();
                startWpn.Initialize(cls.WeaponDef, go);
                inv.AddWeapon(startWpn);
            }

            return go.transform;
        }

        private RunManager CreateRunManager()
        {
            var go = new GameObject("RunManager");
            go.transform.SetParent(WorldRoot.transform);
            var rm = go.AddComponent<RunManager>();
            rm.Init();
            return rm;
        }

        private GameObject CreateHUD()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("HUDCanvas");
            canvasGo.transform.SetParent(WorldRoot.transform);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            // 全屏闪屏
            var flashImg = UIBuilder.MakeImage(canvasGo, "DamageFlash",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
            flashImg.color = Color.clear;

            // 准星
            var crossTxt = UIBuilder.MakeHUDText(canvasGo, "Crosshair", "+", 40,
                new Color(1f, 1f, 1f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(60f, 60f));
            crossTxt.alignment = TextAnchor.MiddleCenter;

            // HP
            var hpTxt = UIBuilder.MakeHUDText(canvasGo, "HPText", "HP: -- / --", 28, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(380f, 36f), new Vector2(20f, -20f));

            // 武器名
            var wepTxt = UIBuilder.MakeHUDText(canvasGo, "WeaponText", "", 22, new Color(0.9f, 0.85f, 0.7f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(250f, 30f), new Vector2(-20f, -20f));

            // 弹药
            var ammoTxt = UIBuilder.MakeHUDText(canvasGo, "AmmoText", "-- / --", 32, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(250f, 40f), new Vector2(-30f, 30f));

            // 击杀
            var killTxt = UIBuilder.MakeHUDText(canvasGo, "KillText", "击杀: 0", 20, new Color(0.9f, 0.85f, 0.4f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(400f, 30f), new Vector2(0f, -10f));

            // 圆形受伤指示
            const int segs = 12;
            var dmgSegs = new Image[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * (360f / segs) * Mathf.Deg2Rad;
                float x = Mathf.Sin(a) * 80f, y = Mathf.Cos(a) * 80f;
                var seg = UIBuilder.MakeImage(canvasGo, $"DmgSeg_{i}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(10f, 16f), new Vector2(x, y));
                seg.color = Color.clear;
                seg.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0, 0, i * (360f / segs));
                dmgSegs[i] = seg;
            }

            var hudCtrl = canvasGo.AddComponent<HUDController>();
            hudCtrl.Setup(hpTxt, ammoTxt, wepTxt, killTxt, crossTxt, flashImg, dmgSegs);

            // HUD 调试开关（F1 切换显隐）
            canvasGo.AddComponent<HUDDebugController>();

            // HUD 入栈：Persistent、不吞输入、不暂停
            if (ServiceLocator.TryGet<UILayerStack>(out var stack))
                stack.Open(HudLayerDef, canvasGo);

            // 各面板独立 Canvas（WorldRoot 子物体，随世界销毁）
            var skillUI = CreatePanel<SkillSelectorUI>("SkillSelectorUI");
            skillUI.Init(RunManager, Player);

            var replaceUI = CreatePanel<WeaponReplaceUI>("WeaponReplaceUI");
            replaceUI.Init(Player.GetComponent<WeaponInventory>());

            var inventoryPanel = CreatePanel<InventoryPanel>("InventoryPanel");
            inventoryPanel.Init(Player.GetComponent<WeaponInventory>(), Player);

            return canvasGo;
        }

        /// <summary>创建一个挂有独立 Canvas 的面板根物体（初始隐藏，由 UI 层级栈控制显隐）。</summary>
        private T CreatePanel<T>(string name) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(WorldRoot.transform);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0; // 由栈重算
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();

            go.SetActive(false); // 初始隐藏，由栈控制显隐
            return go.AddComponent<T>();
        }

        #endregion
    }
}
