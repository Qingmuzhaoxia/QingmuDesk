[CmdletBinding()]
param([string]$Executable, [switch]$Extended)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Executable) { $Executable = "$root\out\bin\QingmuDesk.exe" }
$run = Join-Path $root ('out\t-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $run | Out-Null
Copy-Item -LiteralPath $Executable -Destination "$run\QingmuDesk.exe"
# The thumbnail and Explorer menu tests need a PNG. Reuse a demo screenshot.
Copy-Item -LiteralPath "$root\docs\images\studio.png" -Destination "$run\Frost.png"
$tests = @('', '--language', '--motion')
if ($Extended) {
    & python "$PSScriptRoot\fixture.py" "$run\sample-library.db"
    if ($LASTEXITCODE -ne 0) { throw 'Failed to create the synthetic test library' }
    $tests += @('--lyrics','--transport','--menu')
}
Write-Host "Test folder $run"
foreach ($test in $tests) {
    $arguments = @('--test')
    if ($test) { $arguments += $test }
    $log = Join-Path $run 'check.txt'
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $process = Start-Process -FilePath "$run\QingmuDesk.exe" -WorkingDirectory $run -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(60000)) { $process.Kill(); throw "Timeout $test" }
    $line = Get-Content -LiteralPath $log -Raw -Encoding UTF8
    if ($process.ExitCode -ne 0 -or $line -notmatch '\sPASS ') { throw "Failed $test $line" }
    Copy-Item -LiteralPath $log -Destination (Join-Path $run ('check-' + ($arguments -join '') + '.txt'))
    Write-Host "PASS $arguments"
}
