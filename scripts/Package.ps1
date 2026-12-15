#Requires -Version 5.1
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $root 'src\Build.ps1')
& (Join-Path $root 'scripts\Test.ps1')

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$bin = Join-Path $root 'bin'
$exe = Join-Path $bin 'PointRunner.exe'
$version = (Get-Item -LiteralPath $exe).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid release version' }
$name = "PointRunner-v$version-windows.zip"
$dest = Join-Path $bin $name
$sourceRoot = "https://github.com/lyh11123/PointRunner/blob/v$version/"
$utf8 = [Text.UTF8Encoding]::new($false)
# Explicit list. Never recurse over an installation or the test/ output folder.
# 明确列出发布文件，避免将本地方案或测试文件放入压缩包。
$entries = @('PointRunner.exe', '使用说明.txt', 'LICENSE', 'LICENSE.zh-CN.md',
             'THIRD_PARTY_NOTICES.md', 'README.md', 'README.en.md', 'CHANGELOG.md', 'CONTRIBUTING.md')
$buffer = [IO.MemoryStream]::new()
$zip = [IO.Compression.ZipArchive]::new($buffer, [IO.Compression.ZipArchiveMode]::Create, $true, [Text.Encoding]::UTF8)
try {
    foreach ($entry in $entries) {
        $path = if ($entry -eq 'PointRunner.exe') { $exe } else { Join-Path $root $entry }
        if ($entry -like '*.md') {
            # Source files stay on GitHub. Link to this tag, not the moving default branch.
            $body = [IO.File]::ReadAllText($path)
            $body = [regex]::Replace($body, '\]\(((?:src|test|docs|scripts|android|\.github)/[^)]+)\)', ('](' + $sourceRoot + '$1)'))
            $body = $body.Replace('![','[')
            # Android documentation first shipped under the Android preview tag.
            $mobile = 'https://github.com/lyh11123/PointRunner/blob/android-v0.1.0/android/'
            $body = $body.Replace(($sourceRoot + 'android/'), $mobile)
            $body = [regex]::Replace($body, '<img alt="([^"]+)" src="android/([^"]+)"[^>]*>', ('[$1](' + $mobile + '$2)'))
            if ($body.Contains('blob/v1.0.0/android/')) { throw 'Android references require a mobile tag' }
            $stream = $zip.CreateEntry($entry).Open()
            try { $bytes = $utf8.GetBytes($body); $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() }
        } else {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $path, $entry)
        }
    }
} finally { $zip.Dispose() }
$buffer.Position = 0
$check = [IO.Compression.ZipArchive]::new($buffer, [IO.Compression.ZipArchiveMode]::Read, $true)
try {
    if ($check.Entries.Count -ne $entries.Count) { throw 'Unexpected archive contents' }
    foreach ($entry in $entries) {
        $item = $check.GetEntry($entry)
        if (!$item -or $item.Length -eq 0) { throw "Empty or missing item $entry" }
    }
} finally { $check.Dispose() }
try { [IO.File]::WriteAllBytes($dest, $buffer.ToArray()) } finally { $buffer.Dispose() }
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $dest).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $bin 'SHA256SUMS.txt'), "$hash  $name" + [char]10, $utf8)
Write-Host "$dest  $hash"
