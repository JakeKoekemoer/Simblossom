# Phase 14 and 16 UI checks: the practice farm and its guided walkthrough, from a brand-new farm made through the real New farm screen.
# Begin puts the player on a separate practice farm (no story, no lots, no debris, never saved, starting on a Friday) where each step waits for them
# to do the thing, and the walkthrough teaches the whole game: drag, zoom, the cottage, clear, plant, water, the plot details card, pick, the satchel,
# a bird bath, the bench, the store (sell and buy), upgrading the bench, fishing, the night, the Saturday market, and a second night. The ring must sit
# round what the step points at and the message card must never hide it. At the end the real farm follows: intro storybook, arrival letter, first task.
# Closing the app in the middle starts the practice again; How to play can replay it; the real farm is never touched.
#   .\scripts\ui\checks\P14-walkthrough.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Title-Is([string]$Text) { $pill = Label-Of 'tutorial.expand'; ((Label-Of 'tutorial.title') -eq $Text) -or ($pill -like "* $([char]0xB7) $Text") -or ($pill -like "*: $Text") }   # the card, or the pill when the message is minimised
function Veil-On { Has 'tutorial.spotlight' }   # the light grey veil over everything except what the step points at

# True when the middle of a control (or of any control whose id starts with the prefix) sits inside the gold ring (the first by default, or the second
# ring, which only the fishing step lights, P20).
function Ring-Around([string]$IdOrPrefix, [string]$RingId = 'tutorial.ring') {
    $m = Get-Map
    $ring = $m.Controls[$RingId]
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

# Taps the first control whose id starts with the prefix.
function Tap-Prefix([string]$Prefix, [int]$WaitMs = 700) {
    $c = (Get-Map).Controls.Values | Where-Object { $_.Id -like "$Prefix*" } | Select-Object -First 1
    if (-not $c) { return $false }
    return (Tap-Id $c.Id $WaitMs)
}

# Taps whichever control whose id starts with the prefix sits inside the ring.
function Tap-In-Ring([string]$Prefix) {
    $m = Get-Map; $ring = $m.Controls['tutorial.ring']
    if (-not $ring) { return $false }
    $c = $m.Controls.Values | Where-Object { $_.Id -like "$Prefix*" -and ($_.X + $_.W / 2) -ge $ring.X -and ($_.X + $_.W / 2) -le ($ring.X + $ring.W) -and ($_.Y + $_.H / 2) -ge $ring.Y -and ($_.Y + $_.H / 2) -le ($ring.Y + $ring.H) } | Select-Object -First 1
    if ($c) { [void](Tap-Id $c.Id 500) }
    return [bool]$c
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
Next-To-Look 900
Finish-Look 3000
Check 'begin: Begin opens the practice farm, not the intro storybook' ((Screen-Is 'farm') -and (Has 'tutorial.card')) ((Get-Map).Screen)
Check 'begin: it shows the walkthrough even though Tips are off' ((Label-Of 'tutorial.title') -like 'Welcome to Grandpa*s farm') (Label-Of 'tutorial.title')
Check 'begin: the task chip says this is practice' ((Label-Of 'farm.hud.task') -like 'Practice farm*') (Label-Of 'farm.hud.task')
Check 'begin: no arrival letter, no story scene' (-not (Panel-Open 'scene'))
$m = Get-Map
Check 'begin: no lots for sale and no debris clutter the practice farm' (@($m.Controls.Keys | Where-Object { $_ -like 'farm.world.lot:*' -or $_ -like 'farm.world.debris:*' }).Count -eq 0)
Check 'welcome: it says which step it is' ((Label-Of 'tutorial.step') -eq 'STEP 1 OF 62') (Label-Of 'tutorial.step')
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
Check 'continue: a farm that has not had its practice starts it again' ((Screen-Is 'farm') -and ((Label-Of 'tutorial.title') -like 'Welcome to Grandpa*s farm')) (Label-Of 'tutorial.title')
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
Check 'field: the field is there to practise on (plots in view)' (@((Get-Map).Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' }).Count -ge 1)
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

# ---- The growth card: the plot you just watered, and what its Growth bar means ----
Check 'details: watering moves on to the plot card, with the ring on Details' ((Wait-Step 'How is it growing?' 8) -and (Ring-Around 'farm.action')) (Label-Of 'tutorial.title')
Shot 'P14-details'
[void](Use-Action 'farm.plotcard.details' 1500)
Check 'growth: Details opens the plot card and the growth step shows over it' ((Panel-Open 'plotdetails') -and (Wait-Step 'The growth bar' 6)) (Label-Of 'tutorial.title')
Check 'growth: the ring is round the Growth bar' (Ring-Around 'plotdetails.bar.growth')
Check 'growth: the message does not hide the Growth bar words' (Not-Covered 'plotdetails.bar.growth')
Shot 'P14-growth'
[void](Tap-Id 'tutorial.next' 900)
[void](Tap-Id 'plotdetails.close' 1000)

# ---- Harvest, then more crops arrive with the satchel step ----
Check 'basket: the harvest step has the ring on the basket tool' ((Wait-Step 'Time to harvest' 8) -and (Ring-Around 'farm.dock.basket')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.dock.basket' 1000)
Check 'harvest: choosing the basket asks for a ripe plot, with the ring round one' ((Wait-Step 'Pick a lettuce' 5) -and (Ring-Around 'farm.world.plot:')) (Label-Of 'tutorial.title')
[void](Tap-In-Ring 'farm.world.plot:')
$deadline = (Get-Date).AddSeconds(20)
while ((Get-Date) -lt $deadline -and (Label-Of 'farm.action') -ne 'Harvest') { Start-Sleep -Milliseconds 700 }
Check 'harvest: the green button says Harvest' ((Label-Of 'farm.action') -eq 'Harvest') (Label-Of 'farm.action')
Check 'harvest: once a plot is chosen the one ring moves from the plot to the green Harvest button' ((Ring-Around 'farm.action') -and -not (Ring-Around 'farm.world.plot:'))
[void](Tap-Id 'farm.action' 1500)
Check 'satchel: picking a lettuce moves on to the satchel, with the ring on it' ((Wait-Step 'Your satchel' 8) -and (Ring-Around 'farm.hud.satchel')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.hud.satchel' 1500)
Check 'satchel: it opens and the message steps aside' ((Panel-Open 'satchel') -and -not (Has 'tutorial.card'))
Shot 'P14-satchel'
[void](Tap-Id 'satchel.close' 1200)

# ---- 0.2.0: Grandpa's lettuce salad ----
Check 'cook: closing the satchel points at the cottage' ((Wait-Step 'Something to eat' 8) -and (Ring-Around 'farm.world.building:cottage')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.world.building:cottage' 800)
Check 'cook: the cottage card offers Cook, with the ring on it' ((Wait-Step 'Into the kitchen' 20) -and (Ring-Around 'farm.action')) (Label-Of 'tutorial.title')
Shot 'P23-60-cook-card'
[void](Use-Action 'farm.card.kitchen' 2000)
Check 'cook: the kitchen opens with the salad lesson' (Title-Is 'A lettuce salad') (Label-Of 'tutorial.title')
Shot 'P23-61-cook-salad'
[void](Tap-Id 'kitchen.cook1' 1500)
Check 'cook: one salad moves the lesson on' (Title-Is 'Lovely') (Label-Of 'tutorial.title')
Shot 'P23-62-cook-done'
[void](Tap-Id 'kitchen.back' 1500)

# ---- Decoration: a bird bath is given, then placed ----
Check 'charm: closing the satchel moves on, with the ring on the charm pill' ((Wait-Step 'Make it pretty' 8) -and (Ring-Around 'farm.hud.charm')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)
Check 'decor: the step asks for an empty decor spot, with the ring round one' ((Wait-Step 'Pick a spot' 6) -and (Ring-Around 'farm.world.decor:')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500
Check 'decor: the message is not covering the decor spot' (Not-Covered 'farm.world.decor:')
Shot 'P14-decor-spot'
[void](Tap-In-Ring 'farm.world.decor:')
Check 'decor: walking there opens the sheet, and the ring is on Place' ((Wait-Step 'Place it' 25) -and (Ring-Around 'farm.decor.place.bird_bath')) (Label-Of 'tutorial.title')
Shot 'P14-decor-place'
[void](Tap-Id 'farm.decor.place.bird_bath' 1500)
Check 'decor: placing the bird bath moves on to the charm' ((Wait-Step 'Charm went up' 8) -and (Ring-Around 'farm.hud.charm')) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)

# ---- Worn out, the bench, and rest ----
Check 'worn-out: the stamina is nearly empty' ((Wait-Step 'Worn out' 6) -and ((Label-Of 'farm.hud.stamina') -like '*10 / 100*')) (Label-Of 'farm.hud.stamina')
Shot 'P14-worn-out'
[void](Tap-Id 'tutorial.next' 900)
Check 'bench: the step asks for the bench, with the ring round it' ((Wait-Step 'The bench' 6) -and (Ring-Around 'farm.world.bench')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500
Check 'bench: the message is not covering the bench' (Not-Covered 'farm.world.bench')
Shot 'P14-bench'
[void](Tap-Id 'farm.world.bench' 800)
Check 'bench: walking to it and sitting moves on to resting, with the one ring on Get up' ((Wait-Step 'Rest a while' 30) -and (Ring-Around 'farm.bench.getup')) (Label-Of 'tutorial.title')
Shot 'P14-resting'
Check 'bench: the bar fills and the step moves on to Get up' (Wait-Step 'Back on your feet' 60) (Label-Of 'tutorial.title')
Check 'bench: the ring is on Get up' (Ring-Around 'farm.bench.getup')
[void](Tap-Id 'farm.bench.getup' 1200)

# ---- The village: the store, selling and buying ----
Check 'village: it asks for the map, with the ring on it' ((Wait-Step 'To the village' 8) -and (Ring-Around 'farm.hud.map')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.hud.map' 1500)
Check 'village: the map opens (the practice farm has the village now)' (Screen-Is 'map') ((Get-Map).Screen)
Check 'store: the step shows on the map, with the ring on the General store' ((Wait-Step 'The general store' 6) -and (Has 'tutorial.card')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 1000
Check 'store: the ring is round the store' (Ring-Around 'map.building.store')
Check 'clear (P20): the card is not over the ring: store: the ring is round the store' (Card-Clear)
Shot 'P14-map-store'
[void](Tap-Id 'map.building.store' 1200)
Check 'store: once its card is open the one ring moves to Go to the store' ((Ring-Around 'map.card.go') -and -not (Ring-Around 'map.building.store'))
Check 'clear (P20): the card is not over the ring: store: once its card is open the one ring moves to Go to the' (Card-Clear)
[void](Tap-Id 'map.card.go' 1500)
Check 'counter: on the store screen the message minimises itself, out of the way of the shop' ((Screen-Is 'store') -and (Has 'tutorial.expand') -and -not (Has 'tutorial.card')) ((Label-Of 'tutorial.expand'))
Check 'counter: the pill names the step, and the ring is on Buy seeds and supplies' ((Title-Is 'Seeds and supplies') -and (Ring-Around 'store.seeds')) (Label-Of 'tutorial.expand')
Check 'clear (P20): the card is not over the ring: counter: the pill names the step, and the ring is on Buy see' (Card-Clear)
Check 'counter: the lease button is not offered on the practice farm' (-not (Has 'store.lease'))
Shot 'P14-store'
[void](Tap-Id 'store.seeds' 1500)
Check 'sell: the counter step is minimised too, and the ring is on the Sell tab' ((Screen-Is 'counter') -and (Title-Is 'Sell your crops') -and (Has 'tutorial.expand') -and (Ring-Around 'counter.tab.sell')) (Label-Of 'tutorial.expand')
Check 'clear (P20): the card is not over the ring: sell: the counter step is minimised too, and the ring is on ' (Card-Clear)

# Walking away from the step: the pill stays on every screen and takes the player back.
[void](Tap-Id 'counter.back' 1200)
Check 'away: leaving the counter, a pill stays at the bottom and says it goes back to the step' ((Screen-Is 'store') -and (Has 'tutorial.expand') -and -not (Has 'tutorial.card') -and ((Label-Of 'tutorial.expand') -like '*Back to the tutorial*Sell your crops*')) (Label-Of 'tutorial.expand')
Check 'away: no ring and no grey veil while the player is somewhere else' ((-not (Has 'tutorial.ring')) -and (-not (Veil-On)))
Shot 'P14-away'
[void](Tap-Id 'tutorial.expand' 1500)
Check 'away: tapping the pill goes back to the counter, where the step shows again' ((Screen-Is 'counter') -and (Title-Is 'Sell your crops')) ((Get-Map).Screen)
[void](Tap-Id 'counter.tab.sell' 1200)
Check 'sell: with the Sell tab open the one ring moves to a Sell all button' ((Ring-Around 'counter.sellall.') -and -not (Ring-Around 'counter.tab.sell')) ''
Check 'clear (P20): the card is not over the ring: sell: with the Sell tab open the one ring moves to a Sell al' (Card-Clear)
Shot 'P14-sell'
$coinsBefore = (Label-Of 'counter.coins')
[void](Tap-Prefix 'counter.sellall.' 900)
Check 'sell: once the stack is chosen the one ring moves to the Sell button' ((Wait-Step 'Sell your crops' 4) -and (Ring-Around 'counter.sell.confirm') -and -not (Ring-Around 'counter.sellall.'))
[void](Tap-Id 'counter.sell.confirm' 1500)
Check 'sell: selling a stack moves on to going back to Buy' (Wait-Step 'Back to Buy' 6) (Label-Of 'tutorial.title')
Check 'sell: the store paid for it on a weekday' ((Label-Of 'counter.coins') -ne $coinsBefore) "$coinsBefore -> $(Label-Of 'counter.coins')"
Check 'buy: the ring is on the Buy tab' (Ring-Around 'counter.tab.buy')
Check 'clear (P20): the card is not over the ring: buy: the ring is on the Buy tab' (Card-Clear)
[void](Tap-Id 'counter.tab.buy' 1000)
Check 'buy: next the carrot seeds are lit, and only they' ((Wait-Step 'Add carrot seeds' 6) -and (Ring-Around 'counter.item.seed.carrot') -and -not (Ring-Around 'counter.tab.buy'))
Check 'clear (P20): the card is not over the ring: buy: next the carrot seeds are lit, and only they' (Card-Clear)
[void](Tap-Id 'counter.item.seed.carrot' 800)
Check 'buy: once the seeds are in the basket the one ring moves to the Buy button, which the message does not cover' ((Wait-Step 'Buy' 6) -and (Ring-Around 'counter.buy') -and (Not-Covered 'counter.buy') -and -not (Ring-Around 'counter.item.seed.carrot'))
Check 'clear (P20): the card is not over the ring: buy: once the seeds are in the basket the one ring moves to ' (Card-Clear)
Shot 'P14-buy'
[void](Tap-Id 'counter.buy' 1500)
Check 'shop-back: buying moves on to the way home, with the ring on the counter back button and no Got it' ((Wait-Step 'Back to the farm' 6) -and (Ring-Around 'counter.back') -and (Veil-On) -and -not (Has 'tutorial.next'))
Check 'clear (P20): the card is not over the ring: shop-back: buying moves on to the way home, with the ring on' (Card-Clear)
Shot 'P14-shop-back'
[void](Tap-Id 'counter.back' 1000)
Check 'shop-back: on the store screen the ring is on its leave button' (Ring-Around 'store.leave')
Check 'clear (P20): the card is not over the ring: shop-back: on the store screen the ring is on its leave butt' (Card-Clear)
[void](Tap-Id 'store.leave' 1000)
Check 'shop-back: on the map the ring is on its close button' (Ring-Around 'map.close')
Check 'clear (P20): the card is not over the ring: shop-back: on the map the ring is on its close button' (Card-Clear)
[void](Tap-Id 'map.close' 1500)
Check 'home: the back buttons lead to the farm' (Screen-Is 'farm') ((Get-Map).Screen)

# ---- Upgrade the bench ----
Check 'upgrade: back on the farm the card is open again, pointing at the cottage' ((Wait-Step 'Upgrades' 8) -and (Has 'tutorial.card') -and (Ring-Around 'farm.world.building:cottage')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500
[void](Tap-Id 'farm.world.building:cottage' 800)
$deadline = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $deadline -and -not (Action-Offered 'farm.card.upgrades' 'Upgrades')) { Start-Sleep -Milliseconds 700 }
Check 'upgrade: with the cottage card open the one ring moves to Upgrades' ((Wait-Step 'Open Upgrades' 8) -and (Ring-Around 'farm.action')) (Label-Of 'tutorial.title')
[void](Use-Action 'farm.card.upgrades' 1500)
Check 'upgrade: the upgrades screen starts with the message minimised, and the ring on the Bench row' ((Screen-Is 'upgrades') -and (Has 'tutorial.expand') -and (Title-Is 'Pick the bench') -and (Ring-Around 'upgrades.building.bench')) (Label-Of 'tutorial.expand')
Check 'clear (P20): the card is not over the ring: upgrade: the upgrades screen starts with the message minimis' (Card-Clear)
[void](Tap-Id 'upgrades.building.bench' 1000)
Check 'upgrade: picking the bench moves the one ring to the green button' ((Title-Is 'Book the upgrade') -and (Ring-Around 'upgrades.book') -and -not (Ring-Around 'upgrades.building.bench'))
Check 'clear (P20): the card is not over the ring: upgrade: picking the bench moves the one ring to the green b' (Card-Clear)
Shot 'P14-upgrade'
[void](Tap-Id 'upgrades.book' 1500)
Check 'upgrade: booking moves on to the way back, with the ring on the back button and no Got it' ((Title-Is 'Booked') -and (Ring-Around 'upgrades.back') -and -not (Has 'tutorial.next'))
Check 'clear (P20): the card is not over the ring: upgrade: booking moves on to the way back, with the ring on ' (Card-Clear)
Shot 'P14-upgrade-back'
[void](Tap-Id 'upgrades.back' 1500)
Check 'upgrade: back to the farm' (Screen-Is 'farm') ((Get-Map).Screen)

# ---- Fishing ----
Check 'pond: the step points at the pond' ((Wait-Step 'Time to fish' 8) -and (Ring-Around 'farm.world.pond')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 3500
Check 'pond: the message is not covering the pond (the camera has room past the edge of the farm)' (Not-Covered 'farm.world.pond')
Shot 'P14-pond'
[void](Tap-Id 'farm.world.pond' 800)
Check 'pond: walking to the bank opens the pond card with the green Fish button ringed' ((Wait-Step 'Cast a line' 30) -and (Ring-Around 'farm.action')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.action' 100)   # a bite comes two to seven seconds after the cast, and a missed one ends the line: look at once
Check 'bite: casting moves on to waiting for a bite, with the ring on the round button' (((Title-Is 'Wait for a bite') -or (Title-Is 'Land the fish')) -and ((Ring-Around 'farm.fishing.hold') -or (Ring-Around 'farm.fishing.hold' 'tutorial.ring.2'))) (Label-Of 'tutorial.title')
Shot 'P14-bite-wait'
Check 'reel: a bite moves on to landing the fish, which explains holding the button to keep the fish in the zone' ((Wait-Step 'Land the fish' 40) -and ((Label-Of 'tutorial.text') -like '*Hold the round button*green zone*')) (Label-Of 'tutorial.text')
Shot 'P14-reel'
for ($i = 0; $i -lt 4 -and -not (Has 'farm.catch.keep'); $i++) { Send-Debug 'catch minnow' 900 }   # a line that was not reeled in is still out: a late missed bite would put the pond card back, so land the fish again if it did
Check 'keep: a catch moves on to Keep, with the ring on it' ((Wait-Step 'A catch!' 8) -and (Ring-Around 'farm.catch.keep')) (Label-Of 'tutorial.title')
Shot 'P14-keep'
[void](Tap-Id 'farm.catch.keep' 1200)

# ---- The night, the Saturday morning ----
Check 'night: the moon has the ring round it' ((Wait-Step 'End the day' 8) -and (Ring-Around 'farm.moon')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.moon' 1500)
Check 'night: the end-of-day panel opens, and the Sleep step shows over it' ((Panel-Open 'endofday') -and (Wait-Step 'Sleep' 6)) (Label-Of 'tutorial.title')
[void](Tap-Id 'endofday.sleep' 2500)
Check 'morning: sleeping goes to the morning summary with the Saturday step over it' ((Screen-Is 'morning') -and (Wait-Step 'Saturday morning' 6)) (Label-Of 'tutorial.title')
Check 'morning: it is Saturday' (@((Get-Map).Controls.Values | Where-Object { $_.Label -like '*Sat*' }).Count -gt 0) ''
Shot 'P14-morning'
[void](Tap-Id 'tutorial.next' 900)
[void](Tap-Id 'morning.start' 2000)

# ---- The market ----
Check 'market: on the farm again, the step asks for the map' ((Screen-Is 'farm') -and (Wait-Step 'To the market' 8) -and (Ring-Around 'farm.hud.map')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.hud.map' 1500)
Check 'market: the map shows the market step' ((Screen-Is 'map') -and (Wait-Step 'The market' 6)) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 1000
Check 'market: the one ring is on the market square' (Ring-Around 'map.building.market')
Check 'clear (P20): the card is not over the ring: market: the one ring is on the market square' (Card-Clear)
Shot 'P14-map-market'
[void](Tap-Id 'map.building.market' 1200)
Check 'market: once its card is open the one ring moves to the go button, not both at once' ((Ring-Around 'map.card.go') -and -not (Ring-Around 'map.building.market'))
Check 'clear (P20): the card is not over the ring: market: once its card is open the one ring moves to the go b' (Card-Clear)
[void](Tap-Id 'map.card.go' 1500)
Check 'stall: the stall shows the stocking step, ringed on a space' ((Screen-Is 'marketstall') -and (Wait-Step 'Stock the stall' 6) -and (Ring-Around 'stall.space')) (Label-Of 'tutorial.title')
Check 'clear (P20): the card is not over the ring: stall: the stall shows the stocking step, ringed on a space' (Card-Clear)
[void](Tap-Id 'stall.space0' 1200)
Check 'stall: once the picker opens the one ring moves to the fish, and the space behind it is no longer ringed' ((Has 'stall.picker.cancel') -and (Ring-Around 'stall.pickfish.0') -and -not (Ring-Around 'stall.space0'))
Check 'clear (P20): the card is not over the ring: stall: once the picker opens the one ring moves to the fish,' (Card-Clear)
Shot 'P14-stall'
[void](Tap-Prefix 'stall.pickfish.' 1200)
Check 'stall: the fish is on the stall, and the step moves on to opening it, which says neighbours arrive one at a time' ((Wait-Step 'Open the stall' 6) -and (Ring-Around 'stall.open') -and (Not-Covered 'stall.open') -and ((Label-Of 'tutorial.text') -like '*one at a time*')) (Label-Of 'tutorial.text')
Check 'clear (P20): the card is not over the ring: stall: the fish is on the stall, and the step moves on to op' (Card-Clear)
Shot 'P14-stall-open'
[void](Tap-Id 'stall.open' 2500)
Check 'market run: the visitors are explained, with the ring on Skip' ((Screen-Is 'marketscene') -and (Wait-Step 'The market runs' 6) -and (Ring-Around 'marketscene.skip') -and ((Label-Of 'tutorial.text') -like '*Skip*results*')) (Label-Of 'tutorial.text')
Check 'clear (P20): the card is not over the ring: market run: the visitors are explained, with the ring on Ski' (Card-Clear)
Shot 'P14-market-run'
for ($i = 0; $i -lt 8 -and -not (Screen-Is 'marketresults'); $i++) { [void](Tap-Id 'marketscene.skip' 1200) }
Check 'results: Skip jumps to the results, with the step over them' ((Screen-Is 'marketresults') -and (Wait-Step 'How did it go?' 8)) (Label-Of 'tutorial.title')
Shot 'P14-results'
[void](Tap-Id 'tutorial.next' 900)
Check 'results: the next step points at Head home and does not cover it' ((Wait-Step 'Head home' 5) -and (Ring-Around 'results.home') -and (Not-Covered 'results.home')) (Label-Of 'tutorial.title')
Check 'clear (P20): the card is not over the ring: results: the next step points at Head home and does not cove' (Card-Clear)
Shot 'P14-head-home'
[void](Tap-Id 'results.home' 1500)

# ---- One more night finishes the bench ----
Check 'night 2: back on the farm, the moon is ringed again' ((Screen-Is 'farm') -and (Wait-Step 'One more night' 8) -and (Ring-Around 'farm.moon')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.moon' 1500)
[void](Tap-Id 'endofday.sleep' 2500)
Check 'night 2: the last step skips the Good morning screen, so Grandpas goodbye shows alone on the farm (P20)' ((Wait-Step 'Back to school' 8) -and (Screen-Is 'farm') -and -not (Has 'morning.start')) (Label-Of 'tutorial.title')
Shot 'P14-morning-2'
Check 'done: the last step is Grandpa saying goodbye' ((Wait-Step 'Back to school' 6) -and ((Label-Of 'tutorial.next') -eq 'Say goodbye') -and ((Label-Of 'tutorial.speaker') -eq 'GRANDPA')) (Label-Of 'tutorial.next')
Shot 'P14-done'

# ---- The real farm follows ----
[void](Tap-Id 'tutorial.next' 2500)
Check 'handover: Say goodbye opens the storybook at the end of the holidays' ((Screen-Is 'intro') -and ((Label-Of 'intro.heading') -eq 'The end of the holidays')) (Label-Of 'intro.heading')
[void](Tap-Id 'intro.skip' 3000)
Check 'handover: then the real farm opens with the arrival letter' (Panel-Open 'scene')
Read-Scene
Start-Sleep -Milliseconds 1200
Check 'real: the real farm has the story task, not the practice one' ((Label-Of 'farm.hud.task') -like '*Open up the cottage*') (Label-Of 'farm.hud.task')
Check 'real: the walkthrough is over, and does not run again' (-not (Has 'tutorial.card'))
[void](Tap-Id 'farm.hud.build' 1800)
$m = Get-Map
Check 'real: the real farm has its lots for sale back (in the building view)' (@($m.Controls.Keys | Where-Object { $_ -like 'buildview.lot.*' }).Count -gt 0)
[void](Tap-Id 'buildview.back' 1500)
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
Send-Debug 'screen guide:tip.farm-basics' 1500   # P22: a tip page (Replay sits under its short text)
Check 'replay: How to play offers the practice again' (Has 'guide.replay')
Shot 'P14-12-guide-replay'
[void](Tap-Id 'guide.replay' 3000)
Check 'replay: it starts the practice farm from the welcome' ((Screen-Is 'farm') -and ((Label-Of 'tutorial.title') -like 'Welcome to Grandpa*s farm') -and ((Label-Of 'farm.hud.task') -like 'Practice farm*')) (Label-Of 'tutorial.title')
Skip-Tutorial 2500
Check 'replay: skipping it goes back to the real farm, not the intro' ((Screen-Is 'farm') -and -not (Has 'tutorial.card') -and ((Label-Of 'farm.hud.task') -like '*Open up the cottage*')) (Label-Of 'farm.hud.task')

Send-Debug 'setting tips off' 400
Finish-Checks 'P14'
