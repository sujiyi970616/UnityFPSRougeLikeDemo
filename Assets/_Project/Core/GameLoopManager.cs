// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.InputSystem;
// using FPSRougeLike.Character;
// using FPSRougeLike.Enemy;
// using FPSRougeLike.Roguelike;
// using FPSRougeLike.UI;
// using FPSRougeLike.Weapon;
// using Image = UnityEngine.UI.Image;
// using Text = UnityEngine.UI.Text;
// using Button = UnityEngine.UI.Button;
// using CanvasScaler = UnityEngine.UI.CanvasScaler;
// using GraphicRaycaster = UnityEngine.UI.GraphicRaycaster;

// namespace FPSRougeLike.Core
// {
//     public enum GameState { MainMenu, Playing, GameOver }

//     /// <summary>
//     /// 游戏主循环控制器 —— 状态机管理全部游戏流程。
//     /// 挂载到 Main 场景的 GameManager GameObject 上。
//     /// </summary>
//     public class GameLoopManager : MonoBehaviour
//     {
//         public GameState State { get; private set; } = GameState.MainMenu;

//         // 动态生成的根对象
//         private GameObject _worldRoot;
//         private GameObject _hudCanvas;
//         private Transform _player;
//         private RunManager _runManager;
//         private Level.MapManager _map;
//         private Level.WaveManager _waveManager;

//         // UI 面板
//         private GameObject _menuPanel;
//         private GameObject _gameOverPanel;

//         private Font _font;

//         private void Awake()
//         {
//             _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

//             if (!ServiceLocator.TryGet<IEventBus>(out _))
//             {
//                 ServiceLocator.Register<IEventBus>(new EventBus());
//                 var inputGo = new GameObject("[InputService]");
//                 DontDestroyOnLoad(inputGo);
//                 ServiceLocator.Register<IInputService>(inputGo.AddComponent<InputService>());
//             }
//         }

//         private void Start()
//         {
//             // 确保 EventSystem 存在
//             if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
//             {
//                 var es = new GameObject("EventSystem");
//                 es.AddComponent<UnityEngine.EventSystems.EventSystem>();
//                 es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
//             }

//             EnsureMenuCamera();
//             ShowMainMenu();
//         }

//         private void Update()
//         {
//             DebugSettings.CheckToggle();

//             if (State == GameState.Playing)
//             {
//                 if (ServiceLocator.TryGet<IInputService>(out var input))
//                     ((InputService)input).Tick();
//                 CheckPauseInput();
//             }
//         }

//         private bool _paused;
//         private GameObject _pausePanel;

//         private void CheckPauseInput()
//         {
//             if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame != true)
//                 return;

//             // 详情面板打开时，不响应 ESC（由 InventoryPanel 自己处理）
//             var ip = FindObjectOfType<UI.InventoryPanel>();
//             if (ip != null && ip.IsShowing) return;

//             if (_paused) ResumeGame();
//             else PauseGame();
//         }

//         private void PauseGame()
//         {
//             if (_paused) return;
//             _paused = true;
//             Time.timeScale = 0f;
//             UI.UIManager.Open();
//             if (ServiceLocator.TryGet<IInputService>(out var input))
//                 input.SetCursorLocked(false);
//             ShowPausePanel();
//         }

//         public void ShowPausePanel()
//         {
//             if (_pausePanel != null) Destroy(_pausePanel);
//             _pausePanel = new GameObject("PausePanel");
//             _pausePanel.transform.SetParent(CreateOverlayCanvas().transform, false);
//             var rt = _pausePanel.AddComponent<RectTransform>();
//             rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
//             rt.sizeDelta = Vector2.zero;
//             _pausePanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

