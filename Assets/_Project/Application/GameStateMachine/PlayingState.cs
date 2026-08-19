using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Application
{
    /// <summary>
    /// 游戏进行中状态 —— 管理游戏世界构建与暂停检测。
    /// 暂停菜单等 UI 由 UI 协调器与 UI 层级栈负责，本状态不直接构建 UI。
    /// </summary>
    public class PlayingState : IGameState
    {
        private GameStateContext _ctx;
        private WorldBuilder _worldBuilder;

        public void Enter(GameStateContext ctx)
        {
            _ctx = ctx;

            // 确保有角色选择
            if (_ctx.SelectedClass == null)
                _ctx.SelectedClass = Roguelike.CharacterClasses.All[0];

            Time.timeScale = 1f;
            AudioListener.volume = PlayerPrefs.GetFloat("Settings_Volume", 1f);

            // 确保输入不被阻断（上次暂停可能残留阻断状态）
            Core.InputManager.ForceUnblock();

            if (ServiceLocator.TryGet<IInputService>(out var input))
                input.SetCursorLocked(true);

            // 进入进行中状态：先清空残留的菜单/选角全屏层，避免其残留阻塞游戏输入
            _ctx.UI?.ResetStack();

            // 清理可能残留的旧世界（重新开始/上一局），再构建新世界
            _ctx.ActiveWorld?.Destroy();
            _ctx.ActiveWorld = null;

            if (ServiceLocator.TryGet<IEventBus>(out var eb))
            {
                ServiceLocator.TryGet<Framework.AssetPipeline.IAssetProvider>(out var assets);
                _worldBuilder = new WorldBuilder(eb, assets);
                _worldBuilder.Build(_ctx.SelectedClass);
            }

            ClearMenuCameras();
        }

        public void Exit()
        {
            // 世界保留（不在此销毁）：暂存到上下文，供 GameOver 展示统计或后续销毁
            _ctx.ActiveWorld = _worldBuilder;
            _worldBuilder = null;
        }

        public void Update()
        {
            DebugSettings.CheckToggle();

            // 暂停输入检测：仅当没有覆盖层（暂停/背包等）打开时才打开暂停菜单
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (_ctx.UI != null && !_ctx.UI.IsOverlayOpen)
                    _ctx.UI.OpenPauseMenu();
            }
        }

        /// <summary>重新开始：销毁旧世界并进入新的 Playing 状态。</summary>
        public void Restart()
        {
            DestroyWorld();
            _ctx.IsRestarting = true;
            _ctx.StateMachine.SetState(new PlayingState());
        }

        /// <summary>返回主菜单：销毁世界并进入主菜单状态。</summary>
        public void ReturnToMenu()
        {
            DestroyWorld();
            _ctx.StateMachine.SetState(new MainMenuState());
        }

        /// <summary>销毁当前游戏世界（重新开始或返回菜单前调用）。</summary>
        public void DestroyWorld()
        {
            if (_worldBuilder != null)
            {
                _worldBuilder.Destroy();
                _worldBuilder = null;
            }
            _ctx.ActiveWorld = null;
        }

        private static void ClearMenuCameras()
        {
            var menuCam = GameObject.Find("MenuCamera");
            if (menuCam != null) { menuCam.tag = "Untagged"; Object.Destroy(menuCam); }
        }
    }
}
