using System;
using System.Collections.Generic;
using UnityEngine;

namespace FruitSlash.Pooling
{
    /// <summary>
    /// Zero-GC generic Unity Component object pool with active tracking and batch release.
    /// Eliminates Instantiate/Destroy spikes during mobile gameplay.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly Func<T> _factory;
        private readonly Transform _parent;
        private readonly Stack<T> _inactive = new Stack<T>(32);
        private readonly List<T> _active = new List<T>(32);

        public int ActiveCount => _active.Count;
        public int PooledCount => _inactive.Count;
        public IReadOnlyList<T> ActiveItems => _active;

        public ObjectPool(Func<T> factory, Transform parent, int prewarmCount = 0)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _parent = parent;
            if (prewarmCount > 0)
            {
                Prewarm(prewarmCount);
            }
        }

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = CreateInstance();
                item.gameObject.SetActive(false);
                _inactive.Push(item);
            }
        }

        public T Get()
        {
            T item = _inactive.Count > 0 ? _inactive.Pop() : CreateInstance();
            item.gameObject.SetActive(true);
            _active.Add(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            int idx = _active.IndexOf(item);
            if (idx >= 0)
            {
                // Swap-remove for O(1) zero-allocation removal
                int last = _active.Count - 1;
                _active[idx] = _active[last];
                _active.RemoveAt(last);
            }
            item.gameObject.SetActive(false);
            _inactive.Push(item);
        }

        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                T item = _active[i];
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    _inactive.Push(item);
                }
            }
            _active.Clear();
        }

        private T CreateInstance()
        {
            T item = _factory();
            if (_parent != null && item.transform.parent != _parent)
            {
                item.transform.SetParent(_parent, false);
            }
            return item;
        }
    }
}