//             MakeMenuText(_pausePanel, "游戏暂停", 48, Color.white, new Vector2(0.5f, 0.78f));
//             MakeMenuButton(_pausePanel, "继续游戏",   new Vector2(0.5f, 0.62f), () => {
//                 Debug.Log("[Pause] Resume clicked, timeScale=" + Time.timeScale);
//                 ResumeGame();
//             });
//             MakeMenuButton(_pausePanel, "详细信息",   new Vector2(0.5f, 0.48f), () => ShowInventoryPanel());
//             MakeMenuButton(_pausePanel, "设置",       new Vector2(0.5f, 0.34f), () => ShowSettings(fromPause: true));
//             MakeMenuButton(_pausePanel, "重新开始",   new Vector2(0.5f, 0.20f), () => { ResumeGame(restart: true); });
//             MakeMenuButton(_pausePanel, "返回主菜单", new Vector2(0.5f, 0.06f), () => { ResumeGame(toMenu: true); });
//         }

//         private void ShowInventoryPanel()
//         {
//             if (_pausePanel != null) { Destroy(_pausePanel); _pausePanel = null; }
//             var ip = FindObjectOfType<UI.InventoryPanel>();
//             if (ip != null) ip.Show();
//         }

//         private void ResumeGame(bool restart = false, bool toMenu = false)
//         {
//             _paused = false;
//             // 强制解除所有 UI 阻断
//             Core.InputManager.ForceUnblock();
//             Time.timeScale = 1f;
//             if (_pausePanel != null) { Destroy(_pausePanel); _pausePanel = null; }
//             Cursor.lockState = CursorLockMode.Locked;
//             Cursor.visible = false;
//             if (ServiceLocator.TryGet<IInputService>(out var input))
//                 input.SetCursorLocked(true);

//             if (restart) Restart();
//             else if (toMenu) ReturnToMenu();
//         }

//         #region State Transitions

//         private Roguelike.CharacterClasses.ClassDef _selectedClass;

//         private void ShowCharacterSelect()
//         {
//             HideAllPanels();

//             var panel = new GameObject("CharSelectPanel");
//             panel.transform.SetParent(CreateOverlayCanvas().transform, false);
//             var rt = panel.AddComponent<RectTransform>();
//             rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
//             rt.sizeDelta = Vector2.zero;
//             var bg = panel.AddComponent<Image>();
//             bg.color = new Color(0.05f, 0.05f, 0.1f, 1f);
//             _menuPanel = panel; // 复用 HideAllPanels 清理

//             // 标题
//             MakeMenuText(panel, "选择角色", 40, new Color(1f, 0.85f, 0.2f),
//                 new Vector2(0.5f, 0.80f));

//             var classes = Roguelike.CharacterClasses.All;
//             float[] xPos = { 0.25f, 0.5f, 0.75f };
//             for (int i = 0; i < classes.Length; i++)
//             {
//                 int idx = i;
//                 var c = classes[i];

//                 // 角色卡片
//                 var card = new GameObject($"Card_{c.Id}");
//                 card.transform.SetParent(panel.transform, false);
//                 var cardImg = card.AddComponent<Image>();
//                 cardImg.color = new Color(0.12f, 0.12f, 0.18f, 1f);
//                 var crt = card.GetComponent<RectTransform>();
//                 crt.anchorMin = crt.anchorMax = new Vector2(xPos[i], 0.5f);
//                 crt.pivot = new Vector2(0.5f, 0.5f);
//                 crt.sizeDelta = new Vector2(280f, 350f);

//                 // 角色名
//                 MakeMenuText(card, c.Name, 28, Color.white, new Vector2(0.5f, 0.85f));

//                 // 描述
//                 var descGo = new GameObject("Desc");
//                 descGo.transform.SetParent(card.transform, false);
//                 var descTxt = descGo.AddComponent<Text>();
//                 descTxt.text = c.Description;
//                 descTxt.font = _font; descTxt.fontSize = 16;
//                 descTxt.color = new Color(0.7f, 0.7f, 0.7f);
//                 descTxt.alignment = TextAnchor.MiddleCenter;
//                 var drt = descGo.GetComponent<RectTransform>();
//                 drt.anchorMin = new Vector2(0.05f, 0.2f); drt.anchorMax = new Vector2(0.95f, 0.8f);
//                 drt.sizeDelta = Vector2.zero;

