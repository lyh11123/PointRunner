#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('App', 'EngineTests', 'PlanTests', 'HotkeyTests', 'WindowTests', 'WeixinLayersTests', 'Smoke', 'BoundSmoke')]
    [string]$Target = 'App'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "Missing .NET Framework C# compiler at $compiler. See docs\BUILD.md."
}

$options = @(
    '/nologo', '/noconfig', '/langversion:5', '/codepage:65001', '/platform:anycpu', '/optimize+'
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Xml.dll'
    '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
)
$sources = @('src\Engine.cs')

if ($Target -in 'App', 'PlanTests', 'Smoke', 'BoundSmoke') {
    $sources += 'src\Plans.cs'
}
if ($Target -in 'App', 'HotkeyTests', 'Smoke', 'BoundSmoke') {
    $sources += 'src\Hotkeys.cs'
}
if ($Target -notin 'EngineTests', 'PlanTests', 'HotkeyTests') {
    $options += '/win32manifest:src\app.manifest'
    $sources += 'src\WindowTarget.cs'
}
if ($Target -in 'App', 'Smoke', 'BoundSmoke') {
    $options += @(
        '/r:System.Xaml.dll', "/r:$framework\WPF\WindowsBase.dll"
        "/r:$framework\WPF\PresentationCore.dll", "/r:$framework\WPF\PresentationFramework.dll"
        '/resource:src\Window.xaml,Main.xaml'
    )
    $sources += 'src\Main.cs', 'src\BindingUI.cs', 'src\RunFeedback.cs', 'src\Tasks.cs'
    $sources += 'src\ShortcutUI.cs', 'src\LoopDialog.cs'
}

if ($Target -eq 'App') {
    $output = 'bin\PointRunner.exe'
    $options += '/target:winexe', '/win32icon:src\Pointer.ico'
    $sources += 'src\AssemblyInfo.cs'
} else {
    $output = "bin\test\$Target.exe"
    $entry = if ($Target -eq 'EngineTests') { 'PointRunner.Tests.EngineTests' } else { $Target }
    $options += '/target:exe', "/main:$entry"
    $sources += "test\$Target.cs"
}

Push-Location -LiteralPath $root
try {
    $folder = Split-Path -Parent (Join-Path $root $output)
    [void][System.IO.Directory]::CreateDirectory($folder)
    & $compiler @options "/out:$output" @sources
    if ($LASTEXITCODE -ne 0) { throw "Failed to build $Target (csc exit code $LASTEXITCODE)." }
    Write-Host "Built $output"
} finally {
    Pop-Location
}
