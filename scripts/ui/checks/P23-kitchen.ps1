# Phase 23 UI checks: the 0.2.0 kitchen update.
#   .\scripts\ui\checks\P23-kitchen.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'screen farm' 1500

# ---- Cooking from the cottage on day one (B24) ----
Send-Debug 'walk building:cottage' 9000
Check 'kitchen: the cottage card offers Cook on day one' (Action-Offered 'farm.card.kitchen' 'Cook') ''
Shot 'P23-01-cottage-card'
Send-Debug 'item lettuce 2' 500
[void](Use-Action 'farm.card.kitchen' 1800)
Check 'kitchen: Cook opens the Kitchen' (Screen-Is 'kitchen') ''
Check 'kitchen: the first hearth says so' ((Label-Of 'kitchen.level') -like 'Hearth*Lv 1*') (Label-Of 'kitchen.level')
Check 'kitchen: what can be cooked is picked first' ((Label-Of 'kitchen.dish') -eq 'Lettuce salad') (Label-Of 'kitchen.dish')
Check 'kitchen: the hearth has one Cook button' ((Has 'kitchen.cook1') -and -not (Has 'kitchen.cook5')) ''
Shot 'P23-02-kitchen-hearth'
[void](Tap-Id 'kitchen.cook1' 1000)
Check 'kitchen: the salad is cooked at once' (@((Get-Toasts) -match 'Made 1 lettuce salad').Count -gt 0) ''
Check 'kitchen: and you now have one' ((Label-Of 'kitchen.sub') -like '*you have 1') (Label-Of 'kitchen.sub')

# ---- An unlearned dish hides its name ----
Send-Debug 'screen kitchen:pickles' 1500
Check 'kitchen: an unlearned dish shows ? ? ? and a hint' (((Label-Of 'kitchen.dish') -eq '? ? ?') -and ((Label-Of 'kitchen.hint') -like 'A neighbour*')) (Label-Of 'kitchen.hint')
Shot 'P23-03-locked-dish'

# ---- The level chip and the Kitchen row in Buildings & upgrades ----
[void](Tap-Id 'kitchen.level' 1800)
Check 'upgrades: the level chip opens the kitchen levels' ((Screen-Is 'upgrades') -and ((Label-Of 'upgrades.title') -like 'Lv 3 Oven*')) (Label-Of 'upgrades.title')
Shot 'P23-04-kitchen-levels'
[void](Tap-Id 'upgrades.kitchen.back' 1200)
Check 'upgrades: the Farmhouse page has a Kitchen row' (Has 'upgrades.kitchen') (Label-Of 'upgrades.kitchen')
Shot 'P23-05-farmhouse-page'

# ---- Pantry: batches and pickles two ways ----
Send-Debug 'screen farm' 900
Send-Debug 'level cottage 4' 300
Send-Debug 'flag dish.pickles 1' 300
Send-Debug 'storage 500' 300
Send-Debug 'item turnip 24' 300
Send-Debug 'screen kitchen:pickles' 1800
Check 'pantry: batches appear' ((Has 'kitchen.cook5') -and (Has 'kitchen.cookall')) ''
Check 'pickles: both ways are offered' ((Has 'kitchen.choice.carrot') -and (Has 'kitchen.choice.turnip')) ''
[void](Tap-Id 'kitchen.cook5' 1000)
Check 'pickles: five jars from turnips' (@((Get-Toasts) -match 'Made 5 pickles').Count -gt 0) ''
Shot 'P23-06-pickles'

# ---- The first request (B25): pinned the night after the Prologue, then cooked and sent ----
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'chapter 1' 500
Send-Debug 'day 1' 4000
Send-Debug 'screen journal:requests' 1800
Check 'journal: the shopkeeper has pinned a request' ((Label-Of 'journal.request.k1') -like '1 * Lettuce salad') (Label-Of 'journal.request.k1')
Shot 'P23-07-journal-requests'
[void](Tap-Id 'journal.request.go.k1' 1800)
Check 'journal: Go opens the request board' ((Screen-Is 'kitchen') -and (Has 'kitchen.cookit.k1')) ''
Shot 'P23-08-request-board'
Send-Debug 'item lettuce 2' 500
[void](Tap-Id 'kitchen.cookit.k1' 1200)
Check 'request: Cook it picks the dish' ((Label-Of 'kitchen.dish') -eq 'Lettuce salad') (Label-Of 'kitchen.dish')
[void](Tap-Id 'kitchen.cook1' 1000)
[void](Tap-Id 'kitchen.tab.requests' 1200)
Check 'request: Send it over is offered' (Has 'kitchen.send.k1') ''
Shot 'P23-09-ready-to-send'
[void](Tap-Id 'kitchen.send.k1' 1200)
Check 'request: sending teaches pickles' (@((Get-Toasts) -match 'learned pickles').Count -gt 0) ''
Check 'request: and the board is clear' (Has 'kitchen.noRequests') ''

# ---- Weekly requests: after the chain, Mondays fill the board (B25) ----
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'chapter 2' 500
Send-Debug 'flag requests.chain 8' 300
foreach ($who in 'shopkeeper', 'school_cook', 'care_worker', 'delivery_driver') { Send-Debug "screen resident:$who" 1500 }
Send-Debug 'screen farm' 900
Send-Debug 'day 15' 6000
Send-Debug 'screen kitchen:requests' 2000
# Meeting people queues their story scenes: read through them.
for ($i = 0; $i -lt 12 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) }
$cards = @((Get-Map).Controls.Keys | Where-Object { $_ -match '^kitchen\.(cookit|send)\.w\d+$' })
Check 'weekly: the board holds at most four' ($cards.Count -eq 4) "$($cards.Count)"
Shot 'P23-10-weekly-board'

Finish-Checks 'P23'
