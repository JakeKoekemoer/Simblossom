# Phase 28 UI checks: a Debug build records timings while it is played, writes its report when it goes to the
# background, and the report can be fetched. Install a profiling build first:
#   .\scripts\perf\Start-Profiling.ps1
#   .\scripts\ui\checks\P28-perf.ps1
. "$PSScriptRoot\Common.ps1"

Restart-App
Start-Sleep -Seconds 4
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 6000

# Pan about the farm so there are frames to measure.
foreach ($i in 1..3) {
    & $SbAdb shell input swipe 1600 600 700 300 600
    & $SbAdb shell input swipe 700 300 1700 800 600
}
foreach ($screen in @('satchel', 'map', 'marketstall', 'farm')) { Send-Debug "screen $screen" 2500 }
Send-Debug 'screen endofday' 2000
[void](Tap-Id 'endofday.sleep' 3000)
Send-Debug 'screen farm' 2500
Shot 'P28-01-after-the-night'

# Leaving the game writes the report by itself.
& $SbAdb shell run-as $SbAppId rm -f files/perf/report.html
& $SbAdb shell input keyevent HOME
Start-Sleep -Seconds 4
$size = (& $SbAdb shell run-as $SbAppId stat -c %s files/perf/report.html) -as [int]
Check 'report: leaving the game writes it' ($size -gt 2000) "$size bytes"

& "$SbRepoRoot\scripts\perf\Get-PerfReport.ps1" -NoOpen
$file = Get-ChildItem "$SbRepoRoot\artifacts\perf\report-*.html" | Sort-Object LastWriteTime | Select-Object -Last 1
$html = if ($file) { [IO.File]::ReadAllText($file.FullName) } else { '' }
Check 'report: it can be fetched' ($html.StartsWith('<!doctype html>')) "$($file.Name)"
foreach ($area in @('farm: draw a frame', 'farm draw: map tiles', 'farm: update before a frame', 'art: draw a bitmap for the cache',
        'audio: one block of sound', 'open screen: map', 'save: write the farm', 'game: sleep until morning', 'startup: process start to first screen')) {
    Check "report: it has '$area'" ($html.Contains($area)) ''
}
Check 'report: it has memory samples' ($html.Contains('<h2>Memory</h2>')) ''
Check 'report: it says the build has no interpreter' ($html.Contains('without the interpreter')) ''

Finish-Checks 'P28'
