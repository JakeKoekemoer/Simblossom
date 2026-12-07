# Phase 17 UI checks: the walkthrough card and its rules, from a brand-new farm made through the real New farm screen.
# A smaller card; a minimise button that turns it into a pill (and takes the grey veil away until it is opened again); Skip step on
# action steps; Skip tutorial that asks twice; playing the field work before its lessons never leaves the walkthrough stuck; the bench
# lesson lights Get up; the card never sits over what a step on the map, the store, the counter or the upgrades points at; the card starts
# minimised on the shop screens; one thing is lit at a time; a pill stays on every screen and takes the player back; the pond is clear of the card.
#   .\scripts\ui\checks\P17-tutorial.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Title-Is([string]$Text) { $pill = Label-Of 'tutorial.expand'; ((Label-Of 'tutorial.title') -eq $Text) -or ($pill -like "* $([char]0xB7) $Text") -or ($pill -like "*: $Text") }   # the card, or the pill when the message is minimised

function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 } while ((Get-Date) -lt $deadline)
    return $false
}

function Wait-Step([string]$Title, [int]$Seconds = 12) { Wait-Until { Title-Is $Title } $Seconds }

# True when the middle of a control (or of the first control whose id starts with the prefix) sits inside the first (or second) ring.
function Ring-Around([string]$IdOrPrefix, [string]$RingId = 'tutorial.ring') {
    $m = Get-Map
    $ring = $m.Controls[$RingId]
    if (-not $ring) { return $false }
    foreach ($t in @($m.Controls.Values | Where-Object { $_.Id -eq $IdOrPrefix -or $_.Id -like "$IdOrPrefix*" })) {
        $cx = $t.X + $t.W / 2; $cy = $t.Y + $t.H / 2
        if ($cx -ge $ring.X - 40 -and $cx -le $ring.X + $ring.W + 40 -and $cy -ge $ring.Y - 40 -and $cy -le $ring.Y + $ring.H + 40) { return $true }
    }
    return $false
}

# True when the middle of the control is NOT under the message card (what the step points at must be seen, not hidden by the card).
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

# Opens the card when the step started minimised (a shop screen), so what it covers can be checked.
function Open-Card { if (Has 'tutorial.expand') { [void](Tap-Id 'tutorial.expand' 900) } }

# Jumps to a walkthrough step from the farm, then opens a screen on top (when given), and waits for the card to settle.
function Go-Step([int]$N, [string]$Screen = '') {
    Send-Debug 'screen farm' 1200
    Send-Debug "tutorial $N" 1200
    if ($Screen) { Send-Debug "screen $Screen" 1800 } else { Start-Sleep -Milliseconds 1500 }
}

Restart-App
Send-Debug 'deleteslots' 1500
Begin-Practice

# ---- The card is smaller, and says only what it needs to ----
$m = Get-Map
$card = $m.Controls['tutorial.card']
Check 'card: it is under 40 percent of the screen width' ($card -and $card.W -lt 0.40 * $m.ViewW) "card w=$($card.W) view w=$($m.ViewW)"
Check 'card: there is no "Your turn" line' (-not (Has 'tutorial.hint'))
Check 'card: an information step has Next, a minimise button and no Skip step' ((Has 'tutorial.next') -and (Has 'tutorial.collapse') -and -not (Has 'tutorial.skipstep'))
Shot 'P17-01-card'

# ---- Skip tutorial asks twice ----
[void](Tap-Id 'tutorial.skip' 700)
Check 'skip tutorial: the first tap only asks to tap again' (((Label-Of 'tutorial.skip') -eq 'Tap again to skip all') -and (Has 'tutorial.card')) (Label-Of 'tutorial.skip')
Start-Sleep -Seconds 5
Check 'skip tutorial: left alone, the button goes back to normal' (((Label-Of 'tutorial.skip') -eq 'Skip tutorial') -and (Has 'tutorial.card')) (Label-Of 'tutorial.skip')

