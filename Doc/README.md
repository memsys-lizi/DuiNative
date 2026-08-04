# DuiNative 文档中心

这里是 DuiNative 的正式中文文档。文档面向三类读者：

- **Mod UI 作者**：用 `.dui.tsx` 写界面，并在 C# 中提供数据和操作。
- **游戏接入者**：把共享宿主接进 Unity Mono 游戏或 Mod 管理器。
- **框架维护者**：修改编译器、运行时、原生库、编辑器插件和发布流程。

## 建议阅读顺序

第一次使用时，按下面顺序阅读：

1. [当前能力和限制](implementation-status.zh-CN.md)：先确认现在真正能做什么。
2. [安装与第一个界面](01-installation-and-first-view.zh-CN.md)：建立项目、消除编辑器报错并生成 UI 文件。
3. [项目文件说明](02-project-files.zh-CN.md)：了解每个文件为什么存在。
4. [TSX 界面写法](03-tsx-authoring.zh-CN.md)：学习标签、数据读取、按钮操作和局部状态。
5. [C# 数据与操作](04-csharp-models-and-commands.zh-CN.md)：把游戏数据安全地交给 UI。
6. [样式与组件](05-styles-and-components.zh-CN.md)：制作深色玻璃风格和可复用组件。
7. [构建、检查与编辑器](06-build-and-editor-tools.zh-CN.md)：日常开发、热更新和排错。
8. [Unity Mod 接入](07-unity-mono-integration.zh-CN.md)：把生成结果放进游戏。
9. [ADOFAI 示例](08-adofai-showcase.zh-CN.md)：在《冰与火之舞》中验证。
10. [公共接口与版本兼容](10-public-api-and-compatibility.zh-CN.md)：了解工具、UI 文件和游戏宿主怎样保证配套。
11. [创建自己的 ADOFAI Mod](11-create-adofai-mod.zh-CN.md)：用开发包生成、构建、部署和热更新一个独立 Mod。

遇到问题时阅读 [排错手册](09-troubleshooting.zh-CN.md)。想了解 Windows Mono 稳定版范围，请读 [Windows Mono 1.0 路线](project-roadmap-and-acceptance.zh-CN.md)。想参与框架开发时，再阅读 [架构说明](architecture.zh-CN.md)、[维护规则](maintenance.zh-CN.md)和[文档长期规划](documentation-plan.zh-CN.md)。

## 文档中的状态标记

文档使用下列标记防止把规划误认为现成功能：

- **可用**：代码已经存在，可在当前 Windows Mono 链路中使用。
- **部分可用**：基础链路存在，但仍有影响当前使用的问题要处理。
- **计划中**：属于稳定版范围，但当前不能作为已完成能力使用。

当前稳定版是 `1.0.0` Core。它覆盖 Windows x64 Unity Mono，只提供基础 UI 积木；完整高层组件保存在 `experimental/advanced-components` 分支，不是安装前提。
