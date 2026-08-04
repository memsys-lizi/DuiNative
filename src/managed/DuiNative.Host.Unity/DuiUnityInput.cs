using DuiNative.Native;
using UnityEngine;

namespace DuiNative.Host.Unity;

internal static class DuiUnityInput
{
    private static readonly (KeyCode Unity, int ImGui)[] Keys =
    {
        (KeyCode.Tab, 512),
        (KeyCode.LeftArrow, 513),
        (KeyCode.RightArrow, 514),
        (KeyCode.UpArrow, 515),
        (KeyCode.DownArrow, 516),
        (KeyCode.Return, 525),
        (KeyCode.Escape, 526),
        (KeyCode.Backspace, 523),
        (KeyCode.Delete, 522),
        (KeyCode.Home, 519),
        (KeyCode.End, 520),
        (KeyCode.A, 546),
        (KeyCode.C, 548),
        (KeyCode.V, 567),
        (KeyCode.X, 569),
        (KeyCode.Y, 570),
        (KeyCode.Z, 571)
    };

    public static void Update(DuiNativeContext context)
    {
        var mouse = Input.mousePosition;
        context.AddMousePosition(mouse.x, Screen.height - mouse.y);
        for (var button = 0; button < 5; button++)
        {
            if (Input.GetMouseButtonDown(button)) context.AddMouseButton(button, true);
            if (Input.GetMouseButtonUp(button)) context.AddMouseButton(button, false);
        }

        var wheel = Input.mouseScrollDelta;
        if (wheel.x != 0 || wheel.y != 0)
        {
            context.AddMouseWheel(wheel.x, wheel.y);
        }

        foreach (var key in Keys)
        {
            if (Input.GetKeyDown(key.Unity)) context.AddKey(key.ImGui, true);
            if (Input.GetKeyUp(key.Unity)) context.AddKey(key.ImGui, false);
        }

        context.AddKey(4096, Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
        context.AddKey(8192, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        context.AddKey(16384, Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
        context.AddKey(32768, Input.GetKey(KeyCode.LeftWindows) || Input.GetKey(KeyCode.RightWindows));

        if (!string.IsNullOrEmpty(Input.inputString))
        {
            context.AddText(Input.inputString);
        }
    }
}
