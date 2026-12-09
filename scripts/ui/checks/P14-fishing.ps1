# SB-9 to SB-15 pond fishing UI checks: the pond card, cast, bite, reel, the Catch card for a Common, a Rare, a Very rare and the Legendary fish,
# the Pond almanac, fish in the satchel and at the store counter, and the rod recipes at the workshop.
#   .\scripts\ui\checks\P14-fishing.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 }
    return $false
}
# Presses and holds a control for some milliseconds (the reel needs the button held).
function Hold-Id([string]$Id, [int]$Ms) {
    $map = Get-Map
    $c = $map.Controls[$Id]
    if (-not $c) { return $false }
    $x = $c.X + [int]($c.W / 2); $y = $c.Y + [int]($c.H / 2)
    & $SbAdb shell input swipe $x $y $x $y $Ms
    return $true
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# 1. The pond card, before the rod.
Send-Debug 'walk pond' 400
$opened = Wait-Until { (Label-Of 'farm.action') -eq 'No rod' } 45
Check 'pond: walking to the pond opens its card' $opened
Check 'pond: the card names the water in words' ((Label-Of 'farm.pond.state') -match 'Still water|Rain patters|Something is moving') (Label-Of 'farm.pond.state')
Check 'pond: the card has the almanac button' (Action-Offered 'farm.pond.almanac' 'Almanac')
Shot 'P14-fishing-01-pond-no-rod'
[void](Tap-Id 'farm.action' 500)
Check 'pond: casting without a rod says why' ((Get-Toasts) -contains 'You need a rod') ((Get-Toasts) -join '|')

# 2. With the rod (as after the Prologue).
Send-Debug 'item rod 1' 300
[void](Tap-Id 'farm.pond.close' 300)
Send-Debug 'walk pond' 400
[void](Wait-Until { (Label-Of 'farm.action') -eq 'Fish' } 12)
Check 'pond: with the rod the card names it' ((Label-Of 'farm.pond.state') -like '*Battered rod*') (Label-Of 'farm.pond.state')
Shot 'P14-fishing-02-pond-with-rod'

# 3. Cast, wait, bite.
[void](Tap-Id 'farm.action' 700)
# The bite window is short and the probe is slow: the moment the probe sees the hint, tap the button where it is (the green action button's place).
# SB-33: while the line is out and nothing has bitten, the tap button is shown but disabled; read the hint and the button from the same snapshot.
$sawWaiting = $false; $waitingHint = ''; $waitingEnabled = $true; $biteEnabled = $false; $bite = $false
$deadline = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $deadline) {
    $m = Get-Map
    $hintCtl = $m.Controls['farm.fishing.hint']; $holdCtl = $m.Controls['farm.fishing.hold']
    $hint = if ($hintCtl) { $hintCtl.Label } else { '' }
    if (-not $sawWaiting -and $hint -like '*Waiting*' -and $holdCtl) { $sawWaiting = $true; $waitingHint = $hint; $waitingEnabled = $holdCtl.Enabled; Shot 'P14-fishing-03b-waiting-button-disabled' }
    if ($hint -like '*bite*Tap*') { $bite = $true; if ($holdCtl) { $biteEnabled = $holdCtl.Enabled }; break }
}
& $SbAdb shell input tap 2217 933
Check 'cast: the tap button is shown but disabled while waiting (SB-33)' ($sawWaiting -and -not $waitingEnabled) "hint=$waitingHint | enabled=$waitingEnabled"
Check 'cast: a hint says the line is out, in words' ($waitingHint -match 'Casting|Waiting') $waitingHint
Check 'cast: the waiting hint points to the button at the bottom right (SB-33)' ($waitingHint -like '*bottom right*') $waitingHint
Check 'bite: the tap button is enabled at the bite (SB-33)' ($bite -and $biteEnabled) "enabled=$biteEnabled"
Check 'bite: the hint says something bit, and the big button tapped at once sets the hook' $bite
Start-Sleep -Milliseconds 300

# 4. Reel: hold the button until the fish lands (Relaxed pace never loses it).
$reeling = Wait-Until { Has 'farm.fishing.reel' } 6
Check 'reel: the reel bar shows' $reeling
Check 'reel: the progress is in words and numbers' ((Label-Of 'farm.fishing.progress') -match '\d+%') (Label-Of 'farm.fishing.progress')
Shot 'P14-fishing-05-reel'
$landed = $false
for ($i = 0; $i -lt 12 -and -not $landed; $i++) {
    [void](Hold-Id 'farm.fishing.hold' 2500)
    $landed = Has 'farm.catch.keep'
}
Check 'reel: holding the button lands the fish and opens the Catch card' $landed
Check 'catch: the card names the fish and gives its length in words' ((Label-Of 'farm.catch.length') -match 'cm') (Label-Of 'farm.catch.length')
Check 'catch: the card gives its price in words' ((Label-Of 'farm.catch.price') -like 'About*coin*at the store') (Label-Of 'farm.catch.price')
Shot 'P14-fishing-06-catch-card'
[void](Tap-Id 'farm.catch.keep' 800)
Check 'catch: Keep closes the card' (-not (Has 'farm.catch.keep'))
Check 'catch: the pond card comes back for the next cast' ((Label-Of 'farm.action') -eq 'Fish')

