using System;
using System.Collections;
using System.Collections.Generic;

namespace DrakesTestLab.Util;

/// <summary>
/// Fixed-capacity buffer that keeps the newest items: adding to a full buffer overwrites the oldest one in O(1)
/// (no shifting, no List.RemoveAt(0)). Index 0 is the oldest retained item. Plain C#, no game types, so it is unit-tested.
/// Not thread-safe: the log capture only touches it from the main thread.
/// </summary>
internal sealed class RingBuffer<T> : IEnumerable<T>
{
    private T[] _items;
    private int _head;   // index of the oldest item
    private int _count;

    public RingBuffer(int capacity)
    {
        if (capacity < 1)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        _items = new T[capacity];
    }

    public int Capacity => _items.Length;
    public int Count => _count;

    /// <summary>How many items were pushed out (or cut by a smaller capacity) since the last Clear.</summary>
    public long Dropped { get; private set; }

    public T this[int index]
    {
        get
        {
            if ((uint)index >= (uint)_count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _items[(_head + index) % _items.Length];
        }
    }

    public void Add(T item)
    {
        if (_count < _items.Length)
        {
            _items[(_head + _count) % _items.Length] = item;
            _count++;
            return;
        }

        _items[_head] = item;
        _head = (_head + 1) % _items.Length;
        Dropped++;
    }

    public void Clear()
    {
        Array.Clear(_items, 0, _items.Length);
        _head = 0;
        _count = 0;
        Dropped = 0;
    }

    /// <summary>Changes the capacity, keeping the newest items that still fit. Cheap no-op when it is unchanged.</summary>
    public void Resize(int capacity)
    {
        if (capacity < 1)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        if (capacity == _items.Length)
            return;

        var keep = Math.Min(_count, capacity);
        var next = new T[capacity];
        var skip = _count - keep;
        for (var i = 0; i < keep; i++)
            next[i] = _items[(_head + skip + i) % _items.Length];
        Dropped += skip;
        _items = next;
        _head = 0;
        _count = keep;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var i = 0; i < _count; i++)
            yield return _items[(_head + i) % _items.Length];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
