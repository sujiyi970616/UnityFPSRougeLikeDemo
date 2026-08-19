using System;
using System.Collections.Generic;

namespace FPSRougeLike.Core
{
    /// <summary>服务生命周期。</summary>
    public enum Lifetime
    {
        /// <summary>全局唯一实例，持续到 Shutdown()。</summary>
        Singleton,
        /// <summary>每次 Get&lt;T&gt;() 返回新实例。</summary>
        Transient,
    }

    /// <summary>
    /// 增强版全局服务定位器 —— 提供类型安全的服务注册和获取。
    /// 替代 Inspector 拖拽和 Singleton Find，所有服务都在 Bootstrap 中注册。
    ///
    /// 使用示例：
    ///   // Singleton（手动提供实例）
    ///   ServiceLocator.Register&lt;IEventBus&gt;(new EventBus());
    ///
    ///   // Singleton（惰性创建）
    ///   ServiceLocator.Register&lt;IEventBus&gt;(Lifetime.Singleton, () =&gt; new EventBus());
    ///
    ///   // Transient
    ///   ServiceLocator.Register&lt;ISkillPool&gt;(Lifetime.Transient, () =&gt; new SkillPool());
    ///
    ///   // 启动/关闭
    ///   ServiceLocator.Initialize();  // 创建所有惰性 Singleton
    ///   ServiceLocator.Shutdown();    // 逆序 Dispose 并清空
    /// </summary>
    public static class ServiceLocator
    {
        private class ServiceDescriptor
        {
            public Lifetime Lifetime;
            public Func<object> Factory;
            public object Instance; // Singleton 缓存
        }

        private static readonly Dictionary<Type, ServiceDescriptor> _descriptors = new();
        private static readonly List<Type> _registrationOrder = new(); // 记录注册顺序，用于 Shutdown 逆序

        // ── 注册 ──

        /// <summary>以已有实例注册为 Singleton 服务。</summary>
        public static void Register<T>(T service) where T : class
        {
            RegisterInstance(typeof(T), service);
        }

        /// <summary>以指定接口类型注册实现实例。</summary>
        public static void Register<TInterface, TImpl>(TImpl service) where TImpl : class, TInterface
        {
            RegisterInstance(typeof(TInterface), service);
        }

        /// <summary>注册服务并指定生命周期和工厂方法。</summary>
        public static void Register<T>(Lifetime lifetime, Func<T> factory) where T : class
        {
            var type = typeof(T);
            var desc = new ServiceDescriptor
            {
                Lifetime = lifetime,
                Factory = () => factory(),
            };

            if (_descriptors.ContainsKey(type))
            {
                DebugWarning($"Service {type.Name} already registered, overwriting.");
                _descriptors.Remove(type);
                _registrationOrder.Remove(type);
            }

            _descriptors[type] = desc;
            _registrationOrder.Add(type);
        }

        private static void RegisterInstance(Type type, object service)
        {
            if (_descriptors.ContainsKey(type))
            {
                DebugWarning($"Service {type.Name} already registered, overwriting.");
                _descriptors.Remove(type);
                _registrationOrder.Remove(type);
            }

            _descriptors[type] = new ServiceDescriptor
            {
                Lifetime = Lifetime.Singleton,
                Instance = service,
            };
            _registrationOrder.Add(type);
        }

        // ── 获取 ──

        /// <summary>获取服务，若未注册则抛出异常。</summary>
        public static T Get<T>() where T : class
        {
            var type = typeof(T);
            if (!_descriptors.TryGetValue(type, out var desc))
            {
                throw new InvalidOperationException(
                    $"Service of type {type.Name} is not registered. " +
                    $"Ensure it is registered in Bootstrap.");
            }

            if (desc.Lifetime == Lifetime.Singleton)
            {
                // Singleton：惰性创建
                if (desc.Instance == null && desc.Factory != null)
                    desc.Instance = desc.Factory();
                return desc.Instance as T;
            }

            // Transient：每次工厂创建
            if (desc.Factory != null)
                return desc.Factory() as T;

            throw new InvalidOperationException(
                $"Service {type.Name} has no factory and was not initialized.");
        }

