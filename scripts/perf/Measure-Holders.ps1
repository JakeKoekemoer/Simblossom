# What holds the memory, and what gives it back? Debug build (it uses the "memory" debug command) with a farm in slot 1
# (scripts/perf/New-MeasureFarm.ps1 makes one). Each line shows Android's total and bitmap figures beside the game's own
# count of its picture cache and the .NET heap.
#   .\scripts\perf\Measure-Holders.ps1
$env:SB_TEST_RUN = '1'
. "$PSScriptRoot\..\ui\checks\Common.ps1"

function Show-Memory([string]$When) {
    Send-Debug 'memory' 1500
    $note = @(& (Join-Path $UiDir 'Get-UiMap.ps1') -Raw) | Where-Object { $_ -match '^note memory ' } | Select-Object -Last 1
    $text = (& $SbAdb shell dumpsys meminfo $SbAppId) -join "`n"
    $null = $text -match 'Bitmap \(\w+\):\s+(\d+)\s+(\d+)'; $count = $Matches[1]; $bitmapMb = [Math]::Round([int]$Matches[2] / 1024, 0)
    $null = $text -match 'TOTAL PSS:\s+(\d+)'; $total = [Math]::Round([int]$Matches[1] / 1024, 0)
    $null = $text -match 'Views:\s+(\d+)'; $views = $Matches[1]
    "{0,-26} total={1,4} bitmaps={2,4} ({3,4} MB) views={4,4}  {5}" -f $When, $total, $count, $bitmapMb, $views, ($note -replace '^note memory ', '')
}

function Open-FarmAndScreens {
    Restart-App
    Start-Sleep -Seconds 10
    foreach ($try in 1..4) { [void](Tap-Id 'title.slot1.continue' 9000); if ((Get-Map).Screen -eq 'farm') { break } }
    if ((Get-Map).Screen -ne 'farm') { throw 'The farm did not open. Is there a farm in slot 1?' }
    Show-Memory 'farm'
    foreach ($screen in 'satchel', 'map', 'journal', 'marketstall', 'counter', 'calendar') {
        Send-Debug "screen $screen" 2500; Send-Debug 'closepanels' 500; Send-Debug 'screen farm' 1500
    }
    Show-Memory 'after six screens'
    Send-Debug 'memory clean' 5000
    Show-Memory 'after clean-up'
}

'===== what each holder is worth'
Open-FarmAndScreens
Send-Debug 'memory screens' 5000
Send-Debug 'memory clean' 5000
Show-Memory 'kept screens dropped'
Send-Debug 'memory empty' 5000
Send-Debug 'memory clean' 5000
Show-Memory 'picture cache emptied'

'===== going to the background'
Open-FarmAndScreens
& $SbAdb shell input keyevent HOME
Start-Sleep -Seconds 45
Show-Memory 'background, 45 s later'
Send-Debug 'memory clean' 6000
Show-Memory 'background, after clean-up'
& $SbAdb shell am start -n $SbActivity | Out-Null
Start-Sleep -Seconds 8
Show-Memory 'back on the farm'
Remove-Item Env:SB_TEST_RUN