//                 // 选择按钮
//                 var btn = card.AddComponent<Button>();
//                 btn.targetGraphic = cardImg;
//                 btn.onClick.AddListener(() => {
//                     _selectedClass = classes[idx];
//                     Destroy(panel); _menuPanel = null;
//                     StartGame();
//                 });
//             }

//             // 返回按钮
//             MakeMenuButton(panel, "返回", new Vector2(0.5f, 0.12f), () => {
//                 Destroy(panel);
//                 ShowMainMenu();
//             });
//         }

//         public void StartGame()
//         {
//             if (_selectedClass == null)
//                 _selectedClass = Roguelike.CharacterClasses.All[0]; // 默认突击兵
//             ClearAllMenuCanvases();
//             HideAllPanels();
//             Time.timeScale = 1f;
//             AudioListener.volume = PlayerPrefs.GetFloat("Settings_Volume", 1f);
//             if (ServiceLocator.TryGet<IInputService>(out var inp))
//                 inp.SetCursorLocked(true);
//             State = GameState.Playing;
//             BuildGameWorld();
//         }

//         public void GameOver()
//         {
//             Time.timeScale = 0f;
//             UI.UIManager.Open();
//             Cursor.lockState = CursorLockMode.None;
//             Cursor.visible = true;
//             State = GameState.GameOver;
//             if (_hudCanvas != null) _hudCanvas.SetActive(false);
//             ShowGameOverPanel();
//         }

//         public void Restart()
//         {
//             UI.UIManager.Close();
//             Time.timeScale = 1f;
//             if (ServiceLocator.TryGet<IInputService>(out var input))
//                 input.SetCursorLocked(true);
//             HideAllPanels();
//             DestroyGameWorld();
//             State = GameState.Playing;
//             BuildGameWorld();
//         }

//         public void ReturnToMenu()
//         {
//             HideAllPanels();
//             DestroyGameWorld();
//             Core.InputManager.ForceUnblock();
//             EnsureMenuCamera();
//             State = GameState.MainMenu;
//             ShowMainMenu();
//         }

//         private void EnsureMenuCamera()
//         {
//             if (Camera.main == null)
//             {
//                 var camGo = new GameObject("MenuCamera");
//                 camGo.tag = "MainCamera";
//                 var cam = camGo.AddComponent<Camera>();
//                 cam.clearFlags = CameraClearFlags.SolidColor;
//                 cam.backgroundColor = new Color(0.05f, 0.05f, 0.1f);
//             }
//         }

//         public void QuitGame()
//         {
// #if UNITY_EDITOR
//             UnityEditor.EditorApplication.isPlaying = false;
// #else
//             Application.Quit();
// #endif
//         }

//         #endregion

//         #region Main Menu

//         private void ShowMainMenu()
//         {
//             Time.timeScale = 0f;
//             Cursor.lockState = CursorLockMode.None;
//             Cursor.visible = true;

//             _menuPanel = new GameObject("MainMenuPanel");
//             _menuPanel.transform.SetParent(CreateOverlayCanvas().transform, false);
//             var rt = _menuPanel.AddComponent<RectTransform>();
//             rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
//             rt.sizeDelta = Vector2.zero;
//             var bg = _menuPanel.AddComponent<UnityEngine.UI.Image>();
//             bg.color = new Color(0.05f, 0.05f, 0.1f, 1f);

//             // 标题
//             MakeMenuText(_menuPanel, "FPS Roguelike", 56, new Color(1f, 0.85f, 0.2f),
//                 new Vector2(0.5f, 0.75f));

//             // 按钮
//             var startBtn = MakeMenuButton(_menuPanel, "开始游戏", new Vector2(0.5f, 0.50f), () => ShowCharacterSelect());
//             MakeMenuButton(_menuPanel, "设置",      new Vector2(0.5f, 0.36f), () => ShowSettings());
//             MakeMenuButton(_menuPanel, "退出游戏", new Vector2(0.5f, 0.22f), () => QuitGame());
//         }

//         #endregion

//         #region Settings

