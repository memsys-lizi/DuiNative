# ADOFAI Showcase

## 当前验证环境

- 游戏：《冰与火之舞》
- Unity：`6000.3.10f1`
- 运行方式：Mono
- Unity Mod Manager：`0.32.5`
- 系统：Windows x64
- 渲染管线：Built-in

游戏路径只保存在不会提交 Git 的 `DuiNative.local.props`。

## 本机设置

复制 `DuiNative.local.props.example` 为 `DuiNative.local.props`，填写：

```xml
<Project>
  <PropertyGroup>
    <ADOFAIGameExe>C:\Path\To\A Dance of Fire and Ice\A Dance of Fire and Ice.exe</ADOFAIGameExe>
    <DuiUnityTargetFramework>netstandard2.1</DuiUnityTargetFramework>
    <DeployMod>false</DeployMod>
    <AutoLaunchGame>false</AutoLaunchGame>
  </PropertyGroup>
</Project>
```

## 构建、部署与启动是三件不同的事

只生成安装包，不碰游戏目录，也不启动游戏：

```powershell
powershell -File eng/package-adofai.ps1 -Configuration Release
```

明确部署到游戏，但不启动：

```powershell
powershell -File eng/package-adofai.ps1 -Configuration Release -DeployMod
```

只有显式增加 `-AutoLaunchGame` 才允许启动：

```powershell
powershell -File eng/package-adofai.ps1 -Configuration Release -DeployMod -AutoLaunchGame
```

## 开发时连续修改 TSX

Showcase 已安装后，在仓库根目录运行：

```powershell
powershell -File eng/dev-adofai-ui.ps1
```

这个窗口保持开启。此后保存 `UI/Showcase.dui.tsx`，工具会编译成功后再安全替换游戏正在读取的 `.duib`。有语法错误时只在终端显示错误，游戏里的旧页面不会被破坏。脚本不会代替开发者启动游戏。

脚本只操作 `Mods/DuiNative.Host.v1` 和 `Mods/DuiNative.ADOFAI.Showcase`，不会清理整个 Mods 目录。

## 当前操作

- `F8`：打开或关闭 Showcase。
- 隐藏时宿主会立刻清空 Unity 的绘制命令和未释放的按键/鼠标状态；屏幕上不应残留一张不能操作的旧界面。再次打开后才重新生成画面。
- UI 打开时，Showcase 会暂时让 ADOFAI 的 `RDInput` 返回“没有游戏操作”；F8 仍由共享宿主读取，因此可以正常关闭。对话框可用 Escape 关闭，打开时后面的页面控件不会响应。
- 页面包含搜索栏、侧边栏、开关、滑条、精确数字输入、下拉选择、可交互颜色编辑、条件区域和状态栏。
- 打开“显示高级设置”后，可以测试双端范围滑条、多选框和颜色编辑；配置区域可以查看进度条和旋转指示器。
- 点击“实时参数”的标题行可以验证折叠后内容是否真正收起；“配置与调试”区域可以分别打开居中对话框和右上角通知。
- “配置与调试”里可以打开普通菜单，也可以在标明的按钮上点击右键测试右键菜单；“空状态”区域用于验证居中文字和操作按钮。
- 展开“高频数据源”可以比较实际帧耗时和 60 FPS 预算两条曲线，也可以搜索、按级别筛选、选择并复制固定容量日志；关闭整个 UI 后示例会停止采样。
- 展开“表格、树与按键”可以测试表格行选择、表头升降序、拖动列宽和双击编辑单元格、树节点展开，以及由示例更新循环驱动的按键状态和累计次数。
- 打开“显示高级设置”后可以录入组合快捷键并调用 Windows 原生文件选择器；“显示右上角通知”按钮外层用于验证悬停提示。
- 关闭“启用演示功能”后，“导出演示配置”按钮进入禁用状态，用于确认禁用控件不会执行 C# 命令。
- Showcase 包含由 C# `DuiList<T>` 驱动的动态指标列表，用于验证按 id 复用节点的 `<For>` 链路。
- Showcase 另含 200 项 `<VirtualList>`；运行时只保留当前可见范围和缓冲行，用于实机验证滚轮、裁剪与节点回收。
- 当前已修复中文显示为问号的问题：宿主会尝试加载系统中文字体。
- 热更新文件损坏时应保留上一份可用界面。

如果按 F8 后控件不能操作但画面仍留在屏幕上，说明隐藏流程没有清掉上一帧，不属于正常的“淡出”效果。当前实现已经在关闭的同一帧清空绘制命令；实机验收时需要连续开关十次，并分别在按住鼠标、按住键盘和编辑输入框时关闭，确认不会留下画面或卡住输入。

当前 Showcase 是真实接入测试，不代表计划中的所有高级组件、模糊、图表和检查器都已经完成。
