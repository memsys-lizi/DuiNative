[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Destination,
    [Parameter(Mandatory = $true)][string]$ModId,
    [Parameter(Mandatory = $true)][string]$DisplayName,
    [Parameter(Mandatory = $true)][string]$Author,
    [Parameter(Mandatory = $true)][string]$Description,
    [Parameter(Mandatory = $true)][string]$GameExe,
    [string]$ModVersion = '1.0.0',
    [string]$SdkRoot,
    [switch]$InstallDependencies,
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($SdkRoot)) { $SdkRoot = $PSScriptRoot }
$SdkRoot = [System.IO.Path]::GetFullPath($SdkRoot)
$Destination = [System.IO.Path]::GetFullPath($Destination)
$GameExe = [System.IO.Path]::GetFullPath($GameExe)

if ($ModId -notmatch '^[A-Za-z][A-Za-z0-9_.-]*$') {
    throw 'ModId 必须以英文字母开头，并且只能包含英文字母、数字、点、横线和下划线。'
}
if ($ModVersion -notmatch '^\d+\.\d+\.\d+([-.][A-Za-z0-9.-]+)?$') {
    throw 'ModVersion 应使用类似 1.0.0 的版本号。'
}
foreach ($requiredText in @($DisplayName, $Author, $Description)) {
    if ([string]::IsNullOrWhiteSpace($requiredText)) { throw 'DisplayName、Author 和 Description 不能为空。' }
}
if (-not (Test-Path -LiteralPath $GameExe -PathType Leaf)) {
    throw "找不到游戏程序：$GameExe"
}

$gameDirectory = Split-Path -Parent $GameExe
$managedDirectory = Join-Path $gameDirectory 'A Dance of Fire and Ice_Data\Managed'
$ummDirectory = Join-Path $managedDirectory 'UnityModManager'
foreach ($required in @(
    (Join-Path $managedDirectory 'UnityEngine.CoreModule.dll'),
    (Join-Path $managedDirectory 'UnityEngine.InputLegacyModule.dll'),
    (Join-Path $ummDirectory 'UnityModManager.dll'),
    (Join-Path $ummDirectory '0Harmony.dll')
)) {
    if (-not (Test-Path -LiteralPath $required -PathType Leaf)) {
        throw "游戏的 Mod 开发文件不完整，找不到：$required"
    }
}

$manifestPath = Join-Path $SdkRoot 'manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw "这不是完整的 DuiNative 开发包，找不到：$manifestPath"
}
$sdkManifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
$duiVersion = [string]$sdkManifest.version
if ([string]::IsNullOrWhiteSpace($duiVersion)) { throw '开发包 manifest.json 中没有版本号。' }

$nativePack = Get-ChildItem -LiteralPath (Join-Path $SdkRoot 'npm') -Filter "duinative-native-$duiVersion.tgz" -File | Select-Object -First 1
$compilerPack = Get-ChildItem -LiteralPath (Join-Path $SdkRoot 'npm') -Filter "duinative-compiler-$duiVersion.tgz" -File | Select-Object -First 1
$nugetPacks = @(Get-ChildItem -LiteralPath (Join-Path $SdkRoot 'nuget') -Filter "*.$duiVersion.nupkg" -File)
if ($null -eq $nativePack -or $null -eq $compilerPack -or $nugetPacks.Count -lt 9) {
    throw "开发包不完整：需要两个 npm 包和当前版本的九个 C# 包。DuiNative 版本：$duiVersion"
}

if (Test-Path -LiteralPath $Destination) {
    if (@(Get-ChildItem -LiteralPath $Destination -Force).Count -ne 0) {
        throw "目标文件夹不是空的，不会覆盖已有项目：$Destination"
    }
} else {
    New-Item -ItemType Directory -Path $Destination | Out-Null
}

$namespace = ($ModId -split '[.-]' | ForEach-Object {
    $part = $_ -replace '[^A-Za-z0-9_]', '_'
    if ($part -match '^\d') { '_' + $part } else { $part }
}) -join '.'
$escapedGameExe = [System.Security.SecurityElement]::Escape($GameExe)
$escapedModId = [System.Security.SecurityElement]::Escape($ModId)
$escapedDuiVersion = [System.Security.SecurityElement]::Escape($duiVersion)

