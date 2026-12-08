# Fetches the performance report a Debug build keeps, saves it under artifacts\perf and opens it.
# The game writes the report whenever it goes to the background; if it is running now it is asked for a fresh one.
# The numbers cover the time since the game was last started.
#   .\scripts\perf\Get-PerfReport.ps1 [-NoOpen]
param([switch]$NoOpen)
. "$PSScriptRoot\..\env.ps1"

# Only ask a running game: starting it just to answer would replace the last report with an empty one.
if (& $SbAdb shell pidof $SbAppId) {
    & $SbAdb shell am broadcast -a "$SbAppId.DEBUG" -p $SbAppId --es cmd perfreport | Out-Null
    Start-Sleep -Seconds 2
}

$folder = Join-Path $SbRepoRoot 'artifacts\perf'
New-Item -ItemType Directory -Force $folder | Out-Null
$file = Join-Path $folder ('report-{0:yyyy-MM-dd-HHmmss}.html' -f (Get-Date))
# cmd's redirect keeps the bytes as they are.
cmd /c "`"$SbAdb`" exec-out run-as $SbAppId cat files/perf/report.html > `"$file`""
if (-not (Test-Path $file) -or -not ((Get-Content $file -TotalCount 1) -like '<!doctype html>*')) {
    Remove-Item $file -ErrorAction SilentlyContinue
    throw 'No report on the device. Is a Debug build installed, and has it been played?'
}
Write-Host "Report: $file"
if (-not $NoOpen) { Start-Process $file }
