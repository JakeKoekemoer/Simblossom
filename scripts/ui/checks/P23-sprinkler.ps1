# Phase 23 UI checks: sprinklers.
#   .\scripts\ui\checks\P23-sprinkler.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Send-Debug 'chapter 2' 500
Send-Debug 'coins 5000' 300
Send-Debug 'storage 600' 300
Send-Debug 'stall iron standard 20' 300
Send-Debug 'stall stone standard 20' 300
Send-Debug 'level workshop 5' 300
Send-Debug 'screen workshop:items' 2500
Read-Scenes
Check 'workshop: the sprinkler is offered' (Has 'workshop.make.sprinkler') ''
# It is near the bottom of the list.
for ($i = 0; $i -lt 8; $i++) { & $SbAdb shell input swipe 1200 950 1200 250 250; Start-Sleep -Milliseconds 500 }
Shot 'P23-39-workshop-bottom'
[void](Tap-Id 'workshop.make.sprinkler' 1500)
Check 'workshop: one spare after making it' ((Label-Of 'workshop.spare.sprinkler') -eq 'Spare: 1') (Label-Of 'workshop.spare.sprinkler')
Shot 'P23-40-workshop-sprinkler'

Send-Debug 'screen farm' 2500
Read-Scenes
foreach ($id in 'A1','A2','A3','B1','B2','B3','C1','C2','C3') { Send-Debug "till $id" 200 }
Send-Debug 'walk plot:B2' 6000
Check 'plot card: offers the spare sprinkler' (Action-Offered 'farm.plotcard.sprinkler' 'Sprinkler') (Label-Of 'farm.action')
Shot 'P23-41-offer'
[void](Use-Action 'farm.plotcard.sprinkler' 1500)
Check 'plot card: placed, it can be picked up' (Action-Offered 'farm.plotcard.pickup' 'Pick up') ''
# The footbridge note would cover the farm tomorrow; it has been seen.
Send-Debug 'level footbridge 2' 300
[void](Tap-Id 'farm.card.close' 600)
Send-Debug 'walk plot:C3' 3000
[void](Tap-Id 'farm.card.close' 600)
Shot 'P23-42-placed'
Send-Debug 'day 1' 1500
Shot 'P23-43-morning'
Send-Debug 'screen farm' 600
Shot 'P23-44-spray'
Finish-Checks 'P23sprinkler'
