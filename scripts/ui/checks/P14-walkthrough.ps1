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
[void](Tap-Id 'newfarm.next' 900)
[void](Tap-Id 'newfarm.begin' 3000)
Check 'begin: Begin opens the practice farm, not the intro storybook' ((Screen-Is 'farm') -and (Has 'tutorial.card')) ((Get-Map).Screen)
Check 'begin: it shows the walkthrough even though Tips are off' (Title-Is 'Welcome to your farm') (Label-Of 'tutorial.title')
Check 'begin: the task chip says this is practice' ((Label-Of 'farm.hud.task') -like 'Practice farm*') (Label-Of 'farm.hud.task')
Check 'begin: no arrival letter, no story scene' (-not (Panel-Open 'scene'))
$m = Get-Map
Check 'begin: no lots for sale and no debris clutter the practice farm' (@($m.Controls.Keys | Where-Object { $_ -like 'farm.tag.lot.*' -or $_ -like 'farm.world.lot:*' -or $_ -like 'farm.world.debris:*' }).Count -eq 0)
Check 'begin: the field is there to practise on (plots in view)' (@($m.Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' }).Count -ge 1)
Check 'welcome: it says which step it is' ((Label-Of 'tutorial.step') -eq 'STEP 1 OF 52') (Label-Of 'tutorial.step')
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

# ---- The growth card: the plot you just watered, and what its Growth bar means ----
Check 'details: watering moves on to the plot card, with the ring on Details' ((Wait-Step 'How is it growing?' 8) -and (Ring-Around 'farm.plotcard.details')) (Label-Of 'tutorial.title')
Shot 'P14-details'
[void](Tap-Id 'farm.plotcard.details' 1500)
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
function Ring2-Around([string]$Id) { $m = Get-Map; $ring = $m.Controls['tutorial.ring.2']; $t = $m.Controls.Values | Where-Object { $_.Id -eq $Id -or $_.Id -like "$Id*" } | Select-Object -First 1; if (-not $ring -or -not $t) { return $false }; $cx = $t.X + $t.W / 2; $cy = $t.Y + $t.H / 2; return ($cx -ge $ring.X -and $cx -le $ring.X + $ring.W -and $cy -ge $ring.Y -and $cy -le $ring.Y + $ring.H) }
Check 'harvest: the Harvest button has its own ring, so it is lit under the veil' (Ring2-Around 'farm.action')
[void](Tap-Id 'farm.action' 1500)
Check 'satchel: picking a lettuce moves on to the satchel, with the ring on it' ((Wait-Step 'Your satchel' 8) -and (Ring-Around 'farm.hud.satchel')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.hud.satchel' 1500)
Check 'satchel: it opens and the message steps aside' ((Panel-Open 'satchel') -and -not (Has 'tutorial.card'))
Shot 'P14-satchel'
[void](Tap-Id 'satchel.close' 1200)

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
Check 'bench: walking to it and sitting moves on to resting, with the ring on the bar' ((Wait-Step 'Rest a while' 30) -and (Ring-Around 'farm.bench.bar')) (Label-Of 'tutorial.title')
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
Shot 'P14-map-store'
[void](Tap-Id 'map.building.store' 1200)
Check 'store: its card has Go to the store, with the second ring on it' (Ring2-Around 'map.card.go')
[void](Tap-Id 'map.card.go' 1500)
Check 'counter: the conversation shows the next step with the ring on Buy seeds and supplies' ((Screen-Is 'store') -and (Wait-Step 'Seeds and supplies' 6) -and (Ring-Around 'store.seeds')) (Label-Of 'tutorial.title')
Check 'counter: the lease button is not offered on the practice farm' (-not (Has 'store.lease'))
Shot 'P14-store'
[void](Tap-Id 'store.seeds' 1500)
Check 'sell: the counter shows the sell step, with the ring on the Sell tab' ((Screen-Is 'counter') -and (Wait-Step 'Sell your crops' 6) -and (Ring-Around 'counter.tab.sell')) (Label-Of 'tutorial.title')
[void](Tap-Id 'counter.tab.sell' 1200)
Check 'sell: the ring is round a Sell all button, and the message does not cover the Buy tab' ((Ring2-Around 'counter.sellall.') -and (Not-Covered 'counter.tab.sell')) ''
Shot 'P14-sell'
$coinsBefore = (Label-Of 'counter.coins')
[void](Tap-Prefix 'counter.sellall.' 1500)
Check 'sell: selling a stack moves on to buying' (Wait-Step 'Buy seeds' 6) (Label-Of 'tutorial.title')
Check 'sell: the store paid for it on a weekday' ((Label-Of 'counter.coins') -ne $coinsBefore) "$coinsBefore -> $(Label-Of 'counter.coins')"
[void](Tap-Id 'counter.tab.buy' 1000)
[void](Tap-Id 'counter.item.seed.carrot' 800)
Check 'buy: the message does not hide the Buy button or the carrot seeds' ((Not-Covered 'counter.buy') -and (Not-Covered 'counter.item.seed.carrot')) ''
Shot 'P14-buy'
[void](Tap-Id 'counter.buy' 1500)
Check 'buy: buying moves on to the coins-and-seeds step' (Wait-Step 'Coins in, seeds out' 6) (Label-Of 'tutorial.title')
Shot 'P14-shop-done'
[void](Tap-Id 'tutorial.next' 900)
[void](Tap-Id 'counter.back' 1000)
[void](Tap-Id 'store.leave' 1000)
[void](Tap-Id 'map.close' 1500)
Check 'home: the back buttons lead to the farm' (Screen-Is 'farm') ((Get-Map).Screen)

# ---- Upgrade the bench ----
Check 'upgrade: the step points at the cottage, and says timber and coins were given' ((Wait-Step 'Upgrades' 8) -and (Ring-Around 'farm.world.building:cottage')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 2500
[void](Tap-Id 'farm.world.building:cottage' 800)
$deadline = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $deadline -and -not (Has 'farm.card.upgrades')) { Start-Sleep -Milliseconds 700 }
Check 'upgrade: the cottage card has Upgrades, with the second ring on it' ((Has 'farm.card.upgrades') -and (Ring2-Around 'farm.card.upgrades')) ''
[void](Tap-Id 'farm.card.upgrades' 1500)
Check 'upgrade: the upgrades screen shows the bench step' ((Screen-Is 'upgrades') -and (Wait-Step 'Upgrade the bench' 6)) (Label-Of 'tutorial.title')
[void](Tap-Id 'upgrades.building.bench' 1000)
Check 'upgrade: the ring is round the Bench row and the green button' ((Ring-Around 'upgrades.building.bench') -and (Ring2-Around 'upgrades.book')) ''
Shot 'P14-upgrade'
[void](Tap-Id 'upgrades.book' 1500)
Check 'upgrade: booking moves on to the Booked step' (Wait-Step 'Booked' 6) (Label-Of 'tutorial.title')
[void](Tap-Id 'tutorial.next' 900)
[void](Tap-Id 'upgrades.back' 1500)
Check 'upgrade: back to the farm' (Screen-Is 'farm') ((Get-Map).Screen)

# ---- Fishing ----
Check 'pond: the step points at the pond' ((Wait-Step 'Time to fish' 8) -and (Ring-Around 'farm.world.pond')) (Label-Of 'tutorial.title')
Start-Sleep -Milliseconds 3500
Shot 'P14-pond'
[void](Tap-Id 'farm.world.pond' 800)
Check 'pond: walking to the bank opens the pond card with Cast a line ringed' ((Wait-Step 'Cast a line' 30) -and (Ring-Around 'farm.pond.cast')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.pond.cast' 1200)
Check 'reel: casting moves on to landing the fish' (Wait-Step 'Land the fish' 6) (Label-Of 'tutorial.title')
Shot 'P14-reel'
for ($i = 0; $i -lt 4 -and -not (Has 'farm.catch.keep'); $i++) { Send-Debug 'catch minnow' 900 }   # the line that was cast is still out: a late missed bite would put the pond card back, so land the fish again if it did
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
Shot 'P14-map-market'
[void](Tap-Id 'map.building.market' 1200)
[void](Tap-Id 'map.card.go' 1500)
Check 'stall: the stall shows the stocking step, ringed on a space' ((Screen-Is 'marketstall') -and (Wait-Step 'Stock the stall' 6) -and (Ring-Around 'stall.space')) (Label-Of 'tutorial.title')
[void](Tap-Id 'stall.space0' 1200)
Check 'stall: the picker opens with the fish ringed' ((Has 'stall.picker.cancel') -and (Ring2-Around 'stall.pickfish.0')) ''
Shot 'P14-stall'
[void](Tap-Prefix 'stall.pickfish.' 1200)
Check 'stall: the fish is on the stall, and the step moves on to opening it' ((Wait-Step 'Open the stall' 6) -and (Ring-Around 'stall.open') -and (Not-Covered 'stall.open')) (Label-Of 'tutorial.title')
Shot 'P14-stall-open'
[void](Tap-Id 'stall.open' 2500)
for ($i = 0; $i -lt 8 -and -not (Screen-Is 'marketresults'); $i++) { [void](Tap-Id 'marketscene.skip' 1200) }
Check 'results: the market run ends on the results, with the step over them' ((Screen-Is 'marketresults') -and (Wait-Step 'How did it go?' 8)) (Label-Of 'tutorial.title')
Shot 'P14-results'
[void](Tap-Id 'tutorial.next' 900)
Check 'results: the next step points at Head home and does not cover it' ((Wait-Step 'Head home' 5) -and (Ring-Around 'results.home') -and (Not-Covered 'results.home')) (Label-Of 'tutorial.title')
Shot 'P14-head-home'
[void](Tap-Id 'results.home' 1500)

# ---- One more night finishes the bench ----
Check 'night 2: back on the farm, the moon is ringed again' ((Screen-Is 'farm') -and (Wait-Step 'One more night' 8) -and (Ring-Around 'farm.moon')) (Label-Of 'tutorial.title')
[void](Tap-Id 'farm.moon' 1500)
[void](Tap-Id 'endofday.sleep' 2500)
Check 'night 2: the morning shows the finished bench' (@((Get-Map).Controls.Values | Where-Object { $_.Label -like '*Bench*' }).Count -gt 0) ''
Shot 'P14-morning-2'
[void](Tap-Id 'morning.start' 2000)
Check 'done: the last step hands over to the real farm' ((Wait-Step 'That is the whole loop' 6) -and ((Label-Of 'tutorial.next') -eq 'Go to my farm')) (Label-Of 'tutorial.next')
Shot 'P14-done'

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
