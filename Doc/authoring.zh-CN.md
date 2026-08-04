# TSX 作者语法

## 它看起来像 React，但不是 React

TSX 在这里是“方便人写的 UI 图纸”。`duic` 读取标签、属性和受控表达式后生成 `.duib`，原始代码不会进游戏，也没有 JavaScript 引擎。

```tsx
export default defineView<Settings, Commands>(({ model, command, local }) => {
  const search = local.string("search", "");
  return (
    <Page title="设置">
      <SearchBar value={search.value} onChange={search.set} />
      <Toggle value={model.enabled} onChange={command.setEnabled} />
    </Page>
  );
});
```

- `model` 读取 C# 暴露的数据；只读。
- `command` 调用 C# 明确暴露的操作。
- `local` 保存纯界面状态，例如搜索词、折叠开关和当前选项卡。
- `<If>`、`<For>`、`<Switch>`、`<VirtualList>` 表达结构变化。
- `css` 或同名 `.dui.css` 表达布局和外观。

允许数学、比较、逻辑、空值和条件运算，以及 `format`、`math`、`i18n`、`asset` 这类确定性函数。网络、文件、计时器、Promise、`eval`、任意函数和业务副作用会在构建时拒绝。

复杂计算放在 C# 不是为了为难 UI 作者，而是让玩家端无需脚本引擎，也让每帧执行成本可预测。

## C# 模型

```csharp
[DuiModel("Settings")]
public sealed partial class SettingsModel
{
    [DuiValue] public DuiSignal<bool> Enabled { get; } = new(false);

    [DuiCommand]
    public void SetEnabled(bool value) => Enabled.Value = value;
}
```

源码生成器会产生直接访问属性和命令的适配器。运行时不会每帧用字符串反射查找 C# 成员。
