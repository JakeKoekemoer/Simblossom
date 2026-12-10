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

function Wait-Label([string]$Want, [int]$Seconds = 40) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if ((Label-Of 'farm.action') -eq $Want) { return $true }; Start-Sleep -Milliseconds 700 }
    return $false
}
function Walk-Away { Send-Debug 'goto 900 600' 600; Start-Sleep -Seconds 9 }

# ---- Nothing to do: no tools, no green button ----
Walk-Away
Check 'open ground: no tools and no green button' (-not ((Has 'farm.dock.hoe') -or (Has 'farm.action')))
Shot 'P26-03-nothing-to-do'

# ---- On a plot: the tools and the button ----
Send-Debug 'teleport plot:B2' 900
Check 'plot: the tools show' (Has 'farm.dock.hoe')
Check 'plot: the green button says Clear' ((Label-Of 'farm.action') -eq 'Clear') (Label-Of 'farm.action')
Shot 'P26-04-on-a-plot'
Walk-Away
Check 'walking away: both go' (-not ((Has 'farm.dock.hoe') -or (Has 'farm.action')))

# ---- Rubbish ----
Send-Debug 'walk clutter:yard3' 400
Check 'rubbish: the green button says Clear' (Wait-Label 'Clear')
Check 'rubbish: no tools' (-not (Has 'farm.dock.hoe'))
Check 'rubbish: the card has no button of its own' (-not (Has 'farm.clutter.clear'))
Shot 'P26-05-rubbish'
[void](Tap-Id 'farm.action' 1500)
Check 'rubbish: one press clears it and the button goes' (-not (Has 'farm.action'))

# ---- Mushrooms ----
Send-Debug 'walk debris:mushrooms1' 400
Check 'mushrooms: the green button says Pick' (Wait-Label 'Pick')
Shot 'P26-06-mushrooms'
[void](Tap-Id 'farm.action' 1500)
Check 'mushrooms: one press picks them and the button goes' (-not (Has 'farm.action'))

# ---- The pond ----
Send-Debug 'walk pond' 400
Check 'pond: with no rod the button says so' (Wait-Label 'No rod' 45)
Shot 'P26-07-pond-no-rod'
Send-Debug 'item rod 1' 600
Check 'pond: with a rod it says Fish' ((Label-Of 'farm.action') -eq 'Fish') (Label-Of 'farm.action')
Shot 'P26-08-pond'
Walk-Away
Check 'pond: walking away takes Fish with it (the open card may still offer the almanac, 31.7)' ((Label-Of 'farm.action') -ne 'Fish') (Label-Of 'farm.action')
Finish-Checks 'P26'
