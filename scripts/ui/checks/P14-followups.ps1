# Follow-up tickets after the first Phase 14 run: SB-32 (the store counter says where fish and produce go at the weekend).
#   .\scripts\ui\checks\P14-followups.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# SB-32: at the weekend a fish cannot be sold at the store counter, and the words say where to go.
Send-Debug 'date 6' 400
Send-Debug 'catch minnow' 900
[void](Tap-Id 'farm.catch.keep' 700)
Send-Debug 'screen counter:sell' 1200
Check 'weekend: the counter shows the fish as a greyed tile' (Has 'counter.fish.0')
Check 'weekend: the hint says the market stall will take them' ((Label-Of 'counter.hint') -like '*weekdays*Today the market stall will take them*') (Label-Of 'counter.hint')
Shot 'P14-followups-01-counter-weekend'
[void](Tap-Id 'counter.fish.0' 900)
Check 'weekend: tapping Sell says fish and produce sell at the market stall' (((Get-Toasts) -join '|') -like '*fish on weekdays*market stall*') ((Get-Toasts) -join '|')
Shot 'P14-followups-02-weekend-refusal'

# On a weekday the same fish sells.
Send-Debug 'date 2' 400
Send-Debug 'screen farm' 600
Send-Debug 'screen counter:sell' 1200
Check 'weekday: the hint is the wholesale line' ((Label-Of 'counter.hint') -like '*wholesale price*') (Label-Of 'counter.hint')
[void](Tap-Id 'counter.fish.0' 700)
[void](Tap-Id 'counter.sell.confirm' 900)
Check 'weekday: selling the fish says what it fetched' (((Get-Toasts) -join '|') -like '*Sold*coins*') ((Get-Toasts) -join '|')

Finish-Checks 'P14-followups'
