# Phase 13 UI checks: the tutorial. Tip cards show once per place, in order, can be dismissed or switched off; How to play
# lists every topic, marks the ones seen, and opens from the menu, the title screen and a tip card; seen tips survive Save & quit.
#   .\scripts\ui\checks\P13-tutorial.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

Restart-App                      # starts with tips off for the other checks
Send-Debug 'deleteslots' 1500
Send-Debug 'setting tips on' 600
Send-Debug 'newfarm 2026 1' 5000

# ---- The first farm tips come one visit at a time ----
Check 'tips: a new farm opens with the Getting around card' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'Getting around') (Label-Of 'tip.title')
Shot 'P13-01-tip-getting-around'
Check 'tips: the card has Got it, How to play and Turn tips off' ((Has 'tip.gotit') -and (Has 'tip.guide') -and (Has 'tip.off'))
[void](Tap-Id 'tip.gotit' 800)
Check 'tips: Got it closes the card' (-not (Panel-Open 'tip'))

Send-Debug 'screen farm' 1200
Check 'tips: the next time the farm opens, the next card comes (The tool dock)' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'The tool dock') (Label-Of 'tip.title')
Shot 'P13-02-tip-tool-dock'
[void](Tap-Id 'tip.gotit' 800)
Send-Debug 'screen farm' 1200
Check 'tips: then Farm charm (added in Phase 14)' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'Farm charm') (Label-Of 'tip.title')
[void](Tap-Id 'tip.gotit' 800)
Send-Debug 'screen farm' 1200
Check 'tips: then Stamina, not time' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'Stamina, not time') (Label-Of 'tip.title')
[void](Tap-Id 'tip.gotit' 800)
Send-Debug 'screen farm' 1200
Check 'tips: after that the farm shows no more cards' (-not (Panel-Open 'tip'))

# ---- A different place has its own card; Turn tips off stops them ----
Send-Debug 'screen satchel' 1200
Check 'tips: the satchel has its own card' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'Your satchel') (Label-Of 'tip.title')
Check 'tips: the satchel is still open underneath' (Panel-Open 'satchel')
[void](Tap-Id 'tip.off' 900)
$said = @((Get-Toasts) -match 'Tips are off').Count -gt 0
$gone = -not (Panel-Open 'tip')
Check 'tips: Turn tips off closes the card and says so' ($said -and $gone) "said=$said gone=$gone"
Send-Debug 'closepanels' 500
Send-Debug 'screen map' 1500
Check 'tips: with tips off the map shows no card' (-not (Panel-Open 'tip'))
Send-Debug 'screen farm' 800

# ---- How to play ----
Send-Debug 'screen guide' 1500
[void](Tap-Id 'guide.section.howto' 900)   # P22: the Field guide opens with its sections closed
Check 'guide: it lists the topics' ((Has 'guide.topic.map') -and (Has 'guide.topic.farm-basics') -and (Has 'guide.topic.store'))
Check 'guide: a topic that was seen is marked with a tick' ((Label-Of 'guide.topic.farm-basics') -like '*Getting around') (Label-Of 'guide.topic.farm-basics')
Check 'guide: a topic not seen has no tick' ((Label-Of 'guide.topic.map') -notlike '*✓*') (Label-Of 'guide.topic.map')
Shot 'P13-03-guide'
[void](Tap-Id 'guide.topic.farm-stamina' 900)
Check 'guide: tapping a topic shows it' ((Label-Of 'guide.title') -eq 'Stamina, not time') (Label-Of 'guide.title')
Check 'guide: the text says nothing is timed' ((Label-Of 'guide.text') -like '*Nothing here is timed*') (Label-Of 'guide.text')
# P22: scroll the contents a little at a time until the row is fully inside the list (below the search box)
for ($i = 0; $i -lt 8; $i++) {
    $row = (Get-Map).Controls['guide.topic.map']
    if ($row -and $row.Y -gt 330 -and ($row.Y + $row.H) -lt 1030) { break }
    if ($row -and $row.Y -le 330) { & $SbAdb shell input swipe 300 500 300 750 300 } else { & $SbAdb shell input swipe 300 900 300 650 300 }
    Start-Sleep -Milliseconds 700
}
[void](Tap-Id 'guide.topic.map' 900)
Check 'guide: the list scrolls, and a topic further down opens' ((Label-Of 'guide.title') -eq 'The village map') (Label-Of 'guide.title')
Check 'guide: Tips are shown as Off' ((Label-Of 'guide.tips') -eq 'Tips while you play: Off') (Label-Of 'guide.tips')
[void](Tap-Id 'guide.tips' 800)
Check 'guide: the switch turns tips on, in words' ((Label-Of 'guide.tips') -eq 'Tips while you play: On') (Label-Of 'guide.tips')
Shot 'P13-04-guide-map-topic'

