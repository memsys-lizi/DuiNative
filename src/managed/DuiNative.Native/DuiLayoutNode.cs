using System;

namespace DuiNative.Native;

public enum DuiFlexDirection
{
    Column = 0,
    ColumnReverse = 1,
    Row = 2,
    RowReverse = 3
}

public enum DuiLayoutEdge
{
    Left = 0,
    Top = 1,
    Right = 2,
    Bottom = 3,
    Start = 4,
    End = 5,
    Horizontal = 6,
    Vertical = 7,
    All = 8
}

public enum DuiPositionType
{
    Static = 0,
    Relative = 1,
    Absolute = 2
}

public sealed class DuiLayoutNode : IDisposable
{
    private IntPtr _handle;

    public DuiLayoutNode()
    {
        _handle = NativeMethods.dui_layout_node_create();
        if (_handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Unable to create a Yoga layout node.");
        }
    }

    public float Left => NativeMethods.dui_layout_left(Handle);
    public float Top => NativeMethods.dui_layout_top(Handle);
    public float Width => NativeMethods.dui_layout_width(Handle);
    public float Height => NativeMethods.dui_layout_height(Handle);
    public bool HadOverflow => NativeMethods.dui_layout_had_overflow(Handle) != 0;

    internal IntPtr Handle =>
        _handle != IntPtr.Zero ? _handle : throw new ObjectDisposedException(nameof(DuiLayoutNode));

    public void InsertChild(DuiLayoutNode child, int index) =>
        NativeMethods.dui_layout_node_insert_child(Handle, child.Handle, new UIntPtr((uint)index));
    public void RemoveChild(DuiLayoutNode child) =>
        NativeMethods.dui_layout_node_remove_child(Handle, child.Handle);
    public void SetWidth(float value) => NativeMethods.dui_layout_set_width(Handle, value);
    public void SetHeight(float value) => NativeMethods.dui_layout_set_height(Handle, value);
    public void SetWidthPercent(float value) => NativeMethods.dui_layout_set_width_percent(Handle, value);
    public void SetHeightPercent(float value) => NativeMethods.dui_layout_set_height_percent(Handle, value);
    public void SetFlexDirection(DuiFlexDirection value) =>
        NativeMethods.dui_layout_set_flex_direction(Handle, (int)value);
    public void SetFlexGrow(float value) => NativeMethods.dui_layout_set_flex_grow(Handle, value);
    public void SetPositionType(DuiPositionType value) =>
        NativeMethods.dui_layout_set_position_type(Handle, (int)value);
    public void SetAlignItems(int value) => NativeMethods.dui_layout_set_align_items(Handle, value);
    public void SetJustifyContent(int value) => NativeMethods.dui_layout_set_justify_content(Handle, value);
    public void SetVisible(bool value) => NativeMethods.dui_layout_set_display(Handle, value ? 1 : 0);
    public void SetGap(float value) => NativeMethods.dui_layout_set_gap(Handle, value);
    public void SetPadding(DuiLayoutEdge edge, float value) =>
        NativeMethods.dui_layout_set_padding(Handle, (int)edge, value);
    public void SetMargin(DuiLayoutEdge edge, float value) =>
        NativeMethods.dui_layout_set_margin(Handle, (int)edge, value);
    public void Calculate(float width, float height, bool rightToLeft = false) =>
        NativeMethods.dui_layout_calculate(Handle, width, height, rightToLeft ? 1 : 0);

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            NativeMethods.dui_layout_node_destroy(_handle);
            _handle = IntPtr.Zero;
        }

        GC.SuppressFinalize(this);
    }
}
