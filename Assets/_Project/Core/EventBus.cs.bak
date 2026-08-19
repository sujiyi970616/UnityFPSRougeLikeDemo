using System;
using System.Collections.Generic;

namespace FPSRougeLike.Core
{
    /// <summary>
    /// 全局事件总线 —— 类型安全、无字符串 key 的发布/订阅模式。
    /// 所有游戏系统通过 EventBus 解耦通信，不直接持有对方引用。
    ///
    /// 使用示例：
    ///   // 定义事件结构体
    ///   public struct EnemyKilledEvent { public GameObject enemy; public int score; }
    ///
    ///   // 订阅
    ///   EventBus.Subscribe&lt;EnemyKilledEvent&gt;(OnEnemyKilled);
    ///
    ///   // 发布
    ///   EventBus.Publish(new EnemyKilledEvent { enemy = go, score = 100 });
    ///
    ///   // 取消订阅
    ///   EventBus.Unsubscribe&lt;EnemyKilledEvent&gt;(OnEnemyKilled);
    /// </summary>
    public class EventBus : IEventBus
    {
        private readonly Dictionary<Type, object> _handlers = new();

        /// <summary>订阅一个事件类型。</summary>
        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (!_handlers.ContainsKey(type))
                _handlers[type] = new List<Action<T>>();

            var list = (List<Action<T>>)_handlers[type];
            list.Add(handler);
        }

        /// <summary>取消订阅一个事件类型。</summary>
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (_handlers.TryGetValue(type, out var listObj))
            {
                var list = (List<Action<T>>)listObj;
                list.Remove(handler);
            }
        }

        /// <summary>发布事件，所有订阅者同步执行。</summary>
        public void Publish<T>(T evt) where T : struct
        {
            var type = typeof(T);
            if (_handlers.TryGetValue(type, out var listObj))
            {
                var list = (List<Action<T>>)listObj;
                // 倒序遍历以避免订阅者在回调中修改列表
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    list[i]?.Invoke(evt);
                }
            }
        }

        /// <summary>清除所有订阅。</summary>
        public void Clear()
        {
            _handlers.Clear();
        }
    }

    /// <summary>事件总线接口（供 ServiceLocator 注册）。</summary>
    public interface IEventBus
    {
        void Subscribe<T>(Action<T> handler) where T : struct;
        void Unsubscribe<T>(Action<T> handler) where T : struct;
        void Publish<T>(T evt) where T : struct;
    }
}
