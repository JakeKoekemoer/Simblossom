# Phase 33 UI checks: the Debug menu as a QA tool (Debug builds).
#   * sections down the left (Money, Items & seeds, Friendship, Time & story, Buildings, Animals & gathering, Player & tools, Screens & tools)
#   * number boxes and pick lists instead of a wall of one-shot buttons; every action says what changed (status line, detail line, toast)
#   * the old "+500" chip still says "Added 500 coins." (P22-playtest.ps1 taps it)
# It starts a new farm in -Slot (default 3) and never deletes the other save slots.
#   .\scripts\ui\checks\P33-debug.ps1 [-Slot 3]
param([int]$Slot = 3)
. "$PSScriptRoot\Common.ps1"

function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Coins { [int]((Label-Of 'farm.hud.coins') -replace '[^0-9]', '') }
function Status { Label-Of 'debug.status' }

# Scrolls the section body (debug.body) until a control is fully inside it. Long sections run past the bottom of the panel.
function Show-Id([string]$Id) {
    for ($i = 0; $i -lt 6; $i++) {
        $map = Get-Map
        $c = $map.Controls[$Id]; $body = $map.Controls['debug.body']
        if (-not $c -or -not $body) { return }
        $top = $body.Y + 10; $bottom = $body.Y + $body.H - 10
        if ($c.Y -ge $top -and ($c.Y + $c.H) -le $bottom) { return }
        $x = $body.X + [int]($body.W / 2); $mid = $body.Y + [int]($body.H / 2)
        $by = if (($c.Y + $c.H) -gt $bottom) { [Math]::Min(($c.Y + $c.H) - $bottom + 60, [int]($body.H / 2) - 20) } else { -[Math]::Min($top - $c.Y + 60, [int]($body.H / 2) - 20) }
        & $SbAdb shell input swipe $x ($mid + [int]($by / 2)) $x ($mid - [int]($by / 2)) 700 | Out-Null
        Start-Sleep -Milliseconds 600
    }
}

# Taps a control of the section body, scrolling it into view first.
function Tap-In([string]$Id, [int]$WaitMs = 1200) { Show-Id $Id; return (Tap-Id $Id $WaitMs) }

# Types into a box: select what is there, type over it (digits one key at a time, which never drops one), then Enter to put the keyboard away.
function Type-Into([string]$Id, [string]$Text) {
    Show-Id $Id
    [void](Tap-Id $Id 1000)
    & $SbAdb shell input keycombination 113 29 | Out-Null   # Ctrl+A
    if ($Text -match '^[0-9]+$') { foreach ($ch in $Text.ToCharArray()) { & $SbAdb shell input keyevent (7 + [int][string]$ch) | Out-Null } }
    else { & $SbAdb shell input text $Text | Out-Null }
    & $SbAdb shell input keyevent 66 | Out-Null             # Enter
    Start-Sleep -Milliseconds 800
}

Restart-App
Send-Debug "newfarm 2026 $Slot" 5000
Send-Debug 'screen farm' 1500
Send-Debug 'tutorial skip' 900

# ---- Opening, and Money ----
[void](Tap-Id 'farm.hud.debug' 1200)
Check 'debug: the bug button opens the Debug menu' (Panel-Open 'debug') ''
Check 'debug: the sections are down the left' ((Has 'debug.tab.money') -and (Has 'debug.tab.items') -and (Has 'debug.tab.friends') -and (Has 'debug.tab.screens')) ''
Check 'debug: the summary line shows the gold' ((Label-Of 'debug.summary') -like '* gold *') (Label-Of 'debug.summary')
Shot 'P33-01-money'

[void](Tap-In 'debug.coins500' 1200)
Check 'money: +500 still says "Added 500 coins."' ((Status) -eq 'Added 500 coins.') (Status)
Check 'money: and the detail says what changed' ((Label-Of 'debug.detail') -like 'Gold * → * (+500).') (Label-Of 'debug.detail')

Type-Into 'debug.money.amount' '2500'
[void](Tap-In 'debug.money.add' 1200)
Check 'money: the action shows in a toast' ((@(Get-Toasts) -match '\+2,500').Count -gt 0) ''
Check 'money: Add takes the number typed' ((Status) -like 'Gold * → * (+2,500).') (Status)
Type-Into 'debug.money.amount' '777'
[void](Tap-In 'debug.money.set' 1200)
Check 'money: Set to sets it' ((Status) -like 'Gold * → 777.') (Status)
[void](Tap-In 'debug.money.remove' 1200)
Check 'money: Remove never goes below nothing' ((Status) -like 'Gold 777 → 0 *') (Status)

# ---- Items & seeds ----
[void](Tap-Id 'debug.tab.items' 1200)
Check 'items: the seed list and its box are there' ((Has 'debug.seed.pick') -and (Has 'debug.seed.qty')) ''
[void](Tap-In 'debug.seed.add' 1200)
Check 'items: Add seeds says how many there are now' ((Status) -like '* → *.') (Status)
Check 'items: crops come in qualities' (Has 'debug.item.quality') ''
[void](Tap-In 'debug.item.quality.2' 600)
[void](Tap-In 'debug.item.add' 1200)
Check 'items: an exceptional crop is added' ((Status) -like '*(exceptional) * → *.') (Status)
Shot 'P33-02-items'
[void](Tap-In 'debug.item.kind.3' 1200)
Check 'items: materials have no quality to pick' (-not (Has 'debug.item.quality')) ''
[void](Tap-In 'debug.item.add' 1200)
Check 'items: a material is added' ((Status) -like '* → *.') (Status)
Type-Into 'debug.space.satchel' '40'
[void](Tap-In 'debug.space.satchel.set' 1200)
Check 'items: satchel spaces are set' ((Status) -like 'Satchel spaces * → 40.') (Status)

