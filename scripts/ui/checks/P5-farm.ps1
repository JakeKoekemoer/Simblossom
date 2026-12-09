# Phase 5 UI checks: the farm screen's rows of Appendix D, by tapping through adb.
#   .\scripts\ui\checks\P5-farm.ps1
. "$PSScriptRoot\Common.ps1"

Restart-App
Send-Debug 'setting lefthanded off' 300
Send-Debug 'setting largetext off' 300
Send-Debug 'newfarm' 6000
Send-Debug 'look 640 400' 1500
Shot 'P5-01-farm'
$map = Get-Map
Check 'farm screen is showing' ($map.Screen -eq 'farm') "screen=$($map.Screen)"
foreach ($id in 'farm.hud.date','farm.hud.task','farm.hud.coins','farm.hud.stamina','farm.hud.map','farm.hud.satchel','farm.hud.menu','farm.hud.overview','farm.hud.zoomin','farm.hud.zoomout','farm.moon','farm.hud.build') {
    Check "control $id is on screen" ($map.Controls.ContainsKey($id))
}
Check 'away from a plot there are no tools and no green button' (-not ($map.Controls.ContainsKey('farm.dock.hoe') -or $map.Controls.ContainsKey('farm.action')))
Check 'coins pill shows 150' ($map.Controls['farm.hud.coins'].Label -eq '150') $map.Controls['farm.hud.coins'].Label
Check 'stamina pill shows numbers' ($map.Controls['farm.hud.stamina'].Label -eq 'Stamina 100 / 100') $map.Controls['farm.hud.stamina'].Label

# Zoom: five steps, shown at each.
foreach ($step in 1..5) {
    Send-Debug "zoom $step" 1800
    Shot "P5-02-zoom$step"
}
& $SbAdb logcat -c
Send-Debug 'zoom 4' 500
[void](Tap-Id 'farm.hud.zoomin' 900)
Check '+ zooms in to step 5' ([bool](@(& $SbAdb logcat -d -v raw -s SBUI:V) -match 'farm zoom step=5'))
[void](Tap-Id 'farm.hud.zoomout' 900)
Check '- zooms out to step 4' ([bool](@(& $SbAdb logcat -d -v raw -s SBUI:V) -match 'farm zoom step=4'))

# Overview map opens and closes.
[void](Tap-Id 'farm.hud.overview' 800)
Check 'overview map opens' ((Get-Map).Panels -contains 'farm.overview')
Shot 'P5-03-overview'
[void](Tap-Id 'farm.hud.overview' 800)
Check 'overview map closes' (-not ((Get-Map).Panels -contains 'farm.overview'))

# Drag moves the view.
Send-Debug 'look 640 400' 800
$before = (Get-Map).Controls['farm.world.plot:B2'].X
& $SbAdb shell input swipe 1300 600 900 600 300
Start-Sleep -Milliseconds 800
$after = (Get-Map).Controls['farm.world.plot:B2'].X
Check 'dragging moves the view' (($before - $after) -gt 250) "plot x $before -> $after"

# Tap a plot: the farmer walks there, then the card opens.
Send-Debug 'look 640 400' 800
[void](Tap-Id 'farm.world.plot:B2' 200)
Start-Sleep -Seconds 9
$map = Get-Map
Check 'plot card opens after the walk' ($map.Panels -contains 'farm.card.plot') ($map.Panels -join ',')
Check 'plot card says what it is' ($map.Controls['farm.card.title'].Label -like 'B2 * Overgrown') $map.Controls['farm.card.title'].Label
Shot 'P5-04-plot-card'
$map = Get-Map
foreach ($id in 'farm.dock.can','farm.dock.hoe','farm.dock.seeds','farm.dock.basket','farm.action') { Check "on a plot, control $id is on screen" ($map.Controls.ContainsKey($id)) }

# The farm loop: clear, plant, water.
[void](Tap-Id 'farm.dock.hoe')
[void](Tap-Id 'farm.action' 1500)
Check 'Clear: the plot becomes empty soil' ((Get-Map).Controls['farm.card.title'].Label -like 'B2 * Empty soil') (Get-Map).Controls['farm.card.title'].Label
[void](Tap-Id 'farm.dock.seeds')
$map = Get-Map
Check 'Seeds: the button says Plant and the seed chip shows' ($map.Controls['farm.action'].Label -eq 'Plant' -and $map.Controls.ContainsKey('farm.dock.seedchip')) $map.Controls['farm.action'].Label
[void](Tap-Id 'farm.dock.seedchip')
Check 'seed chip steps to the next seed' ((Get-Map).Controls['farm.dock.seedchip'].Label -like 'Turnip*') (Get-Map).Controls['farm.dock.seedchip'].Label
[void](Tap-Id 'farm.dock.seedchip')
[void](Tap-Id 'farm.action' 1200)
Shot 'P5-05-planted'
Check 'Plant: lettuce is in the plot' ((Get-Map).Controls['farm.card.title'].Label -like 'B2 * Lettuce') (Get-Map).Controls['farm.card.title'].Label
[void](Tap-Id 'farm.dock.can')
[void](Tap-Id 'farm.action' 1200)
Check 'Water: the card says watered' ((Get-Map).Controls['farm.card.detail'].Label -like '*watered*') (Get-Map).Controls['farm.card.detail'].Label
Shot 'P5-06-watered'
& $SbAdb logcat -c
[void](Tap-Id 'farm.action' 1000)
Check 'watering again is refused in words' (@(Get-Toasts | Where-Object { $_ -like '*already soaked*' }).Count -gt 0)

