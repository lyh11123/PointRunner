#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$IsoPath,
    [Parameter(Mandatory)][string]$QemuPath,
    [string]$AppApk,
    [string]$FixtureApk,
    [switch]$PrepareOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-DemoFile([string]$Path, [string]$Label) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Missing $Label file: $Path"
    }
    $file = Get-Item -LiteralPath $Path
    if ($file -isnot [IO.FileInfo] -or $file.Length -eq 0) {
        throw "Expected a non-empty $Label file: $Path"
    }
    return $file
}

# Windows PowerShell 5.1 sets PSScriptRoot after parameter binding with -File.
$android = [IO.Path]::GetFullPath("$PSScriptRoot\..\..\..\Android")
if (!$AppApk) { $AppApk = Join-Path $android 'PointRunner-android-v0.1.0.apk' }
if (!$FixtureApk) { $FixtureApk = Join-Path $android 'Fixture.apk' }

$iso = Get-DemoFile $IsoPath 'Android-x86 ISO'
$qemu = Get-DemoFile $QemuPath 'qemu-system-x86_64.exe'
$share = Join-Path $qemu.DirectoryName 'share'
$null = Get-DemoFile (Join-Path $share 'bios-256k.bin') 'QEMU firmware'
$tar = Get-DemoFile "$env:SystemRoot\System32\tar.exe" 'Windows tar'
$app = Get-DemoFile $AppApk 'PointRunner APK (-AppApk)'
$fixture = Get-DemoFile $FixtureApk 'fixture APK (-FixtureApk)'

$isoHash = 'f7eb8fc56f29ad5432335dc054183acf086c539f3990f0b6e9ff58bd6df4604e'
$appHash = 'e6bad6e2a31d52a733300ab390afc1dc3064fc525331cf58470b3e055bcc96a5'
if ((Get-FileHash -LiteralPath $iso.FullName -Algorithm SHA256).Hash -ne $isoHash) {
    throw "Use android-x86_64-9.0-r2.iso with SHA-256 $isoHash."
}

$temp = (Get-Item -LiteralPath ([IO.Path]::GetTempPath())).FullName
$session = Join-Path $temp ('PointRunner-' + [guid]::NewGuid().ToString('N'))
$work = (New-Item -ItemType Directory -Path $session).FullName
try {
    # Only this newly created subdirectory is mapped to the read-only USB drive.
    $apps = Join-Path $work 'apps'
    [void][IO.Directory]::CreateDirectory($apps)
    $appCopy = Join-Path $apps 'PointRunner.apk'
    $fixtureCopy = Join-Path $apps 'Fixture.apk'
    [IO.File]::Copy($app.FullName, $appCopy)
    [IO.File]::Copy($fixture.FullName, $fixtureCopy)
    if ((Get-FileHash -LiteralPath $appCopy -Algorithm SHA256).Hash -ne $appHash) {
        throw "Use the published PointRunner-android-v0.1.0.apk with SHA-256 $appHash."
    }

    # The fixture may be locally built and signed. Check structure only.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $apk = [IO.Compression.ZipFile]::OpenRead($fixtureCopy)
    try {
        if (!$apk.GetEntry('AndroidManifest.xml') -or !$apk.GetEntry('classes.dex')) {
            throw 'Fixture.apk must contain AndroidManifest.xml and classes.dex.'
        }
    } finally {
        $apk.Dispose()
    }

    & $tar.FullName -xf $iso.FullName -C $work kernel initrd.img
    if ($LASTEXITCODE -ne 0) { throw "Windows tar failed with exit code $LASTEXITCODE." }
    $null = Get-DemoFile (Join-Path $work 'kernel') 'Android kernel'
    $null = Get-DemoFile (Join-Path $work 'initrd.img') 'Android initrd'

    $qemuArgs = @(
        '-L', ('"{0}"' -f $share)
        '-machine', 'pc,accel=whpx', '-m', '3072', '-smp', '2'
        '-vga', 'std', '-usb', '-device', 'usb-tablet'
        '-kernel', 'kernel', '-initrd', 'initrd.img'
        '-append', '"root=/dev/ram0 quiet SETUPWIZARD=0 SRC= DATA="'
        '-cdrom', ('"{0}"' -f $iso.FullName), '-nic', 'none'
        '-drive', 'if=none,id=usbapps,format=raw,readonly=on,file=fat:apps'
        '-device', 'usb-storage,drive=usbapps', '-no-reboot'
        '-display', 'sdl,gl=off', '-name', '"PointRunner - Android 9 Live"'
    )
    Write-Verbose ($qemuArgs -join ' ')
    if ($PrepareOnly) {
        Write-Output 'Demo prepared successfully. QEMU was not started.'
        return
    }

    $vm = Start-Process -FilePath $qemu.FullName -ArgumentList $qemuArgs -WorkingDirectory $work -PassThru -Wait
    if ($vm.ExitCode -ne 0) {
        throw "QEMU exited with code $($vm.ExitCode). Check WHPX and SDL support."
    }
} finally {
    if ($work -eq $session) {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
