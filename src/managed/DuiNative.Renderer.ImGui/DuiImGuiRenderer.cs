using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using DuiNative.Contracts;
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
    private readonly Dictionary<int, SelectOptionCache> _selectOptions =
        new Dictionary<int, SelectOptionCache>();
    private readonly Dictionary<int, MenuItemCache> _menuItems =
        new Dictionary<int, MenuItemCache>();
    private readonly Dictionary<int, ContextMenuState> _contextMenus =
        new Dictionary<int, ContextMenuState>();
    private readonly Dictionary<int, ColorEditorState> _colorEditors =
        new Dictionary<int, ColorEditorState>();
    private readonly Dictionary<int, MultiSelectState> _multiSelectStates =
        new Dictionary<int, MultiSelectState>();
    private readonly Dictionary<int, LogRenderCache> _logCaches =
        new Dictionary<int, LogRenderCache>();
    private readonly Dictionary<int, TableColumnCache> _tableColumns =
        new Dictionary<int, TableColumnCache>();
    private readonly Dictionary<int, TableRenderCache> _tableCaches =
        new Dictionary<int, TableRenderCache>();
    private readonly Dictionary<int, TreeRenderCache> _treeCaches =
        new Dictionary<int, TreeRenderCache>();
    private readonly Dictionary<int, KeyRenderCache> _keyCaches =
        new Dictionary<int, KeyRenderCache>();
    private float _elapsedTime;
    private float _viewportWidth;
    private float _viewportHeight;
    private int _keyCaptureNodeId = -1;
    private string? _pendingTooltipText;
    private DuiRect _pendingTooltipTarget;
    private UiNode? _activeModal;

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
        _elapsedTime += Math.Max(0, context.DeltaTime);
        _viewportWidth = context.Width;
        _viewportHeight = context.Height;
        _pendingTooltipText = null;
        _activeModal = FindLastVisibleDialog(roots);
        _native.BeginFrame(context.Width, context.Height, context.DeltaTime, context.Scale);
        if (_native.BeginSurface(_surfaceId, 0, 0, context.Width, context.Height))
        {
            // The surface covers the viewport so it can receive input, but it must
            // stay transparent. A page is responsible for drawing its own background
            // (for example, the Showcase draws a centered floating window). Drawing
            // Theme.Backdrop here made every page look like it had a dark mask over
            // the game and made a small-window page impossible.
            if (_activeModal != null) _native.BeginDisabled(true);
            foreach (var root in roots)
            {
                RenderNode(root);
            }
            if (_activeModal != null) _native.EndDisabled();
            var toastIndex = 0;
            foreach (var root in roots)
            {
                RenderOverlayTree(root, ref toastIndex);
            }
            DrawPendingTooltip();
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
        _selectOptions.Clear();
        _menuItems.Clear();
        _contextMenus.Clear();
        _colorEditors.Clear();
        _multiSelectStates.Clear();
        foreach (var value in _logCaches.Values) value.Dispose();
        _logCaches.Clear();
        _tableColumns.Clear();
        foreach (var value in _tableCaches.Values) value.Dispose();
        _tableCaches.Clear();
        foreach (var value in _treeCaches.Values) value.Dispose();
        _treeCaches.Clear();
        foreach (var value in _keyCaches.Values) value.Dispose();
        _keyCaches.Clear();
        if (_native.KeyCaptureActive) _native.CancelKeyCapture();
        _keyCaptureNodeId = -1;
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
        _selectOptions.Remove(id);
        _menuItems.Remove(id);
        _contextMenus.Remove(id);
        _colorEditors.Remove(id);
        _multiSelectStates.Remove(id);
        if (_logCaches.TryGetValue(id, out var logCache))
        {
            logCache.Dispose();
            _logCaches.Remove(id);
        }
        _tableColumns.Remove(id);
        if (_tableCaches.TryGetValue(id, out var tableCache))
        {
            tableCache.Dispose();
            _tableCaches.Remove(id);
        }
        if (_treeCaches.TryGetValue(id, out var treeCache))
        {
            treeCache.Dispose();
            _treeCaches.Remove(id);
        }
        if (_keyCaches.TryGetValue(id, out var keyCache))
        {
            keyCache.Dispose();
            _keyCaches.Remove(id);
        }
        if (_keyCaptureNodeId == id)
        {
            _native.CancelKeyCapture();
            _keyCaptureNodeId = -1;
        }
    }

    private void RenderNode(UiNode node, float offsetX = 0, float offsetY = 0)
    {
        if (node.Type == "Dialog" || node.Type == "Toast")
        {
            return;
        }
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
            case "RangeSlider":
                DrawRangeSlider(node, rect);
                break;
            case "SearchBar":
            case "TextInput":
                DrawTextInput(node, rect);
                break;
            case "NumberInput":
                DrawNumberInput(node, rect);
                break;
            case "Select":
                DrawSelect(node, rect);
                break;
            case "MultiSelect":
                DrawMultiSelect(node, rect);
                break;
            case "ColorPicker":
                DrawColorPicker(node, rect);
                break;
            case "KeyCapture":
                DrawKeyCapture(node, rect);
                break;
            case "FilePicker":
                DrawFilePicker(node, rect);
                break;
            case "MenuButton":
                DrawMenuButton(node, rect);
                break;
            case "Progress":
                DrawProgress(node, rect);
                break;
            case "Spinner":
                DrawSpinner(node, rect);
                break;
            case "EmptyState":
                DrawEmptyState(node, rect);
                break;
            case "Plot":
                DrawPlot(node, rect);
                break;
            case "LogViewer":
                DrawLogViewer(node, rect);
                break;
            case "Table":
                DrawTable(node, rect);
                break;
            case "Tree":
                DrawTree(node, rect);
                break;
            case "KeyViewer":
                DrawKeyViewer(node, rect);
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

        if (_activeModal == null && node.Type == "ContextMenu" &&
            _native.IsMouseHovering(rect.X, rect.Y, rect.Right, rect.Bottom) &&
            _native.IsMouseClicked(1))
        {
            _native.GetMousePosition(out var mouseX, out var mouseY);
            _contextMenus[node.Id] = new ContextMenuState(mouseX, mouseY);
        }

        if (_activeModal == null && node.Type == "Tooltip" &&
            _native.IsMouseHovering(rect.X, rect.Y, rect.Right, rect.Bottom))
        {
            _pendingTooltipText = DuiValue.ToText(node.GetProperty("text"));
            _pendingTooltipTarget = rect;
        }

        node.VisualDirty = false;
        _native.PopId();
    }

    private void RenderOverlayTree(UiNode node, ref int toastIndex)
    {
        if (node.Type == "Dialog")
        {
            if (ReferenceEquals(node, _activeModal)) RenderDialog(node);
            return;
        }
        if (node.Type == "Toast")
        {
            RenderToast(node, toastIndex++);
            return;
        }
        if (node.Type == "ContextMenu")
        {
            if (_activeModal == null) RenderContextMenu(node);
        }
        foreach (var child in node.Children) RenderOverlayTree(child, ref toastIndex);
    }

    private void RenderDialog(UiNode node)
    {
        if (!IsVisible(node)) return;
        var width = Math.Max(280, Math.Min(node.Layout.Width, _viewportWidth - 40));
        var height = Math.Max(160, Math.Min(node.Layout.Height, _viewportHeight - 40));
        var x = (_viewportWidth - width) * 0.5f;
        var y = (_viewportHeight - height) * 0.5f;
        var offsetX = x - node.Layout.X;
        var offsetY = y - node.Layout.Y;

        _native.PushId(node.Id);
        _native.DrawFilledRect(0, 0, _viewportWidth, _viewportHeight, DuiTheme.Color(0, 0, 0, 150), 0);
        var closeOnBackdrop = DuiValue.ToBoolean(node.GetProperty("closeOnBackdrop"));
        var backdropClicked = closeOnBackdrop && _native.IsMouseClicked(0) &&
            !_native.IsMouseHovering(x, y, x + width, y + height);
        _native.DrawFilledRect(x, y, x + width, y + height, Theme.Panel, Theme.Radius + 2);
        _native.DrawRect(x, y, x + width, y + height, Theme.BorderHover, Theme.Radius + 2, 1);

        var title = DuiValue.ToText(node.GetProperty("title"));
        if (title.Length != 0) _native.DrawText(x + 18, y + 14, Theme.Text, Utf8(title));
        _native.PushId(-2);
        _native.SetCursor(x + width - 42, y + 8);
        var closeClicked = _native.InvisibleButton(NodeId(node.Id), 32, 30);
        var closeColor = _native.ItemHovered ? Theme.Accent : Theme.MutedText;
        _native.DrawLine(x + width - 32, y + 17, x + width - 20, y + 29, closeColor, 2);
        _native.DrawLine(x + width - 20, y + 17, x + width - 32, y + 29, closeColor, 2);
        _native.PopId();

        foreach (var child in node.Children) RenderNode(child, offsetX, offsetY);
        if (closeClicked || backdropClicked || _native.IsKeyPressed(526))
        {
            _instance.Invoke(node, "onClose");
        }
        _native.PopId();
    }

    private static UiNode? FindLastVisibleDialog(IReadOnlyList<UiNode> roots)
    {
        UiNode? result = null;
        foreach (var root in roots) FindLastVisibleDialog(root, ref result);
        return result;
    }

    private static void FindLastVisibleDialog(UiNode node, ref UiNode? result)
    {
        if (!IsVisible(node)) return;
        if (node.Type == "Dialog") result = node;
        foreach (var child in node.Children) FindLastVisibleDialog(child, ref result);
    }

    private void RenderToast(UiNode node, int index)
    {
        if (!IsVisible(node)) return;
        var width = Math.Max(240, Math.Min(node.Layout.Width, _viewportWidth - 40));
        var height = Math.Max(64, node.Layout.Height);
        var x = _viewportWidth - width - 20;
        var y = 20 + index * (height + 10);
        var accent = ToastColor(DuiValue.ToText(node.GetProperty("kind")));

        _native.PushId(node.Id);
        _native.DrawFilledRect(x, y, x + width, y + height, Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(x, y, x + width, y + height, Theme.Border, Theme.Radius, 1);
        _native.DrawFilledRect(x, y, x + 4, y + height, accent, Theme.Radius);
        var title = DuiValue.ToText(node.GetProperty("title"));
        var text = DuiValue.ToText(node.GetProperty("text"));
        if (title.Length != 0) _native.DrawText(x + 16, y + 10, Theme.Text, Utf8(title));
        if (text.Length != 0) _native.DrawText(x + 16, y + (title.Length == 0 ? 20 : 35), Theme.MutedText, Utf8(text));
        if (node.GetProperty("onDismiss") != null)
        {
            _native.SetCursor(x + width - 34, y + 8);
            if (_native.InvisibleButton(NodeId(node.Id), 26, 26)) _instance.Invoke(node, "onDismiss");
            _native.DrawLine(x + width - 27, y + 15, x + width - 17, y + 25, Theme.MutedText, 2);
            _native.DrawLine(x + width - 17, y + 15, x + width - 27, y + 25, Theme.MutedText, 2);
        }
        _native.PopId();
    }

    private uint ToastColor(string kind)
    {
        switch (kind)
        {
            case "error": return Theme.Error;
            case "warning": return DuiTheme.Color(255, 190, 80, 255);
            case "success": return Theme.Accent;
            default: return Theme.BorderHover;
        }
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
        var bound = node.GetProperty("onClick") as DuiBoundCommand;
        var command = bound?.Command;
        var pending = DuiValue.ToBoolean(node.GetProperty("loading")) || (command?.Pending ?? false);
        var canCancel = pending && DuiValue.ToBoolean(node.GetProperty("cancelWhenPending")) && command != null;
        var disabled = IsDisabled(node) || (command != null && !command.CanExecute) || (pending && !canCancel);
        _native.BeginDisabled(disabled);
        _native.SetCursor(rect.X, rect.Y);
        var clicked = _native.InvisibleButton(NodeId(node.Id), rect.Width, rect.Height);
        var background = _native.ItemActive
            ? Theme.AccentMuted
            : _native.ItemHovered ? Theme.BorderHover : Theme.PanelRaised;
        _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Bottom, background, Theme.Radius);
        _native.DrawRect(
            rect.X, rect.Y, rect.Right, rect.Bottom,
            command?.Error != null ? Theme.Error : pending ? Theme.Accent : Theme.Border,
            Theme.Radius,
            command?.Error != null || pending ? 2 : 1);
        DrawText(node, rect.X + 12, rect.Y + 9, disabled);
        if (pending)
        {
            _native.DrawSpinner(rect.Right - 20, rect.Y + rect.Height * 0.5f, 7, 2, _elapsedTime, Theme.Accent);
        }
        if (command?.Progress is double progress)
        {
            var fraction = (float)Math.Max(0, Math.Min(1, progress));
            _native.DrawFilledRect(
                rect.X + 2,
                rect.Bottom - 4,
                rect.X + 2 + (rect.Width - 4) * fraction,
                rect.Bottom - 2,
                Theme.Accent,
                1);
        }
        _native.EndDisabled();
        if (clicked && !disabled)
        {
            if (canCancel) command!.Cancel();
            else _instance.Invoke(node, "onClick");
        }
    }

    private void DrawToggle(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        _native.BeginDisabled(disabled);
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

        DrawText(node, x + size + 10, rect.Y + 8, disabled);
        _native.EndDisabled();
        if (clicked && !disabled)
        {
            _instance.Invoke(node, "onChange", !value);
        }
    }

    private void DrawSlider(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var value = Convert.ToSingle(node.GetProperty("value") ?? 0, CultureInfo.InvariantCulture);
        var minimum = Convert.ToSingle(node.GetProperty("min") ?? 0, CultureInfo.InvariantCulture);
        var maximum = Convert.ToSingle(node.GetProperty("max") ?? 1, CultureInfo.InvariantCulture);
        var label = TextOf(node);
        if (label.Length != 0)
        {
            _native.DrawText(rect.X + 4, rect.Y + 2, Theme.MutedText, Utf8(label));
        }

        _native.BeginDisabled(disabled);
        var changed = _native.Slider(NodeId(node.Id), rect.X + 150, rect.Y + 2, Math.Max(40, rect.Width - 154), minimum, maximum, ref value);
        _native.EndDisabled();
        if (changed && !disabled)
        {
            _instance.Invoke(node, "onChange", value);
        }
    }

    private void DrawNumberInput(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var value = Number(node.GetProperty("value"), 0);
        var step = Number(node.GetProperty("step"), 1);
        DrawFieldLabel(node, rect, disabled);
        _native.BeginDisabled(disabled);
        var changed = _native.InputNumber(
            NodeId(node.Id), rect.X + 150, rect.Y + 2, Math.Max(40, rect.Width - 154), step, ref value);
        _native.EndDisabled();
        if (changed && !disabled)
        {
            var minimum = Number(node.GetProperty("min"), float.MinValue);
            var maximum = Number(node.GetProperty("max"), float.MaxValue);
            _instance.Invoke(node, "onChange", Math.Max(minimum, Math.Min(maximum, value)));
        }
    }

    private void DrawRangeSlider(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var minimum = Number(node.GetProperty("min"), 0);
        var maximum = Number(node.GetProperty("max"), 1);
        var speed = Number(node.GetProperty("step"), Math.Max(0.001f, (maximum - minimum) / 100));
        TryRange(node.GetProperty("value"), out var lower, out var upper);
        lower = Math.Max(minimum, Math.Min(maximum, lower));
        upper = Math.Max(lower, Math.Min(maximum, upper));
        DrawFieldLabel(node, rect, disabled);
        _native.BeginDisabled(disabled);
        var changed = _native.RangeSlider(
            NodeId(node.Id),
            rect.X + 150,
            rect.Y + 2,
            Math.Max(40, rect.Width - 154),
            speed,
            minimum,
            maximum,
            ref lower,
            ref upper);
        _native.EndDisabled();
        if (changed && !disabled)
        {
            _instance.Invoke(node, "onChange", new[] { lower, upper });
        }
    }

    private void DrawSelect(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var options = OptionsOf(node);
        var current = node.GetProperty("value");
        var preview = string.Empty;
        for (var index = 0; index < options.Items.Count; index++)
        {
            if (ValuesEqual(options.Items[index].Value, current))
            {
                preview = options.Items[index].Label;
                break;
            }
        }
        if (preview.Length == 0) preview = DuiValue.ToText(current);

        DrawFieldLabel(node, rect, disabled);
        _native.BeginDisabled(disabled);
        if (_native.BeginCombo(
            NodeId(node.Id), rect.X + 150, rect.Y + 2, Math.Max(40, rect.Width - 154), Utf8(preview)))
        {
            for (var index = 0; index < options.Items.Count; index++)
            {
                var item = options.Items[index];
                var selected = ValuesEqual(item.Value, current);
                if (_native.ComboItem(Utf8(item.Label), index, selected) && !disabled)
                {
                    _instance.Invoke(node, "onChange", item.Value);
                }
            }
            _native.EndCombo();
        }
        _native.EndDisabled();
    }

    private void DrawColorPicker(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var source = DuiValue.ToText(node.GetProperty("value"));
        if (!_colorEditors.TryGetValue(node.Id, out var state))
        {
            state = new ColorEditorState();
            _colorEditors.Add(node.Id, state);
        }
        if (!string.Equals(state.Source, source, StringComparison.Ordinal))
        {
            state.Source = source;
            if (!TryColorChannels(source, out state.Red, out state.Green, out state.Blue, out state.Alpha))
            {
                state.Red = state.Green = state.Blue = state.Alpha = 1;
            }
        }

        DrawFieldLabel(node, rect, disabled);
        _native.BeginDisabled(disabled);
        var changed = _native.ColorEdit(
            NodeId(node.Id), rect.X + 150, rect.Y + 2, Math.Max(40, rect.Width - 154),
            ref state.Red, ref state.Green, ref state.Blue, ref state.Alpha);
        _native.EndDisabled();
        if (changed && !disabled)
        {
            var next = ColorText(state.Red, state.Green, state.Blue, state.Alpha);
            state.Source = next;
            _instance.Invoke(node, "onChange", next);
        }
    }

    private void DrawMultiSelect(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var options = OptionsOf(node);
        var selected = MultiSelectionOf(node);
        var preview = selected.Preview;
        if (preview.Length == 0)
        {
            preview = DuiValue.ToText(node.GetProperty("placeholder"));
            if (preview.Length == 0) preview = "请选择";
        }

        DrawFieldLabel(node, rect, disabled);
        _native.BeginDisabled(disabled);
        if (_native.BeginCombo(
            NodeId(node.Id), rect.X + 150, rect.Y + 2, Math.Max(40, rect.Width - 154), Utf8(preview)))
        {
            for (var index = 0; index < options.Items.Count; index++)
            {
                var item = options.Items[index];
                var value = DuiValue.ToText(item.Value);
                var isSelected = selected.Values.Contains(value);
                if (_native.ComboItem(Utf8(item.Label), index, isSelected, true) && !disabled)
                {
                    var next = new List<string>(selected.OrderedValues);
                    if (isSelected) next.Remove(value);
                    else next.Add(value);
                    _instance.Invoke(node, "onChange", next.ToArray());
                }
            }
            _native.EndCombo();
        }
        _native.EndDisabled();
    }

    private void DrawProgress(UiNode node, DuiRect rect)
    {
        var minimum = Number(node.GetProperty("min"), 0);
        var maximum = Number(node.GetProperty("max"), 1);
        var value = Number(node.GetProperty("value"), minimum);
        var range = Math.Max(float.Epsilon, maximum - minimum);
        var fraction = Math.Max(0, Math.Min(1, (value - minimum) / range));
        var barX = rect.X + 4;
        var barY = rect.Y + rect.Height - 8;
        _native.DrawFilledRect(barX, barY, rect.Right - 4, barY + 5, Theme.PanelRaised, 3);
        _native.DrawFilledRect(barX, barY, barX + (rect.Width - 8) * fraction, barY + 5, Theme.Accent, 3);
        DrawText(node, rect.X + 4, rect.Y + 1);
    }

    private void DrawSpinner(UiNode node, DuiRect rect)
    {
        var radius = Math.Max(4, Math.Min(rect.Width, rect.Height) * 0.28f);
        _native.DrawSpinner(
            rect.X + rect.Width * 0.5f,
            rect.Y + rect.Height * 0.5f,
            radius,
            Math.Max(2, radius * 0.18f),
            _elapsedTime,
            Foreground(node) == Theme.Text ? Theme.Accent : Foreground(node));
    }

    private void DrawPlot(UiNode node, DuiRect rect)
    {
        _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.Border, Theme.Radius, 1);
        var single = node.GetProperty("source") as IDuiPlotSource;
        var multiple = node.GetProperty("source") as IDuiMultiPlotSource;
        var seriesCount = multiple?.SeriesCount ?? (single == null ? 0 : 1);
        if (seriesCount == 0 || TotalPlotPointCount(single, multiple, seriesCount) == 0)
        {
            _native.DrawText(rect.X + 12, rect.Y + 10, Theme.MutedText, Utf8("暂无曲线数据"));
            return;
        }

        var label = DuiValue.ToText(node.GetProperty("label"));
        var hasLegend = multiple != null && seriesCount > 1;
        var top = rect.Y + (label.Length == 0 ? 8 : 28) + (hasLegend ? 22 : 0);
        if (label.Length != 0) _native.DrawText(rect.X + 10, rect.Y + 7, Theme.Text, Utf8(label));
        if (hasLegend) DrawPlotLegend(multiple!, rect, seriesCount, label.Length == 0 ? rect.Y + 7 : rect.Y + 29);
        var left = rect.X + 10;
        var right = rect.Right - 10;
        var bottom = rect.Bottom - 10;
        var minimumX = float.MaxValue;
        var maximumX = float.MinValue;
        var minimumY = float.MaxValue;
        var maximumY = float.MinValue;
        for (var seriesIndex = 0; seriesIndex < seriesCount; seriesIndex++)
        {
            var pointCount = PlotPointCount(single, multiple, seriesIndex);
            for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                if (!TryPlotPoint(single, multiple, seriesIndex, pointIndex, out var x, out var y)) continue;
                minimumX = Math.Min(minimumX, x);
                maximumX = Math.Max(maximumX, x);
                minimumY = Math.Min(minimumY, y);
                maximumY = Math.Max(maximumY, y);
            }
        }
        if (minimumX == float.MaxValue) return;
        if (Math.Abs(maximumX - minimumX) < float.Epsilon) maximumX = minimumX + 1;
        if (Math.Abs(maximumY - minimumY) < float.Epsilon)
        {
            minimumY -= 0.5f;
            maximumY += 0.5f;
        }
        for (var line = 0; line <= 4; line++)
        {
            var y = top + (bottom - top) * line / 4f;
            _native.DrawLine(left, y, right, y, Theme.Border, 1);
        }

        var mouseOverPlot = _native.IsMouseHovering(left, top, right, bottom);
        var mouseX = 0f;
        if (mouseOverPlot) _native.GetMousePosition(out mouseX, out _);
        var nearestDistance = float.MaxValue;
        var nearestDrawX = 0f;
        var nearestDrawY = 0f;
        var nearestX = 0f;
        var nearestY = 0f;
        var nearestSeries = 0;
        for (var seriesIndex = 0; seriesIndex < seriesCount; seriesIndex++)
        {
            var color = PlotSeriesColor(multiple, seriesIndex);
            var hasPrevious = false;
            var previousX = 0f;
            var previousY = 0f;
            var pointCount = PlotPointCount(single, multiple, seriesIndex);
            for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                if (!TryPlotPoint(single, multiple, seriesIndex, pointIndex, out var x, out var y)) continue;
                var drawX = left + (x - minimumX) / (maximumX - minimumX) * (right - left);
                var drawY = bottom - (y - minimumY) / (maximumY - minimumY) * (bottom - top);
                if (hasPrevious) _native.DrawLine(previousX, previousY, drawX, drawY, color, 2);
                previousX = drawX;
                previousY = drawY;
                hasPrevious = true;
                if (mouseOverPlot)
                {
                    var distance = Math.Abs(drawX - mouseX);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestDrawX = drawX;
                        nearestDrawY = drawY;
                        nearestX = x;
                        nearestY = y;
                        nearestSeries = seriesIndex;
                    }
                }
            }
        }
        if (mouseOverPlot && nearestDistance != float.MaxValue)
        {
            _native.DrawLine(nearestDrawX, top, nearestDrawX, bottom, Theme.BorderHover, 1);
            _native.DrawFilledRect(nearestDrawX - 4, nearestDrawY - 4, nearestDrawX + 4, nearestDrawY + 4, PlotSeriesColor(multiple, nearestSeries), 4);
            var seriesLabel = PlotSeriesLabel(multiple, nearestSeries);
            _pendingTooltipText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}X: {1:0.###}   Y: {2:0.###}",
                seriesLabel.Length == 0 ? string.Empty : seriesLabel + "   ",
                nearestX,
                nearestY);
            _pendingTooltipTarget = new DuiRect(nearestDrawX - 2, nearestDrawY - 2, 4, 4);
        }
    }

    private static int TotalPlotPointCount(IDuiPlotSource? single, IDuiMultiPlotSource? multiple, int seriesCount)
    {
        if (single != null) return single.Count;
        var count = 0;
        for (var index = 0; index < seriesCount; index++) count += multiple!.GetPointCount(index);
        return count;
    }

    private static int PlotPointCount(IDuiPlotSource? single, IDuiMultiPlotSource? multiple, int seriesIndex) =>
        single != null ? single.Count : multiple!.GetPointCount(seriesIndex);

    private static bool TryPlotPoint(
        IDuiPlotSource? single, IDuiMultiPlotSource? multiple, int seriesIndex, int pointIndex,
        out float x, out float y) =>
        single != null
            ? single.TryGetPoint(pointIndex, out x, out y)
            : multiple!.TryGetPoint(seriesIndex, pointIndex, out x, out y);

    private string PlotSeriesLabel(IDuiMultiPlotSource? source, int index) =>
        source != null && source.TryGetSeries(index, out var series) ? series.Label : string.Empty;

    private uint PlotSeriesColor(IDuiMultiPlotSource? source, int index)
    {
        if (source != null && source.TryGetSeries(index, out var series) && TryColor(series.Color, out var color))
            return color;
        switch (index % 5)
        {
            case 1: return DuiTheme.Color(111, 168, 255, 255);
            case 2: return DuiTheme.Color(255, 190, 80, 255);
            case 3: return DuiTheme.Color(211, 126, 255, 255);
            case 4: return DuiTheme.Color(255, 111, 145, 255);
            default: return Theme.Accent;
        }
    }

    private void DrawPlotLegend(IDuiMultiPlotSource source, DuiRect rect, int seriesCount, float y)
    {
        var x = rect.X + 10;
        for (var index = 0; index < seriesCount; index++)
        {
            if (!source.TryGetSeries(index, out var series)) continue;
            _native.DrawFilledRect(x, y + 5, x + 12, y + 8, PlotSeriesColor(source, index), 2);
            var label = Utf8(series.Label);
            _native.DrawText(x + 18, y, Theme.MutedText, label);
            _native.GetTextSize(label, out var width, out _);
            x += width + 38;
            if (x > rect.Right - 80) break;
        }
    }

    private void DrawLogViewer(UiNode node, DuiRect rect)
    {
        var source = node.GetProperty("source") as IDuiLogSource;
        if (source == null)
        {
            _native.DrawText(rect.X + 12, rect.Y + 10, Theme.MutedText, Utf8("暂无日志数据"));
            return;
        }
        if (!_logCaches.TryGetValue(node.Id, out var cache) || !ReferenceEquals(cache.Source, source))
        {
            cache?.Dispose();
            cache = new LogRenderCache(source);
            _logCaches[node.Id] = cache;
        }

        cache.Trim(source.Count);
        var filter = DuiValue.ToText(node.GetProperty("filter"));
        var levelMask = LogLevelMask(node.GetProperty("levels"));
        cache.UpdateFilter(filter, levelMask);
        var showCopy = DuiValue.ToBoolean(node.GetProperty("showCopy"));
        var toolbarHeight = showCopy ? 34f : 0f;
        if (showCopy)
        {
            var canCopy = cache.SelectedMessage != null && _native.ClipboardAvailable;
            _native.BeginDisabled(!canCopy);
            _native.SetCursor(rect.Right - 112, rect.Y + 2);
            var copyClicked = _native.InvisibleButton(NodeId(node.Id), 108, 28);
            var copyHovered = _native.ItemHovered;
            _native.EndDisabled();
            _native.DrawFilledRect(rect.Right - 112, rect.Y + 2, rect.Right - 4, rect.Y + 30, copyHovered ? Theme.AccentMuted : Theme.PanelRaised, Theme.Radius);
            _native.DrawText(rect.Right - 98, rect.Y + 9, canCopy ? Theme.Text : Theme.MutedText, Utf8("复制所选日志"));
            if (copyClicked && canCopy) _native.SetClipboardText(Utf8(cache.SelectedMessage!));
            var summary = filter.Length == 0
                ? "共 " + cache.VisibleIndices.Count + " 条"
                : "找到 " + cache.VisibleIndices.Count + " 条";
            _native.DrawText(rect.X + 6, rect.Y + 9, Theme.MutedText, Utf8(summary));
        }
        var rowHeight = Math.Max(16, Number(node.GetProperty("rowHeight"), 24));
        var contentHeight = cache.VisibleIndices.Count * rowHeight;
        var visible = _native.BeginVirtualList(
            NodeId(node.Id),
            rect.X,
            rect.Y + toolbarHeight,
            rect.Width,
            Math.Max(1, rect.Height - toolbarHeight),
            contentHeight,
            out var contentX,
            out var contentY,
            out var scrollY);
        var follow = DuiValue.ToBoolean(node.GetProperty("follow"));
        if (follow && cache.Version != source.Version)
        {
            var target = Math.Max(0, contentHeight - (rect.Height - toolbarHeight));
            _native.ScrollVirtualListToBottom();
            contentY -= target - scrollY;
            scrollY = target;
        }
        cache.Version = source.Version;

        if (visible)
        {
            var first = Math.Max(0, (int)Math.Floor(scrollY / rowHeight) - 1);
            var last = Math.Min(cache.VisibleIndices.Count, (int)Math.Ceiling((scrollY + rect.Height - toolbarHeight) / rowHeight) + 1);
            for (var visibleIndex = first; visibleIndex < last; visibleIndex++)
            {
                var index = cache.VisibleIndices[visibleIndex];
                if (!source.TryGetEntry(index, out var entry)) continue;
                var y = contentY + visibleIndex * rowHeight;
                if (entry.Id == cache.SelectedId || (visibleIndex & 1) != 0)
                {
                    _native.DrawFilledRect(contentX, y, contentX + rect.Width, y + rowHeight,
                        entry.Id == cache.SelectedId ? Theme.AccentMuted : Theme.PanelRaised, 0);
                }
                _native.PushId(visibleIndex);
                _native.SetCursor(contentX, y);
                var selected = _native.InvisibleButton(NodeId(node.Id), rect.Width, rowHeight);
                _native.PopId();
                if (selected) cache.Select(entry);
                _native.DrawFilledRect(contentX + 4, y + 5, contentX + 7, y + rowHeight - 5, LogColor(entry.Level), 2);
                _native.DrawText(contentX + 13, y + 4, Theme.Text, cache.Text(entry));
            }
        }
        _native.EndVirtualList();
    }

    private static int LogLevelMask(object? source)
    {
        if (!(source is JsonElement array) || array.ValueKind != JsonValueKind.Array) return 15;
        var mask = 0;
        foreach (var item in array.EnumerateArray())
        {
            var value = item.GetString();
            if (string.Equals(value, "trace", StringComparison.OrdinalIgnoreCase)) mask |= 1;
            else if (string.Equals(value, "information", StringComparison.OrdinalIgnoreCase)) mask |= 2;
            else if (string.Equals(value, "warning", StringComparison.OrdinalIgnoreCase)) mask |= 4;
            else if (string.Equals(value, "error", StringComparison.OrdinalIgnoreCase)) mask |= 8;
        }
        return mask;
    }

    private uint LogColor(DuiLogLevel level)
    {
        switch (level)
        {
            case DuiLogLevel.Error: return Theme.Error;
            case DuiLogLevel.Warning: return DuiTheme.Color(255, 190, 80, 255);
            case DuiLogLevel.Trace: return Theme.MutedText;
            default: return Theme.Accent;
        }
    }

    private void DrawTable(UiNode node, DuiRect rect)
    {
        var source = node.GetProperty("source") as IDuiListSource;
        var columns = ColumnsOf(node);
        if (source == null || columns.Items.Count == 0)
        {
            _native.DrawText(rect.X + 12, rect.Y + 10, Theme.MutedText, Utf8("暂无表格数据"));
            return;
        }
        if (!_tableCaches.TryGetValue(node.Id, out var cache) || !ReferenceEquals(cache.Source, source))
        {
            cache?.Dispose();
            cache = new TableRenderCache(source);
            _tableCaches[node.Id] = cache;
        }
        cache.SetVersion(source.Version);

        const float headerHeight = 30;
        var rowHeight = Math.Max(18, Number(node.GetProperty("rowHeight"), 26));
        var explicitWidth = 0f;
        var flexible = 0;
        for (var columnIndex = 0; columnIndex < columns.Items.Count; columnIndex++)
        {
            var configuredWidth = cache.ColumnWidth(columnIndex, columns.Items[columnIndex].Width);
            if (configuredWidth > 0) explicitWidth += configuredWidth;
            else flexible++;
        }
        var flexibleWidth = flexible == 0 ? 0 : Math.Max(40, (rect.Width - explicitWidth) / flexible);
        var x = rect.X;
        var sortKey = DuiValue.ToText(node.GetProperty("sortKey"));
        var sortDirection = DuiValue.ToText(node.GetProperty("sortDirection"));
        for (var columnIndex = 0; columnIndex < columns.Items.Count; columnIndex++)
        {
            var column = columns.Items[columnIndex];
            var storedWidth = cache.ColumnWidth(columnIndex, column.Width);
            var width = storedWidth > 0 ? storedWidth : flexibleWidth;
            _native.DrawFilledRect(x, rect.Y, x + width, rect.Y + headerHeight, Theme.AccentMuted, 0);
            var hovered = false;
            var clicked = false;
            if (column.Sortable)
            {
                _native.PushId(-1000 - columnIndex);
                _native.SetCursor(x, rect.Y);
                clicked = _native.InvisibleButton(NodeId(node.Id), Math.Max(1, width - (column.Resizable ? 8 : 0)), headerHeight);
                hovered = _native.ItemHovered;
                _native.PopId();
                if (hovered) _native.DrawFilledRect(x, rect.Y, x + width, rect.Y + headerHeight, Theme.BorderHover, 0);
            }
            var activeSort = string.Equals(sortKey, column.Key, StringComparison.Ordinal);
            var heading = column.Label + (activeSort ? sortDirection == "descending" ? "  ↓" : "  ↑" : string.Empty);
            _native.DrawText(x + 8, rect.Y + 7, Theme.Text, Utf8(heading));
            _native.DrawLine(x + width, rect.Y, x + width, rect.Bottom, Theme.Border, 1);
            if (clicked)
            {
                var nextDirection = activeSort && sortDirection != "descending" ? "descending" : "ascending";
                _instance.Invoke(node, "onSort", column.Key, nextDirection);
            }
            if (column.Resizable)
            {
                _native.PushId(-2000 - columnIndex);
                _native.SetCursor(x + width - 4, rect.Y);
                _native.InvisibleButton(NodeId(node.Id), 8, headerHeight);
                var resizing = _native.ItemActive;
                _native.PopId();
                if (resizing)
                {
                    _native.GetMouseDelta(out var deltaX, out _);
                    if (Math.Abs(deltaX) > float.Epsilon)
                    {
                        var nextWidth = Math.Max(48, width + deltaX);
                        cache.SetColumnWidth(columnIndex, nextWidth);
                        _instance.Invoke(node, "onColumnResize", column.Key, nextWidth);
                    }
                    _native.DrawLine(x + width, rect.Y, x + width, rect.Bottom, Theme.Accent, 2);
                }
            }
            x += width;
        }

        var bodyHeight = Math.Max(1, rect.Height - headerHeight);
        var visible = _native.BeginVirtualList(
            NodeId(node.Id),
            rect.X,
            rect.Y + headerHeight,
            rect.Width,
            bodyHeight,
            source.Count * rowHeight,
            out var contentX,
            out var contentY,
            out var scrollY);
        if (visible)
        {
            var first = Math.Max(0, (int)Math.Floor(scrollY / rowHeight) - 1);
            var last = Math.Min(source.Count, (int)Math.Ceiling((scrollY + bodyHeight) / rowHeight) + 1);
            var rowKeyName = DuiValue.ToText(node.GetProperty("rowKey"));
            var selected = node.GetProperty("selectedKey");
            for (var row = first; row < last; row++)
            {
                var y = contentY + row * rowHeight;
                source.TryGetItemValue(row, rowKeyName, out var rowKey);
                var isSelected = ValuesEqual(rowKey, selected);
                if (isSelected || (row & 1) != 0)
                {
                    _native.DrawFilledRect(
                        contentX,
                        y,
                        contentX + rect.Width,
                        y + rowHeight,
                        isSelected ? Theme.AccentMuted : Theme.PanelRaised,
                        0);
                }
                var clicked = false;
                var rowHovered = false;
                var editingRow = cache.Edit != null && ValuesEqual(cache.Edit.RowKey, rowKey);
                if (!editingRow)
                {
                    _native.PushId(row);
                    _native.SetCursor(contentX, y);
                    clicked = _native.InvisibleButton(NodeId(node.Id), rect.Width, rowHeight);
                    rowHovered = _native.ItemHovered;
                    _native.PopId();
                }
                if (clicked && rowKey != null) _instance.Invoke(node, "onSelectionChange", rowKey);
                if (rowHovered && rowKey != null && _native.IsMouseDoubleClicked(0))
                {
                    _native.GetMousePosition(out var clickedX, out _);
                    var hitX = contentX;
                    for (var hitColumn = 0; hitColumn < columns.Items.Count; hitColumn++)
                    {
                        var candidate = columns.Items[hitColumn];
                        var candidateStoredWidth = cache.ColumnWidth(hitColumn, candidate.Width);
                        var candidateWidth = candidateStoredWidth > 0 ? candidateStoredWidth : flexibleWidth;
                        if (clickedX >= hitX && clickedX < hitX + candidateWidth && candidate.Editable.Length != 0)
                        {
                            source.TryGetItemValue(row, candidate.Key, out var currentValue);
                            cache.BeginEdit(rowKey, candidate.Key, candidate.Editable, currentValue);
                            break;
                        }
                        hitX += candidateWidth;
                    }
                }

                x = contentX;
                for (var columnIndex = 0; columnIndex < columns.Items.Count; columnIndex++)
                {
                    var column = columns.Items[columnIndex];
                    var storedWidth = cache.ColumnWidth(columnIndex, column.Width);
                    var width = storedWidth > 0 ? storedWidth : flexibleWidth;
                    if (source.TryGetItemValue(row, column.Key, out var value))
                    {
                        var edit = cache.Edit;
                        if (edit != null && ValuesEqual(edit.RowKey, rowKey) && string.Equals(edit.Column, column.Key, StringComparison.Ordinal))
                        {
                            var committed = _native.InputTextCommit(
                                NodeId(node.Id), x + 3, y + 2, Math.Max(30, width - 6), edit.Buffer,
                                edit.RequestFocus, out _, out var deactivated);
                            edit.RequestFocus = false;
                            if (committed)
                            {
                                object editedValue = edit.Buffer.ReadChanged();
                                if (edit.Kind == "number" && double.TryParse((string)editedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                                    editedValue = number;
                                _instance.Invoke(node, "onCellChange", edit.RowKey, edit.Column, editedValue);
                                cache.EndEdit();
                            }
                            else if (deactivated) cache.EndEdit();
                        }
                        else
                        {
                            _native.DrawText(x + 8, y + 5, Theme.Text, cache.Text(row, columnIndex, value));
                        }
                    }
                    x += width;
                }
            }
        }
        _native.EndVirtualList();
        _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.Border, Theme.Radius, 1);
    }

    private void DrawTree(UiNode node, DuiRect rect)
    {
        var source = node.GetProperty("source") as IDuiTreeSource;
        if (source == null)
        {
            _native.DrawText(rect.X + 12, rect.Y + 10, Theme.MutedText, Utf8("暂无树数据"));
            return;
        }
        if (!_treeCaches.TryGetValue(node.Id, out var cache) || !ReferenceEquals(cache.Source, source))
        {
            cache?.Dispose();
            cache = new TreeRenderCache(source);
            _treeCaches[node.Id] = cache;
        }
        cache.SetVersion(source.Version);
        var rowHeight = Math.Max(18, Number(node.GetProperty("rowHeight"), 26));
        var visibleCount = CountVisibleTreeRows(source, cache);
        var visible = _native.BeginVirtualList(
            NodeId(node.Id), rect.X, rect.Y, rect.Width, rect.Height, visibleCount * rowHeight,
            out var contentX, out var contentY, out var scrollY);
        if (visible)
        {
            var first = Math.Max(0, (int)Math.Floor(scrollY / rowHeight) - 1);
            var last = Math.Min(visibleCount, (int)Math.Ceiling((scrollY + rect.Height) / rowHeight) + 1);
            var hiddenDepth = -1;
            var visibleIndex = 0;
            for (var index = 0; index < source.Count && visibleIndex < last; index++)
            {
                if (!source.TryGetItem(index, out var item)) continue;
                if (hiddenDepth >= 0 && item.Depth > hiddenDepth) continue;
                if (hiddenDepth >= 0) hiddenDepth = -1;
                var expanded = cache.Expanded(item);
                if (visibleIndex >= first)
                {
                    var y = contentY + visibleIndex * rowHeight;
                    if ((visibleIndex & 1) != 0)
                        _native.DrawFilledRect(contentX, y, contentX + rect.Width, y + rowHeight, Theme.PanelRaised, 0);
                    var indent = contentX + 8 + item.Depth * 18;
                    if (item.HasChildren) DrawDisclosure(indent + 5, y + rowHeight * 0.5f, expanded, Theme.Accent);
                    _native.DrawText(indent + 18, y + 5, Theme.Text, cache.Text(item));
                    if (item.HasChildren)
                    {
                        _native.PushId(index);
                        _native.SetCursor(contentX, y);
                        var clicked = _native.InvisibleButton(NodeId(node.Id), rect.Width, rowHeight);
                        _native.PopId();
                        if (clicked)
                        {
                            cache.SetExpanded(item.Id, !expanded);
                            _instance.Invoke(node, "onToggle", item.Id, !expanded);
                        }
                    }
                }
                visibleIndex++;
                if (item.HasChildren && !expanded) hiddenDepth = item.Depth;
            }
        }
        _native.EndVirtualList();
        _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.Border, Theme.Radius, 1);
    }

    private static int CountVisibleTreeRows(IDuiTreeSource source, TreeRenderCache cache)
    {
        var count = 0;
        var hiddenDepth = -1;
        for (var index = 0; index < source.Count; index++)
        {
            if (!source.TryGetItem(index, out var item)) continue;
            if (hiddenDepth >= 0 && item.Depth > hiddenDepth) continue;
            if (hiddenDepth >= 0) hiddenDepth = -1;
            count++;
            if (item.HasChildren && !cache.Expanded(item)) hiddenDepth = item.Depth;
        }
        return count;
    }

    private void DrawKeyViewer(UiNode node, DuiRect rect)
    {
        var source = node.GetProperty("source") as IDuiKeySource;
        if (source == null)
        {
            _native.DrawText(rect.X + 12, rect.Y + 10, Theme.MutedText, Utf8("暂无按键数据"));
            return;
        }
        if (!_keyCaches.TryGetValue(node.Id, out var cache) || !ReferenceEquals(cache.Source, source))
        {
            cache?.Dispose();
            cache = new KeyRenderCache(source);
            _keyCaches[node.Id] = cache;
        }
        cache.SetVersion(source.Version);
        var columns = Math.Max(1, (int)Number(node.GetProperty("columns"), 5));
        var cellHeight = Math.Max(34, Number(node.GetProperty("cellHeight"), 54));
        var cellWidth = rect.Width / columns;
        for (var index = 0; index < source.Count; index++)
        {
            if (!source.TryGetKey(index, out var state)) continue;
            var column = index % columns;
            var row = index / columns;
            var x = rect.X + column * cellWidth + 3;
            var y = rect.Y + row * cellHeight + 3;
            if (y + cellHeight - 6 > rect.Bottom) break;
            _native.DrawFilledRect(
                x, y, x + cellWidth - 6, y + cellHeight - 6,
                state.IsDown ? Theme.AccentMuted : Theme.PanelRaised,
                Theme.Radius);
            _native.DrawRect(
                x, y, x + cellWidth - 6, y + cellHeight - 6,
                state.IsDown ? Theme.Accent : Theme.Border,
                Theme.Radius,
                state.IsDown ? 2 : 1);
            _native.DrawText(x + 9, y + 7, state.IsDown ? Theme.Accent : Theme.Text, Utf8(state.Label));
            _native.DrawText(x + 9, y + 28, Theme.MutedText, cache.CountText(state));
        }
    }

    private void DrawFieldLabel(UiNode node, DuiRect rect, bool disabled)
    {
        var label = DuiValue.ToText(node.GetProperty("label"));
        if (label.Length != 0)
        {
            _native.DrawText(rect.X + 4, rect.Y + 7, disabled ? Theme.MutedText : Theme.Text, Utf8(label));
        }
    }

    private void DrawTextInput(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        if (!_inputBuffers.TryGetValue(node.Id, out var buffer))
        {
            buffer = new DuiUtf8InputBuffer();
            _inputBuffers.Add(node.Id, buffer);
        }

        buffer.Set(DuiValue.ToText(node.GetProperty("value")));
        _native.BeginDisabled(disabled);
        var changed = _native.InputText(NodeId(node.Id), rect.X, rect.Y, rect.Width, buffer);
        _native.EndDisabled();
        if (changed && !disabled)
        {
            _instance.Invoke(node, "onChange", buffer.ReadChanged());
        }
    }

    private void DrawKeyCapture(UiNode node, DuiRect rect)
    {
        var disabled = IsDisabled(node);
        var captured = _keyCaptureNodeId == node.Id ? _native.TakeCapturedKey() : null;
        if (captured != null)
        {
            _keyCaptureNodeId = -1;
            if (!string.Equals(captured, "Escape", StringComparison.Ordinal))
                _instance.Invoke(node, "onChange", captured);
        }
        var capturing = _keyCaptureNodeId == node.Id;
        var label = DuiValue.ToText(node.GetProperty("label"));
        var value = capturing
            ? "请按下新的组合键；Esc 取消"
            : DuiValue.ToText(node.GetProperty("value"));
        if (value.Length == 0) value = DuiValue.ToText(node.GetProperty("placeholder"));
        if (value.Length == 0) value = "点击录入按键";
        if (label.Length != 0)
            _native.DrawText(rect.X + 4, rect.Y + 8, disabled ? Theme.MutedText : Theme.Text, Utf8(label));
        var x = label.Length == 0 ? rect.X : rect.X + 150;
        var width = label.Length == 0 ? rect.Width : Math.Max(40, rect.Width - 154);
        _native.BeginDisabled(disabled);
        _native.SetCursor(x, rect.Y + 2);
        var clicked = _native.InvisibleButton(NodeId(node.Id), width, Math.Max(28, rect.Height - 4));
        var hovered = _native.ItemHovered;
        _native.EndDisabled();
        _native.DrawFilledRect(x, rect.Y + 2, x + width, rect.Bottom - 2, Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(
            x, rect.Y + 2, x + width, rect.Bottom - 2,
            capturing ? Theme.Accent : hovered ? Theme.BorderHover : Theme.Border,
            Theme.Radius,
            capturing ? 2 : 1);
        _native.DrawText(x + 10, rect.Y + 9, capturing ? Theme.Accent : Theme.Text, Utf8(value));
        if (clicked && !disabled)
        {
            _native.BeginKeyCapture();
            _keyCaptureNodeId = node.Id;
        }
    }

    private void DrawFilePicker(UiNode node, DuiRect rect)
    {
        if (!_inputBuffers.TryGetValue(node.Id, out var output))
        {
            output = new DuiUtf8InputBuffer();
            _inputBuffers.Add(node.Id, output);
        }
        var available = _native.FileDialogAvailable;
        var disabled = IsDisabled(node) || !available;
        var label = DuiValue.ToText(node.GetProperty("label"));
        var value = DuiValue.ToText(node.GetProperty("value"));
        var buttonText = DuiValue.ToText(node.GetProperty("buttonText"));
        if (buttonText.Length == 0) buttonText = "浏览…";
        var title = DuiValue.ToText(node.GetProperty("dialogTitle"));
        if (title.Length == 0) title = label.Length == 0 ? "选择文件" : label;
        if (label.Length != 0)
            _native.DrawText(rect.X + 4, rect.Y + 8, disabled ? Theme.MutedText : Theme.Text, Utf8(label));
        var fieldX = label.Length == 0 ? rect.X : rect.X + 150;
        var fieldWidth = label.Length == 0 ? rect.Width : Math.Max(40, rect.Width - 154);
        var buttonWidth = Math.Min(88, fieldWidth * 0.35f);
        _native.DrawFilledRect(
            fieldX, rect.Y + 2, fieldX + fieldWidth - buttonWidth - 4, rect.Bottom - 2,
            Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(
            fieldX, rect.Y + 2, fieldX + fieldWidth - buttonWidth - 4, rect.Bottom - 2,
            Theme.Border, Theme.Radius, 1);
        var shown = value.Length == 0
            ? !available ? "当前系统未提供文件选择器" : "尚未选择文件"
            : value;
        _native.DrawText(fieldX + 9, rect.Y + 9, value.Length == 0 ? Theme.MutedText : Theme.Text, Utf8(shown));

        var buttonX = fieldX + fieldWidth - buttonWidth;
        _native.BeginDisabled(disabled);
        _native.SetCursor(buttonX, rect.Y + 2);
        var clicked = _native.InvisibleButton(NodeId(node.Id), buttonWidth, Math.Max(28, rect.Height - 4));
        var hovered = _native.ItemHovered;
        _native.EndDisabled();
        _native.DrawFilledRect(
            buttonX, rect.Y + 2, buttonX + buttonWidth, rect.Bottom - 2,
            hovered ? Theme.AccentMuted : Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(
            buttonX, rect.Y + 2, buttonX + buttonWidth, rect.Bottom - 2,
            hovered ? Theme.BorderHover : Theme.Border, Theme.Radius, 1);
        _native.DrawText(buttonX + 12, rect.Y + 9, disabled ? Theme.MutedText : Theme.Text, Utf8(buttonText));
        if (clicked && !disabled && _native.OpenFileDialog(Utf8(title), output))
        {
            _instance.Invoke(node, "onChange", output.ReadChanged());
        }
    }

    private void DrawMenuButton(UiNode node, DuiRect rect)
    {
        var items = MenuItemsOf(node);
        var disabled = IsDisabled(node) || items.Items.Count == 0;
        var label = DuiValue.ToText(node.GetProperty("text"));
        _native.BeginDisabled(disabled);
        if (_native.BeginCombo(NodeId(node.Id), rect.X, rect.Y, rect.Width, Utf8(label)))
        {
            for (var index = 0; index < items.Items.Count; index++)
            {
                var item = items.Items[index];
                if (item.SeparatorBefore) _native.ComboSeparator();
                _native.BeginDisabled(item.Disabled);
                if (_native.ComboItem(Utf8(MenuItemText(item)), index, item.Checked) && !item.Disabled)
                    _instance.Invoke(node, "onSelect", item.Id);
                _native.EndDisabled();
            }
            _native.EndCombo();
        }
        _native.EndDisabled();
    }

    private void RenderContextMenu(UiNode node)
    {
        if (!_contextMenus.TryGetValue(node.Id, out var state)) return;
        if (_native.IsKeyPressed(526))
        {
            _contextMenus.Remove(node.Id);
            return;
        }
        var items = MenuItemsOf(node);
        if (items.Items.Count == 0)
        {
            _contextMenus.Remove(node.Id);
            return;
        }

        const float width = 230;
        const float rowHeight = 30;
        var separatorCount = 0;
        foreach (var item in items.Items) if (item.SeparatorBefore) separatorCount++;
        var height = items.Items.Count * rowHeight + separatorCount * 6 + 8;
        var x = Math.Max(6, Math.Min(state.X, _viewportWidth - width - 6));
        var y = Math.Max(6, Math.Min(state.Y, _viewportHeight - height - 6));
        var hovering = _native.IsMouseHovering(x, y, x + width, y + height);
        if ((_native.IsMouseClicked(0) || _native.IsMouseClicked(1)) && !hovering)
        {
            _contextMenus.Remove(node.Id);
            return;
        }

        _native.PushId(node.Id);
        _native.DrawFilledRect(x, y, x + width, y + height, Theme.PanelRaised, Theme.Radius + 2);
        _native.DrawRect(x, y, x + width, y + height, Theme.BorderHover, Theme.Radius + 2, 1);
        var rowY = y + 4;
        for (var index = 0; index < items.Items.Count; index++)
        {
            var item = items.Items[index];
            if (item.SeparatorBefore)
            {
                rowY += 3;
                _native.DrawLine(x + 8, rowY, x + width - 8, rowY, Theme.Border, 1);
                rowY += 3;
            }
            _native.PushId(index);
            _native.BeginDisabled(item.Disabled);
            _native.SetCursor(x + 4, rowY);
            var clicked = _native.InvisibleButton(NodeId(node.Id), width - 8, rowHeight);
            var itemHovered = _native.ItemHovered;
            _native.EndDisabled();
            _native.PopId();
            if (itemHovered && !item.Disabled)
                _native.DrawFilledRect(x + 4, rowY, x + width - 4, rowY + rowHeight, Theme.AccentMuted, Theme.Radius);
            if (item.Checked) _native.DrawText(x + 10, rowY + 7, Theme.Accent, Utf8("✓"));
            _native.DrawText(x + 32, rowY + 7, item.Disabled ? Theme.MutedText : Theme.Text, Utf8(item.Label));
            if (item.Shortcut.Length != 0)
            {
                var shortcut = Utf8(item.Shortcut);
                _native.GetTextSize(shortcut, out var shortcutWidth, out _);
                _native.DrawText(x + width - shortcutWidth - 12, rowY + 7, Theme.MutedText, shortcut);
            }
            if (clicked && !item.Disabled)
            {
                _instance.Invoke(node, "onSelect", item.Id);
                _contextMenus.Remove(node.Id);
                _native.PopId();
                return;
            }
            rowY += rowHeight;
        }
        _native.PopId();
    }

    private void DrawEmptyState(UiNode node, DuiRect rect)
    {
        _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(rect.X, rect.Y, rect.Right, rect.Bottom, Theme.Border, Theme.Radius, 1);
        var title = DuiValue.ToText(node.GetProperty("title"));
        var description = DuiValue.ToText(node.GetProperty("text"));
        var action = DuiValue.ToText(node.GetProperty("actionText"));
        var centerY = rect.Y + rect.Height * 0.5f - (action.Length == 0 ? 18 : 30);
        DrawCenteredText(title, centerY, Theme.Text, rect);
        if (description.Length != 0) DrawCenteredText(description, centerY + 24, Theme.MutedText, rect);
        if (action.Length != 0)
        {
            var text = Utf8(action);
            _native.GetTextSize(text, out var textWidth, out _);
            var buttonWidth = Math.Max(110, textWidth + 28);
            var buttonX = rect.X + (rect.Width - buttonWidth) * 0.5f;
            var buttonY = centerY + 50;
            _native.BeginDisabled(IsDisabled(node));
            _native.SetCursor(buttonX, buttonY);
            var clicked = _native.InvisibleButton(NodeId(node.Id), buttonWidth, 30);
            var hovered = _native.ItemHovered;
            _native.EndDisabled();
            _native.DrawFilledRect(buttonX, buttonY, buttonX + buttonWidth, buttonY + 30, hovered ? Theme.Accent : Theme.AccentMuted, Theme.Radius);
            _native.DrawText(buttonX + (buttonWidth - textWidth) * 0.5f, buttonY + 7, Theme.Text, text);
            if (clicked && !IsDisabled(node)) _instance.Invoke(node, "onAction");
        }
    }

    private void DrawCenteredText(string value, float y, uint color, DuiRect rect)
    {
        if (value.Length == 0) return;
        var text = Utf8(value);
        _native.GetTextSize(text, out var width, out _);
        _native.DrawText(rect.X + Math.Max(8, (rect.Width - width) * 0.5f), y, color, text);
    }

    private void DrawPendingTooltip()
    {
        if (string.IsNullOrEmpty(_pendingTooltipText)) return;
        var text = Utf8(_pendingTooltipText!);
        _native.GetTextSize(text, out var textWidth, out var textHeight);
        var width = Math.Min(_viewportWidth - 16, textWidth + 20);
        var height = textHeight + 16;
        var x = Math.Min(_viewportWidth - width - 8, _pendingTooltipTarget.X + 18);
        var y = _pendingTooltipTarget.Bottom + 8;
        if (y + height > _viewportHeight - 8) y = Math.Max(8, _pendingTooltipTarget.Y - height - 8);
        _native.DrawFilledRect(x, y, x + width, y + height, Theme.PanelRaised, Theme.Radius);
        _native.DrawRect(x, y, x + width, y + height, Theme.BorderHover, Theme.Radius, 1);
        _native.DrawText(x + 10, y + 8, Theme.Text, text);
    }

    private void DrawHeading(UiNode node, DuiRect rect)
    {
        var heading = node.GetProperty("title");
        if (heading != null)
        {
            var collapsible = DuiValue.ToBoolean(node.GetProperty("collapsible")) &&
                (node.Type == "Section" || node.Type == "NavigationGroup");
            var textX = rect.X + 12;
            if (collapsible)
            {
                var open = !(node.GetProperty("open") is bool explicitOpen) || explicitOpen;
                var disabled = IsDisabled(node);
                _native.BeginDisabled(disabled);
                _native.SetCursor(rect.X, rect.Y);
                var clicked = _native.InvisibleButton(NodeId(node.Id), rect.Width, 28);
                if (_native.ItemHovered)
                {
                    _native.DrawFilledRect(rect.X, rect.Y, rect.Right, rect.Y + 28, Theme.AccentMuted, Theme.Radius);
                }
                _native.EndDisabled();
                DrawDisclosure(rect.X + 14, rect.Y + 14, open, disabled ? Theme.MutedText : Theme.Accent);
                textX = rect.X + 30;
                if (clicked && !disabled) _instance.Invoke(node, "onOpenChange", !open);
            }
            _native.DrawText(textX, rect.Y + 8, IsDisabled(node) ? Theme.MutedText : Theme.Text, Utf8(DuiValue.ToText(heading)));
        }
    }

    private void DrawDisclosure(float centerX, float centerY, bool open, uint color)
    {
        if (open)
        {
            _native.DrawLine(centerX - 5, centerY - 3, centerX, centerY + 3, color, 2);
            _native.DrawLine(centerX, centerY + 3, centerX + 5, centerY - 3, color, 2);
        }
        else
        {
            _native.DrawLine(centerX - 3, centerY - 5, centerX + 3, centerY, color, 2);
            _native.DrawLine(centerX + 3, centerY, centerX - 3, centerY + 5, color, 2);
        }
    }

    private void DrawText(UiNode node, float x, float y, bool disabled = false)
    {
        var value = TextOf(node);
        if (value.Length != 0)
        {
            _native.DrawText(
                x,
                y,
                disabled ? Theme.MutedText : node.Type == "ErrorText" ? Theme.Error : Foreground(node),
                Utf8(value));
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

    private static bool IsDisabled(UiNode node) => DuiValue.ToBoolean(node.GetProperty("disabled"));

    private SelectOptionCache OptionsOf(UiNode node)
    {
        var source = node.GetProperty("options");
        if (_selectOptions.TryGetValue(node.Id, out var cached) && ReferenceEquals(cached.Source, source))
        {
            return cached;
        }

        cached = new SelectOptionCache(source);
        if (source is JsonElement array && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in array.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object ||
                    !element.TryGetProperty("label", out var label) ||
                    !element.TryGetProperty("value", out var value)) continue;
                cached.Items.Add(new SelectOption(label.GetString() ?? string.Empty, DuiValue.FromJson(value)));
            }
        }
        _selectOptions[node.Id] = cached;
        return cached;
    }

    private MenuItemCache MenuItemsOf(UiNode node)
    {
        var source = node.GetProperty("items");
        if (_menuItems.TryGetValue(node.Id, out var cached) && ReferenceEquals(cached.Source, source))
            return cached;

        cached = new MenuItemCache(source);
        if (source is JsonElement array && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in array.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object ||
                    !element.TryGetProperty("id", out var id) ||
                    !element.TryGetProperty("label", out var label)) continue;
                cached.Items.Add(new MenuItem(
                    id.GetString() ?? string.Empty,
                    label.GetString() ?? string.Empty,
                    JsonString(element, "shortcut"),
                    JsonBoolean(element, "disabled"),
                    JsonBoolean(element, "checked"),
                    JsonBoolean(element, "separatorBefore")));
            }
        }
        _menuItems[node.Id] = cached;
        return cached;
    }

    private static string JsonString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static bool JsonBoolean(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) &&
        (value.ValueKind == JsonValueKind.True ||
         value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out var parsed) && parsed);

    private static string MenuItemText(MenuItem item) =>
        (item.Checked ? "✓  " : "   ") + item.Label +
        (item.Shortcut.Length == 0 ? string.Empty : "\t" + item.Shortcut);

    private TableColumnCache ColumnsOf(UiNode node)
    {
        var source = node.GetProperty("columns");
        if (_tableColumns.TryGetValue(node.Id, out var cached) && ReferenceEquals(cached.Source, source))
            return cached;

        cached = new TableColumnCache(source);
        if (source is JsonElement array && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in array.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object ||
                    !element.TryGetProperty("key", out var key) ||
                    !element.TryGetProperty("label", out var label)) continue;
                var width = 0f;
                if (element.TryGetProperty("width", out var widthValue) && widthValue.ValueKind == JsonValueKind.Number)
                    width = Number(DuiValue.FromJson(widthValue), 0);
                cached.Items.Add(new TableColumn(
                    key.GetString() ?? string.Empty,
                    label.GetString() ?? string.Empty,
                    width,
                    JsonBoolean(element, "sortable"),
                    JsonBoolean(element, "resizable"),
                    JsonString(element, "editable")));
            }
        }
        _tableColumns[node.Id] = cached;
        return cached;
    }

    private MultiSelectState MultiSelectionOf(UiNode node)
    {
        var source = node.GetProperty("value");
        if (_multiSelectStates.TryGetValue(node.Id, out var cached) && ReferenceEquals(cached.Source, source))
        {
            return cached;
        }

        cached = new MultiSelectState(source);
        if (source is JsonElement array && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in array.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String) cached.Add(item.GetString() ?? string.Empty);
            }
        }
        else if (source is IEnumerable values && !(source is string))
        {
            foreach (var item in values) cached.Add(DuiValue.ToText(item));
        }
        cached.Preview = string.Join(", ", cached.OrderedValues);
        _multiSelectStates[node.Id] = cached;
        return cached;
    }

    private static void TryRange(object? value, out float lower, out float upper)
    {
        lower = 0;
        upper = 1;
        if (value is JsonElement array && array.ValueKind == JsonValueKind.Array)
        {
            var enumerator = array.EnumerateArray();
            if (enumerator.MoveNext()) lower = Number(DuiValue.FromJson(enumerator.Current), lower);
            if (enumerator.MoveNext()) upper = Number(DuiValue.FromJson(enumerator.Current), upper);
            return;
        }
        if (value is IList list && list.Count >= 2)
        {
            lower = Number(list[0], lower);
            upper = Number(list[1], upper);
        }
    }

    private static bool ValuesEqual(object? left, object? right)
    {
        if (Equals(left, right)) return true;
        if (left == null || right == null) return false;
        return string.Equals(DuiValue.ToText(left), DuiValue.ToText(right), StringComparison.Ordinal);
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

    private static bool TryColorChannels(string text, out float red, out float green, out float blue, out float alpha)
    {
        red = green = blue = 0;
        alpha = 1;
        if (!TryColor(text, out var color)) return false;
        red = (color & 0xff) / 255f;
        green = ((color >> 8) & 0xff) / 255f;
        blue = ((color >> 16) & 0xff) / 255f;
        alpha = ((color >> 24) & 0xff) / 255f;
        return true;
    }

    private static string ColorText(float red, float green, float blue, float alpha)
    {
        var r = (byte)Math.Round(Math.Max(0, Math.Min(1, red)) * 255);
        var g = (byte)Math.Round(Math.Max(0, Math.Min(1, green)) * 255);
        var b = (byte)Math.Round(Math.Max(0, Math.Min(1, blue)) * 255);
        var a = (byte)Math.Round(Math.Max(0, Math.Min(1, alpha)) * 255);
        return a == byte.MaxValue
            ? string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", r, g, b)
            : string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}{3:X2}", r, g, b, a);
    }

    private static bool NeedsBorder(string type) =>
        type == "Sidebar" || type == "Page" || type == "Section";

    private sealed class SelectOptionCache
    {
        public SelectOptionCache(object? source) => Source = source;
        public object? Source { get; }
        public List<SelectOption> Items { get; } = new List<SelectOption>();
    }

    private sealed class MenuItemCache
    {
        public MenuItemCache(object? source) => Source = source;
        public object? Source { get; }
        public List<MenuItem> Items { get; } = new List<MenuItem>();
    }

    private sealed class ContextMenuState
    {
        public ContextMenuState(float x, float y) { X = x; Y = y; }
        public float X { get; }
        public float Y { get; }
    }

    private readonly struct MenuItem
    {
        public MenuItem(string id, string label, string shortcut, bool disabled, bool @checked, bool separatorBefore)
        {
            Id = id;
            Label = label;
            Shortcut = shortcut;
            Disabled = disabled;
            Checked = @checked;
            SeparatorBefore = separatorBefore;
        }
        public string Id { get; }
        public string Label { get; }
        public string Shortcut { get; }
        public bool Disabled { get; }
        public bool Checked { get; }
        public bool SeparatorBefore { get; }
    }

    private sealed class TableColumnCache
    {
        public TableColumnCache(object? source) => Source = source;
        public object? Source { get; }
        public List<TableColumn> Items { get; } = new List<TableColumn>();
    }

    private readonly struct TableColumn
    {
        public TableColumn(string key, string label, float width, bool sortable, bool resizable, string editable)
        {
            Key = key;
            Label = label;
            Width = width;
            Sortable = sortable;
            Resizable = resizable;
            Editable = editable;
        }
        public string Key { get; }
        public string Label { get; }
        public float Width { get; }
        public bool Sortable { get; }
        public bool Resizable { get; }
        public string Editable { get; }
    }

    private readonly struct SelectOption
    {
        public SelectOption(string label, object? value)
        {
            Label = label;
            Value = value;
        }
        public string Label { get; }
        public object? Value { get; }
    }

    private sealed class ColorEditorState
    {
        public string Source { get; set; } = string.Empty;
        public float Red;
        public float Green;
        public float Blue;
        public float Alpha = 1;
    }

    private sealed class MultiSelectState
    {
        public MultiSelectState(object? source) => Source = source;
        public object? Source { get; }
        public HashSet<string> Values { get; } = new HashSet<string>(StringComparer.Ordinal);
        public List<string> OrderedValues { get; } = new List<string>();
        public string Preview { get; set; } = string.Empty;
        public void Add(string value)
        {
            if (Values.Add(value)) OrderedValues.Add(value);
        }
    }

    private sealed class LogRenderCache : IDisposable
    {
        private readonly Dictionary<long, DuiUtf8String> _text =
            new Dictionary<long, DuiUtf8String>();

        public LogRenderCache(IDuiLogSource source) => Source = source;
        public IDuiLogSource Source { get; }
        public int Version { get; set; } = -1;
        public List<int> VisibleIndices { get; } = new List<int>();
        public long SelectedId { get; private set; } = long.MinValue;
        public string? SelectedMessage { get; private set; }
        private int FilterVersion { get; set; } = -1;
        private string FilterText { get; set; } = string.Empty;
        private int FilterLevelMask { get; set; } = -1;

        public void UpdateFilter(string filter, int levelMask)
        {
            if (FilterVersion == Source.Version &&
                FilterLevelMask == levelMask &&
                string.Equals(FilterText, filter, StringComparison.Ordinal)) return;
            VisibleIndices.Clear();
            for (var index = 0; index < Source.Count; index++)
            {
                if (!Source.TryGetEntry(index, out var entry)) continue;
                if ((levelMask & (1 << (int)entry.Level)) == 0) continue;
                if (filter.Length != 0 && entry.Message.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                VisibleIndices.Add(index);
            }
            FilterVersion = Source.Version;
            FilterText = filter;
            FilterLevelMask = levelMask;
            if (SelectedId != long.MinValue && !ContainsSelected())
            {
                SelectedId = long.MinValue;
                SelectedMessage = null;
            }
        }

        public void Select(DuiLogEntry entry)
        {
            SelectedId = entry.Id;
            SelectedMessage = entry.Message;
        }

        private bool ContainsSelected()
        {
            foreach (var index in VisibleIndices)
                if (Source.TryGetEntry(index, out var entry) && entry.Id == SelectedId) return true;
            return false;
        }

        public DuiUtf8String Text(DuiLogEntry entry)
        {
            if (!_text.TryGetValue(entry.Id, out var value))
            {
                value = new DuiUtf8String(entry.Message);
                _text.Add(entry.Id, value);
            }
            return value;
        }

        public void Trim(int sourceCount)
        {
            if (_text.Count <= sourceCount + 32) return;
            Clear();
        }

        public void Dispose() => Clear();

        private void Clear()
        {
            foreach (var value in _text.Values) value.Dispose();
            _text.Clear();
            VisibleIndices.Clear();
            FilterVersion = -1;
        }
    }

    private sealed class TableRenderCache : IDisposable
    {
        private readonly Dictionary<long, DuiUtf8String> _text =
            new Dictionary<long, DuiUtf8String>();
        private readonly Dictionary<int, float> _columnWidths = new Dictionary<int, float>();

        public TableRenderCache(IDuiListSource source) => Source = source;
        public IDuiListSource Source { get; }
        public int Version { get; private set; } = -1;
        public TableEditState? Edit { get; private set; }

        public float ColumnWidth(int index, float configured) =>
            _columnWidths.TryGetValue(index, out var width) ? width : configured;

        public void SetColumnWidth(int index, float width) => _columnWidths[index] = width;

        public void BeginEdit(object rowKey, string column, string kind, object? value)
        {
            EndEdit();
            Edit = new TableEditState(rowKey, column, kind, DuiValue.ToText(value));
        }

        public void EndEdit()
        {
            Edit?.Dispose();
            Edit = null;
        }

        public void SetVersion(int version)
        {
            if (Version == version) return;
            Clear();
            Version = version;
        }

        public DuiUtf8String Text(int row, int column, object? value)
        {
            var key = ((long)row << 32) | (uint)column;
            if (!_text.TryGetValue(key, out var text))
            {
                text = new DuiUtf8String(DuiValue.ToText(value));
                _text.Add(key, text);
            }
            return text;
        }

        public void Dispose()
        {
            EndEdit();
            Clear();
        }
        private void Clear()
        {
            foreach (var value in _text.Values) value.Dispose();
            _text.Clear();
        }
    }

    private sealed class TableEditState : IDisposable
    {
        public TableEditState(object rowKey, string column, string kind, string value)
        {
            RowKey = rowKey;
            Column = column;
            Kind = kind;
            Buffer = new DuiUtf8InputBuffer();
            Buffer.Set(value);
        }
        public object RowKey { get; }
        public string Column { get; }
        public string Kind { get; }
        public DuiUtf8InputBuffer Buffer { get; }
        public bool RequestFocus { get; set; } = true;
        public void Dispose() => Buffer.Dispose();
    }

    private sealed class TreeRenderCache : IDisposable
    {
        private readonly Dictionary<long, DuiUtf8String> _labels =
            new Dictionary<long, DuiUtf8String>();
        private readonly Dictionary<long, bool> _expanded =
            new Dictionary<long, bool>();

        public TreeRenderCache(IDuiTreeSource source) => Source = source;
        public IDuiTreeSource Source { get; }
        public int Version { get; private set; } = -1;

        public void SetVersion(int version)
        {
            if (Version == version) return;
            ClearLabels();
            Version = version;
        }

        public bool Expanded(DuiTreeItem item) =>
            _expanded.TryGetValue(item.Id, out var value) ? value : item.Expanded;

        public void SetExpanded(long id, bool value) => _expanded[id] = value;

        public DuiUtf8String Text(DuiTreeItem item)
        {
            if (!_labels.TryGetValue(item.Id, out var text))
            {
                text = new DuiUtf8String(item.Label);
                _labels.Add(item.Id, text);
            }
            return text;
        }

        public void Dispose()
        {
            ClearLabels();
            _expanded.Clear();
        }

        private void ClearLabels()
        {
            foreach (var value in _labels.Values) value.Dispose();
            _labels.Clear();
        }
    }

    private sealed class KeyRenderCache : IDisposable
    {
        private readonly Dictionary<int, DuiUtf8String> _counts =
            new Dictionary<int, DuiUtf8String>();

        public KeyRenderCache(IDuiKeySource source) => Source = source;
        public IDuiKeySource Source { get; }
        public int Version { get; private set; } = -1;

        public void SetVersion(int version)
        {
            if (Version == version) return;
            Clear();
            Version = version;
        }

        public DuiUtf8String CountText(DuiKeyState state)
        {
            if (!_counts.TryGetValue(state.Id, out var text))
            {
                text = new DuiUtf8String(DuiValue.ToText(state.PressCount));
                _counts.Add(state.Id, text);
            }
            return text;
        }

        public void Dispose() => Clear();
        private void Clear()
        {
            foreach (var value in _counts.Values) value.Dispose();
            _counts.Clear();
        }
    }
}
