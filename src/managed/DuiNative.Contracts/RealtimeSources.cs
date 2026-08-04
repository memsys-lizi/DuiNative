using System;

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
