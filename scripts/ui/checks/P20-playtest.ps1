# Phase 20 UI checks: the fixes after the owner's play-test of Grandpa's holidays.
#   * the big figure on the creator card is redrawn when Woman / Man / Non-binary is toggled (the brows and lashes change)
#   * (later steps add: names first and Classic by default, the card never covering the button to press, the fishing step lighting two
#     things, the farmer at the road edge after the map, no Good morning behind the goodbye)
#   .\scripts\ui\checks\P20-playtest.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 } while ((Get-Date) -lt $deadline)
    return $false
}

Add-Type -AssemblyName System.Drawing

# A fingerprint of the face of the figure on the creator card: the pixels of its brows and eyes, from a screenshot (2400 x 1080).
function Doll-Face-Print([string]$Name) {
    Shot $Name
    $path = Join-Path $SbScreens "$Name.png"
    $bmp = New-Object System.Drawing.Bitmap $path
    try {
        $sum = 0L
        for ($y = 400; $y -lt 480; $y += 2) { for ($x = 280; $x -lt 440; $x += 2) { $c = $bmp.GetPixel($x, $y); $sum = ($sum * 31 + $c.R * 65536 + $c.G * 256 + $c.B) % 2147483629 } }
        return $sum
    } finally { $bmp.Dispose() }
}

Restart-App
Send-Debug 'deleteslots' 1500

# ---- The names come first, and the farm name follows the player's name ----
[void](Tap-Id 'title.slot1.new' 1500)
Check 'names: New farm opens on naming the farm' ((Screen-Is 'newfarm') -and ((Label-Of 'newfarm.title') -eq 'Name your farm') -and ((Label-Of 'newfarm.step') -eq 'Step 1 of 2')) (Label-Of 'newfarm.title')
Check 'names: Classic is the pace to begin with' ((Label-Of 'newfarm.pacenote') -like 'Dry crops slow down*') (Label-Of 'newfarm.pacenote')
Check 'names: the farm name is built from the name' ((Label-Of 'newfarm.preview.farm') -eq 'of Rowan''s Farm') (Label-Of 'newfarm.preview.farm')
[void](Tap-Id 'newfarm.name' 900)
& $SbAdb shell input keyevent KEYCODE_MOVE_END | Out-Null
for ($i = 0; $i -lt 12; $i++) { & $SbAdb shell input keyevent KEYCODE_DEL | Out-Null }
& $SbAdb shell input text 'Sam' | Out-Null
Start-Sleep -Milliseconds 900
Shot 'P20-05-typed-name'
Check 'names: typing the name changes the card' ((Label-Of 'newfarm.preview.name') -eq 'Sam') (Label-Of 'newfarm.preview.name')
Check 'names: and the farm name follows it' ((Label-Of 'newfarm.preview.farm') -eq 'of Sam''s Farm') (Label-Of 'newfarm.preview.farm')
& $SbAdb shell input keyevent KEYCODE_BACK | Out-Null
Start-Sleep -Milliseconds 700
[void](Tap-Id 'newfarm.suggest' 900)
Check 'names: Suggest uses the name too' ((Label-Of 'newfarm.preview.farm') -eq 'of Sam''s Patch') (Label-Of 'newfarm.preview.farm')
Shot 'P20-06-suggest'
Check 'names: Design your farmer is the way on' (Has 'newfarm.next') ''
Next-To-Look 1000
Check 'names: and the farm name is kept on the farmer step' ((Label-Of 'newfarm.preview.farm') -eq 'of Sam''s Patch') (Label-Of 'newfarm.preview.farm')

# ---- The figure follows the toggle ----
Check 'creator: the farmer step opens' ((Screen-Is 'newfarm') -and ((Label-Of 'newfarm.title') -eq 'Your farmer')) ''
[void](Tap-Id 'newfarm.farmer.woman' 1200)
$woman = Doll-Face-Print 'P20-01-woman'
[void](Tap-Id 'newfarm.farmer.man' 1200)
$man = Doll-Face-Print 'P20-02-man'
[void](Tap-Id 'newfarm.farmer.nb' 1200)
$nb = Doll-Face-Print 'P20-03-nb'
[void](Tap-Id 'newfarm.farmer.woman' 1200)
$womanAgain = Doll-Face-Print 'P20-04-woman-again'
Check 'gender: Man changes the face on the big figure (the brows)' ($man -ne $woman) "woman=$woman man=$man"
Check 'gender: Non-binary changes it again' (($nb -ne $man) -and ($nb -ne $woman)) "nb=$nb"
Check 'gender: going back to Woman gives the same face as the first time' ($womanAgain -eq $woman) "$womanAgain vs $woman"

