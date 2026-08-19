namespace FPSRougeLike.Application
{
    /// <summary>
    /// 游戏状态接口 —— 每个游戏状态（主菜单/角色选择/游戏中/游戏结束）实现此接口。
    /// 状态只负责游戏流程逻辑；UI 显示、Time.timeScale 与光标状态由 UI 层级栈与 UI 协调器负责。
    /// </summary>
    public interface IGameState
    {
        /// <summary>进入状态时调用一次。初始化游戏流程（如构建世界、订阅事件）。</summary>
        void Enter(GameStateContext ctx);

        /// <summary>离开状态时调用一次。清理游戏流程状态、取消订阅。</summary>
        void Exit();

        /// <summary>每帧由 GameStateMachine 调用（仅在当前激活状态下执行）。</summary>
        void Update();
    }

    /// <summary>
    /// 状态上下文 —— 在状态间共享的数据和服务引用。
    /// 由 GameStateMachine 持有，传递给每个状态。
    /// </summary>
    public class GameStateContext
    {
        public GameStateMachine StateMachine;
        public UICoordinator UI;
        public Core.IEventBus EventBus;
        public Core.IInputService Input;
        public Framework.AssetPipeline.IAssetProvider Assets;
        public Roguelike.CharacterClasses.ClassDef SelectedClass;
        public int CurrentWave;
        public bool IsRestarting;

        /// <summary>离开游戏进行中状态时暂存的世界，供重新开始/返回菜单时销毁。</summary>
        public WorldBuilder ActiveWorld;
    }
}
