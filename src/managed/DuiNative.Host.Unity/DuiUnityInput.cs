using System;
using System.Collections.Generic;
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
    private static readonly CaptureKey[] CaptureKeys = CreateCaptureKeys();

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

        if (context.KeyCaptureActive)
        {
            CaptureNextKey(context);
        }

        if (!string.IsNullOrEmpty(Input.inputString))
        {
            context.AddText(Input.inputString);
        }
    }

    private static void CaptureNextKey(DuiNativeContext context)
    {
        foreach (var key in CaptureKeys)
        {
            if (!Input.GetKeyDown(key.Key)) continue;
            context.SubmitCapturedKey(FormatGesture(key.Name));
            return;
        }
    }

    private static string FormatGesture(string key)
    {
        var prefix = string.Empty;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) prefix += "Ctrl+";
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) prefix += "Shift+";
        if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) prefix += "Alt+";
        if (Input.GetKey(KeyCode.LeftWindows) || Input.GetKey(KeyCode.RightWindows)) prefix += "Super+";
        return prefix + key;
    }

    private static CaptureKey[] CreateCaptureKeys()
    {
        var values = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        var result = new List<CaptureKey>(values.Length);
        foreach (var key in values)
        {
            var name = key.ToString();
            if (name == "None" || IsModifier(name) ||
                name.StartsWith("Mouse", StringComparison.Ordinal) ||
                name.StartsWith("Joystick", StringComparison.Ordinal)) continue;
            if (name.StartsWith("Alpha", StringComparison.Ordinal) && name.Length == 6)
                name = name.Substring(5);
            result.Add(new CaptureKey(key, name));
        }
        return result.ToArray();
    }

    private static bool IsModifier(string name) =>
        name == "LeftControl" || name == "RightControl" ||
        name == "LeftShift" || name == "RightShift" ||
        name == "LeftAlt" || name == "RightAlt" ||
        name == "LeftWindows" || name == "RightWindows" ||
        name == "AltGr";

    private readonly struct CaptureKey
    {
        public CaptureKey(KeyCode key, string name)
        {
            Key = key;
            Name = name;
        }
        public KeyCode Key { get; }
        public string Name { get; }
    }
}
