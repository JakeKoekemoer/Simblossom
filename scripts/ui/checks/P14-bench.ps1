# SB-25 to SB-30 bench moments UI checks: the sitting view, the rest bar and Get up, a thought, the chimes and their echo, each small visitor,
# the rested buff, the Garden bench, the village bench and the Journal's Visitors page.
#   .\scripts\ui\checks\P14-bench.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 500 }
    return $false
}
# The probe notes since the log was last cleared (Get-Map clears it, so read straight after a tap).
function Has-Note([string]$Text) { @(@(& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like "note $Text*" }).Count -gt 0 }
function Sitting { (Get-Map).Panels -contains 'sitting' }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Send-Debug 'level bench 3' 400
Send-Debug 'screen farm' 600
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# 1. Sitting: the HUD fades but for the stamina pill, the slim rest bar and Get up.
Send-Debug 'stamina 40' 300
Check 'before: the HUD shows its buttons' (Has 'farm.hud.map')
Send-Debug 'sit' 1200
$seated = Wait-Until { Has 'farm.bench.getup' } 10
Check 'sit: Get up appears' $seated
Start-Sleep -Milliseconds 900
$map = Get-Map
Check 'sit: the screen state says sitting' ($map.Panels -contains 'sitting') ($map.Panels -join ',')
Check 'sit: the rest bar says Resting while it fills' ($map.Controls['farm.bench.bar'].Label -eq 'Resting') $map.Controls['farm.bench.bar'].Label
Check 'sit: the stamina pill stays' ($map.Controls.ContainsKey('farm.hud.stamina'))
Check 'sit: the Map and Satchel buttons are gone' (-not $map.Controls.ContainsKey('farm.hud.map') -and -not $map.Controls.ContainsKey('farm.hud.satchel'))
Check 'sit: the tool dock is gone' (-not $map.Controls.ContainsKey('farm.dock.hoe'))
Shot 'P14-bench-01-sitting'

# 2. A thought: two seconds in, an italic line above the farmer.
$line = ''
$thought = Wait-Until { $line = Label-Of 'farm.bench.thought'; $line.Length -gt 10 } 6
Shot 'P14-bench-02-thought'
Check 'thought: a card appears with a line to read' $thought $line

# 3. The bar fills, says Rested, and the farmer keeps sitting.
$rested = Wait-Until { (Label-Of 'farm.bench.bar') -eq 'Rested' } 10
Check 'rest: the bar says Rested when full' $rested (Label-Of 'farm.bench.bar')
Check 'rest: the stamina pill reads full' ((Label-Of 'farm.hud.stamina') -like 'Stamina 100 / 100*') (Label-Of 'farm.hud.stamina')
Check 'rest: the farmer keeps sitting' (Sitting)

# 4. The chimes: five bell-flowers at the bench's feet, played in turn; two seconds after the last tap three notes echo.
$map = Get-Map
Check 'chimes: the five bell-flowers are there' (@(0..4 | Where-Object { $map.Controls.ContainsKey("farm.bench.flower.$_") }).Count -eq 5)
[void](Tap-Id 'farm.bench.flower.0' 200)
Check 'chimes: the first flower plays' (Has-Note 'chime 0')
[void](Tap-Id 'farm.bench.flower.2' 120)
Check 'chimes: the third flower plays' (Has-Note 'chime 2')
Shot 'P14-bench-03-chimes'
[void](Tap-Id 'farm.bench.flower.4' 150)
Check 'chimes: the last flower plays' (Has-Note 'chime 4')
Check 'chimes: a tap on a flower does not stand the farmer up' (Sitting)
Start-Sleep -Milliseconds 2800
Check 'chimes: the echo replays the three notes' (Has-Note 'chime-echo 0,2,4')

# 5. The Wind chime plays too, from where it stands.
Send-Debug 'decor door1 wind_chime' 600
Send-Debug 'zoom 3' 600
$map = Get-Map
Check 'wind chime: its three tubes are playable' (@(0..2 | Where-Object { $map.Controls.ContainsKey("farm.bench.chime.$_") }).Count -eq 3)
if ($map.Controls.ContainsKey('farm.bench.chime.1')) {
    [void](Tap-Id 'farm.bench.chime.1' 200)
    Check 'wind chime: a tube plays' (Has-Note 'chime 6')
}
Shot 'P14-bench-04-wind-chime'
[void](Tap-Id 'farm.bench.getup' 900)
Check 'get up: the farmer stands and the HUD is back' ((-not (Sitting)) -and (Has 'farm.hud.map'))
Send-Debug 'decor door1 none' 300

# 6. The small visitors, one at a time, by the debug command; tap each and it reacts.
Send-Debug 'level cottage 3' 300
foreach ($id in 'robin', 'butterfly', 'hedgehog', 'cat') {
    Send-Debug "visitor $id" 1500
    $map = Get-Map
    Check "visitor $id`: it comes to the bench" ($map.Controls.ContainsKey('farm.bench.visitor') -and $map.Controls['farm.bench.visitor'].Label -eq $id) $map.Controls['farm.bench.visitor'].Label
    Shot "P14-bench-05-visitor-$id"
    # A butterfly never keeps still: try again until a tap lands.
    $reacted = $false
    for ($try = 0; $try -lt 5 -and -not $reacted; $try++) { [void](Tap-Id 'farm.bench.visitor' 400); $reacted = Has-Note "visitor $id reacted" }
    Check "visitor $id`: tapping it makes it react and writes it in the almanac" $reacted
    Shot "P14-bench-06-visitor-$id-reacts"
    [void](Tap-Id 'farm.bench.getup' 900)
}

