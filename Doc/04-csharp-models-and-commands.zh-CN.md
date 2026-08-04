# C# 数据与操作

## 为什么要有这一层

TSX 只描述界面。游戏存档、配置、关卡状态和实际操作仍由 C# 管理。这样 UI 不能随意访问磁盘或游戏内部对象，也避免在游戏里运行脚本。

## 暴露只读数据

```csharp
using DuiNative.Contracts;

[DuiModel("Settings")]
public sealed partial class SettingsModel
{
    [DuiValue]
    public DuiSignal<bool> Enabled { get; } = new(false);

    [DuiValue]
    public DuiSignal<float> Speed { get; } = new(1.0f);

    [DuiValue]
    public DuiSignal<string> Status { get; } = new("就绪");
}
```

`DuiSignal<T>` 可以理解为“值发生变化时会通知界面的盒子”。修改 `Enabled.Value` 时，运行时只重新计算依赖这个值的绑定，不应该重新创建整页。

## 暴露 UI 可以调用的操作

```csharp
[DuiCommand]
public void SetEnabled(bool value)
{
    Enabled.Value = value;
}
```

TSX 对应：

```tsx
<Toggle checked={model.enabled} onChange={command.setEnabled} />
```

上面这种写法适合“点一下马上完成”的操作。如果操作需要读文件、扫描 Mod 或等待游戏完成一项工作，就把命令声明成一个长期存在的对象：

```csharp
[DuiCommand]
public DuiAsyncCommand ImportConfig { get; }

public SettingsModel()
{
    ImportConfig = new DuiAsyncCommand(async work =>
    {
        for (var step = 1; step <= 10; step++)
        {
            await ImportOnePart(work.CancellationToken);
            work.ReportProgress(step / 10d);
        }
    });
}
```

这里的 `work` 只是一次工作的控制器：`CancellationToken` 告诉底层“用户要求停止了”，`ReportProgress` 把 0 到 1 之间的完成比例交给界面。框架会自动保存四个状态：是否正在运行、目前进度、能否运行，以及最后一次错误。

TSX 可以直接读取这些状态：

```tsx
<Button
  text={command.importConfig.pending ? "取消导入" : "开始导入"}
  cancelWhenPending
  onClick={command.importConfig}
/>
<Progress value={command.importConfig.progress ? command.importConfig.progress : 0} />
<If when={command.importConfig.error != null}>
  <ErrorText value={command.importConfig.error ? command.importConfig.error.message : ""} />
</If>
```

按钮在任务运行时会显示转圈和进度条；出现错误时会显示红色边框。`cancelWhenPending` 表示再次点击正在运行的按钮会请求取消。如果不写它，按钮会在工作期间自动变成不可点击，防止同一项任务重复启动。

普通同步操作仍可使用 `[DuiCommand]` 方法、`DuiCommand` 或 `DuiCommand<T>`。复杂计算和真正的游戏操作全部留在 C#；TSX 只决定如何显示状态。

## 列表

`DuiList<T>` 会报告添加、删除、移动、替换和整体重置。动态 `<For>` 已能根据稳定 key 复用节点。列表项需要用 `[DuiValue]` 标出允许 UI 读取的属性：

```csharp
public sealed class PlayerRow
{
    [DuiValue] public int Id { get; init; }
    [DuiValue] public string Name { get; init; } = string.Empty;
}

[DuiValue]
public DuiList<PlayerRow> Players { get; } = new();
```

C# 生成器会为 `id` 和 `name` 生成直接读取分支，不在每帧使用反射。添加、删除、移动、替换和 `Reset` 会通知页面。`<VirtualList>` 会只保留可见行及少量缓冲行；列表项内部信号的单独订阅和嵌套列表仍未完成。

## 高频曲线和日志

普通列表适合设置项和数据表，但帧耗时或运行日志会不断追加。把每个点都做成 TSX 节点既浪费内存，也增加布局工作。DuiNative 因此提供固定容量的数据缓冲区：

```csharp
[DuiValue]
public DuiPlotBuffer FrameTimes { get; } = new(240);

[DuiValue]
public DuiLogBuffer RuntimeLogs { get; } = new(500);

public void RecordFrame(float milliseconds)
{
    FrameTimes.Add(milliseconds);
}

public void ReportError(string message)
{
    RuntimeLogs.Add(message, DuiLogLevel.Error);
}
```

同一张图需要比较多条曲线时，使用固定容量的多曲线缓冲区：

