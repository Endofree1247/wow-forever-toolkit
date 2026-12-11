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

# Package embedded OrgrimmarWritRoute.zip (preserving OrgrimmarWritRoute/ root folder)
$writSrcDir = Join-Path $projectDir "addons\OrgrimmarWritRoute"
$writZip = Join-Path $projectDir "OrgrimmarWritRoute.zip"
if (-not (Test-Path (Join-Path $writSrcDir "OrgrimmarWritRoute.toc"))) {
    throw "Bundled addon not found at $writSrcDir"
}
if (Test-Path $writZip) { Remove-Item $writZip -Force }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$fsZip = [System.IO.File]::Open($writZip, [System.IO.FileMode]::Create)
try {
    $arc = New-Object System.IO.Compression.ZipArchive($fsZip, [System.IO.Compression.ZipArchiveMode]::Create, $false)
    try {
        $addonFiles = Get-ChildItem -Path $writSrcDir -Recurse -File
        foreach ($af in $addonFiles) {
            $rel = $af.FullName.Substring($writSrcDir.Length).TrimStart('\', '/').Replace('\', '/')
            $entryName = "OrgrimmarWritRoute/" + $rel
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($arc, $af.FullName, $entryName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $arc.Dispose()
    }
}
finally {
    $fsZip.Dispose()
}

& $csc `
    /nologo `
    /optimize+ `
    /target:winexe `
    /platform:anycpu `
    /codepage:65001 `
    /utf8output `
    "/win32icon:$projectDir\app.ico" `
    "/win32manifest:$projectDir\app.manifest" `
    "/resource:$writZip,WowAddonCleanerSuite.OrgrimmarWritRoute.zip" `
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