//         private void ShowSettings(bool fromPause = false)
//         {
//             var oldPanel = _menuPanel;
//             HideAllPanels();
//             if (oldPanel != null) { Destroy(oldPanel); _menuPanel = null; }
//             // 如果从暂停进入，也要清理暂停面板
//             if (fromPause && _pausePanel != null) { Destroy(_pausePanel); _pausePanel = null; }

//             var panel = new GameObject("SettingsPanel");
//             panel.transform.SetParent(CreateOverlayCanvas().transform, false);
//             var rt = panel.AddComponent<RectTransform>();
//             rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
//             panel.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 1f);
//             _menuPanel = panel;

//             MakeMenuText(panel, "游戏设置", 40, new Color(1f, 0.85f, 0.2f), new Vector2(0.5f, 0.80f));

//             float sens = PlayerPrefs.GetFloat("Settings_Sensitivity", 0.15f);
//             float speed = PlayerPrefs.GetFloat("Settings_WalkSpeed", 4f);
//             float vol   = PlayerPrefs.GetFloat("Settings_Volume", 1f);

//             // 灵敏度
//             MakeSlider(panel, "鼠标灵敏度", sens, 0.03f, 0.5f, new Vector2(0.5f, 0.60f), v => {
//                 PlayerPrefs.SetFloat("Settings_Sensitivity", v);
//                 var player = GameObject.FindGameObjectWithTag("Player");
//                 if (player != null) player.GetComponent<FPSController>().RawSensitivity = v;
//             });

//             // 移动速度
//             MakeSlider(panel, "移动速度", speed, 2f, 10f, new Vector2(0.5f, 0.46f), v => {
//                 PlayerPrefs.SetFloat("Settings_WalkSpeed", v);
//                 var player = GameObject.FindGameObjectWithTag("Player");
//                 if (player != null) player.GetComponent<FPSController>().RawWalkSpeed = v;
//             });

//             // 音量
//             MakeSlider(panel, "音量", vol, 0f, 1f, new Vector2(0.5f, 0.32f), v => {
//                 PlayerPrefs.SetFloat("Settings_Volume", v);
//                 AudioListener.volume = v;
//             });

//             // 返回
//             MakeMenuButton(panel, fromPause ? "返回游戏" : "返回主菜单", new Vector2(0.5f, 0.15f), () =>
//             {
//                 Destroy(panel);
//                 _menuPanel = null;
//                 if (fromPause) ResumeGame();
//                 else ShowMainMenu();
//             });
//         }

//         private void MakeSlider(GameObject parent, string label, float value, float min, float max,
//             Vector2 anchor, System.Action<float> onChanged)
//         {
//             // 标签
//             var labelGo = new GameObject("Label");
//             labelGo.transform.SetParent(parent.transform, false);
//             var ltxt = labelGo.AddComponent<Text>();
//             ltxt.text = $"{label}: {value:F2}";
//             ltxt.font = _font; ltxt.fontSize = 24; ltxt.color = Color.white;
//             ltxt.alignment = TextAnchor.MiddleCenter;
//             var lrt = labelGo.GetComponent<RectTransform>();
//             lrt.anchorMin = lrt.anchorMax = anchor;
//             lrt.pivot = new Vector2(0.5f, 0.5f);
//             lrt.sizeDelta = new Vector2(500f, 30f);

//             // 滑动条背景
//             var bgGo = new GameObject("SliderBG");
//             bgGo.transform.SetParent(parent.transform, false);
//             var bgImg = bgGo.AddComponent<Image>();
//             bgImg.color = new Color(0.2f, 0.2f, 0.3f);
//             var bgrt = bgGo.GetComponent<RectTransform>();
//             bgrt.anchorMin = bgrt.anchorMax = anchor;
//             bgrt.pivot = new Vector2(0.5f, 0.5f);
//             bgrt.sizeDelta = new Vector2(400f, 20f);
//             bgrt.anchoredPosition = new Vector2(0f, -35f);

