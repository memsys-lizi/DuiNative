using System;
using System.Runtime.InteropServices;
using System.Text;

namespace DuiNative.Native;

public static class DuiNativeAbi
{
    public const uint Version = 1;
}

public sealed class DuiNativeContext : IDisposable
{
    private IntPtr _handle;

    public DuiNativeContext()
    {
        _handle = NativeMethods.dui_context_create();
        if (_handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Unable to create the native DuiNative context.");
        }

        if (NativeMethods.dui_native_abi_version() != DuiNativeAbi.Version)
        {
            Dispose();
            throw new InvalidOperationException("The loaded DuiNative native library has an incompatible ABI.");
        }
    }

    public string DearImGuiVersion =>
        Marshal.PtrToStringAnsi(NativeMethods.dui_native_imgui_version()) ?? "unknown";

    public bool WantsCaptureMouse => NativeMethods.dui_wants_capture_mouse() != 0;
    public bool WantsCaptureKeyboard => NativeMethods.dui_wants_capture_keyboard() != 0;
    public bool KeyCaptureActive => NativeMethods.dui_key_capture_active(_handle) != 0;
    public bool FileDialogAvailable => NativeMethods.dui_file_dialog_available() != 0;
    public int DrawListCount => NativeMethods.dui_draw_list_count();
    public void ResetInput() => NativeMethods.dui_input_reset();

    public bool BeginSurface(DuiUtf8String stableId, float x, float y, float width, float height)
    {
        ThrowIfDisposed();
        return NativeMethods.dui_surface_begin(stableId.Pointer, x, y, width, height) != 0;
    }