$localNpm = Join-Path $Destination '.duinative\npm'
$localNuget = Join-Path $Destination '.duinative\nuget'
New-Item -ItemType Directory -Path $localNpm,$localNuget,(Join-Path $Destination 'UI'),(Join-Path $Destination '.vscode') -Force | Out-Null
Copy-Item -LiteralPath $nativePack.FullName -Destination $localNpm
Copy-Item -LiteralPath $compilerPack.FullName -Destination $localNpm
$nugetPacks | Copy-Item -Destination $localNuget

function Write-Utf8File([string]$RelativePath, [string]$Content) {
    $file = Join-Path $Destination $RelativePath
    $parent = Split-Path -Parent $file
    if (-not [string]::IsNullOrWhiteSpace($parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
    [System.IO.File]::WriteAllText($file, $Content, [System.Text.UTF8Encoding]::new($false))
}

$packageJson = [ordered]@{
    name = $ModId.ToLowerInvariant()
    private = $true
    version = $ModVersion
    packageManager = 'pnpm@11.20.0'
    scripts = [ordered]@{
        'dui:check' = 'dui check'
        'dui:build' = 'dui build'
        'dui:dev' = 'dui dev --copy-to out/UI'
    }
    devDependencies = [ordered]@{
        '@duinative/compiler' = "file:.duinative/npm/$($compilerPack.Name)"
        '@duinative/native' = "file:.duinative/npm/$($nativePack.Name)"
        typescript = 'npm:@typescript/typescript6@6.0.2'
    }
}
Write-Utf8File 'package.json' (($packageJson | ConvertTo-Json -Depth 5) + "`n")

$info = [ordered]@{
    Id = $ModId
    DisplayName = $DisplayName
    Author = $Author
    Description = $Description
    Version = $ModVersion
    ManagerVersion = '0.27.0'
    Requirements = @("DuiNative.Host.v1-$($duiVersion -replace '-dev$', '')")
    LoadAfter = @('DuiNative.Host.v1')
    AssemblyName = "$ModId.dll"
    EntryMethod = "$namespace.Main.Load"
}
Write-Utf8File 'Info.json' (($info | ConvertTo-Json -Depth 4) + "`n")

$config = [ordered]@{
    rootDir = 'UI'
    outDir = 'obj/dui'
    packId = $ModId
    version = $ModVersion
    assetsDir = 'Assets'
}
Write-Utf8File 'dui.config.json' (($config | ConvertTo-Json -Depth 3) + "`n")
Write-Utf8File 'tsconfig.json' @'
{
  "compilerOptions": {
    "target": "ES2022",
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "strict": true,
    "jsx": "react-jsx",
    "jsxImportSource": "@duinative/native",
    "noEmit": true,
    "skipLibCheck": true
  },
  "include": ["UI/**/*.dui.tsx", "obj/dui/**/*.d.ts"]
}
'@
Write-Utf8File '.vscode\settings.json' @'
{
  "files.associations": { "*.dui.tsx": "typescriptreact" },
  "typescript.enablePromptUseWorkspaceTsdk": true
}
'@
Write-Utf8File '.vscode\extensions.json' @'
{
  "recommendations": ["memsys-lizi.duinative-vscode"]
}
'@
Write-Utf8File '.gitignore' @'
.duinative/cache/
node_modules/
bin/
obj/
out/
.dui-cache/
DuiNative.local.props
*.duib
*.duipack
'@
Write-Utf8File 'NuGet.Config' @'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="DuiNative offline SDK" value=".duinative/nuget" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
'@
Write-Utf8File 'DuiNative.local.props' @"
<Project>
  <PropertyGroup>
    <ADOFAIGameExe>$escapedGameExe</ADOFAIGameExe>
    <ADOFAIGameDir>`$([System.IO.Path]::GetDirectoryName('`$(ADOFAIGameExe)'))</ADOFAIGameDir>
    <UnityManagedDir>`$(ADOFAIGameDir)\A Dance of Fire and Ice_Data\Managed</UnityManagedDir>
    <UnityModManagerDir>`$(UnityManagedDir)\UnityModManager</UnityModManagerDir>
    <DeployMod>false</DeployMod>
  </PropertyGroup>
</Project>
"@

$projectTemplate = @'
<Project Sdk="Microsoft.NET.Sdk">
  <Import Project="DuiNative.local.props" />
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>7.3</LangVersion>
    <Nullable>disable</Nullable>
    <AssemblyName>__MOD_ID__</AssemblyName>
    <RootNamespace>__NAMESPACE__</RootNamespace>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <DuiPackMode>Loose</DuiPackMode>
    <DuiOutputDirectory>$(MSBuildProjectDirectory)\obj\dui</DuiOutputDirectory>
    <DuiCompilerCommand>node &quot;$(MSBuildProjectDirectory)\node_modules\@duinative\compiler\dist\src\cli.js&quot;</DuiCompilerCommand>
    <DuiNativeVersion>__DUI_VERSION__</DuiNativeVersion>
    <RestorePackagesPath>$(MSBuildProjectDirectory)\.duinative\cache</RestorePackagesPath>
    <DuiModOutputDirectory>$(MSBuildProjectDirectory)\out</DuiModOutputDirectory>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="DuiNative.Contracts" Version="$(DuiNativeVersion)" />
    <PackageReference Include="DuiNative.Host.Unity" Version="$(DuiNativeVersion)" />
    <PackageReference Include="DuiNative.ModelGenerator" Version="$(DuiNativeVersion)" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
    <PackageReference Include="DuiNative.Build" Version="$(DuiNativeVersion)" />
    <Reference Include="UnityModManager" HintPath="$(UnityModManagerDir)\UnityModManager.dll" Private="false" />
    <Reference Include="0Harmony" HintPath="$(UnityModManagerDir)\0Harmony.dll" Private="false" />
    <Reference Include="UnityEngine.CoreModule" HintPath="$(UnityManagedDir)\UnityEngine.CoreModule.dll" Private="false" />
    <Reference Include="UnityEngine.InputLegacyModule" HintPath="$(UnityManagedDir)\UnityEngine.InputLegacyModule.dll" Private="false" />
  </ItemGroup>
  <ItemGroup>
    <None Include="Info.json" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
  <Target Name="PrepareDuiNativeMod" AfterTargets="CopyLooseDuiViews">
    <MakeDir Directories="$(DuiModOutputDirectory);$(DuiModOutputDirectory)\UI" />
    <ItemGroup>
      <_DuiModAssembly Include="$(TargetPath);$(TargetDir)$(AssemblyName).pdb;$(MSBuildProjectDirectory)\Info.json" />
      <_DuiModViews Include="$(TargetDir)UI\**\*.duib" />
    </ItemGroup>
    <Copy SourceFiles="@(_DuiModAssembly)" DestinationFolder="$(DuiModOutputDirectory)" SkipUnchangedFiles="true" />
    <Copy SourceFiles="@(_DuiModViews)" DestinationFiles="@(_DuiModViews->'$(DuiModOutputDirectory)\UI\%(RecursiveDir)%(Filename)%(Extension)')" SkipUnchangedFiles="true" />
  </Target>
  <Target Name="DeployDuiNativeMod" AfterTargets="PrepareDuiNativeMod" Condition="'$(DeployMod)' == 'true'">
    <PropertyGroup>
      <_DuiGameModDirectory>$(ADOFAIGameDir)\Mods\__MOD_ID__</_DuiGameModDirectory>
    </PropertyGroup>
    <MakeDir Directories="$(_DuiGameModDirectory)" />
    <ItemGroup>
      <_DuiDeployFiles Include="$(DuiModOutputDirectory)\**\*" />
    </ItemGroup>
    <Copy SourceFiles="@(_DuiDeployFiles)" DestinationFiles="@(_DuiDeployFiles->'$(_DuiGameModDirectory)\%(RecursiveDir)%(Filename)%(Extension)')" SkipUnchangedFiles="true" />
    <Message Text="已部署 Mod：$(_DuiGameModDirectory)" Importance="high" />
  </Target>
</Project>
'@
Write-Utf8File "$ModId.csproj" ($projectTemplate.Replace('__MOD_ID__', $escapedModId).Replace('__NAMESPACE__', $namespace).Replace('__DUI_VERSION__', $escapedDuiVersion))

$mainTemplate = @'
using System;
using System.IO;
using DuiNative.Host.Unity;
using UnityModManagerNet;

namespace __NAMESPACE__
{
    public static class Main
    {
        private static ModModel _model;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            try
            {
                var uiFile = Path.Combine(modEntry.Path, "UI", "Main.duib");
                _model = new ModModel();
                var host = DuiUnityHostBehaviour.Create();
                AdoFaiInputPatches.Install();
                host.HotReloadFailed += error => modEntry.Logger.Error("DuiNative 热更新失败，继续使用旧界面：" + error.Message);
                host.OpenFile(uiFile, new ModModelDuiAdapter(_model), true);
                modEntry.OnToggle = (_, enabled) => { host.SetOpen(enabled); return true; };
                modEntry.Logger.Log("DuiNative 页面已加载，按 F8 显示或隐藏。 ");
                return true;
            }
            catch (Exception error)
            {
                modEntry.Logger.Error("DuiNative 页面加载失败：" + error);
                return false;
            }
        }
    }
}
'@
Write-Utf8File 'Main.cs' $mainTemplate.Replace('__NAMESPACE__', $namespace)

$modelTemplate = @'
using DuiNative.Contracts;

namespace __NAMESPACE__
{
    [DuiModel("ModModel")]
    public sealed class ModModel
    {
        public ModModel()
        {
            Enabled = new DuiSignal<bool>(true);
            Status = new DuiSignal<string>("界面已经连接到 C#");
        }

        [DuiValue] public DuiSignal<bool> Enabled { get; private set; }
        [DuiValue] public DuiSignal<string> Status { get; private set; }

        [DuiCommand]
        public void SetEnabled(bool value)
        {
            Enabled.Value = value;
            Status.Value = value ? "功能已启用" : "功能已关闭";
        }

        [DuiCommand]
        public void SayHello()
        {
            Status.Value = "按钮调用了 C# 方法";
        }
    }
}
'@
Write-Utf8File 'ModModel.cs' $modelTemplate.Replace('__NAMESPACE__', $namespace)

$inputTemplate = @'
using System.Collections.Generic;
using System.Reflection;
using DuiNative.Host.Unity;
using HarmonyLib;
using UnityEngine;

namespace __NAMESPACE__
{
    internal static class AdoFaiInputPatches
    {
        private const string HarmonyId = "__MOD_ID__.DuiNative.InputBlock";
        private static bool _installed;

        public static void Install()
        {
            if (_installed) return;
            new Harmony(HarmonyId).PatchAll(typeof(AdoFaiInputPatches).Assembly);
            _installed = true;
        }

        private static bool ShouldBlock { get { return DuiUnityHostBehaviour.Instance != null && DuiUnityHostBehaviour.Instance.BlocksGameInput; } }
        private static IEnumerable<MethodInfo> InputMethods()
        {
            var input = AccessTools.TypeByName("RDInput");
            if (input == null) yield break;
            foreach (var method in input.GetMethods(BindingFlags.Public | BindingFlags.Static)) yield return method;
        }

        [HarmonyPatch]
        private static class BooleanQueries
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var method in InputMethods()) if (method.ReturnType == typeof(bool)) yield return method;
            }
            private static bool Prefix(ref bool __result)
            {
                if (!ShouldBlock) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch]
        private static class IntegerQueries
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var method in InputMethods()) if (method.ReturnType == typeof(int)) yield return method;
            }
            private static bool Prefix(ref int __result)
            {
                if (!ShouldBlock) return true;
                __result = 0;
                return false;
            }
        }

        [HarmonyPatch]
        private static class PositionQueries
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var method in InputMethods()) if (method.ReturnType == typeof(Vector2)) yield return method;
            }
            private static bool Prefix(ref Vector2 __result)
            {
                if (!ShouldBlock) return true;
                __result = Vector2.zero;
                return false;
            }
        }
    }
}
'@
Write-Utf8File 'AdoFaiInputPatches.cs' ($inputTemplate.Replace('__NAMESPACE__', $namespace).Replace('__MOD_ID__', $ModId))

