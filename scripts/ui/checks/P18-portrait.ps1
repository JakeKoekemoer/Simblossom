# Phase 18 UI checks: the phone follows how it is held on the front-end screens (title, quick settings, delete prompt, How to play, New farm)
# and the game is landscape. The emulator's sensor is upright, so these screens must lay out upright: every control inside the view,
# the name fields at the top where the keyboard does not cover them, a name can be typed, and Begin turns the screen to landscape with
# a hint to turn the phone.
#   .\scripts\ui\checks\P18-portrait.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

# The latest "note view w=.. h=.. portrait=.." line: the view in device pixels, and whether it is upright.
function View-State {
    & $SbAdb logcat -c
    Send-Debug 'view' 700
    $line = (& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like 'note view w=*' } | Select-Object -Last 1
    $state = @{}
    if ($line) { foreach ($pair in ($line -replace '^note view ', '') -split ' ') { $kv = $pair -split '=', 2; if ($kv.Count -eq 2) { $state[$kv[0]] = $kv[1] } } }
    return $state
}

# Every control that is showing lies inside the view (a few pixels of slop for shadows and rounding).
function Inside-View([string]$What, [string[]]$ExceptLike = @()) {
    $v = View-State
    $w = [double]$v['w']; $h = [double]$v['h']
    $m = Get-Map
    # A list that scrolls has rows out of view on purpose; the caller names them, and the first rows must still be inside.
    $isExcepted = { param($id) foreach ($pattern in $ExceptLike) { if ($id -like $pattern) { return $true } }; return $false }
    $outside = @($m.Controls.Values | Where-Object {
        $_.W -gt 4 -and $_.H -gt 4 -and -not (& $isExcepted $_.Id) -and ($_.X -lt -6 -or $_.Y -lt -6 -or ($_.X + $_.W) -gt $w + 6 -or ($_.Y + $_.H) -gt $h + 6)
    } | ForEach-Object { "$($_.Id) ($([int]$_.X),$([int]$_.Y) $([int]$_.W)x$([int]$_.H))" })
    Check "$What`: every control is inside the view ($([int]$w) x $([int]$h))" ($outside.Count -eq 0) ($outside -join '; ')
}

# A game session turns the emulator sideways, and a full-sensor screen then follows the emulator's virtual accelerometer: hold it upright.
& $SbAdb shell settings put system accelerometer_rotation 1 | Out-Null
& $SbAdb emu sensor set acceleration 0:9.81:0 | Out-Null
Start-Sleep -Seconds 3
Restart-App -Free
Send-Debug 'deleteslots' 1500
Send-Debug 'screen title' 1500

# ---- the title ----
$v = View-State
Check 'title: the phone is upright, so the screen is too' (($v['portrait'] -eq 'True') -and ([double]$v['h'] -gt [double]$v['w'])) "w=$($v['w']) h=$($v['h']) portrait=$($v['portrait'])"
Inside-View 'title'
Shot 'P18-01-title'
$logo = (Get-Map).Controls['title.slot1.new']
Check 'title: the three farms are stacked down the screen' ((Has 'title.slot1.new') -and (Has 'title.slot2.new') -and (Has 'title.slot3.new') -and ((Get-Map).Controls['title.slot1.new'].Y -lt (Get-Map).Controls['title.slot3.new'].Y))
Check 'title: Settings and How to play sit side by side under them' (((Get-Map).Controls['title.settings'].Y -gt (Get-Map).Controls['title.slot3.new'].Y) -and ([math]::Abs((Get-Map).Controls['title.settings'].Y - (Get-Map).Controls['title.guide'].Y) -lt 20))

# ---- the quick settings panel ----
[void](Tap-Id 'title.settings' 900)
Check 'quick settings: the panel opens' (Panel-Open 'quicksettings')
Inside-View 'quick settings'
Shot 'P18-02-quick-settings'
Check 'quick settings: the Sound tab has Music and Sound effects' ((Has 'settings.music') -and (Has 'settings.sound'))
[void](Tap-Id 'settings.tab.display' 600)
Check 'quick settings: the Display tab has Large text and Reduced effects' ((Has 'settings.largetext') -and (Has 'settings.reducedeffects'))
Inside-View 'quick settings display tab'
[void](Tap-Id 'quicksettings.done' 700)
Check 'quick settings: Done closes it' (-not (Panel-Open 'quicksettings'))

# ---- How to play ----
[void](Tap-Id 'title.guide' 1200)
[void](Tap-Id 'guide.section.howto' 900)   # P22: the Field guide opens with its sections closed
Check 'guide: the Field guide opens' (Screen-Is 'guide')
Inside-View 'guide' -ExceptLike 'guide.topic.*', 'guide.entry.*', 'guide.section.*', 'guide.fact.*', 'guide.seealso.*', 'guide.legend', 'guide.replay', 'guide.tips'
Shot 'P18-03-guide'
$list = (Get-Map).Controls['guide.list']; $reader = (Get-Map).Controls['guide.reader']
Check 'guide: the topics are above the reading panel when upright' (($null -ne $list) -and ($null -ne $reader) -and ($list.Y + $list.H -le $reader.Y + 4)) "list y=$($list.Y) h=$($list.H); reader y=$($reader.Y)"
$topic = (Get-Map).Controls.Keys | Where-Object { $_ -like 'guide.topic.*' } | Select-Object -Skip 3 -First 1
[void](Tap-Id $topic 700)
Check 'guide: tapping a topic shows it' (((Label-Of 'guide.title').Length -gt 2)) (Label-Of 'guide.title')
[void](Tap-Id 'guide.back' 1000)
Check 'guide: Back returns to the title' (Screen-Is 'title')

