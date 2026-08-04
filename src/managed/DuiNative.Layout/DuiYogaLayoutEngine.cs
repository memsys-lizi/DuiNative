using System;
using System.Collections.Generic;
using System.Globalization;
using DuiNative.Native;
using DuiNative.Runtime;

namespace DuiNative.Layout;

public sealed class DuiYogaLayoutEngine : IDuiLayoutEngine, IDisposable
{
    private readonly Dictionary<int, DuiLayoutNode> _layoutNodes =
        new Dictionary<int, DuiLayoutNode>();
    private bool _treeBuilt;
    private int _structureHash;

    public void Calculate(IReadOnlyList<UiNode> roots, float width, float height, float scale)
    {
        var structureHash = CalculateStructureHash(roots);
        if (!_treeBuilt || structureHash != _structureHash)
        {
            ClearTree();
            foreach (var root in roots)
            {
                BuildTree(root);
            }

            _treeBuilt = true;
            _structureHash = structureHash;
        }

        foreach (var root in roots)
        {
            ConfigureRecursive(root, scale);
            var layout = _layoutNodes[root.Id];
            var centered = root.GetProperty("center") is bool center && center;
            var rootWidth = centered
                ? ResolveLength(root.GetProperty("width"), width, width, scale)
                : width;
            var rootHeight = centered
                ? ResolveLength(root.GetProperty("height"), height, height, scale)
                : height;
            layout.SetWidth(rootWidth);
            layout.SetHeight(rootHeight);
            layout.Calculate(rootWidth, rootHeight);
            var offsetX = centered ? Math.Max(0, (width - rootWidth) * 0.5f) : 0;
            var offsetY = centered ? Math.Max(0, (height - rootHeight) * 0.5f) : 0;
            ApplyRecursive(root, offsetX, offsetY);
        }
    }

    public void Dispose()
    {
        ClearTree();
    }

    private void ClearTree()
    {
        foreach (var layoutNode in _layoutNodes.Values)
        {
            layoutNode.Dispose();
        }

        _layoutNodes.Clear();
        _treeBuilt = false;
    }

    private static int CalculateStructureHash(IReadOnlyList<UiNode> roots)
    {
        unchecked
        {
            var hash = 17;
            foreach (var root in roots) AddStructureHash(root, ref hash);
            return hash;
        }
    }

    private static void AddStructureHash(UiNode node, ref int hash)
    {
        unchecked
        {
            hash = hash * 31 + node.Id;
            hash = hash * 31 + node.Children.Count;
            foreach (var child in node.Children) AddStructureHash(child, ref hash);
        }
    }

    private void BuildTree(UiNode node)
    {
        var layout = new DuiLayoutNode();
        _layoutNodes.Add(node.Id, layout);
        for (var index = 0; index < node.Children.Count; index++)
        {
            var child = node.Children[index];
            BuildTree(child);
            layout.InsertChild(_layoutNodes[child.Id], index);
        }
    }

