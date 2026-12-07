# Phase 8 UI checks: Buildings & upgrades (and, as later steps land, the workshop, build menu and café restoration).
#   .\scripts\ui\checks\P8-build.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
# A story scene (the cafe reopening) can open over the screen; read it through so the screen underneath can be checked.
function Clear-Scenes { for ($i = 0; $i -lt 12; $i++) { if (-not (Panel-Open 'scene')) { break }; [void](Tap-Id 'scene.next' 700) } }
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


# ---- Workshop, kitchen, mill ----
Send-Debug 'chapter 1' 300
Send-Debug 'coins 5000' 300
Send-Debug 'level workshop 2' 300
Send-Debug 'item iron 6' 300
Send-Debug 'item timber 30' 300
Send-Debug 'screen workshop' 1500
Check 'workshop: the screen opens on Tools' (Screen-Is 'workshop')
Check 'workshop: tool recipes are listed' ((Has 'workshop.recipe.can2') -and (Has 'workshop.recipe.hoe2') -and (Has 'workshop.make.can3'))
Shot 'P8-05-workshop-tools'
[void](Tap-Id 'workshop.make.can2' 900)
Check 'workshop: Make books the job (it shows under the tab)' (Has 'workshop.job.can2')
[void](Tap-Id 'workshop.tab.farm_items' 900)
Check 'workshop: the Farm items tab lists crates and the compost bay' ((Has 'workshop.recipe.crates') -and (Has 'workshop.recipe.compostbay') -and (Has 'workshop.bay.feed'))
Shot 'P8-06-workshop-items'
[void](Tap-Id 'workshop.make.crates' 900)
Check 'workshop: Harvest crates are made at once' (@((Get-Toasts) -match 'Harvest crates built').Count -gt 0)
[void](Tap-Id 'workshop.bay.feed' 700)
Check 'workshop: feeding a bay that does not exist says so' (@((Get-Toasts) -match 'compost bay').Count -gt 0)
[void](Tap-Id 'workshop.tab.mill' 900)
Check 'workshop: the Mill tab shows flour, and bread has moved to the kitchen' ((Has 'workshop.make.flour') -and -not (Has 'workshop.make.bread'))
[void](Tap-Id 'workshop.make.flour' 800)
Check 'workshop: a recipe says what its place needs' (@((Get-Toasts) -match 'Mill Lv 2').Count -gt 0)
Shot 'P8-07-workshop-mill'

# Every visit builds the cards again: the memory they use must not pile up (a frozen emulator, a crash on a phone).
function App-Mb { $l = (& $SbAdb shell dumpsys meminfo $SbAppId) | Select-String 'TOTAL PSS:' | Select-Object -First 1; [int]([regex]::Match($l.Line, '\d+').Value / 1024) }
foreach ($i in 1..3) { Send-Debug 'screen farm' 900; Send-Debug 'screen workshop:tools' 900 }
$mb = App-Mb
Check 'memory: visiting the workshop again and again stays under 450 MB' ($mb -lt 450) "$mb MB"
Send-Debug 'screen workshop:mill' 900

Send-Debug 'screen farm' 1200
Send-Debug 'day 1' 4000
Send-Debug 'screen workshop' 1500
Check 'workshop: the night finished the can (its job is gone)' (-not (Has 'workshop.job.can2'))

Send-Debug 'level cottage 4' 300
Send-Debug 'item strawberry 3' 300
Send-Debug 'screen kitchen' 1500
Check 'kitchen: the screen opens' (Screen-Is 'kitchen')
Check 'kitchen: jam, pickles and flower bundles are listed' ((Has 'kitchen.recipe.jam_strawberry') -and (Has 'kitchen.recipe.pickles') -and (Has 'kitchen.recipe.flower_bundle'))
Shot 'P8-08-kitchen'
Send-Debug 'flag dish.jam_strawberry 1' 300
Send-Debug 'flag dish.jam_blueberry 1' 300
Send-Debug 'screen farm' 900
Send-Debug 'screen kitchen:jam_strawberry' 1500
[void](Tap-Id 'kitchen.cook1' 900)
Check 'kitchen: cooking is done at once' (@((Get-Toasts) -match 'Made 1 strawberry jam').Count -gt 0)
Send-Debug 'screen farm' 900
Send-Debug 'screen kitchen:jam_blueberry' 1500
[void](Tap-Id 'kitchen.cook1' 700)
Check 'kitchen: missing ingredients are listed' (@((Get-Toasts) -match 'You need 3 more blueberry').Count -gt 0)