//             // 填充
//             var fillGo = new GameObject("SliderFill");
//             fillGo.transform.SetParent(bgGo.transform, false);
//             var fillImg = fillGo.AddComponent<Image>();
//             fillImg.color = new Color(0.3f, 0.5f, 1f);
//             var frt = fillGo.GetComponent<RectTransform>();
//             frt.pivot = new Vector2(0f, 0.5f);
//             frt.anchorMin = new Vector2(0f, 0.5f); frt.anchorMax = new Vector2(0f, 0.5f);
//             frt.sizeDelta = new Vector2(0f, 16f);
//             frt.anchoredPosition = Vector2.zero;

//             // 把值映射到填充宽度
//             float t = Mathf.InverseLerp(min, max, value);
//             frt.sizeDelta = new Vector2(t * 400f, 16f);

//             // 简易点击拖动滑动条
//             var sliderCtrl = bgGo.AddComponent<SliderDrag>();
//             sliderCtrl.Setup(min, max, value, t => {
//                 frt.sizeDelta = new Vector2(t * 400f, 16f);
//                 ltxt.text = $"{label}: {Mathf.Lerp(min, max, t):F2}";
//                 onChanged?.Invoke(Mathf.Lerp(min, max, t));
//             });
//         }

//         #endregion

//         #region Game Over

//         private void ShowGameOverPanel()
//         {
//             _gameOverPanel = new GameObject("GameOverPanel");
//             _gameOverPanel.transform.SetParent(CreateOverlayCanvas().transform, false);
//             var rt = _gameOverPanel.AddComponent<RectTransform>();
//             rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
//             rt.sizeDelta = Vector2.zero;
//             var bg = _gameOverPanel.AddComponent<Image>();
//             bg.color = new Color(0f, 0f, 0f, 0.9f);

//             // 标题
//             MakeMenuText(_gameOverPanel, "GAME OVER", 60, Color.red,
//                 new Vector2(0.5f, 0.65f));

//             // 统计
//             MakeMenuText(_gameOverPanel,
//                 _runManager != null ? $"击杀: {_runManager.TotalKills} | 强化次数: {_runManager.ChoicesMade}" : "",
//                 28, new Color(0.8f, 0.8f, 0.8f), new Vector2(0.5f, 0.50f));

//             // 按钮
//             MakeMenuButton(_gameOverPanel, "重新开始", new Vector2(0.5f, 0.35f), () => Restart());
//             MakeMenuButton(_gameOverPanel, "返回主菜单", new Vector2(0.5f, 0.22f), () => ReturnToMenu());
//         }

//         #endregion

//         #region UI Helpers

//         private Canvas CreateOverlayCanvas()
//         {
//             var go = new GameObject("MenuCanvas");
//             var c = go.AddComponent<Canvas>();
//             c.renderMode = RenderMode.ScreenSpaceOverlay;
//             c.sortingOrder = 100; // 覆盖 HUD
//             var s = go.AddComponent<CanvasScaler>();
//             s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
//             s.referenceResolution = new Vector2(1920, 1080);
//             go.AddComponent<GraphicRaycaster>();
//             return c;
//         }

//         private void MakeMenuText(GameObject parent, string text, int size, Color color, Vector2 anchor)
//         {
//             var go = new GameObject("Text");
//             go.transform.SetParent(parent.transform, false);
//             var txt = go.AddComponent<Text>();
//             txt.text = text;
//             txt.font = _font;
//             txt.fontSize = size;
//             txt.color = color;
//             txt.alignment = TextAnchor.MiddleCenter;
//             var rt = go.GetComponent<RectTransform>();
//             rt.anchorMin = rt.anchorMax = anchor;
//             rt.pivot = new Vector2(0.5f, 0.5f);
//             rt.sizeDelta = new Vector2(600f, 80f);
//             rt.anchoredPosition = Vector2.zero;
//         }

//         private Button MakeMenuButton(GameObject parent, string text, Vector2 anchor, UnityEngine.Events.UnityAction onClick)
//         {
//             var go = new GameObject("Btn_" + text);
//             go.transform.SetParent(parent.transform, false);
//             var img = go.AddComponent<Image>();
//             img.color = new Color(0.2f, 0.2f, 0.35f, 1f);
//             var btn = go.AddComponent<Button>();
//             btn.targetGraphic = img;
//             btn.onClick.AddListener(onClick);

