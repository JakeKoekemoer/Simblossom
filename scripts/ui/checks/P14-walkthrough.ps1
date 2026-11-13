# Phase 14 UI checks: the practice farm and its guided walkthrough, from a brand-new farm made through the real New farm screen.
# Begin puts the player on a separate practice farm (no story, no lots, no debris, never saved) where each step waits for them to
# do the thing: drag, zoom, tap the cottage, close its card, clear, plant, water, pick, the satchel, go to bed. The ring must sit
# round what the step points at. At the end the real farm follows: intro storybook, arrival letter, the story's first task.
# Closing the app in the middle starts the practice again; How to play can replay it; the real farm is never touched.
#   .\scripts\ui\checks\P14-walkthrough.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Title-Is([string]$Text) { (Label-Of 'tutorial.title') -eq $Text }
function Veil-On { Has 'tutorial.spotlight' }   # the light grey veil over everything except what the step points at

# True when the middle of a control (or of any control whose id starts with the prefix) sits inside the gold ring.
function Ring-Around([string]$IdOrPrefix) {
    $m = Get-Map
    $ring = $m.Controls['tutorial.ring']
    if (-not $ring) { return $false }
    $targets = @($m.Controls.Values | Where-Object { $_.Id -eq $IdOrPrefix -or $_.Id -like "$IdOrPrefix*" })
    foreach ($t in $targets) {
        $cx = $t.X + $t.W / 2; $cy = $t.Y + $t.H / 2
        if ($cx -ge $ring.X - 40 -and $cx -le $ring.X + $ring.W + 40 -and $cy -ge $ring.Y - 40 -and $cy -le $ring.Y + $ring.H + 40) { return $true }
    }
    return $false
}

# True when the middle of a control is NOT under the message card (the thing it points at must be seen, not hidden by the card).
function Not-Covered([string]$IdOrPrefix) {
    $m = Get-Map
    $card = $m.Controls['tutorial.card']
    if (-not $card) { return $true }
    $targets = @($m.Controls.Values | Where-Object { $_.Id -eq $IdOrPrefix -or $_.Id -like "$IdOrPrefix*" })
    if ($targets.Count -eq 0) { return $false }
    foreach ($t in $targets) {
        $cx = $t.X + $t.W / 2; $cy = $t.Y + $t.H / 2
        if ($cx -lt $card.X -or $cx -gt $card.X + $card.W -or $cy -lt $card.Y -or $cy -gt $card.Y + $card.H) { return $true }
    }
    return $false
}

function Wait-Step([string]$Title, [int]$Seconds = 12) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do { if (Title-Is $Title) { return $true }; Start-Sleep -Milliseconds 600 } while ((Get-Date) -lt $deadline)
    return $false
}

# Taps whichever plot (id starting farm.world.plot:) sits inside the ring.
function Tap-Plot-In-Ring {
    $m = Get-Map; $ring = $m.Controls['tutorial.ring']
    $plot = $m.Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' -and ($_.X + $_.W / 2) -ge $ring.X -and ($_.X + $_.W / 2) -le ($ring.X + $ring.W) -and ($_.Y + $_.H / 2) -ge $ring.Y -and ($_.Y + $_.H / 2) -le ($ring.Y + $ring.H) } | Select-Object -First 1
    if ($plot) { [void](Tap-Id $plot.Id 500) }
    return [bool]$plot
}

function Read-Scene {
    for ($i = 0; $i -lt 10; $i++) {
        if (-not (Panel-Open 'scene')) { break }
        [void](Tap-Id 'scene.next' 700)
    }
}

Restart-App                       # starts with Tips off: the practice farm must show its walkthrough all the same
Send-Debug 'deleteslots' 1500

