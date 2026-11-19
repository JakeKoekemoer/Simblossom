# Phase 17 UI checks: the walkthrough card and its rules, from a brand-new farm made through the real New farm screen.
# A smaller card; a minimise button that turns it into a pill (and takes the grey veil away until it is opened again); Skip step on
# action steps; Skip tutorial that asks twice; playing the field work before its lessons never leaves the walkthrough stuck; the bench
# lesson lights Get up; and the card never sits over what a step on the map, the store, the counter or the upgrades points at.
#   .\scripts\ui\checks\P17-tutorial.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Title-Is([string]$Text) { (Label-Of 'tutorial.title') -eq $Text }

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
function Ring2-Around([string]$IdOrPrefix) { Ring-Around $IdOrPrefix 'tutorial.ring.2' }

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
Go-Step 24
Check 'bench: the worn-out step shows the nearly empty bar' ((Title-Is 'Worn out') -and ((Label-Of 'farm.hud.stamina') -like '*10 / 100*')) (Label-Of 'farm.hud.stamina')
[void](Tap-Id 'tutorial.next' 900)
Check 'bench: the next step asks for the bench' (Wait-Step 'The bench' 6) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.world.bench' 800)
Check 'bench: sitting down moves on to resting' (Wait-Step 'Rest a while' 30) (Label-Of 'tutorial.title')
Check 'bench: Get up is there, with its own ring, and not hidden under the veil' ((Has 'farm.bench.getup') -and (Ring-Around 'farm.bench.bar') -and (Ring2-Around 'farm.bench.getup'))
Shot 'P17-05-get-up'
[void](Tap-Id 'farm.bench.getup' 1200)

# ---- On the village screens the card never sits over what the step points at ----
Go-Step 29 'map'
Check 'store: on the map the card does not cover the General store' ((Title-Is 'The general store') -and (Not-Covered 'map.building.store')) (Label-Of 'tutorial.title')
Go-Step 30 'store'
Check 'store: in the conversation the card does not cover Buy seeds and supplies' ((Title-Is 'Seeds and supplies') -and (Not-Covered 'store.seeds')) (Label-Of 'tutorial.title')
Shot 'P17-06-store'
Go-Step 31 'counter'
Check 'counter: the card does not cover the Sell tab or the Buy tab' ((Title-Is 'Sell your crops') -and (Not-Covered 'counter.tab.sell') -and (Not-Covered 'counter.tab.buy')) (Label-Of 'tutorial.title')
Go-Step 32 'counter'
[void](Tap-Id 'counter.item.seed.carrot' 700)
Check 'counter: nor the carrot seeds or the Buy button' ((Title-Is 'Buy seeds') -and (Not-Covered 'counter.item.seed.carrot') -and (Not-Covered 'counter.buy')) (Label-Of 'tutorial.title')
Shot 'P17-07-counter'
Go-Step 35 'upgrades:bench'
Check 'upgrades: the card does not cover the Bench row or the green button' ((Title-Is 'Upgrade the bench') -and (Not-Covered 'upgrades.building.bench') -and (Not-Covered 'upgrades.book')) (Label-Of 'tutorial.title')
Go-Step 46 'marketstall'
Check 'market: the card does not cover the stall spaces' ((Title-Is 'Stock the stall') -and (Not-Covered 'stall.space0')) (Label-Of 'tutorial.title')
Send-Debug 'screen farm' 800

# ---- The store is usable with the card minimised ----
Go-Step 31 'counter'
[void](Tap-Id 'tutorial.collapse' 900)
Check 'minimised: on the counter only the pill is left, so nothing is covered' ((Has 'tutorial.expand') -and -not (Has 'tutorial.card') -and -not (Has 'tutorial.spotlight'))
[void](Tap-Id 'counter.tab.sell' 900)
Check 'minimised: the counter works underneath' (Has 'counter.tab.buy')
Shot 'P17-08-counter-minimised'

Send-Debug 'setting tips off' 400
Finish-Checks 'P17'
