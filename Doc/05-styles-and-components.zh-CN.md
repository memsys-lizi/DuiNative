# 样式与基础组件

DuiNative 主分支的组件库故意保持小。组件是 UI 的积木，不是必须全部学习的“大菜单”。开发者可以用 `Row`、`Column`、`Section` 和基础控件组合出自己的卡片、导航、弹窗和状态区域。

## 基础标签

| 类别 | 标签 |
| --- | --- |
| 布局 | `Row`、`Column`、`Section` |
| 内容 | `Text` |
| 操作 | `Button`、`Toggle`、`Slider`、`NumberInput`、`TextInput`、`Select` |
| 结构 | `If`、`For`、`Switch`、`Case` |

例如，一个设置行可以直接这样写：

```tsx
<Row class="setting-row">
  <Text value="飞行速度" />
  <Slider
    min={100}
    max={1200}
    value={model.speed}
    onChange={command.setSpeed}
  />
</Row>
```

## 样式

```tsx
export const style = css`
  .panel {
    background-color: rgba(15, 31, 34, 0.86);
    border: 1px solid rgba(99, 230, 194, 0.18);
    border-radius: 8px;
    padding: 12px;
    gap: 8px;
  }

  .panel:hover {
    border-color: rgba(99, 230, 194, 0.45);
  }
`;
```

样式会在构建阶段编译进 `.duib`。游戏运行时不解析 CSS，也不启动浏览器。

## 自己组合组件

复杂界面不需要框架内置一个同名组件。可以先组合基础标签，再通过 `defineComponent` 复用：

```tsx
const SettingRow = defineComponent<{ label: string }>(({ props }) => (
  <Row class="setting-row">
    <Text value={props.label} />
  </Row>
));
```

这种组件在构建时会展开为普通 UI 节点，玩家端没有额外脚本运行成本。

## 实验组件

表格、图表、日志、树、菜单、对话框、通知、颜色选择器、文件选择器和按键显示器等高层组件已经从主分支的正式类型入口移出，完整实现保存在 `experimental/advanced-components` 分支。它们不是 DuiNative Core 的安装前提，也不影响基础 UI 的性能和维护。
