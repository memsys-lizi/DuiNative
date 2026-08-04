using DuiNative.Native;
using System;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;

namespace DuiNative.Native.Tests;

public sealed class NativeSmokeTests
{
    [Fact]
    public void DearImGuiContextProducesDrawData()
    {
        using var context = new DuiNativeContext();
        Assert.False(string.IsNullOrWhiteSpace(context.DearImGuiVersion));
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) Assert.True(context.FileDialogAvailable);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var font = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "msyh.ttc");
            if (File.Exists(font)) Assert.True(context.LoadFontFile(font, 17, true));
        }

        var atlas = context.GetFontAtlas();
        Assert.True(atlas.Width > 0);
        Assert.True(atlas.Height > 0);
        Assert.Equal(4, atlas.BytesPerPixel);
        context.SetFontTexture(1);
        context.BeginKeyCapture();
        Assert.True(context.KeyCaptureActive);
        context.SubmitCapturedKey("Ctrl+K");
        Assert.False(context.KeyCaptureActive);
        Assert.Equal("Ctrl+K", context.TakeCapturedKey());
        Assert.Null(context.TakeCapturedKey());

        context.AddMousePosition(123, 45);
        context.BeginFrame(800, 600, 1f / 60f, 1);
        context.GetMousePosition(out var mouseX, out var mouseY);
        Assert.Equal(123, mouseX, 2);
        Assert.Equal(45, mouseY, 2);
        Assert.False(context.IsMouseClicked(0));
        Assert.False(context.IsMouseDoubleClicked(0));
        Assert.False(context.IsKeyPressed(526));
        context.GetMouseDelta(out _, out _);
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) Assert.True(context.ClipboardAvailable);
        context.ResetInput();
        using var surfaceId = new DuiUtf8String("DuiNative.Native.Tests");
        using var text = new DuiUtf8String("native smoke test");
        context.BeginSurface(surfaceId, 0, 0, 800, 600);
        context.DrawFilledRect(10, 10, 220, 60, 0xff332211, 8);
        context.DrawText(20, 20, 0xffffffff, text);
        context.GetTextSize(text, out var textWidth, out var textHeight);
        Assert.True(textWidth > 0);
        Assert.True(textHeight > 0);
        using (var inputId = new DuiUtf8String("##native-input"))
        using (var input = new DuiUtf8InputBuffer())
        {
            input.Set("中文输入");
            context.InputText(inputId, 20, 80, 200, input);
            Assert.Equal("中文输入", input.ReadChanged());
        }
        using (var numberId = new DuiUtf8String("##native-number"))
        using (var comboId = new DuiUtf8String("##native-combo"))
        using (var colorId = new DuiUtf8String("##native-color"))
        using (var preview = new DuiUtf8String("平衡"))
        using (var option = new DuiUtf8String("平衡"))
        {
            var number = 12.5f;
            context.InputNumber(numberId, 20, 120, 200, 0.5f, ref number);
            var lower = 10f;
            var upper = 90f;
            context.RangeSlider(numberId, 240, 160, 200, 1, 0, 100, ref lower, ref upper);
            context.BeginDisabled(true);
            if (context.BeginCombo(comboId, 20, 160, 200, preview))
            {
                context.ComboItem(option, 0, true);
                context.ComboSeparator();
                context.EndCombo();
            }
            context.EndDisabled();
            var red = 0.4f;
            var green = 0.9f;
            var blue = 0.7f;
            var alpha = 1f;
            context.ColorEdit(colorId, 20, 200, 200, ref red, ref green, ref blue, ref alpha);
            context.DrawSpinner(260, 220, 12, 3, 0.5f, 0xffc2e663);
        }
        using (var listId = new DuiUtf8String("##native-virtual-list"))
        {
            context.BeginVirtualList(
                listId,
                240,
                10,
                200,
                120,
                2000,
                out var contentX,
                out var contentY,
                out var scrollY);
            Assert.True(contentX >= 0);
            Assert.True(contentY >= 0);
            Assert.True(scrollY >= 0);
            context.EndVirtualList();
        }
        context.EndSurface();
        context.EndFrame();

        Assert.True(context.DrawListCount > 0);
        Assert.True(context.GetDrawList(0).VertexCount > 0);
    }

    [Fact]
    public void YogaCalculatesNestedLayout()
    {
        using var root = new DuiLayoutNode();
        using var child = new DuiLayoutNode();
        root.SetWidth(800);
        root.SetHeight(600);
        root.SetFlexDirection(DuiFlexDirection.Row);
        child.SetWidthPercent(50);
        child.SetHeight(100);
        root.InsertChild(child, 0);

        root.Calculate(800, 600);

        Assert.Equal(800, root.Width, 2);
        Assert.Equal(600, root.Height, 2);
        Assert.Equal(400, child.Width, 2);
        Assert.Equal(100, child.Height, 2);

        child.SetVisible(false);
        root.Calculate(800, 600);
        Assert.Equal(0, child.Width, 2);
        Assert.Equal(0, child.Height, 2);
    }

    [Fact]
    public void AbsoluteOverlayDoesNotTakeSpaceFromNormalContent()
    {
        using var root = new DuiLayoutNode();
        using var first = new DuiLayoutNode();
        using var overlay = new DuiLayoutNode();
        using var second = new DuiLayoutNode();
        root.SetWidth(800);
        root.SetHeight(600);
        first.SetHeight(100);
        overlay.SetWidth(300);
        overlay.SetHeight(200);
        overlay.SetPositionType(DuiPositionType.Absolute);
        second.SetHeight(100);
        root.InsertChild(first, 0);
        root.InsertChild(overlay, 1);
        root.InsertChild(second, 2);

        root.Calculate(800, 600);

        Assert.Equal(0, first.Top, 2);
        Assert.Equal(100, second.Top, 2);
        Assert.Equal(300, overlay.Width, 2);
    }
}
