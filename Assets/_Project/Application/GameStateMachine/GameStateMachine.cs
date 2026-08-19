using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Framework.UI;

namespace FPSRougeLike.Application
{
    /// <summary>游戏状态变化事件（携带目标状态）。</summary>
    public struct StateChangedEvent
    {
        public GameState State;
    }

    /// <summary>
    /// 轻量级游戏状态调度器 —— 只负责状态切换和 Update 转发。
    /// 不包含任何具体的状态逻辑代码；暂停由 UI 层级栈事件驱动（见 OnPauseRequested/OnPauseReleased）。
    /// </summary>
    public class GameStateMachine : MonoBehaviour
    {
        public IGameState CurrentState { get; private set; }
        public GameStateContext Context { get; private set; }

        /// <summary>是否处于暂停（由 UI 栈的暂停计数事件驱动，仅影响时间与输入，不改变当前状态）。</summary>
        public bool IsPaused { get; private set; }

        /// <summary>初始化上下文（在 Bootstrap 中调用），并订阅暂停事件。</summary>
        public void Initialize(GameStateContext ctx)
        {
            Context = ctx;
            ctx.StateMachine = this;

            if (ctx.EventBus != null)
            {
                ctx.EventBus.Subscribe<PauseRequestedEvent>(OnPauseRequested);
                ctx.EventBus.Subscribe<PauseReleasedEvent>(OnPauseReleased);
            }
        }

        /// <summary>切换状态。先 Exit 旧状态，再 Enter 新状态，最后发布 StateChanged。</summary>
        public void SetState(IGameState nextState)
        {
            if (CurrentState != null)
                CurrentState.Exit();

            CurrentState = nextState;

            if (CurrentState != null)
                CurrentState.Enter(Context);

            Context?.EventBus?.Publish(new StateChangedEvent { State = State });
        }

        private void Update()
        {
            if (State == GameState.Playing)
            {
                if (ServiceLocator.TryGet<IInputService>(out var input))
                    ((InputService)input).Tick();
            }

            CurrentState?.Update();
        }

        private void OnPauseRequested(PauseRequestedEvent _)
        {
            IsPaused = true;
            Time.timeScale = 0f;
        }

        private void OnPauseReleased(PauseReleasedEvent _)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }

        /// <summary>当前游戏的高层状态枚举（供外部查询）。暂停是 Playing 的子状态，不改变此枚举。</summary>
        public GameState State
        {
            get
            {
                if (CurrentState is MainMenuState) return GameState.MainMenu;
                if (CurrentState is CharacterSelectState) return GameState.CharacterSelect;
                if (CurrentState is PlayingState) return GameState.Playing;
                if (CurrentState is GameOverState) return GameState.GameOver;
                return GameState.MainMenu;
            }
        }

        /// <summary>重新开始一局：销毁当前世界并进入新的 Playing 状态。</summary>
        public void RestartRun()
        {
            if (CurrentState is PlayingState ps)
            {
                ps.Restart();
                return;
            }

            Context.ActiveWorld?.Destroy();
            Context.ActiveWorld = null;
            Context.IsRestarting = true;
            SetState(new PlayingState());
        }

        /// <summary>返回主菜单：销毁当前世界并进入主菜单状态。</summary>
        public void ReturnToMainMenu()
        {
            if (CurrentState is PlayingState ps)
            {
                ps.ReturnToMenu();
                return;
            }

            Context.ActiveWorld?.Destroy();
            Context.ActiveWorld = null;
            SetState(new MainMenuState());
        }

        private void OnDestroy()
        {
            if (Context?.EventBus != null)
            {
                Context.EventBus.Unsubscribe<PauseRequestedEvent>(OnPauseRequested);
                Context.EventBus.Unsubscribe<PauseReleasedEvent>(OnPauseReleased);
            }
        }
    }

    /// <summary>游戏高层状态。</summary>
    public enum GameState { MainMenu, CharacterSelect, Playing, GameOver }
}
