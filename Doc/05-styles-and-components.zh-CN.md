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

## 已有真实交互的基础控件

当前以下控件已经直接使用 Dear ImGui 的输入能力，不再只是画一个外观：

- `Button`：点击后执行 `onClick`。
- `Toggle`：点击后把新的开关值交给 `onChange`。
- `Slider`：拖动后把数值交给 `onChange`。
- `TextInput`、`SearchBar`：编辑 UTF-8 文字并把新文字交给 `onChange`。
- `NumberInput`：可键入数字，也可以按照 `step` 微调；`min`、`max` 会在交给 C# 前限制范围。
- `Select`：显示当前选项，打开列表后选择新值；选项值可以统一使用字符串或统一使用数字。
- `ColorPicker`：编辑红、绿、蓝和透明度，向 C# 返回 `#RRGGBB` 或 `#RRGGBBAA`。
- `RangeSlider`：同时调整一个区间的起点和终点，并保证起点不会超过终点。
- `MultiSelect`：一次选择多个字符串选项，选择列表会保持打开，方便连续勾选。
- `Progress`：展示当前工作完成到什么程度；它只显示状态，不会误导玩家以为可以拖动。
- `Spinner`：展示仍在处理中的原生动画指示器。

这些输入控件和按钮都支持 `disabled`。设为 `true` 后，界面会显示为不可操作状态，并且不会偷偷调用 C# 命令。

```tsx
<NumberInput
  label="精确速度"
  min={100}
  max={1200}
  step={10}
  value={model.speed}
  onChange={command.setSpeed}
/>

<Select
  label="显示模式"
  value={model.displayMode}
  options={[
    { label: "紧凑", value: "compact" },
    { label: "平衡", value: "balanced" },
  ]}
  onChange={command.setDisplayMode}
/>

<ColorPicker
  label="主题强调色"
  value={model.accentColor}
  onChange={command.setAccentColor}
/>

<RangeSlider
  label="速度区间"
  min={100}
  max={1200}
  step={5}
  value={model.speedRange}
  onChange={command.setSpeedRange}
/>

<MultiSelect
  label="启用的面板"
  value={model.activePanels}
  options={[
    { label: "帧率图", value: "frame-time" },
    { label: "运行日志", value: "log" },
  ]}
  onChange={command.setActivePanels}
/>

<Progress label="资源载入" min={0} max={1} value={model.loadProgress} />
<Spinner />

<Button text="导出" disabled={!model.enabled} onClick={command.exportConfiguration} />
```

`Select` 的 `label` 是玩家看到的文字，`value` 是交给 C# 的稳定值。这样以后修改中文显示，不会破坏已经保存的配置。

`RangeSlider` 的 C# 值和命令参数当前使用 `float[]`，数组中前两个数字分别是起点和终点。`MultiSelect` 的 C# 值和命令参数使用 `string[]`。这两种控件只会在玩家实际修改时建立新数组，静止显示时会复用已有数据。

## 可折叠分组

`Section` 和 `NavigationGroup` 可以由 C# 或页面局部状态控制展开与折叠：

```tsx
<Section
  title="高级设置"
  collapsible
  open={model.advancedOpen}
  onOpenChange={command.setAdvancedOpen}
>
  <Text value="只有展开时才参与绘制和布局" />
</Section>
```

`open` 为 `false` 时，子组件不是简单地变透明，而是完全退出布局，因此不会留下空白，也不会继续接受鼠标输入。标题行仍然保留，玩家点击标题行时会调用 `onOpenChange`。

如果只写 `collapsible` 而没有提供 `open` 和 `onOpenChange`，分组会保持展开；它不会在运行时偷偷保存一份无法被 C# 知道的状态。

## 对话框和右上角通知

```tsx
<Dialog
  title="确认操作"
  open={model.dialogOpen}
  closeOnBackdrop
  onClose={command.closeDialog}
>
  <Text value="确定要应用这项设置吗？" />
  <Button text="确认" onClick={command.applyAndClose} />
</Dialog>

<If when={model.toastVisible}>
  <Toast
    title="保存成功"
    text="配置已经写入。"
    kind="success"
    onDismiss={command.dismissToast}
  />
</If>
```

`Dialog` 会浮在页面中央，并添加遮罩；它使用独立布局，不会挤压后面的页面。右上角可以同时显示多条 `Toast`，框架会自动向下排列。`kind` 可用 `info`、`success`、`warning`、`error`。

当前鼠标关闭、遮罩关闭和 C# 状态同步已经接通。对话框的 Tab 焦点循环、Escape 关闭和屏幕阅读器说明仍属于后续输入与无障碍阶段，因此当前文档不会宣称它们已经完成。

## 实时曲线和日志

```tsx
<Plot
  label="最近 240 帧耗时（毫秒）"
  height={150}
  source={model.frameTimes}
/>

<LogViewer
  height={180}
  rowHeight={24}
  follow
  source={model.runtimeLogs}
/>
```

`Plot` 会直接读取 C# 点数据并绘制折线，不会为每个点建立 UI 节点。`LogViewer` 只绘制当前能看到的日志行；`follow` 为 `true` 时，新日志到来后会跟随到底部。固定容量、主线程写入和自定义数据源的说明见 [C# 数据与操作](04-csharp-models-and-commands.zh-CN.md#高频曲线和日志)。

