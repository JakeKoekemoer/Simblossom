# Machine paths discovered in Phase 0 (11 Nov 2026). Dot-source this from other scripts:  . "$PSScriptRoot\env.ps1"
# 'Continue': adb writes progress to stderr, which Windows PowerShell 5.1 would turn into a terminating error under 'Stop'.
$ErrorActionPreference = 'Continue'

$script:RepoRoot = Split-Path -Parent $PSScriptRoot

# Android SDK: first existing candidate wins.
$candidates = @(
    $env:ANDROID_HOME,
    $env:ANDROID_SDK_ROOT,
    "$env:LOCALAPPDATA\Android\Sdk",
    'C:\Program Files (x86)\Android\android-sdk'
) | Where-Object { $_ -and (Test-Path (Join-Path $_ 'platform-tools\adb.exe')) }

if (-not $candidates) { throw 'Android SDK not found (no platform-tools\adb.exe in any known location).' }

$global:SbAndroidSdk = @($candidates)[0]
$global:SbAdb        = Join-Path $SbAndroidSdk 'platform-tools\adb.exe'
$global:SbEmulator   = Join-Path $SbAndroidSdk 'emulator\emulator.exe'
$global:SbAvd        = 'pixel_7_-_api_36_0'
$global:SbRepoRoot   = $script:RepoRoot
$global:SbAppId      = 'com.koekemoer.simblossom'
$global:SbActivity   = 'com.koekemoer.simblossom/.MainActivity'
$global:SbScreens    = Join-Path $SbRepoRoot 'docs\overnight\screens'
$global:SbPopBlocks  = 'E:\PopBlocks'

# Found on this machine: .NET SDK 10.0.403, workloads android 36.1.118 + maui-windows 10.0.110.
