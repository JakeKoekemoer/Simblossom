# Phase 14 UI checks: the guided walkthrough, from a brand-new farm made through the real New farm screen. Each step waits for
# the player to do the thing: drag, zoom, tap the cottage, close its card, clear, plant, water, go to bed. The ring must sit
# round what the step points at. Skip and Replay work. Tip cards stay away while it runs and come back afterwards.
#   .\scripts\ui\checks\P14-walkthrough.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Title-Is([string]$Text) { (Label-Of 'tutorial.title') -eq $Text }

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

function Read-Scene {
    for ($i = 0; $i -lt 10; $i++) {
        if (-not (Panel-Open 'scene')) { break }
        [void](Tap-Id 'scene.next' 700)
    }
}

Restart-App                       # tips off, so nothing else gets in the way
Send-Debug 'deleteslots' 1500
Send-Debug 'setting tips on' 600

# ---- A real new farm: New farm > Begin > intro > arrival letter ----
[void](Tap-Id 'title.slot1.new' 1200)
[void](Tap-Id 'newfarm.next' 900)
[void](Tap-Id 'newfarm.begin' 2500)
Check 'start: Begin opens the intro storybook, not the walkthrough' ((Screen-Is 'intro') -and -not (Has 'tutorial.card'))
[void](Tap-Id 'intro.skip' 2500)
Check 'start: the arrival letter comes before any coaching' ((Panel-Open 'scene') -and -not (Has 'tutorial.card'))
Read-Scene
Start-Sleep -Milliseconds 1200

# ---- 1 Welcome ----
Check 'welcome: the walkthrough starts by itself on a new farm' ((Has 'tutorial.card') -and (Title-Is 'Welcome to your farm')) (Label-Of 'tutorial.title')
Check 'welcome: it says which step it is' ((Label-Of 'tutorial.step') -eq 'STEP 1 OF 19') (Label-Of 'tutorial.step')
Check 'welcome: it can be skipped, and has a Next button' ((Has 'tutorial.skip') -and (Has 'tutorial.next'))
Check 'welcome: no tip card gets in the way' (-not (Panel-Open 'tip'))
Shot 'P14-01-welcome'
[void](Tap-Id 'tutorial.next' 900)

# ---- 2 Pan: the message is in the middle, and it waits ----
Check 'pan: the step asks the player to drag' (Title-Is 'Look around') (Label-Of 'tutorial.title')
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

# ---- 3 and 4 Zoom ----
Check 'zoom: the + button has the ring round it' (Ring-Around 'farm.hud.zoomin')
Shot 'P14-03-zoom-in'
[void](Tap-Id 'farm.hud.zoomin' 1200)
Check 'zoom: tapping + moves on to zooming out' (Wait-Step 'Zoom out' 5) (Label-Of 'tutorial.title')
Check 'zoom: the minus button has the ring round it' (Ring-Around 'farm.hud.zoomout')
[void](Tap-Id 'farm.hud.zoomout' 1200)

# ---- 5 The cottage: the camera flies there, the ring shows it, the player taps it ----
Check 'cottage: the step names the cottage' (Wait-Step 'Your cottage' 5) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500                                  # the camera is flying
Check 'cottage: the cottage is on screen with the ring round it' (Ring-Around 'farm.world.building:cottage')
Check 'cottage: the message card is not covering the cottage' (Not-Covered 'farm.world.building:cottage')
Shot 'P14-04-cottage'
[void](Tap-Id 'farm.world.building:cottage' 500)
$deadline = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $deadline -and -not (Panel-Open 'scene') -and -not (Has 'farm.card.close')) { Start-Sleep -Milliseconds 700 }
Check 'cottage: tapping it walks the farmer over; its scene plays first' ((Panel-Open 'scene') -or (Has 'farm.card.close'))
Read-Scene
Start-Sleep -Milliseconds 1000
Check 'card: then the cottage card step asks for it to be closed' (Wait-Step 'The cottage card' 5) (Label-Of 'tutorial.title')
Check 'card: the close button has the ring round it' (Ring-Around 'farm.card.close')
Shot 'P14-05-card'
[void](Tap-Id 'farm.card.close' 1200)

# ---- 7 and 8 The field and the tools ----
Check 'field: closing the card moves on; the camera shows the field' (Wait-Step 'Your first field' 5) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500
Shot 'P14-06-field'
[void](Tap-Id 'tutorial.next' 900)
Check 'tools: the dock has the ring round it' ((Title-Is 'Your tools') -and (Ring-Around 'farm.dock')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)

