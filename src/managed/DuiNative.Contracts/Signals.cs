using System;
using System.Collections;
using System.Collections.Generic;

namespace DuiNative.Contracts;

public interface IDuiChangeSource
{
    event Action<string>? DuiValueChanged;
}

public interface IDuiSignal
{
    object? UntypedValue { get; }
}

public sealed class DuiSignal<T> : IDuiSignal
{
    private T _value;

    public DuiSignal(T initialValue)
    {
        _value = initialValue;
    }

    public event Action<T>? ValueChanged;

    public T Value
    {
        get => _value;
        set
        {
            if (EqualityComparer<T>.Default.Equals(_value, value))
            {
                return;
            }

            _value = value;
            ValueChanged?.Invoke(value);
        }
    }

    object? IDuiSignal.UntypedValue => _value;
}

public enum DuiListChangeKind
{
    Add,
    Remove,
    Move,
    Replace,
    Reset
}

public sealed class DuiListChange<T>
{
    public DuiListChange(DuiListChangeKind kind, int index, int oldIndex, T? item)
    {
        Kind = kind;
        Index = index;
        OldIndex = oldIndex;
        Item = item;
    }

    public DuiListChangeKind Kind { get; }
    public int Index { get; }
    public int OldIndex { get; }
    public T? Item { get; }
}

public sealed class DuiList<T> : IReadOnlyList<T>
{
    private readonly List<T> _items = new List<T>();

    public event Action<DuiListChange<T>>? Changed;

    public int Count => _items.Count;
    public T this[int index] => _items[index];

    public void Add(T item)
    {
        _items.Add(item);
        Changed?.Invoke(new DuiListChange<T>(DuiListChangeKind.Add, _items.Count - 1, -1, item));
    }

    public bool Remove(T item)
    {
        var index = _items.IndexOf(item);
        if (index < 0)
        {
            return false;
        }

        _items.RemoveAt(index);
        Changed?.Invoke(new DuiListChange<T>(DuiListChangeKind.Remove, index, -1, item));
        return true;
    }

    public void Move(int oldIndex, int newIndex)
    {
        var item = _items[oldIndex];
        _items.RemoveAt(oldIndex);
        _items.Insert(newIndex, item);
        Changed?.Invoke(new DuiListChange<T>(DuiListChangeKind.Move, newIndex, oldIndex, item));
    }

    public void Replace(int index, T item)
    {
        _items[index] = item;
        Changed?.Invoke(new DuiListChange<T>(DuiListChangeKind.Replace, index, -1, item));
    }

    public void Reset(IEnumerable<T> values)
    {
        _items.Clear();
        _items.AddRange(values);
        Changed?.Invoke(new DuiListChange<T>(DuiListChangeKind.Reset, -1, -1, default));
    }

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
