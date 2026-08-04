# 长期维护规则

## 版本边界

DuiNative 分开管理二进制文件格式、运行时 API、组件 API、模型哈希和原生 ABI。加载时逐项验证，不允许“版本差不多就试着跑”。

原生大版本使用独立文件名，例如 `duinative_native_v1`；共享宿主使用 `DuiNative.Host.v1`。破坏兼容性的下一代可以与 v1 并存，不会让两个 Mod 各自创建一套 ImGui 上下文。

五个兼容数字统一记录在 `eng/api-versions.json`。修改相关代码后运行：

```powershell
pnpm check:api
```

这个命令会确认 TSX 编译器、C# 读取器、原生 DLL 和共享宿主写的是同一组数字。新增可选能力通常不需要提高数字；旧宿主无法安全读取或执行的改动必须提高对应数字，并提供清楚的迁移说明。

## 固定依赖

- 工具版本记录在 `eng/toolchain.lock.json`。
- cimgui 提交和 Yoga 标签记录在 `eng/native-deps.lock.json`。
- pnpm 使用冻结锁文件。
- NuGet 使用中央版本文件。
- `pnpm generate-sbom` 生成 CycloneDX 软件依赖清单和 npm 许可清单。

## 发布门槛

`0.x-dev` 表示 Windows Mono 公共接口尚未冻结。达到路线文档描述的当前电脑可用链路后即可发布 `1.0.0`，不再要求全平台人工验收文件。自动检查用于保护代码质量，但测试数量本身不是版本目标。

## 统一修改版本号

版本的唯一来源是 `eng/version.json`。不要手工逐个修改 npm、NuGet、UMM、CMake 和 Showcase 文件；那样很容易让玩家安装到互不兼容的包。

例如准备 `1.0.0` 时执行：

```powershell
pnpm set-version 1.0.0
pnpm check:version
```

第一条命令会同步 npm 包、C# 程序集、VS Code/Rider 插件、原生库、共享宿主、Showcase 依赖和文档中的当前版本。第二条命令逐项核对这些位置；有一个遗漏就返回失败。

`eng/package-developer.ps1` 和 `eng/package-adofai.ps1` 也从同一个文件读取版本。每个开发者整合包使用带版本的独立暂存目录，只复制当前版本文件，避免把旧 `.tgz` 或 `.nupkg` 混入新发布包。

开发包生成后，在装有 ADOFAI 的维护电脑运行：

```powershell
powershell -File eng/verify-adofai-starter.ps1 `
  -GameExe "D:\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe"
```

它会在系统临时目录解压真正的 SDK 压缩包，校验文件，再生成一个仓库外的 Mod，并同时编译 TSX 和 C#。它还会确认普通构建没有在游戏 `Mods` 中创建目录。这个命令不部署，也不启动游戏。

任何二进制格式变更都必须同时提供：旧文件读取测试、损坏输入测试、版本错误提示和迁移说明。任何性能优化都必须保留等价手写 Dear ImGui 基线数据。
