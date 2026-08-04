using System;
using DuiNative.Host.Unity;
using UnityModManagerNet;

namespace DuiNative.Host.V1;

public static class Main
{
    public static bool Load(UnityModManager.ModEntry modEntry)
    {
        try
        {
            DuiUnityHostBehaviour.Create();
            modEntry.OnToggle = OnToggle;
            modEntry.Logger.Log("DuiNative shared host v1 loaded.");
            return true;
        }
        catch (Exception exception)
        {
            modEntry.Logger.Error("Unable to initialize DuiNative: " + exception);
            return false;
        }
    }

    private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
    {
        var host = DuiUnityHostBehaviour.Instance;
        if (host != null && !enabled && host.IsOpen)
        {
            host.Toggle();
        }

        return true;
    }
}
