using System;
using System.Collections.Generic;
using System.Globalization;
using DuiNative.Native;
using DuiNative.Runtime;

namespace DuiNative.Renderer.ImGui;

public sealed class DuiImGuiRenderer : IDuiRenderer, IDisposable
{
    private readonly DuiDocumentInstance _instance;
    private readonly DuiNativeContext _native;
    private readonly DuiUtf8String _surfaceId = new DuiUtf8String("##DuiNative.Surface");
    private readonly Dictionary<int, DuiUtf8String> _nodeIds =
        new Dictionary<int, DuiUtf8String>();
    private readonly Dictionary<string, DuiUtf8String> _text =
        new Dictionary<string, DuiUtf8String>(StringComparer.Ordinal);
    private readonly Dictionary<int, DuiUtf8InputBuffer> _inputBuffers =
        new Dictionary<int, DuiUtf8InputBuffer>();

    public DuiImGuiRenderer(
        DuiDocumentInstance instance,
        DuiNativeContext native,
        DuiTheme? theme = null)
    {
        _instance = instance;
        _native = native;
        Theme = theme ?? new DuiTheme();
        foreach (var node in instance.Nodes)
        {
            _nodeIds[node.Id] = new DuiUtf8String("##dui-" + node.Id);
        }
        _instance.NodeRemoved += OnNodeRemoved;
    }

    public DuiTheme Theme { get; }

    public void Render(IReadOnlyList<UiNode> roots, DuiRenderContext context)
    {
        _native.BeginFrame(context.Width, context.Height, context.DeltaTime, context.Scale);
        if (_native.BeginSurface(_surfaceId, 0, 0, context.Width, context.Height))
        {
            _native.DrawFilledRect(0, 0, context.Width, context.Height, Theme.Backdrop, 0);
            foreach (var root in roots)
            {
                RenderNode(root);
            }
        }

        _native.EndSurface();
        _native.EndFrame();
    }

    public void Dispose()
    {
        _instance.NodeRemoved -= OnNodeRemoved;
        _surfaceId.Dispose();
        foreach (var value in _nodeIds.Values)
        {
            value.Dispose();
        }

        foreach (var value in _text.Values)
        {
            value.Dispose();
        }

        _nodeIds.Clear();
        _text.Clear();
        foreach (var value in _inputBuffers.Values) value.Dispose();
        _inputBuffers.Clear();
    }

    private void OnNodeRemoved(int id)
    {
        if (_nodeIds.TryGetValue(id, out var value))
        {
            value.Dispose();
            _nodeIds.Remove(id);
        }
        if (_inputBuffers.TryGetValue(id, out var buffer))
        {
            buffer.Dispose();
            _inputBuffers.Remove(id);
        }
    }