        /// <summary>尝试获取服务，若未注册返回 false。</summary>
        public static bool TryGet<T>(out T service) where T : class
        {
            var type = typeof(T);
            if (_descriptors.TryGetValue(type, out var desc))
            {
                if (desc.Lifetime == Lifetime.Singleton)
                {
                    if (desc.Instance == null && desc.Factory != null)
                        desc.Instance = desc.Factory();
                    service = desc.Instance as T;
                    return service != null;
                }

                if (desc.Factory != null)
                {
                    service = desc.Factory() as T;
                    return service != null;
                }
            }

            service = null;
            return false;
        }

        // ── 生命周期管理 ──

        /// <summary>创建所有标记为 Singleton 的惰性服务（按注册顺序）。</summary>
        public static void Initialize()
        {
            foreach (var type in _registrationOrder)
            {
                var desc = _descriptors[type];
                if (desc.Lifetime == Lifetime.Singleton && desc.Instance == null && desc.Factory != null)
                {
                    desc.Instance = desc.Factory();
                }
            }
        }

        /// <summary>按注册逆序调用 IDisposable 的 Dispose 并清空所有服务。</summary>
        public static void Shutdown()
        {
            for (int i = _registrationOrder.Count - 1; i >= 0; i--)
            {
                var type = _registrationOrder[i];
                if (_descriptors.TryGetValue(type, out var desc) && desc.Instance is IDisposable disposable)
                {
                    try { disposable.Dispose(); }
                    catch (Exception ex) { UnityEngine.Debug.LogError($"[ServiceLocator] Error disposing {type.Name}: {ex}"); }
                }
            }
            _descriptors.Clear();
            _registrationOrder.Clear();
        }

        /// <summary>立即清空所有服务，不调用 Dispose（Editor 测试/域重载专用）。</summary>
        public static void Reset()
        {
            _descriptors.Clear();
            _registrationOrder.Clear();
        }

        // ── 验证 ──

        /// <summary>验证所有已注册服务的完整性。返回错误信息列表（无错误则为空）。</summary>
        public static List<string> Validate()
        {
            var errors = new List<string>();

            foreach (var type in _registrationOrder)
            {
                var desc = _descriptors[type];
                if (desc.Lifetime == Lifetime.Singleton && desc.Instance == null && desc.Factory == null)
                {
                    errors.Add($"{type.Name}: Singleton registered but has no instance or factory.");
                }
                if (desc.Lifetime == Lifetime.Transient && desc.Factory == null)
                {
                    errors.Add($"{type.Name}: Transient registered but has no factory.");
                }
            }

            // 检查 IDisposable 的 Singleton 是否可正常清理
            foreach (var type in _registrationOrder)
            {
                var desc = _descriptors[type];
                if (desc.Lifetime == Lifetime.Singleton && desc.Instance != null
                    && desc.Instance is IDisposable
                    && !_registrationOrder.Contains(type))
                {
                    // 这个检查在 DI 容器中通常更有意义，这里保持简单
                }
            }

            foreach (var err in errors)
                UnityEngine.Debug.LogWarning($"[ServiceLocator.Validate] {err}");

            return errors;
        }

        // ── 移除 ──

        /// <summary>移除已注册的服务。</summary>
        public static void Unregister<T>() where T : class
        {
            var type = typeof(T);
            if (_descriptors.TryGetValue(type, out var desc) && desc.Instance is IDisposable disposable)
            {
                try { disposable.Dispose(); } catch { /* 忽略清理错误 */ }
            }
            _descriptors.Remove(type);
            _registrationOrder.Remove(type);
        }

        /// <summary>（已弃用）请使用 Shutdown()。保留以兼容旧代码。</summary>
        [Obsolete("Use Shutdown() instead.")]
        public static void Dispose()
        {
            Shutdown();
        }

        private static void DebugWarning(string message)
        {
            UnityEngine.Debug.LogWarning($"[ServiceLocator] {message}");
        }
    }
}