# ---- Leaving the farm: the farmer goes to the road edge, and the map token starts from the farm ----
# (the road edge, where the bus left them, is the spawn point (1180, 640); the farm is 1480 by 700)
function Farmer-Where {
    & $SbAdb logcat -c
    Send-Debug 'where' 700
    $line = @(& (Join-Path $UiDir 'Get-UiMap.ps1') -Raw) | Where-Object { $_ -match '^note farmer x=' } | Select-Object -Last 1
    if ($line -match 'x=(-?[0-9.]+) y=(-?[0-9.]+)') { return [pscustomobject]@{ X = [double]$Matches[1]; Y = [double]$Matches[2] } }
    return $null
}
function Token-Left { $m = Get-Map; $t = $m.Controls['map.token']; if (-not $t) { return $false }; return (($t.X + $t.W / 2) -lt 0.25 * $m.ViewW) }

Restart-App
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'screen farm' 1200
Send-Debug 'teleport building:cottage' 1500
$where = Farmer-Where
Check 'leave: before the map the farmer is at the cottage, not at the road edge' (($where -ne $null) -and ([math]::Abs($where.X - 1180) -gt 100)) "x=$($where.X) y=$($where.Y)"
[void](Tap-Id 'farm.hud.map' 1500)
Check 'leave: the map opens with the token on the farm' ((Screen-Is 'map') -and (Token-Left)) ''
[void](Tap-Id 'map.close' 1500)
$where = Farmer-Where
Check 'leave: back on the farm the farmer is at the road edge, where the bus left them' (($where -ne $null) -and ([math]::Abs($where.X - 1180) -lt 3) -and ([math]::Abs($where.Y - 640) -lt 3)) "x=$($where.X) y=$($where.Y)"
Shot 'P20-07-road-edge'
# the token comes home: walk it to the market, close, and open the map again from the farm
[void](Tap-Id 'farm.hud.map' 1500)
[void](Tap-Id 'map.building.market' 2500)
Check 'leave: the token walked to the market' (-not (Token-Left)) ''
[void](Tap-Id 'map.close' 1500)
[void](Tap-Id 'farm.hud.map' 1500)
Check 'leave: opened again from the farm, the token is back on the farm' ((Screen-Is 'map') -and (Token-Left)) ''
Shot 'P20-08-token-home'
[void](Tap-Id 'map.close' 1200)

# ---- The fishing step lights the bar with the green zone and the Hold button together ----
# True when the middle of a control sits inside the ring (the first, or the second one that only the fishing step lights).
function Ring-Around([string]$IdOrPrefix, [string]$RingId = 'tutorial.ring') {
    $m = Get-Map
    $ring = $m.Controls[$RingId]
    if (-not $ring) { return $false }
    foreach ($t in @($m.Controls.Values | Where-Object { $_.Id -eq $IdOrPrefix -or $_.Id -like "$IdOrPrefix*" })) {
        $cx = $t.X + $t.W / 2; $cy = $t.Y + $t.H / 2
        if ($cx -ge $ring.X - 40 -and $cx -le $ring.X + $ring.W + 40 -and $cy -ge $ring.Y - 40 -and $cy -le $ring.Y + $ring.H + 40) { return $true }
    }
    return $false
}

Restart-App
Send-Debug 'deleteslots' 1500
Begin-Practice
Send-Debug 'tutorial 45' 1500        # the pond step gives the rod
Send-Debug 'walk pond' 400
$opened = Wait-Until { (Label-Of 'farm.action') -eq 'Fish' } 45
Check 'fishing: at the pond the green button says Fish' $opened ''
[void](Tap-Id 'farm.action' 700)
# The bite window is short and the probe is slow: the moment the probe sees the hint, tap the round button where it is (as P14-fishing does).
$bite = $false
$deadline = (Get-Date).AddSeconds(30)
while ((Get-Date) -lt $deadline) {
    $hint = (Get-Map).Controls['farm.fishing.hint']
    if ($hint -and $hint.Label -like '*bite*Tap*') { $bite = $true; break }
}
& $SbAdb shell input tap 2217 933
Check 'fishing: a bite came and the button was tapped' $bite ''
$reeling = Wait-Until { Has 'farm.fishing.reel' } 6
Check 'fishing: the reel bar is on screen' $reeling ''
$landing = ((Label-Of 'tutorial.title') -eq 'Land the fish')
Check 'fishing: the step is Land the fish' $landing (Label-Of 'tutorial.title')
Check 'fishing: the bar with the green zone is ringed' (Ring-Around 'farm.fishing.reel') ''
Check 'fishing: and the Hold button is ringed too' (Ring-Around 'farm.fishing.hold' 'tutorial.ring.2') ''
Check 'fishing: the card is clear of both rings' (Card-Clear) ''
Shot 'P20-09-fishing-two-lit'

Finish-Checks 'P20'
