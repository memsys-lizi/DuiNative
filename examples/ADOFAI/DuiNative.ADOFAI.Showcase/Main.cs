using System;
using System.IO;
using DuiNative.Binary;
using DuiNative.Host.Unity;
using UnityModManagerNet;

namespace DuiNative.ADOFAI.Showcase;

public static class Main
{
    private static ShowcaseModel? _model;

    public static bool Load(UnityModManager.ModEntry modEntry)
    {
        try
        {
            var viewPath = Path.Combine(modEntry.Path, "UI", "Showcase.duib");
            _model = new ShowcaseModel();
            var adapter = new ShowcaseModelDuiAdapter(_model);
            var host = DuiUnityHostBehaviour.Create();
            AdoFaiInputPatches.Install();
            host.HotReloaded += path => modEntry.Logger.Log("Hot reloaded " + path);
            host.HotReloadFailed += exception => modEntry.Logger.Error("Hot reload failed; the previous UI was kept: " + exception.Message);
            host.RuntimeFailed += exception => modEntry.Logger.Error("DuiNative runtime update failed; the previous UI tree was kept: " + exception.Message);
            host.OpenFile(viewPath, adapter, true);
            modEntry.OnToggle = OnToggle;
            modEntry.OnUpdate = OnUpdate;
            modEntry.Logger.Log("DuiNative Showcase loaded. Press F8 to open or close it.");
            return true;
        }
        catch (Exception exception)
        {
            modEntry.Logger.Error("Unable to load DuiNative Showcase: " + exception);
            return false;
        }
    }

    private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
    {
        var host = DuiUnityHostBehaviour.Instance;
        if (host != null && host.IsOpen != enabled)
        {
            host.Toggle();
        }

        return true;
    }

    private static void OnUpdate(UnityModManager.ModEntry modEntry, float deltaTime)
    {
        if (DuiUnityHostBehaviour.Instance?.IsOpen == true)
        {
            _model?.RecordFrame(deltaTime * 1000f);
        }
    }
}