# 7. The rested buff, ten seconds after the bar is full.
Send-Debug 'stamina 100' 300
Send-Debug 'rested 0' 300
Send-Debug 'sit' 1200
Start-Sleep -Seconds 8
$said = Wait-Until { (Label-Of 'farm.bench.thought') -like 'You feel properly rested*' } 10
Check 'rested: the thought card says so' $said (Label-Of 'farm.bench.thought')
$buff = Wait-Until { (Label-Of 'farm.hud.stamina') -like '*Rested*3' } 6
Check 'rested: the stamina pill says Rested x3 after ten seconds full' $buff (Label-Of 'farm.hud.stamina')
Shot 'P14-bench-07-rested'
[void](Tap-Id 'farm.bench.getup' 900)
Check 'rested: standing up keeps it' ((Label-Of 'farm.hud.stamina') -like '*Rested*3') (Label-Of 'farm.hud.stamina')

# 8. The Garden bench has the same scene (no bell-flowers).
Send-Debug 'decor door2 garden_bench' 500
Send-Debug 'walk decor:door2' 400
$card = Wait-Until { Action-Offered 'farm.decor.sit' 'Sit' } 20
Check 'garden bench: its card offers Sit' $card
[void](Use-Action 'farm.decor.sit' 1500)
Check 'garden bench: the farmer sits' ((Sitting) -and (Has 'farm.bench.getup'))
Check 'garden bench: there are no bell-flowers here' (-not (Has 'farm.bench.flower.0'))
Shot 'P14-bench-08-garden-bench'
[void](Tap-Id 'farm.bench.getup' 900)

# 9. The village square bench: the overlay without the camera move, a thought, the robin.
Send-Debug 'screen map' 1200
Check 'village: the bench is on the map' (Has 'village.bench')
[void](Tap-Id 'village.bench' 600)
$seen = ''
$vt = Wait-Until { $seen = Label-Of 'village.bench.thought'; $seen.Length -gt 10 } 10
Check 'village: a thought about the square' $vt $seen
Check 'village: Get up and the rest bar show' ((Has 'village.bench.getup') -and (Has 'village.bench.bar'))
Send-Debug 'visitor robin' 1200
Check 'village: the robin comes' (Has 'village.bench.visitor')
Shot 'P14-bench-09-village-bench'
[void](Tap-Id 'village.bench.visitor' 500)
[void](Tap-Id 'village.bench.getup' 900)
Check 'village: Get up clears the overlay' ((Has 'village.bench') -and (-not (Has 'village.bench.getup')))

# 10. The Journal's Visitors page.
Send-Debug 'screen journal:visitors' 1200
Check 'almanac: the Visitors tab shows' (Has 'journal.visitors.heading')
Check 'almanac: it counts the visitors met' ((Label-Of 'journal.visitors.summary') -match 'of 4 visitors met') (Label-Of 'journal.visitors.summary')
Check 'almanac: a slot for each visitor' ((Has 'journal.visitors.slot.robin') -and (Has 'journal.visitors.slot.cat'))
Shot 'P14-bench-10-almanac'

# 11. Reduced effects: the scene still works, without the bend, the glyph and the camera move.
Send-Debug 'setting reducedeffects on' 400
Send-Debug 'screen farm' 900
Send-Debug 'sit' 1200
Check 'reduced: sitting still shows Get up' (Has 'farm.bench.getup')
[void](Tap-Id 'farm.bench.flower.1' 300)
Check 'reduced: the flower still plays' (Has-Note 'chime 1')
Shot 'P14-bench-11-reduced'
[void](Tap-Id 'farm.bench.getup' 700)
Send-Debug 'setting reducedeffects off' 300

# 12. SB-34: a new farm starts with the Tree stump seat: slow rest, no bell-flowers, a hint; the Buildings screen lists the bench.
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Send-Debug 'stamina 40' 300
Send-Debug 'sit' 1200
Check 'level 0: sitting on the stump shows Get up' (Wait-Until { Has 'farm.bench.getup' } 10)
Start-Sleep -Milliseconds 800
$map = Get-Map
Check 'level 0: no bell-flowers at the feet' (-not (Has 'farm.bench.flower.0'))
Check 'level 0: the rest card points to the upgrades' ((Label-Of 'farm.bench.hint') -like 'Upgrade the bench*') (Label-Of 'farm.bench.hint')
Shot 'P14-bench-12-stump'
[void](Tap-Id 'farm.bench.getup' 700)
Send-Debug 'screen upgrades' 1200
Check 'level 0: the Buildings screen lists the Bench' (Has 'upgrades.building.bench')
[void](Tap-Id 'upgrades.building.bench' 700)
Shot 'P14-bench-13-upgrades'
Send-Debug 'screen farm' 600
Send-Debug 'level bench 2' 400
Send-Debug 'sit' 1200
Check 'level 1: the plank bench has its bell-flowers' (Wait-Until { Has 'farm.bench.flower.0' } 6)
Shot 'P14-bench-14-plank'
[void](Tap-Id 'farm.bench.getup' 700)

Finish-Checks 'P14-bench'
