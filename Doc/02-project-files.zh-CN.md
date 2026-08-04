# 项目文件说明

执行 `dui create` 后，典型项目结构如下：

```text
MyMod/
├─ UI/
│  └─ Main.dui.tsx
├─ Assets/
├─ .vscode/
│  ├─ settings.json
│  └─ extensions.json
├─ dui.config.json
├─ tsconfig.json
├─ package.json
└─ .gitignore
```

## `UI/`

存放界面源文件。编译器会递归查找以 `.dui.tsx` 结尾的文件。同名 `.dui.css` 会作为外部样式一起编译，例如：

```text
UI/Settings.dui.tsx
UI/Settings.dui.css
```

## `Assets/`

存放准备打入 `.duipack` 的字体、图片、主题和语言文件。当前打包器可以收集资源；完整的资源去重、所有图片格式和跨 Mod 纹理生命周期仍在稳定版计划中。

## `dui.config.json`

```json
{
  "rootDir": "UI",
  "outDir": "obj/dui",
  "packId": "MyMod",
  "version": "0.1.0-dev",
  "assetsDir": "Assets"
}
```

| 字段 | 含义 |
|---|---|
| `rootDir` | 从哪里查找 `.dui.tsx` |
| `outDir` | `.duib` 输出目录 |
| `packId` | UI 包的稳定身份，建议使用 Mod ID |
| `version` | 当前 UI 包版本 |
| `assetsDir` | 字体、图片等资源目录 |

路径都相对于当前项目，不应该写作者电脑或游戏安装目录。

## `tsconfig.json`

它告诉编辑器：这些文件使用 TSX、标签来自 DuiNative，并且只做检查、不生成 JavaScript。`dui init` 会生成适合 DuiNative 的默认值。除非明确知道影响，不要把 `jsxImportSource` 改成 React。

## `package.json`

记录开发工具和常用命令。DuiNative 默认增加：

```json
{
  "scripts": {
    "dui:check": "dui check",
    "dui:build": "dui build",
    "dui:dev": "dui dev"
  }
}
```

已有项目执行 `dui init` 时，会保留原有命令，只补上缺少的字段。

## 不应提交的文件

`node_modules/`、`obj/`、`.dui-cache/`、本机游戏路径和临时构建产物不应进入 Git。源文件、锁定版本文件、项目配置和必要资源应该提交。

