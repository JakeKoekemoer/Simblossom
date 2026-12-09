# Phase 30 UI checks: stacks, the crop store, and the Crops / Goods tabs of the storage panel (P30.29-31).
#   .\scripts\ui\checks\P30-storage.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Panel-Open([string]$Id) { $m = Get-Map; $m.Panel -eq $Id -or $m.Controls.ContainsKey("$Id.panel") }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

# Two satchel spaces: 50 lettuce fill one (20) and spill 30 into the crop store; 70 timber fill the other (20) and spill 50 into the shed.
Send-Debug 'satchelspaces 2' 300
Send-Debug 'item lettuce 50' 300
Send-Debug 'item timber 70' 300
[void](Tap-Id 'farm.hud.menu' 800)
[void](Tap-Id 'menu.storage' 1000)
Check 'storage: opens' (Panel-Open 'storage')
Shot 'P30-31-storage-crops'
Check 'storage: the satchel counts spaces, not items' ((Label-Of 'storage.satchel.count') -eq '2 / 2') (Label-Of 'storage.satchel.count')
Check 'storage: a full satchel says so in words' ((Label-Of 'storage.satchel.words') -eq 'Full') (Label-Of 'storage.satchel.words')
Check 'storage: the crop store took the lettuce' ((Label-Of 'storage.crops.count') -eq '1 / 16') (Label-Of 'storage.crops.count')
Check 'storage: the crop store says how full it is' ((Label-Of 'storage.crops.words') -eq 'Plenty of room') (Label-Of 'storage.crops.words')
Check 'storage: the lettuce stack is on the Crops tab' (Has 'storage.crops.lettuce.standard')

[void](Tap-Id 'storage.tab.goods' 800)
Shot 'P30-32-storage-goods'
Check 'storage: the Goods tab shows the timber stack' (Has 'storage.shed.timber.standard')
Check 'storage: the Goods tab counts its own spaces' ((Label-Of 'storage.shed.count') -match '^\d+ / 24$') (Label-Of 'storage.shed.count')
Check 'storage: the Goods tab says how full it is' ((Label-Of 'storage.shed.words') -eq 'Plenty of room') (Label-Of 'storage.shed.words')

# Store all moves the satchel's crops to the crop store and its gathered goods (timber) to the shed.
[void](Tap-Id 'storage.storeall' 800)
[void](Tap-Id 'storage.tab.crops' 800)
Check 'storage: Store all sends crops to the crop store' ((Label-Of 'storage.crops.count') -eq '1 / 16' -and (Label-Of 'storage.satchel.count') -eq '0 / 2') "$(Label-Of 'storage.crops.count') / $(Label-Of 'storage.satchel.count')"
Check 'storage: an empty satchel is described' ((Label-Of 'storage.satchel.words') -eq 'Empty') (Label-Of 'storage.satchel.words')

# Tapping a crop stack brings it back to the satchel, as much as fits (2 spaces of 20 = 40 of the 50).
[void](Tap-Id 'storage.crops.lettuce.standard' 800)
Check 'storage: tapping a crop stack moves what fits to the satchel' ((Label-Of 'storage.crops.count') -eq '1 / 16' -and (Label-Of 'storage.satchel.count') -eq '2 / 2') "$(Label-Of 'storage.crops.count') / $(Label-Of 'storage.satchel.count')"
[void](Tap-Id 'storage.close' 700)
Check 'storage: x closes it' (-not (Panel-Open 'storage'))

Finish-Checks 'P30storage'