    private void ConfigureRecursive(UiNode node, float scale)
    {
        var layout = _layoutNodes[node.Id];
        var type = node.Type;
        layout.SetVisible(node.IsVisibleInTree());
        layout.SetPositionType(type == "Dialog" || type == "Toast"
            ? DuiPositionType.Absolute
            : DuiPositionType.Relative);
        layout.SetFlexDirection(type == "AppShell" || type == "Row" || type == "FormRow"
            ? DuiFlexDirection.Row
            : DuiFlexDirection.Column);
        ApplyFlexStyle(node, layout);
        layout.SetGap(Number(node, "gap", DefaultGap(type)) * scale);
        layout.SetPadding(DuiLayoutEdge.All, Number(node, "padding", DefaultPadding(type)) * scale);
        ApplyEdge(node, layout, "padding-left", DuiLayoutEdge.Left, true, scale);
        ApplyEdge(node, layout, "padding-top", DuiLayoutEdge.Top, true, scale);
        ApplyEdge(node, layout, "padding-right", DuiLayoutEdge.Right, true, scale);
        ApplyEdge(node, layout, "padding-bottom", DuiLayoutEdge.Bottom, true, scale);
        var title = node.GetProperty("title");
        if (title != null)
        {
            var topPadding = Number(node, "padding-top", Number(node, "padding", DefaultPadding(type)));
            layout.SetPadding(DuiLayoutEdge.Top, (topPadding + HeaderHeight(type)) * scale);
        }
        var margin = Number(node, "margin", 0) * scale;
        layout.SetMargin(DuiLayoutEdge.All, margin);
        ApplyEdge(node, layout, "margin-left", DuiLayoutEdge.Left, false, scale);
        ApplyEdge(node, layout, "margin-top", DuiLayoutEdge.Top, false, scale);
        ApplyEdge(node, layout, "margin-right", DuiLayoutEdge.Right, false, scale);
        ApplyEdge(node, layout, "margin-bottom", DuiLayoutEdge.Bottom, false, scale);
        var virtualOffset = Number(node, "__virtual-offset-y", 0);
        if (virtualOffset != 0)
        {
            layout.SetMargin(
                DuiLayoutEdge.Top,
                (Number(node, "margin-top", Number(node, "margin", 0)) + virtualOffset) * scale);
        }

        if (type == "Sidebar")
        {
            layout.SetWidth(Number(node, "width", 300) * scale);
        }
        else if (type == "Page")
        {
            layout.SetFlexGrow(1);
        }
        else if (type == "Dialog")
        {
            layout.SetWidth(Number(node, "width", 520) * scale);
        }
        else if (type == "Toast")
        {
            layout.SetWidth(Number(node, "width", 360) * scale);
            layout.SetHeight(Number(node, "height", 72) * scale);
        }
        else if (IsControl(type))
        {
            layout.SetHeight(Number(node, "height", DefaultControlHeight(type)) * scale);
            // Yoga cannot measure text by itself. Give text nodes a small intrinsic
            // width so two labels in a Row do not start at the same x coordinate.
            // A user supplied width still wins, and controls in a Column keep their
            // normal stretch behaviour.
            if ((type == "Text" || type == "Value") && node.GetProperty("width") == null)
            {
                layout.SetWidth(EstimateTextWidth(node) * scale);
            }
        }

        var virtualRowHeight = node.GetProperty("__virtual-row-height");
        if (virtualRowHeight != null)
        {
            layout.SetHeight(Convert.ToSingle(virtualRowHeight, CultureInfo.InvariantCulture) * scale);
        }

        ApplyLength(node.GetProperty("width"), layout.SetWidth, layout.SetWidthPercent, scale);
        ApplyLength(node.GetProperty("height"), layout.SetHeight, layout.SetHeightPercent, scale);
        foreach (var child in node.Children)
        {
            ConfigureRecursive(child, scale);
        }
    }

    private void ApplyRecursive(UiNode node, float parentX, float parentY)
    {
        var layout = _layoutNodes[node.Id];
        var x = parentX + layout.Left;
        var y = parentY + layout.Top;
        node.Layout = new DuiRect(x, y, layout.Width, layout.Height);
        node.LayoutDirty = false;
        foreach (var child in node.Children)
        {
            ApplyRecursive(child, x, y);
        }
    }

    private static bool IsControl(string type)
    {
        switch (type)
        {
            case "Text":
            case "Value":
            case "Button":
            case "Toggle":
            case "Slider":
            case "RangeSlider":
            case "NumberInput":
            case "TextInput":
            case "Select":
            case "MultiSelect":
            case "ColorPicker":
            case "KeyCapture":
            case "FilePicker":
            case "MenuButton":
            case "SearchBar":
            case "Progress":
            case "Spinner":
            case "EmptyState":
            case "Plot":
            case "LogViewer":
            case "Table":
            case "Tree":
            case "KeyViewer":
            case "VirtualList":
                return true;
            default:
                return false;
        }
    }

    private static float DefaultControlHeight(string type) =>
        type == "Text" || type == "Value" ? 24 :
        type == "Progress" ? 28 :
        type == "EmptyState" ? 150 :
        type == "Plot" ? 160 :
        type == "LogViewer" ? 220 :
        type == "Table" ? 240 :
        type == "Tree" ? 220 :
        type == "KeyViewer" ? 180 :
        type == "VirtualList" ? 300 : 36;

    private static float DefaultGap(string type)
    {
        switch (type)
        {
            case "AppShell": return 14;
            case "Page": return 12;
            case "Section": return 8;
            case "VirtualList": return 0;
            default: return 4;
        }
    }

