[CmdletBinding()]
param(
    [string]$Root,
    [switch]$DeployOnce
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$localPath = Join-Path $Root 'DuiNative.local.props'
if (-not (Test-Path -LiteralPath $localPath)) {
    throw '没有找到 DuiNative.local.props。请先复制 DuiNative.local.props.example 并填写游戏路径。'
}

[xml]$local = Get-Content -LiteralPath $localPath
$gameExe = [string]$local.Project.PropertyGroup.ADOFAIGameExe
if (-not (Test-Path -LiteralPath $gameExe -PathType Leaf)) {
    throw "没有找到《冰与火之舞》：$gameExe"
}

$mods = Join-Path (Split-Path -Parent $gameExe) 'Mods'
$showcaseMod = Join-Path $mods 'DuiNative.ADOFAI.Showcase'
$uiTarget = Join-Path $showcaseMod 'UI'
$showcaseProject = Join-Path $Root 'examples/ADOFAI/DuiNative.ADOFAI.Showcase'
$compiler = Join-Path $Root 'tools/compiler/dist/src/cli.js'

if ($DeployOnce) {
    & (Join-Path $PSScriptRoot 'package-adofai.ps1') -Configuration Release -DeployMod -Root $Root
    if ($LASTEXITCODE -ne 0) { throw 'ADOFAI Mod 首次部署失败。' }
}

if (-not (Test-Path -LiteralPath $showcaseMod -PathType Container)) {
    throw 'Showcase 尚未安装。请第一次运行时增加 -DeployOnce；该选项只部署，不会启动游戏。'
}

Push-Location $Root
try {
    & pnpm --filter '@duinative/compiler' build
    if ($LASTEXITCODE -ne 0) { throw 'DuiNative 编译工具构建失败。' }
}
finally {
    Pop-Location
}

Write-Host 'DuiNative UI 热更新已启动。'
Write-Host "编辑目录：$(Join-Path $showcaseProject 'UI')"
Write-Host "游戏读取：$uiTarget"
Write-Host '保存 .dui.tsx 后会自动编译；失败时游戏继续显示上一份正常界面。'
Write-Host '此脚本不会启动游戏。按 Ctrl+C 停止。'

Push-Location $showcaseProject
try {
    & node $compiler dev --copy-to $uiTarget
    if ($LASTEXITCODE -ne 0) { throw 'DuiNative UI 热更新进程异常退出。' }
}
finally {
    Pop-Location
}
