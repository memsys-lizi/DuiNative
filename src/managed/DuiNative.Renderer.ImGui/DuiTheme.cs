namespace DuiNative.Renderer.ImGui;

public sealed class DuiTheme
{
    public uint Backdrop { get; set; } = Color(7, 14, 18, 235);
    public uint Panel { get; set; } = Color(9, 20, 24, 224);
    public uint PanelRaised { get; set; } = Color(15, 31, 34, 238);
    public uint Border { get; set; } = Color(45, 78, 75, 150);
    public uint BorderHover { get; set; } = Color(99, 230, 194, 210);
    public uint Accent { get; set; } = Color(99, 230, 194, 255);
    public uint AccentMuted { get; set; } = Color(29, 71, 65, 240);
    public uint Text { get; set; } = Color(231, 241, 239, 255);
    public uint MutedText { get; set; } = Color(130, 151, 148, 255);
    public uint Error { get; set; } = Color(255, 105, 120, 255);
    public float Radius { get; set; } = 8;

    public static uint Color(byte red, byte green, byte blue, byte alpha)
    {
        return (uint)(red | (green << 8) | (blue << 16) | (alpha << 24));
    }
}
