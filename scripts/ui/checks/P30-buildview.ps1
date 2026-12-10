# Phase 30 UI checks: the building view (P30.14-16).
#   .\scripts\ui\checks\P30-buildview.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }
function Any-Prefix([string]$Prefix) { @((Get-Map).Controls.Keys | Where-Object { $_ -like "$Prefix*" }).Count }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

Check 'farm: no floating tags any more' ((Any-Prefix 'farm.tag.') -eq 0) ''
Check 'farm: the Build button is there' (Has 'farm.hud.build') ''
Shot 'P30-10-farm-no-tags'

# The Build button opens the view.
[void](Tap-Id 'farm.hud.build' 1800)
Check 'build button: the building view opens' (Screen-Is 'buildview') (Get-Map).Screen
Check 'building view: the home field has a marker' (Has 'buildview.sign.field') ''
Check 'building view: land for sale has a marker' ((Any-Prefix 'buildview.lot.') -ge 1) ''
Check 'building view: markers show icons only by default' ((Label-Of 'buildview.sign.field') -notlike '*Home*') (Label-Of 'buildview.sign.field')
Shot 'P30-11-buildview'

# A marker opens its card.
$lot = @((Get-Map).Controls.Keys | Where-Object { $_ -like 'buildview.lot.*' })[0]
[void](Tap-Id $lot 1200)
Check 'building view: a lot opens its card' (Has 'buildview.card') ''
Check 'building view: land for sale says its price' ((Label-Of 'buildview.card.detail') -like '*coins*') (Label-Of 'buildview.card.detail')
Shot 'P30-12-buildview-lot-card'
[void](Tap-Id 'buildview.card.close' 800)
[void](Tap-Id 'buildview.sign.field' 1200)
Check 'building view: the field marker opens the fence levels' (Has 'buildview.sheet.level2') ''
Shot 'P30-13-buildview-fence'
[void](Tap-Id 'buildview.card.close' 800)
[void](Tap-Id 'buildview.back' 1500)
Check 'back: returns to the farm' (Screen-Is 'farm') (Get-Map).Screen

# P31.1: the card follows the state, and a built lot shows on the map after the view is left and opened again.
Send-Debug 'coins 5000' 600
# Some lots still have clutter on them (the build is refused until it is cleared), so try each owned empty lot until one takes the hutch.
$built = $false
foreach ($lot in 'east', 'north', 'south', 'road', 'west') {
    Send-Debug "buildlot $lot none" 600
    [void](Tap-Id 'farm.hud.build' 1800)
    $sale = "buildview.lot.$lot"
    if (-not (Has $sale)) { [void](Tap-Id 'buildview.back' 1500); continue }
    [void](Tap-Id $sale 1200)
    if (-not (Has 'buildview.card.build')) { [void](Tap-Id 'buildview.back' 1500); continue }
    Check "an owned empty lot ($lot) offers Build here" (Has 'buildview.card.build') ''
    [void](Tap-Id 'buildview.card.build' 1500)
    Check 'build panel opens over the view' (Has 'build.buy.hutch') (Get-Map).Screen
    [void](Tap-Id 'build.buy.hutch' 1800)
    if (Has 'buildview.card.clearlot') { $built = $true; break }
    if (Has 'build.buy.hutch') { Send-Debug 'closepanels' 600 }
    [void](Tap-Id 'buildview.back' 1500)
}
Check 'after building: the card is the built lot card, not Build here' ($built -and -not (Has 'buildview.card.build')) $sale
Shot 'P31-01-buildview-built-card'
[void](Tap-Id 'buildview.back' 1500)
[void](Tap-Id 'farm.hud.build' 1800)
[void](Tap-Id $sale 1200)
Check 'reopened view: the built lot opens its built card' (Has 'buildview.card.clearlot') $sale
Shot 'P31-02-buildview-built-on-map'
[void](Tap-Id 'buildview.back' 1500)

Finish-Checks 'P30buildview'