当前 `Plot` 已提供单条自动缩放折线；鼠标移到曲线上时，会吸附到最近的数据点并显示横纵坐标。`LogViewer` 已提供级别颜色、交替行背景、可视行裁剪和跟随模式。多曲线、日志搜索和复制属于后续高级数据组件阶段。

## 表格、树和按键显示

`Table` 直接读取 C# 的 `DuiList<T>`，TSX 会根据列表项类型检查列名：

```tsx
<Table
  height={220}
  source={model.players}
  rowKey="id"
  selectedKey={model.selectedPlayerId}
  onSelectionChange={command.selectPlayer}
  sortKey={model.playerSortKey}
  sortDirection={model.playerSortDirection}
  onSort={command.sortPlayers}
  columns={[
    { key: "name", label: "玩家", width: 160, sortable: true },
    { key: "score", label: "分数", sortable: true },
  ]}
/>
```

如果把 `score` 拼错，编辑器会直接提示。表格包含固定表头、交替行背景、选中状态和滚动裁剪，只会读取当前屏幕内的单元格。点击带 `sortable: true` 的表头时，框架把列名和升降顺序交给 `onSort`；C# 负责按游戏真正需要的规则重排数据。当前尚未加入拖动列宽和单元格编辑。

```tsx
<Tree height={200} source={model.components} onToggle={command.saveTreeState} />
<KeyViewer height={140} columns={4} cellHeight={58} source={model.keys} />
```

`Tree` 使用稳定节点 id 保存展开状态，并只绘制展开后可见的行。`KeyViewer` 会显示按键名、是否按下和累计按下次数。对应 C# 数据建立方法见 [C# 数据与操作](04-csharp-models-and-commands.zh-CN.md#树和按键状态)。

## 按键录入、文件选择和悬停提示

```tsx
<KeyCapture
  label="打开菜单"
  value={model.menuHotkey}
  onChange={command.setMenuHotkey}
/>

<FilePicker
  label="导入配置"
  value={model.importFile}
  dialogTitle="选择配置文件"
  onChange={command.setImportFile}
/>

<Tooltip text="这里只修改 Mod 配置，不会修改游戏存档。">
  <Button text="应用配置" onClick={command.apply} />
</Tooltip>
```

点击 `KeyCapture` 后，下一次非修饰键会被记录；Ctrl、Shift、Alt 和 Super 会和主键组成例如 `Ctrl+Shift+K` 的稳定字符串。单独按 Esc 会取消本次录入。录入期间宿主的 `CapturesKeyboard` 会保持为 `true`，让游戏适配层知道应当拦截键盘。

`FilePicker` 不允许 TSX 自己读取目录。玩家点击后由原生系统对话框返回一个路径，再通过 `onChange` 交给 C#；真正读取、验证文件仍由 Mod 决定。当前 Windows 原生对话框已经接通，Linux 和 macOS 的原生选择器仍在跨平台阶段，因此对应平台会显示不可用状态，而不是尝试执行不可靠的外部命令。

`Tooltip` 会在鼠标停在其子组件范围时显示，并在所有普通页面和浮层之后绘制，避免被相邻组件盖住。当前支持单行提示；延迟显示、自动换行、键盘触发和无障碍说明尚未完成。

## 菜单、右键菜单和空状态

```tsx
<MenuButton
  text="更多操作"
  items={[
    { id: "export", label: "导出", shortcut: "Ctrl+E" },
    { id: "delete", label: "删除", separatorBefore: true, disabled: true },
  ]}
  onSelect={command.runMenuAction}
/>

<ContextMenu
  items={[{ id: "inspect", label: "查看详情" }]}
  onSelect={command.runMenuAction}
>
  <Button text="在这里点击右键" />
</ContextMenu>

<EmptyState
  title="还没有配置"
  text="创建或导入一个配置后会显示在这里。"
  actionText="创建配置"
  onAction={command.createConfig}
/>
```

`MenuButton` 是点击后展开的普通菜单；`ContextMenu` 包住一块现有界面，玩家在这块区域右键时展开菜单。菜单项的 `id` 会传给 C#，所以 TSX 不需要为每一项写一段逻辑。菜单支持禁用、勾选、快捷键文字和分隔线。当前鼠标打开、选择和点击外部关闭已经完成；Escape 关闭和完整键盘导航会在输入阶段统一完成。

`EmptyState` 用于“列表为空”“尚未选择文件”之类的场景。它提供标题、解释文字和一个可选操作按钮，开发者不用重复手写居中和间距。

`TextInput` 和 `SearchBar` 已接入 Dear ImGui 的原生 UTF-8 文本编辑，并通过 `onChange` 把新文字传给 C# 或页面局部状态。文字没有变化时会复用原生缓冲区，不会每帧重新生成托管字符串。中文输入法“已经确认的文字”可以进入输入框；拼音仍在选择期间的组合文字显示与候选窗口位置尚未完成实机验收。

## 参考截图风格怎样实现

目标外观由几个部分共同组成：深色半透明背景、明确的左右层级、青绿色强调色、紧凑间距、清晰边框、中文字体以及平滑状态变化。Dear ImGui 提供输入和绘制基础，但“高级好看”主要来自 DuiNative 的主题、布局规则和自定义绘制，并不是 Dear ImGui 自动生成的。
