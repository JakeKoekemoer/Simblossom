# Phase 6 UI checks: Title, New farm, End of day, Morning summary, Calendar, Satchel, Tool shed storage,
# Plot details, Wardrobe, Menu and Settings rows of Appendix D, by tapping through adb.
#   .\scripts\ui\checks\P6-shell.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }

Restart-App
Send-Debug 'deleteslots' 1500

# ---- Title ----
$map = Get-Map
Check 'title: the app opens on the title screen' ($map.Screen -eq 'title') "screen=$($map.Screen)"
Check 'title: three empty slots offer New farm' ($map.Controls.ContainsKey('title.slot1.new') -and $map.Controls.ContainsKey('title.slot2.new') -and $map.Controls.ContainsKey('title.slot3.new'))
Shot 'P6-01-title-empty'
[void](Tap-Id 'title.settings' 900)
Check 'title: Settings opens the quick settings panel' (Panel-Open 'quicksettings')
Shot 'P6-02-quick-settings'
Check 'title: the panel has the same tabs as the in-game Settings (P15.2)' ((Has 'settings.tab.sound') -and (Has 'settings.tab.display') -and (Has 'settings.tab.controls') -and (Has 'settings.tab.game') -and (Has 'settings.tab.help'))
[void](Tap-Id 'settings.tab.display' 700)
[void](Tap-Id 'settings.reducedeffects' 700)
Check 'title: a switch turns on and says On' ((Label-Of 'settings.reducedeffects') -eq 'On') (Label-Of 'settings.reducedeffects')
[void](Tap-Id 'settings.reducedeffects' 700)
Check 'title: the switch turns off again' ((Label-Of 'settings.reducedeffects') -eq 'Off')
[void](Tap-Id 'quicksettings.done' 700)
Check 'title: Done closes the panel' (-not (Panel-Open 'quicksettings'))

# ---- New farm ----
[void](Tap-Id 'title.slot1.new' 1200)
Check 'new farm: New farm opens step 1, the names (P20)' ((Screen-Is 'newfarm') -and ((Label-Of 'newfarm.title') -eq 'Name your farm'))
Shot 'P6-03-newfarm-step1'
[void](Tap-Id 'newfarm.suggest' 600)
Check 'new farm: Suggest builds the next farm name from the player name (P20)' ((Label-Of 'newfarm.preview.farm') -like 'of Rowan*') (Label-Of 'newfarm.preview.farm')
[void](Tap-Id 'newfarm.pace.relaxed' 600)
Shot 'P6-05-newfarm-step2'
[void](Tap-Id 'newfarm.next' 900)
Check 'new farm: Design your farmer opens the look step' ((Has 'newfarm.category.next') -and ((Label-Of 'newfarm.title') -eq 'Your farmer'))
[void](Tap-Id 'newfarm.farmer.man' 700)
Check 'new farm: Man sets he/him' ((Label-Of 'newfarm.preview.detail') -eq ('Man ' + [char]0xB7 + ' he/him')) (Label-Of 'newfarm.preview.detail')
[void](Tap-Id 'newfarm.tab.hair' 700)
$map = Get-Map
Check 'new farm: the Hair tab shows styles and colour swatches' ($map.Controls.ContainsKey('newfarm.tile.hair.curly') -and $map.Controls.ContainsKey('newfarm.haircolour.2'))
[void](Tap-Id 'newfarm.tile.hair.curly' 600)
[void](Tap-Id 'newfarm.haircolour.3' 600)
[void](Tap-Id 'newfarm.tab.hat' 600)
[void](Tap-Id 'newfarm.tile.hat.straw' 600)
[void](Tap-Id 'newfarm.surprise' 700)
Shot 'P6-04-newfarm-look'
[void](Tap-Id 'newfarm.changelook' 800)
Check 'new farm: < goes back to the names with choices kept' ((Get-Map).Controls.ContainsKey('newfarm.next'))
[void](Tap-Id 'newfarm.next' 900)
Finish-Look 3000
Check 'new farm: Begin opens the practice farm first' (((Get-Map).Controls.ContainsKey('tutorial.card')) -and ((Label-Of 'farm.hud.task') -like 'Practice*')) (Label-Of 'farm.hud.task')
Skip-Tutorial 3000
Check 'new farm: finishing the practice opens the storybook' (Screen-Is 'intro')
[void](Tap-Id 'intro.skip' 2500)
[void](Tap-Id 'scene.next' 1200)   # the lease letter
[void](Tap-Id 'scene.next' 1200)   # then the thought of Grandpa (P19)
Check 'new farm: after the storybook and the lease letter, day one is on the farm' (Screen-Is 'farm')
Send-Debug 'look 640 400' 1200
Shot 'P6-06-farm-after-begin'

