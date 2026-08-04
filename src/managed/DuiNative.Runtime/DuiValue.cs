using System;
using System.Globalization;
using System.Text.Json;

namespace DuiNative.Runtime;

public static class DuiValue
{
    public static object? FromJson(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Undefined:
            case JsonValueKind.Null:
                return null;
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.String:
                return element.GetString();
            case JsonValueKind.Number:
                return element.TryGetInt64(out var integer) ? integer : element.GetDouble();
            default:
                return element.Clone();
        }
    }

    public static bool ToBoolean(object? value)
    {
        if (value == null)
        {
            return false;
        }

        if (value is bool boolean)
        {
            return boolean;
        }

        if (value is string text)
        {
            return text.Length != 0;
        }

        return Math.Abs(ToDouble(value)) > double.Epsilon;
    }

    public static double ToDouble(object? value)
    {
        if (value == null)
        {
            return 0;
        }

        return Convert.ToDouble(value, CultureInfo.InvariantCulture);
    }

    public static string ToText(object? value)
    {
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
