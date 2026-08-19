using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Character
{
    /// <summary>
    /// 第一人称控制器 —— WASD 移动 + 鼠标视角。
    /// 通过 CharacterController 实现物理移动。
    ///
    /// 设置方式（纯代码）：
    ///   1. 创建空 GameObject，命名为 Player
    ///   2. AddComponent&lt;CharacterController&gt;()
    ///   3. AddComponent&lt;FPSController&gt;()
    ///   4. 在 Player 下创建子对象 CameraRoot → 挂 Camera（由代码自动创建）
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FPSController : MonoBehaviour
    {
        // ===== 移动参数（可在 Inspector 中调整基础值）=====
        [Header("Movement — 基础值")]
        [SerializeField] private float _walkSpeed = 4f;
        [SerializeField] private float _sprintSpeed = 7f;
        [SerializeField] private float _jumpHeight = 1.5f;
        [SerializeField] private float _gravity = -25f;

        // ===== 视角参数（可在 Inspector 中调整）=====
        [Header("Look — 基础值")]
        [SerializeField] private float _mouseSensitivity = 0.15f; // 鼠标灵敏度倍率
        [SerializeField] private float _minPitch = -89f;
        [SerializeField] private float _maxPitch = 89f;
        [SerializeField] private bool _invertY = false;
        [SerializeField] private float _cameraHeight = 0.7f;

        // ===== 组件引用 =====
        private CharacterController _controller;
        private Camera _camera;
        private Transform _cameraRoot;

        // ===== 运行状态 =====
        private float _verticalVelocity;
        private float _pitchRotation;
        private bool _isGrounded;

        // ===== 输入缓存 =====
        private IInputService _input;

        // 可修正属性（Roguelike 词缀/技能可动态修改这些乘数）
        // 最终值 = ModifiableStat.Value × 基础字段值
        public ModifiableStat WalkSpeed    { get; } = new(1f);   // 初始 1x
        public ModifiableStat SprintSpeed  { get; } = new(1f);
        public ModifiableStat JumpHeight   { get; } = new(1f);
        public ModifiableStat Sensitivity  { get; } = new(1f);

        // 直接设置灵敏度的方法（供设置界面调用）
        public float RawSensitivity
        {
            get => _mouseSensitivity;
            set => _mouseSensitivity = value;
        }
        public float RawWalkSpeed
        {
            get => _walkSpeed;
            set { _walkSpeed = value; _sprintSpeed = value * 1.75f; } // 冲刺=步行×1.75
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            BuildCameraRig();

            // 从 ServiceLocator 获取输入（不依赖 Inspector 拖拽）
            if (ServiceLocator.TryGet<IInputService>(out var input))
                _input = input;
            else
                Debug.LogError("[FPSController] InputService not found. Ensure GameBootstrap has run.");
        }

        /// <summary>纯代码创建摄像机结构。</summary>
        private void BuildCameraRig()
        {
            // CameraRoot
            var rootGo = new GameObject("CameraRoot");
            rootGo.transform.SetParent(transform);
            rootGo.transform.localPosition = new Vector3(0f, _cameraHeight, 0f);
            rootGo.transform.localRotation = Quaternion.identity;
            _cameraRoot = rootGo.transform;

            // 先销毁所有带 MainCamera tag 的旧相机
            var oldCams = GameObject.FindGameObjectsWithTag("MainCamera");
            foreach (var oc in oldCams) Destroy(oc);

            // 始终创建新相机
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            _camera = camGo.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.Skybox;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 500f;

            _camera.enabled = true;
            _camera.depth = 99f; // 确保渲染在最前面
            _camera.cullingMask = -1; // Everything
            _camera.transform.SetParent(_cameraRoot);
            _camera.transform.localPosition = Vector3.zero;
            _camera.transform.localRotation = Quaternion.identity;

            // 清理残留 AudioListener
            var existingListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            foreach (var listener in existingListeners)
            {
                if (listener != null && listener.gameObject != _camera.gameObject)
                    Destroy(listener);
            }

            if (_camera.GetComponent<AudioListener>() == null)
                _camera.gameObject.AddComponent<AudioListener>();
        }

        private void Update()
        {
            if (_input == null) return;
            if (Core.InputManager.IsGameInputBlocked) return;

            HandleLook();
            HandleMovement();
        }

        #region Look

        private void HandleLook()
        {
            if (!_input.IsCursorLocked) return;

            // 鼠标 delta 已由 OS 累积，不需要 Time.deltaTime
            float sens = Sensitivity.Value * _mouseSensitivity;
            var look = _input.Current.Look * sens;

            // 水平旋转
            transform.Rotate(Vector3.up, look.x);

            // 垂直旋转（限制角度，防翻转）
            float pitchDelta = look.y * (_invertY ? 1f : -1f);
            _pitchRotation = Mathf.Clamp(_pitchRotation + pitchDelta, _minPitch, _maxPitch);
            _cameraRoot.localRotation = Quaternion.Euler(_pitchRotation, 0f, 0f);
        }

        #endregion

        #region Movement

        private void HandleMovement()
        {
            _isGrounded = _controller.isGrounded;

            if (_isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            Vector3 move = Vector3.zero;

            if (_input != null && _input.IsCursorLocked)
            {
                var moveInput = _input.Current.Move;
                bool sprinting = _input.Current.Sprint;
                float speed = sprinting ? SprintSpeed.Value * _sprintSpeed : WalkSpeed.Value * _walkSpeed;
                move = transform.right * moveInput.x + transform.forward * moveInput.y;
                move = move.normalized * speed;

                if (_input.Current.JumpPressed && _isGrounded)
                {
                    float jumpVel = Mathf.Sqrt(JumpHeight.Value * _jumpHeight * -2f * _gravity);
                    _verticalVelocity = jumpVel;
                }
            }

            // 重力始终生效，确保玩家落地
            _verticalVelocity += _gravity * Time.deltaTime;
            move.y = _verticalVelocity;
            _controller.Move(move * Time.deltaTime);
        }

        #endregion
    }
}
