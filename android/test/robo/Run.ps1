#Requires -Version 5.1
# Android 15 JVM smoke tests / Android 15 本地 JVM 冒烟测试
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Kit,
    [switch]$Offline
)
$ErrorActionPreference = 'Stop'
$Kit = (Resolve-Path -LiteralPath $Kit).Path
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
$work = Join-Path $Kit 'robo-wip'
$lib = Join-Path $work 'lib'
$classes = Join-Path $work 'classes'
$android = Join-Path $Kit 'android-all-15-robolectric-12650502.jar'
$maven = Join-Path $Kit 'apache-maven-3.9.11\bin\mvn.cmd'
[void][IO.Directory]::CreateDirectory($classes)
$oldJava, $oldOpts, $oldTmp, $oldTemp = $env:JAVA_HOME, $env:MAVEN_OPTS, $env:TMP, $env:TEMP
Push-Location -LiteralPath $work
try {
    $env:JAVA_HOME = Join-Path $Kit 'jdk'
    $env:TEMP = $env:TMP = $work
    $env:MAVEN_OPTS = "-Duser.home=`"$work`" -Djava.io.tmpdir=`"$work`" -Dfile.encoding=UTF-8"
    $options = @('-C','-B','-ntp','-q')
    if ($Offline) { $options += '-o' }
    & $maven @options -f "$PSScriptRoot\pom.xml" "-Dmaven.repo.local=$work\m2" `
        "-DoutputDirectory=$lib" "-Dmdep.markersDirectory=$work\markers" `
        org.apache.maven.plugins:maven-dependency-plugin:3.8.1:copy-dependencies
    if ($LASTEXITCODE) { throw 'Maven dependency resolution failed' }

    # Extract the AndroidX bytecode / 提取 AndroidX 字节码
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach ($aar in Get-ChildItem -LiteralPath $lib -Filter '*.aar') {
        $archive = [IO.Compression.ZipFile]::OpenRead($aar.FullName)
        try {
            [IO.Compression.ZipFileExtensions]::ExtractToFile(
                $archive.GetEntry('classes.jar'), (Join-Path $lib ($aar.BaseName + '.jar')), $true)
        } finally { $archive.Dispose() }
    }

    $sources = Get-ChildItem -LiteralPath "$project\app\src\main\java","$project\test\target\java",$PSScriptRoot `
        -Filter '*.java' -Recurse -File | Select-Object -ExpandProperty FullName
    & "$env:JAVA_HOME\bin\javac.exe" '-J-Duser.language=en' --release 8 -encoding UTF-8 -proc:none `
        -classpath "$android;$lib\*" -d $classes @sources
    if ($LASTEXITCODE) { throw 'Java compilation failed' }

    & "$env:JAVA_HOME\bin\java.exe" "-Duser.home=$work" "-Djava.io.tmpdir=$work" '-Dfile.encoding=UTF-8' `
        '-Drobolectric.offline=true' '-Drobolectric.usePreinstrumentedJars=false' `
        "-Drobolectric.dependency.dir=$Kit" -classpath "$classes;$android;$lib\*" `
        org.junit.runner.JUnitCore io.github.lyh11123.smoke.ActivitySmokeTest
    if ($LASTEXITCODE) { throw 'Activity smoke test failed' }
} finally {
    Pop-Location
    $env:JAVA_HOME, $env:MAVEN_OPTS, $env:TMP, $env:TEMP = $oldJava, $oldOpts, $oldTmp, $oldTemp
}
