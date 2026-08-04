# 创建自己的 ADOFAI Mod

这篇文档讲的是普通 Mod 开发者怎样从 DuiNative 开发包创建自己的项目。这里不需要把 DuiNative 源码复制进 Mod，也不需要修改作者电脑上的任何路径。

## 先理解最终会得到什么

开发者电脑里会有两类内容：

- `UI/Main.dui.tsx`：描述界面的 TSX 文件；
- `ModModel.cs`：提供游戏数据和按钮操作的 C# 文件。

构建以后，玩家收到的是 Mod DLL、`Main.duib` 和共享宿主。玩家不会收到 TSX、Node.js 或 TypeScript。

## 1. 解压开发包

开发者可以从 GitHub Releases 下载开发包：

<https://github.com/memsys-lizi/DuiNative/releases>

如果还没有对应版本的 Release，也可以在 Windows 电脑从源码生成：

```powershell
git clone https://github.com/memsys-lizi/DuiNative.git
Set-Location DuiNative
pnpm install
pnpm build
powershell -ExecutionPolicy Bypass -File eng/package-developer.ps1 -Configuration Release
```

然后解压 `artifacts/DuiNative.WindowsMono.SDK-当前版本.zip`。SDK 根目录中应当能看到：

- `New-DuiNativeAdoFaiMod.ps1`：创建项目；
- `npm`：开发期 TSX 工具；
- `nuget`：C# 开发包；
- `runtime`：玩家安装的共享宿主和 Showcase；
- `editor`：VS Code 插件；
- `Doc`：随开发包提供的文档。

## 2. 创建项目

下面的例子使用 `MyName.AdoFaiTools` 作为 Mod ID。请替换成自己的信息：

```powershell
powershell -File .\New-DuiNativeAdoFaiMod.ps1 `
  -Destination "D:\MyMods\AdoFaiTools" `
  -ModId "MyName.AdoFaiTools" `
  -DisplayName "我的 ADOFAI 工具" `
  -Author "MyName" `
  -Description "使用 DuiNative 编写的游戏工具" `
  -ModVersion "1.0.0" `
  -GameExe "D:\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe" `
  -InstallDependencies `
  -Build
```

脚本会先确认游戏程序、Unity DLL 和 Unity Mod Manager DLL 确实存在。目标文件夹如果已经有文件，脚本会停止，不会覆盖别人的项目。

`-InstallDependencies` 负责准备开发工具；`-Build` 负责执行第一次构建。即使写了这两个参数，脚本也不会部署 Mod，更不会启动游戏。

## 3. 生成文件分别有什么用

| 文件 | 用途 |
| --- | --- |
| `UI/Main.dui.tsx` | 编写页面结构、控件和数据绑定 |
| `ModModel.cs` | 向页面提供 C# 数据和命令 |
| `Main.cs` | Unity Mod Manager 加载入口，打开编译好的页面 |
| `AdoFaiInputPatches.cs` | UI 打开时阻止同一个按键继续传给 ADOFAI |
| `Info.json` | Mod ID、作者、版本、入口和共享宿主依赖 |
| `DuiNative.local.props` | 只属于当前电脑的游戏路径，不提交 Git |
| `Dev-UI.ps1` | 游戏运行时保存 TSX 后安全更新界面 |
| `.duinative/npm`、`.duinative/nuget` | 当前项目锁定使用的 DuiNative 开发包 |

项目内复制开发包的原因是避免依赖 `D:\Doc\DuiNative`，也避免同一台电脑缓存了另一个版本时误用旧文件。`.duinative/cache` 和 `node_modules` 可以删除后重新生成；npm 和 NuGet 两个包目录应当随项目备份，或者由团队成员从同一份 SDK 再次生成。

## 4. TSX 和 C# 怎样连起来

`ModModel.cs` 中：

```csharp
[DuiValue] public DuiSignal<string> Status { get; private set; }

[DuiCommand]
public void SayHello()
{
    Status.Value = "按钮调用了 C# 方法";
}
```

对应的 `UI/Main.dui.tsx` 中：

```tsx
interface ModModel {
  readonly status: string;
}

interface ModCommands {
  readonly sayHello: DuiCommand<readonly []>;
}

