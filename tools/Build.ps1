[CmdletBinding()]
param([switch]$OfficialBranding)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not [Environment]::Is64BitOperatingSystem -or [Environment]::OSVersion.Platform -ne [System.PlatformID]::Win32NT) {
    throw 'Use an x64 Windows development machine.'
}
$inputs = Join-Path $root 'Source'
$build = Join-Path $root $(if ($OfficialBranding) { 'out\official-build' } else { 'out\build' })
$bin = Join-Path $root 'out\bin'
foreach ($dir in @($build,$bin)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
$script = Get-Content -LiteralPath "$inputs\compile.ps1" -Raw -Encoding UTF8
$names = @([regex]::Matches($script, "'([A-Za-z0-9]+\.cs)'") | ForEach-Object { $_.Groups[1].Value })
if (-not $names -or $names -notcontains 'Main.cs') { throw 'Missing compiler inputs' }
foreach ($name in ($names + @('app.manifest','Languages.txt','compile.ps1'))) {
    Copy-Item -LiteralPath (Join-Path $inputs $name) -Destination $build -Force
}
Push-Location
try {
    $assets = if ($OfficialBranding) { Join-Path $root 'Branding' } else { '' }
    & "$build\compile.ps1" -BrandingDirectory $assets
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path "$build\QingmuDesk.exe")) { throw 'Compilation failed' }
} finally { Pop-Location }
Copy-Item -LiteralPath "$build\QingmuDesk.exe" -Destination $bin -Force
Write-Host "Built $bin\QingmuDesk.exe"
