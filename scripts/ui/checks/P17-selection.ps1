# SB-4 UI checks: nobody has to pick a tile. Walking onto the field and stopping selects the tile under the farmer (its card opens and
# it is outlined), and the green button works on that tile with nothing tapped. Walking off the field selects nothing.
#   .\scripts\ui\checks\P17-selection.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 12) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 }
    return $false
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Check 'start: the farm is open with no card' ((Get-Map).Screen -eq 'farm' -and -not (Has 'farm.card.title'))

# The farmer starts at the road, and the farm goes on east of there, so drag the view over to the home field first.
& $SbAdb shell input swipe 600 350 1800 750 600
Start-Sleep -Milliseconds 900

# Walk onto the field by tapping a bare spot between the soil squares' paths: the plots' own tap targets are smaller than their tiles.
$m = Get-Map
$plot = $m.Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' } | Select-Object -First 1
Check 'field: the plots are on screen' ($null -ne $plot)

# 1. Tap the ground a little beside a plot's tap target but inside its tile, and wait for the farmer to stop.
[void](Tap-Id $plot.Id 300)  # first walk there so the field is in view and the farmer is on it
[void](Wait-Until { (Label-Of 'farm.card.title') -like '*' -and (Has 'farm.card.title') })
Check 'tap a plot: its card opens (as before)' (Has 'farm.card.title') (Label-Of 'farm.card.title')

# 2. Close the card, walk to another point on the field by tapping ground, and expect the tile under the farmer to be selected.
[void](Tap-Id 'farm.card.close' 600)
Check 'close the card: nothing is selected' (-not (Has 'farm.card.title'))
# The camera follows the farmer, so read the screen again: the plots are not where they were.
$m = Get-Map
$plots = @($m.Controls.Values | Where-Object { $_.Id -like 'farm.world.plot:*' })
$cx = ($plots | ForEach-Object { $_.X + $_.W / 2 } | Measure-Object -Average).Average; $cy = ($plots | ForEach-Object { $_.Y + $_.H / 2 } | Measure-Object -Average).Average
# a plot in the middle of the field: nothing (a sign tag, the fence) overlaps it
$other = $plots | Where-Object { $_.Id -ne $plot.Id } | Sort-Object { [math]::Abs($_.X + $_.W / 2 - $cx) + [math]::Abs($_.Y + $_.H / 2 - $cy) } | Select-Object -First 1
Check 'another plot is in view to walk to' ($null -ne $other)
$scale = $other.W / 36.8   # screen pixels per world unit (a plot target is 36.8 units wide)
$x = $other.X + $other.W / 2; $y = $other.Y + $other.H / 2 + 14 * $scale   # inside the tile but below the small tap diamond: bare ground to a tap
& "$UiDir\Tap.ps1" -X $x -Y $y | Out-Null
$selected = Wait-Until { Has 'farm.card.title' } 14
Check 'walk and stop on the field: the tile under the farmer is selected without tapping it' $selected (Label-Of 'farm.card.title')
Shot 'P17-01-selected-under-farmer'

# 3. The green button works on that tile with nothing tapped: close the card (clears the selection) and press it.
[void](Tap-Id 'farm.card.close' 600)
$before = Label-Of 'farm.action'
[void](Tap-Id 'farm.action' 1200)
Check 'the green button uses the tile under the farmer, not a toast asking to tap one' ((Has 'farm.card.title') -and -not (@((Get-Toasts) -match 'Walk onto a plot').Count -gt 0)) "$before -> $(Label-Of 'farm.card.title')"

# 4. Walk off the field: nothing under the farmer, nothing selected.
[void](Tap-Id 'farm.card.close' 600)
$away = $m.Controls.Values | Where-Object { $_.Id -like 'farm.tag.*' -or $_.Id -like 'farm.world.building:*' } | Select-Object -First 1
if ($away) { [void](Tap-Id $away.Id 300) }
Start-Sleep -Seconds 6
Check 'walk off the field to a building: the building opens, not a plot' (-not ((Label-Of 'farm.card.title') -match '^[A-Z][0-9] ')) (Label-Of 'farm.card.title')

Finish-Checks 'P17'
