using System;
using DuiNative.Contracts;

namespace DuiNative.ADOFAI.Showcase;

[DuiModel("ShowcaseModel")]
public sealed class ShowcaseModel
{
    public ShowcaseModel()
    {
        Enabled = new DuiSignal<bool>(true);
        Advanced = new DuiSignal<bool>(false);
        ParametersOpen = new DuiSignal<bool>(true);
        Speed = new DuiSignal<float>(800);
        Blur = new DuiSignal<float>(18);
        AccentColor = new DuiSignal<string>("#63E6C2");
        DisplayMode = new DuiSignal<string>("balanced");
        SpeedRange = new DuiSignal<float[]>(new[] { 300f, 1000f });
        ActivePanels = new DuiSignal<string[]>(new[] { "frame-time", "key-viewer" });
        LoadProgress = new DuiSignal<float>(0.68f);
        DialogOpen = new DuiSignal<bool>(false);
        ToastVisible = new DuiSignal<bool>(false);
        TelemetryOpen = new DuiSignal<bool>(false);
        FrameTimes = new DuiPlotBuffer(240);
        RuntimeLogs = new DuiLogBuffer(200);
        RuntimeLogs.Add("高频日志通道已连接");
        Status = new DuiSignal<string>("DuiNative 已连接到 ADOFAI");
        Metrics = new DuiList<ShowcaseMetric>();
        Metrics.Add(new ShowcaseMetric(1, "运行时", "C# / Yoga / Dear ImGui"));
        Metrics.Add(new ShowcaseMetric(2, "脚本引擎", "玩家端无 JavaScript"));
        Metrics.Add(new ShowcaseMetric(3, "列表更新", "按稳定 id 复用节点"));
        LogEntries = new DuiList<ShowcaseLogEntry>();
        for (var index = 0; index < 200; index++)
        {
            LogEntries.Add(new ShowcaseLogEntry(index, "虚拟列表项目 " + index));
        }
    }

    [DuiValue] public DuiSignal<bool> Enabled { get; }
    [DuiValue] public DuiSignal<bool> Advanced { get; }
    [DuiValue] public DuiSignal<bool> ParametersOpen { get; }
    [DuiValue] public DuiSignal<float> Speed { get; }
    [DuiValue] public DuiSignal<float> Blur { get; }
    [DuiValue] public DuiSignal<string> AccentColor { get; }
    [DuiValue] public DuiSignal<string> DisplayMode { get; }
    [DuiValue] public DuiSignal<float[]> SpeedRange { get; }
    [DuiValue] public DuiSignal<string[]> ActivePanels { get; }
    [DuiValue] public DuiSignal<float> LoadProgress { get; }
    [DuiValue] public DuiSignal<bool> DialogOpen { get; }
    [DuiValue] public DuiSignal<bool> ToastVisible { get; }
    [DuiValue] public DuiSignal<bool> TelemetryOpen { get; }
    [DuiValue] public DuiPlotBuffer FrameTimes { get; }
    [DuiValue] public DuiLogBuffer RuntimeLogs { get; }
    [DuiValue] public DuiSignal<string> Status { get; }
    [DuiValue] public DuiList<ShowcaseMetric> Metrics { get; }
    [DuiValue] public DuiList<ShowcaseLogEntry> LogEntries { get; }

    [DuiCommand]
    public void SetEnabled(bool value)
    {
        Enabled.Value = value;
        Status.Value = value ? "界面功能已启用" : "界面功能已暂停";
    }

    [DuiCommand]
    public void SetAdvanced(bool value)
    {
        Advanced.Value = value;
    }

    [DuiCommand]
    public void SetParametersOpen(bool value)
    {
        ParametersOpen.Value = value;
    }

    [DuiCommand]
    public void SetSpeed(float value)
    {
        Speed.Value = Math.Max(100, Math.Min(1200, value));
    }

    [DuiCommand]
    public void SetBlur(float value)
    {
        Blur.Value = Math.Max(0, Math.Min(32, value));
    }

    [DuiCommand]
    public void SetAccentColor(string value)
    {
        AccentColor.Value = value;
    }

    [DuiCommand]
    public void SetDisplayMode(string value)
    {
        DisplayMode.Value = value;
        Status.Value = "显示模式已切换为 " + value;
    }

    [DuiCommand]
    public void SetSpeedRange(float[] value)
    {
        if (value == null || value.Length < 2) return;
        SpeedRange.Value = new[]
        {
            Math.Max(100, Math.Min(1200, value[0])),
            Math.Max(100, Math.Min(1200, value[1]))
        };
    }

    [DuiCommand]
    public void SetActivePanels(string[] value)
    {
        ActivePanels.Value = value ?? Array.Empty<string>();
        Status.Value = "已启用 " + ActivePanels.Value.Length + " 个面板";
    }

    [DuiCommand]
    public void OpenDialog()
    {
        DialogOpen.Value = true;
    }

    [DuiCommand]
    public void CloseDialog()
    {
        DialogOpen.Value = false;
    }

    [DuiCommand]
    public void ShowToast()
    {
        ToastVisible.Value = true;
    }

    [DuiCommand]
    public void DismissToast()
    {
        ToastVisible.Value = false;
    }

    [DuiCommand]
    public void SetTelemetryOpen(bool value)
    {
        TelemetryOpen.Value = value;
    }

    public void RecordFrame(float milliseconds)
    {
        FrameTimes.Add(milliseconds);
        if (FrameTimes.Version % 120 == 0)
        {
            RuntimeLogs.Add("已采集 " + FrameTimes.Version + " 帧；当前 " + milliseconds.ToString("F2") + " ms");
        }
    }

    [DuiCommand]
    public void ExportConfiguration()
    {
        Status.Value = "演示配置已经导出";
    }
}

public sealed class ShowcaseLogEntry
{
    public ShowcaseLogEntry(int id, string message)
    {
        Id = id;
        Message = message;
    }

    [DuiValue] public int Id { get; }
    [DuiValue] public string Message { get; }
}

public sealed class ShowcaseMetric
{
    public ShowcaseMetric(int id, string name, string value)
    {
        Id = id;
        Name = name;
        Value = value;
    }

    [DuiValue] public int Id { get; }
    [DuiValue] public string Name { get; }
    [DuiValue] public string Value { get; }
}
