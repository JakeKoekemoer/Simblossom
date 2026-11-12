# Phase 8 UI checks: Buildings & upgrades (and, as later steps land, the workshop, build menu and café restoration).
#   .\scripts\ui\checks\P8-build.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Coins-Now { $m = [regex]::Match((Label-Of 'upgrades.coins'), '[\d,]+'); if ($m.Success) { [int]($m.Value -replace ',', '') } else { -1 } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: a new farm is open' (Screen-Is 'farm')
Send-Debug 'chapter 1' 300
Send-Debug 'coins 5000' 300

# ---- Buildings & upgrades ----
Send-Debug 'screen upgrades' 1500
Check 'upgrades: the screen opens' (Screen-Is 'upgrades')
$map = Get-Map
$ids = 'cottage','shed','greenhouse','stall','coop','store','cafe','workshop','mill','depot','bus'
$missing = @($ids | Where-Object { -not $map.Controls.ContainsKey("upgrades.building.$_") })
Check 'upgrades: every building is listed' ($missing.Count -eq 0) ($missing -join ',')
Check 'upgrades: the farmhouse shows 10 levels' ($map.Controls.ContainsKey('upgrades.level.10'))
Check 'upgrades: it opens on the next level' ((Label-Of 'upgrades.title') -like 'Lv 2*') (Label-Of 'upgrades.title')
Shot 'P8-01-upgrades-farmhouse'
Check 'upgrades: with no timber the button is greyed and says what is missing' ((Label-Of 'upgrades.note') -like 'You need*timber*') (Label-Of 'upgrades.note')
[void](Tap-Id 'upgrades.book' 800)
Check 'upgrades: a greyed button still answers with the reason' (@((Get-Toasts) -match 'You need').Count -gt 0)
[void](Tap-Id 'upgrades.building.shed' 800)
Check 'upgrades: choosing a building shows it' ((Label-Of 'upgrades.title') -like '*Tool shed*')
[void](Tap-Id 'upgrades.level.5' 800)
Check 'upgrades: tapping a level previews it' ((Label-Of 'upgrades.title') -like 'Lv 5*') (Label-Of 'upgrades.title')
Shot 'P8-02-upgrades-preview'
Send-Debug 'screen upgrades:mill' 1500
Check 'upgrades: a story project says when it opens' ((Label-Of 'upgrades.book') -like 'Opens in Chapter 3') (Label-Of 'upgrades.book')

Send-Debug 'item timber 40' 300
Send-Debug 'item stone 20' 300
Send-Debug 'screen upgrades:cottage' 1500
$before = Coins-Now
Check 'upgrades: with materials the button is the green one' ((Label-Of 'upgrades.book') -eq 'Ask the shopkeeper') (Label-Of 'upgrades.book')
[void](Tap-Id 'upgrades.book' 1000)
Check 'upgrades: booking pays the coins' ((Coins-Now) -eq ($before - 250)) "$before -> $(Coins-Now)"
Check 'upgrades: the building is marked as building' ((Label-Of 'upgrades.book') -like 'Building*') (Label-Of 'upgrades.book')
Shot 'P8-03-upgrades-building'

Send-Debug 'screen farm' 1500
Send-Debug 'day 2' 4000
Send-Debug 'screen upgrades:cottage' 1500
Check 'upgrades: two nights later the farmhouse is Lv 2' ((Label-Of 'upgrades.building.cottage') -like '*Lv 2 of 10*') (Label-Of 'upgrades.building.cottage')
Shot 'P8-04-upgrades-finished'
[void](Tap-Id 'upgrades.back' 1200)
Check 'upgrades: back leaves the screen' (-not (Screen-Is 'upgrades'))

Finish-Checks 'P8'
