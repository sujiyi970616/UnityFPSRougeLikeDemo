using System.Collections.Generic;
using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Framework.UI
{
    /// <summary>UI 层视觉类型：Floating 叠加（不隐藏下层）；Fullscreen 覆盖（隐藏下层）。</summary>
    public enum UIType
    {
        Floating,
        Fullscreen,
    }

    /// <summary>暂停请求事件（pauseCount 从 0 变为 1）。</summary>
    public struct PauseRequestedEvent { }

    /// <summary>恢复事件（pauseCount 从 1 变为 0）。</summary>
    public struct PauseReleasedEvent { }

    /// <summary>
    /// UI 层描述符 —— 声明面板的唯一标识与四个正交属性（Type / BlockInput / PauseGame / Persistent）。
    /// </summary>
    public class UILayerDef
    {
        public readonly string Id;
        public readonly UIType Type;
        public readonly bool BlockInput;
        public readonly bool PauseGame;
        public readonly bool Persistent;

        public UILayerDef(string id, UIType type, bool blockInput, bool pauseGame, bool persistent)
        {
            Id = id;
            Type = type;
            BlockInput = blockInput;
            PauseGame = pauseGame;
            Persistent = persistent;
        }
    }

    /// <summary>栈中的一层 —— 描述符 + 实际画布根 + 运行期覆盖值。</summary>
    internal class UILayer
    {
        public UILayerDef Def;
        public GameObject Root;
        public bool HasPauseOverride;
        public bool PauseOverride;
        public bool HasBlockInputOverride;
        public bool BlockInputOverride;

        public bool EffectivePause => HasPauseOverride ? PauseOverride : Def.PauseGame;
        public bool EffectiveBlockInput => HasBlockInputOverride ? BlockInputOverride : Def.BlockInput;
    }

    /// <summary>
    /// UI 层级栈 —— 统一管理所有 UI 面板的打开/关闭、排序、覆盖/叠加、输入阻断与暂停计数。
    /// 注册为 Framework 服务，通过 ServiceLocator 获取。
    /// </summary>
    public class UILayerStack
    {
        private readonly List<UILayer> _stack = new();
        private readonly IEventBus _eventBus;
        private readonly int _baseSortingOrder;

        public UILayerStack(IEventBus eventBus, int baseSortingOrder = 10)
        {
            _eventBus = eventBus;
            _baseSortingOrder = baseSortingOrder;
        }

        public int Count => _stack.Count;

        /// <summary>栈中是否存在任一「有效 BlockInput=true」的层。</summary>
        public bool IsInputBlocked { get; private set; }

        /// <summary>栈中「有效 PauseGame=true」的层数。</summary>
        public int PauseCount { get; private set; }

        /// <summary>栈顶层的描述符（空栈时返回 null）。</summary>
        public UILayerDef Top => _stack.Count > 0 ? _stack[^1].Def : null;

        /// <summary>打开一层并压入栈顶。可选覆盖 PauseGame / BlockInput 默认值。</summary>
        public void Open(UILayerDef def, GameObject root, bool? pauseOverride = null, bool? blockInputOverride = null)
        {
            if (def == null || root == null) return;

            int before = _stack.Count;

            var layer = new UILayer
            {
                Def = def,
                Root = root,
                HasPauseOverride = pauseOverride.HasValue,
                PauseOverride = pauseOverride.GetValueOrDefault(),
                HasBlockInputOverride = blockInputOverride.HasValue,
                BlockInputOverride = blockInputOverride.GetValueOrDefault(),
            };

            _stack.Add(layer);
            Recompute();

            LogOpen(def, root, pauseOverride, blockInputOverride, before);
        }

        /// <summary>关闭最顶层（弹栈顶一层）。</summary>
        public void Close()
        {
            if (_stack.Count == 0) return;
            int before = _stack.Count;
            var removed = _stack[_stack.Count - 1];
            _stack.RemoveAt(_stack.Count - 1);
            Deactivate(removed);
            Recompute();
            LogClose("Close()", new List<UILayer> { removed }, before);
        }

        /// <summary>级联关闭到并包含指定 id 的层（其上的所有子层一并关闭）。</summary>
        public bool Close(string id)
        {
            int idx = -1;
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i].Def.Id == id) { idx = i; break; }
            }
            if (idx < 0) return false;

            int before = _stack.Count;
            var removed = _stack.GetRange(idx, _stack.Count - idx);
            _stack.RemoveRange(idx, _stack.Count - idx);
            foreach (var l in removed) Deactivate(l);
            Recompute();
            LogClose($"Close({id})", removed, before);
            return true;
        }

        /// <summary>清空到（不含）最后一个 Persistent 层；若无 Persistent 层则清空全部。</summary>
        public void ClearAll()
        {
            int before = _stack.Count;

            int keep = -1;
            for (int i = 0; i < _stack.Count; i++)
                if (_stack[i].Def.Persistent) keep = i;

            var removed = new List<UILayer>();
            if (keep >= 0)
            {
                removed = _stack.GetRange(keep + 1, _stack.Count - keep - 1);
                _stack.RemoveRange(keep + 1, _stack.Count - keep - 1);
            }
            else
            {
                removed = new List<UILayer>(_stack);
                _stack.Clear();
            }
            foreach (var l in removed) Deactivate(l);

            Recompute();

            LogClose("ClearAll()", removed, before);
        }

        /// <summary>强制清空所有层（世界销毁/返回主菜单时使用，含 Persistent 层）。</summary>
        public void Reset()
        {
            int before = _stack.Count;
            var removed = new List<UILayer>(_stack);
            _stack.Clear();
            foreach (var l in removed) Deactivate(l);
            Recompute();
            LogClose("Reset()", removed, before);
        }

        /// <summary>将已弹出的层根物体置为隐藏（Recompute 只处理栈内层）。</summary>
        private static void Deactivate(UILayer layer)
        {
            if (layer.Root != null) layer.Root.SetActive(false);
        }

        /// <summary>重算派生状态：排序、覆盖显隐、输入阻断、暂停计数，并同步 InputManager 与发布暂停事件。</summary>
        private void Recompute()
        {
            int oldPauseCount = PauseCount;

            // 覆盖显隐：从顶向下，Fullscreen 隐藏其下所有层
            bool hidden = false;
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                var layer = _stack[i];
                layer.Root.SetActive(!hidden);
                if (layer.Def.Type == UIType.Fullscreen)
                    hidden = true;
            }

            // 排序：按栈深度分配（禁止面板自设 sortingOrder）
            for (int i = 0; i < _stack.Count; i++)
            {
                var layer = _stack[i];
                var canvas = layer.Root.GetComponent<Canvas>();
                if (canvas == null) canvas = layer.Root.GetComponentInChildren<Canvas>();
                if (canvas != null)
                    canvas.sortingOrder = _baseSortingOrder + i;
            }

            // 输入阻断 + 暂停计数
            bool blocked = false;
            int pause = 0;
            foreach (var layer in _stack)
            {
                if (layer.EffectiveBlockInput) blocked = true;
                if (layer.EffectivePause) pause++;
            }
            IsInputBlocked = blocked;
            PauseCount = pause;

            // 同步到 Core.InputManager（兼容旧读取点）
            InputManager.SetBlocked(blocked);

            // 暂停事件：0↔1 变化才发布
            if (oldPauseCount == 0 && PauseCount >= 1)
                _eventBus?.Publish(new PauseRequestedEvent());
            else if (oldPauseCount >= 1 && PauseCount == 0)
                _eventBus?.Publish(new PauseReleasedEvent());
        }

        /// <summary>打开日志：记录打开的是什么界面、传入参数与调用来源（用于排查 UI 层级问题）。</summary>
        private void LogOpen(UILayerDef def, GameObject root, bool? pauseOverride, bool? blockInputOverride, int before)
        {
            Debug.Log(
                $"[UILayerStack] 打开 '{def.Id}' (root={root.name}) | 类型={def.Type} | 吞输入={def.BlockInput} | 暂停={def.PauseGame} | 常驻={def.Persistent}" +
                $" | 参数: pauseOverride={(pauseOverride.HasValue ? pauseOverride.Value.ToString() : "—")}, blockInputOverride={(blockInputOverride.HasValue ? blockInputOverride.Value.ToString() : "—")}" +
                $" | 来源={ResolveCaller()} | 深度 {before}→{_stack.Count}");
        }

        /// <summary>关闭日志：记录关闭了哪些层、调用来源与深度变化。</summary>
        private void LogClose(string action, List<UILayer> removed, int before)
        {
            string ids = "(无)";
            if (removed != null && removed.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < removed.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(removed[i].Def.Id);
                }
                ids = sb.ToString();
            }
            Debug.Log($"[UILayerStack] {action} | 关闭: {ids} | 来源={ResolveCaller()} | 深度 {before}→{_stack.Count}");
        }

        /// <summary>从调用栈解析最近一个非 UILayerStack 的方法名，作为「从何处打开」的来源。</summary>
        private static string ResolveCaller()
        {
            try
            {
                var st = new System.Diagnostics.StackTrace(1, false);
                for (int i = 0; i < st.FrameCount; i++)
                {
                    var m = st.GetFrame(i).GetMethod();
                    var t = m?.DeclaringType;
                    if (t != null && t != typeof(UILayerStack))
                        return $"{t.Name}.{m.Name}";
                }
            }
            catch { /* 栈解析失败时回退 */ }
            return "未知";
        }
    }
}