# ---- Minimise and open ----
[void](Tap-Id 'tutorial.collapse' 900)
Check 'minimise: the card becomes a pill' ((Has 'tutorial.expand') -and -not (Has 'tutorial.card'))
[void](Tap-Id 'tutorial.expand' 900)
Check 'minimise: tapping the pill opens the card again' ((Has 'tutorial.card') -and -not (Has 'tutorial.expand'))
[void](Tap-Id 'tutorial.next' 900)

# ---- Zoom: minimising keeps the ring and drops the veil, and stays minimised from step to step ----
$card = (Get-Map).Controls['tutorial.card']
$mx = [int]($card.X + $card.W / 2)
& $SbAdb shell input swipe $mx 540 ($mx - 500) 540 350
Check 'zoom: dragging the farm moves on to zoom in' (Wait-Step 'Zoom in' 6) (Label-Of 'tutorial.title')
Check 'zoom: the veil is on and the + button has the ring' ((Has 'tutorial.spotlight') -and (Ring-Around 'farm.hud.zoomin'))
[void](Tap-Id 'tutorial.collapse' 900)
Check 'minimise: the grey veil goes, the ring stays' ((-not (Has 'tutorial.spotlight')) -and (Has 'tutorial.ring') -and (Has 'tutorial.expand') -and (Ring-Around 'farm.hud.zoomin'))
Shot 'P17-02-minimised'
[void](Tap-Id 'farm.hud.zoomin' 1300)
Check 'minimise: it stays minimised on the next step, and the pill names that step' ((Has 'tutorial.expand') -and -not (Has 'tutorial.card') -and ((Label-Of 'tutorial.expand') -like '*Zoom out*')) (Label-Of 'tutorial.expand')
Check 'minimise: still no veil, and the ring is on the minus button' ((-not (Has 'tutorial.spotlight')) -and (Ring-Around 'farm.hud.zoomout'))
[void](Tap-Id 'tutorial.expand' 900)
Check 'minimise: opening the pill brings back the card and the veil' ((Title-Is 'Zoom out') -and (Has 'tutorial.spotlight'))

# ---- Skip step ----
Check 'skip step: an action step has Skip step and no Next' ((Has 'tutorial.skipstep') -and -not (Has 'tutorial.next'))
Shot 'P17-03-skip-step'
[void](Tap-Id 'tutorial.skipstep' 1300)
Check 'skip step: it moves on one step' (Wait-Step 'Your cottage' 6) (Label-Of 'tutorial.title')

# ---- Playing ahead: the whole plot job done before its lessons ----
Send-Debug 'walk plot:A3' 500
Check 'ahead: the farmer walks to a weedy plot and the green button says Clear' (Wait-Until { (Label-Of 'farm.action') -eq 'Clear' } 30) (Label-Of 'farm.action')
Start-Sleep -Seconds 10   # the farmer must be there before the tool changes: the job waits for the arrival and uses the tool chosen then
[void](Tap-Id 'farm.action' 800)
Check 'ahead: the plot is cleared' (Wait-Until { (Label-Of 'farm.world.plot:A3') -eq 'Empty plot' } 40) (Label-Of 'farm.world.plot:A3')
[void](Tap-Id 'farm.dock.seeds' 900)
[void](Tap-Id 'farm.action' 800)
Check 'ahead: the plot is planted' (Wait-Until { (Label-Of 'farm.world.plot:A3') -like 'Plot with*' } 20) (Label-Of 'farm.world.plot:A3')
[void](Tap-Id 'farm.dock.can' 900)
[void](Tap-Id 'farm.action' 1500)
Send-Debug 'walk plot:A1' 500
Start-Sleep -Seconds 12
[void](Tap-Id 'farm.dock.basket' 900)
[void](Tap-Id 'farm.action' 800)
Check 'ahead: the ripe lettuce is picked' (Wait-Until { (Label-Of 'farm.world.plot:A1') -eq 'Empty plot' } 30) (Label-Of 'farm.world.plot:A1')
Check 'ahead: none of that was the cottage, so the cottage step still waits' (Title-Is 'Your cottage') (Label-Of 'tutorial.title')
Send-Debug 'walk building:cottage' 500
Check 'ahead: reaching the cottage moves on to its card' (Wait-Step 'The cottage card' 30) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.card.close' 1200)
Check 'ahead: the field step is an information step and waits for Next' (Wait-Step 'Your first field' 6) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)
Check 'ahead: so is the tools step' (Title-Is 'Your tools') (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 1200)
Check 'ahead: the lessons already done are passed, so the walkthrough lands on the plot card (not stuck on Choose a plot)' (Wait-Step 'How is it growing?' 8) (Label-Of 'tutorial.title')
Shot 'P17-04-played-ahead'

