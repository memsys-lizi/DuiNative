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

## 全屏页面和悬浮窗

DuiNative 的输入承载层始终覆盖整个游戏画面，但它本身是透明的，不会自动给游戏加一层黑色遮罩。页面可以按自己的需要选择两种写法：

- 根节点使用 `center`、`width`、`height`，整个页面就是一个居中的悬浮窗；
- 根节点保持默认全屏，再在 CSS 中把子节点居中，这样可以同时拥有全屏页面和中间的小窗。

例如，下面的写法会保留游戏画面，只给中间窗口画背景：

```tsx
<Column class="overlay">
  <Column class="floating-window" width={680} height={540}>
    <Text value="我的 Mod" />
  </Column>
</Column>

export const style = css`
  .overlay {
    width: 100%;
    height: 100%;
    align-items: center;
    justify-content: center;
  }

  .floating-window {
    background-color: rgba(7, 14, 18, 0.96);
    border: 1px solid rgba(99, 230, 194, 0.28);
    border-radius: 10px;
    padding: 16px;
  }
`;
```

如果确实需要遮罩，只给 `.overlay` 加 `background-color`；框架不会替开发者强制绘制遮罩。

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
