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

Finish-Checks 'P20'
