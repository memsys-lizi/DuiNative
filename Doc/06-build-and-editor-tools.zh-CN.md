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
| `dui preview 文件.duib` | 可选的结构查看入口；不是 1.0.0 所需流程 |
| `dui generate-model` | 从 C# 模型清单生成 TSX 数据说明 |
| `dui lsp` | 给编辑器插件提供专属错误和位置 |

## 增量构建

编译器为每个 TSX 及其外部样式计算内容指纹。文件没有变化时复用已有 `.duib`；修改一个页面不会重编全部页面。输出先写临时文件，完全成功后再替换旧文件，避免游戏读到半截内容。

## 热更新

```powershell
pnpm exec dui dev --copy-to "游戏 Mods 目录/你的Mod/UI"
```

保存 TSX 或 `.dui.css` 后重新构建。新文件会先完整复制到临时位置，再一次性替换游戏中的文件；编译或复制失败不会覆盖上一份可用页面。子目录会原样保留，不会因为两个页面同名而互相覆盖。

在本仓库开发 ADOFAI Showcase 时，直接使用：

```powershell
powershell -File eng/dev-adofai-ui.ps1
```

第一次尚未安装宿主和 Showcase 时使用：

```powershell
powershell -File eng/dev-adofai-ui.ps1 -DeployOnce
```

`-DeployOnce` 只部署，不启动游戏。脚本开始监听后，开发者自己打开游戏，之后保存 `Showcase.dui.tsx` 即可在游戏中看到热更新。

## MSBuild

`DuiNative.Build` 让普通 `dotnet build` 自动完成 TSX 检查、`.duib` 构建和复制；C# 源码生成器同时产生快速模型连接代码。当前 Windows Mono 开发包已在仓库外项目完成这条构建链路。

构建包会优先寻找项目自己的 `node_modules/@duinative/compiler`，然后通过 Node.js 运行它。因此开发者只需要在项目中执行过 `pnpm install`，不用把 `dui` 安装成整台电脑都能访问的全局命令。只有项目内没有编译器包时，才回退查找全局 `dui`。特殊工程仍可在项目文件中设置 `DuiCompilerCommand` 覆盖这个选择。

## 编辑器

- VS Code：已有可打包的插件，插件自带 DUI 检查工具，不引用源码仓库。
- Rider：已有插件源码，完整安装包和真实 IDE 验收仍在计划中。
- Visual Studio：通过 TypeScript 和 MSBuild 标准文件、行、列错误接入；专用扩展不作为当前前置条件。

VS Code 插件负责 DuiNative 专属规则和构建入口；标签参数、跳转和重命名主要由项目安装的 TypeScript 说明提供。开发者查看最终界面时直接使用游戏内热更新，不需要独立预览器。
