# 完整计划实施状态

这份文件只说明仓库当前事实，不改变最终范围。未完成项不能因为已有接口或占位文件而标为完成。

## 已经可以实际运行的链路

- TSX 静态编译、受限表达式、动态 `<If>` / `<Switch>`、按稳定 key 复用节点的 `<For>`、只实例化可见范围及缓冲行的 `<VirtualList>`、内联/外部样式、增量缓存和原子输出。
- 分块 `.duib`、CRC 完整性检查、`.duipack`。
- C# 模型标记、信号、命令、无字符串反射的源码生成器。
- 依赖级绑定更新、本地状态、Yoga 布局、Dear ImGui 绘制数据和 Unity 动态网格提交。
- Windows x64 统一原生 DLL 实编及 C# 跨边界测试。
- ADOFAI 共享宿主和 Showcase 安装包；UMM 实机记录为 8/8 Mod 加载成功。
- F8 隐藏会立刻清空上一帧 Unity 绘制命令和原生输入状态，不再留下“看得见但不能操作”的旧画面。`1.0.0` 部署后已向游戏窗口连续发送两次 F8，游戏保持运行，UMM 日志没有 DuiNative 错误。
- 系统中文字体加载、F8 切换、外部 `.duib` 热更新失败回退。
- `TextInput` / `SearchBar` 的原生 UTF-8 编辑、C# `onChange` 回传和 Ctrl/Shift/Alt/Super 修饰键输入。
- `Button`、`Toggle`、`Slider`、`NumberInput`、`Select`、`ColorPicker` 的原生交互，以及所有这些基础控件的 `disabled` 行为。
- `RangeSlider`、`MultiSelect` 的原生交互，以及 `Progress`、`Spinner` 的正式状态展示。
- 受 C# 状态控制的可折叠 `Section` / `NavigationGroup`、居中遮罩 `Dialog` 和右上角堆叠 `Toast`；浮层不会占用正文布局空间。
- 固定容量 `DuiPlotBuffer` / `DuiLogBuffer`、自定义高频数据源接口、直接绘制的 `Plot` 和只读取可见行的 `LogViewer`。
- 直接读取 `DuiList<T>` 的裁剪表格、按稳定 id 展开的树，以及固定按键集合和无分配状态更新的 `KeyViewer`。
- 下一按键及 Ctrl/Shift/Alt/Super 组合录入、单独 Esc 取消、录入期间键盘捕获状态、Windows 原生文件选择器和鼠标悬停提示。
- 可观察的同步/异步命令状态：按钮自动显示执行中、进度和错误，可再次点击请求取消；TSX 也能读取这些状态并组合自己的反馈界面。
- 普通菜单、目标区域右键菜单、带操作按钮的空状态、表格受控升降排序，以及曲线最近数据点坐标提示。
- 表格双击编辑和拖动列宽、多曲线图例与最近点提示、日志文字/级别筛选、行选择及 Windows 剪贴板复制。
- 对话框/右键菜单 Escape 关闭、模态弹窗阻止后层控件、通用游戏输入阻止接口，以及 ADOFAI `RDInput` 实际阻止补丁。
- CLI、MSBuild、LSP、VS Code 扩展源码、Rider 插件源码、三平台 CI 和 SBOM 生成。
- Windows Mono 开发者打包脚本会一次生成 TSX 工具包、C# 包、VS Code 插件、共享宿主、Showcase 和带校验值的整合压缩包；不会部署或启动游戏。
- 已用该整合包在仓库外的新目录完成安装、`dui create`、`dui doctor` 和 `dui build`，并得到独立的 `Main.duib`；这条记录证明 TSX 工具包不依赖作者源码目录。
- 已在另一个仓库外项目安装 `Contracts`、`ModelGenerator` 和 `Build` 三个 C# 包；普通 `dotnet build` 能从项目本地 npm 包编译 TSX、生成 C# 适配器，并在默认 C# 7.3 / `.NET Standard 2.0` 下同时得到 `Main.duib` 和 Mod DLL。
- npm、NuGet、编辑器插件、原生库、UMM Mod、Showcase 和文档版本已由一份版本文件统一管理；发布包只收集当前版本，不会混进暂存目录中的旧包。
- 开发命令已经能在保存 `.dui.tsx` 后安全编译并按原目录复制到游戏；失败时不会覆盖旧页面，也不会自动启动游戏。
- `.duib`、`.duipack`、C# 运行时、组件和原生 DLL 的兼容数字已有统一记录；不配套的文件会在创建页面前被明确拒绝，并给出可查的错误编号。
- Windows 开发包已经内置 ADOFAI Mod 项目生成器：它会验证游戏文件、复制项目锁定的 TSX/C# 开发包、生成 UMM 入口、模型、页面、输入阻止和显式部署命令。
- 已从真正的 SDK 压缩包在系统临时目录创建仓库外 Mod，完成 `pnpm install`、环境检查、TSX 编译和 C# 构建；`out` 只包含自己的 DLL、`Info.json` 和 `.duib`，游戏 `Mods` 未被普通构建修改。

## Windows Mono 1.0.0 完成记录

`1.0.0` 已按收敛后的 Windows Mono 范围完成：

1. 从正式 SDK 压缩包在仓库外创建 Mod，完成依赖安装、环境检查、TSX 编译和 C# 构建，没有读取仓库源码。
2. 明确部署并启动当前电脑上的 ADOFAI；Unity Mod Manager 成功加载 `DuiNative.Host.v1` 和 Showcase `1.0.0`，记录为 8/8 Mod 加载成功。
3. 对游戏窗口执行两次 F8 切换，游戏没有退出，日志没有新增 DuiNative 错误。自动截图受当前桌面会话隔离限制，因此这条记录只证明切换链路没有崩溃，不冒充人工视觉验收。

独立预览器、游戏内检查器、Rider 专用安装包、手柄、输入法组合文字、更多资源类型和多 Mod 压力场景可以在 1.0 后继续完善，不再阻止当前 Windows Mono 版本发布。VS Code、鼠标键盘、已经确认输入框的中文文字和现有共享宿主流程足以构成当前 1.0 的开发闭环。

自动检查继续用于发现错误，但数量不是最终目标。Linux、macOS、IL2CPP、全 Unity 版本与 URP/HDRP 矩阵已经移到 1.0 之后，不会再让 Windows Mono `1.0.0` 陷入无法完成的循环。

当前稳定版为 `1.0.0`。以后发现的具体视觉或游戏适配问题按补丁版本修复，不会把已经完成的版本重新变成永远无法结束的开发目标。