<Text value={model.status} />
<Button text="调用 C#" onClick={command.sayHello} />
```

可以把它理解成：C# 提供一个名为 `status` 的数据盒子和一个名为 `sayHello` 的操作；TSX 只决定文字放在哪里、按钮长什么样。按钮触发后直接调用 C#，游戏中没有 JavaScript 参与。

名称默认把 C# 的首字母变成小写，例如 `Status` 对应 `status`，`SayHello` 对应 `sayHello`。修改一边后也要修改另一边。TypeScript 会检查页面是否符合上面声明的接口；如果接口本身没有跟着 C# 修改，游戏加载页面时会在日志中报告缺失的绑定。`1.0.0` 不会自动扫描整个 C# 项目并替你改写这份接口。

## 5. 日常构建

在 Mod 项目目录执行：

```powershell
dotnet build -c Release
```

这一条命令依次完成：

```text
检查并编译 UI/Main.dui.tsx
→ 生成 obj/dui/Main.duib
→ 生成 C# 模型连接代码
→ 编译 Mod DLL
→ 只把玩家需要的文件放进 out
```

`out` 中应只有自己的 DLL、调试符号、`Info.json` 和 `UI/Main.duib`。DuiNative 底层 DLL 不会重复塞进每个 Mod，它们由共享宿主提供。

普通构建不会部署，也没有自动启动游戏的设置。

## 6. 安装共享宿主并部署自己的 Mod

首次使用时，把 SDK 中 `runtime/DuiNative.Host.v1-windows-x64.zip` 里的 `DuiNative.Host.v1` 文件夹放进游戏 `Mods`。共享宿主和 Mod 必须来自相同版本的 DuiNative 开发包。

明确执行下面的命令，才会把自己的 `out` 内容复制到游戏：

```powershell
dotnet build -c Release -p:DeployMod=true
```

它只写入：

```text
游戏目录\Mods\你的 ModId
```

它不会清理整个 `Mods` 文件夹，也不会启动游戏。游戏启动后，Unity Mod Manager 根据 `Info.json` 先加载 `DuiNative.Host.v1`，再加载自己的 Mod。

## 7. 游戏运行时修改 TSX

先完成一次部署，然后运行：

```powershell
powershell -File .\Dev-UI.ps1
```

保持窗口开启，编辑并保存 `UI/Main.dui.tsx`。编译成功后才会替换游戏目录里的 `Main.duib`；语法错误只会显示在终端，游戏继续使用旧界面。这个脚本同样不会启动游戏。

## 8. 分发给玩家

玩家第一次安装需要：

1. `DuiNative.Host.v1` 共享宿主；
2. 自己 Mod 的 `out` 文件夹内容。

不需要发送这些开发文件：

- `UI/*.dui.tsx`；
- `node_modules`；
- `.duinative`；
- Node.js、pnpm 或 TypeScript；
- DuiNative 源码仓库。

如果玩家日志出现 `DUIB0018`、`DUIB0019` 或 `DUIPACK0004` 等版本错误，请用同一次发布的 SDK 重新安装共享宿主并重新构建 Mod，不要手工修改 `.duib`。

## 9. 最常见的问题

### VS Code 里的 TSX 标红

在项目根目录运行 `pnpm install` 和 `pnpm exec dui doctor`，然后重新加载 VS Code 窗口。必须打开整个项目文件夹，不能只打开一个 TSX 文件。

### 构建找不到游戏 DLL

检查不提交 Git 的 `DuiNative.local.props`。`ADOFAIGameExe` 必须是实际的 `.exe` 文件，不能只写游戏文件夹。

### 构建找不到 `dui`

生成的项目会明确调用自身 `node_modules/@duinative/compiler`，不依赖全局命令。如果仍然报错，通常是没有运行 `pnpm install`，先执行 `pnpm exec dui doctor`。

### 游戏提示缺少 DuiNative DLL

说明共享宿主没有安装、安装目录不对，或者宿主版本与 Mod 不配套。先确认 `Mods/DuiNative.Host.v1/Info.json` 存在，再按 [公共接口与版本兼容](10-public-api-and-compatibility.zh-CN.md) 处理。