# ---- 9 to 14 Clear, plant, water ----
Check 'plot: the step asks for a weedy plot, and the ring is round one' ((Title-Is 'Choose a plot') -and (Ring-Around 'farm.world.plot:')) (Label-Of 'tutorial.title')
Check 'plot: the message card is not covering the plots' (Not-Covered 'farm.world.plot:')
Shot 'P14-07-plot'
$m = Get-Map; $ring = $m.Controls['tutorial.ring']
$plot = $m.Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' -and ($_.X + $_.W / 2) -ge $ring.X -and ($_.X + $_.W / 2) -le ($ring.X + $ring.W) -and ($_.Y + $_.H / 2) -ge $ring.Y -and ($_.Y + $_.H / 2) -le ($ring.Y + $ring.H) } | Select-Object -First 1
[void](Tap-Id $plot.Id 500)
Check 'clear: walking to the plot and arriving moves on to clearing' (Wait-Step 'Clear the weeds' 20) (Label-Of 'tutorial.title')
Check 'clear: the green button has the ring round it' (Ring-Around 'farm.action')
Shot 'P14-08-clear'
[void](Tap-Id 'farm.action' 1500)
Check 'seeds: clearing the plot moves on to picking seeds' (Wait-Step 'Pick your seeds' 8) (Label-Of 'tutorial.title')
Check 'seeds: the seeds tool has the ring round it' (Ring-Around 'farm.dock.seeds')
[void](Tap-Id 'farm.dock.seeds' 1000)
Check 'plant: choosing seeds moves on to planting' (Wait-Step 'Plant' 5) (Label-Of 'tutorial.title')
Check 'plant: the button says Plant' ((Label-Of 'farm.action') -eq 'Plant') (Label-Of 'farm.action')
[void](Tap-Id 'farm.action' 1500)
Check 'can: planting moves on to the watering can' (Wait-Step 'Pick the watering can' 8) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.dock.can' 1000)
Check 'water: choosing the can moves on to watering' (Wait-Step 'Water it' 5) (Label-Of 'tutorial.title')
Check 'water: the button says Water' ((Label-Of 'farm.action') -eq 'Water') (Label-Of 'farm.action')
Shot 'P14-09-water'
[void](Tap-Id 'farm.action' 1500)

# ---- 15 and 16 Stamina and the task chip ----
Check 'stamina: watering moves on to stamina, with the ring on the bar' ((Wait-Step 'Stamina' 8) -and (Ring-Around 'farm.hud.stamina')) (Label-Of 'tutorial.title')
Shot 'P14-10-stamina'
[void](Tap-Id 'tutorial.next' 900)
Check 'task: the task chip has the ring round it' ((Title-Is 'What to do next') -and (Ring-Around 'farm.hud.task')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)

# ---- 17 and 18 Bed ----
Check 'moon: the moon has the ring round it' ((Title-Is 'Going to bed') -and (Ring-Around 'farm.moon')) (Label-Of 'tutorial.title')
Shot 'P14-11-moon'
[void](Tap-Id 'farm.moon' 1500)
Check 'moon: the end-of-day panel opens' (Panel-Open 'endofday')
[void](Tap-Id 'endofday.sleep' 2500)
Check 'sleep: Sleep goes to the morning summary' (Screen-Is 'morning')
[void](Tap-Id 'morning.start' 2000)
Check 'done: back on the farm, the last step says that is the basics' (Wait-Step "That's the basics" 6) (Label-Of 'tutorial.title')
Check 'done: the last step says Finish' ((Label-Of 'tutorial.next') -eq 'Finish') (Label-Of 'tutorial.next')
Shot 'P14-12-done'
[void](Tap-Id 'tutorial.next' 1200)
Check 'done: Finish ends it, and the coach is gone' (-not (Has 'tutorial.card'))

# ---- Afterwards: tip cards come back, except the ones it already taught ----
Send-Debug 'screen farm' 1200
Check 'after: no tip card for the farm (the walkthrough taught it)' (-not (Panel-Open 'tip'))
Send-Debug 'screen satchel' 1500
Check 'after: other places still get their tip card (the satchel)' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'Your satchel') (Label-Of 'tip.title')
[void](Tap-Id 'tip.gotit' 800)
Send-Debug 'closepanels' 500

# ---- Skip and replay ----
Send-Debug 'screen farm' 1200
Send-Debug 'tutorial start' 1500
Check 'skip: starting it again shows step 1' ((Has 'tutorial.card') -and (Title-Is 'Welcome to your farm')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.skip' 1200)
Check 'skip: Skip removes it' (-not (Has 'tutorial.card'))
Send-Debug 'screen guide' 1500
Check 'replay: How to play offers to replay the walkthrough' (Has 'guide.replay')
Shot 'P14-13-guide-replay'
[void](Tap-Id 'guide.replay' 2000)
Check 'replay: it goes to the farm and starts from the welcome' ((Screen-Is 'farm') -and (Title-Is 'Welcome to your farm')) (Label-Of 'tutorial.title')

# ---- Tips off hides it ----
Send-Debug 'setting tips off' 1200
Check 'switch: with Tips off the coach steps aside' (-not (Has 'tutorial.card'))
Send-Debug 'setting tips on' 1200
Check 'switch: with Tips on it is back where it was' ((Has 'tutorial.card') -and (Title-Is 'Welcome to your farm')) (Label-Of 'tutorial.title')

Send-Debug 'setting tips off' 400
Finish-Checks 'P14'
