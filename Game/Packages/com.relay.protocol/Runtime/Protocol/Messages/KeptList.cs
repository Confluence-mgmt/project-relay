using System;
using System.Collections;
using System.Collections.Generic;

namespace Relay.Protocol
{
    /// <summary>
    /// A list inside a message. Outside nobody can change it. In here it can be emptied and filled again, so that reading the next message makes nothing new.
    /// Use an index and not foreach where it matters: through the interface that makes a new object.
    /// </summary>
    internal sealed class KeptList<T> : IReadOnlyList<T>
    {
        private T[] _items = Array.Empty<T>();

        public int Count { get; private set; }

        public T this[int index] => index >= 0 && index < Count ? _items[index] : throw new ArgumentOutOfRangeException(nameof(index));

        public static KeptList<T> Of(IReadOnlyList<T> items)
        {
            var list = new KeptList<T>();
            list.Copy(items);
            return list;
        }

        /// <summary>So that it does not have to grow in the middle of a match.</summary>
        public void MakeRoom(int count)
        {
            if (_items.Length < count) Array.Resize(ref _items, count);
        }

        public void Clear() => Count = 0;

        public void Add(in T item)
        {
            if (Count == _items.Length) Array.Resize(ref _items, Math.Max(8, 2 * Count));
            _items[Count++] = item;
        }

        /// <summary>From now on it holds these and nothing else.</summary>
        public void Copy(IReadOnlyList<T> items)
        {
            if (_items.Length < items.Count) _items = new T[items.Count];
            Count = items.Count;
            for (int i = 0; i < items.Count; i++) _items[i] = items[i];
        }

        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < Count; i++) yield return _items[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
