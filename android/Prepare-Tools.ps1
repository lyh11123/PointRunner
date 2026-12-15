#Requires -Version 5.1
<#
.SYNOPSIS
Prepare a private Windows x64 build directory. Existing files are verified, never replaced.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Tools, [switch]$Offline)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$path = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Tools)
$root = [IO.Directory]::CreateDirectory($path).FullName

function Confirm-ArtifactHash([string]$File, [string]$Expected) {
    if (!(Test-Path -LiteralPath $File -PathType Leaf) -or
        (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $Expected) {
        throw "Missing file or SHA-256 mismatch at $File. Choose a clean -Tools directory."
    }
}

function Get-PinnedArtifact([string]$Url, [string]$Hash, [string]$Name = ($Url.Split('/')[-1])) {
    $file = Join-Path $root $Name
    if (!(Test-Path -LiteralPath $file)) {
        if ($Offline) { throw "Offline cache is missing $Name" }
        Write-Host "Fetching $Name"
        $temp = Join-Path $root ([guid]::NewGuid().ToString('N') + '.part')
        $client = New-Object System.Net.WebClient
        try {
            $client.Headers['User-Agent'] = 'PointRunner-Prepare-Tools'
            $client.DownloadFile($Url, $temp)
            Confirm-ArtifactHash $temp $Hash
            [IO.File]::Move($temp, $file)
        } finally {
            $client.Dispose()
            if (Test-Path -LiteralPath $temp -PathType Leaf) { Remove-Item -LiteralPath $temp }
        }
    } else {
        Confirm-ArtifactHash $file $Hash
    }
    Write-Host "Verified $Name"
}

$central = 'https://repo.maven.apache.org/maven2'
$google = 'https://dl.google.com/dl/android/maven2/com/android/tools'
$temurin = 'https://github.com/adoptium/temurin17-binaries/releases/download/jdk-17.0.21.1%2B2'
$aaptJar = 'aapt2-8.9.2-12782657-windows.jar'
$maven = 'apache-maven-3.9.11'
Get-PinnedArtifact "$temurin/OpenJDK17U-jdk_x64_windows_hotspot_17.0.21.1_2.zip" `
    'EAFBA0944F777ABDC74D5AAD16049C9B5A1275B6CE99E2939BA9F7F3E6F08C87' 'jdk.zip'
Get-PinnedArtifact "$central/org/robolectric/android-all/15-robolectric-12650502/android-all-15-robolectric-12650502.jar" `
    '6C0670454F6FCEE9F1B17AA393E81D71BF26E7E6AE7C5777ED3924B062191D5B'
Get-PinnedArtifact "$google/build/aapt2/8.9.2-12782657/$aaptJar" `
    'A1C812CC3100EF5AE90D46C12B2B8288133691AB63C5EC7B0F9A5DA23B26549E'
Get-PinnedArtifact "$google/r8/8.9.35/r8-8.9.35.jar" `
    '204B2FC2B0F4E888DC0EF748B58090DEF1BF4185068D36ABBB94841DBC7107A8'
Get-PinnedArtifact "$google/build/apksig/8.9.2/apksig-8.9.2.jar" `
    'C070ED1394629D74641AA0906F60B2FFA1EE77E6366A1F93437F59717B1AEB89'
Get-PinnedArtifact "$central/org/apache/maven/apache-maven/3.9.11/$maven-bin.zip" `
    '0D7125E8C91097B36EDB990EA5934E6C68B4440EEF4EA96510A0F6815E7EEADB'

# The pinned ZIPs each contain one versioned top-level directory.
$jdkDir = Join-Path $root 'jdk'
$jdkVersion = Join-Path $root 'jdk-17.0.21.1+2'
if (!(Test-Path -LiteralPath $jdkDir)) {
    if (Test-Path -LiteralPath $jdkVersion) { throw "Directory already exists: $jdkVersion" }
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $root 'jdk.zip'), $root)
    Rename-Item -LiteralPath $jdkVersion -NewName 'jdk'
}
if (!(Test-Path -LiteralPath (Join-Path $root $maven))) {
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $root "$maven-bin.zip"), $root)
}
$aapt = Join-Path $root 'aapt2.exe'
if (!(Test-Path -LiteralPath $aapt)) {
    $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $root $aaptJar))
    try {
        [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry('aapt2.exe'), $aapt)
    } finally { $archive.Dispose() }
}
Confirm-ArtifactHash $aapt 'EAC70EC5367C823A96432A1AFB9F4F2BCF077148D957ED96935A5B338A1B0392'
Confirm-ArtifactHash (Join-Path $root "$maven\bin\mvn.cmd") 'F89D866139ADD674690BBA0702A0CC4F9769276362C4DA01F96267AB85F6487E'
Confirm-ArtifactHash (Join-Path $jdkDir 'bin\java.exe') '5FB34863F076D9478F4B0E0C0501296323D07DCA7F3181C579A95FEA1F8408E6'
Confirm-ArtifactHash (Join-Path $jdkDir 'bin\javac.exe') 'F3BAF6A44F6E30F7D7A66A14804DF6A646704A2B2D1543EEC514CF6AC6A8ABCC'
Confirm-ArtifactHash (Join-Path $jdkDir 'bin\jar.exe') '7CBBABF2B0C072950C5A9644308E5A01259B518DBE4248F0D9735F46BD143F80'
Confirm-ArtifactHash (Join-Path $jdkDir 'bin\keytool.exe') '272478F5BA7FD3AC272ECE6A6140D5FFA1A564E8F057D0CB8A9D207A9467EC59'
Write-Output "Tools ready in $root"