Write-Utf8File 'UI\Main.dui.tsx' @'
import {
  AppShell,
  Button,
  Page,
  Section,
  Text,
  Toggle,
  defineView,
  type DuiCommand,
} from "@duinative/native";

interface ModModel {
  readonly enabled: boolean;
  readonly status: string;
}

interface ModCommands {
  readonly setEnabled: DuiCommand<readonly [value: boolean]>;
  readonly sayHello: DuiCommand<readonly []>;
}

export default defineView<ModModel, ModCommands>(({ model, command }) => (
  <AppShell>
    <Page title="我的 DuiNative Mod">
      <Section title="最小示例">
        <Text value={model.status} />
        <Toggle label="启用功能" value={model.enabled} onChange={command.setEnabled} />
        <Button text="调用 C#" onClick={command.sayHello} />
      </Section>
    </Page>
  </AppShell>
));
'@

$devTemplate = @'
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
[xml]$local = Get-Content -Raw -LiteralPath (Join-Path $root 'DuiNative.local.props')
$gameExe = [string]$local.Project.PropertyGroup.ADOFAIGameExe
if (-not (Test-Path -LiteralPath $gameExe -PathType Leaf)) { throw "找不到游戏程序：$gameExe" }
$modDirectory = Join-Path (Split-Path -Parent $gameExe) 'Mods\__MOD_ID__'
if (-not (Test-Path -LiteralPath $modDirectory -PathType Container)) {
    throw '游戏中还没有这个 Mod，请先运行 dotnet build -c Release -p:DeployMod=true。'
}
$modUi = Join-Path $modDirectory 'UI'
Push-Location $root
try {
    & pnpm exec dui dev --copy-to $modUi
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}
'@
Write-Utf8File 'Dev-UI.ps1' $devTemplate.Replace('__MOD_ID__', $ModId)

