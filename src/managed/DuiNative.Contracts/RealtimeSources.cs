using System;
using System.Collections.Generic;

namespace DuiNative.Contracts;

/// <summary>
/// Read-only point source consumed directly by the native plot renderer.
/// Changing Version tells the renderer that point values changed.
/// </summary>
public interface IDuiPlotSource
{
    int Count { get; }
    int Version { get; }
    bool TryGetPoint(int index, out float x, out float y);
}

public readonly struct DuiPlotSeries
{
    public DuiPlotSeries(string id, string label, string color = "")
    {
        Id = id ?? string.Empty;
        Label = label ?? string.Empty;
        Color = color ?? string.Empty;
    }

    public string Id { get; }
    public string Label { get; }
    public string Color { get; }
}

/// <summary>Multiple bounded point sequences rendered on the same axes.</summary>
public interface IDuiMultiPlotSource
{
    int SeriesCount { get; }
    int Version { get; }
    bool TryGetSeries(int seriesIndex, out DuiPlotSeries series);
    int GetPointCount(int seriesIndex);
    bool TryGetPoint(int seriesIndex, int pointIndex, out float x, out float y);
}

public enum DuiLogLevel
{
    Trace,
    Information,
    Warning,
    Error
}

public readonly struct DuiLogEntry
{
    public DuiLogEntry(long id, DuiLogLevel level, string message)
    {
        Id = id;
        Level = level;
        Message = message ?? string.Empty;
    }

    public long Id { get; }
    public DuiLogLevel Level { get; }
    public string Message { get; }
}

/// <summary>
/// Read-only bounded log source. Entries are read only for visible rows.
/// </summary>
public interface IDuiLogSource
{
    int Count { get; }
    int Version { get; }
    bool TryGetEntry(int index, out DuiLogEntry entry);
}

/// <summary>
/// Fixed-capacity circular point buffer. Add from the same thread that renders UI.
/// Old points are overwritten instead of growing managed memory forever.
/// </summary>
public sealed class DuiPlotBuffer : IDuiPlotSource
{
    private readonly float[] _x;
    private readonly float[] _y;
    private int _start;
    private int _count;
    private long _sequence;

    public DuiPlotBuffer(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _x = new float[capacity];
        _y = new float[capacity];
    }

    public int Capacity => _x.Length;
    public int Count => _count;
    public int Version { get; private set; }

    public void Add(float value) => Add(_sequence++, value);

    public void Add(float x, float y)
    {
        var index = (_start + _count) % Capacity;
        if (_count == Capacity)
        {
            index = _start;
            _start = (_start + 1) % Capacity;
        }
        else
        {
            _count++;
        }

        _x[index] = x;
        _y[index] = y;
        Version++;
    }

    public bool TryGetPoint(int index, out float x, out float y)
    {
        if ((uint)index >= (uint)_count)
        {
            x = y = 0;
            return false;
        }

        var actual = (_start + index) % Capacity;
        x = _x[actual];
        y = _y[actual];
        return true;
    }

    public void Clear()
    {
        _start = 0;
        _count = 0;
        Version++;
    }
}

/// <summary>
/// Fixed-capacity multi-series plot. Add from the same thread that renders UI.
/// Each series owns a bounded circular buffer, so memory use cannot grow over time.
/// </summary>
public sealed class DuiMultiPlotBuffer : IDuiMultiPlotSource
{
    private readonly int _capacityPerSeries;
    private readonly List<DuiPlotSeries> _series = new List<DuiPlotSeries>();
    private readonly List<DuiPlotBuffer> _buffers = new List<DuiPlotBuffer>();

    public DuiMultiPlotBuffer(int capacityPerSeries)
    {
        if (capacityPerSeries <= 0) throw new ArgumentOutOfRangeException(nameof(capacityPerSeries));
        _capacityPerSeries = capacityPerSeries;
    }

    public int SeriesCount => _series.Count;
    public int Version { get; private set; }

    public int AddSeries(string id, string label, string color = "")
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A series id is required.", nameof(id));
        for (var index = 0; index < _series.Count; index++)
            if (string.Equals(_series[index].Id, id, StringComparison.Ordinal))
                throw new ArgumentException("A plot series with the same id already exists.", nameof(id));
        _series.Add(new DuiPlotSeries(id, label, color));
        _buffers.Add(new DuiPlotBuffer(_capacityPerSeries));
        Version++;
        return _series.Count - 1;
    }

    public void Add(int seriesIndex, float value)
    {
        Buffer(seriesIndex).Add(value);
        Version++;
    }

    public void Add(int seriesIndex, float x, float y)
    {
        Buffer(seriesIndex).Add(x, y);
        Version++;
    }

    public void Clear(int seriesIndex)
    {
        Buffer(seriesIndex).Clear();
        Version++;
    }

    public bool TryGetSeries(int seriesIndex, out DuiPlotSeries series)
    {
        if ((uint)seriesIndex >= (uint)_series.Count)
        {
            series = default;
            return false;
        }
        series = _series[seriesIndex];
        return true;
    }

    public int GetPointCount(int seriesIndex) =>
        (uint)seriesIndex < (uint)_buffers.Count ? _buffers[seriesIndex].Count : 0;

    public bool TryGetPoint(int seriesIndex, int pointIndex, out float x, out float y)
    {
        if ((uint)seriesIndex >= (uint)_buffers.Count)
        {
            x = y = 0;
            return false;
        }
        return _buffers[seriesIndex].TryGetPoint(pointIndex, out x, out y);
    }

    private DuiPlotBuffer Buffer(int seriesIndex)
    {
        if ((uint)seriesIndex >= (uint)_buffers.Count) throw new ArgumentOutOfRangeException(nameof(seriesIndex));
        return _buffers[seriesIndex];
    }
}

