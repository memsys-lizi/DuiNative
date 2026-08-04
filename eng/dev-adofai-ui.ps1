[CmdletBinding()]
param(
    [string]$Root,
    [switch]$DeployOnce
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$localPath = Join-Path $Root 'DuiNative.local.props'
if (-not (Test-Path -LiteralPath $localPath)) {
    throw 'DuiNative.local.props was not found. Copy the example file and set the game path.'
}

[xml]$local = Get-Content -LiteralPath $localPath
$gameExe = [string]$local.Project.PropertyGroup.ADOFAIGameExe
if (-not (Test-Path -LiteralPath $gameExe -PathType Leaf)) {
    throw "ADOFAI was not found: $gameExe"
}

$mods = Join-Path (Split-Path -Parent $gameExe) 'Mods'
$showcaseMod = Join-Path $mods 'DuiNative.ADOFAI.Showcase'
$uiTarget = Join-Path $showcaseMod 'UI'
$showcaseProject = Join-Path $Root 'examples/ADOFAI/DuiNative.ADOFAI.Showcase'
$compiler = Join-Path $Root 'tools/compiler/dist/src/cli.js'

if ($DeployOnce) {
    & (Join-Path $PSScriptRoot 'package-adofai.ps1') -Configuration Release -DeployMod -Root $Root
    if ($LASTEXITCODE -ne 0) { throw 'Initial ADOFAI Mod deployment failed.' }
}

if (-not (Test-Path -LiteralPath $showcaseMod -PathType Container)) {
    throw 'Showcase is not installed. Use -DeployOnce for the first run; it will not launch the game.'
}

Push-Location $Root
try {
    & pnpm --filter '@duinative/compiler' build
    if ($LASTEXITCODE -ne 0) { throw 'DuiNative compiler build failed.' }
}
finally {
    Pop-Location
}

Write-Host 'DuiNative UI hot reload is running.'
Write-Host "Edit: $(Join-Path $showcaseProject 'UI')"
Write-Host "Game UI: $uiTarget"
Write-Host 'Saving .dui.tsx rebuilds it safely; a failed build keeps the previous UI.'
Write-Host 'This script does not launch the game. Press Ctrl+C to stop.'

Push-Location $showcaseProject
try {
    & node $compiler dev --copy-to $uiTarget
    if ($LASTEXITCODE -ne 0) { throw 'DuiNative UI hot reload exited unexpectedly.' }
}
finally {
    Pop-Location
}
