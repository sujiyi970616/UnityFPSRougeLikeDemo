using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSRougeLike.Core
{
    /// <summary>
    /// 调试模式 —— F1 不死 / F2 秒杀 / F3 无限弹药。
    /// </summary>
    public static class DebugSettings
    {
        public static bool GodMode { get; private set; }
        public static bool InstantKill { get; private set; }

        /// <summary>由 GameLoopManager.Update 调用。</summary>
        public static void CheckToggle()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f1Key.wasPressedThisFrame)
            {
                GodMode = !GodMode;
                Debug.Log($"[Debug] God Mode = {GodMode}");
            }
            if (kb.f2Key.wasPressedThisFrame)
            {
                InstantKill = !InstantKill;
                Debug.Log($"[Debug] Instant Kill = {InstantKill}");
            }
        }
    }
}