    private static float DefaultPadding(string type)
    {
        switch (type)
        {
            case "AppShell": return 18;
            case "Sidebar": return 14;
            case "Page": return 18;
            case "Section": return 12;
            default: return 0;
        }
    }

    private static float HeaderHeight(string type)
    {
        switch (type)
        {
            case "Page": return 48;
            case "Sidebar": return 34;
            case "Section":
            case "NavigationGroup": return 28;
            default: return 26;
        }
    }

    private static float Number(UiNode node, string property, float fallback)
    {
        var value = node.GetProperty(property);
        if (value == null)
        {
            return fallback;
        }

        return Convert.ToSingle(value, CultureInfo.InvariantCulture);
    }

    private static void ApplyFlexStyle(UiNode node, DuiLayoutNode layout)
    {
        var direction = node.GetProperty("flex-direction") as string;
        if (direction != null)
        {
            layout.SetFlexDirection(direction switch
            {
                "row" => DuiFlexDirection.Row,
                "row-reverse" => DuiFlexDirection.RowReverse,
                "column-reverse" => DuiFlexDirection.ColumnReverse,
                _ => DuiFlexDirection.Column,
            });
        }

        var align = node.GetProperty("align-items") as string;
        layout.SetAlignItems(align switch
        {
            "flex-start" or "start" => 1,
            "center" => 2,
            "flex-end" or "end" => 3,
            "baseline" => 5,
            "space-between" => 6,
            "space-around" => 7,
            "space-evenly" => 8,
            _ => 4, // Yoga's default: stretch
        });

        var justify = node.GetProperty("justify-content") as string;
        layout.SetJustifyContent(justify switch
        {
            "center" => 1,
            "flex-end" or "end" => 2,
            "space-between" => 3,
            "space-around" => 4,
            "space-evenly" => 5,
            _ => 0, // flex-start
        });

        var flexGrow = node.GetProperty("flex-grow");
        layout.SetFlexGrow(flexGrow == null ? (node.Type == "Page" ? 1 : 0) :
            Convert.ToSingle(flexGrow, CultureInfo.InvariantCulture));
    }

    private static float EstimateTextWidth(UiNode node)
    {
        var value = DuiValue.ToText(
            node.GetProperty("text") ?? node.GetProperty("label") ?? node.GetProperty("value"));
        if (value.Length == 0) return 8;

        var width = 8f;
        foreach (var character in value)
        {
            width += character switch
            {
                '\t' => 28,
                ' ' => 4,
                >= '\u2E80' and <= '\u9FFF' => 14,
                >= '\uAC00' and <= '\uD7AF' => 14,
                >= '\uF900' and <= '\uFAFF' => 14,
                _ => 8,
            };
        }

        return Math.Max(24, width);
    }

    private static void ApplyEdge(
        UiNode node,
        DuiLayoutNode layout,
        string property,
        DuiLayoutEdge edge,
        bool padding,
        float scale)
    {
        var value = node.GetProperty(property);
        if (value == null) return;
        var number = Convert.ToSingle(value, CultureInfo.InvariantCulture) * scale;
        if (padding) layout.SetPadding(edge, number); else layout.SetMargin(edge, number);
    }

    private static void ApplyLength(
        object? value,
        Action<float> points,
        Action<float> percent,
        float scale)
    {
        if (value == null)
        {
            return;
        }

        if (value is string text && text.EndsWith("%", StringComparison.Ordinal) &&
            float.TryParse(text.Substring(0, text.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var ratio))
        {
            percent(ratio);
            return;
        }

        if (value is string auto && auto == "auto")
        {
            return;
        }

        points(Convert.ToSingle(value, CultureInfo.InvariantCulture) * scale);
    }

    private static float ResolveLength(object? value, float fallback, float parent, float scale)
    {
        if (value == null) return fallback;
        if (value is string text && text.EndsWith("%", StringComparison.Ordinal) &&
            float.TryParse(text.Substring(0, text.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var ratio))
        {
            return parent * ratio * 0.01f;
        }

        if (value is string auto && auto == "auto") return fallback;
        return Convert.ToSingle(value, CultureInfo.InvariantCulture) * scale;
    }
}