    public void EndSurface() => NativeMethods.dui_surface_end();
    public bool BeginVirtualList(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        float height,
        float contentHeight,
        out float contentX,
        out float contentY,
        out float scrollY) =>
        NativeMethods.dui_virtual_list_begin(
            stableId.Pointer,
            x,
            y,
            width,
            height,
            contentHeight,
            out contentX,
            out contentY,
            out scrollY) != 0;
    public void EndVirtualList() => NativeMethods.dui_virtual_list_end();
    public void ScrollVirtualListToBottom() => NativeMethods.dui_virtual_list_scroll_to_bottom();
    public void SetCursor(float x, float y) => NativeMethods.dui_set_cursor(x, y);
    public void PushId(int id) => NativeMethods.dui_push_id(id);
    public void PopId() => NativeMethods.dui_pop_id();
    public bool InvisibleButton(DuiUtf8String stableId, float width, float height) =>
        NativeMethods.dui_invisible_button(stableId.Pointer, width, height) != 0;
    public bool InputText(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        DuiUtf8InputBuffer buffer) =>
        NativeMethods.dui_input_text(
            stableId.Pointer,
            x,
            y,
            width,
            buffer.Pointer,
            new UIntPtr((uint)buffer.Capacity)) != 0;
    public bool InputTextCommit(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        DuiUtf8InputBuffer buffer,
        bool requestFocus,
        out bool active,
        out bool deactivated)
    {
        var result = NativeMethods.dui_input_text_commit(
            stableId.Pointer, x, y, width, buffer.Pointer,
            new UIntPtr((uint)buffer.Capacity), requestFocus ? (byte)1 : (byte)0);
        active = (result & 2) != 0;
        deactivated = (result & 4) != 0;
        return (result & 1) != 0;
    }
    public void BeginDisabled(bool disabled) => NativeMethods.dui_begin_disabled(disabled ? (byte)1 : (byte)0);
    public void EndDisabled() => NativeMethods.dui_end_disabled();
    public bool ItemHovered => NativeMethods.dui_item_hovered() != 0;
    public bool ItemActive => NativeMethods.dui_item_active() != 0;
    public bool IsMouseHovering(float x1, float y1, float x2, float y2) =>
        NativeMethods.dui_mouse_hovering_rect(x1, y1, x2, y2) != 0;
    public bool IsMouseClicked(int button) => NativeMethods.dui_mouse_clicked(button) != 0;
    public bool IsMouseDoubleClicked(int button) => NativeMethods.dui_mouse_double_clicked(button) != 0;
    public bool IsKeyPressed(int key, bool repeat = false) =>
        NativeMethods.dui_key_pressed(key, repeat ? (byte)1 : (byte)0) != 0;
    public void GetMousePosition(out float x, out float y) => NativeMethods.dui_mouse_position(out x, out y);
    public void GetMouseDelta(out float x, out float y) => NativeMethods.dui_mouse_delta(out x, out y);
    public bool ClipboardAvailable => NativeMethods.dui_clipboard_available() != 0;
    public bool SetClipboardText(DuiUtf8String text) => NativeMethods.dui_clipboard_set_text(text.Pointer) != 0;
    public void GetTextSize(DuiUtf8String text, out float width, out float height) =>
        NativeMethods.dui_text_size(text.Pointer, out width, out height);
    public void DrawFilledRect(float x1, float y1, float x2, float y2, uint color, float rounding) =>
        NativeMethods.dui_draw_rect_filled(x1, y1, x2, y2, color, rounding);
    public void DrawRect(float x1, float y1, float x2, float y2, uint color, float rounding, float thickness) =>
        NativeMethods.dui_draw_rect(x1, y1, x2, y2, color, rounding, thickness);
    public void DrawLine(float x1, float y1, float x2, float y2, uint color, float thickness) =>
        NativeMethods.dui_draw_line(x1, y1, x2, y2, color, thickness);
    public void DrawText(float x, float y, uint color, DuiUtf8String text) =>
        NativeMethods.dui_draw_text(x, y, color, text.Pointer);
    public bool Slider(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        float minimum,
        float maximum,
        ref float value) =>
        NativeMethods.dui_slider_float(stableId.Pointer, x, y, width, minimum, maximum, ref value) != 0;
    public bool InputNumber(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        float step,
        ref float value) =>
        NativeMethods.dui_input_float(stableId.Pointer, x, y, width, step, ref value) != 0;
    public bool BeginCombo(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        DuiUtf8String preview) =>
        NativeMethods.dui_combo_begin(stableId.Pointer, x, y, width, preview.Pointer) != 0;
    public bool ComboItem(DuiUtf8String label, int index, bool selected, bool keepPopupOpen = false) =>
        NativeMethods.dui_combo_item(
            label.Pointer,
            index,
            selected ? (byte)1 : (byte)0,
            keepPopupOpen ? (byte)1 : (byte)0) != 0;
    public void ComboSeparator() => NativeMethods.dui_combo_separator();
    public void EndCombo() => NativeMethods.dui_combo_end();
    public bool RangeSlider(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        float speed,
        float minimum,
        float maximum,
        ref float lower,
        ref float upper) =>
        NativeMethods.dui_drag_float_range2(
            stableId.Pointer,
            x,
            y,
            width,
            speed,
            minimum,
            maximum,
            ref lower,
            ref upper) != 0;
    public bool ColorEdit(
        DuiUtf8String stableId,
        float x,
        float y,
        float width,
        ref float red,
        ref float green,
        ref float blue,
        ref float alpha) =>
        NativeMethods.dui_color_edit4(
            stableId.Pointer,
            x,
            y,
            width,
            ref red,
            ref green,
            ref blue,
            ref alpha) != 0;
    public void DrawSpinner(
        float centerX,
        float centerY,
        float radius,
        float thickness,
        float time,
        uint color) =>
        NativeMethods.dui_draw_spinner(centerX, centerY, radius, thickness, time, color);

    public DuiNativeFontAtlas GetFontAtlas()
    {
        var pixels = NativeMethods.dui_font_atlas_rgba32(out var width, out var height, out var bytesPerPixel);
        return new DuiNativeFontAtlas(pixels, width, height, bytesPerPixel);
    }

    public void SetFontTexture(ulong textureId) => NativeMethods.dui_font_atlas_set_texture(textureId);

    public bool LoadFontFile(string path, float sizePixels, bool includeFullChinese = true)
    {
        ThrowIfDisposed();
        using (var encoded = new DuiUtf8String(path))
        {
            return NativeMethods.dui_font_load_file(
                encoded.Pointer,
                sizePixels,
                includeFullChinese ? (byte)1 : (byte)0) != 0;
        }
    }

    public void MakeCurrent()
    {
        ThrowIfDisposed();
        NativeMethods.dui_context_set_current(_handle);
    }

    public void BeginFrame(float width, float height, float deltaTime, float scale)
    {
        MakeCurrent();
        NativeMethods.dui_begin_frame(width, height, deltaTime, scale);
    }

