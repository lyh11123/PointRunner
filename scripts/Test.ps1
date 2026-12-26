#Requires -Version 5.1
[CmdletBinding()]
param([switch]$Interactive)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root 'src\Build.ps1'
$suites = @('EngineTests', 'PlanTests', 'HotkeyTests')
if ($Interactive) {
    # BoundSmoke launches WindowTests.exe as its isolated target window.
    $suites += 'WindowTests', 'WeixinLayersTests', 'Smoke', 'BoundSmoke'
}

foreach ($suite in $suites) {
    & $build -Target $suite
}

# The tests resolve their private XML files, images and helpers under .\test.
Push-Location -LiteralPath (Join-Path $root 'bin')
try {
    foreach ($suite in $suites) {
        Write-Host "Running $suite"
        & ".\test\$suite.exe"
        if ($LASTEXITCODE -ne 0) { throw "$suite failed (exit code $LASTEXITCODE)." }
    }
    Write-Host "Passed $($suites.Count) test suites."
} finally {
    Pop-Location
}
