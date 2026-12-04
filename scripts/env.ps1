# Machine paths discovered in Phase 0 (11 Nov 2026). Dot-source this from other scripts:  . "$PSScriptRoot\env.ps1"
# 'Continue': adb writes progress to stderr, which Windows PowerShell 5.1 would turn into a terminating error under 'Stop'.
$ErrorActionPreference = 'Continue'

# Read what native tools print (adb logcat carries the app's text) as UTF-8, whatever the console happens to use, so labels with characters like the middle dot compare equal whether a script is started from PowerShell or from bash.
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }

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
$global:SbAppId      = 'com.devcrafthouse.simblossom'
$global:SbActivity   = 'com.devcrafthouse.simblossom/.MainActivity'
$global:SbScreens    = Join-Path $SbRepoRoot 'docs\overnight\screens'
$global:SbPopBlocks  = 'E:\PopBlocks'

# Found on this machine: .NET SDK 10.0.403, workloads android 36.1.118 + maui-windows 10.0.110.
