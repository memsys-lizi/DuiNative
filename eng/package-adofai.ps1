[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [switch]$DeployMod,
    [switch]$AutoLaunchGame,
    [string]$Root
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$versionInfo = Get-Content -Raw -LiteralPath (Join-Path $Root 'eng/version.json') | ConvertFrom-Json
$packageVersion = [string]$versionInfo.version
$hostProject = Join-Path $Root 'examples/ADOFAI/DuiNative.Host.v1/DuiNative.Host.v1.csproj'
$showcaseProject = Join-Path $Root 'examples/ADOFAI/DuiNative.ADOFAI.Showcase/DuiNative.ADOFAI.Showcase.csproj'
$hostBin = Join-Path $Root "examples/ADOFAI/DuiNative.Host.v1/bin/$Configuration"
$showcaseBin = Join-Path $Root "examples/ADOFAI/DuiNative.ADOFAI.Showcase/bin/$Configuration"
$artifactRoot = Join-Path $Root 'artifacts/adofai/windows-x64'
$hostStage = Join-Path $artifactRoot 'DuiNative.Host.v1'
$showcaseStage = Join-Path $artifactRoot 'DuiNative.ADOFAI.Showcase'

Push-Location $Root
try {
    & pnpm build
    if ($LASTEXITCODE -ne 0) { throw 'TSX compiler build failed.' }
    & (Join-Path $PSScriptRoot 'build-native.ps1') -Configuration $Configuration -Root $Root
    if ($LASTEXITCODE -ne 0) { throw 'Native build failed.' }
    & dotnet build $hostProject -c $Configuration -p:DeployMod=false -p:AutoLaunchGame=false
    if ($LASTEXITCODE -ne 0) { throw 'Shared host build failed.' }
    & dotnet build $showcaseProject -c $Configuration -p:DeployMod=false -p:AutoLaunchGame=false
    if ($LASTEXITCODE -ne 0) { throw 'Showcase build failed.' }
}
finally {
    Pop-Location
}

New-Item -ItemType Directory -Path $hostStage,$showcaseStage -Force | Out-Null
Get-ChildItem -LiteralPath $hostBin -File | Copy-Item -Destination $hostStage -Force
Copy-Item -LiteralPath (Join-Path $Root 'artifacts/native/windows-x64/duinative_native_v1.dll') -Destination $hostStage -Force
Copy-Item -LiteralPath (Join-Path $showcaseBin 'DuiNative.ADOFAI.Showcase.dll') -Destination $showcaseStage -Force
Copy-Item -LiteralPath (Join-Path $showcaseBin 'DuiNative.ADOFAI.Showcase.pdb') -Destination $showcaseStage -Force
Copy-Item -LiteralPath (Join-Path $showcaseBin 'Info.json') -Destination $showcaseStage -Force
Copy-Item -LiteralPath (Join-Path $showcaseBin 'UI') -Destination $showcaseStage -Recurse -Force

$manifest = [ordered]@{
    formatVersion = 1
    apiHost = 'DuiNative.Host.v1'
    version = $packageVersion
    platform = 'windows-x64'
    files = [ordered]@{
        host = @(Get-ChildItem $hostStage -File -Recurse | ForEach-Object { $_.FullName.Substring($hostStage.Length + 1).Replace('\','/') })
        showcase = @(Get-ChildItem $showcaseStage -File -Recurse | ForEach-Object { $_.FullName.Substring($showcaseStage.Length + 1).Replace('\','/') })
    }
}
$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $artifactRoot 'version-manifest.json') -Encoding utf8

$archives = @(
    @{ Path = Join-Path $artifactRoot 'DuiNative.Host.v1-windows-x64.zip'; Items = @($hostStage) },
    @{ Path = Join-Path $artifactRoot 'DuiNative.ADOFAI.Showcase.zip'; Items = @($showcaseStage) },
    @{ Path = Join-Path $artifactRoot 'DuiNative.ADOFAI.FirstInstall.zip'; Items = @($hostStage, $showcaseStage) }
)
foreach ($archive in $archives) {
    if (Test-Path -LiteralPath $archive.Path) { Remove-Item -LiteralPath $archive.Path -Force }
    Compress-Archive -LiteralPath $archive.Items -DestinationPath $archive.Path -CompressionLevel Optimal
}

if ($DeployMod -or $AutoLaunchGame) {
    $localPath = Join-Path $Root 'DuiNative.local.props'
    if (-not (Test-Path -LiteralPath $localPath)) { throw 'DuiNative.local.props is required for deployment.' }
    [xml]$local = Get-Content -LiteralPath $localPath
    $gameExe = [string]$local.Project.PropertyGroup.ADOFAIGameExe
    if (-not (Test-Path -LiteralPath $gameExe -PathType Leaf)) { throw "ADOFAI executable was not found: $gameExe" }
    $mods = Join-Path (Split-Path -Parent $gameExe) 'Mods'
    if (-not (Test-Path -LiteralPath $mods -PathType Container)) { throw "ADOFAI Mods directory was not found: $mods" }
    if ($DeployMod) {
        $hostTarget = Join-Path $mods 'DuiNative.Host.v1'
        $showcaseTarget = Join-Path $mods 'DuiNative.ADOFAI.Showcase'
        New-Item -ItemType Directory -Path $hostTarget,$showcaseTarget -Force | Out-Null
        Copy-Item -Path (Join-Path $hostStage '*') -Destination $hostTarget -Recurse -Force
        Copy-Item -Path (Join-Path $showcaseStage '*') -Destination $showcaseTarget -Recurse -Force
        Write-Host "Deployed only: $hostTarget"
        Write-Host "Deployed only: $showcaseTarget"
    }
    if ($AutoLaunchGame) {
        Start-Process -FilePath $gameExe -WorkingDirectory (Split-Path -Parent $gameExe)
    }
}

Write-Host "ADOFAI packages are ready: $artifactRoot"
