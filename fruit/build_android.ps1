<#
.SYNOPSIS
    Automated Unity 6 build & test runner for Fruit Slash (Android APK + AAB).
.DESCRIPTION
    Requires an active Unity 6 (6000.6.11f1) license activated via Unity Hub.
    1. Runs EditMode automated NUnit tests.
    2. Bakes all ScriptableObject assets and gameplay prefabs.
    3. Builds Builds\Android\FruitSlash.apk (IL2CPP ARM64) and Builds\Android\FruitSlash.aab.
#>
param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$ProjectPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$LogDir = Join-Path $ProjectPath "Logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

if (-not (Test-Path $UnityPath)) {
    throw "Unity 6 executable not found at: $UnityPath"
}

if (-not $SkipTests) {
    Write-Host "[1/3] Running Unity EditMode automated tests..." -ForegroundColor Cyan
    $testLog = Join-Path $LogDir "editmode_tests.log"
    $testXml = Join-Path $LogDir "editmode_results.xml"
    $pTest = Start-Process -FilePath $UnityPath -ArgumentList @(
        "-batchmode", "-nographics", "-projectPath", $ProjectPath,
        "-runTests", "-testPlatform", "EditMode",
        "-testResults", $testXml, "-logFile", $testLog
    ) -Wait -PassThru

    if ($pTest.ExitCode -ne 0) {
        throw "EditMode tests failed (ExitCode $($pTest.ExitCode)). Check $testLog"
    }
    Write-Host "EditMode tests PASSED! Results: $testXml" -ForegroundColor Green
}

Write-Host "[2/3] Baking ScriptableObjects, Prefabs, and building Android APK & AAB..." -ForegroundColor Cyan
$buildLog = Join-Path $LogDir "android_build.log"
$pBuild = Start-Process -FilePath $UnityPath -ArgumentList @(
    "-batchmode", "-nographics", "-quit",
    "-projectPath", $ProjectPath,
    "-buildTarget", "Android",
    "-executeMethod", "FruitSlash.Editor.FruitSlashProjectBuilder.BuildAllBatchmode",
    "-logFile", $buildLog
) -Wait -PassThru

if ($pBuild.ExitCode -ne 0) {
    throw "Android build failed (ExitCode $($pBuild.ExitCode)). Check $buildLog"
}

Write-Host "[3/3] Build complete!" -ForegroundColor Green
Write-Host "  APK: $(Join-Path $ProjectPath 'Builds\Android\FruitSlash.apk')"
Write-Host "  AAB: $(Join-Path $ProjectPath 'Builds\Android\FruitSlash.aab')"
