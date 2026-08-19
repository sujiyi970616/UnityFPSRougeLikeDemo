using System.Collections.Generic;
using UnityEngine;

namespace FPSRougeLike.Framework.ObjectPool
{
    /// <summary>
    /// 通用对象池 —— 用于子弹尾迹、命中特效等高频创建/销毁的 GameObject。
    /// </summary>
    public class GenericObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Queue<T> _pool = new();
        private readonly int _defaultCapacity;

        public GenericObjectPool(T prefab, int defaultCapacity = 10, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            _defaultCapacity = defaultCapacity;

            for (int i = 0; i < _defaultCapacity; i++)
            {
                var obj = Object.Instantiate(_prefab, _parent);
                obj.gameObject.SetActive(false);
                _pool.Enqueue(obj);
            }
        }

        /// <summary>从池中获取一个对象。池空时自动扩容。</summary>
        public T Get()
        {
            if (_pool.Count > 0)
            {
                var obj = _pool.Dequeue();
                obj.gameObject.SetActive(true);
                return obj;
            }

            // 扩容
            var newObj = Object.Instantiate(_prefab, _parent);
            return newObj;
        }

        /// <summary>将对象归还到池中。</summary>
        public void Return(T obj)
        {
            obj.gameObject.SetActive(false);
            _pool.Enqueue(obj);
        }

        /// <summary>清空池中所有对象。</summary>
        public void Clear()
        {
            while (_pool.Count > 0)
            {
                var obj = _pool.Dequeue();
                if (obj != null) Object.Destroy(obj.gameObject);
            }
        }

        public int ActiveCount => _pool.Count;
    }
}
