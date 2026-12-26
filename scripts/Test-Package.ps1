#Requires -Version 5.1
# Checks a local Windows package without launching the app. / 检查本地 Windows 压缩包，不启动程序。
[CmdletBinding()]
param([Parameter(Mandatory)][string]$ZipPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $ZipPath).ProviderPath)
try {
    # Exact names and counts also exclude duplicate entries, user preferences and backups.
    $allowed = @('PointRunner.exe', '使用说明.txt', 'LICENSE', 'LICENSE.zh-CN.md',
                 'THIRD_PARTY_NOTICES.md', 'README.md', 'README.en.md', 'CHANGELOG.md', 'CONTRIBUTING.md')
    foreach ($item in $zip.Entries) {
        if ($allowed -cnotcontains $item.FullName) { throw "Unexpected file $($item.FullName)" }
        if ($item.Length -eq 0) { throw "Empty file $($item.FullName)" }
    }
    foreach ($required in $allowed) {
        if (!$zip.GetEntry($required)) { throw "Missing $required" }
    }
    if ($zip.Entries.Count -ne $allowed.Count) { throw 'Duplicate package entry' }
    $appStream = $zip.GetEntry('PointRunner.exe').Open()
    try { $appHash = (Get-FileHash -InputStream $appStream).Hash } finally { $appStream.Dispose() }
    $app = Join-Path $root 'bin\PointRunner.exe'
    $product = (Get-Item -LiteralPath $app).VersionInfo.ProductVersion
    $manifest = [xml][IO.File]::ReadAllText((Join-Path $root 'src\app.manifest'))
    if ($product -notmatch '^(\d+\.\d+\.\d+)(-preview\.\d+)?$' -or
        $manifest.assembly.assemblyIdentity.version -ne ($Matches[1] + '.0')) {
        throw "Manifest and executable versions disagree ($product)"
    }
    if ((Split-Path -Leaf $ZipPath) -ne "PointRunner-v$product-windows.zip" -or (Get-FileHash -LiteralPath $app).Hash -ne $appHash) {
        throw "Expected the current Windows executable, received $product"
    }
    foreach ($entry in $zip.Entries) {
        if ($entry.Name -notlike '*.md') { continue }
        $reader = [IO.StreamReader]::new($entry.Open())
        try { $body = $reader.ReadToEnd() } finally { $reader.Dispose() }
        if ($entry.Name -in 'README.md','README.en.md' -and $product -notlike '*-preview.*') {
            $baseUrl = "https://github.com/lyh11123/PointRunner/releases/download/v$product"
            if (!$body.Contains("$baseUrl/PointRunner-v$product-windows.zip") -or
                !$body.Contains("$baseUrl/SHA256SUMS.txt")) {
                throw "Windows downloads in $entry do not match $product"
            }
            $apk = "$baseUrl/PointRunner-android-v0.1.0.apk"
            if ([version]$product -ge [version]'1.2.0' -and !$body.Contains("]($apk)")) {
                throw "Missing same-release Android download in $entry"
            }
        }
        foreach ($link in [regex]::Matches($body, '\]\(([^)]+)\)')) {
            $path = $link.Groups[1].Value.Split('#')[0]
            if (!$path) { continue }
            if ($path -match '^https://github\.com/lyh11123/PointRunner/blob/([^/]+)/(.+)$') {
                $target = $Matches[2]
                if (!(Test-Path -LiteralPath (Join-Path $root $target) -PathType Leaf)) { throw "Missing source $path" }
                if ($target -match '^(docs|android|\.github)/' -and
                    $path -match '/blob/(v1\.0\.0|bundle-v1\.0\.0|android-v0\.1\.0)/' -and $entry.Name -ne 'CHANGELOG.md') {
                    throw "Stale documentation target in $entry -> $path"
                }
            } elseif ($path -notmatch '^https://' -and !$zip.GetEntry($path)) {
                throw "Missing relative link in $entry -> $path"
            }
        }
    }
    Write-Host "PASS Windows package, bilingual guides and linked files ($($zip.Entries.Count) entries)"
} finally { $zip.Dispose() }
