using UnityEngine;
using UnityEngine.UI;
using FPSRougeLike.Core;
using FPSRougeLike.Framework.UI;

namespace FPSRougeLike.Application
{
    /// <summary>
    /// 集中式 UI 协调器 —— 订阅 StateChanged，映射「游戏状态 → 开关哪些面板」，
    /// 并统一管理暂停菜单与光标状态。所有全屏/菜单面板都由它构建，状态类不再自建 UI。
    /// </summary>
    public class UICoordinator : MonoBehaviour
    {
        private static readonly UILayerDef DefMainMenu = new("mainmenu", UIType.Fullscreen, blockInput: true, pauseGame: false, persistent: false);
        private static readonly UILayerDef DefCharSelect = new("charselect", UIType.Fullscreen, blockInput: true, pauseGame: false, persistent: false);
        private static readonly UILayerDef DefPause = new("pausemenu", UIType.Fullscreen, blockInput: true, pauseGame: true, persistent: false);
        private static readonly UILayerDef DefGameOver = new("gameover", UIType.Fullscreen, blockInput: true, pauseGame: false, persistent: false);

        private UILayerStack _stack;
        private GameStateMachine _stateMachine;
        private GameStateContext _ctx;

        private Canvas _menuCanvas;   // 状态驱动的全屏菜单画布（主菜单/选角/结束）
        private Canvas _pauseCanvas;  // 暂停菜单画布（进行中按 Esc 打开）

        /// <summary>是否已有覆盖层（暂停/背包/技能选择等）打开 —— 供 PlayingState 判断是否再次打开暂停菜单。</summary>
        public bool IsOverlayOpen => _stack != null && _stack.IsInputBlocked;

        public void Initialize(GameStateMachine stateMachine, GameStateContext ctx)
        {
            _stateMachine = stateMachine;
            _ctx = ctx;
            ServiceLocator.TryGet<UILayerStack>(out _stack);

            if (ctx.EventBus != null)
                ctx.EventBus.Subscribe<StateChangedEvent>(OnStateChanged);
        }

        private void OnDestroy()
        {
            if (_ctx?.EventBus != null)
                _ctx.EventBus.Unsubscribe<StateChangedEvent>(OnStateChanged);
        }

        private void Update()
        {
            // 光标：仅在进行中且无阻断层时锁定
            if (_stateMachine == null || _stack == null) return;
            bool wantLocked = _stateMachine.State == GameState.Playing && !_stack.IsInputBlocked;
            if (ServiceLocator.TryGet<IInputService>(out var input) && input.IsCursorLocked != wantLocked)
                input.SetCursorLocked(wantLocked);
        }

        private void OnStateChanged(StateChangedEvent evt)
        {
            switch (evt.State)
            {
                case GameState.MainMenu:
                    DestroyMenuCanvas();
                    _stack.ClearAll();
                    Time.timeScale = 0f;
                    _menuCanvas = BuildMainMenu();
                    _stack.Open(DefMainMenu, _menuCanvas.gameObject);
                    break;

                case GameState.CharacterSelect:
                    DestroyMenuCanvas();
                    _stack.ClearAll();
                    Time.timeScale = 0f;
                    _menuCanvas = BuildCharacterSelect();
                    _stack.Open(DefCharSelect, _menuCanvas.gameObject);
                    break;

                case GameState.Playing:
                    DestroyMenuCanvas();
                    Time.timeScale = 1f;
                    _stack.ClearAll(); // 清到 HUD
                    break;

                case GameState.GameOver:
                    DestroyMenuCanvas();
                    _stack.ClearAll();
                    Time.timeScale = 0f;
                    _menuCanvas = BuildGameOver();
                    _stack.Open(DefGameOver, _menuCanvas.gameObject);
                    break;
            }
        }

        /// <summary>打开暂停菜单（由 PlayingState 检测到 Escape 时调用）。</summary>
        public void OpenPauseMenu()
        {
            DestroyPauseCanvas();
            _pauseCanvas = BuildPauseMenu();
            _stack.Open(DefPause, _pauseCanvas.gameObject);
        }

        /// <summary>清空 UI 栈（进入进行中状态前，清除残留的主菜单/选角等全屏层，避免其阻塞输入）。</summary>
        public void ResetStack()
        {
            _stack?.Reset();
        }