# ---- The bench lesson lights Get up ----
Go-Step 28
Check 'bench: the worn-out step shows the nearly empty bar' ((Title-Is 'Worn out') -and ((Label-Of 'farm.hud.stamina') -like '*10 / 100*')) (Label-Of 'farm.hud.stamina')
[void](Tap-Id 'tutorial.next' 900)
Check 'bench: the next step asks for the bench' (Wait-Step 'The bench' 6) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.world.bench' 800)
Check 'bench: sitting down moves on to resting' (Wait-Step 'Rest a while' 30) (Label-Of 'tutorial.title')
Check 'bench: Get up is there and is the one thing lit, not hidden under the veil' ((Has 'farm.bench.getup') -and (Ring-Around 'farm.bench.getup') -and -not (Ring-Around 'farm.bench.bar'))
Shot 'P17-05-get-up'
[void](Tap-Id 'farm.bench.getup' 1200)

# ---- The store: the message minimises itself, and the pill follows the player ----
Go-Step 33 'map'
Check 'store: on the map the card does not cover the General store' ((Title-Is 'The general store') -and (Not-Covered 'map.building.store')) (Label-Of 'tutorial.title')
Go-Step 34 'store'
Check 'store: on the store screen the message is already minimised (a pill, no card, no veil)' ((Has 'tutorial.expand') -and -not (Has 'tutorial.card') -and -not (Has 'tutorial.spotlight')) (Label-Of 'tutorial.expand')
Check 'store: the pill names the step and the ring is on Buy seeds and supplies' ((Title-Is 'Seeds and supplies') -and (Ring-Around 'store.seeds')) (Label-Of 'tutorial.expand')
Shot 'P17-06-store'
Open-Card
Check 'store: opened, the card does not cover Buy seeds and supplies' ((Has 'tutorial.card') -and (Not-Covered 'store.seeds')) (Label-Of 'tutorial.title')

# ---- The counter: one highlight at a time ----
Go-Step 35 'counter'
Open-Card
Check 'counter: the card does not cover the Sell tab or the Buy tab' ((Title-Is 'Sell your crops') -and (Not-Covered 'counter.tab.sell') -and -not (Has 'tutorial.ring.2')) (Label-Of 'tutorial.title')
Check 'counter: only the Sell tab is lit at first (the Sell all buttons come once the tab is open)' ((Ring-Around 'counter.tab.sell') -and -not (Ring-Around 'counter.tab.buy'))
[void](Tap-Id 'counter.tab.sell' 900)
Check 'counter: with the Sell tab open the one ring is on a Sell all button, not on both' ((Ring-Around 'counter.sellall.') -and -not (Ring-Around 'counter.tab.sell') -and -not (Has 'tutorial.ring.2'))
Shot 'P17-07-counter-sell'

Go-Step 37 'counter'
Open-Card
Check 'counter: the carrot seeds are the one lit thing, and the card does not cover them' ((Title-Is 'Add carrot seeds') -and (Ring-Around 'counter.item.seed.carrot') -and (Not-Covered 'counter.item.seed.carrot')) (Label-Of 'tutorial.title')
[void](Tap-Id 'counter.item.seed.carrot' 900)
Check 'counter: once the seeds are in the basket the ring moves to the Buy button, which the card does not cover' ((Wait-Step 'Buy' 6) -and (Ring-Around 'counter.buy') -and (Not-Covered 'counter.buy') -and -not (Ring-Around 'counter.item.seed.carrot'))
Shot 'P17-08-counter-buy'

