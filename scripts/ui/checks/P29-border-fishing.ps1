# Phase 29 UI checks: the trees round the farm are part of the ground, the farmer stops above the southern ones, and a
# landed fish is never lost by moving on. EMULATOR ONLY: it deletes the saved farms.
#   .\scripts\ui\checks\P29-border-fishing.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 }
    return $false
}
function Farmer-At {
    Send-Debug 'where' 700
    $line = @(& (Join-Path $UiDir 'Get-UiMap.ps1') -Raw) | Where-Object { $_ -match '^note farmer x=' } | Select-Object -Last 1
    if ($line -match 'x=(-?[0-9.]+) y=(-?[0-9.]+)') { return [pscustomobject]@{ X = [double]$Matches[1]; Y = [double]$Matches[2] } }
    return $null
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# 1. The four edges, furthest and closest. The world is 2280 by 700; the camera stops itself past the edge.
$edges = @{ north = '1000 -400'; south = '700 1200'; west = '-600 350'; east = '2900 350'; southwest = '-600 1200'; northeast = '2900 -400' }
foreach ($step in 1, 3, 5) {
    Send-Debug "zoom $step" 900
    foreach ($edge in $edges.Keys) {
        Send-Debug "look $($edges[$edge])" 1800
        Shot "P29-edge-$edge-zoom$step"
    }
}

# 2. The farmer stops above the southern trees.
Send-Debug 'zoom 3' 800
Send-Debug 'teleport building:cottage' 800
$south = $null
foreach ($x in 640, 1100) {
    Send-Debug "goto $x 700" 500
    $last = $null
    foreach ($i in 1..20) {
        Start-Sleep -Seconds 1
        $now = Farmer-At
        if ($last -and $now -and $now.X -eq $last.X -and $now.Y -eq $last.Y) { break }
        $last = $now
    }
    Check "south: walking to the bottom at x=$x stops above the trees" ($now -and $now.Y -le 664.5 -and $now.Y -gt 600) "farmer at $($now.X), $($now.Y)"
    Send-Debug "look $($now.X) 1200" 1500
    Shot "P29-farmer-at-south-$x"
}

# 3. A landed fish is not lost by tapping Fish again.
Send-Debug 'item rod 1' 300
Send-Debug 'walk pond' 400
[void](Wait-Until { (Label-Of 'farm.action') -eq 'Fish' } 45)
Send-Debug 'catch trout' 1200
Check 'catch: the Catch card is up' (Has 'farm.catch.keep')
Check 'catch: the Fish button is there beside it' ((Label-Of 'farm.action') -eq 'Fish') (Label-Of 'farm.action')
Shot 'P29-catch-before-fish'
[void](Tap-Id 'farm.action' 1200)
# Read the messages first: asking where the controls are clears the log they are in.
$said = (Get-Toasts) -join '|'
Check 'catch: it says the fish was kept' ($said -like '*Fish kept*') $said
Check 'catch: tapping Fish closes the card' (-not (Has 'farm.catch.keep'))
Check 'catch: and the line is cast again' (Has 'farm.fishing.hold')
Shot 'P29-catch-after-fish'
Send-Debug 'screen satchel' 1200
Check 'catch: the fish is in the satchel' (Wait-Until { Has 'satchel.fish.0' } 8)
Shot 'P29-satchel-fish'
Send-Debug 'closepanels' 500

# 4. Leaving the game keeps a waiting fish.
Send-Debug 'screen farm' 800
Send-Debug 'walk pond' 400
[void](Wait-Until { (Label-Of 'farm.action') -eq 'Fish' } 45)
Send-Debug 'catch minnow' 1200
$waiting = Has 'farm.catch.keep'
& $SbAdb shell input keyevent HOME
Start-Sleep -Seconds 3
& $SbAdb shell am start -n $SbActivity | Out-Null
Start-Sleep -Seconds 3
Send-Debug 'screen satchel' 1200
Check 'leaving: the waiting fish is in the satchel' ($waiting -and (Has 'satchel.fish.1')) "card was up: $waiting"
Send-Debug 'closepanels' 500

# 5. With a full satchel only Release lets the fish go, even across a restart.
Send-Debug 'screen farm' 800
Send-Debug 'walk pond' 400
[void](Wait-Until { (Label-Of 'farm.action') -eq 'Fish' } 45)
# Two fish are in it by now, so two spaces is full. (A size of 0 is not a satchel the game will load.)
Send-Debug 'satchelspaces 2' 400
Send-Debug 'catch trout' 1200
[void](Tap-Id 'farm.catch.keep' 900)
$said = (Get-Toasts) -join '|'
Check 'full: Keep says the satchel is full' ($said -like '*Release this one*') $said
Check 'full: and the card stays' (Has 'farm.catch.keep')
[void](Tap-Id 'farm.catch.close' 900)
Check 'full: the close button keeps the card too' (Has 'farm.catch.keep')
Shot 'P29-catch-satchel-full'
& $SbAdb shell input keyevent HOME
Start-Sleep -Seconds 3
Restart-App
[void](Tap-Id 'title.slot1.continue' 5000)
Check 'full: after a restart the fish is still waiting' (Has 'farm.catch.keep')
Shot 'P29-catch-after-restart'
[void](Tap-Id 'farm.catch.release' 900)
Check 'full: Release lets it go' (-not (Has 'farm.catch.keep'))

$crash = @(& $SbAdb logcat -d -b crash)
Check 'no crash' ($crash.Count -eq 0) ($crash | Select-Object -First 3)

Finish-Checks 'P29'