    private void RenderNode(UiNode node, float offsetX = 0, float offsetY = 0)
    {
        if (!IsVisible(node))
        {
            return;
        }

        var rect = Offset(node.Layout, offsetX, offsetY);
        _native.PushId(node.Id);
        _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Bottom, Background(node), Radius(node));
        if (NeedsBorder(node.Type))
        {
            _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Border(node), Radius(node), BorderWidth(node));
        }

        if (node.Type == "VirtualList")
        {
            RenderVirtualList(node, rect);
            node.VisualDirty = false;
            _native.PopId();
            return;
        }

        switch (node.Type)
        {
            case "Text":
            case "Value":
            case "Breadcrumb":
            case "ErrorText":
                DrawText(node, rect.X + 4, rect.Y + 3);
                break;
            case "Button":
                DrawButton(node, rect);
                break;
            case "Toggle":
                DrawToggle(node, rect);
                break;
            case "Slider":
                DrawSlider(node, rect);
                break;
            case "SearchBar":
            case "TextInput":
                DrawTextInput(node, rect);
                break;
            case "NumberInput":
            case "Select":
            case "ColorPicker":
                DrawField(node, rect);
                break;
            case "Page":
            case "Section":
            case "Sidebar":
            case "NavigationGroup":
                DrawHeading(node, rect);
                break;
        }

        foreach (var child in node.Children)
        {
            RenderNode(child, offsetX, offsetY);
        }

        node.VisualDirty = false;
        _native.PopId();
    }

    private void RenderVirtualList(UiNode node, DuiRect rect)
    {
        var contentHeight = Number(node.GetProperty("__virtual-content-height"), 0);
        var visible = _native.BeginVirtualList(
            NodeId(node.Id),
            rect.X,
            rect.Y,
            rect.Width,
            rect.Height,
            contentHeight,
            out var contentX,
            out var contentY,
            out var scrollY);
        _instance.SetVirtualViewport(node, scrollY, rect.Height);
        if (visible)
        {
            var offsetX = contentX - rect.X;
            var offsetY = contentY - rect.Y;
            foreach (var child in node.Children) RenderNode(child, offsetX, offsetY);
        }

        _native.EndVirtualList();
    }

    private void DrawButton(UiNode node, DuiRect rect)
    {
        _native.SetCursor(rect.X, rect.Y);
        var clicked = _native.InvisibleButton(NodeId(node.Id), rect.Width, rect.Height);
        var background = _native.ItemActive
            ? Theme.AccentMuted
            : _native.ItemHovered ? Theme.BorderHover : Theme.PanelRaised;
        _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Bottom, background, Theme.Radius);
        _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.Border, Theme.Radius, 1);
        DrawText(node, rect.X + 12, rect.Y + 9);
        if (clicked)
        {
            _instance.Invoke(node, "onClick");
        }
    }

    private void DrawToggle(UiNode node, DuiRect rect)
    {
        var value = DuiValue.ToBoolean(node.GetProperty("value") ?? node.GetProperty("checked"));
        _native.SetCursor(rect.X, rect.Y);
        var clicked = _native.InvisibleButton(NodeId(node.Id), rect.Width, rect.Height);
        var size = Math.Min(20, rect.Height - 8);
        var x = rect.X + 4;
        var y = rect.Y + (rect.Height - size) * 0.5f;
        _native.DrawFilledRect(x, y, x + size, y + size, value ? Theme.Accent : Theme.PanelRaised, 4);
        _native.DrawRect(x, y, x + size, y + size, _native.ItemHovered ? Theme.BorderHover : Theme.Border, 4, 1);
        if (value)
        {
            _native.DrawLine(x + 5, y + 10, x + 9, y + 14, Theme.Panel, 2);
            _native.DrawLine(x + 9, y + 14, x + 16, y + 6, Theme.Panel, 2);
        }

        DrawText(node, x + size + 10, rect.Y + 8);
        if (clicked)
        {
            _instance.Invoke(node, "onChange", !value);
        }
    }

    private void DrawSlider(UiNode node, DuiRect rect)
    {
        var value = Convert.ToSingle(node.GetProperty("value") ?? 0, CultureInfo.InvariantCulture);
        var minimum = Convert.ToSingle(node.GetProperty("min") ?? 0, CultureInfo.InvariantCulture);
        var maximum = Convert.ToSingle(node.GetProperty("max") ?? 1, CultureInfo.InvariantCulture);
        var label = TextOf(node);
        if (label.Length != 0)
        {
            _native.DrawText(rect.X + 4, rect.Y + 2, Theme.MutedText, Utf8(label));
        }

        if (_native.Slider(NodeId(node.Id), rect.X + 150, rect.Y + 2, Math.Max(40, rect.Width - 154), minimum, maximum, ref value))
        {
            _instance.Invoke(node, "onChange", value);
        }
    }

    private void DrawField(UiNode node, DuiRect rect)
    {
        _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.Border, Theme.Radius, 1);
        DrawText(node, rect.X + 10, rect.Y + 8);
    }

    private void DrawTextInput(UiNode node, DuiRect rect)
    {
        if (!_inputBuffers.TryGetValue(node.Id, out var buffer))
        {
            buffer = new DuiUtf8InputBuffer();
            _inputBuffers.Add(node.Id, buffer);
        }

        buffer.Set(DuiValue.ToText(node.GetProperty("value")));
        if (_native.InputText(NodeId(node.Id), rect.X, rect.Y, rect.Width, buffer))
        {
            _instance.Invoke(node, "onChange", buffer.ReadChanged());
        }
    }

    private void DrawHeading(UiNode node, DuiRect rect)
    {
        var heading = node.GetProperty("title");
        if (heading != null)
        {
            _native.DrawText(rect.X + 12, rect.Y + 8, Theme.Text, Utf8(DuiValue.ToText(heading)));
        }
    }

    private void DrawText(UiNode node, float x, float y)
    {
        var value = TextOf(node);
        if (value.Length != 0)
        {
            _native.DrawText(x, y, node.Type == "ErrorText" ? Theme.Error : Foreground(node), Utf8(value));
        }
    }

    private string TextOf(UiNode node)
    {
        return DuiValue.ToText(
            node.GetProperty("text") ??
            node.GetProperty("label") ??
            node.GetProperty("value"));
    }

    private DuiUtf8String Utf8(string value)
    {
        if (!_text.TryGetValue(value, out var encoded))
        {
            encoded = new DuiUtf8String(value);
            _text.Add(value, encoded);
        }

        return encoded;
    }

    private DuiUtf8String NodeId(int id)
    {
        if (!_nodeIds.TryGetValue(id, out var value))
        {
            value = new DuiUtf8String("##dui-" + id);
            _nodeIds.Add(id, value);
        }

        return value;
    }

    private static bool IsVisible(UiNode node)
    {
        return node.IsVisibleInTree();
    }

    private uint Background(UiNode node)
    {
        if (TryColor(node.GetProperty("background-color") ?? node.GetProperty("background"), out var styled))
        {
            return styled;
        }
        switch (node.Type)
        {
            case "Sidebar": return Theme.Panel;
            case "Page": return Theme.Panel;
            case "Section": return Theme.PanelRaised;
            default: return 0;
        }
    }

    private uint Foreground(UiNode node) =>
        TryColor(node.GetProperty("color"), out var value) ? value : Theme.Text;

    private uint Border(UiNode node) =>
        TryColor(node.GetProperty("border-color"), out var value) ? value : Theme.Border;

    private float Radius(UiNode node) => Number(node.GetProperty("border-radius"), Theme.Radius);
    private float BorderWidth(UiNode node) => Number(node.GetProperty("border-width"), 1);

    private static float Number(object? value, float fallback)
    {
        if (value == null) return fallback;
        return Convert.ToSingle(value, CultureInfo.InvariantCulture);
    }

    private static DuiRect Offset(DuiRect value, float x, float y) =>
        new DuiRect(value.X + x, value.Y + y, value.Width, value.Height);

    private static bool TryColor(object? value, out uint color)
    {
        color = 0;
        if (!(value is string text)) return false;
        text = text.Trim();
        if (text.StartsWith("#", StringComparison.Ordinal) && (text.Length == 7 || text.Length == 9))
        {
            if (!uint.TryParse(text.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgba)) return false;
            var r = (rgba >> (text.Length == 9 ? 24 : 16)) & 0xff;
            var g = (rgba >> (text.Length == 9 ? 16 : 8)) & 0xff;
            var b = (rgba >> (text.Length == 9 ? 8 : 0)) & 0xff;
            var a = text.Length == 9 ? rgba & 0xff : 0xff;
            color = (a << 24) | (b << 16) | (g << 8) | r;
            return true;
        }
        if (text.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase) && text.EndsWith(")", StringComparison.Ordinal))
        {
            var parts = text.Substring(5, text.Length - 6).Split(',');
            if (parts.Length != 4 ||
                !byte.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var r) ||
                !byte.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var g) ||
                !byte.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var b) ||
                !float.TryParse(parts[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var alpha)) return false;
            var a = (uint)Math.Max(0, Math.Min(255, (int)Math.Round(alpha * 255)));
            color = (a << 24) | ((uint)b << 16) | ((uint)g << 8) | r;
            return true;
        }
        return false;
    }

    private static bool NeedsBorder(string type) =>
        type == "Sidebar" || type == "Page" || type == "Section";
}
