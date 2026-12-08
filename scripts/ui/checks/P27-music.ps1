# Phase 27 UI checks: the sampled instruments load, each place and farm season has its own piece, the tonal sounds are
# played from the SoundFont, and rendering keeps comfortably ahead of the speaker. (How it sounds is the owner's check:
# scripts\audio\render-previews.ps1.)
#
# The render time is only meaningful without the Debug interpreter, so build and install like this first:
#   dotnet build src\Simblossom.App\Simblossom.App.csproj -c Debug -p:UseInterpreter=false -p:Optimize=true
#   .\scripts\install.ps1 -NoBuild
#   .\scripts\ui\checks\P27-music.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }

function Memory-MB {
    $line = (& $SbAdb shell dumpsys meminfo $SbAppId | Select-String 'TOTAL PSS:\s+(\d+)' | Select-Object -First 1)
    if ($line) { [int]($line.Matches[0].Groups[1].Value) / 1024 } else { 0 }
}

function Log-Lines([string]$Like) { (& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like $Like } }

# The latest "note audio ..." line as a hashtable of key=value.
function Audio-State {
    & $SbAdb logcat -c
    Send-Debug 'audio' 700
    $line = Log-Lines 'note audio running=*' | Select-Object -Last 1
    $state = @{}
    if ($line) { foreach ($pair in ($line -replace '^note audio ', '') -split ' ') { $kv = $pair -split '=', 2; if ($kv.Count -eq 2) { $state[$kv[0]] = $kv[1] } } }
    return $state
}

Restart-App
Start-Sleep -Seconds 4
$loaded = Log-Lines 'note soundfont*' | Select-Object -Last 1
Check 'music: the SoundFont loads' ($loaded -like '*loaded=True*') "$loaded"

Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 6000
$a = Audio-State
Check 'music: the farm plays its spring piece on sampled instruments' ($a['piece'] -eq 'Farm-Spring' -and $a['sampled'] -eq 'True') "$($a['piece']) sampled=$($a['sampled'])"
Check 'music: it can be heard' ([double]$a['peak'] -gt 0.005) $a['peak']
Shot 'P27-01-farm'
# On a fresh farm: about 300 MB without the SoundFont and 355 MB with it (APK Debug build, 8 Dec).
$fresh = Memory-MB
Check 'performance: memory on a fresh farm stays under 400 MB' ($fresh -gt 0 -and $fresh -lt 400) ("{0:0} MB" -f $fresh)

foreach ($stop in @(@('map', 'Village'), @('marketstall', 'Market'), @('finale', 'Finale'))) {
    Send-Debug "screen $($stop[0])" 3500
    $a = Audio-State
    Check "music: $($stop[1]) has its own piece, on samples" ($a['piece'] -eq $stop[1] -and $a['sampled'] -eq 'True' -and [double]$a['peak'] -gt 0.005) "$($a['piece']) sampled=$($a['sampled']) peak=$($a['peak'])"
}
Send-Debug 'screen farm' 2000
Send-Debug 'screen endofday' 3500
$a = Audio-State
Check 'music: the end of day has the lullaby' ($a['piece'] -eq 'Evening') $a['piece']
Send-Debug 'closepanels' 800

# The seasons (28 days each).
foreach ($season in @(@(28, 'Farm-Summer'), @(56, 'Farm-Autumn'), @(84, 'Farm-Winter'), @(0, 'Farm-Spring'))) {
    Send-Debug "date $($season[0])" 800
    Send-Debug 'screen map' 1500
    Send-Debug 'screen farm' 3500
    $a = Audio-State
    Check "music: $($season[1]) plays in its season" ($a['piece'] -eq $season[1] -and [double]$a['peak'] -gt 0.003) "$($a['piece']) peak=$($a['peak'])"
}

# The tonal sounds come from the instruments, and the Sound tab is as it was.
$before = [int](Audio-State)['samplednotes']
Send-Debug 'screen settings' 1500
Check 'settings: the Sound tab shows its rows' (Has 'settings.music') ''
[void](Tap-Id 'settings.tab.display' 800)
[void](Tap-Id 'settings.tab.sound' 800)
Shot 'P27-02-settings-sound'
$after = [int](Audio-State)['samplednotes']
Check 'sounds: pressing buttons plays notes from the SoundFont' ($after -gt $before) "$before -> $after"
Send-Debug 'closepanels' 800

# Rendering time, over about half a minute on the farm.
& $SbAdb logcat -c
Start-Sleep -Seconds 35
$renders = @(Log-Lines 'note audio render*')
$averages = @($renders | ForEach-Object { if ($_ -match 'avg=([\d.]+)') { [double]$Matches[1] } })
$budget = if ($renders.Count -and $renders[-1] -match 'budget=([\d.]+)') { [double]$Matches[1] } else { 0 }
$worstAverage = ($averages | Measure-Object -Maximum).Maximum
Check 'performance: rendering takes under half the time it has' ($averages.Count -ge 2 -and $worstAverage -lt $budget / 2) "worst average $worstAverage ms of $budget ms"

Write-Host ("note  memory after visiting every screen: {0:0} MB" -f (Memory-MB))

Finish-Checks 'P27'
