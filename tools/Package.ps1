[CmdletBinding()]
param([string]$Executable, [string]$Destination)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Executable) { $Executable = "$root\out\bin\QingmuDesk.exe" }
if (-not $Destination) { $Destination = Join-Path $root 'dist' }
$version = '5.4.3'
$name = "QingmuDesk-$version-windows-x64"
$files = [ordered]@{
    'QingmuDesk.exe' = $Executable
    'Guide.zh-CN.txt' = "$root\docs\Guide.zh-CN.txt"
    'Guide.en.txt' = "$root\docs\Guide.en.txt"
    'PRIVACY.md' = "$root\docs\PRIVACY.md"
    'LICENSE' = "$root\LICENSE"
    'BRANDING.md' = "$root\BRANDING.md"
}
foreach ($path in $files.Values) {
    $item = Get-Item -LiteralPath $path
    if ($item.PSIsContainer -or $item.LinkType -or $item.Length -eq 0) { throw "Invalid package input $path" }
}
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$zip = Join-Path $Destination "$name.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($key in $files.Keys) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $files[$key], "$name/$key") | Out-Null
    }
} finally { $archive.Dispose() }
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$zip.sha256", "$hash  $name.zip" + [char]10, [Text.Encoding]::ASCII)
Write-Host "Package $zip"
Write-Host "SHA256  $hash"
