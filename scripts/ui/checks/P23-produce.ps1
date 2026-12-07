# Phase 23 UI checks: off-season produce at the store counter.
#   .\scripts\ui\checks\P23-produce.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Send-Debug 'coins 500' 300
Send-Debug 'date 28' 600
Send-Debug 'screen counter' 2500
Read-Scenes
Check 'counter: the Buy tab has the two sides' ((Has 'counter.shelf.seeds') -and (Has 'counter.shelf.produce')) ''
[void](Tap-Id 'counter.shelf.produce' 1500)
Check 'produce: summer sells picked lettuce' (Has 'counter.item.lettuce') ''
Shot 'P23-70-produce'
[void](Tap-Id 'counter.item.lettuce' 900)
[void](Tap-Id 'counter.item.lettuce' 900)
Shot 'P23-71-produce-basket'
$before = Label-Of 'counter.coins'
[void](Tap-Id 'counter.buy' 1500)
Check 'produce: buying takes the coins' ((Label-Of 'counter.coins') -ne $before) "$before -> $(Label-Of 'counter.coins')"
Finish-Checks 'P23produce'
