# Phase 16 UI checks: the character voices. A resident speaks when their chat opens and when they chat again, the farmer speaks
# the option picked in a story scene, a reply waits for it, leaving a screen falls silent, and the Voices switch and volume are
# in Settings and take effect. (Listening is the owner's check; this proves the voice engine is asked, plays and obeys.)
#   .\scripts\ui\checks\P16-voices.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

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
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: a new farm is open' (Screen-Is 'farm')

$a = Audio-State
Check 'defaults: voices are on at 80' (($a['voices'] -eq 'True') -and ($a['voicevolume'] -eq '80')) "voices=$($a['voices']) volume=$($a['voicevolume'])"
$before = [int]$a['spoken']

# ---- a resident's chat ----
Send-Debug 'screen resident:shopkeeper' 500
$a = Audio-State
Check 'chat: opening the shopkeeper speaks a line in the shopkeeper voice' (([int]$a['spoken'] -gt $before) -and ($a['lastvoice'] -eq 'shopkeeper')) "spoken=$($a['spoken']) voice=$($a['lastvoice'])"
Check 'chat: the line is a sensible length' (([double]($a['lastline'] -replace 's$', '') -ge 0.8) -and ([double]($a['lastline'] -replace 's$', '') -le 6)) $a['lastline']
Check 'chat: the voice is sounding' ($a['speaking'] -eq 'True') "speaking=$($a['speaking'])"
$spoken = [int]$a['spoken']

Start-Sleep -Seconds 6
$a = Audio-State
Check 'chat: it finishes by itself' ($a['speaking'] -eq 'False') "speaking=$($a['speaking'])"

[void](Tap-Id 'talk.chat' 500)
$a = Audio-State
Check 'chat: Chat speaks the next line' ([int]$a['spoken'] -gt $spoken) "spoken=$($a['spoken'])"
Check 'chat: it is the shopkeeper again' ($a['lastvoice'] -eq 'shopkeeper') $a['lastvoice']

[void](Tap-Id 'talk.leave' 900)
$a = Audio-State
Check 'chat: leaving the screen falls silent' ($a['speaking'] -eq 'False') "speaking=$($a['speaking'])"

Send-Debug 'screen resident:cafe_owner' 500
$a = Audio-State
Check 'chat: the cafe owner has a different voice' ($a['lastvoice'] -eq 'cafe_owner') $a['lastvoice']
Send-Debug 'screen resident:care_worker' 500
$a = Audio-State
Check 'chat: so does the care worker' ($a['lastvoice'] -eq 'care_worker') $a['lastvoice']
Shot 'P16-01-chat'

# ---- a story scene: the neighbour speaks, the farmer's pick is spoken, then the reply ----
Send-Debug 'coins 9000' 300
Send-Debug 'level cottage 4' 300
Send-Debug 'chapter 3' 400
Send-Debug 'date 6' 400
Send-Debug 'screen resident:neighbouring_grower' 2200
Check 'scene: meeting the grower plays the scene' (Panel-Open 'scene')
$a = Audio-State
Check 'scene: the neighbouring grower speaks the first line' ($a['lastvoice'] -eq 'neighbouring_grower') $a['lastvoice']
[void](Tap-Id 'scene.next' 700)
Check 'scene: two choices are offered' ((Has 'scene.choice.0') -and (Has 'scene.choice.1'))
$a = Audio-State
$spoken = [int]$a['spoken']
[void](Tap-Id 'scene.choice.1' 500)
$a = Audio-State
Check 'scene: picking a choice has the farmer say it' (([int]$a['spoken'] -gt $spoken) -and ($a['lastvoice'] -like 'farmer_*')) "spoken=$($a['spoken']) voice=$($a['lastvoice'])"
Check 'scene: the reply is on screen straight away' ((Label-Of 'scene.text') -like '*honey and eggs*') (Label-Of 'scene.text')
Start-Sleep -Seconds 3
$a = Audio-State
Check 'scene: after the pick, the neighbour speaks the reply' ($a['lastvoice'] -eq 'neighbouring_grower') $a['lastvoice']
Shot 'P16-02-scene-reply'
for ($i = 0; $i -lt 12; $i++) { if (-not (Panel-Open 'scene')) { break }; [void](Tap-Id 'scene.next' 700) }
Check 'scene: the scene ends' (-not (Panel-Open 'scene'))
$a = Audio-State
Check 'scene: when it ends nobody is still speaking' ($a['speaking'] -eq 'False') "speaking=$($a['speaking'])"

# ---- settings ----
Send-Debug 'screen settings' 1500
Check 'settings: the Character voices switch is there' (Has 'settings.voices')
Check 'settings: the Voices volume slider is there' (Has 'settings.voicevolume')
Shot 'P16-03-settings'
Send-Debug 'screen farm' 1000

Send-Debug 'setting voices off' 500
$a = Audio-State
Check 'off: the switch reads off' ($a['voices'] -eq 'False') $a['voices']
$spoken = [int]$a['spoken']
Send-Debug 'screen resident:shopkeeper' 500
$a = Audio-State
Check 'off: with voices off nothing is spoken' (([int]$a['spoken'] -eq $spoken) -and ($a['speaking'] -eq 'False')) "spoken=$($a['spoken']) speaking=$($a['speaking'])"
Send-Debug 'setting voices on' 500
[void](Tap-Id 'talk.leave' 700)
Send-Debug 'screen resident:shopkeeper' 500
$a = Audio-State
Check 'on: switched back on, they speak again' ([int]$a['spoken'] -gt $spoken) "spoken=$($a['spoken'])"

Finish-Checks 'P16'
