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
- 页面是一个居中的小窗口，包含由 `Row`、`Column` 和 `Section` 组合出的开关、滑条、数字输入、文字输入、下拉选择、条件区域和状态栏。
- 点击折叠标题可以验证内容是否真正收起；按钮可以调用 C# 同步和可取消异步命令。
- Showcase 包含由 C# `DuiList<T>` 驱动的动态指标列表，用于验证按稳定 id 复用节点的 `<For>` 链路。
- 当前已修复中文显示为问号的问题：宿主会尝试加载系统中文字体。
- 热更新文件损坏时应保留上一份可用界面。

如果按 F8 后控件不能操作但画面仍留在屏幕上，说明隐藏流程没有清掉上一帧，不属于正常的“淡出”效果。当前实现已经在关闭的同一帧清空绘制命令；实机验收时需要连续开关十次，并分别在按住鼠标、按住键盘和编辑输入框时关闭，确认不会留下画面或卡住输入。

当前 Showcase 是主分支基础组件的真实接入示例。完整高级组件实现保存在 `experimental/advanced-components` 分支，不属于 Core 安装前提。