# Dig up asks first (button turns gold), then digs.
[void](Tap-Id 'farm.plotcard.digup')
Check 'Dig up asks first' ((Get-Map).Controls['farm.plotcard.digup'].Label -eq 'Tap again to dig up') (Get-Map).Controls['farm.plotcard.digup'].Label
Shot 'P5-07-digup-confirm'
[void](Tap-Id 'farm.card.close')
Check 'x closes the card' (-not ((Get-Map).Panels -contains 'farm.card.plot'))

# Sleep (stub end of day), grow, harvest.
[void](Tap-Id 'farm.moon')
$map = Get-Map
Check 'the moon asks whether to end the day' ($map.Panels -contains 'endofday') ($map.Panels -join ',')
Shot 'P5-08-endofday'
& $SbAdb logcat -c
[void](Tap-Id 'endofday.sleep' 2500)
[void](Tap-Id 'morning.start' 1500)
Check 'sleeping moves to Monday' ((Get-Map).Controls['farm.hud.date'].Label -like 'Mon*') (Get-Map).Controls['farm.hud.date'].Label
Send-Debug 'grow' 600
Send-Debug 'look 640 400' 800
[void](Tap-Id 'farm.world.plot:B2' 1500)
[void](Tap-Id 'farm.dock.basket')
& $SbAdb logcat -c
[void](Tap-Id 'farm.action' 1500)
Check 'Harvest: lettuce is picked' (@(Get-Toasts | Where-Object { $_ -like 'Picked * lettuce*' }).Count -gt 0) ((Get-Toasts) -join ' | ')
Shot 'P5-09-harvested'

# Stamina: refused at zero, the bench refills it.
Send-Debug 'stamina 0' 500
[void](Tap-Id 'farm.world.plot:A1' 2500)
[void](Tap-Id 'farm.dock.hoe')
& $SbAdb logcat -c
[void](Tap-Id 'farm.action' 1000)
Check 'at zero stamina the tool is refused in words' (@(Get-Toasts | Where-Object { $_ -like "You're worn out*" }).Count -gt 0) ((Get-Toasts) -join ' | ')
[void](Tap-Id 'farm.card.close')
Send-Debug 'walk bench' 9000
$map = Get-Map
Check 'the bench opens the rest overlay' ($map.Panels -contains 'farm.rest') ($map.Panels -join ',')
Shot 'P5-10-resting'
Start-Sleep -Seconds 7
$map = Get-Map
Check 'resting refills stamina and the farmer keeps sitting until Get up (SB-25)' ($map.Controls['farm.hud.stamina'].Label -eq 'Stamina 100 / 100' -and ($map.Panels -contains 'farm.rest')) $map.Controls['farm.hud.stamina'].Label
[void](Tap-Id 'farm.bench.getup' 800)
$map = Get-Map
Check 'Get up stands the farmer up' (-not ($map.Panels -contains 'farm.rest')) ($map.Panels -join ',')

# Field sign (P30.15): the building view; an upgrade builds the next fence.
Send-Debug 'coins 1000' 400
Send-Debug 'look 640 400' 800
[void](Tap-Id 'farm.hud.build' 1800)
[void](Tap-Id 'buildview.sign.field' 1200)
$map = Get-Map
Check 'the field marker opens the fence levels' ($map.Controls.ContainsKey('buildview.sheet.level2')) ($map.Screen)
Shot 'P5-11-field-sheet'
Check 'level 2 offers Upgrade for 240' ($map.Controls['buildview.sheet.level2'].Label -eq 'Upgrade for 240') $map.Controls['buildview.sheet.level2'].Label
& $SbAdb logcat -c
[void](Tap-Id 'buildview.sheet.level3' 800)
Check 'a level out of order says why' (@(Get-Toasts | Where-Object { $_ -like 'Build level 2 first*' }).Count -gt 0)
[void](Tap-Id 'buildview.sheet.level2' 1200)
$map = Get-Map
Check 'the fence is upgraded and coins go down' ($map.Controls['buildview.coins'].Label -eq '760' -and $map.Controls['buildview.sheet.level2'].Label -eq 'Built') "$($map.Controls['buildview.coins'].Label) / $($map.Controls['buildview.sheet.level2'].Label)"
[void](Tap-Id 'buildview.card.close' 600)
[void](Tap-Id 'buildview.back' 1500)
Send-Debug 'look 640 400' 1500
Shot 'P5-12-rail-fence'

# Buildings open their cards on the farm; lots and land for sale open the building view on that place.
Send-Debug 'walk building:shed' 9000
$map = Get-Map
Check 'the tool shed card offers Open storage and Upgrades' ($map.Controls.ContainsKey('farm.card.storage') -and $map.Controls.ContainsKey('farm.card.upgrades')) ($map.Panels -join ',')
Shot 'P5-13-shed-card'
Send-Debug 'walk building:cottage' 9000
Check 'the cottage card offers Go to bed' ((Get-Map).Controls.ContainsKey('farm.card.bed'))
Send-Debug 'walk lot:road' 9000
Check 'an empty lot opens the building view with Build here' ((Get-Map).Controls.ContainsKey('buildview.card.build'))
Shot 'P5-14-lot-card'
[void](Tap-Id 'buildview.card.close' 600)
[void](Tap-Id 'buildview.back' 1500)
Send-Debug 'walk lot:east' 9000
$map = Get-Map
Check 'land for sale shows its size and price' ($map.Controls['buildview.card.detail'].Label -like 'Room for 12 plots * 600 coins') $map.Controls['buildview.card.detail'].Label
Shot 'P5-15-forsale-card'

Finish-Checks 'P5'
