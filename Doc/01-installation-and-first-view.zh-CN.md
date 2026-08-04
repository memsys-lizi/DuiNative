# 安装与第一个界面

## 1. 谁需要安装开发工具

只有 **Mod 开发者**需要 Node.js、pnpm 和 .NET SDK。它们负责把人写的 `.dui.tsx` 转成游戏能直接读取的 `.duib` 或 `.duipack`。

**玩家不需要这些工具。** 玩家最终只收到 Mod DLL、UI 数据、图片字体以及对应系统的原生库。游戏里没有 JavaScript，也不会现场编译 TSX。

当前锁定版本为：

| 工具 | 版本 | 用途 |
|---|---:|---|
| Node.js | 24.18.0 | 运行开发期编译工具 |
| pnpm | 11.20.0 | 下载并管理项目里的开发工具 |
| TypeScript 编译接口 | 6.0.2 | 检查 TSX 类型并读取源码结构 |
| .NET SDK | 10.0.302 | 构建框架与当前示例；Mod 可按游戏环境使用兼容 SDK |

## 2. 从 GitHub 获取开发包

仓库地址是：<https://github.com/memsys-lizi/DuiNative>

开发者可以直接下载 GitHub Releases 中的 `DuiNative.WindowsMono.SDK-版本.zip`。如果 Release 中还没有这个压缩包，在 Windows 开发电脑执行下面四条命令即可自己生成：

```powershell
git clone https://github.com/memsys-lizi/DuiNative.git
Set-Location DuiNative
pnpm install
pnpm build
powershell -ExecutionPolicy Bypass -File eng/package-developer.ps1 -Configuration Release
```

生成的 SDK 位于 `artifacts/DuiNative.WindowsMono.SDK-1.0.0.zip`。开发者自己的 Mod 不需要依赖 `D:\Doc\DuiNative`，也不需要把整个仓库复制进去。

## 3. 公开发布后的新项目流程

```powershell
pnpm dlx @duinative/compiler create MyMod
Set-Location MyMod
pnpm install
pnpm exec dui doctor
code .
```

这些命令会在 `MyMod` 内生成设置和安装依赖。项目不会记住框架作者电脑上的目录。

> 当前软件包尚未发布到公共软件包网站，所以这组在线命令是最终使用方式，不是当前外部下载地址。仓库开发阶段请使用下一节的离线安装包。

## 4. 当前阶段的离线测试方式

在仓库根目录执行下面的命令，会生成可复制给其他开发者的完整 Windows Mono 开发包。这个命令不会部署 Mod，也不会启动游戏：

```powershell
powershell -File eng/package-developer.ps1 -Configuration Release
```

最终文件是 `artifacts/DuiNative.WindowsMono.SDK-1.0.0.zip`，其中包含：

- `npm/duinative-native-1.0.0.tgz`：TSX 标签和参数说明安装包。
- `npm/duinative-compiler-1.0.0.tgz`：检查、编译、打包工具安装包。
- `nuget/*.nupkg`：C# 模型、运行时和自动构建包。
- `editor/duinative-vscode.vsix`：VS Code 插件安装文件。
- `runtime/*.zip`：Windows 共享宿主和 ADOFAI Showcase。
- `New-DuiNativeAdoFaiMod.ps1`：生成一个不依赖框架源码目录的完整 ADOFAI Mod 项目。
- `manifest.json`：所有文件的大小和校验值，用于发现复制损坏。

如果目标就是制作 ADOFAI Mod，可以直接阅读 [创建自己的 ADOFAI Mod](11-create-adofai-mod.zh-CN.md)，不用先手工拼装 C# 项目。

解压后，在另一台开发电脑运行：

```powershell
New-Item -ItemType Directory MyMod
Set-Location MyMod
pnpm init
pnpm add -D "开发包目录/npm/duinative-native-1.0.0.tgz" "开发包目录/npm/duinative-compiler-1.0.0.tgz"
pnpm exec dui create .
pnpm install
pnpm exec dui doctor
code --install-extension "开发包目录/editor/duinative-vscode.vsix"
code .
```

`dui doctor` 全部显示 `OK` 才算环境完整。仓库的自动测试会在系统临时目录执行同样的隔离安装，确保它没有偷偷使用源码仓库。

当前 `1.0.0` 整合包已经在仓库之外的 Windows 临时目录实际走通过一次完整流程：安装两个本地 `.tgz`、执行 `dui create`、再次安装依赖、执行 `dui doctor`，最后生成 `obj/dui/Main.duib`。新建命令还会统一 pnpm 版本说明，避免 `pnpm init` 和 DuiNative 分别写入不同版本而反复报警。

## 5. 第一个 `.dui.tsx`

`UI/Main.dui.tsx`：

```tsx
import { Button, Column, Section, Text, defineView } from "@duinative/native";

interface MainModel {
  readonly title: string;
}

interface MainCommands {
  readonly close: import("@duinative/native").DuiCommand<readonly []>;
}

export default defineView<MainModel, MainCommands>(({ model, command }) => (
  <Column class="page">
    <Section title="示例">
      <Text value="这段文字最终不会以 JavaScript 形式进入游戏。" />
      <Button text="关闭" onClick={command.close} />
    </Section>
  </Column>
));
```

检查和构建：

```powershell
pnpm exec dui check
pnpm exec dui build
```

成功后，默认输出位于 `obj/dui/Main.duib`。

安装 `DuiNative.Build` C# 包后，普通 `dotnet build` 也会自动执行同一项编译。它读取项目里的 npm 包，不需要另外执行全局安装命令。

离线开发包中的 C# 基础安装命令如下，`开发包目录` 指解压后的根目录：

```powershell
dotnet add package DuiNative.Contracts --version 1.0.0 --source "开发包目录/nuget"
dotnet add package DuiNative.ModelGenerator --version 1.0.0 --source "开发包目录/nuget"
dotnet add package DuiNative.Build --version 1.0.0 --source "开发包目录/nuget"
dotnet build
```

这三个包分别提供 C# 数据盒子和标记、自动生成模型连接代码、在普通构建中自动编译 TSX。需要直接调用 Unity 宿主接口的 Mod 再增加 `DuiNative.Host.Unity`；发布 Mod 时仍只应复制自己的 Mod DLL 和 UI，底层 DLL 由共享宿主统一提供。

## 6. VS Code 仍然标红怎么办

按顺序执行：

1. 确认打开的是包含 `package.json` 和 `tsconfig.json` 的项目根目录，而不是只打开单个 TSX 文件。
2. 运行 `pnpm install`。
3. 运行 `pnpm exec dui doctor`。
4. 在 VS Code 命令面板执行“Developer: Reload Window”。
5. 如果是 DuiNative 专属规则没有提示，安装 `.vsix` 插件；普通标签类型检查不依赖作者电脑的插件开发目录。

不要通过修改 VS Code 全局设置或写死 `D:\Doc\DuiNative` 来消除报错。这种修法无法随项目交给其他人。
