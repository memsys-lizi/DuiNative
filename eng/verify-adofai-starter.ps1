[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$GameExe,
    [string]$Root,
    [switch]$KeepArtifacts
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$Root = [System.IO.Path]::GetFullPath($Root)
$GameExe = [System.IO.Path]::GetFullPath($GameExe)
$version = [string](Get-Content -Raw -LiteralPath (Join-Path $Root 'eng/version.json') | ConvertFrom-Json).version
$archive = Join-Path $Root "artifacts/DuiNative.WindowsMono.SDK-$version.zip"
if (-not (Test-Path -LiteralPath $archive -PathType Leaf)) {
    throw "请先生成开发包，找不到：$archive"
}

$temporaryBase = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath())
$verificationRoot = Join-Path $temporaryBase ('DuiNative-SDK-Verification-' + [Guid]::NewGuid().ToString('N'))
$sdk = Join-Path $verificationRoot 'sdk'
$project = Join-Path $verificationRoot 'project'
$modId = 'Probe.ExternalDuiMod'
$gameMod = Join-Path (Split-Path -Parent $GameExe) "Mods\$modId"
if (Test-Path -LiteralPath $gameMod) {
    throw "验证用 Mod 目录已经存在，为避免覆盖而停止：$gameMod"
}

try {
    New-Item -ItemType Directory -Path $sdk -Force | Out-Null
    Expand-Archive -LiteralPath $archive -DestinationPath $sdk

    $manifest = Get-Content -Raw -LiteralPath (Join-Path $sdk 'manifest.json') | ConvertFrom-Json
    foreach ($file in $manifest.files) {
        $candidate = [System.IO.Path]::GetFullPath((Join-Path $sdk ([string]$file.path)))
        if (-not $candidate.StartsWith($sdk + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
            throw "开发包清单包含越出根目录的路径：$($file.path)"
        }
        if (-not (Test-Path -LiteralPath $candidate -PathType Leaf)) { throw "开发包缺少文件：$($file.path)" }
        $actualHash = (Get-FileHash -LiteralPath $candidate -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actualHash -ne [string]$file.sha256 -or (Get-Item -LiteralPath $candidate).Length -ne [long]$file.bytes) {
            throw "开发包文件损坏：$($file.path)"
        }
    }

    & (Join-Path $sdk 'New-DuiNativeAdoFaiMod.ps1') `
        -Destination $project `
        -ModId $modId `
        -DisplayName 'External DuiNative Probe' `
        -Author 'SDK Consumer' `
        -Description 'Verifies the portable ADOFAI starter' `
        -GameExe $GameExe `
        -InstallDependencies `
        -Build
    if ($LASTEXITCODE -ne 0) { throw '外部项目生成或构建失败。' }
    if (Test-Path -LiteralPath $gameMod) { throw '普通构建意外写入了游戏 Mods 目录。' }

    $expected = @(
        "out\$modId.dll",
        "out\$modId.pdb",
        'out\Info.json',
        'out\UI\Main.duib'
    )
    foreach ($relative in $expected) {
        if (-not (Test-Path -LiteralPath (Join-Path $project $relative) -PathType Leaf)) {
            throw "外部项目缺少构建结果：$relative"
        }
    }
    $duplicatedRuntime = @(Get-ChildItem -LiteralPath (Join-Path $project 'out') -Recurse -File |
        Where-Object { $_.Name -like 'DuiNative*.dll' })
    if ($duplicatedRuntime.Count -ne 0) { throw '外部 Mod 的 out 中不应重复携带共享宿主 DLL。' }

    Write-Host "ADOFAI starter verification passed for DuiNative $version."
    Write-Host 'The generated project built TSX and C# without using the repository source tree.'
    Write-Host 'The game directory was not modified and the game was not launched.'
    if ($KeepArtifacts) { Write-Host "Verification files: $verificationRoot" }
}
finally {
    if (-not $KeepArtifacts -and (Test-Path -LiteralPath $verificationRoot)) {
        $resolved = [System.IO.Path]::GetFullPath($verificationRoot)
        if (-not $resolved.StartsWith($temporaryBase, [StringComparison]::OrdinalIgnoreCase)) {
            throw "拒绝清理系统临时目录之外的路径：$resolved"
        }
        try {
            [System.IO.Directory]::Delete($resolved, $true)
        }
        catch {
            Write-Warning "验证已经通过，但旧版 Windows PowerShell 没能清理 pnpm 的临时链接。可手工删除：$resolved"
        }
    }
}