# ---- New farm > Begin: the practice farm, not the story ----
[void](Tap-Id 'title.slot1.new' 1200)
[void](Tap-Id 'newfarm.next' 900)
[void](Tap-Id 'newfarm.begin' 3000)
Check 'begin: Begin opens the practice farm, not the intro storybook' ((Screen-Is 'farm') -and (Has 'tutorial.card')) ((Get-Map).Screen)
Check 'begin: it shows the walkthrough even though Tips are off' (Title-Is 'Welcome to your farm') (Label-Of 'tutorial.title')
Check 'begin: the task chip says this is practice' ((Label-Of 'farm.hud.task') -like 'Practice farm*') (Label-Of 'farm.hud.task')
Check 'begin: no arrival letter, no story scene' (-not (Panel-Open 'scene'))
$m = Get-Map
Check 'begin: no lots for sale and no debris clutter the practice farm' (@($m.Controls.Keys | Where-Object { $_ -like 'farm.tag.lot.*' -or $_ -like 'farm.world.lot:*' -or $_ -like 'farm.world.debris:*' }).Count -eq 0)
Check 'begin: the field is there to practise on (plots in view)' (@($m.Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' }).Count -ge 1)
Check 'welcome: it says which step it is' ((Label-Of 'tutorial.step') -eq 'STEP 1 OF 22') (Label-Of 'tutorial.step')
Check 'welcome: it can be skipped, and has a Next button' ((Has 'tutorial.skip') -and (Has 'tutorial.next'))
Shot 'P14-01-welcome'

# ---- Closing the app in the middle: Continue starts the practice again ----
Send-Debug 'screen menu' 1200
Check 'menu: the practice farm has the menu' (Panel-Open 'menu')
[void](Tap-Id 'menu.journal' 900)
Check 'menu: Journal is part of the real farm and says so' (@((Get-Toasts) -match 'real farm').Count -gt 0)
Send-Debug 'closepanels' 500
Send-Debug 'screen menu' 1200
[void](Tap-Id 'menu.savequit' 2000)
Check 'quit: Save and quit goes to the title' (Screen-Is 'title')
Check 'quit: the new farm was saved, ready to Continue' (Has 'title.slot1.continue')
[void](Tap-Id 'title.slot1.continue' 3000)
Check 'continue: a farm that has not had its practice starts it again' ((Screen-Is 'farm') -and (Title-Is 'Welcome to your farm')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)

# ---- Pan: the message is in the middle, and it waits ----
Check 'pan: the step asks the player to drag' (Title-Is 'Look around') (Label-Of 'tutorial.title')
Check 'pan: nothing is pointed at, so nothing is greyed out' (-not (Veil-On))
$card = (Get-Map).Controls['tutorial.card']
$middleX = [int]($card.X + $card.W / 2)
Check 'pan: the message sits in the middle of the screen' ([Math]::Abs(($card.Y + $card.H / 2) - 540) -lt 220 -and [Math]::Abs($middleX - 1200) -lt 120) "card x=$($card.X) y=$($card.Y) w=$($card.W) h=$($card.H)"
Check 'pan: a sliding finger shows how' (Has 'tutorial.finger')
Shot 'P14-02-pan'
Start-Sleep -Seconds 2
Check 'pan: it waits (nothing happens until the player drags)' (Title-Is 'Look around')
& $SbAdb shell input swipe $middleX 540 ($middleX - 500) 540 350   # a drag that starts on the message itself
Start-Sleep -Milliseconds 1500
Check 'pan: dragging the farm moves on, even from the message' (Wait-Step 'Zoom in' 5) (Label-Of 'tutorial.title')

# ---- Zoom ----
Check 'zoom: the + button has the ring round it' (Ring-Around 'farm.hud.zoomin')
Shot 'P14-03-zoom-in'
[void](Tap-Id 'farm.hud.zoomin' 1200)
Check 'zoom: tapping + moves on to zooming out' (Wait-Step 'Zoom out' 5) (Label-Of 'tutorial.title')
Check 'zoom: the minus button has the ring round it' (Ring-Around 'farm.hud.zoomout')
[void](Tap-Id 'farm.hud.zoomout' 1200)

# ---- The cottage: the camera flies there, the ring shows it, the player taps it ----
Check 'cottage: the step names the cottage' (Wait-Step 'Your cottage' 5) (Label-Of 'tutorial.title')
Check 'cottage: everything but the cottage is greyed out under the message and ring' (Veil-On)
Shot 'P14-veil-cottage'
Start-Sleep -Milliseconds 2500
Check 'cottage: the cottage is on screen with the ring round it' (Ring-Around 'farm.world.building:cottage')
Check 'cottage: the message card is not covering the cottage' (Not-Covered 'farm.world.building:cottage')
Shot 'P14-04-cottage'
[void](Tap-Id 'farm.world.building:cottage' 500)
# SB-3: already tapped and walking over, so "Tap it" has nothing more to say: the card shrinks to three dots until the next step is ready.
Check 'cottage: once tapped, the message shrinks to three dots while the farmer walks' ((Has 'tutorial.waiting') -and -not (Has 'tutorial.card'))
Shot 'P14-waiting-dots'
$deadline = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $deadline -and -not (Has 'farm.card.close')) { Start-Sleep -Milliseconds 700 }
Check 'cottage: tapping it walks the farmer over and the card opens, with no story scene in the way' ((Has 'farm.card.close') -and -not (Panel-Open 'scene'))
Check 'card: the cottage card step asks for it to be closed' (Wait-Step 'The cottage card' 5) (Label-Of 'tutorial.title')
Check 'card: when the farmer arrives the dots give way to the next message' ((Has 'tutorial.card') -and -not (Has 'tutorial.waiting'))
Check 'card: the close button has the ring round it' (Ring-Around 'farm.card.close')
[void](Tap-Id 'farm.card.close' 1200)

# ---- The field and the tools ----
Check 'field: closing the card moves on; the camera shows the field' (Wait-Step 'Your first field' 5) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500
Shot 'P14-05-field'
[void](Tap-Id 'tutorial.next' 900)
Check 'tools: the dock has the ring round it' ((Title-Is 'Your tools') -and (Ring-Around 'farm.dock')) (Label-Of 'tutorial.title')
Check 'tools: the veil is on while the dock is pointed at' (Veil-On)
Shot 'P14-veil-tools'
[void](Tap-Id 'tutorial.next' 900)

# ---- Clear, plant, water ----
Check 'plot: the step asks for a weedy plot, and the ring is round one' ((Title-Is 'Choose a plot') -and (Ring-Around 'farm.world.plot:')) (Label-Of 'tutorial.title')
Check 'plot: the message card is not covering the plots' (Not-Covered 'farm.world.plot:')
Shot 'P14-06-plot'
[void](Tap-Plot-In-Ring)
Check 'clear: walking to the plot and arriving moves on to clearing' (Wait-Step 'Clear the weeds' 20) (Label-Of 'tutorial.title')
Check 'clear: the green button has the ring round it' (Ring-Around 'farm.action')
[void](Tap-Id 'farm.action' 1500)
Check 'seeds: clearing the plot moves on to picking seeds' (Wait-Step 'Pick your seeds' 8) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.dock.seeds' 1000)
Check 'plant: choosing seeds moves on to planting' (Wait-Step 'Plant' 5) (Label-Of 'tutorial.title')
Check 'plant: the button says Plant' ((Label-Of 'farm.action') -eq 'Plant') (Label-Of 'farm.action')
[void](Tap-Id 'farm.action' 1500)
Check 'can: planting moves on to the watering can' (Wait-Step 'Pick the watering can' 8) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.dock.can' 1000)
Check 'water: choosing the can moves on to watering' (Wait-Step 'Water it' 5) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.action' 1500)

# ---- Pick a ripe lettuce, then the satchel ----
Check 'basket: watering moves on to the harvest, with the ring on the basket tool' ((Wait-Step 'Time to harvest' 8) -and (Ring-Around 'farm.dock.basket')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.dock.basket' 1000)
Check 'harvest: choosing the basket asks for a ripe plot, with the ring round one' ((Wait-Step 'Pick a lettuce' 5) -and (Ring-Around 'farm.world.plot:')) (Label-Of 'tutorial.title')
Shot 'P14-07-harvest'
[void](Tap-Plot-In-Ring)
$deadline = (Get-Date).AddSeconds(20)
while ((Get-Date) -lt $deadline -and (Label-Of 'farm.action') -ne 'Harvest') { Start-Sleep -Milliseconds 700 }
Check 'harvest: the green button says Harvest' ((Label-Of 'farm.action') -eq 'Harvest') (Label-Of 'farm.action')
# SB-5: the text says "then press the green Harvest button", so that button is lit (second ring and an opening in the veil), not dimmed.
function Ring2-Around([string]$Id) { $m = Get-Map; $ring = $m.Controls['tutorial.ring.2']; $t = $m.Controls[$Id]; if (-not $ring -or -not $t) { return $false }; $cx = $t.X + $t.W / 2; $cy = $t.Y + $t.H / 2; return ($cx -ge $ring.X -and $cx -le $ring.X + $ring.W -and $cy -ge $ring.Y -and $cy -le $ring.Y + $ring.H) }
Check 'harvest: the Harvest button has its own ring, so it is lit under the veil' (Ring2-Around 'farm.action')
Shot 'P14-veil-harvest'
[void](Tap-Id 'farm.action' 1500)
Check 'satchel: picking a lettuce moves on to the satchel, with the ring on it' ((Wait-Step 'Your satchel' 8) -and (Ring-Around 'farm.hud.satchel')) (Label-Of 'tutorial.title')
Shot 'P14-08-satchel-step'
[void](Tap-Id 'farm.hud.satchel' 1500)
Check 'satchel: it opens and the message steps aside' ((Panel-Open 'satchel') -and -not (Has 'tutorial.card'))
Check 'satchel: the lettuce is inside' (@((Get-Map).Controls.Keys | Where-Object { $_ -like 'satchel.*' }).Count -gt 0)
Shot 'P14-09-satchel'
[void](Tap-Id 'satchel.close' 1200)

# ---- Stamina, the village ----
Check 'stamina: closing the satchel moves on to stamina, with the ring on the bar' ((Wait-Step 'Stamina' 8) -and (Ring-Around 'farm.hud.stamina')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)
Check 'village: it explains the map button (the village is for the real farm)' ((Title-Is 'The village') -and (Ring-Around 'farm.hud.map')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.hud.map' 900)
Check 'village: tapping the map in practice says it is for the real farm' (@((Get-Toasts) -match 'real farm').Count -gt 0)
[void](Tap-Id 'tutorial.next' 900)

# ---- Bed ----
Check 'moon: the moon has the ring round it' ((Title-Is 'Going to bed') -and (Ring-Around 'farm.moon')) (Label-Of 'tutorial.title')
Check 'moon: the veil is on while the moon is pointed at' (Veil-On)
[void](Tap-Id 'farm.moon' 1500)
Check 'moon: the end-of-day panel opens' (Panel-Open 'endofday')
[void](Tap-Id 'endofday.sleep' 2500)
Check 'sleep: Sleep goes to the morning summary' (Screen-Is 'morning')
[void](Tap-Id 'morning.start' 2000)
Check 'done: back on the practice farm, the last step hands over to the real farm' ((Wait-Step "That's the basics" 6) -and ((Label-Of 'tutorial.next') -eq 'Go to my farm')) (Label-Of 'tutorial.next')
Shot 'P14-10-done'

# ---- The real farm follows ----
[void](Tap-Id 'tutorial.next' 2500)
Check 'handover: Go to my farm opens the intro storybook' (Screen-Is 'intro') ((Get-Map).Screen)
[void](Tap-Id 'intro.skip' 3000)
Check 'handover: then the real farm opens with the arrival letter' (Panel-Open 'scene')
Read-Scene
Start-Sleep -Milliseconds 1200
Check 'real: the real farm has the story task, not the practice one' ((Label-Of 'farm.hud.task') -like '*Open up the cottage*') (Label-Of 'farm.hud.task')
Check 'real: the walkthrough is over, and does not run again' (-not (Has 'tutorial.card'))
$m = Get-Map
Check 'real: the real farm has its lots for sale back' (@($m.Controls.Keys | Where-Object { $_ -like 'farm.tag.lot.*' }).Count -gt 0)
Shot 'P14-11-real-farm'
Send-Debug 'setting tips on' 800
Send-Debug 'screen farm' 1200
Check 'real: no farm tip card (the practice taught it)' (-not (Panel-Open 'tip'))
Send-Debug 'screen satchel' 1500
Check 'real: no satchel tip card either' (-not (Panel-Open 'tip'))
Send-Debug 'closepanels' 500
Send-Debug 'setting tips off' 500

# ---- The practice never touched the real farm: a save and Continue prove it ----
Send-Debug 'screen menu' 1200
[void](Tap-Id 'menu.savequit' 2000)
[void](Tap-Id 'title.slot1.continue' 3000)
Check 'continue: after the practice, Continue goes straight to the real farm' ((Screen-Is 'farm') -and -not (Has 'tutorial.card') -and ((Label-Of 'farm.hud.task') -like '*Open up the cottage*')) (Label-Of 'farm.hud.task')

# ---- Replay from How to play ----
Send-Debug 'screen guide' 1500
Check 'replay: How to play offers the practice again' (Has 'guide.replay')
Shot 'P14-12-guide-replay'
[void](Tap-Id 'guide.replay' 3000)
Check 'replay: it starts the practice farm from the welcome' ((Screen-Is 'farm') -and (Title-Is 'Welcome to your farm') -and ((Label-Of 'farm.hud.task') -like 'Practice farm*')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.skip' 2500)
Check 'replay: skipping it goes back to the real farm, not the intro' ((Screen-Is 'farm') -and -not (Has 'tutorial.card') -and ((Label-Of 'farm.hud.task') -like '*Open up the cottage*')) (Label-Of 'farm.hud.task')

Send-Debug 'setting tips off' 400
Finish-Checks 'P14'
