namespace FPSRougeLike.Core
{
    /// <summary>
    /// 输入路由管理器 —— 暴露「游戏输入是否被 UI 阻断」的只读状态。
    /// 阻断状态现由 Framework 层的 UILayerStack 派生并写入（见 UILayerStack.Recompute）。
    /// </summary>
    public static class InputManager
    {
        /// <summary>是否有阻断游戏输入的 UI 层打开（主菜单/暂停/技能选择/GameOver/背包等）。</summary>
        public static bool IsGameInputBlocked { get; private set; }

        /// <summary>由 UILayerStack 写入阻断状态（Framework → Core 方向）。</summary>
        public static void SetBlocked(bool blocked)
        {
            IsGameInputBlocked = blocked;
        }

        /// <summary>强制解锁（兼容层，确保不会卡在阻断状态）。</summary>
        public static void ForceUnblock()
        {
            IsGameInputBlocked = false;
        }
    }
}
