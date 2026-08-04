# TSX 作者语法

TSX 在这里是“方便人写的 UI 图纸”。`duic` 读取标签、属性和受控表达式后生成 `.duib`，原始代码不会进游戏，也没有 JavaScript 引擎。

主分支只提供基础积木。开发者用这些积木自己组合页面，不需要学习一套几十个专用控件的 API：

```tsx
import {
  Button, Column, Section, Text, Toggle, defineView,
  type DuiCommand,
} from "@duinative/native";

interface Model {
  readonly enabled: boolean;
  readonly status: string;
}

interface Commands {
  readonly setEnabled: DuiCommand<readonly [value: boolean]>;
}

export default defineView<Model, Commands>(({ model, command }) => (
  <Column class="page">
    <Section title="设置">
      <Toggle
        label="启用功能"
        checked={model.enabled}
        onChange={command.setEnabled}
      />
      <Text value={model.status} />
      <Button text="示例按钮" />
    </Section>
  </Column>
));
```

## 主分支提供的标签

- 布局：`Row`、`Column`、`Section`。
- 内容：`Text`。
- 操作：`Button`、`Toggle`、`Slider`、`NumberInput`、`TextInput`、`Select`。
- 结构：`If`、`For`、`Switch`、`Case`。

`model` 读取 C# 暴露的数据；`command` 调用 C# 明确暴露的操作；`local` 保存搜索词、折叠开关等纯界面状态；`css` 或同名 `.dui.css` 表达布局和外观。

允许数学、比较、逻辑、空值和条件运算，以及 `format`、`math`、`i18n`、`asset` 这类确定性函数。网络、文件、计时器、Promise、`eval`、任意函数和业务副作用会在构建时拒绝。

复杂计算放在 C# 不是为了限制 UI 作者，而是让玩家端无需脚本引擎，也让每帧执行成本可预测。

## C# 模型

```csharp
[DuiModel("Settings")]
public sealed class SettingsModel
{
    [DuiValue] public DuiSignal<bool> Enabled { get; } = new(false);

    [DuiCommand]
    public void SetEnabled(bool value) => Enabled.Value = value;
}
```

源码生成器会产生直接访问属性和命令的适配器。运行时不会每帧用字符串反射查找 C# 成员。

## 高级组件放在哪里

表格、图表、日志、树、菜单、对话框、通知、颜色选择器等高层组件不属于主分支的稳定公共 API。当前完整实现保存在 `experimental/advanced-components` 分支，作为实验和参考代码；开发者也可以用主分支的基础标签自己写出类似组件。