//             var rt = go.GetComponent<RectTransform>();
//             rt.anchorMin = rt.anchorMax = anchor;
//             rt.pivot = new Vector2(0.5f, 0.5f);
//             rt.sizeDelta = new Vector2(320f, 60f);
//             rt.anchoredPosition = Vector2.zero;

//             // Hover 颜色
//             var colors = btn.colors;
//             colors.normalColor = new Color(0.2f, 0.2f, 0.35f);
//             colors.highlightedColor = new Color(0.3f, 0.3f, 0.5f);
//             colors.pressedColor = new Color(0.15f, 0.15f, 0.25f);
//             btn.colors = colors;

//             var label = new GameObject("Label");
//             label.transform.SetParent(go.transform, false);
//             var ltxt = label.AddComponent<Text>();
//             ltxt.text = text;
//             ltxt.font = _font;
//             ltxt.fontSize = 28;
//             ltxt.color = Color.white;
//             ltxt.alignment = TextAnchor.MiddleCenter;
//             var lrt = label.GetComponent<RectTransform>();
//             lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
//             lrt.sizeDelta = Vector2.zero;

//             return btn;
//         }

//         private void ClearAllMenuCanvases()
//         {
//             // 清理所有 CreateOverlayCanvas 创建的独立 Canvas
//             var all = FindObjectsOfType<Canvas>();
//             foreach (var c in all)
//             {
//                 if (c.gameObject.name.Contains("MenuCanvas"))
//                     Destroy(c.gameObject);
//             }
//             // 销毁菜单相机（先清 tag 避免 Camera.main 仍找到它）
//             var menuCam = GameObject.Find("MenuCamera");
//             if (menuCam != null) { menuCam.tag = "Untagged"; Destroy(menuCam); }
//         }

//         private void HideAllPanels()
//         {
//             if (_menuPanel != null) { Destroy(_menuPanel); _menuPanel = null; }
//             if (_gameOverPanel != null) { Destroy(_gameOverPanel); _gameOverPanel = null; }
//         }

//         #endregion

//         #region Game World

//         private void BuildGameWorld()
//         {
//             _worldRoot = new GameObject("[WorldRoot]");

//             CreateLighting();

//             // 地图系统 + 安全屋
//             _map = _worldRoot.AddComponent<Level.MapManager>();
//             _map.Init();
//             _map.GenerateHub();

//             // 敌人孵化器
//             var spawnerGo = new GameObject("EnemySpawner");
//             spawnerGo.transform.SetParent(_worldRoot.transform);
//             var spawner = spawnerGo.AddComponent<Enemy.EnemySpawner>();
//             var enemyDef = ScriptableObject.CreateInstance<Character.CharacterDefinition>();
//             enemyDef.CharacterId = "drone"; enemyDef.DisplayName = "无人机";
//             enemyDef.MaxHp = 40f; enemyDef.MoveSpeed = 3f;
//             spawner.Setup(enemyDef, _worldRoot.transform);

//             // 波次管理器
//             var waveGo = new GameObject("WaveManager");
//             waveGo.transform.SetParent(_worldRoot.transform);
//             _waveManager = waveGo.AddComponent<Level.WaveManager>();
//             _waveManager.Init(_map, spawner);
//             _waveManager.SetWorldRoot(_worldRoot.transform);

//             // 玩家出生在安全屋
//             _player = CreatePlayer(_map.HubSpawnPoint);
//             _runManager = CreateRunManager();
//             _hudCanvas = CreateHUD();

//             if (ServiceLocator.TryGet<IEventBus>(out var eb))
//                 eb.Subscribe<ActorDeathEvent>(OnActorDeath);
//         }

//         public int NextWaveNumber => _waveManager != null ? _waveManager.CurrentWave + 1 : 1;

