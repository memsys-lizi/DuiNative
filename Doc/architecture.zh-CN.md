# DuiNative 架构

## 它解决什么问题

Unity Mod 开发者通常要在 C# 中一行行调用控件，界面结构、状态和样式容易混在一起。DuiNative 允许开发者用熟悉的 TSX 标签描述界面，但游戏里不运行 JavaScript。

开发阶段的 `duic` 会把 TSX 变成框架自己的二进制 UI 文件。玩家运行游戏时，C# 读取这个文件，Yoga 计算控件位置，Dear ImGui 处理输入和生成绘制数据，Unity 最后把它画到游戏画面上。

## 重要边界

- TSX 是作者语法，不是 React。
- Node.js、TypeScript 和 PostCSS 只属于开发工具。
- TSX 只能使用 DuiNative 批准的表达式；业务逻辑放在 C#。
- `.duib` 不能执行任意代码。
- 核心运行时面向 Unity 2019.4 以上的 Mono 游戏，不支持 IL2CPP。

## 主要数据流

    *.dui.tsx + C# 模型
        -> 类型检查与静态分析
        -> DUI 中间结构
        -> *.duib
        -> *.duipack
        -> C# UiNode
        -> 绑定更新
        -> Yoga 布局
        -> Dear ImGui 绘制数据
        -> Unity

## 版本

源码规则、二进制格式、运行时接口、组件接口和主题能力分别管理版本。共享宿主按公共 API 大版本命名，例如 `DuiNative.Host.v1`，从而避免不同大版本的原生库使用同一个文件名。

## 仓库模块

- `packages/types`：TSX 组件和属性的开发期类型。
- `tools/compiler`：静态分析、样式处理、二进制输出和命令行。
- `src/managed`：C# 合同、二进制加载、运行时、模型生成和 Unity 适配。
- `src/native`：Dear ImGui、cimgui、Yoga 与稳定的 C 接口。
- `examples/ADOFAI`：共享宿主和完整 Showcase Mod。
- `editors`：LSP 客户端和编辑器扩展。

## 完成标准

`1.0.0` 在 Windows x64 Unity Mono 范围内完成：编译器、运行时、原生层、常用组件、开发工具、共享宿主和 ADOFAI 示例形成可用链路。跨平台与其他 Unity 环境是后续方向，不再阻止 1.0 发布。
