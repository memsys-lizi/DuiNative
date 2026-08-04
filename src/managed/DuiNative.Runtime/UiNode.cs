using System;
using System.Collections.Generic;
using DuiNative.Binary;

namespace DuiNative.Runtime;

public sealed class UiNode
{
    private readonly Dictionary<string, object?> _properties =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    internal UiNode(DuiNodeData definition)
        : this(definition, definition.Id)
    {
    }

    internal UiNode(DuiNodeData definition, int id)
    {
        Id = id;
        Type = definition.Type;
        Source = definition.Source;
        TemplateScope = definition.TemplateScope;
    }

    public int Id { get; }
    public string Type { get; }
    public DuiSourceLocation Source { get; }
    public string? TemplateScope { get; }
    public UiNode? Parent { get; internal set; }
    public IReadOnlyList<UiNode> Children { get; internal set; } = Array.Empty<UiNode>();
    public bool LayoutDirty { get; internal set; } = true;
    public bool VisualDirty { get; internal set; } = true;
    public DuiRect Layout { get; internal set; }

    public object? GetProperty(string name)
    {
        _properties.TryGetValue(name, out var value);
        return value;
    }

    internal bool HasProperty(string name) => _properties.ContainsKey(name);

    internal bool SetProperty(string name, object? value)
    {
        if (_properties.TryGetValue(name, out var existing) && Equals(existing, value))
        {
            return false;
        }

        _properties[name] = value;
        VisualDirty = true;
        if (DuiPropertyMetadata.AffectsLayout(name))
        {
            MarkLayoutDirty();
        }

        return true;
    }

    internal void MarkLayoutDirty()
    {
        for (UiNode? node = this; node != null && !node.LayoutDirty; node = node.Parent)
        {
            node.LayoutDirty = true;
        }
    }

    internal bool IsVisibleInTree()
    {
        for (UiNode? current = this; current != null; current = current.Parent)
        {
            if (!ReferenceEquals(current, this) && current.IsCollapsedContainer())
            {
                return false;
            }
            if (!current.IsLocallyVisible())
            {
                return false;
            }
        }

        return true;
    }

    private bool IsCollapsedContainer()
    {
        if ((Type != "Section" && Type != "NavigationGroup") ||
            !DuiValue.ToBoolean(GetProperty("collapsible")))
        {
            return false;
        }

        return GetProperty("open") is bool open && !open;
    }

    private bool IsLocallyVisible()
    {
        if (GetProperty("visible") is bool visible && !visible)
        {
            return false;
        }

        if (string.Equals(GetProperty("display") as string, "none", StringComparison.Ordinal))
        {
            return false;
        }

        if (Type == "If")
        {
            return DuiValue.ToBoolean(GetProperty("when"));
        }

        if (Type == "Dialog" && GetProperty("open") is bool open && !open)
        {
            return false;
        }

        if (Type != "Case" || Parent?.Type != "Switch")
        {
            return true;
        }

        var selected = Parent.GetProperty("value");
        var isDefault = DuiValue.ToBoolean(GetProperty("default"));
        if (!isDefault)
        {
            return ValuesMatch(GetProperty("value"), selected);
        }

        foreach (var sibling in Parent.Children)
        {
            if (sibling.Type == "Case" && !DuiValue.ToBoolean(sibling.GetProperty("default")) &&
                ValuesMatch(sibling.GetProperty("value"), selected))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ValuesMatch(object? left, object? right)
    {
        if (Equals(left, right)) return true;
        if (IsNumber(left) && IsNumber(right))
        {
            return Convert.ToDecimal(left) == Convert.ToDecimal(right);
        }

        return string.Equals(DuiValue.ToText(left), DuiValue.ToText(right), StringComparison.Ordinal);
    }

    private static bool IsNumber(object? value)
    {
        if (value == null) return false;
        switch (System.Type.GetTypeCode(value.GetType()))
        {
            case TypeCode.Byte:
            case TypeCode.SByte:
            case TypeCode.UInt16:
            case TypeCode.UInt32:
            case TypeCode.UInt64:
            case TypeCode.Int16:
            case TypeCode.Int32:
            case TypeCode.Int64:
            case TypeCode.Decimal:
            case TypeCode.Double:
            case TypeCode.Single:
                return true;
            default:
                return false;
        }
    }
}

public readonly struct DuiRect
{
    public DuiRect(float x, float y, float width, float height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
    public float Right => X + Width;
    public float Bottom => Y + Height;
}

internal static class DuiPropertyMetadata
{
    public static bool AffectsLayout(string name)
    {
        switch (name)
        {
            case "display":
            case "visible":
            case "when":
            case "open":
            case "__virtual-offset-y":
            case "__virtual-row-height":
            case "width":
            case "height":
            case "class":
            case "text":
            case "value":
            case "gap":
            case "padding":
            case "padding-left":
            case "padding-top":
            case "padding-right":
            case "padding-bottom":
            case "margin":
            case "margin-left":
            case "margin-top":
            case "margin-right":
            case "margin-bottom":
            case "flex-direction":
            case "flex-grow":
            case "align-items":
            case "justify-content":
                return true;
            default:
                return false;
        }
    }
}