//         /// <summary>开始新一波战斗（玩家踩传送门时调用）。</summary>
//         public void StartNewWave()
//         {
//             _waveManager.StartWave();
//         }

//         private void DestroyGameWorld()
//         {
//             // 立即清理所有子系统的 Update 循环和事件订阅
//             if (ServiceLocator.TryGet<IEventBus>(out var eb))
//             {
//                 eb.Unsubscribe<ActorDeathEvent>(OnActorDeath);
//                 // 清理旧 WaveManager 的残留订阅（防止重复触发 BOSS 判定）
//                 var oldWm = FindObjectOfType<Level.WaveManager>();
//                 if (oldWm != null) DestroyImmediate(oldWm.gameObject);
//             }

//             if (_worldRoot != null) { Destroy(_worldRoot); _worldRoot = null; }
//             if (_hudCanvas != null) { Destroy(_hudCanvas); _hudCanvas = null; }
//             _player = null;
//             _runManager = null;

//             var rm = FindObjectOfType<RunManager>();
//             if (rm != null) Destroy(rm.gameObject);
//             var ss = FindObjectOfType<SkillSelectorUI>();
//             if (ss != null) Destroy(ss.gameObject);
//         }

//         private void OnActorDeath(ActorDeathEvent evt)
//         {
//             if (evt.IsPlayer)
//                 GameOver();
//         }

//         #endregion

//         #region Sub-Systems (moved from old GameManager)

//         private void CreateLighting()
//         {
//             var lightGo = new GameObject("DirectionalLight");
//             lightGo.transform.SetParent(_worldRoot.transform);
//             var light = lightGo.AddComponent<Light>();
//             light.type = LightType.Directional;
//             light.intensity = 1.5f;
//             light.shadows = LightShadows.Soft;
//             lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
//             RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
//             RenderSettings.ambientSkyColor = new Color(0.4f, 0.5f, 0.7f);
//         }

//         private Transform CreatePlayer(Vector3 spawnPos)
//         {
//             var cls = _selectedClass;
//             var go = new GameObject("Player");
//             go.tag = "Player";
//             go.transform.SetParent(_worldRoot.transform);
//             go.transform.position = spawnPos + Vector3.up * 2f;

//             var cc = go.AddComponent<CharacterController>();
//             cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);
//             var fps = go.AddComponent<FPSController>();
//             fps.RawSensitivity = PlayerPrefs.GetFloat("Settings_Sensitivity", 0.15f);
//             fps.RawWalkSpeed   = PlayerPrefs.GetFloat("Settings_WalkSpeed", 4f);
//             go.AddComponent<WeaponInventory>();
//             var player = go.AddComponent<PlayerController>();

//             var ab = go.AddComponent<Character.AbilityManager>();
//             ab.Setup(cls.OnAbility);

//             player.Initialize(cls.CharDef);

//             // 起始武器自动入库
//             var inv = go.GetComponent<Weapon.WeaponInventory>();
//             if (inv != null)
//             {
//                 var startWpnGo = new GameObject(cls.WeaponDef.DisplayName);
//                 var startWpn = startWpnGo.AddComponent<WeaponBase>();
//                 startWpn.Initialize(cls.WeaponDef, go);
//                 inv.AddWeapon(startWpn);
//             }

//             return go.transform;
//         }

//         private RunManager CreateRunManager()
//         {
//             var go = new GameObject("RunManager");
//             go.transform.SetParent(_worldRoot.transform);
//             var rm = go.AddComponent<RunManager>();
//             rm.Init();
//             return rm;
//         }

//         private GameObject CreateHUD()
//         {
//             var canvasGo = new GameObject("HUDCanvas");
//             canvasGo.transform.SetParent(_worldRoot.transform);
//             var canvas = canvasGo.AddComponent<Canvas>();
//             canvas.renderMode = RenderMode.ScreenSpaceOverlay;
//             canvas.sortingOrder = 0;
//             var scaler = canvasGo.AddComponent<CanvasScaler>();
//             scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
//             scaler.referenceResolution = new Vector2(1920, 1080);
//             canvasGo.AddComponent<GraphicRaycaster>();

