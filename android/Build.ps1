#Requires -Version 5.1
<#
.SYNOPSIS
Build and verify an Android APK using local tools, without Gradle or an SDK install.
.DESCRIPTION
Tools must contain jdk/ (JDK 17), aapt2.exe (8.9.2-12782657), and the three
versioned JARs listed below. Supply a PKCS12 keystore with alias pointrunner.
Set POINTRUNNER_STORE_PASS for this process using the store and key password.
Use a separate test key for the Fixture.
.EXAMPLE
.\Build.ps1 -Tools C:\android-tools -Target Fixture -Store C:\keys\fixture.p12
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Tools,
    [ValidateSet('Fixture','App')][string]$Target = 'App',
    [Parameter(Mandatory)][string]$Store,
    [string]$OutDir = (Join-Path $PSScriptRoot 'build')
)
$ErrorActionPreference = 'Stop'

function Invoke-BuildStep([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$(Split-Path -Leaf $Program) exited with code $LASTEXITCODE"
    }
}

if (!$env:POINTRUNNER_STORE_PASS) { throw 'Set POINTRUNNER_STORE_PASS for signing.' }
$Tools = (Resolve-Path -LiteralPath $Tools).ProviderPath
$Store = (Resolve-Path -LiteralPath $Store).ProviderPath
$OutDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
$aapt = Join-Path $Tools 'aapt2.exe'
$java = Join-Path $Tools 'jdk\bin\java.exe'
$javac = Join-Path $Tools 'jdk\bin\javac.exe'
$jar = Join-Path $Tools 'jdk\bin\jar.exe'
$android = Join-Path $Tools 'android-all-15-robolectric-12650502.jar'
$r8 = Join-Path $Tools 'r8-8.9.35.jar'
$apksig = Join-Path $Tools 'apksig-8.9.2.jar'
$signer = Join-Path $PSScriptRoot 'tools\SignApk.java'
if ($Target -eq 'Fixture') {
    $source = Join-Path $PSScriptRoot 'test\target'
    $name = 'Fixture.apk'
} else {
    $source = Join-Path $PSScriptRoot 'app\src\main'
    $name = 'PointRunner.apk'
}
$manifest = Join-Path $source 'AndroidManifest.xml'
$res = Join-Path $source 'res'
foreach ($file in @($aapt,$java,$javac,$jar,$android,$r8,$apksig,$signer,$manifest,$Store)) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing file: $file" }
}
$sources = @(Get-ChildItem -LiteralPath (Join-Path $source 'java') -Recurse -File -Filter '*.java' |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)
if (!$sources.Count) { throw "No Java sources under $source" }

# Keep each invocation separate so old classes or unrelated tests cannot enter an APK.
$out = [IO.Directory]::CreateDirectory($OutDir).FullName
$work = [IO.Directory]::CreateDirectory((Join-Path $out ('.apk-' + [guid]::NewGuid().ToString('N')))).FullName
$classes = Join-Path $work 'classes'
$classJar = Join-Path $work 'classes.jar'
$unsigned = Join-Path $work 'unsigned.apk'
$signed = Join-Path $work 'signed.apk'
$result = Join-Path $out $name
$password = $env:POINTRUNNER_STORE_PASS
try {
    $env:POINTRUNNER_STORE_PASS = $null
    $link = @('link','-I',$android,'--manifest',$manifest,'-o',$unsigned,
        '--min-sdk-version','26','--target-sdk-version','35')
    if ($Target -eq 'Fixture') { $link += @('--version-code','1','--version-name','1.0.0') }
    if (Test-Path -LiteralPath $res -PathType Container) {
        $resources = Join-Path $work 'resources.zip'
        Invoke-BuildStep $aapt @('compile','--dir',$res,'-o',$resources)
        $link += $resources
    }
    Invoke-BuildStep $aapt $link
    Invoke-BuildStep $javac (@('-encoding','UTF-8','--release','8','-proc:none',
        '-classpath',$android,'-d',$classes) + $sources)
    Invoke-BuildStep $jar @('--create','--no-manifest','--file',$classJar,'-C',$classes,'.')
    Invoke-BuildStep $java @('-cp',$r8,'com.android.tools.r8.D8','--release','--min-api','26',
        '--lib',$android,'--output',$work,$classJar)
    $dexArgs = @()
    foreach ($dex in (Get-ChildItem -LiteralPath $work -Filter 'classes*.dex' -File | Sort-Object Name)) {
        $dexArgs += @('-C',$work,$dex.Name)
    }
    if (!$dexArgs.Count) { throw 'D8 produced no dex files.' }
    Invoke-BuildStep $jar (@('-J-Duser.timezone=UTC','--update','--file',$unsigned,
        '--date=2000-01-01T00:00:00Z') + $dexArgs)
    $env:POINTRUNNER_STORE_PASS = $password
    Invoke-BuildStep $java @('-cp',$apksig,$signer,$Store,$unsigned,$signed)
    [IO.File]::Copy($signed,$result,$true)
    Write-Output $result
} finally {
    $env:POINTRUNNER_STORE_PASS = $password
    $workDir = Get-Item -LiteralPath $work -Force
    if ($workDir.Parent.FullName -eq (Get-Item -LiteralPath $out).FullName -and
        $workDir.Name -match '^\.apk-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $workDir.FullName -Recurse -Force
    }
}
