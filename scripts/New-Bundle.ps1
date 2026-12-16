#Requires -Version 5.1
# Combine verified downloads and committed source only. / 仅合并校验通过的发行文件与已提交源码。
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$WindowsZip,
    [Parameter(Mandatory)][string]$AndroidApk,
    [Parameter(Mandatory)][string]$FixtureApk,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
$utf8 = [Text.UTF8Encoding]::new($false)
$name = 'PointRunner-bundle-v1.0.0.zip'
$files = [Collections.Generic.SortedDictionary[string,byte[]]]::new([StringComparer]::Ordinal)
function Get-VerifiedBytes([string]$Path, [string]$Expected) {
    $bytes = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Path).ProviderPath)
    if ((Get-Digest $bytes) -ne $Expected) { throw "Unexpected SHA-256 for $Path" }
    return ,$bytes
}
function Get-Digest([byte[]]$Bytes) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($Bytes)).Replace('-','').ToLowerInvariant() }
    finally { $sha.Dispose() }
}
function Import-Archive([IO.Stream]$Stream, [string]$Folder) {
    $zip = [IO.Compression.ZipArchive]::new($Stream, 'Read', $false, [Text.Encoding]::UTF8)
    try {
        foreach ($entry in $zip.Entries) {
            $path = $entry.FullName
            if ($path.EndsWith('/')) { continue }
            if ($path -match '(^/|[\\:]|(^|/)\.{1,2}(/|$)|(^|/)plans\.xml)') { throw "Invalid path $path" }
            if ($Folder -eq 'Source' -and $path -notmatch '(^|/)(LICENSE|\.gitignore|\.gitattributes|使用说明\.txt)$|\.(md|cs|java|xml|xaml|manifest|ico|png|ps1|py|yml)$') {
                throw "Review new source file type before packaging $path"
            }
            $inputStream = $entry.Open()
            $copy = [IO.MemoryStream]::new()
            try {
                $inputStream.CopyTo($copy)
                $files.Add("$Folder/$path", $copy.ToArray())
            } finally { $inputStream.Dispose(); $copy.Dispose() }
        }
    } finally { $zip.Dispose() }
}

$win = Get-VerifiedBytes $WindowsZip 'c17ee4860bf542fa678757639258823bb976546b18f4fcefb3ca253cc4122424'
Import-Archive ([IO.MemoryStream]::new($win)) 'Windows'
$files.Add('Android/PointRunner-android-v0.1.0.apk', (Get-VerifiedBytes $AndroidApk 'e6bad6e2a31d52a733300ab390afc1dc3064fc525331cf58470b3e055bcc96a5'))
$files.Add('Android/Fixture.apk', (Get-VerifiedBytes $FixtureApk '462a6896c11e92a84748c46280fb90d496fd75683c3cf9f0751cdb1507e55da6'))

$revision = git -C $root rev-parse --verify HEAD
if ($LASTEXITCODE -or $revision -notmatch '^[a-f0-9]{40}$') { throw 'A Git checkout is required.' }
$source = [IO.Path]::GetTempFileName()
try {
    git -C $root archive --format=zip "--output=$source" $revision
    if ($LASTEXITCODE) { throw 'Source export failed.' }
    Import-Archive ([IO.File]::OpenRead($source)) 'Source'
} finally { Remove-Item -LiteralPath $source -Force }
foreach ($key in 'Windows/PointRunner.exe','Source/docs/BUNDLE.md','Source/LICENSE',
    'Source/android/demo/Start-Demo.ps1','Source/.github/workflows/windows.yml') {
    if (!$files.ContainsKey($key)) { throw "Missing $key in the source or release. Check HEAD." }
}
$files.Add('README.md', $files['Source/docs/BUNDLE.md'])
$files.Add('LICENSE', $files['Source/LICENSE'])
$files.Add('REVISION.txt', $utf8.GetBytes($revision + [char]10))
$lines = foreach ($key in $files.Keys) { (Get-Digest $files[$key]) + '  ' + $key }
$files.Add('SHA256SUMS.txt', $utf8.GetBytes(($lines -join [char]10) + [char]10))

$dir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if (Test-Path -LiteralPath $dir) { throw 'Choose a new output directory.' }
[void][IO.Directory]::CreateDirectory($dir)
$dest = Join-Path $dir $name
$archive = [IO.Compression.ZipFile]::Open($dest, 'Create', [Text.Encoding]::UTF8)
try {
    foreach ($key in $files.Keys) {
        $entry = $archive.CreateEntry("PointRunner/$key")
        $entry.LastWriteTime = [DateTimeOffset]::new(2026,12,16,0,0,0,[TimeSpan]::Zero)
        $stream = $entry.Open()
        try { $stream.Write($files[$key], 0, $files[$key].Length) } finally { $stream.Dispose() }
    }
} finally { $archive.Dispose() }
$digest = (Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dir 'SHA256SUMS.txt'), "$digest  $name" + [char]10, $utf8)
Write-Host "$($files.Count) files / $digest  $name"
