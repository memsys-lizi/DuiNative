# 开始使用 DuiNative

## 谁需要安装什么

Mod 开发者需要 Node.js、pnpm 和 .NET SDK，因为 `.dui.tsx` 要在开发电脑上转换成游戏可以直接读取的 UI 文件。TypeScript 检查工具会跟随项目自动安装，不需要单独在电脑里配置。

玩家不需要这些工具。玩家安装包只有 Mod DLL、`.duib`/`.duipack`、资源和对应系统的 `duinative_native_v1` 原生库。

## 其他开发者怎样开始

发布到软件包仓库后，新项目只需要：

```text
pnpm dlx @duinative/compiler create MyMod
cd MyMod
pnpm install
code .
```

`create` 会把代码提示说明、检查规则和构建命令写进项目。它们都安装在 `MyMod` 自己的目录里，不引用框架作者电脑上的 `D:\Doc\DuiNative`，也不要求开发者手工修改 VS Code 的全局设置。

已有 Mod 项目使用：

```text
pnpm add -D @duinative/compiler @duinative/native
pnpm exec dui init
pnpm exec dui doctor
```

`init` 只补充 DuiNative 所需文件，并保留已有构建命令。`doctor` 会用通俗的逐项结果检查：项目设置是否存在、代码提示文件是否安装、所有 `.dui.tsx` 是否能通过检查。

再安装 DuiNative 的 VS Code 插件即可获得 DuiNative 专属报错、构建和预览按钮。插件是一个独立安装文件，并且自己携带所需的检查工具，不会回头查找框架源码仓库。

当前项目还没有公开发布这些软件包，所以仓库内暂时生成了可复制给测试开发者的离线文件：

- `artifacts/npm/duinative-native-0.1.0-dev.tgz`
- `artifacts/npm/duinative-compiler-0.1.0-dev.tgz`
- `artifacts/editors/duinative-vscode.vsix`

把这三个文件复制到另一台开发电脑后，可以直接离线建立项目：

```text
mkdir MyMod
cd MyMod
pnpm init
pnpm add -D "工具目录/duinative-native-0.1.0-dev.tgz" "工具目录/duinative-compiler-0.1.0-dev.tgz"
pnpm exec dui create .
pnpm install
pnpm exec dui doctor
code --install-extension "工具目录/duinative-vscode.vsix"
```

这是发布状态的区别，不是设计上依赖作者电脑。CI 会在系统临时目录中安装这些打包文件，模拟一位拿不到源码仓库的外部开发者，并执行代码检查和 `dui doctor`。

## 一次完整构建

```text
pnpm install
pnpm build
dotnet build DuiNative.sln
```

引入 `DuiNative.Build` 后，普通 `dotnet build` 会先检查并编译 UI，再编译 C#。构建失败会带回 `.dui.tsx` 的文件、行、列和 `DUIxxxx` 错误编号。

## 开发时热更新

```text
dui dev --copy-to "游戏 Mods 目录/你的Mod/UI"
```

`dui dev` 监视 TSX 和样式。只有编译完全成功后才会原子替换 `.duib`；游戏每 0.25 秒检查一次。新文件损坏或模型不兼容时，运行时保留上一份可用界面并报告错误。

## ADOFAI 示例

本机游戏路径只写在不会提交 Git 的 `DuiNative.local.props`。复制 `DuiNative.local.props.example` 后填写路径。

默认命令只生成安装包，不部署、不启动游戏：

```text
powershell -File eng/package-adofai.ps1 -Configuration Release
```

显式部署，但不启动：

```text
powershell -File eng/package-adofai.ps1 -Configuration Release -DeployMod
```

只有额外写出 `-AutoLaunchGame` 才启动游戏。脚本只会操作 `DuiNative.Host.v1` 和 `DuiNative.ADOFAI.Showcase` 两个 Mod 文件夹。