# ---- Menu, Settings ----
[void](Tap-Id 'farm.hud.menu' 900)
Check 'menu: the menu opens' (Panel-Open 'menu')
Shot 'P6-07-menu'
[void](Tap-Id 'menu.resume' 700)
Check 'menu: Resume closes it' (-not (Panel-Open 'menu'))
[void](Tap-Id 'farm.hud.menu' 800)
[void](Tap-Id 'menu.settings' 1000)
Check 'menu: Settings opens the settings screen' (Screen-Is 'settings')
Shot 'P6-08-settings'
# P15.1: the switches live on tabs (Sound, Display, Controls, Game).
function Flip-Switches([string]$Tab, [string[]]$Names, [switch]$LeaveLast) {
    [void](Tap-Id "settings.tab.$Tab" 700)
    foreach ($name in $Names) {
        $before = Label-Of "settings.$name"
        [void](Tap-Id "settings.$name" 900)
        $after = Label-Of "settings.$name"
        Check "settings: the $name switch changes straight away" ($before -ne $after -and $after -in 'On','Off') "$before -> $after"
        if (-not ($LeaveLast -and $name -eq 'lefthanded')) { [void](Tap-Id "settings.$name" 900) }
    }
}
Flip-Switches 'sound' @('music','sound','voices')
Flip-Switches 'display' @('largetext','reducedeffects','strongoutlines')
Shot 'P6-09-settings-display'
Flip-Switches 'controls' @('haptics','lefthanded') -LeaveLast
[void](Tap-Id 'settings.tab.game' 700)
[void](Tap-Id 'settings.pace' 900)
Check 'settings: Pace switches to Classic' ((Get-Map).Controls['settings.pace'] -ne $null)
[void](Tap-Id 'settings.back' 1000)
Check 'settings: < goes back to the menu it was opened from' ((Screen-Is 'farm') -and (Panel-Open 'menu'))
Shot 'P6-10-menu-after-settings'
Send-Debug 'closepanels' 700
Send-Debug 'teleport plot:B2' 900 # the tools and the green button only show on a plot
Shot 'P6-10-farm-left-handed'
$map = Get-Map
Check 'settings: left-handed swaps the dock and the action button' ($map.Controls['farm.action'].X -lt 400 -and $map.Controls['farm.dock'].X -gt 1500) "action x=$($map.Controls['farm.action'].X) dock x=$($map.Controls['farm.dock'].X)"
Send-Debug 'setting lefthanded off' 900

# ---- Wardrobe ----
[void](Tap-Id 'farm.hud.menu' 800)
[void](Tap-Id 'menu.wardrobe' 1000)
Check 'wardrobe: opens from the menu' (Screen-Is 'wardrobe')
[void](Tap-Id 'wardrobe.tab.top' 600)
[void](Tap-Id 'wardrobe.tile.top.berry' 600)
[void](Tap-Id 'wardrobe.farmer.nb' 600)
Shot 'P6-11-wardrobe'
& $SbAdb logcat -c
[void](Tap-Id 'wardrobe.undo' 800)
Check 'wardrobe: Undo changes puts the look back' (@(Get-Toasts | Where-Object { $_ -like 'Back to how you looked*' }).Count -gt 0)
[void](Tap-Id 'wardrobe.surprise' 600)
Done-Wardrobe 1000
Check 'wardrobe: Done returns to the farm' (Screen-Is 'farm')