        private void RestartRun()
        {
            _stack.Reset();
            DestroyPauseCanvas();
            DestroyMenuCanvas();
            _stateMachine.RestartRun();
        }

        private void ReturnToMenu()
        {
            _stack.Reset();
            DestroyPauseCanvas();
            DestroyMenuCanvas();
            _stateMachine.ReturnToMainMenu();
        }

        private void DestroyMenuCanvas()
        {
            if (_menuCanvas != null) { Object.Destroy(_menuCanvas.gameObject); _menuCanvas = null; }
        }

        private void DestroyPauseCanvas()
        {
            if (_pauseCanvas != null) { Object.Destroy(_pauseCanvas.gameObject); _pauseCanvas = null; }
        }

        #region Panel Builders

        private Canvas BuildMainMenu()
        {
            var canvas = UIBuilder.CreateOverlayCanvas("MainMenuCanvas", 0);
            BuildMainMenuPanel(canvas);
            return canvas;
        }

        private void BuildMainMenuPanel(Canvas canvas)
        {
            var panel = NewPanel(canvas.transform, "MainMenuPanel", new Color(0.05f, 0.05f, 0.1f, 1f));
            UIBuilder.MakeText(panel, "FPS Roguelike", 56, new Color(1f, 0.85f, 0.2f), new Vector2(0.5f, 0.75f));

            UIBuilder.MakeButton(panel, "开始游戏", new Vector2(0.5f, 0.50f),
                () => _ctx.StateMachine.SetState(new CharacterSelectState()));

            UIBuilder.MakeButton(panel, "设置", new Vector2(0.5f, 0.36f),
                () => { ClearChildren(canvas.transform); BuildSettings(canvas.transform, () => { ClearChildren(canvas.transform); BuildMainMenuPanel(canvas); }, "返回主菜单"); });

            UIBuilder.MakeButton(panel, "退出游戏", new Vector2(0.5f, 0.22f),
                () => {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    UnityEngine.Application.Quit();
#endif
                });
        }

        private Canvas BuildCharacterSelect()
        {
            var canvas = UIBuilder.CreateOverlayCanvas("CharSelectCanvas", 0);
            var panel = NewPanel(canvas.transform, "CharSelectPanel", new Color(0.05f, 0.05f, 0.1f, 1f));

            UIBuilder.MakeText(panel, "选择角色", 40, new Color(1f, 0.85f, 0.2f), new Vector2(0.5f, 0.80f));

            var classes = Roguelike.CharacterClasses.All;
            float[] xPos = { 0.25f, 0.5f, 0.75f };
            var font = UIBuilder.GetFont();

            for (int i = 0; i < classes.Length; i++)
            {
                int idx = i;
                var c = classes[i];

                var card = new GameObject($"Card_{c.Id}");
                card.transform.SetParent(panel.transform, false);
                var cardImg = card.AddComponent<Image>();
                cardImg.color = new Color(0.12f, 0.12f, 0.18f, 1f);
                var crt = card.GetComponent<RectTransform>();
                crt.anchorMin = crt.anchorMax = new Vector2(xPos[i], 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(280f, 350f);

                UIBuilder.MakeText(card, c.Name, 28, Color.white, new Vector2(0.5f, 0.85f));

                var descGo = new GameObject("Desc");
                descGo.transform.SetParent(card.transform, false);
                var descTxt = descGo.AddComponent<Text>();
                descTxt.text = c.Description;
                descTxt.font = font; descTxt.fontSize = 16;
                descTxt.color = new Color(0.7f, 0.7f, 0.7f);
                descTxt.alignment = TextAnchor.MiddleCenter;
                var drt = descGo.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.05f, 0.2f); drt.anchorMax = new Vector2(0.95f, 0.8f);
                drt.sizeDelta = Vector2.zero;

                var btn = card.AddComponent<Button>();
                btn.targetGraphic = cardImg;
                btn.onClick.AddListener(() => {
                    _ctx.SelectedClass = classes[idx];
                    _ctx.StateMachine.SetState(new PlayingState());
                });
            }

            UIBuilder.MakeButton(panel, "返回", new Vector2(0.5f, 0.12f),
                () => _ctx.StateMachine.SetState(new MainMenuState()));

            return canvas;
        }

        private Canvas BuildPauseMenu()
        {
            var canvas = UIBuilder.CreateOverlayCanvas("PauseCanvas", 0);
            BuildPausePanel(canvas);
            return canvas;
        }

