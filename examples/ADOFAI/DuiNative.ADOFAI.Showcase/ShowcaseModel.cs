using System;
using System.Collections.Generic;
using DuiNative.Contracts;

namespace DuiNative.ADOFAI.Showcase;

[DuiModel("ShowcaseModel")]
public sealed class ShowcaseModel
{
    public ShowcaseModel()
    {
        Enabled = new DuiSignal<bool>(true);
        Advanced = new DuiSignal<bool>(false);
        Speed = new DuiSignal<float>(800);
        Blur = new DuiSignal<float>(18);
        AccentColor = new DuiSignal<string>("#63E6C2");
        Status = new DuiSignal<string>("DuiNative 已连接到 ADOFAI");
    }

    [DuiValue] public DuiSignal<bool> Enabled { get; }
    [DuiValue] public DuiSignal<bool> Advanced { get; }
    [DuiValue] public DuiSignal<float> Speed { get; }
    [DuiValue] public DuiSignal<float> Blur { get; }
    [DuiValue] public DuiSignal<string> AccentColor { get; }
    [DuiValue] public DuiSignal<string> Status { get; }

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
    public void ExportConfiguration()
    {
        Status.Value = "演示配置已经导出";
    }
}