    public void EndFrame()
    {
        ThrowIfDisposed();
        NativeMethods.dui_end_frame();
    }

    public void AddMousePosition(float x, float y) => NativeMethods.dui_input_mouse_position(x, y);
    public void AddMouseButton(int button, bool down) =>
        NativeMethods.dui_input_mouse_button(button, down ? (byte)1 : (byte)0);
    public void AddMouseWheel(float horizontal, float vertical) =>
        NativeMethods.dui_input_mouse_wheel(horizontal, vertical);
    public void AddKey(int imguiKey, bool down) =>
        NativeMethods.dui_input_key(imguiKey, down ? (byte)1 : (byte)0);
    public void BeginKeyCapture()
    {
        ThrowIfDisposed();
        NativeMethods.dui_key_capture_begin(_handle);
    }
    public void CancelKeyCapture()
    {
        ThrowIfDisposed();
        NativeMethods.dui_key_capture_cancel(_handle);
    }
    public void SubmitCapturedKey(string gesture)
    {
        ThrowIfDisposed();
        using (var value = new DuiUtf8String(gesture))
        {
            NativeMethods.dui_key_capture_submit(_handle, value.Pointer);
        }
    }
    public string? TakeCapturedKey()
    {
        ThrowIfDisposed();
        var pointer = NativeMethods.dui_key_capture_take(_handle);
        return pointer == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(pointer);
    }
    public bool OpenFileDialog(DuiUtf8String title, DuiUtf8InputBuffer output)
    {
        ThrowIfDisposed();
        return NativeMethods.dui_open_file_dialog(
            title.Pointer,
            output.Pointer,
            new UIntPtr((uint)output.Capacity)) != 0;
    }
    public unsafe void AddText(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text + "\0");
        fixed (byte* pointer = bytes)
        {
            NativeMethods.dui_input_text_utf8((IntPtr)pointer);
        }
    }

    public DuiNativeDrawList GetDrawList(int index)
    {
        ThrowIfDisposed();
        if (index < 0 || index >= DrawListCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var vertices = NativeMethods.dui_draw_vertices(index, out var vertexCount);
        var indices = NativeMethods.dui_draw_indices(index, out var indexCount, out var indexSize);
        return new DuiNativeDrawList(index, vertices, vertexCount, indices, indexCount, indexSize);
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            NativeMethods.dui_context_destroy(_handle);
            _handle = IntPtr.Zero;
        }

        GC.SuppressFinalize(this);
    }

    private void ThrowIfDisposed()
    {
        if (_handle == IntPtr.Zero)
        {
            throw new ObjectDisposedException(nameof(DuiNativeContext));
        }
    }
}

public sealed class DuiUtf8String : IDisposable
{
    public DuiUtf8String(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value + "\0");
        Pointer = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, Pointer, bytes.Length);
    }

    public IntPtr Pointer { get; private set; }

    public void Dispose()
    {
        if (Pointer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(Pointer);
            Pointer = IntPtr.Zero;
        }

        GC.SuppressFinalize(this);
    }
}

public readonly struct DuiNativeFontAtlas
{
    internal DuiNativeFontAtlas(IntPtr pixels, int width, int height, int bytesPerPixel)
    {
        Pixels = pixels;
        Width = width;
        Height = height;
        BytesPerPixel = bytesPerPixel;
    }

    public IntPtr Pixels { get; }
    public int Width { get; }
    public int Height { get; }
    public int BytesPerPixel { get; }
}

public readonly struct DuiNativeDrawList
{
    internal DuiNativeDrawList(
        int index,
        IntPtr vertices,
        int vertexCount,
        IntPtr indices,
        int indexCount,
        int indexSize)
    {
        Index = index;
        Vertices = vertices;
        VertexCount = vertexCount;
        Indices = indices;
        IndexCount = indexCount;
        IndexSize = indexSize;
    }

    public int Index { get; }
    public IntPtr Vertices { get; }
    public int VertexCount { get; }
    public IntPtr Indices { get; }
    public int IndexCount { get; }
    public int IndexSize { get; }
    public int CommandCount => NativeMethods.dui_draw_command_count(Index);

    public DuiNativeDrawCommand GetCommand(int commandIndex)
    {
        if (NativeMethods.dui_draw_command(Index, commandIndex, out var command) == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(commandIndex));
        }

        return command;
    }
}
