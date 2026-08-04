using System;
using System.Runtime.InteropServices;

namespace DuiNative.Native;

internal static class NativeMethods
{
    internal const string Library = "duinative_native_v1";

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint dui_native_abi_version();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_native_imgui_version();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_context_create();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_context_destroy(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_context_set_current(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_begin_frame(float width, float height, float deltaTime, float scale);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_end_frame();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_input_mouse_position(float x, float y);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_input_mouse_button(int button, byte down);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_input_mouse_wheel(float horizontal, float vertical);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_input_key(int key, byte down);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_input_text_utf8(IntPtr text);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_input_reset();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_key_capture_begin(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_key_capture_cancel(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_key_capture_active(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_key_capture_submit(IntPtr context, IntPtr gesture);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_key_capture_take(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_file_dialog_available();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_open_file_dialog(IntPtr title, IntPtr output, UIntPtr outputCapacity);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_wants_capture_mouse();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_wants_capture_keyboard();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_surface_begin(IntPtr stableId, float x, float y, float width, float height);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_surface_end();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_virtual_list_begin(
        IntPtr stableId,
        float x,
        float y,
        float width,
        float height,
        float contentHeight,
        out float contentX,
        out float contentY,
        out float scrollY);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_virtual_list_end();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_virtual_list_scroll_to_bottom();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_set_cursor(float x, float y);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_push_id(int id);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_pop_id();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_invisible_button(IntPtr stableId, float width, float height);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_input_text(
        IntPtr stableId,
        float x,
        float y,
        float width,
        IntPtr buffer,
        UIntPtr capacity);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_input_text_commit(
        IntPtr stableId,
        float x,
        float y,
        float width,
        IntPtr buffer,
        UIntPtr capacity,
        byte requestFocus);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_begin_disabled(byte disabled);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_end_disabled();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_item_hovered();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_item_active();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_mouse_hovering_rect(float x1, float y1, float x2, float y2);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_mouse_clicked(int button);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_mouse_double_clicked(int button);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_key_pressed(int key, byte repeat);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_mouse_position(out float x, out float y);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_mouse_delta(out float x, out float y);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_clipboard_available();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_clipboard_set_text(IntPtr text);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_text_size(IntPtr text, out float width, out float height);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_draw_rect_filled(
        float x1, float y1, float x2, float y2, uint color, float rounding);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_draw_rect(
        float x1, float y1, float x2, float y2, uint color, float rounding, float thickness);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_draw_line(
        float x1, float y1, float x2, float y2, uint color, float thickness);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_draw_text(float x, float y, uint color, IntPtr text);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_slider_float(
        IntPtr stableId,
        float x,
        float y,
        float width,
        float minimum,
        float maximum,
        ref float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_input_float(
        IntPtr stableId,
        float x,
        float y,
        float width,
        float step,
        ref float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_combo_begin(
        IntPtr stableId,
        float x,
        float y,
        float width,
        IntPtr preview);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_combo_item(IntPtr label, int index, byte selected, byte keepPopupOpen);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_combo_separator();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_combo_end();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_drag_float_range2(
        IntPtr stableId,
        float x,
        float y,
        float width,
        float speed,
        float minimum,
        float maximum,
        ref float lower,
        ref float upper);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_color_edit4(
        IntPtr stableId,
        float x,
        float y,
        float width,
        ref float red,
        ref float green,
        ref float blue,
        ref float alpha);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_draw_spinner(
        float centerX,
        float centerY,
        float radius,
        float thickness,
        float time,
        uint color);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_font_atlas_rgba32(out int width, out int height, out int bytesPerPixel);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_font_atlas_set_texture(ulong textureId);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_font_load_file(IntPtr path, float sizePixels, byte chineseFull);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int dui_draw_list_count();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_draw_vertices(int list, out int count);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_draw_indices(int list, out int count, out int indexSize);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int dui_draw_command_count(int list);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_draw_command(int list, int command, out DuiNativeDrawCommand output);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr dui_layout_node_create();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_node_destroy(IntPtr node);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_node_insert_child(IntPtr node, IntPtr child, UIntPtr index);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_node_remove_child(IntPtr node, IntPtr child);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_width(IntPtr node, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_height(IntPtr node, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_width_percent(IntPtr node, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_height_percent(IntPtr node, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_flex_direction(IntPtr node, int direction);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_flex_grow(IntPtr node, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_position_type(IntPtr node, int value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_align_items(IntPtr node, int value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_justify_content(IntPtr node, int value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_display(IntPtr node, int visible);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_gap(IntPtr node, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_padding(IntPtr node, int edge, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_set_margin(IntPtr node, int edge, float value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void dui_layout_calculate(
        IntPtr node, float availableWidth, float availableHeight, int direction);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern float dui_layout_left(IntPtr node);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern float dui_layout_top(IntPtr node);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern float dui_layout_width(IntPtr node);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern float dui_layout_height(IntPtr node);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte dui_layout_had_overflow(IntPtr node);
}

[StructLayout(LayoutKind.Sequential)]
public struct DuiNativeDrawVertex
{
    public float PositionX;
    public float PositionY;
    public float UvX;
    public float UvY;
    public uint Color;
}

[StructLayout(LayoutKind.Sequential)]
public struct DuiNativeDrawCommand
{
    public float ClipX;
    public float ClipY;
    public float ClipZ;
    public float ClipW;
    public ulong TextureId;
    public uint ElementCount;
    public uint IndexOffset;
    public uint VertexOffset;
    public byte HasUserCallback;
}
