#Requires -Version 5.1
<#
.SYNOPSIS
Stage the Windows ZIP, the original signed Android preview and their checksums.
.EXAMPLE
.\scripts\New-Release.ps1 -AndroidApk .\PointRunner-android-v0.1.0.apk -OutDir .\dist\v1.2.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$AndroidApk,
    [Parameter(Mandatory)][string]$OutDir
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
$androidName = 'PointRunner-android-v0.1.0.apk'
$androidHash = 'e6bad6e2a31d52a733300ab390afc1dc3064fc525331cf58470b3e055bcc96a5'

function Confirm-EmptyDestination {
    if (!(Test-Path -LiteralPath $out)) { return }
    $dir = Get-Item -Force -LiteralPath $out
    if (!$dir.PSIsContainer -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        [IO.Directory]::GetFileSystemEntries($out).Length) {
        throw 'Use an empty, ordinary output directory. Existing files will not be replaced.'
    }
}

Confirm-EmptyDestination
$sourceApk = (Get-Item -LiteralPath $AndroidApk -Force).FullName
if ((Get-FileHash -LiteralPath $sourceApk -Algorithm SHA256).Hash -ne $androidHash) {
    throw "Expected the original signed $androidName. See android/README.md."
}

# Build and check the ZIP before touching the release folder.
& "$PSScriptRoot\Package.ps1"
$bin = Join-Path $root 'bin'
$version = (Get-Item -LiteralPath (Join-Path $bin 'PointRunner.exe')).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$' -or [version]$version -lt [version]'1.2.0') {
    throw "Expected a Windows stable release starting at 1.2.0, got $version"
}
$windowsName = "PointRunner-v$version-windows.zip"
$zip = Join-Path $out $windowsName
$apk = Join-Path $out $androidName
Confirm-EmptyDestination
[void][IO.Directory]::CreateDirectory($out)
[IO.File]::Copy((Join-Path $bin $windowsName), $zip, $false)
[IO.File]::Copy($sourceApk, $apk, $false)

# Check the copies. Publish the manifest last and never overwrite an existing file.
& "$PSScriptRoot\Test-Package.ps1" -ZipPath $zip
if ((Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash -ne $androidHash) {
    throw 'The staged Android APK does not match the original release.'
}
$windowsHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$lines = "$windowsHash  $windowsName", "$androidHash  $androidName"
$manifest = Join-Path $out 'SHA256SUMS.txt'
$stream = [IO.File]::Open($manifest, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try {
    $bytes = [Text.Encoding]::ASCII.GetBytes(($lines -join [char]10) + [char]10)
    $stream.Write($bytes, 0, $bytes.Length)
} finally { $stream.Dispose() }
if ([IO.Directory]::GetFileSystemEntries($out).Length -ne 3) {
    throw 'Unexpected files in the release folder. Do not upload it.'
}
Write-Host "PASS Windows $version and Android 0.1.0 preview staged in $out"
