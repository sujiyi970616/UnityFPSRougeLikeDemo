using UnityEngine;

namespace FPSRougeLike.Application
{
    /// <summary>
    /// HUD 调试管理器 —— 独立控制 HUD 显隐开关（调试用，F1 切换）。
    /// 挂在 HUDCanvas 上。
    /// </summary>
    public class HUDDebugController : MonoBehaviour
    {
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
        }

        public void SetVisible(bool visible)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(visible);
        }

#if UNITY_EDITOR
        private void Update()
        {
            // 用 F4，避免与 DebugSettings 的 F1(不死)/F2(秒杀) 冲突
            if (UnityEngine.InputSystem.Keyboard.current?.f4Key.wasPressedThisFrame == true)
                SetVisible(_canvas == null || !_canvas.gameObject.activeSelf);
        }
#endif
    }
}