# ---- Walking away from the step leaves a pill that takes the player back ----
Send-Debug 'screen store' 1500
Check 'away: on another screen only a pill is left, at the bottom, saying it goes back' ((Has 'tutorial.expand') -and -not (Has 'tutorial.card') -and -not (Has 'tutorial.ring') -and -not (Has 'tutorial.spotlight') -and ((Label-Of 'tutorial.expand') -like '*Back to the tutorial*')) (Label-Of 'tutorial.expand')
Shot 'P17-09-away'
[void](Tap-Id 'tutorial.expand' 1800)
Check 'away: tapping the pill goes back to the counter, where the step is lit again' ((Screen-Is 'counter') -and (Title-Is 'Buy') -and (Ring-Around 'counter.buy')) ((Get-Map).Screen)
Send-Debug 'screen farm' 1200
Check 'away: on the farm the pill is there too, and tapping it opens the counter' ((Has 'tutorial.expand') -and ((Label-Of 'tutorial.expand') -like '*Back to the tutorial*')) (Label-Of 'tutorial.expand')
[void](Tap-Id 'tutorial.expand' 1800)
Check 'away: it lands on the counter' (Screen-Is 'counter') ((Get-Map).Screen)

# ---- The way home lights the back button on every screen ----
Go-Step 39 'counter'
Check 'back: on the counter the ring is on its back button' (Ring-Around 'counter.back')
Send-Debug 'screen store' 1500
Check 'back: on the store screen it is on Leave' (Ring-Around 'store.leave')
Send-Debug 'screen map' 1500
Check 'back: on the map it is on the close button' (Ring-Around 'map.close')
Shot 'P17-10-map-back'
Send-Debug 'screen farm' 1200

# ---- Upgrades ----
Go-Step 43 'upgrades:bench'
Open-Card
Check 'upgrades: the card does not cover the Bench row or the green button, and only the green button is lit' ((Title-Is 'Book the upgrade') -and (Not-Covered 'upgrades.building.bench') -and (Not-Covered 'upgrades.book') -and (Ring-Around 'upgrades.book') -and -not (Ring-Around 'upgrades.building.bench')) (Label-Of 'tutorial.title')
Go-Step 44 'upgrades:bench'
Check 'upgrades: after booking, the ring is on the back button' (Ring-Around 'upgrades.back')
Send-Debug 'screen farm' 1000

# ---- Fishing and the market are explained ----
Go-Step 45
Start-Sleep -Milliseconds 3000
Check 'pond: the pond is not under the message (the camera has room past the edge of the farm)' ((Title-Is 'Time to fish') -and (Not-Covered 'farm.world.pond')) (Label-Of 'tutorial.title')
Shot 'P17-11-pond'
Go-Step 47
Check 'fishing: waiting for a bite lights the round button and says what is coming' ((Title-Is 'Wait for a bite') -and ((Label-Of 'tutorial.text') -like '*bite*')) (Label-Of 'tutorial.text')
Go-Step 48
Check 'fishing: landing the fish explains holding the button to keep the fish in the green zone' ((Title-Is 'Land the fish') -and ((Label-Of 'tutorial.text') -like '*Hold*green zone*fish*bar*')) (Label-Of 'tutorial.text')
Shot 'P17-12-reel'
Go-Step 55 'marketstall'
Open-Card
Check 'market: the card does not cover the stall spaces' ((Title-Is 'Stock the stall') -and (Not-Covered 'stall.space0')) (Label-Of 'tutorial.title')
Send-Debug 'screen farm' 800

# ---- The store is usable with the card minimised by hand ----
Go-Step 35 'counter'
Open-Card
[void](Tap-Id 'tutorial.collapse' 900)
Check 'minimised: on the counter only the pill is left, so nothing is covered' ((Has 'tutorial.expand') -and -not (Has 'tutorial.card') -and -not (Has 'tutorial.spotlight'))
[void](Tap-Id 'counter.tab.sell' 900)
Check 'minimised: the counter works underneath' (Has 'counter.tab.buy')
Shot 'P17-14-counter-minimised'

Send-Debug 'setting tips off' 400
Finish-Checks 'P17'
