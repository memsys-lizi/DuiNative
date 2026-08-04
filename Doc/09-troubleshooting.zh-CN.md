# 排错手册

## `.dui.tsx` 在 VS Code 中全部标红

先在项目根目录运行：

```powershell
pnpm install
pnpm exec dui doctor
```

如果 `doctor` 通过，重新加载 VS Code 窗口。确认当前打开的文件夹里能看到 `package.json`、`tsconfig.json` 和 `UI/`。不要写死框架源码路径。

## 中文全部变成 `????`

这通常不是字符串损坏，而是当前字体没有中文字形。Windows 宿主会尝试寻找系统中文字体。如果仍失败，应查看 Mod 日志中的字体路径和加载错误。后续资源包会支持 Mod 自带字体与字体回退链。

## 界面错位或重叠

依次记录：游戏分辨率、窗口/全屏状态、系统缩放、UI 缩放、截图和 Mod 日志。当前应重点区分：

- Yoga 得到的位置是否错误；
- Dear ImGui 控件内部留白是否没有算进布局；
- Unity 最终网格的坐标方向或缩放是否错误；
- 字体变大后原固定高度是否不足。

不能只靠增加随机间距掩盖问题，应在布局检查器和截图基线中固定复现。

## 构建后游戏自动启动

默认应为 `DeployMod=false`、`AutoLaunchGame=false`。只有验证命令显式传入 `-AutoLaunchGame` 才能启动。如果普通构建仍启动，应检查本机 `DuiNative.local.props` 是否覆盖了默认值。

## 热更新失败

先运行 `dui check` 查看源文件行列。编译失败不会替换旧 `.duib`；二进制损坏或版本不兼容时，运行时也应拒绝新文件并继续显示旧页面。

如果日志是下面这些编号，说明开发工具和游戏中的共享宿主不是配套版本：

- `DUIB0002` / `DUIPACK0003`：文件内部格式不同；
- `DUIB0018` / `DUIPACK0004`：负责执行数据绑定的运行时版本不同；
- `DUIB0019` / `DUIPACK0005`：组件标签和属性的版本不同。

最直接的处理方式是用同一份 DuiNative 发布包重新安装 `DuiNative.Host.v1`，然后重新构建自己的 Mod。详细原理见 [公共接口与版本兼容](10-public-api-and-compatibility.zh-CN.md)。

## 原生库加载失败

确认系统和处理器架构匹配：Windows x64 使用 DLL、Linux x64 使用 SO、macOS 使用对应 x64 或 arm64 DYLIB。还要确认共享宿主和原生库大版本一致，例如都为 `v1`。
