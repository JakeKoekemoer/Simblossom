# Phase 30 UI checks, the quick play-test fixes:
#   P30.1  the greenhouse beds show a crop as soon as the bed's details panel closes (no closing and reopening the greenhouse)
#   P30.2  a tap just beside the green action button starts no walk
#   .\scripts\ui\checks\P30-quick.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

# ---- P30.1: the greenhouse ----
Send-Debug 'coins 3000' 300
Send-Debug 'seeds lettuce 5' 300
Send-Debug 'greenhouse' 500
Send-Debug 'screen greenhouse' 1200
Check 'greenhouse: the beds panel opens' (Has 'greenhouse.bed.G1') ''
$before = Label-Of 'greenhouse.bed.G1'
Check 'greenhouse: bed G1 starts empty' ($before -like '*Empty*') $before
[void](Tap-Id 'greenhouse.bed.G1' 1000)
Check 'greenhouse: its details offer Plant' (Has 'plotdetails.plant') ''
[void](Tap-Id 'plotdetails.plant' 900)
[void](Tap-Id 'plotdetails.close' 900)
$after = Label-Of 'greenhouse.bed.G1'
Check 'greenhouse: back on the beds, G1 shows the crop without reopening' (($after -notlike '*Empty*') -and ($after -like 'Bed G1:*')) $after
Shot 'P30-01-greenhouse-after-planting'
Send-Debug 'closepanels' 500

# ---- P30.2: the safe zone round the action button ----
Send-Debug 'screen farm' 1500
Send-Debug 'look 640 400' 800
& $SbAdb logcat -c
$map = Get-Map
$action = $map.Controls['farm.action']
Check 'action button: found on the farm screen' ($null -ne $action) ''
if ($action) {
    # The button is 80 design units across; the zone reaches 28 units past it. One design unit is about ViewH / 412 pixels.
    $unit = $map.ViewH / 412.0
    $y = $action.Y + [int]($action.H / 2)
    $nearX = $action.X - [int](16 * $unit)   # 16 units to its left: inside the zone
    $farX  = $action.X - [int](60 * $unit)   # 60 units to its left: well outside
    & $SbAdb logcat -c
    & $SbAdb shell input tap $nearX $y
    Start-Sleep -Milliseconds 1200
    $guarded = @(& $SbAdb logcat -d -v raw -s SBUI:V) -match 'note farm tap guarded'
    Check 'tap 16 units beside the action button is guarded' ($guarded.Count -gt 0) "tap $nearX,$y"
    & $SbAdb logcat -c
    & $SbAdb shell input tap $farX $y
    Start-Sleep -Milliseconds 1200
    $notGuarded = @(& $SbAdb logcat -d -v raw -s SBUI:V) -match 'note farm tap guarded'
    Check 'tap 60 units beside it still walks' ($notGuarded.Count -eq 0) "tap $farX,$y"
    Shot 'P30-02-safe-zone'
}

Finish-Checks 'P30quick'
