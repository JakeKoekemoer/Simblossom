# Phase 23 UI checks: the river, the footbridge and the new land. Since P30.15 the lots, the bridge and their cards are in the building view.
#   .\scripts\ui\checks\P23-land.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }
function Open-Build { [void](Tap-Id 'farm.hud.build' 1800) }
function Close-Build { if (Has 'buildview.card.close') { [void](Tap-Id 'buildview.card.close' 600) }; [void](Tap-Id 'buildview.back' 1500) }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Open-Build
Check 'building view: no for-sale marker across the river yet' (-not (Has 'buildview.lot.river')) ''
Close-Build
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
Open-Build
Check 'building view: from chapter 2 the bridge is marked' (Has 'buildview.footbridge') ''
[void](Tap-Id 'buildview.footbridge' 1200)
Check 'building view: its card offers to mend it' ((Label-Of 'buildview.card.mend') -eq 'Mend it') (Label-Of 'buildview.card.detail')
Shot 'P23-33-footbridge-card'
[void](Tap-Id 'buildview.card.mend' 1500)
Close-Build
Send-Debug 'day 2' 6000
Send-Debug 'screen farm' 2500
Read-Scenes
Open-Build
Check 'building view: two nights later the bridge is mended' (-not (Has 'buildview.footbridge')) ''
Check 'building view: with the bridge mended the land is for sale' (Has 'buildview.lot.river') ''
[void](Tap-Id 'buildview.lot.river' 1200)
Check 'building view: the river meadow card says its price' ((Label-Of 'buildview.card.detail') -like '*coins*') (Label-Of 'buildview.card.detail')
Shot 'P23-32-across-the-river'
Close-Build

Send-Debug 'coins 20000' 500
Open-Build
[void](Tap-Id 'buildview.lot.river' 1200)
[void](Tap-Id 'buildview.card.buy' 1500)
Check 'land: River meadow is bought (it now offers Build)' ((Has 'buildview.lot.river') -and -not (Has 'buildview.card.buy')) ''
Shot 'P23-34-meadow-bought'
[void](Tap-Id 'buildview.lot.hillside' 1200)
Check 'land: the hillside waits for stars' ((Label-Of 'buildview.card.buy') -like 'Needs 10*') (Label-Of 'buildview.card.detail')
Shot 'P23-35-hillside-stars'

Finish-Checks 'P23land'
