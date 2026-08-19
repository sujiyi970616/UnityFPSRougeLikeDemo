using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSRougeLike.Core
{
    public struct FPSInputData
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Jump;
        public bool JumpPressed;
        public bool Fire;
        public bool FirePressed;
        public bool Aim;
        public bool Sprint;
        public bool ReloadPressed;
        public bool InteractPressed;
        public bool AbilityPressed;
        public bool SwitchWeaponPressed;
        public float ScrollWheel;
    }

    public interface IInputService
    {
        FPSInputData Current { get; }
        FPSInputData Previous { get; }
        bool IsCursorLocked { get; }
        void SetCursorLocked(bool locked);
    }

    /// <summary>
    /// 输入服务 —— 直接从 Keyboard/Mouse 轮询，零 InputActionAsset 依赖。
    /// 域重载安全：每次都重新读取设备引用，不缓存任何 ScriptableObject。
    /// </summary>
    public class InputService : MonoBehaviour, IInputService
    {
        public FPSInputData Current { get; private set; }
        public FPSInputData Previous { get; private set; }
        public bool IsCursorLocked { get; private set; } = true;

        private void Awake()
        {
            SetCursorLocked(true);
        }

        public void Tick()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            Previous = Current;

            // ── 移动：WASD ──
            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;
            }

            // ── 视角：鼠标增量 ──
            Vector2 look = mouse?.delta.ReadValue() ?? Vector2.zero;

            // ── 按键 ──
            bool sprint      = kb?.shiftKey.isPressed ?? false;
            bool jump        = kb?.spaceKey.isPressed ?? false;
            bool jumpPressed = kb?.spaceKey.wasPressedThisFrame ?? false;
            bool fire        = mouse?.leftButton.isPressed ?? false;
            bool firePressed = mouse?.leftButton.wasPressedThisFrame ?? false;
            bool aim         = mouse?.rightButton.isPressed ?? false;
            bool reload      = kb?.rKey.wasPressedThisFrame ?? false;
            bool interact    = kb?.eKey.wasPressedThisFrame ?? false;
            bool ability     = kb?.qKey.wasPressedThisFrame ?? false;
            bool switchWep   = (kb?.digit1Key.wasPressedThisFrame ?? false)
                            || (kb?.digit2Key.wasPressedThisFrame ?? false)
                            || (kb?.digit3Key.wasPressedThisFrame ?? false);

            float scroll = mouse?.scroll.ReadValue().y ?? 0f;

            // 光标锁定状态由 UICoordinator 统一管理（Escape 由 PlayingState 用于打开暂停菜单），此处不再切换。

            Current = new FPSInputData
            {
                Move                = move,
                Look                = look,
                Jump                = jump,
                JumpPressed         = jumpPressed,
                Fire                = fire,
                FirePressed         = firePressed,
                Aim                 = aim,
                Sprint              = sprint,
                ReloadPressed       = reload,
                InteractPressed     = interact,
                AbilityPressed      = ability,
                SwitchWeaponPressed = switchWep,
                ScrollWheel         = scroll / 120f,
            };
        }

        public void SetCursorLocked(bool locked)
        {
            IsCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
