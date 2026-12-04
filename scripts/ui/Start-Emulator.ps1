# Starts the AVD if no device is attached, waits for boot, and unlocks it.
param([int]$TimeoutSeconds = 300)
. "$PSScriptRoot\..\env.ps1"

$devices = (& $SbAdb devices) | Select-String -Pattern "^emulator-\d+\s+device"
if (-not $devices) {
    $avds = & $SbEmulator -list-avds
    $avd = if ($avds -contains $SbAvd) { $SbAvd } else { @($avds)[0] }
    if (-not $avd) { throw 'No AVD found.' }
    Write-Host "Starting AVD $avd"
    Start-Process -FilePath $SbEmulator -ArgumentList @('-avd', $avd, '-no-snapshot-save', '-no-boot-anim') -WindowStyle Normal
}

& $SbAdb wait-for-device
$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while ((Get-Date) -lt $deadline) {
    $booted = (& $SbAdb shell getprop sys.boot_completed 2>$null)
    if ("$booted".Trim() -eq '1') { break }
    Start-Sleep -Seconds 3
}
if ("$booted".Trim() -ne '1') { throw "Emulator did not finish booting in $TimeoutSeconds s." }

& $SbAdb shell input keyevent 82 | Out-Null
# The game runs full screen. Android shows a one-time "Viewing full screen" notice over it, which would cover
# every UI check; mark it as already seen on this emulator.
& $SbAdb shell settings put secure immersive_mode_confirmations confirmed | Out-Null
Write-Host "Emulator ready: $((& $SbAdb devices | Select-String 'emulator-').Line)"
