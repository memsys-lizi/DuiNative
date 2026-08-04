# Unity Mono Mod 接入

## 支持边界

目标平台是 Windows x64、Linux x64、macOS x64/arm64 的 Unity Mono 游戏，最低 Unity 2019.4。不支持 IL2CPP、移动端和网页。

当前 Windows x64 原生库和 ADOFAI Unity 6 Mono 链路已经实际加载。其他桌面系统和 Unity 版本目前主要有构建配置，不能写成已经完成实机验证。

## 游戏中实际加载什么

```text
Mod DLL
UI 的 .duib 或 .duipack
duinative_native_v1 原生库
字体、图片和主题资源
```

游戏中不会加载 `.dui.tsx`、Node.js、TypeScript 或 JavaScript 引擎。

## 共享宿主

同一游戏中的多个 Mod 应依赖 `DuiNative.Host.v1`，由它统一创建绘制环境、输入入口、字体和纹理资源。每个 Mod 仍使用独立 Mod ID 注册自己的页面和包。

这样做的原因很实际：如果每个 Mod 各带一套 Dear ImGui，上下文、输入和原生库容易冲突，也会重复占用资源。

## 打开页面

当前 Unity 适配层提供 `DuiUnityHostBehaviour.Create()`，可以从已经加载的文档或文件打开页面：

```csharp
var host = DuiUnityHostBehaviour.Create();
host.OpenFile(duibPath, modelAdapter, hotReload: true);
```

## 游戏输入拦截

宿主提供两个状态：

- `CapturesMouse`：当前 UI 需要鼠标。
- `CapturesKeyboard`：当前 UI 需要键盘，或者正在录入快捷键。

游戏接入层应在这两个状态为 `true` 时阻止同一输入继续触发游戏操作。DuiNative 已经准确产生状态，但无法用一种通用方式修改所有游戏各自的输入代码；ADOFAI 的实际阻断效果、新旧 Unity 输入系统和手柄仍需按兼容矩阵继续验证。

`Toggle()` 可以切换显示。`CapturesMouse` 和 `CapturesKeyboard` 表示 UI 是否希望独占当前输入。

## 输入和渲染现状

当前链路已覆盖旧 Input API 的基础鼠标、键盘、滚轮、修饰键和 UTF-8 文本，并通过 Unity 动态网格提交 Dear ImGui 绘制结果。中文字体可从系统字体加载，`TextInput` / `SearchBar` 已能进行原生文本编辑。

中文输入法正在输入但尚未确认的拼音文本和候选窗口位置、新 Input System、手柄、剪贴板跨平台实测、通用游戏输入阻断，以及 Built-in/URP/HDRP 的完整模糊适配仍是稳定版必做项。
