using System;
using System.IO;
using System.Runtime.InteropServices;
using DuiNative.Native;

namespace DuiNative.Host.Unity;

internal static class DuiSystemFontResolver
{
    public static string? TryLoad(DuiNativeContext context, float sizePixels = 17)
    {
        foreach (var candidate in Candidates())
        {
            if (File.Exists(candidate) && context.LoadFontFile(candidate, sizePixels, true))
            {
                return candidate;
            }
        }
        return null;
    }

    private static string[] Candidates()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            return new[]
            {
                Path.Combine(fonts, "msyh.ttc"),
                Path.Combine(fonts, "msyhbd.ttc"),
                Path.Combine(fonts, "simhei.ttf"),
                Path.Combine(fonts, "simsun.ttc")
            };
        }
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return new[]
            {
                "/System/Library/Fonts/PingFang.ttc",
                "/System/Library/Fonts/STHeiti Light.ttc"
            };
        }
        return new[]
        {
            "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc",
            "/usr/share/fonts/opentype/noto/NotoSansCJKsc-Regular.otf",
            "/usr/share/fonts/truetype/wqy/wqy-microhei.ttc"
        };
    }
}