$readmeTemplate = @'
# __DISPLAY_NAME__

这是由 DuiNative Windows Mono 开发包生成的 ADOFAI Mod。玩家只需要安装共享宿主和本 Mod，不需要 Node.js。

## 第一次准备

```powershell
pnpm install
pnpm exec dui doctor
```

## 构建

普通构建只生成 `out` 文件夹，不会启动游戏：

```powershell
dotnet build -c Release
```

## 部署

确认 `DuiNative.local.props` 中的游戏路径后，只有下面这条命令会复制到 `Mods/__MOD_ID__`：

```powershell
dotnet build -c Release -p:DeployMod=true
```

共享宿主请从同一份 DuiNative SDK 的 `runtime/DuiNative.Host.v1-windows-x64.zip` 安装。

## 游戏运行时修改界面

先部署一次 Mod，然后执行：

```powershell
powershell -File .\Dev-UI.ps1
```

保持窗口开启。保存 `UI/Main.dui.tsx` 后，只有编译成功的页面才会复制进游戏；出错时继续显示旧页面。这个脚本不会启动游戏。

`.duinative/npm` 和 `.duinative/nuget` 是项目锁定的 DuiNative 开发包，可以随源码一起保存；`.duinative/cache` 只是可重新生成的临时内容，已经被忽略。
'@
Write-Utf8File 'README.md' ($readmeTemplate.Replace('__DISPLAY_NAME__', $DisplayName).Replace('__MOD_ID__', $ModId))

if ($InstallDependencies -or $Build) {
    Push-Location $Destination
    try {
        & pnpm install
        if ($LASTEXITCODE -ne 0) { throw 'pnpm install 失败。' }
        & pnpm exec dui doctor
        if ($LASTEXITCODE -ne 0) { throw 'DuiNative 开发环境检查失败。' }
        if ($Build) {
            & dotnet build "$ModId.csproj" -c Release -p:DeployMod=false
            if ($LASTEXITCODE -ne 0) { throw 'Mod 构建失败。' }
        }
    }
    finally {
        Pop-Location
    }
}

Write-Host "ADOFAI Mod 项目已经创建：$Destination"
Write-Host "DuiNative 版本：$duiVersion"
Write-Host '没有部署 Mod，也没有启动游戏。'
