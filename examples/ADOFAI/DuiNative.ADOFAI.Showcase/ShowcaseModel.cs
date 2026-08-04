using System;
using System.Linq;
using System.Threading.Tasks;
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
        FrameTimes = new DuiMultiPlotBuffer(240);
        _frameTimeSeries = FrameTimes.AddSeries("frame", "实际帧耗时", "#63E6C2");
        _frameBudgetSeries = FrameTimes.AddSeries("budget", "60 FPS 预算", "#FFBE50");
        RuntimeLogs = new DuiLogBuffer(200);
        RuntimeLogs.Add("高频日志通道已连接");
        DataComponentsOpen = new DuiSignal<bool>(false);
        SelectedMetric = new DuiSignal<int>(1);
        MetricSortKey = new DuiSignal<string>("name");
        MetricSortDirection = new DuiSignal<string>("ascending");
        ComponentTree = new DuiTreeBuffer();
        ComponentTree.Add(new DuiTreeItem(1, 0, "DuiNative Showcase", true, true));
        ComponentTree.Add(new DuiTreeItem(2, 1, "实时参数", true, true));
        ComponentTree.Add(new DuiTreeItem(3, 2, "速度与模糊"));
        ComponentTree.Add(new DuiTreeItem(4, 2, "颜色和显示模式"));
        ComponentTree.Add(new DuiTreeItem(5, 1, "数据组件", true));
        ComponentTree.Add(new DuiTreeItem(6, 2, "曲线、日志和表格"));
        KeyStates = new DuiKeyBuffer(
            new DuiKeyDefinition(0, "F8"),
            new DuiKeyDefinition(1, "A"),
            new DuiKeyDefinition(2, "D"),
            new DuiKeyDefinition(3, "Space"),
            new DuiKeyDefinition(4, "J"),
            new DuiKeyDefinition(5, "K"),
            new DuiKeyDefinition(6, "L"),
            new DuiKeyDefinition(7, "Shift"));
        MenuHotkey = new DuiSignal<string>("F8");
        ImportedFile = new DuiSignal<string>(string.Empty);
        Status = new DuiSignal<string>("DuiNative 已连接到 ADOFAI");
        SimulateWork = new DuiAsyncCommand(async context =>
        {
            Status.Value = "正在执行可取消任务";
            try
            {
                for (var step = 1; step <= 10; step++)
                {
                    await Task.Delay(120, context.CancellationToken);
                    context.ReportProgress(step / 10d);
                }
                Status.Value = "可取消任务已经完成";
            }
            finally
            {
                if (context.CancellationToken.IsCancellationRequested)
                    Status.Value = "可取消任务已经取消";
            }
        });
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
    private readonly int _frameTimeSeries;
    private readonly int _frameBudgetSeries;
    [DuiValue] public DuiMultiPlotBuffer FrameTimes { get; }
    [DuiValue] public DuiLogBuffer RuntimeLogs { get; }
    [DuiValue] public DuiSignal<bool> DataComponentsOpen { get; }
    [DuiValue] public DuiSignal<int> SelectedMetric { get; }
    [DuiValue] public DuiSignal<string> MetricSortKey { get; }
    [DuiValue] public DuiSignal<string> MetricSortDirection { get; }
    [DuiValue] public DuiTreeBuffer ComponentTree { get; }
    [DuiValue] public DuiKeyBuffer KeyStates { get; }
    [DuiValue] public DuiSignal<string> MenuHotkey { get; }
    [DuiValue] public DuiSignal<string> ImportedFile { get; }
    [DuiValue] public DuiSignal<string> Status { get; }
    [DuiValue] public DuiList<ShowcaseMetric> Metrics { get; }
    [DuiValue] public DuiList<ShowcaseLogEntry> LogEntries { get; }
    [DuiCommand] public DuiAsyncCommand SimulateWork { get; }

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

    [DuiCommand]
    public void SetDataComponentsOpen(bool value)
    {
        DataComponentsOpen.Value = value;
    }

    [DuiCommand]
    public void SetSelectedMetric(int value)
    {
        SelectedMetric.Value = value;
    }

    [DuiCommand]
    public void SortMetrics(string key, string direction)
    {
        MetricSortKey.Value = key;
        MetricSortDirection.Value = direction;
        Func<ShowcaseMetric, string> selector = key == "value"
            ? metric => metric.Value
            : metric => metric.Name;
        Metrics.Reset(direction == "descending"
            ? Metrics.OrderByDescending(selector, StringComparer.Ordinal)
            : Metrics.OrderBy(selector, StringComparer.Ordinal));
        Status.Value = "表格已按“" + key + "”" + (direction == "descending" ? "降序" : "升序") + "排列";
    }

    [DuiCommand]
    public void SetMetricCell(int rowKey, string column, object value)
    {
        for (var index = 0; index < Metrics.Count; index++)
        {
            var metric = Metrics[index];
            if (metric.Id != rowKey) continue;
            var text = value?.ToString() ?? string.Empty;
            Metrics.Replace(index, column == "name"
                ? new ShowcaseMetric(metric.Id, text, metric.Value)
                : new ShowcaseMetric(metric.Id, metric.Name, text));
            Status.Value = "已修改表格单元格";
            return;
        }
    }

    [DuiCommand]
    public void ResizeMetricColumn(string column, float width)
    {
        Status.Value = "列“" + column + "”宽度：" + width.ToString("F0");
    }

    [DuiCommand]
    public void RunMenuAction(string id)
    {
        Status.Value = "菜单操作：" + id;
        if (id == "export") ExportConfiguration();
        else if (id == "dialog") OpenDialog();
        else if (id == "toast") ShowToast();
    }

    [DuiCommand]
    public void SetMenuHotkey(string value)
    {
        MenuHotkey.Value = value;
        Status.Value = "菜单快捷键已修改为 " + value;
    }

    [DuiCommand]
    public void SetImportedFile(string value)
    {
        ImportedFile.Value = value;
        Status.Value = "已选择配置文件";
    }

    public void RecordFrame(float milliseconds)
    {
        var sample = FrameTimes.Version / 2f;
        FrameTimes.Add(_frameTimeSeries, sample, milliseconds);
        FrameTimes.Add(_frameBudgetSeries, sample, 16.667f);
        if (FrameTimes.Version % 240 == 0)
        {
            RuntimeLogs.Add("已采集 " + FrameTimes.Version + " 帧；当前 " + milliseconds.ToString("F2") + " ms");
        }
        var phase = FrameTimes.Version % 180;
        KeyStates.SetDown(1, phase >= 10 && phase < 28);
        KeyStates.SetDown(2, phase >= 45 && phase < 65);
        KeyStates.SetDown(3, phase >= 90 && phase < 105);
        KeyStates.SetDown(4, phase >= 130 && phase < 142);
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
