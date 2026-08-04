# 样式与组件

## 两种写样式的方法

可以在 TSX 文件内写：

```tsx
export const style = css`
  .glass-shell {
    background-color: rgba(7, 14, 18, 0.92);
    color: #e7f1ef;
    gap: 14px;
    padding: 18px;
  }
`;
```

也可以建立同名 `.dui.css`。两种样式都会在开发阶段编译，不会把浏览器或 CSS 解释器带进游戏。

## 当前常用样式

当前解析与运行链路主要覆盖：尺寸、方向、间距、对齐、内外边距、背景色、文字色、边框、圆角以及部分状态样式。选择器支持组件名、类名和部分状态，例如：

```css
Section {
  padding: 12px;
  gap: 8px;
}

.settings-card {
  border-radius: 8px;
}

Section:hover {
  border-color: rgba(99, 230, 194, 0.45);
}
```

动画、渐变、阴影、毛玻璃和完整状态过渡都属于稳定版目标；当前存在部分字段或演示效果，不代表所有组合已经可用。

## 当前作者接口中的组件

组件按用途分为：

- 页面结构：`AppShell`、`Backdrop`、`Sidebar`、`Header`、`Page`、`Section`、`Row`、`Column`。
- 基础输入：`Button`、`Toggle`、`Slider`、`TextInput`、`NumberInput`、`Select`。
- 高级输入：`MultiSelect`、`ColorPicker`、`KeyCapture`、`FilePicker`、`RangeSlider`。
- 反馈：`Tooltip`、`Toast`、`Dialog`、`Progress`、`Spinner`、`EmptyState`、`ErrorText`。
- 数据展示：`Table`、`Tree`、`LogViewer`、`Plot`、`KeyViewer`、`Inspector`。

这里的“作者接口存在”表示 TSX 能识别名称和参数，不等于每个组件已经完成正式交互和所有平台验收。使用前请同时查看 [当前能力和限制](implementation-status.zh-CN.md)。

`TextInput` 和 `SearchBar` 已接入 Dear ImGui 的原生 UTF-8 文本编辑，并通过 `onChange` 把新文字传给 C# 或页面局部状态。文字没有变化时会复用原生缓冲区，不会每帧重新生成托管字符串。中文输入法“已经确认的文字”可以进入输入框；拼音仍在选择期间的组合文字显示与候选窗口位置尚未完成实机验收。

## 参考截图风格怎样实现

目标外观由几个部分共同组成：深色半透明背景、明确的左右层级、青绿色强调色、紧凑间距、清晰边框、中文字体以及平滑状态变化。Dear ImGui 提供输入和绘制基础，但“高级好看”主要来自 DuiNative 的主题、布局规则和自定义绘制，并不是 Dear ImGui 自动生成的。
