# Phase 23 UI checks: the river, the footbridge and the new land.
#   .\scripts\ui\checks\P23-land.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Check 'farm: no for-sale tag across the river yet' (-not (Has 'farm.tag.lot.river')) ''
Send-Debug 'goto 1650 430' 6000
Shot 'P23-30-river-broken'
[void](Tap-Id 'farm.hud.overview' 1500)
Check 'farm: the overview opens' (Has 'farm.overview.map') ''
Shot 'P23-31-overview'
[void](Tap-Id 'farm.hud.overview' 800)

Send-Debug 'chapter 2' 500
Send-Debug 'coins 1000' 300
Send-Debug 'storage 600' 300
Send-Debug 'stall timber standard 30' 300
Send-Debug 'stall stone standard 20' 800
Check 'farm: from chapter 2 the bridge is labelled' (Has 'farm.tag.footbridge') (Label-Of 'farm.tag.footbridge')
[void](Tap-Id 'farm.tag.footbridge' 4000)
Check 'farm: its card offers to mend it' ((Label-Of 'farm.card.mend') -eq 'Mend it') (Label-Of 'farm.card.detail')
Shot 'P23-33-footbridge-card'
[void](Tap-Id 'farm.card.mend' 1500)
Send-Debug 'day 2' 6000
Send-Debug 'screen farm' 2500
Read-Scenes
Check 'farm: two nights later the bridge is mended' (-not (Has 'farm.tag.footbridge')) ''
Send-Debug 'walk lot:river' 9000
Read-Scenes
Check 'farm: with the bridge mended the land is for sale' (Has 'farm.tag.lot.river') (Label-Of 'farm.tag.lot.river')
Shot 'P23-32-across-the-river'

Send-Debug 'coins 20000' 500
Send-Debug 'walk lot:river' 3000
[void](Tap-Id 'farm.card.buy' 1500)
Check 'land: River meadow is bought' (-not (Has 'farm.tag.lot.river') -or (Label-Of 'farm.tag.lot.river') -eq '+ Build') (Label-Of 'farm.tag.lot.river')
Shot 'P23-34-meadow-bought'
Send-Debug 'walk lot:hillside' 6000
Check 'land: the hillside waits for stars' ((Label-Of 'farm.card.buy') -like 'Needs 10*') (Label-Of 'farm.card.detail')
Shot 'P23-35-hillside-stars'

Finish-Checks 'P23land'
