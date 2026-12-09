$ErrorActionPreference = 'Stop'

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$parentDir = Split-Path -Parent $projectDir
$brandedExe = Join-Path $parentDir "Близкие Тралла.exe"
$distExe = Join-Path $parentDir "WowForeverToolkit.exe"
$localExe = Join-Path $projectDir "WowForeverToolkit.exe"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$sources = Get-ChildItem -Path (Join-Path $projectDir "src") -Filter "*.cs" | ForEach-Object { $_.FullName }

& $csc `
    /nologo `
    /optimize+ `
    /target:winexe `
    /platform:anycpu `
    /codepage:65001 `
    /utf8output `
    "/win32icon:$projectDir\app.ico" `
    "/win32manifest:$projectDir\app.manifest" `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    /r:System.Net.Http.dll `
    /r:System.IO.Compression.dll `
    /r:System.IO.Compression.FileSystem.dll `
    /r:System.Web.Extensions.dll `
    "/out:$brandedExe" `
    @sources

if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

Copy-Item -Path $brandedExe -Destination $distExe -Force
Copy-Item -Path $brandedExe -Destination $localExe -Force

$len = (Get-Item $brandedExe).Length
Write-Output ("Built OK: {0} ({1:N0} bytes / {2:N1} KB)" -f $brandedExe, $len, ($len / 1024.0))
Write-Output ("Release asset synced: {0}" -f $localExe)
