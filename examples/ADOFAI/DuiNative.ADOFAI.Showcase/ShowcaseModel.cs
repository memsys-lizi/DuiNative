using System;
using System.Threading.Tasks;
using DuiNative.Contracts;

namespace DuiNative.ADOFAI.Showcase;

[DuiModel("ShowcaseModel")]
public sealed class ShowcaseModel
{
    private int _frameCount;

    public ShowcaseModel()
    {
        Enabled = new DuiSignal<bool>(true);
        ParametersOpen = new DuiSignal<bool>(true);
        ShowDetails = new DuiSignal<bool>(false);
        Speed = new DuiSignal<float>(800);
        DisplayMode = new DuiSignal<string>("balanced");
        Note = new DuiSignal<string>(string.Empty);
        Status = new DuiSignal<string>("DuiNative Core 已连接到 ADOFAI");
        Metrics = new DuiList<ShowcaseMetric>();
        Metrics.Add(new ShowcaseMetric(1, "运行时", "C# / Yoga / Dear ImGui"));
        Metrics.Add(new ShowcaseMetric(2, "界面文件", ".dui.tsx → .duib"));
        Metrics.Add(new ShowcaseMetric(3, "玩家端", "不运行 JavaScript"));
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
    }

    [DuiValue] public DuiSignal<bool> Enabled { get; }
    [DuiValue] public DuiSignal<bool> ParametersOpen { get; }
    [DuiValue] public DuiSignal<bool> ShowDetails { get; }
    [DuiValue] public DuiSignal<float> Speed { get; }
    [DuiValue] public DuiSignal<string> DisplayMode { get; }
    [DuiValue] public DuiSignal<string> Note { get; }
    [DuiValue] public DuiSignal<string> Status { get; }
    [DuiValue] public DuiList<ShowcaseMetric> Metrics { get; }
    [DuiCommand] public DuiAsyncCommand SimulateWork { get; }

    [DuiCommand]
    public void SetEnabled(bool value)
    {
        Enabled.Value = value;
        Status.Value = value ? "界面功能已启用" : "界面功能已暂停";
    }

    [DuiCommand]
    public void SetParametersOpen(bool value) => ParametersOpen.Value = value;

    [DuiCommand]
    public void SetShowDetails(bool value) => ShowDetails.Value = value;

    [DuiCommand]
    public void SetSpeed(float value)
    {
        Speed.Value = Math.Max(100, Math.Min(1200, value));
        Status.Value = "速度已更新为 " + Speed.Value.ToString("F0");
    }

    [DuiCommand]
    public void SetDisplayMode(string value)
    {
        DisplayMode.Value = value;
        Status.Value = "显示模式已切换为 " + value;
    }

    [DuiCommand]
    public void SetNote(string value) => Note.Value = value ?? string.Empty;

    [DuiCommand]
    public void ExportConfiguration() => Status.Value = "演示配置已经导出";

    public void RecordFrame(float milliseconds)
    {
        _frameCount++;
        if (_frameCount % 120 == 0)
            Status.Value = "UI 运行中：最近帧耗时 " + milliseconds.ToString("F2") + " ms";
    }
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
