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

普通同步操作可以使用 `DuiCommand` 或 `DuiCommand<T>`。耗时操作可使用 `DuiAsyncCommand`，它提供执行中、错误、进度和取消状态的基础合同。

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

## 为什么不每帧使用字符串查找

C# 生成器会根据 `[DuiModel]`、`[DuiValue]` 和 `[DuiCommand]` 生成直接调用代码，同时生成 TSX 需要的 `.d.ts` 数据说明。运行时因此不必每帧拿着属性名字去反复搜索 C# 对象。

老 Mod 工程如果无法运行生成器，可以使用：

```text
dui generate-model 模型清单.json obj/dui/models.d.ts
```

当前命令行生成入口已存在；完整的老项目教程和多模型合并规则会随兼容矩阵继续补齐。

## 生命周期和多 Mod

`IDuiPageLifecycle` 用于页面挂载、显示、隐藏和卸载。`DuiHost.RegisterPage()`、`RegisterPack()` 和 `UnregisterMod()` 已有基础实现。多 Mod 的完整资源共享、异常隔离和不同大版本并存压力测试尚未全部完成。