# ---- A card for a place not yet seen, and its How to play link ----
Send-Debug 'screen map' 1500
Check 'tips: with tips on again, the map card comes' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'The village map') (Label-Of 'tip.title')
[void](Tap-Id 'tip.guide' 1200)
Check 'tips: How to play on the card opens the guide' ((Screen-Is 'guide') -and -not (Panel-Open 'tip'))

# ---- The other ways in ----
Send-Debug 'closepanels' 400
Send-Debug 'screen farm' 800
Send-Debug 'screen menu' 1200
Check 'menu: it has a How to play button' (Has 'menu.guide')
Shot 'P13-05-menu-guide'
[void](Tap-Id 'menu.guide' 1200)
Check 'menu: How to play opens the guide' (Screen-Is 'guide')
[void](Tap-Id 'guide.back' 1200)
Check 'guide: Back from the menu puts the menu back' ((Screen-Is 'farm') -and (Panel-Open 'menu'))
Send-Debug 'closepanels' 400
Send-Debug 'screen settings' 1500
Check 'settings: it has its own tip card (tips are on again)' ((Panel-Open 'tip') -and (Label-Of 'tip.title') -eq 'Settings') (Label-Of 'tip.title')
[void](Tap-Id 'tip.gotit' 800)
[void](Tap-Id 'settings.tab.help' 600)
& $SbAdb shell input swipe 1200 950 1200 200 300
Start-Sleep -Milliseconds 500
& $SbAdb shell input swipe 1200 950 1200 200 300
Start-Sleep -Milliseconds 800
Shot 'P13-07-settings-help'
Check 'settings: a Tips switch and a How to play row' ((Has 'settings.tips') -and (Has 'settings.guide'))
Send-Debug 'screen title' 1500
Check 'title: it has a How to play button' (Has 'title.guide')
Shot 'P13-06-title-guide'
[void](Tap-Id 'title.guide' 1200)
[void](Tap-Id 'guide.section.howto' 900)
Check 'title: How to play opens the guide' ((Screen-Is 'guide') -and (Has 'guide.topic.farm-basics'))
[void](Tap-Id 'guide.back' 1200)
Check 'guide: Back from the title returns to the title' (Screen-Is 'title')

# ---- Seen tips are saved with the farm ----
Send-Debug 'screen farm' 800
Send-Debug 'closepanels' 400
Send-Debug 'screen menu' 1000
[void](Tap-Id 'menu.savequit' 1800)
Check 'save: Save and quit goes to the title' (Screen-Is 'title')
[void](Tap-Id 'title.slot1.continue' 3000)
Check 'save: the farm opens again with no card (those tips were already read)' ((Screen-Is 'farm') -and -not (Panel-Open 'tip'))
Send-Debug 'screen guide' 1500
[void](Tap-Id 'guide.section.howto' 900)   # P22: the Field guide opens with its sections closed
Check 'save: How to play still shows the tick on Getting around' ((Label-Of 'guide.topic.farm-basics') -like '*Getting around') (Label-Of 'guide.topic.farm-basics')

Send-Debug 'setting tips off' 400
Finish-Checks 'P13'
