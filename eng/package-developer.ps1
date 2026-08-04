[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$Root
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Root)) { $Root = Split-Path -Parent $PSScriptRoot }
$versionInfo = Get-Content -Raw -LiteralPath (Join-Path $Root 'eng/version.json') | ConvertFrom-Json
$packageVersion = [string]$versionInfo.version

$artifactRoot = Join-Path $Root 'artifacts'
$npmOutput = Join-Path $artifactRoot 'npm'
$nugetOutput = Join-Path $artifactRoot 'nuget'
$editorOutput = Join-Path $artifactRoot 'editors'
$sdkOutput = Join-Path $artifactRoot "DuiNative.WindowsMono.SDK-$packageVersion"

$resolvedArtifactRoot = [System.IO.Path]::GetFullPath($artifactRoot)
$resolvedSdkOutput = [System.IO.Path]::GetFullPath($sdkOutput)
if (-not $resolvedSdkOutput.StartsWith($resolvedArtifactRoot + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or
    -not (Split-Path -Leaf $resolvedSdkOutput).StartsWith('DuiNative.WindowsMono.SDK-', [StringComparison]::Ordinal)) {
    throw "Refusing to clean an unexpected SDK staging path: $resolvedSdkOutput"
}
if (Test-Path -LiteralPath $resolvedSdkOutput) {
    Remove-Item -LiteralPath $resolvedSdkOutput -Recurse -Force
}
New-Item -ItemType Directory -Path $npmOutput,$nugetOutput,$editorOutput,$resolvedSdkOutput -Force | Out-Null

Push-Location $Root
try {
    & pnpm build
    if ($LASTEXITCODE -ne 0) { throw 'DuiNative development tool build failed.' }

    & pnpm --dir (Join-Path $Root 'packages/types') pack --pack-destination $npmOutput
    if ($LASTEXITCODE -ne 0) { throw 'TSX type package failed.' }
    & pnpm --dir (Join-Path $Root 'tools/compiler') pack --pack-destination $npmOutput
    if ($LASTEXITCODE -ne 0) { throw 'TSX compiler package failed.' }
    & pnpm --filter duinative-vscode package-extension
    if ($LASTEXITCODE -ne 0) { throw 'VS Code extension package failed.' }

    $managedProjects = @(
        'DuiNative.Contracts',
        'DuiNative.Binary',
        'DuiNative.Runtime',
        'DuiNative.Native',
        'DuiNative.Layout',
        'DuiNative.Renderer.ImGui',
        'DuiNative.Host.Unity',
        'DuiNative.ModelGenerator',
        'DuiNative.Build'
    )
    foreach ($name in $managedProjects) {
        $project = Join-Path $Root "src/managed/$name/$name.csproj"
        & dotnet pack $project -c $Configuration -o $nugetOutput
        if ($LASTEXITCODE -ne 0) { throw "$name NuGet package failed." }
    }

    & (Join-Path $PSScriptRoot 'package-adofai.ps1') -Configuration $Configuration -Root $Root
    if ($LASTEXITCODE -ne 0) { throw 'Windows shared host and Showcase package failed.' }
}
finally {
    Pop-Location
}

$sdkNpm = Join-Path $sdkOutput 'npm'
$sdkNuget = Join-Path $sdkOutput 'nuget'
$sdkEditor = Join-Path $sdkOutput 'editor'
$sdkRuntime = Join-Path $sdkOutput 'runtime'
$sdkDocs = Join-Path $sdkOutput 'Doc'
New-Item -ItemType Directory -Path $sdkNpm,$sdkNuget,$sdkEditor,$sdkRuntime,$sdkDocs -Force | Out-Null

Copy-Item -LiteralPath (Join-Path $npmOutput "duinative-native-$packageVersion.tgz") -Destination $sdkNpm -Force
Copy-Item -LiteralPath (Join-Path $npmOutput "duinative-compiler-$packageVersion.tgz") -Destination $sdkNpm -Force
Get-ChildItem -LiteralPath $nugetOutput -Filter "*.$packageVersion.nupkg" -File | Copy-Item -Destination $sdkNuget -Force
Get-ChildItem -LiteralPath $editorOutput -Filter '*.vsix' -File | Copy-Item -Destination $sdkEditor -Force
Copy-Item -LiteralPath (Join-Path $artifactRoot 'adofai/windows-x64/DuiNative.Host.v1-windows-x64.zip') -Destination $sdkRuntime -Force
Copy-Item -LiteralPath (Join-Path $artifactRoot 'adofai/windows-x64/DuiNative.ADOFAI.Showcase.zip') -Destination $sdkRuntime -Force
Copy-Item -LiteralPath (Join-Path $Root 'README.md') -Destination $sdkOutput -Force
Copy-Item -LiteralPath (Join-Path $Root 'LICENSE') -Destination $sdkOutput -Force
Copy-Item -LiteralPath (Join-Path $Root 'eng/new-adofai-mod.ps1') -Destination (Join-Path $sdkOutput 'New-DuiNativeAdoFaiMod.ps1') -Force
Copy-Item -LiteralPath (Join-Path $Root 'Doc/01-installation-and-first-view.zh-CN.md') -Destination $sdkDocs -Force
Copy-Item -LiteralPath (Join-Path $Root 'Doc/07-unity-mono-integration.zh-CN.md') -Destination $sdkDocs -Force
Copy-Item -LiteralPath (Join-Path $Root 'Doc/08-adofai-showcase.zh-CN.md') -Destination $sdkDocs -Force
Copy-Item -LiteralPath (Join-Path $Root 'Doc/09-troubleshooting.zh-CN.md') -Destination $sdkDocs -Force
Copy-Item -LiteralPath (Join-Path $Root 'Doc/10-public-api-and-compatibility.zh-CN.md') -Destination $sdkDocs -Force
Copy-Item -LiteralPath (Join-Path $Root 'Doc/11-create-adofai-mod.zh-CN.md') -Destination $sdkDocs -Force

$files = Get-ChildItem -LiteralPath $sdkOutput -File -Recurse |
    Where-Object { $_.FullName -ne (Join-Path $sdkOutput 'manifest.json') } |
    ForEach-Object {
    [ordered]@{
        path = $_.FullName.Substring($sdkOutput.Length + 1).Replace('\','/')
        sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        bytes = $_.Length
    }
}
[ordered]@{
    name = 'DuiNative Windows Unity Mono Developer SDK'
    version = $packageVersion
    files = @($files)
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $sdkOutput 'manifest.json') -Encoding utf8

$archive = Join-Path $artifactRoot "DuiNative.WindowsMono.SDK-$packageVersion.zip"
Compress-Archive -Path (Join-Path $sdkOutput '*') -DestinationPath $archive -CompressionLevel Optimal -Force
Write-Host "Developer SDK is ready: $archive"
Write-Host 'This script does not deploy a Mod or launch the game.'
