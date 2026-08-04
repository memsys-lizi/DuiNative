# DuiNative

DuiNative 是面向 Unity Mono 游戏 Mod 的声明式 UI 框架。开发者用 TSX 描述界面，构建时由 `duic` 编译成 `.duib` / `.duipack`；游戏只运行 C#、Yoga 与 Dear ImGui，不运行 JavaScript。

当前仓库版本为 `1.0.0`。Windows x64 Unity Mono 开发链路已经稳定；后续新增平台和工具不会改变这一版本已经发布的接口。

主分支是精简的 DuiNative Core，提供基础布局和控件；高层表格、图表、日志、菜单等完整实现保存在 `experimental/advanced-components` 分支。

## 开发环境

- .NET SDK 10.0.302
- Node.js 24.18.0
- pnpm 11.20.0
- Windows x64

## 常用命令

    pnpm install
    pnpm build
    dotnet build DuiNative.sln
    pnpm test
    dotnet test DuiNative.sln

ADOFAI 的本机路径放在 `DuiNative.local.props`，不要提交到 Git。

详细文档入口：[Doc/README.md](Doc/README.md)

常用文档：

- `Doc/01-installation-and-first-view.zh-CN.md`：安装和第一个界面。
- `Doc/03-tsx-authoring.zh-CN.md`：TSX 界面写法。
- `Doc/04-csharp-models-and-commands.zh-CN.md`：C# 数据与操作。
- `Doc/implementation-status.zh-CN.md`：已经实跑的能力、发布记录和当前限制。