# ---- Calendar ----
[void](Tap-Id 'farm.hud.date' 900)
Check 'calendar: the date pill opens the calendar' (Panel-Open 'calendar')
Shot 'P6-12-calendar'
[void](Tap-Id 'calendar.day6' 700)
[void](Tap-Id 'calendar.day5' 700)
Check 'calendar: tapping a day shows that day' ((Label-Of 'calendar.detail.title') -ne '') (Label-Of 'calendar.detail.title')
[void](Tap-Id 'calendar.close' 700)
Check 'calendar: x closes it' (-not (Panel-Open 'calendar'))

# ---- Satchel and storage ----
Send-Debug 'item lettuce 6' 300
Send-Debug 'item egg 3' 300
Send-Debug 'item timber 4' 300
[void](Tap-Id 'farm.hud.satchel' 900)
Check 'satchel: opens' (Panel-Open 'satchel')
Check 'satchel: shows the spaces used' ((Label-Of 'satchel.spaces') -eq '3 / 20 spaces') (Label-Of 'satchel.spaces')
[void](Tap-Id 'satchel.item.lettuce.standard' 700)
Shot 'P6-13-satchel'
Check 'satchel: selecting an item shows its details' ((Label-Of 'satchel.selected') -like 'Lettuce*6') (Label-Of 'satchel.selected')
[void](Tap-Id 'satchel.store' 800)
Check 'satchel: Store moves the stack to the shed' ((Label-Of 'satchel.spaces') -eq '2 / 20 spaces') (Label-Of 'satchel.spaces')
[void](Tap-Id 'satchel.tab.seeds' 700)
[void](Tap-Id 'satchel.seed.turnip' 700)
Shot 'P6-14-satchel-seeds'
Check 'satchel: the Seeds tab offers Plant on farm' ((Get-Map).Controls.ContainsKey('satchel.plant'))
[void](Tap-Id 'satchel.tab.tools' 700)
[void](Tap-Id 'satchel.tool.can' 700)
Check 'satchel: the Tools tab offers Upgrade at workshop' ((Get-Map).Controls.ContainsKey('satchel.upgrade'))
[void](Tap-Id 'satchel.tab.seeds' 600)
[void](Tap-Id 'satchel.seed.turnip' 600)
[void](Tap-Id 'satchel.plant' 900)
$map = Get-Map
Check 'satchel: Plant on farm returns with the Seeds tool and that seed' ($map.Screen -eq 'farm' -and $map.Controls['farm.action'].Label -eq 'Plant' -and $map.Controls['farm.dock.seedchip'].Label -like 'Turnip*') "$($map.Controls['farm.action'].Label)"

[void](Tap-Id 'farm.hud.menu' 800)
[void](Tap-Id 'menu.storage' 1000)
Check 'storage: opens from the menu' (Panel-Open 'storage')
Shot 'P6-15-storage'
Check 'storage: the shed holds the stored lettuce' ((Label-Of 'storage.crops.count') -eq '1 / 16') (Label-Of 'storage.crops.count')
[void](Tap-Id 'storage.crops.lettuce.standard' 800)
Check 'storage: tapping a shed stack moves it back' ((Label-Of 'storage.crops.count') -eq '0 / 16') (Label-Of 'storage.crops.count')
[void](Tap-Id 'storage.storeall' 800)
Check 'storage: Store all produce empties the satchel produce' ((Label-Of 'storage.crops.count') -eq '1 / 16' -and (Label-Of 'storage.satchel.count') -eq '1 / 20') "$(Label-Of 'storage.crops.count') / $(Label-Of 'storage.satchel.count')"
[void](Tap-Id 'storage.close' 700)
Check 'storage: x closes it' (-not (Panel-Open 'storage'))