# A second cast, only to look at the bite (the picture is taken as soon as the hint says so; a missed bite is no failure).
[void](Tap-Id 'farm.action' 500)
if (Wait-Until { (Label-Of 'farm.fishing.hint') -like '*bite*Tap*' } 20) { Shot 'P14-fishing-04-bite'; & $SbAdb shell input tap 2217 933; Start-Sleep -Milliseconds 400 }
Check 'bite: the picture of the bite was taken' (Test-Path (Join-Path $SbRepoRoot 'docs\overnight\screens\P14-fishing-04-bite.png'))
for ($i = 0; $i -lt 12 -and -not (Has 'farm.catch.keep'); $i++) { [void](Hold-Id 'farm.fishing.hold' 2500) }
if (Has 'farm.catch.keep') { [void](Tap-Id 'farm.catch.keep' 800) } else { [void](Tap-Id 'farm.pond.close' 400) }

# 5. Rare catches by the debug command: a Common, a Rare, a Very rare and the Legendary.
Send-Debug 'catch minnow' 900
Check 'common: the card opens' (Has 'farm.catch.keep')
Shot 'P14-fishing-07-catch-common'
[void](Tap-Id 'farm.catch.release' 700)
Send-Debug 'catch trout' 900
Check 'rare: the card opens' (Has 'farm.catch.keep')
Check 'rare: the tier is named' ((Label-Of 'farm.catch.tier') -eq 'Rare') (Label-Of 'farm.catch.tier')
Shot 'P14-fishing-08-catch-rare'
[void](Tap-Id 'farm.catch.keep' 700)
Send-Debug 'catch mirror' 900
Check 'very rare: the tier is named' ((Label-Of 'farm.catch.tier') -eq 'Very rare') (Label-Of 'farm.catch.tier')
Shot 'P14-fishing-09-catch-very-rare'
[void](Tap-Id 'farm.catch.keep' 700)
Send-Debug 'catch blossom' 1200
Check 'legendary: the card opens with the line from the ticket' ((Label-Of 'farm.catch.special') -like 'A Golden Blossom Carp. The shopkeeper will not believe you.*') (Label-Of 'farm.catch.special')
Shot 'P14-fishing-10-catch-legendary'
Start-Sleep -Milliseconds 800
Shot 'P14-fishing-10b-legendary-shimmer'
[void](Tap-Id 'farm.catch.keep' 700)

# 6. The almanac.
Send-Debug 'screen journal:pond' 1200
Check 'almanac: the Pond tab shows' (Has 'journal.pond.heading')
Check 'almanac: it counts the fish kept' ((Label-Of 'journal.pond.summary') -match 'of 14 fish caught') (Label-Of 'journal.pond.summary')
Check 'almanac: a slot for each fish' ((Has 'journal.pond.slot.minnow') -and (Has 'journal.pond.slot.blossom'))
Shot 'P14-fishing-11-almanac'
[void](Tap-Id 'journal.pond.tutorial' 700)
Check 'almanac: the how-to-fish card opens' (Has 'journal.pond.tips')
Shot 'P14-fishing-12-how-to-fish'

# 7. The fish are items: in the satchel and at the store counter on a weekday.
Send-Debug 'screen farm' 800
Send-Debug 'screen satchel' 900
Check 'satchel: the kept fish are tiles on the Produce tab' (Has 'satchel.fish.0')
Shot 'P14-fishing-13-satchel-fish'
Send-Debug 'closepanels' 500
Send-Debug 'screen counter:sell' 900
Check 'counter: each fish is a tile to choose' (Has 'counter.fish.0')
Shot 'P14-fishing-14-counter-fish'
[void](Tap-Id 'counter.fish.0' 700)
[void](Tap-Id 'counter.sell.confirm' 900)
Check 'counter: selling a fish says what it fetched' (((Get-Toasts) -join '|') -like '*Sold*coins*') ((Get-Toasts) -join '|')

# 8. The rod recipes at the workshop.
Send-Debug 'screen farm' 800
Send-Debug 'level workshop 2' 300
Send-Debug 'screen workshop' 900
[void](Tap-Id 'workshop.tab.tools' 600)
Check 'workshop: the Mended rod recipe is on the Tools tab' (Has 'workshop.recipe.rod2')
Check 'workshop: the Fine rod recipe is on the Tools tab' (Has 'workshop.recipe.rod3')
Shot 'P14-fishing-15-workshop-rods'

Finish-Checks 'P14-fishing'