/// <summary>
/// Fixed-capacity circular log buffer. Add from the same thread that renders UI.
/// </summary>
public sealed class DuiLogBuffer : IDuiLogSource
{
    private readonly DuiLogEntry[] _entries;
    private int _start;
    private int _count;
    private long _nextId;

    public DuiLogBuffer(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _entries = new DuiLogEntry[capacity];
    }

    public int Capacity => _entries.Length;
    public int Count => _count;
    public int Version { get; private set; }

    public void Add(string message, DuiLogLevel level = DuiLogLevel.Information)
    {
        var index = (_start + _count) % Capacity;
        if (_count == Capacity)
        {
            index = _start;
            _start = (_start + 1) % Capacity;
        }
        else
        {
            _count++;
        }

        _entries[index] = new DuiLogEntry(_nextId++, level, message);
        Version++;
    }

    public bool TryGetEntry(int index, out DuiLogEntry entry)
    {
        if ((uint)index >= (uint)_count)
        {
            entry = default;
            return false;
        }

        entry = _entries[(_start + index) % Capacity];
        return true;
    }

    public void Clear()
    {
        _start = 0;
        _count = 0;
        Version++;
    }
}

public readonly struct DuiTreeItem
{
    public DuiTreeItem(long id, int depth, string label, bool hasChildren = false, bool expanded = false)
    {
        if (depth < 0) throw new ArgumentOutOfRangeException(nameof(depth));
        Id = id;
        Depth = depth;
        Label = label ?? string.Empty;
        HasChildren = hasChildren;
        Expanded = expanded;
    }

    public long Id { get; }
    public int Depth { get; }
    public string Label { get; }
    public bool HasChildren { get; }
    public bool Expanded { get; }
}

public interface IDuiTreeSource
{
    int Count { get; }
    int Version { get; }
    bool TryGetItem(int index, out DuiTreeItem item);
}

/// <summary>
/// Pre-order tree storage. Child rows immediately follow their parent and carry a larger Depth.
/// </summary>
public sealed class DuiTreeBuffer : IDuiTreeSource
{
    private readonly List<DuiTreeItem> _items = new List<DuiTreeItem>();

    public int Count => _items.Count;
    public int Version { get; private set; }

    public void Add(DuiTreeItem item)
    {
        _items.Add(item);
        Version++;
    }

    public void Reset(IEnumerable<DuiTreeItem> items)
    {
        if (items == null) throw new ArgumentNullException(nameof(items));
        _items.Clear();
        _items.AddRange(items);
        Version++;
    }

    public bool TryGetItem(int index, out DuiTreeItem item)
    {
        if ((uint)index >= (uint)_items.Count)
        {
            item = default;
            return false;
        }
        item = _items[index];
        return true;
    }
}

public readonly struct DuiKeyDefinition
{
    public DuiKeyDefinition(int id, string label)
    {
        Id = id;
        Label = label ?? string.Empty;
    }

    public int Id { get; }
    public string Label { get; }
}

public readonly struct DuiKeyState
{
    public DuiKeyState(int id, string label, bool isDown, long pressCount)
    {
        Id = id;
        Label = label ?? string.Empty;
        IsDown = isDown;
        PressCount = pressCount;
    }

    public int Id { get; }
    public string Label { get; }
    public bool IsDown { get; }
    public long PressCount { get; }
}

public interface IDuiKeySource
{
    int Count { get; }
    int Version { get; }
    bool TryGetKey(int index, out DuiKeyState state);
}

/// <summary>
/// Fixed key set with allocation-free state updates after construction.
/// </summary>
public sealed class DuiKeyBuffer : IDuiKeySource
{
    private readonly DuiKeyState[] _states;
    private readonly Dictionary<int, int> _indices;

    public DuiKeyBuffer(params DuiKeyDefinition[] keys)
    {
        if (keys == null) throw new ArgumentNullException(nameof(keys));
        _states = new DuiKeyState[keys.Length];
        _indices = new Dictionary<int, int>(keys.Length);
        for (var index = 0; index < keys.Length; index++)
        {
            if (_indices.ContainsKey(keys[index].Id))
                throw new ArgumentException("Key ids must be unique.", nameof(keys));
            _indices.Add(keys[index].Id, index);
            _states[index] = new DuiKeyState(keys[index].Id, keys[index].Label, false, 0);
        }
    }

    public int Count => _states.Length;
    public int Version { get; private set; }

    public bool SetDown(int id, bool down)
    {
        if (!_indices.TryGetValue(id, out var index)) return false;
        var current = _states[index];
        if (current.IsDown == down) return false;
        _states[index] = new DuiKeyState(
            current.Id,
            current.Label,
            down,
            current.PressCount + (down ? 1 : 0));
        Version++;
        return true;
    }

    public bool TryGetKey(int index, out DuiKeyState state)
    {
        if ((uint)index >= (uint)_states.Length)
        {
            state = default;
            return false;
        }
        state = _states[index];
        return true;
    }
}
