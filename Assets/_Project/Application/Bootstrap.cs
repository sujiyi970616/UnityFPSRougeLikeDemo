using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Framework.AssetPipeline;
using FPSRougeLike.Framework.UI;

namespace FPSRougeLike.Application
{
    /// <summary>
    /// 程序入口 —— 注册所有服务、创建 GameStateMachine 并启动游戏流程。
    /// 挂载到 Main 场景的 Bootstrap GameObject 上（替代原 GameLoopManager）。
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        [Header("Asset Provider")]
        [SerializeField] private bool _useAddressables;

        private GameStateMachine _stateMachine;

        private void Awake()
        {
            RegisterCoreServices();
            RegisterFrameworkServices();
        }

        private void Start()
        {
            // 确保 EventSystem 存在
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // 确保主菜单相机存在
            if (Camera.main == null)
            {
                var camGo = new GameObject("MenuCamera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.1f);
            }

            // 初始化所有惰性 Singleton
            ServiceLocator.Initialize();

            // 验证服务注册完整性
            if (UnityEngine.Application.isEditor)
            {
                var errors = ServiceLocator.Validate();
                if (errors.Count > 0)
                    Debug.LogWarning($"[Bootstrap] {errors.Count} service registration issue(s) detected.");
            }

            // 创建状态机并启动 → 主菜单
            _stateMachine = gameObject.AddComponent<GameStateMachine>();

            var ctx = new GameStateContext
            {
                EventBus = ServiceLocator.TryGet<IEventBus>(out var eb) ? eb : null,
                Input = ServiceLocator.TryGet<IInputService>(out var inp) ? inp : null,
                Assets = ServiceLocator.TryGet<IAssetProvider>(out var ap) ? ap : null,
            };
            _stateMachine.Initialize(ctx);

            // 创建 UI 协调器（订阅 StateChanged，映射状态 → 面板）
            var uiCoordinator = gameObject.AddComponent<UICoordinator>();
            uiCoordinator.Initialize(_stateMachine, ctx);
            ctx.UI = uiCoordinator;

            _stateMachine.SetState(new MainMenuState());

            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            ServiceLocator.Shutdown();
        }

        private void RegisterCoreServices()
        {
            if (!ServiceLocator.TryGet<IEventBus>(out _))
                ServiceLocator.Register<IEventBus>(new EventBus());

            if (!ServiceLocator.TryGet<IInputService>(out _))
            {
                var inputGo = new GameObject("[InputService]");
                DontDestroyOnLoad(inputGo);
                var inputService = inputGo.AddComponent<InputService>();
                ServiceLocator.Register<IInputService>(inputService);
            }
        }

        private void RegisterFrameworkServices()
        {
            if (!ServiceLocator.TryGet<IAssetProvider>(out _))
            {
                IAssetProvider provider = _useAddressables
                    ? new CompositeAssetProvider()
                    : new CodeGenAssetProvider();
                ServiceLocator.Register<IAssetProvider>(provider);
            }

            if (!ServiceLocator.TryGet<UILayerStack>(out _))
            {
                ServiceLocator.TryGet<IEventBus>(out var eventBus);
                ServiceLocator.Register<UILayerStack>(new UILayerStack(eventBus));
            }
        }
    }
}
