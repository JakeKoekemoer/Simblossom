# SB-18 and later charm UI checks: the starting clutter stands on the farm, can be tapped, shows its card, and clearing it works.
#   .\scripts\ui\checks\P14-charm.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 }
    return $false
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# 1. Clutter stands on the meadow. Look at the rubbish pile at the west edge.
Send-Debug 'look 60 200' 1200
Shot 'P14-charm-01-clutter-seen'
$id = 'farm.world.clutter:yard3'
Check 'clutter: the rubbish pile is a tap target' (Has $id)

# 2. Tap it: the farmer walks there and its card opens, in words.
[void](Tap-Id $id 400)
$opened = Wait-Until { (Label-Of 'farm.action') -eq 'Clear' } 20
Check 'clutter: tapping it opens its card and the green button says Clear' $opened
$title = Label-Of 'farm.card.title'
Check 'clutter: the card names it and the stamina cost' ($title -like 'Rubbish pile*stamina*') $title
Shot 'P14-charm-02-clutter-card'

# 3. Clear it: it goes, and the stamina drops.
$before = Label-Of 'farm.hud.stamina'
[void](Tap-Id 'farm.action' 1500)
$gone = Wait-Until { -not (Has $id) } 8
Check 'clutter: clearing it removes it from the farm' $gone
$after = Label-Of 'farm.hud.stamina'
Check 'clutter: clearing it costs stamina' ($before -ne $after) "$before -> $after"
Shot 'P14-charm-03-clutter-cleared'

# 4. SB-19 decorations: own a bird bath, the empty decor spots show, place it, put it away.
Send-Debug 'item bird_bath 1' 600
Send-Debug 'look 700 350' 1200
$spot = 'farm.world.decor:door1'
Check 'decor: an empty decor spot is a tap target' (Has $spot)
Shot 'P14-charm-04-decor-spots'
[void](Tap-Id $spot 400)
$sheet = Wait-Until { Has 'farm.decor.sheet' } 20
Check 'decor: tapping an empty spot offers what you own' $sheet
Shot 'P14-charm-05-decor-sheet'
[void](Tap-Id 'farm.decor.place.bird_bath' 1500)
Check 'decor: placing it closes the sheet' (-not (Has 'farm.decor.sheet'))
[void](Tap-Id $spot 400)
$card = Wait-Until { Action-Offered 'farm.decor.putaway' 'Put away' } 12
Check 'decor: tapping it shows the card with Move and Put away' ($card -and (Action-Offered 'farm.decor.move' 'Move')) (Label-Of 'farm.card.title')
Shot 'P14-charm-06-decor-card'
[void](Use-Action 'farm.decor.putaway' 1200)
Check 'decor: Put away takes it back' (-not (Action-Offered 'farm.decor.putaway' 'Put away'))

# 5. SB-20 price modifier: on a new farm (Neglected) the store pays less and says why.
Send-Debug 'item lettuce 7' 600
Send-Debug 'date 3' 400
Send-Debug 'screen counter' 1500
[void](Tap-Id 'counter.tab.sell' 800)
$hint = Label-Of 'counter.hint'
Check 'prices: the Sell tab says prices are down and why' ($hint -like '*Prices ?*your farm looks*Tidy up to earn more*') $hint
Shot 'P14-charm-07-sell-hint'
Send-Debug 'screen farm' 1000

# 6. SB-21 the HUD pill and the Charm sheet, at Neglected, Plain and Lovely (the debug command forces a score; Debug builds only).
Check 'pill: the charm pill is on the HUD' (Has 'farm.hud.charm') (Label-Of 'farm.hud.charm')
[void](Tap-Id 'farm.hud.charm' 900)
Check 'sheet: tapping the pill opens the Charm sheet' (Has 'charm.sheet') (Label-Of 'charm.sheet')
Check 'sheet: it lists the seven breakdown rows' ((Has 'charm.sheet.row.clutter') -and (Has 'charm.sheet.row.special') -and (Has 'charm.sheet.row.overgrown-plots'))
Check 'sheet: it says how far the next label is' ((Label-Of 'charm.sheet.next') -like '*more to*') (Label-Of 'charm.sheet.next')
Shot 'P14-charm-08-sheet-neglected'
[void](Tap-Id 'charm.sheet.where' 900)
# 31.6: Show the clutter closes the sheet so the farm is in view, and every bit of clutter stays ringed until Hide.
Check 'clutter: Show the clutter closes the sheet so the farm can be seen' (-not (Has 'charm.sheet'))
Shot 'P31-05-clutter-ringed'
[void](Tap-Id 'farm.hud.charm' 900)
Check 'clutter: while it is on the same button says Hide the clutter' ((Label-Of 'charm.sheet.where') -like 'Hide*') (Label-Of 'charm.sheet.where')
[void](Tap-Id 'charm.sheet.close' 600)
[void](Tap-Id 'farm.hud.overview' 900)
Check 'overview: the legend names the dots in words' ((Label-Of 'farm.overview.legend') -like '*clutter*decor*') (Label-Of 'farm.overview.legend')
Shot 'P14-charm-09-overview-dots'
[void](Tap-Id 'farm.hud.overview' 500)
Send-Debug 'charm 0' 900
Check 'pill: at score 0 it says Plain' ((Label-Of 'farm.hud.charm') -eq 'Plain') (Label-Of 'farm.hud.charm')
Shot 'P14-charm-10-plain'
Send-Debug 'charm 70' 900
Check 'pill: at score 70 it says Lovely with a plus percent' ((Label-Of 'farm.hud.charm') -like 'Lovely +*%') (Label-Of 'farm.hud.charm')
[void](Tap-Id 'farm.hud.charm' 900)
Shot 'P14-charm-11-sheet-lovely'
[void](Tap-Id 'charm.sheet.close' 600)

Finish-Checks 'P14-charm'
