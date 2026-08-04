[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$Root
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
& (Join-Path $PSScriptRoot 'ensure-native-toolchain.ps1') -Root $Root | Out-Host
$tools = Get-Content (Join-Path $Root 'tools/toolchain/windows-toolchain.json') | ConvertFrom-Json
$buildDir = Join-Path $Root "artifacts/native/build/windows-zig-x64/$Configuration"
$installDir = Join-Path $Root 'artifacts/native/windows-x64'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null

& $tools.CMake -S (Join-Path $Root 'src/native') -B $buildDir -G Ninja `
    "-DCMAKE_MAKE_PROGRAM=$($tools.Ninja)" `
    "-DCMAKE_C_COMPILER=$($tools.Zig);cc" `
    "-DCMAKE_CXX_COMPILER=$($tools.Zig);c++" `
    "-DCMAKE_AR=$(Join-Path $PSScriptRoot 'zig-ar.cmd')" `
    "-DCMAKE_RANLIB=$(Join-Path $PSScriptRoot 'zig-ranlib.cmd')" `
    "-DCMAKE_BUILD_TYPE=$Configuration" `
    "-DCMAKE_INSTALL_PREFIX=$installDir"
if ($LASTEXITCODE -ne 0) { throw 'Native CMake configuration failed.' }
& $tools.CMake --build $buildDir --config $Configuration
if ($LASTEXITCODE -ne 0) { throw 'Native build failed.' }
& $tools.CMake --install $buildDir --config $Configuration
if ($LASTEXITCODE -ne 0) { throw 'Native install failed.' }

# Zig 0.13 writes CMake's preprocessor stdout probe to a literal file named
# "-" on Windows. It is a compiler-detection by-product, not project input.
$zigProbeArtifact = Join-Path $Root '-'
if (Test-Path -LiteralPath $zigProbeArtifact -PathType Leaf) {
    Remove-Item -LiteralPath $zigProbeArtifact -Force
}
