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
$before = Label-Of 'greenhouse.bed.G1.status'
Check 'greenhouse: bed G1 starts empty' ($before -like '*Empty*') $before
[void](Tap-Id 'greenhouse.bed.G1' 1000)
Check 'greenhouse: its details offer Plant' (Has 'plotdetails.plant') ''
[void](Tap-Id 'plotdetails.plant' 900)
[void](Tap-Id 'plotdetails.close' 900)
$after = Label-Of 'greenhouse.bed.G1.status'
Check 'greenhouse: back on the beds, G1 shows the crop without reopening' (($after.Length -gt 0) -and ($after -notlike '*Empty*')) $after
Shot 'P30-01-greenhouse-after-planting'
Send-Debug 'closepanels' 500

# ---- P30.2: the safe zone round the action button ----
Send-Debug 'screen farm' 1500
Send-Debug 'look 640 400' 800
$map = Get-Map
# The HUD is 915 x 412 design units, scaled to fit and centred. The action button is 80 units across at (806, 316) right-handed; the moon is just to its left, so the points are on its right and further out.
$scale = [Math]::Min($map.ViewW / 915.0, $map.ViewH / 412.0)
$ox = ($map.ViewW - 915 * $scale) / 2
$oy = ($map.ViewH - 412 * $scale) / 2
$y = [int]($oy + 340 * $scale)
$nearX = [int]($ox + 900 * $scale)   # 14 units to the right of the button (it ends at 886), on open farm: inside the zone
$farX  = [int]($ox + 686 * $scale)   # 120 units to its left of the button, on open farm: outside every zone
Check 'action button: the design geometry is on screen' (($nearX -gt 0) -and ($y -lt $map.ViewH)) "view $($map.ViewW)x$($map.ViewH) near $nearX,$y"
& $SbAdb logcat -c
& $SbAdb shell input tap $nearX $y
Start-Sleep -Milliseconds 1200
$guarded = @(& $SbAdb logcat -d -v raw -s SBUI:V) -match 'note farm tap guarded'
Check 'tap just beside the action button is guarded' ($guarded.Count -gt 0) "tap $nearX,$y"
& $SbAdb logcat -c
& $SbAdb shell input tap $farX $y
Start-Sleep -Milliseconds 1200
$notGuarded = @(& $SbAdb logcat -d -v raw -s SBUI:V) -match 'note farm tap guarded'
Check 'tap 120 units beside it is not guarded' ($notGuarded.Count -eq 0) "tap $farX,$y"
Shot 'P30-02-safe-zone'

Finish-Checks 'P30quick'