# ---- New farm, step 1: the names (P20), typing with the keyboard up ----
[void](Tap-Id 'title.slot1.new' 1500)
Check 'new farm: it opens on naming the farm' ((Screen-Is 'newfarm') -and ((Label-Of 'newfarm.title') -eq 'Name your farm')) (Label-Of 'newfarm.title')
Inside-View 'new farm step 1 (names)'
Shot 'P18-06-newfarm-names'
$v = View-State
$nameBox = (Get-Map).Controls['newfarm.name']; $farmBox = (Get-Map).Controls['newfarm.farmname']
Check 'typing: the name fields are in the top half, where the keyboard will not cover them' (($nameBox.Y + $nameBox.H -lt [double]$v['h'] * 0.5) -and ($farmBox.Y + $farmBox.H -lt [double]$v['h'] * 0.5)) "name bottom=$($nameBox.Y + $nameBox.H) farm bottom=$($farmBox.Y + $farmBox.H) view h=$($v['h'])"
[void](Tap-Id 'newfarm.name' 900)
& $SbAdb shell input keyevent KEYCODE_MOVE_END | Out-Null
& $SbAdb shell input keyevent --longpress KEYCODE_DEL | Out-Null
for ($i = 0; $i -lt 12; $i++) { & $SbAdb shell input keyevent KEYCODE_DEL | Out-Null }
& $SbAdb shell input text 'Willow' | Out-Null
Start-Sleep -Milliseconds 800
Shot 'P18-07-typing'
Check 'typing: the name typed with the keyboard up is on the farmer card' ((Label-Of 'newfarm.preview.name') -eq 'Willow') (Label-Of 'newfarm.preview.name')
& $SbAdb shell input keyevent KEYCODE_BACK | Out-Null   # closes the keyboard
Start-Sleep -Milliseconds 700
Check 'typing: the screen is still New farm after the keyboard closes' (Screen-Is 'newfarm')
Check 'typing: the farm name followed the name (Willow''s Farm) until it is typed over' ((Label-Of 'newfarm.preview.farm') -eq 'of Willow''s Farm') (Label-Of 'newfarm.preview.farm')


# ---- step 2: the farmer ----
[void](Tap-Id 'newfarm.next' 1200)
Check 'new farm: Design your farmer opens the farmer step' ((Label-Of 'newfarm.title') -eq 'Your farmer') (Label-Of 'newfarm.title')
Inside-View 'new farm step 2 (the farmer) (Skin)'
Shot 'P18-04-newfarm-skin'
Check 'new farm: the Skin tab shows five skin tiles in two rows of three' (((Has 'newfarm.tile.skin.4')) -and ((Get-Map).Controls['newfarm.tile.skin.3'].Y -gt (Get-Map).Controls['newfarm.tile.skin.0'].Y + 20) -and ([math]::Abs((Get-Map).Controls['newfarm.tile.skin.0'].Y - (Get-Map).Controls['newfarm.tile.skin.2'].Y) -lt 10))
foreach ($tab in 'hair', 'top', 'bottoms', 'shoes', 'hat', 'item') {
    [void](Tap-Id "newfarm.tab.$tab" 600)
    Inside-View "new farm step 2 (the farmer) ($tab tab)" -ExceptLike 'newfarm.tile.*'   # the tiles scroll sideways, so the later ones are out of view on purpose
}
[void](Tap-Id 'newfarm.tab.hair' 600)
Check 'new farm: the Hair tab has its colour swatches' (Has 'newfarm.haircolour.4')
Shot 'P18-05-newfarm-hair'
Check 'new farm: the three farmer buttons and previous / next fit under the tiles' ((Has 'newfarm.farmer.woman') -and (Has 'newfarm.farmer.nb') -and (Has 'newfarm.category.prev') -and (Has 'newfarm.category.next'))
[void](Tap-Id 'newfarm.farmer.man' 700)
Check 'new farm: choosing Man changes the card' ((Label-Of 'newfarm.preview.detail') -like 'Man*') (Label-Of 'newfarm.preview.detail')
[void](Tap-Id 'newfarm.farmer.woman' 600)
[void](Tap-Id 'newfarm.tab.skin' 600)
[void](Tap-Id 'newfarm.tile.skin.3' 600)
Check 'new farm: a tile can be chosen' (Has 'newfarm.tile.skin.3')


# ---- Begin: the game is landscape (the last forward button is Begin) ----
Check 'begin: the last category''s forward button says Begin' ((Has 'newfarm.category.next') -and (-not (Has 'newfarm.begin'))) ''
[void](Tap-Id 'newfarm.tab.item' 600)
Check 'begin: and it reads Begin' ((Label-Of 'newfarm.category.next.name') -eq 'Begin') (Label-Of 'newfarm.category.next.name')
[void](Tap-Id 'newfarm.category.next' 3500)
$toasts = Get-Toasts   # before View-State, which clears the log
$v = View-State
Check 'begin: the practice farm is on a landscape screen' ((Screen-Is 'farm') -and ($v['portrait'] -eq 'False') -and ([double]$v['w'] -gt [double]$v['h'])) "w=$($v['w']) h=$($v['h']) portrait=$($v['portrait'])"
Check 'begin: the screen says to turn the phone sideways' (@($toasts -match 'sideways').Count -gt 0) ($toasts -join ' | ')
Shot 'P18-08-game-landscape'

Finish-Checks 'P18'
