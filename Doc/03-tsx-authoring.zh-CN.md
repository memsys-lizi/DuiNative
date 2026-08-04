# TSX 界面写法

## TSX 在这里是什么

TSX 只是更容易阅读的“界面图纸”。编译器读取标签、属性和受限制的表达式，生成 `.duib`。玩家打开游戏时不会运行这份 TSX，也没有 React 或 JavaScript 引擎。

## 页面、数据和操作

```tsx
export default defineView<SettingsModel, SettingsCommands>(
  ({ model, command, local }) => (
    <Page title={model.title}>
      <Toggle
        label="启用功能"
        checked={model.enabled}
        onChange={command.setEnabled}
      />
    </Page>
  ),
);
```

- `model`：只读的 C# 数据，例如开关状态、速度和状态文字。
- `command`：C# 明确允许 UI 调用的操作，例如保存或更改速度。
- `local`：只属于当前页面的临时状态，例如搜索词和折叠状态。

## 局部状态

```tsx
const search = local.string("search", "");
const expanded = local.boolean("expanded", false);
const page = local.number("page", 1);
```

第一个参数是稳定名称，第二个参数是初始值。读取使用 `.value`，修改交给 `.set`：

```tsx
<SearchBar value={search.value} onChange={search.set} />
```

## 当前允许的表达式

可以使用：

- 数字、文字、真假值和空值；
- 读取 `model`、`local` 和命令状态；
- 加减乘除、比较、`&&`、`||`、`!`；
- `a ? b : c` 条件选择；
- 经 DuiNative 批准的 `format`、`math`、`i18n`、`asset` 函数。

例子：

```tsx
<Text value={model.enabled ? "已启用" : "已关闭"} />
<Text value={format.number(model.speed, 1)} />
<Slider value={math.clamp(model.speed, 0, 100)} min={0} max={100} />
```

禁止使用任意函数、网络请求、文件访问、定时器、Promise、`eval`、React Hooks 和业务副作用。原因不是语法洁癖，而是确保构建后没有脚本需要在游戏每帧执行。

## 条件和列表的真实状态

- `<If>`：条件变化后会同时更新绘制和布局，隐藏分支不占空间。
- `<For>`：可读取 C# `DuiList<T>`，根据 `key` 增删、换序并复用已有 UI 节点；列表项属性由 C# 生成代码直接读取。
- `<Switch>` / `<Case>`：根据值选择唯一匹配分支；支持一个 `default` 分支，错误结构会在编译时拒绝。
- `<VirtualList>`：类型入口存在，真正“只创建屏幕内可见行”的运行时尚未完成。

当前不要使用嵌套 `<For>`，也不要依赖列表项内部 `DuiSignal<T>` 自动刷新；这两项仍需补齐。`<VirtualList>` 在实施状态更新前不能用于必须稳定发布的 Mod。

动态列表示例：

```tsx
<For each={model.items} key="id">
  {(item) => <Text value={item.name} />}
</For>
```

`key` 必须在同一列表内唯一且不能是空值。排序改变时，相同 key 的控件身份和局部交互状态会保留；重复 key 会被运行时安全拒绝，不会用半更新的树替换旧结构。

## 可复用组件

`defineComponent<TProps>()` 已提供作者接口，但组件展开、错误定位和样式隔离仍需继续完善。当前建议先用小型、无副作用的展示组件，复杂业务继续放在 C#。