//             // 全屏闪屏
//             var flashImg = MakeUIElement(canvasGo, "DamageFlash",
//                 Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
//             flashImg.color = Color.clear;

//             // 准星（居中）
//             var crossTxt = MakeHUDText(canvasGo, "Crosshair", "+", 40,
//                 new Color(1f, 1f, 1f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
//                 new Vector2(60f, 60f));
//             crossTxt.alignment = TextAnchor.MiddleCenter;

//             // HP
//             var hpTxt = MakeHUDText(canvasGo, "HPText", "HP: -- / --", 28, Color.white,
//                 new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(380f, 36f), new Vector2(20f, -20f));

//             // 武器名
//             var wepTxt = MakeHUDText(canvasGo, "WeaponText", "", 22, new Color(0.9f, 0.85f, 0.7f),
//                 new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(250f, 30f), new Vector2(-20f, -20f));

//             // 弹药
//             var ammoTxt = MakeHUDText(canvasGo, "AmmoText", "-- / --", 32, Color.white,
//                 new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(250f, 40f), new Vector2(-30f, 30f));

//             // 击杀
//             var killTxt = MakeHUDText(canvasGo, "KillText", "击杀: 0", 20, new Color(0.9f, 0.85f, 0.4f),
//                 new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(400f, 30f), new Vector2(0f, -10f));

//             // 圆形受伤指示
//             const int segs = 12;
//             var dmgSegs = new Image[segs];
//             for (int i = 0; i < segs; i++)
//             {
//                 float a = i * (360f / segs) * Mathf.Deg2Rad;
//                 float x = Mathf.Sin(a) * 80f, y = Mathf.Cos(a) * 80f;
//                 var seg = MakeUIElement(canvasGo, $"DmgSeg_{i}",
//                     new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
//                     new Vector2(10f, 16f), new Vector2(x, y));
//                 seg.color = Color.clear;
//                 seg.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0, 0, i * (360f / segs));
//                 dmgSegs[i] = seg;
//             }

//             var hudCtrl = canvasGo.AddComponent<UI.HUDController>();
//             hudCtrl.Setup(hpTxt, ammoTxt, wepTxt, killTxt, crossTxt, flashImg, dmgSegs);

//             // 技能选择面板
//             var skillUI = canvasGo.AddComponent<SkillSelectorUI>();
//             skillUI.Init(_runManager, _player);

//             // 武器替换面板
//             var replaceUI = canvasGo.AddComponent<Weapon.WeaponReplaceUI>();
//             var inv = _player.GetComponent<Weapon.WeaponInventory>();
//             replaceUI.Init(inv);

//             // 装备/技能/属性面板
//             var inventoryPanel = canvasGo.AddComponent<UI.InventoryPanel>();
//             inventoryPanel.Init(inv, _player);

//             return canvasGo;
//         }

//         private Image MakeUIElement(GameObject parent, string name,
//             Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
//             Vector2 size, Vector2 pos)
//         {
//             var go = new GameObject(name);
//             go.transform.SetParent(parent.transform, false);
//             var rt = go.AddComponent<RectTransform>();
//             rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
//             rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
//             return go.AddComponent<Image>();
//         }

//         private Text MakeHUDText(GameObject parent, string name, string text, int fontSize, Color color,
//             Vector2 anchor, Vector2 pivot, Vector2 sz, Vector2? pos = null)
//         {
//             var go = new GameObject(name);
//             go.transform.SetParent(parent.transform, false);
//             var rt = go.AddComponent<RectTransform>();
//             rt.anchorMin = anchor; rt.anchorMax = anchor;
//             rt.pivot = pivot; rt.sizeDelta = sz;
//             rt.anchoredPosition = pos ?? Vector2.zero;
//             var txt = go.AddComponent<Text>();
//             txt.text = text; txt.font = _font; txt.fontSize = fontSize;
//             txt.color = color; txt.alignment = TextAnchor.MiddleLeft;
//             return txt;
//         }

//         #endregion
//     }
// }