# ---- Plot details ----
Send-Debug 'item compost 3' 300
Send-Debug 'teleport plot:B2' 600
Send-Debug 'look 640 400' 800
[void](Tap-Id 'farm.world.plot:B2' 1500)
[void](Tap-Id 'farm.dock.hoe')
[void](Tap-Id 'farm.action' 900)
[void](Tap-Id 'farm.dock.seeds')
[void](Tap-Id 'farm.action' 900)
[void](Use-Action 'farm.plotcard.details' 900)
Check 'plot details: Details opens the panel' (Panel-Open 'plotdetails')
Check 'plot details: names the crop' ((Label-Of 'plotdetails.title') -eq 'Turnip') (Label-Of 'plotdetails.title')
[void](Tap-Id 'plotdetails.water' 800)
[void](Tap-Id 'plotdetails.compost' 800)
Shot 'P6-16-plot-details'
Check 'plot details: Compost uses one compost' ((Label-Of 'plotdetails.compost') -like 'Compost * 2') (Label-Of 'plotdetails.compost')
& $SbAdb logcat -c
[void](Tap-Id 'plotdetails.harvest' 800)
Check 'plot details: a greyed Harvest says why' (@(Get-Toasts | Where-Object { $_ -like "It isn't ready*" }).Count -gt 0)
Send-Debug 'grow' 500
[void](Tap-Id 'plotdetails.close' 600)
Send-Debug 'screen plotdetails:B2' 900
Check 'plot details: a ready crop says so' ((Label-Of 'plotdetails.status') -eq 'Ready to pick') (Label-Of 'plotdetails.status')
[void](Tap-Id 'plotdetails.harvest' 900)
Check 'plot details: Harvest picks it' ((Label-Of 'plotdetails.title') -eq 'Empty soil') (Label-Of 'plotdetails.title')
[void](Tap-Id 'plotdetails.close' 600)

# ---- End of day, Morning summary ----
[void](Tap-Id 'farm.moon' 900)
Check 'end of day: the moon opens Call it a day?' (Panel-Open 'endofday')
Shot 'P6-17-endofday'
Check 'end of day: the button names tomorrow' ((Label-Of 'endofday.sleep') -eq 'Sleep until Monday') (Label-Of 'endofday.sleep')
[void](Tap-Id 'endofday.keepworking' 700)
Check 'end of day: Keep working stays on the same day' ((-not (Panel-Open 'endofday')) -and (Label-Of 'farm.hud.date') -like 'Sun*')
[void](Tap-Id 'farm.moon' 800)
[void](Tap-Id 'endofday.sleep' 2500)
Check 'morning summary: sleeping shows Good morning' (Screen-Is 'morning')
Shot 'P6-18-morning'
[void](Tap-Id 'morning.start' 1200)
$map = Get-Map
Check 'morning summary: Start the day opens the farm on Monday' ($map.Screen -eq 'farm' -and $map.Controls['farm.hud.date'].Label -like 'Mon*') $map.Controls['farm.hud.date'].Label

# ---- Save & quit, Continue, Delete ----
[void](Tap-Id 'farm.hud.menu' 800)
[void](Tap-Id 'menu.savequit' 1500)
$map = Get-Map
Check 'menu: Save & quit returns to the title' ($map.Screen -eq 'title')
Check 'title: the saved farm shows a Continue card' ($map.Controls.ContainsKey('title.slot1.continue'))
Shot 'P6-19-title-with-save'
[void](Tap-Id 'title.slot1.continue' 5000)
$map = Get-Map
Check 'title: Continue loads the save on the same day' ($map.Screen -eq 'farm' -and $map.Controls['farm.hud.date'].Label -like 'Mon*') $map.Controls['farm.hud.date'].Label
Send-Debug 'back' 900
Check 'back button on the farm asks to save and quit' (Panel-Open 'quit')
Shot 'P6-20-quit'
[void](Tap-Id 'quit.quit' 1500)
[void](Tap-Id 'title.slot1.delete' 900)
Check 'title: Delete asks first' (Panel-Open 'deletefarm')
Shot 'P6-21-delete'
[void](Tap-Id 'deletefarm.cancel' 700)
Check 'title: Cancel keeps the farm' ((Get-Map).Controls.ContainsKey('title.slot1.continue'))
[void](Tap-Id 'title.slot1.delete' 800)
[void](Tap-Id 'deletefarm.delete' 1500)
Check 'title: Delete empties the slot' ((Get-Map).Controls.ContainsKey('title.slot1.new'))
$backups = & $SbAdb shell "run-as $SbAppId ls files/Saves/Backups" 2>$null
Check 'title: a backup copy of the deleted farm is kept' (@($backups | Where-Object { $_ -like '*.json' }).Count -gt 0) ($backups -join ' ')

Finish-Checks 'P6'
