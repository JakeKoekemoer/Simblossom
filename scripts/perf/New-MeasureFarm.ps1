# Makes the farm Measure-Resources.ps1 plays: some money, a rod, a few buildings up, the farmer standing at the pond.
# A release build cannot be told to do this, so run it on a Debug build, then install the release build over it.
# EMULATOR ONLY: it deletes the saved farms.
#   .\scripts\perf\New-MeasureFarm.ps1 [-Quiet]      (-Quiet turns music, sound and voices off)
param([switch]$Quiet)
. "$PSScriptRoot\..\env.ps1"
if ((& $SbAdb shell getprop ro.hardware) -notmatch 'ranchu|goldfish') { throw 'This deletes saved farms, so it only runs on an emulator.' }
. "$SbRepoRoot\scripts\ui\checks\Common.ps1"

Restart-App
Start-Sleep -Seconds 3
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
foreach ($setting in 'music', 'sound', 'voices') { Send-Debug "setting $setting $(if ($Quiet) { 'off' } else { 'on' })" 300 }
foreach ($command in 'coins 9999', 'item rod 1', 'level workshop 2', 'level coop 2', 'hens', 'greenhouse', 'date 9') { Send-Debug $command 500 }
Send-Debug 'walk pond' 25000
& $SbAdb shell input keyevent HOME
Start-Sleep -Seconds 3
& $SbAdb shell am force-stop $SbAppId
Write-Host 'The farm is saved in slot 1.'