        private void BuildPausePanel(Canvas canvas)
        {
            var panel = NewPanel(canvas.transform, "PausePanel", new Color(0f, 0f, 0f, 0.7f));
            UIBuilder.MakeText(panel, "游戏暂停", 48, Color.white, new Vector2(0.5f, 0.78f));

            UIBuilder.MakeButton(panel, "继续游戏", new Vector2(0.5f, 0.62f),
                () => { _stack.Close(DefPause.Id); DestroyPauseCanvas(); });

            UIBuilder.MakeButton(panel, "详细信息", new Vector2(0.5f, 0.48f),
                () => {
                    var ip = Object.FindObjectOfType<UI.InventoryPanel>(true);
                    if (ip != null) ip.Show();
                });

            UIBuilder.MakeButton(panel, "设置", new Vector2(0.5f, 0.34f),
                () => { ClearChildren(canvas.transform); BuildSettings(canvas.transform, () => { ClearChildren(canvas.transform); BuildPausePanel(canvas); }, "返回游戏"); });

            UIBuilder.MakeButton(panel, "重新开始", new Vector2(0.5f, 0.20f),
                () => RestartRun());

            UIBuilder.MakeButton(panel, "返回主菜单", new Vector2(0.5f, 0.06f),
                () => ReturnToMenu());
        }

        private Canvas BuildGameOver()
        {
            var canvas = UIBuilder.CreateOverlayCanvas("GameOverCanvas", 0);
            var panel = NewPanel(canvas.transform, "GameOverPanel", new Color(0f, 0f, 0f, 0.9f));

            UIBuilder.MakeText(panel, "GAME OVER", 60, Color.red, new Vector2(0.5f, 0.65f));

            var rm = Object.FindObjectOfType<Roguelike.RunManager>();
            string stats = rm != null ? $"击杀: {rm.TotalKills} | 强化次数: {rm.ChoicesMade}" : "";
            UIBuilder.MakeText(panel, stats, 28, new Color(0.8f, 0.8f, 0.8f), new Vector2(0.5f, 0.50f));

            UIBuilder.MakeButton(panel, "重新开始", new Vector2(0.5f, 0.35f), () => RestartRun());
            UIBuilder.MakeButton(panel, "返回主菜单", new Vector2(0.5f, 0.22f), () => ReturnToMenu());

            return canvas;
        }

        private void BuildSettings(Transform parent, System.Action onBack, string backLabel)
        {
            var panel = NewPanel(parent, "SettingsPanel", new Color(0.05f, 0.05f, 0.1f, 1f));

            UIBuilder.MakeText(panel, "游戏设置", 40, new Color(1f, 0.85f, 0.2f), new Vector2(0.5f, 0.80f));

            float sens = PlayerPrefs.GetFloat("Settings_Sensitivity", 0.15f);
            float speed = PlayerPrefs.GetFloat("Settings_WalkSpeed", 4f);
            float vol = PlayerPrefs.GetFloat("Settings_Volume", 1f);

            UIBuilder.MakeSlider(panel, "鼠标灵敏度", sens, 0.03f, 0.5f, new Vector2(0.5f, 0.60f), v => {
                PlayerPrefs.SetFloat("Settings_Sensitivity", v);
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) player.GetComponent<Character.FPSController>().RawSensitivity = v;
            });

            UIBuilder.MakeSlider(panel, "移动速度", speed, 2f, 10f, new Vector2(0.5f, 0.46f), v => {
                PlayerPrefs.SetFloat("Settings_WalkSpeed", v);
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) player.GetComponent<Character.FPSController>().RawWalkSpeed = v;
            });

            UIBuilder.MakeSlider(panel, "音量", vol, 0f, 1f, new Vector2(0.5f, 0.32f), v => {
                PlayerPrefs.SetFloat("Settings_Volume", v);
                AudioListener.volume = v;
            });

            UIBuilder.MakeButton(panel, backLabel, new Vector2(0.5f, 0.15f), () => onBack?.Invoke());
        }

        #endregion

        #region Helpers

        private static GameObject NewPanel(Transform parent, string name, Color color)
        {
            var panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            var rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            panel.AddComponent<Image>().color = color;
            return panel;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);
        }

        #endregion
    }
}
