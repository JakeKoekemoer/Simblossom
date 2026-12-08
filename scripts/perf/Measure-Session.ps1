# Plays the same session every time (walking at each zoom, the screens twice over, two nights) and fetches the report,
# so that before and after a change can be compared. EMULATOR ONLY: it deletes the saved farms.
#   .\scripts\perf\Start-Profiling.ps1
#   .\scripts\perf\Measure-Session.ps1 [-NoOpen]
param([switch]$NoOpen)
. "$PSScriptRoot\..\env.ps1"
if ((& $SbAdb shell getprop ro.hardware) -notmatch 'ranchu|goldfish') { throw 'This deletes saved farms, so it only runs on an emulator. On a phone, play by hand and run Get-PerfReport.ps1.' }
. "$SbRepoRoot\scripts\ui\checks\Common.ps1"

Restart-App
Start-Sleep -Seconds 4
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'coins 9999' 300

foreach ($step in 1..5) {
    Send-Debug "zoom $step" 800
    Send-Debug 'teleport building:cottage' 800
    foreach ($target in 'building:shed', 'building:cottage', 'plot:A1', 'building:coop', 'plot:D4') { Send-Debug "walk $target" 3200 }
}
Send-Debug 'zoom 3' 800
foreach ($round in 1..2) {
    foreach ($screen in 'satchel', 'calendar', 'map', 'marketstall', 'map', 'farm') { Send-Debug "screen $screen" 2200; Send-Debug 'closepanels' 500 }
    Send-Debug 'screen endofday' 1800
    [void](Tap-Id 'endofday.sleep' 3000)
    Send-Debug 'screen farm' 2500
}

& "$PSScriptRoot\Get-PerfReport.ps1" -NoOpen:$NoOpen
