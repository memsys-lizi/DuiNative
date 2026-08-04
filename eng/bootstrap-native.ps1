[CmdletBinding()]
param([string]$Root)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$vendor = Join-Path $Root 'src/native/vendor'
$cimgui = Join-Path $vendor 'cimgui'
$yoga = Join-Path $vendor 'yoga'
New-Item -ItemType Directory -Path $vendor -Force | Out-Null

if (-not (Test-Path -LiteralPath (Join-Path $cimgui '.git'))) {
    git clone --recursive https://github.com/cimgui/cimgui.git $cimgui
}
git -C $cimgui fetch origin docking_inter
git -C $cimgui checkout --detach fedb6d334a062705ec8f34ede1aff9409da406b1
git -C $cimgui submodule update --init --recursive

if (-not (Test-Path -LiteralPath (Join-Path $yoga '.git'))) {
    git clone https://github.com/react/yoga.git $yoga
}
git -C $yoga fetch --tags origin
git -C $yoga checkout --detach v3.2.1

Write-Host 'Pinned native dependencies are ready.'
