#Requires -Version 5.1
[CmdletBinding()]
param([string]$Jdk=$env:JAVA_HOME)
$ErrorActionPreference='Stop'
if(!$Jdk){throw 'Set JAVA_HOME or use -Jdk with a full JDK 17 path.'}
$javac=Join-Path $Jdk 'bin\javac.exe'
$java=Join-Path $Jdk 'bin\java.exe'
if(!(Test-Path -LiteralPath $javac) -or !(Test-Path -LiteralPath $java)){throw 'Missing JDK executables'}
Push-Location -LiteralPath $PSScriptRoot
try {
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'build'))
    $dir='.\app\src\main\java\io\github\lyh11123\pointrunner'
    & $javac -encoding UTF-8 --release 8 -d build "$dir\TapSequence.java" "$dir\Session.java" '.\test\TapSequenceTest.java' '.\test\SessionTest.java'
    if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
    foreach ($suite in 'TapSequenceTest','SessionTest') {
        & $java -cp build "io.github.lyh11123.pointrunner.$suite"
        if($LASTEXITCODE -ne 0){throw "$suite failed"}
    }
} finally { Pop-Location }
