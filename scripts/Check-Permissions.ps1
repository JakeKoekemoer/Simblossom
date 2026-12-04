<#
.SYNOPSIS
  Release check (SPEC 3.3): confirm a built APK requests no INTERNET permission.
  Taken from PopBlocks' scripts/Check-Permissions.ps1.

.EXAMPLE
  .\scripts\Check-Permissions.ps1
  .\scripts\Check-Permissions.ps1 -Apk .\src\Simblossom.App\bin\Release\net10.0-android\com.devcrafthouse.simblossom-Signed.apk
#>
param([string]$Apk)

$root = Split-Path -Parent $PSScriptRoot
if (-not $Apk) {
    $found = Get-ChildItem (Join-Path $root 'src\Simblossom.App\bin\Release') -Recurse -Filter '*-Signed.apk' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $found) { throw 'No Release APK found. Build with: dotnet build Simblossom.sln -c Release' }
    $Apk = $found.FullName
}
if (-not (Test-Path $Apk)) { throw "APK not found: $Apk" }

# Locate aapt2 from the Android SDK build-tools.
$roots = @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT, "$env:LOCALAPPDATA\Android\Sdk", "${env:ProgramFiles(x86)}\Android\android-sdk") |
    Where-Object { $_ -and (Test-Path $_) }
$aapt2 = $roots | ForEach-Object { Get-ChildItem -Path "$_\build-tools" -Filter aapt2.exe -Recurse -ErrorAction SilentlyContinue } |
    Sort-Object FullName -Descending | Select-Object -First 1
if (-not $aapt2) { throw 'aapt2.exe not found. Install Android SDK build-tools or set ANDROID_HOME.' }

Write-Host "APK:   $Apk"
Write-Host "Using  $($aapt2.FullName)`n"
$output = & $aapt2.FullName dump permissions $Apk
$output | ForEach-Object { Write-Host $_ }

$requested = $output | Where-Object { $_ -match 'uses-permission' }
Write-Host ''
if ($requested | Where-Object { $_ -match 'INTERNET' }) {
    Write-Host 'FAIL: the package requests android.permission.INTERNET.' -ForegroundColor Red
    exit 1
}
if ($requested) {
    Write-Host 'PASS (no INTERNET). Note: the package requests the permissions listed above. Review each one.' -ForegroundColor Yellow
} else {
    Write-Host 'PASS: no permissions requested.' -ForegroundColor Green
}
exit 0