# ---- Café restoration ----
Send-Debug 'chapter 2' 300
Send-Debug 'storage 500' 300
Send-Debug 'coins 2000' 300
Send-Debug 'item timber 40' 300
Send-Debug 'item stone 20' 300
Send-Debug 'item paint 6' 300
Send-Debug 'screen cafe' 1500
Check 'cafe: the restoration screen opens' (Screen-Is 'cafe')
Check 'cafe: it shows a bar for each need' ((Has 'cafe.bar.timber') -and (Has 'cafe.bar.stone') -and (Has 'cafe.bar.paint') -and (Has 'cafe.bar.coins'))
Check 'cafe: it is closed and says so' ((Label-Of 'cafe.state') -like 'Closed*') (Label-Of 'cafe.state')
Shot 'P8-09-cafe-closed'
[void](Tap-Id 'cafe.reopen' 700)
Check 'cafe: reopening early says what is still needed' (@((Get-Toasts) -match 'Still needed').Count -gt 0)
foreach ($item in 'timber','stone','paint','coins') { [void](Tap-Id "cafe.give.$item" 700) }
Check 'cafe: giving fills the bars' ((Label-Of 'cafe.words.timber') -like '40 of 40*') (Label-Of 'cafe.words.timber')
Shot 'P8-10-cafe-full'
[void](Tap-Id 'cafe.reopen' 1000)
Clear-Scenes
Check 'cafe: reopening opens the café' ((Label-Of 'cafe.state') -like 'Open*') (Label-Of 'cafe.state')
Shot 'P8-11-cafe-open'

# ---- Build menu, stand, greenhouse ----
Send-Debug 'coins 3000' 300
Send-Debug 'screen farm' 1200
Send-Debug 'screen build:north' 1500
Check 'build: the build panel opens' (Panel-Open 'build')
Check 'build: every build-menu item is listed' ((Has 'build.buy.farmland') -and (Has 'build.buy.polytunnel') -and (Has 'build.buy.hutch') -and (Has 'build.buy.shed') -and (Has 'build.buy.hutch') -and (Has 'build.buy.orchard') -and (Has 'build.buy.hives'))
Shot 'P8-12-build-menu'
[void](Tap-Id 'build.buy.hutch' 1500)
Check 'build: building closes the panel' (-not (Panel-Open 'build'))
Send-Debug 'screen build:north' 1200
Check 'build: a built lot offers Clear lot' (Has 'build.clear')
Send-Debug 'closepanels' 500
Send-Debug 'flag count.stand 1' 300
Send-Debug 'item lettuce 3' 300
Send-Debug 'screen stand' 1200
Check 'stand: the stand panel opens with its count' ((Label-Of 'stand.count') -like '0 of 8*') (Label-Of 'stand.count')
[void](Tap-Id 'stand.put.lettuce.standard' 1000)
Check 'stand: tapping what you carry puts it out' ((Label-Of 'stand.count') -like '3 of 8*') (Label-Of 'stand.count')
Shot 'P8-13-stand'
[void](Tap-Id 'stand.takeback' 900)
Check 'stand: Take everything back empties it' ((Label-Of 'stand.count') -like '0 of 8*') (Label-Of 'stand.count')
Send-Debug 'closepanels' 500

Send-Debug 'greenhouse' 500
Send-Debug 'screen greenhouse' 1200
Check 'greenhouse: the beds panel opens with three beds' ((Has 'greenhouse.bed.G1') -and (Has 'greenhouse.bed.G3') -and (-not (Has 'greenhouse.bed.G4')))
Shot 'P8-14-greenhouse'
[void](Tap-Id 'greenhouse.bed.G1' 1000)
Check 'greenhouse: tapping a bed opens its details with Plant' (Has 'plotdetails.plant')
[void](Tap-Id 'plotdetails.plant' 900)
Check 'greenhouse: planting works in any season' ((Label-Of 'plotdetails.title') -ne 'Empty soil')
Shot 'P8-15-greenhouse-bed'
Send-Debug 'closepanels' 500

# ---- Debris ----
Send-Debug 'screen farm' 1200
Send-Debug 'teleport debris:stump3' 800
Send-Debug 'look 600 200' 1000
Check 'debris: a stump is on the farm' (Has 'farm.world.debris:stump3')
Shot 'P8-16-debris'
[void](Tap-Id 'farm.world.debris:stump3' 4000)
Check 'debris: its card promises timber' ((Label-Of 'farm.card.clear') -eq 'Clear it')
[void](Tap-Id 'farm.card.clear' 1500)
$toasts = @(Get-Toasts)
Check 'debris: clearing gives timber' (@($toasts -match 'timber').Count -gt 0) ($toasts -join ' | ')
Check 'debris: and removes the stump' (-not (Has 'farm.world.debris:stump3'))

Finish-Checks 'P8'
