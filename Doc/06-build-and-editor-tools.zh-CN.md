# 构建、检查与编辑器工具

## 命令一览

| 命令 | 当前作用 |
|---|---|
| `dui create [目录]` | 建立可独立交给其他开发者的新项目 |
| `dui init [目录]` | 给已有 Mod 补充 DuiNative 开发文件，保留原命令 |
| `dui doctor` | 检查安装、项目设置、代码提示和所有 TSX |
| `dui check` | 只检查，不写出 UI 文件 |
| `dui build` | 增量生成 `.duib` |
| `dui pack [文件]` | 编译并生成 `.duipack` |
| `dui dev` | 监听保存并增量重建 |
| `dui inspect 文件.duib` | 以可读形式查看二进制 UI 内容 |
| `dui preview 文件.duib` | 启动当前开发预览入口 |
| `dui generate-model` | 从 C# 模型清单生成 TSX 数据说明 |
| `dui lsp` | 给编辑器插件提供专属错误和位置 |

## 增量构建

编译器为每个 TSX 及其外部样式计算内容指纹。文件没有变化时复用已有 `.duib`；修改一个页面不会重编全部页面。输出先写临时文件，完全成功后再替换旧文件，避免游戏读到半截内容。

## 热更新

```powershell
pnpm exec dui dev --copy-to "游戏 Mods 目录/你的Mod/UI"
```

保存 TSX 或 `.dui.css` 后重新构建。编译失败不会覆盖游戏中上一份可用页面。当前 ADOFAI 宿主可轮询外部 `.duib`；通用多页面热更新协议和预览器体验还会继续完善。

## MSBuild

`DuiNative.Build` 的目标是让普通 `dotnet build` 自动完成模型说明生成、TSX 检查、`.duib` 构建、打包和复制。当前包与构建入口已经存在，但仍需在更多旧 Mod 工程和不同操作系统上验证。

## 编辑器

- VS Code：已有可打包的插件，插件自带 DUI 检查工具，不引用源码仓库。
- Rider：已有插件源码，完整安装包和真实 IDE 验收仍在计划中。
- Visual Studio：通过 TypeScript 和 MSBuild 标准文件、行、列错误接入；专用扩展不作为当前前置条件。

VS Code 插件负责 DuiNative 专属规则、构建和预览入口；标签参数、跳转和重命名主要由项目安装的 TypeScript 说明提供。

