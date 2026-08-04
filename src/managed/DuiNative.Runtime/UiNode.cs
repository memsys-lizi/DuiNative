using System;
using System.Collections.Generic;
using DuiNative.Binary;

namespace DuiNative.Runtime;

public sealed class UiNode
{
    private readonly Dictionary<string, object?> _properties =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    internal UiNode(DuiNodeData definition)
    {
        Id = definition.Id;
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