# ---- Fields & crops ----
[void](Tap-Id 'debug.tab.fields' 1200)
[void](Tap-In 'debug.fields.digup' 1200)
[void](Tap-In 'debug.fields.weed' 1200)
[void](Tap-In 'debug.fields.plant' 1200)
Check 'fields: every empty plot is planted' ((Status) -like 'Planted * on * plots.') (Status)
[void](Tap-In 'debug.fields.water' 1200)
Check 'fields: every plot is watered' ((Status) -like 'Watered all * plots.') (Status)
[void](Tap-In 'debug.fields.dry' 1200)
Check 'fields: and dried again' ((Status) -like 'Dried all * plots.') (Status)
[void](Tap-In 'debug.fields.keepwatered.on' 1200)
Check 'fields: Keep watered switches on' ((Status) -like 'Keep watered is on*') (Status)
[void](Tap-In 'debug.fields.grownights' 1200)
Check 'fields: crops grow a night' ((Status) -like '* plots grew 1 night.') (Status)
[void](Tap-In 'debug.grow' 1200)
Check 'fields: Ready to pick grows every crop' ((Status) -like '* ready to pick.') (Status)
Shot 'P33-02b-fields'
[void](Tap-In 'debug.fields.keepwatered.off' 1200)
Check 'fields: Keep watered switches off' ((Status) -eq 'Keep watered is off.') (Status)

# ---- Friendship ----
[void](Tap-Id 'debug.tab.friends' 1200)
[void](Tap-In 'debug.friend.hearts.4' 600)
[void](Tap-In 'debug.friend.sethearts' 1200)
Check 'friendship: hearts are set' ((Status) -like '*4 of 5 hearts.') (Status)
Type-Into 'debug.friend.points' '150'
[void](Tap-In 'debug.friend.remove' 1200)
Check 'friendship: points can go down' ((Status) -like '*: 400 → 250 points, 2 of 5 hearts.') (Status)
Shot 'P33-03-friendship'
[void](Tap-In 'debug.friend.pick' 1500)
Shot 'P33-04-resident-list'
& $SbAdb shell input keyevent 4 | Out-Null
Start-Sleep -Milliseconds 900
Check 'friendship: the resident list closes and the menu stays' (Panel-Open 'debug') ''

# ---- Time & story ----
[void](Tap-Id 'debug.tab.time' 1200)
[void](Tap-In 'debug.time.chapter.2' 600)
[void](Tap-In 'debug.time.setchapter' 1200)
Check 'time: the chapter is set' ((Status) -like 'Chapter * → 3.') (Status)
Type-Into 'debug.time.flag' 'qa.check'
[void](Tap-In 'debug.time.setflag' 1200)
Check 'time: a flag is set' ((Status) -eq 'Flag qa.check 0 → 1.') (Status)
[void](Tap-In 'debug.time.readflag' 1200)
Check 'time: and read back' ((Status) -eq 'Flag qa.check is 1.') (Status)
Type-Into 'debug.time.day' '30'
[void](Tap-In 'debug.time.setdate' 1200)
Check 'time: the date is set' ((Status) -like 'Date * → *.') (Status)
Shot 'P33-05-time'

# ---- Buildings ----
[void](Tap-Id 'debug.tab.buildings' 1200)
[void](Tap-In 'debug.build.level.1' 600)
[void](Tap-In 'debug.build.setlevel' 1200)
Check 'buildings: a level is set and named' ((Status) -like '* Lv * → Lv 2 (*).') (Status)
Shot 'P33-06-buildings'

# ---- Animals & gathering ----
[void](Tap-Id 'debug.tab.animals' 1200)
[void](Tap-In 'debug.animals.hens' 1200)
Check 'animals: the hens arrive' ((Status) -like 'The hens have arrived*') (Status)
[void](Tap-In 'debug.gather.refill' 1200)
Check 'gathering: every place is refilled' ((Status) -eq 'Every gathering place is full again.') (Status)
Shot 'P33-07-animals'

# ---- Player & tools ----
[void](Tap-Id 'debug.tab.player' 1200)
[void](Tap-In 'debug.stamina' 1200)
Check 'player: Full stamina says so' ((Status) -like 'Stamina * → *.') (Status)
[void](Tap-In 'debug.player.settool' 1200)
Check 'player: a tool level is set' ((Status) -like '* Lv * → Lv *.') (Status)
Shot 'P33-08-player'

# ---- Screens & tools ----
[void](Tap-Id 'debug.tab.screens' 1200)
Check 'screens: the screen list and Open are there' ((Has 'debug.screen.pick') -and (Has 'debug.screen.open')) ''
[void](Tap-In 'debug.probe' 1200)
Check 'screens: Probe report says so' ((Status) -eq 'Probe written to logcat.') (Status)
Shot 'P33-09-screens'

[void](Tap-Id 'debug.close' 900)
Check 'debug: the menu closes' (-not (Panel-Open 'debug')) ''

Finish-Checks 'P33'
