# Unity Mono Mod 接入

## 支持边界

`1.0.0` 的目标平台是 Windows x64 的 Unity Mono 游戏，并以当前电脑上的 ADOFAI Unity 6 Mono 环境为实际接入目标。不支持 IL2CPP、移动端和网页。

Windows x64 原生库和 ADOFAI Unity 6 Mono 链路已经实际加载。Linux、macOS 和其他 Unity 版本属于 1.0 之后的可选发展方向。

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

Unity 的旧输入接口像一块所有代码都能读到的公共按键表，UI 无法把某个键从表里“取走”。因此宿主提供 `IDuiGameInputBlocker`，让具体游戏适配层在 UI 打开时暂停自己的操作读取。ADOFAI Showcase 直接阻止它的 `RDInput` 查询；其他游戏需要针对自己的输入入口提供一个小适配器。

`Toggle()` 可以切换显示。`CapturesMouse` 和 `CapturesKeyboard` 表示 UI 是否希望独占当前输入。

通用接入可以注册一个阻止器：

```csharp
public sealed class MyGameInputBlocker : IDuiGameInputBlocker
{
    public void SetBlocked(bool blockMouse, bool blockKeyboard)
    {
        MyGameInput.Enabled = !(blockMouse || blockKeyboard);
    }
}

var registration = host.RegisterInputBlocker(new MyGameInputBlocker());
```

这里没有神秘的“吃键”能力：阻止器只是告诉游戏自己的输入入口暂时不要处理按键。ADOFAI 示例使用 Harmony 在 UI 打开时让 `RDInput` 返回未按下，隐藏 UI 后立即恢复。默认 `BlockGameInputWhileOpen` 为 `true`；不覆盖游戏画面的非交互信息面板可以把它设为 `false`，只在控件实际捕获输入时阻止游戏。

## 输入和渲染现状

当前链路已覆盖旧 Input API 的基础鼠标、键盘、滚轮、修饰键和 UTF-8 文本，并通过 Unity 动态网格提交 Dear ImGui 绘制结果。中文字体可从系统字体加载，`TextInput` / `SearchBar` 已能进行原生文本编辑。

Windows 剪贴板、旧输入和 ADOFAI 游戏输入阻止已经接入。中文输入法正在输入但尚未确认的拼音显示和手柄仍需收尾。新 Input System、跨平台剪贴板以及 URP/HDRP 专用模糊不再是 1.0.0 的门槛。
