# C# 数据与操作

TSX 只描述界面。游戏数据、配置和实际操作仍由 C# 管理。这样玩家端不需要运行 JavaScript，UI 每帧也不需要反射查找游戏对象。

## 暴露数据

```csharp
using DuiNative.Contracts;

[DuiModel("Settings")]
public sealed class SettingsModel
{
    [DuiValue]
    public DuiSignal<bool> Enabled { get; } = new(false);

    [DuiValue]
    public DuiSignal<float> Speed { get; } = new(800f);

    [DuiValue]
    public DuiSignal<string> Status { get; } = new("就绪");
}
```

`DuiSignal<T>` 可以理解为“值发生变化时会通知界面的盒子”。修改 `Enabled.Value` 后，只会更新依赖它的 UI。

## 暴露按钮操作

```csharp
[DuiCommand]
public void SetEnabled(bool value)
{
    Enabled.Value = value;
    Status.Value = value ? "已启用" : "已关闭";
}
```

TSX 对应：

```tsx
<Toggle
  label="启用功能"
  checked={model.enabled}
  onChange={command.setEnabled}
/>
<Text value={model.status} />
```

按钮点击后直接调用 C#。复杂计算、文件操作和游戏操作都放在 C#，TSX 只决定怎么显示。

## 需要等待的操作

耗时任务可以使用 `DuiAsyncCommand`：

```csharp
[DuiCommand]
public DuiAsyncCommand ImportConfig { get; }

public SettingsModel()
{
    ImportConfig = new DuiAsyncCommand(async work =>
    {
        await ReadConfig(work.CancellationToken);
        work.ReportProgress(1.0d);
    });
}
```

TSX 可以读取 `pending`、`progress`、`error`，并通过 `cancelWhenPending` 允许再次点击取消。运行中按钮会自动禁用或显示执行状态。

## 列表

`DuiList<T>` 适合设置项和动态列表：

```csharp
public sealed class PlayerRow
{
    [DuiValue] public int Id { get; init; }
    [DuiValue] public string Name { get; init; } = string.Empty;
}

[DuiValue]
public DuiList<PlayerRow> Players { get; } = new();
```

TSX 使用稳定的 `key`：

```tsx
<For each={model.players} key="id">
  {(player) => <Text value={player.name} />}
</For>
```

添加、删除和换序时，运行时会尽量复用原来的节点，不会因为一个列表变化而重建整页。

## 名称怎样对应

C# 的 `Status` 默认对应 TSX 的 `status`，`SetEnabled` 默认对应 `setEnabled`。`1.0.0` 中，TSX 的接口声明需要和 C# 手动保持一致；TypeScript 检查页面是否符合声明，游戏加载时会报告缺失绑定。框架不会扫描任意 C# 项目并自动改写开发者的类型文件。

## 生命周期

`IDuiPageLifecycle` 可用于页面挂载、显示、隐藏和卸载。`DuiHost.RegisterPage()`、`RegisterPack()` 和 `UnregisterMod()` 用于注册和移除 Mod 页面。

表格、图表、日志、树、菜单、对话框、通知等高层数据组件的完整实现保存在 `experimental/advanced-components` 分支，Core 主分支只保证基础数据绑定、命令和列表。
