[CmdletBinding()]
param([string]$Root)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$toolRoot = Join-Path $Root 'tools/toolchain'
$downloadRoot = Join-Path $toolRoot 'downloads'
$cmakeVersion = '4.1.0'
$ninjaVersion = '1.13.1'
$zigVersion = '0.13.0'
$cmakeRoot = Join-Path $toolRoot "cmake-$cmakeVersion-windows-x86_64"
$ninjaRoot = Join-Path $toolRoot "ninja-$ninjaVersion"
$zigRoot = Join-Path $toolRoot "zig-windows-x86_64-$zigVersion"

New-Item -ItemType Directory -Force -Path $downloadRoot | Out-Null

function Get-PinnedArchive {
    param([string]$Url, [string]$Archive, [string]$Destination)
    if (Test-Path -LiteralPath $Destination) { return }
    $archivePath = Join-Path $downloadRoot $Archive
    if (-not (Test-Path -LiteralPath $archivePath)) {
        Write-Host "Downloading $Url"
        & curl.exe --fail --location --retry 3 --output $archivePath $Url
        if ($LASTEXITCODE -ne 0) { throw "Download failed: $Url" }
    }
    Expand-Archive -LiteralPath $archivePath -DestinationPath $toolRoot -Force
}

Get-PinnedArchive `
    "https://github.com/Kitware/CMake/releases/download/v$cmakeVersion/cmake-$cmakeVersion-windows-x86_64.zip" `
    "cmake-$cmakeVersion-windows-x86_64.zip" `
    $cmakeRoot
Get-PinnedArchive `
    "https://github.com/ninja-build/ninja/releases/download/v$ninjaVersion/ninja-win.zip" `
    "ninja-$ninjaVersion-win.zip" `
    $ninjaRoot
if (-not (Test-Path -LiteralPath $ninjaRoot)) {
    New-Item -ItemType Directory -Path $ninjaRoot -Force | Out-Null
    Move-Item -LiteralPath (Join-Path $toolRoot 'ninja.exe') -Destination $ninjaRoot -Force
}
Get-PinnedArchive `
    "https://ziglang.org/download/$zigVersion/zig-windows-x86_64-$zigVersion.zip" `
    "zig-windows-x86_64-$zigVersion.zip" `
    $zigRoot

$result = [ordered]@{
    CMake = Join-Path $cmakeRoot 'bin/cmake.exe'
    Ninja = Join-Path $ninjaRoot 'ninja.exe'
    Zig = Join-Path $zigRoot 'zig.exe'
}
$result.GetEnumerator() | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_.Value)) { throw "Tool was not installed: $($_.Value)" }
}
$result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $toolRoot 'windows-toolchain.json') -Encoding utf8
$result
