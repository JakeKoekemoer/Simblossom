# Phase 30 UI checks: the forest, the old quarry and the iron mine on the village map, and their gather panel (P30.32-33).
#   .\scripts\ui\checks\P30-gather.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Panel-Open([string]$Id) { $m = Get-Map; $m.Panel -eq $Id -or $m.Controls.ContainsKey("$Id.panel") }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

Send-Debug 'screen map' 1500
Check 'gather: the map shows the three places' ((Has 'map.gather.forest') -and (Has 'map.gather.quarry') -and (Has 'map.gather.iron_mine'))
Shot 'P30-33-map-places'

[void](Tap-Id 'map.gather.forest' 1000)
Check 'gather: the forest panel opens' (Panel-Open 'gather') (Get-Map).Panel
Check 'gather: it says what is left in words' ((Label-Of 'gather.left') -eq '12 of 12 left today') (Label-Of 'gather.left')
Check 'gather: it says what a gather costs' ((Label-Of 'gather.cost') -like 'Costs * stamina') (Label-Of 'gather.cost')
Shot 'P30-34-gather-forest'
[void](Tap-Id 'gather.go' 900)
Check 'gather: one gather uses one of the day' ((Label-Of 'gather.left') -eq '11 of 12 left today') (Label-Of 'gather.left')
[void](Tap-Id 'gather.close' 700)
Check 'gather: x closes it' (-not (Panel-Open 'gather'))

# The quarry and the mine are closed until their chapters, and say so.
[void](Tap-Id 'map.gather.quarry' 1000)
Check 'gather: the quarry says when it opens' ((Label-Of 'gather.closed') -like '*chapter 2*') (Label-Of 'gather.closed')
Shot 'P30-35-gather-closed'
[void](Tap-Id 'gather.close' 700)

# Chapter 3 opens everything; the iron mine gives three a day.
Send-Debug 'chapter 3' 600
[void](Tap-Id 'map.gather.iron_mine' 1000)
Check 'gather: the iron mine opens in chapter 3' ((Label-Of 'gather.left') -eq '3 of 3 left today') (Label-Of 'gather.left')
for ($i = 0; $i -lt 3; $i++) { [void](Tap-Id 'gather.go' 700) }
Check 'gather: when it is empty it says so' ((Label-Of 'gather.left') -like 'Nothing left today*') (Label-Of 'gather.left')
Shot 'P30-36-gather-empty'
[void](Tap-Id 'gather.close' 700)

Finish-Checks 'P30gather'
