using System;
using System.Collections.Generic;
using DuiNative.Binary;

namespace DuiNative.Runtime;

public sealed class DuiLocalStateStore
{
    private readonly Dictionary<string, object?> _values =
        new Dictionary<string, object?>(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _names =
        new Dictionary<string, string>(StringComparer.Ordinal);

    public DuiLocalStateStore(IEnumerable<DuiLocalStateData> definitions)
    {
        foreach (var definition in definitions)
        {
            _values[definition.Key] = DuiValue.FromJson(definition.InitialValue);
            _names[definition.Name] = definition.Key;
        }
    }

    public event Action<string>? Changed;

    public bool TryGetPath(string path, out object? value)
    {
        const string valueSuffix = ".value";
        if (!path.EndsWith(valueSuffix, StringComparison.Ordinal))
        {
            value = null;
            return false;
        }

        var name = path.Substring(0, path.Length - valueSuffix.Length);
        if (_names.TryGetValue(name, out var key) && _values.TryGetValue(key, out value))
        {
            return true;
        }

        value = null;
        return false;
    }

    public bool SetByName(string name, object? value)
    {
        if (!_names.TryGetValue(name, out var key))
        {
            return false;
        }

        if (Equals(_values[key], value))
        {
            return true;
        }

        _values[key] = value;
        Changed?.Invoke(name + ".value");
        return true;
    }

    public IReadOnlyDictionary<string, object?> Snapshot()
    {
        return new Dictionary<string, object?>(_values, StringComparer.Ordinal);
    }
}
