# Phase 26 UI checks: trees round the farm, the toolbar and the green button only when there is something to do.
#   .\scripts\ui\checks\P26-farm-hud.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'newfarm 2026 3' 5000
Read-Scenes

# ---- The edges, zoomed right out (looked at by eye) ----
for ($i = 0; $i -lt 4; $i++) { [void](Tap-Id 'farm.hud.zoomout' 500) }
foreach ($corner in @(@('top-left', 0, 0), @('top-right', 2280, 0), @('bottom-left', 0, 700), @('bottom-right', 2280, 700))) {
    Send-Debug "look $($corner[1]) $($corner[2])" 2500
    Shot "P26-01-edge-$($corner[0])"
}
Send-Debug 'goto 700 696' 9000
Send-Debug 'look 700 700' 2000
for ($i = 0; $i -lt 3; $i++) { [void](Tap-Id 'farm.hud.zoomin' 500) }
Send-Debug 'look 700 700' 2000
Shot 'P26-02-farmer-at-the-bottom-edge'
Finish-Checks 'P26'
