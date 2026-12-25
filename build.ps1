#Requires -Version 7.0
<#
    Build, test and package BetterDogtags as an SPT-root-ready zip.
    Usage:
      pwsh .\build.ps1 -SptRuntimeDir "E:\Client.1.3.5.1.48982\SPT_Runtime"
      pwsh .\build.ps1 -SptRuntimeDir "C:\SPT\SPT_Runtime" -SkipTests
#>
[CmdletBinding()]
param(
    [string]$SptRuntimeDir = $(if ($env:SPT_RUNTIME_DIR) { $env:SPT_RUNTIME_DIR } else { 'C:\SPT\SPT_Runtime' }),
    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

if (-not (Test-Path -LiteralPath $SptRuntimeDir -PathType Container)) {
    throw "SPT_Runtime directory not found: $SptRuntimeDir. Pass -SptRuntimeDir 'path\to\SPT_Runtime'."
}
$SptRuntimeDir = (Resolve-Path -LiteralPath $SptRuntimeDir).Path

[xml]$project = Get-Content -LiteralPath (Join-Path $root 'BetterDogtags.csproj') -Raw
$version = [string]($project.Project.PropertyGroup.Version | Select-Object -First 1)
if (-not $version) { $version = '1.0.0' }

Write-Host "== Build BetterDogtags $version ==" -ForegroundColor Cyan
& dotnet build (Join-Path $root 'BetterDogtags.csproj') -c $Configuration --nologo -p:SptRuntimeDir="$SptRuntimeDir"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed with exit code $LASTEXITCODE" }

if (-not $SkipTests) {
    Write-Host "== Run tests ==" -ForegroundColor Cyan
    & dotnet run --project (Join-Path $root 'tests\BetterDogtags.Tests\BetterDogtags.Tests.csproj') -c $Configuration -p:SptRuntimeDir="$SptRuntimeDir" -- "$SptRuntimeDir"
    if ($LASTEXITCODE -ne 0) { throw "tests failed with exit code $LASTEXITCODE" }
}

$dll = Join-Path $root "bin\$Configuration\net10.0\BetterDogtags.dll"
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Built DLL not found: $dll" }

$artifactRoot = Join-Path $root "artifacts\BetterDogtags-$version"
if (Test-Path -LiteralPath $artifactRoot) { Remove-Item -LiteralPath $artifactRoot -Recurse -Force }
$modDir = Join-Path $artifactRoot 'SPT_Runtime\user\mods\BetterDogtags'
New-Item -ItemType Directory -Force -Path $modDir | Out-Null

Copy-Item -LiteralPath $dll -Destination (Join-Path $modDir 'BetterDogtags.dll') -Force
foreach ($file in 'config.json', 'README.md', 'README.zh-CN.md', 'LICENSE') {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $modDir $file) -Force
}
$screenshots = Join-Path $root 'docs\screenshots'
if (Test-Path -LiteralPath $screenshots -PathType Container) {
    $shotDest = Join-Path $modDir 'docs\screenshots'
    New-Item -ItemType Directory -Force -Path $shotDest | Out-Null
    Copy-Item -Path (Join-Path $screenshots '*.webp') -Destination $shotDest -Force
}

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$zip = Join-Path $dist "BetterDogtags-$version.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $artifactRoot 'SPT_Runtime') -DestinationPath $zip -CompressionLevel Optimal

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    Write-Host "== Archive contents ==" -ForegroundColor Cyan
    foreach ($entry in $archive.Entries) {
        Write-Host ("  {0,8}  {1}" -f $entry.Length, $entry.FullName)
    }
} finally {
    $archive.Dispose()
}

$sha = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
$item = Get-Item -LiteralPath $zip
Write-Host ""
Write-Host ("Release archive: {0}" -f $item.FullName) -ForegroundColor Green
Write-Host ("Size: {0} bytes" -f $item.Length)
Write-Host ("SHA256: {0}" -f $sha)
