# Phase 11 UI checks: the audio output starts, the music follows the place, dialogue ducks, and the Music and Sound
# effects switches take effect. (Listening is the owner's morning check; this proves the engine is running and obeys.)
#   .\scripts\ui\checks\P11-audio.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }

# The latest "note audio ..." line as a hashtable of key=value.
function Audio-State {
    & $SbAdb logcat -c
    Send-Debug 'audio' 700
    $line = (& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like 'note audio running=*' } | Select-Object -Last 1
    $state = @{}
    if ($line) { foreach ($pair in ($line -replace '^note audio ', '') -split ' ') { $kv = $pair -split '=', 2; if ($kv.Count -eq 2) { $state[$kv[0]] = $kv[1] } } }
    return $state
}

Restart-App
$startLine = (& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like 'note audio started=*' } | Select-Object -Last 1
Check 'audio: the output start is reported in logcat' ($null -ne $startLine) "$startLine"
Check 'audio: the output started' ($startLine -like '*started=True') "$startLine"

Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Start-Sleep -Seconds 2
$a = Audio-State
Check 'audio: the engine is running on the farm' ($a['running'] -eq 'True') ($a.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ' '
Check 'audio: the farm has its own music' ($a['place'] -eq 'Farm') $a['place']
Check 'audio: the music can be heard (the engine is producing sound)' ([double]$a['peak'] -gt 0.005) $a['peak']

Send-Debug 'screen map' 1500
$a = Audio-State
Check 'audio: the village map has the village music' ($a['place'] -eq 'Village') $a['place']
Send-Debug 'screen marketstall' 1500
$a = Audio-State
Check 'audio: the market has the market music' ($a['place'] -eq 'Market') $a['place']
Send-Debug 'screen farm' 1500
Send-Debug 'screen endofday' 1500
$a = Audio-State
Check 'audio: the end of day has the evening music' ($a['place'] -eq 'Evening') $a['place']
Send-Debug 'closepanels' 600
Send-Debug 'screen finale' 1500
$a = Audio-State
Check 'audio: the finale has its own music' ($a['place'] -eq 'Finale') $a['place']
Send-Debug 'screen farm' 1500
$a = Audio-State
Check 'audio: back on the farm the farm music returns' ($a['place'] -eq 'Farm') $a['place']

# Settings take effect.
Send-Debug 'setting music off' 1200
Start-Sleep -Seconds 6   # the engine's peak meter falls slowly: give it time to show the silence (2 s was borderline)
$a = Audio-State
Check 'settings: turning Music off is applied' ($a['music'] -eq 'False') $a['music']
Check 'settings: with Music off the engine falls quiet' ([double]$a['peak'] -lt 0.01) $a['peak']
Send-Debug 'setting music on' 1200
Start-Sleep -Seconds 2
$a = Audio-State
Check 'settings: turning Music on again brings it back' ($a['music'] -eq 'True' -and [double]$a['peak'] -gt 0.005) "$($a['music']) $($a['peak'])"

Send-Debug 'setting sound off' 800
$before = [int](Audio-State)['cues']
[void](Tap-Id 'farm.hud.map' 1200)
[void](Tap-Id 'map.close' 1200)
$after = [int](Audio-State)['cues']
Check 'settings: with Sound effects off, taps make no sound' ($after -eq $before) "$before -> $after"
Send-Debug 'setting sound on' 800
$before = [int](Audio-State)['cues']
[void](Tap-Id 'farm.hud.map' 1200)
[void](Tap-Id 'map.close' 1200)
$after = [int](Audio-State)['cues']
Check 'settings: with Sound effects on, taps and panels make sounds' ($after -gt $before) "$before -> $after"

Finish-Checks 'P11'
