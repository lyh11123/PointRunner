#Requires -Version 5.1
<#
.SYNOPSIS
Run Android tests and verify both APKs with disposable, independent keys.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Tools, [switch]$Offline)
$ErrorActionPreference = 'Stop'

$previousPassword = $env:POINTRUNNER_STORE_PASS
try {
    $env:POINTRUNNER_STORE_PASS = $null
    & "$PSScriptRoot\Prepare-Tools.ps1" -Tools $Tools -Offline:$Offline
    $jdk = Join-Path (Resolve-Path -LiteralPath $Tools).ProviderPath 'jdk'
    & "$PSScriptRoot\Test.ps1" -Jdk $jdk
    & "$PSScriptRoot\test\robo\Run.ps1" -Kit $Tools -Offline:$Offline

    # Keep the keystores and APKs outside both the checkout and the tools cache.
    $temp = (Get-Item -LiteralPath ([IO.Path]::GetTempPath())).FullName
    $name = 'PointRunner-verify-' + [guid]::NewGuid().ToString('N')
    $out = New-Item -Path (Join-Path $temp $name) -ItemType Directory
    try {
        foreach ($target in 'App','Fixture') {
            Write-Host "Building and verifying $target"
            $store = Join-Path $out.FullName "$target.p12"
            $bytes = New-Object byte[] 32
            $random = [Security.Cryptography.RandomNumberGenerator]::Create()
            try {
                $random.GetBytes($bytes)
                $env:POINTRUNNER_STORE_PASS = [Convert]::ToBase64String($bytes)
                & "$jdk\bin\keytool.exe" '-J-Duser.language=en' -genkeypair -alias pointrunner -keystore $store `
                    -storetype PKCS12 -keyalg RSA -keysize 3072 -validity 1 `
                    -dname "CN=PointRunner CI $target" -storepass:env POINTRUNNER_STORE_PASS
                if ($LASTEXITCODE) { throw "Cannot generate temporary key for $target" }
                & "$PSScriptRoot\Build.ps1" -Tools $Tools -Target $target -Store $store -OutDir $out.FullName
            } finally {
                $env:POINTRUNNER_STORE_PASS = $null
                $random.Dispose()
            }
        }
    } finally {
        if ($out.FullName -eq (Join-Path $temp $name)) {
            Remove-Item -LiteralPath $out.FullName -Recurse -Force
        }
    }
} finally {
    $env:POINTRUNNER_STORE_PASS = $previousPassword
}
