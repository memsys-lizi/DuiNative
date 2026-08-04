# 完整计划实施状态

这份文件只说明仓库当前事实，不改变最终范围。未完成项不能因为已有接口或占位文件而标为完成。

## 已经可以实际运行的链路

- TSX 静态编译、受限表达式、动态 `<If>` / `<Switch>`、按稳定 key 复用节点的 `<For>`、只实例化可见范围及缓冲行的 `<VirtualList>`、内联/外部样式、增量缓存和原子输出。
- 分块 `.duib`、CRC 完整性检查、`.duipack`。
- C# 模型标记、信号、命令、无字符串反射的源码生成器。
- 依赖级绑定更新、本地状态、Yoga 布局、Dear ImGui 绘制数据和 Unity 动态网格提交。
- Windows x64 统一原生 DLL 实编及 C# 跨边界测试。
- ADOFAI 共享宿主和 Showcase 安装包；UMM 实机记录为 8/8 Mod 加载成功。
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
- CLI、MSBuild、LSP、VS Code 扩展源码、Rider 插件源码、三平台 CI 和 SBOM 生成。

## 仍必须完成后才能发布 1.0.0

- `<VirtualList>` 在 ADOFAI 中的滚动、裁剪、输入和长期内存实机验收，以及嵌套列表和列表项内部信号的完整传播。
- 其余正式组件的交互、对话框和菜单的焦点循环与 Escape 操作、键盘导航与无障碍状态、动画，以及表格编辑/拖动列宽、多曲线、日志搜索和复制等高级数据功能。
- 中文输入法尚未确认的组合文本、新 Input System、手柄、剪贴板、Linux/macOS 原生文件选择器跨平台实测及通用输入拦截。
- Built-in/URP/HDRP 三套真实背景模糊与安全退化的完整矩阵。
- 多 Mod 注册、卸载、字体/纹理共享、错误隔离和大版本并存压力测试。
- 独立原生预览器、完整组件树/样式/性能检查器，以及 Rider 插件的实际 IDE 打包测试。
- Linux x64、macOS x64/arm64 产物在真实 Unity 游戏中的运行验证。
- Unity 2019.4、2021.3、2022.3、Unity 6 与三个渲染管线的自动/人工矩阵。
- 0 B 稳定帧分配、性能上限、视觉截图基线、一小时内存稳定性全部达到计划指标。

因此当前版本保持 `0.1.0-dev`，不会冒充稳定版。