```csharp
[DuiValue]
public DuiMultiPlotBuffer Performance { get; } = new(240);

private readonly int _actual;
private readonly int _budget;

public MyModel()
{
    _actual = Performance.AddSeries("actual", "实际帧耗时", "#63E6C2");
    _budget = Performance.AddSeries("budget", "60 FPS 预算", "#FFBE50");
}

public void RecordFrame(float frameNumber, float milliseconds)
{
    Performance.Add(_actual, frameNumber, milliseconds);
    Performance.Add(_budget, frameNumber, 16.667f);
}
```

`AddSeries` 返回一个整数编号，后续写点时直接使用编号，不需要在每一帧按名称查找。每条曲线最多保留构造函数指定的 240 个点，旧点会自动被覆盖。

容量满后，最旧的数据会被覆盖，数组不会无限增长。绘制曲线时只读取数字；绘制日志时只读取滚动区域里看得到的行。稳定显示时不会把整份日志反复转成新字符串。

这两个缓冲区应当在 Unity 更新和 UI 绘制所在的同一个线程里修改。它们没有在每次写入时加锁，因为锁会影响高频采样；如果数据来自后台线程，请先由 Mod 自己把数据安全地转交到 Unity 主线程。

开发者也可以自己实现 `IDuiPlotSource`、`IDuiMultiPlotSource` 或 `IDuiLogSource`，例如直接读取游戏已有的环形缓冲区，而不必再复制一份数据。每次内容变化时增加 `Version`，绘制器就能判断内容是否需要更新。

## 树和按键状态

树使用“按显示顺序排好的节点”，每个节点记录自己的层级：

```csharp
[DuiValue]
public DuiTreeBuffer Components { get; } = new();

Components.Add(new DuiTreeItem(1, 0, "设置", hasChildren: true, expanded: true));
Components.Add(new DuiTreeItem(2, 1, "画面"));
Components.Add(new DuiTreeItem(3, 1, "输入"));
```

这里的 `depth` 为 `0` 表示最外层，`1` 表示它的直接子项。树的展开状态由组件按节点 id 保存，不需要每次折叠都重建数据；如果 Mod 需要保存展开状态，也可以通过 `onToggle` 接收节点 id 和新状态。

按键显示器先固定要展示的按键，游戏运行时只更新按下状态：

```csharp
[DuiValue]
public DuiKeyBuffer Keys { get; } = new(
    new DuiKeyDefinition(1, "A"),
    new DuiKeyDefinition(2, "D"),
    new DuiKeyDefinition(3, "Space"));

Keys.SetDown(1, true);  // 第一次按下时，次数自动加一
Keys.SetDown(1, false);
```

初始化完成后，`SetDown` 不建立新数组或新字典。若游戏已经有自己的按键统计，可直接实现 `IDuiKeySource`。

## 为什么不每帧使用字符串查找

C# 生成器会根据 `[DuiModel]`、`[DuiValue]` 和 `[DuiCommand]` 生成直接调用代码。运行时因此不必每帧拿着属性名字去反复搜索 C# 对象。

生成代码使用 Unity Mono 老项目也能识别的 C# 写法，不要求项目启用文件范围命名空间或可空引用类型。当前开发包已经在默认 C# 7.3 的独立 `.NET Standard 2.0` 项目中生成适配器并成功编译。

`1.0.0` 中，TSX 使用的数据接口写在 `.dui.tsx` 或单独的 TypeScript 类型文件里。它的作用是让编辑器知道 `model.status` 是文字、`command.save` 是按钮可以调用的操作。开发者修改 C# 名称或参数后，需要同步修改这份接口；TypeScript 会检查 TSX 是否符合这份接口，游戏加载时也会报告缺失的数据绑定。

老 Mod 工程如果无法运行生成器，可以使用：

```text
dui generate-model 模型清单.json obj/dui/models.d.ts
```

这个命令只接受维护者或旧工程明确提供的模型清单，不会自行扫描任意 C# 项目。普通项目直接使用 C# 生成器，并维护对应的 TypeScript 接口即可。

## 生命周期和多 Mod

`IDuiPageLifecycle` 用于页面挂载、显示、隐藏和卸载。`DuiHost.RegisterPage()`、`RegisterPack()` 和 `UnregisterMod()` 已有基础实现。多 Mod 的完整资源共享、异常隔离和不同大版本并存压力测试尚未全部完成。
