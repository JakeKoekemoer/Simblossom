# Phase 31 UI checks: the action button with its satellites (31.7), the vertical crop bars (31.4), the bigger clutter reach (31.5).
#   .\scripts\ui\checks\P31-hud.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }
function Any-Prefix([string]$Prefix) { @((Get-Map).Controls.Keys | Where-Object { $_ -like "$Prefix*" }) }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 3' 5000
Read-Scenes

# ---- 31.7: a building card, its jobs on the round button ----
Send-Debug 'walk building:cottage' 9000
Check 'cottage card: title and close, no text buttons' ((Has 'farm.card.title') -and (Has 'farm.card.close') -and -not (Has 'farm.card.bed') -and -not (Has 'farm.card.upgrades')) ((Get-Map).Panels -join ',')
Check 'cottage card: Sleep is the big button' ((Label-Of 'farm.action') -eq 'Sleep') (Label-Of 'farm.action')
Check 'cottage card: Upgrades is a small icon' (Action-Offered 'farm.card.upgrades' 'Upgrades') ''
Shot 'P31-10-cottage-card-satellites'
$m = Get-Map; $alt = $m.Controls['farm.action.alt.farm.card.upgrades']
Check 'the small icon is at least 44 design units across (a finger)' ($alt -and $alt.W -ge ($m.ViewH / 412 * 44)) "$($alt.W) of $($m.ViewH / 412 * 44)"
[void](Tap-Id 'farm.action.alt.farm.card.upgrades' 700)
Check 'tapping a small icon makes it the big button' ((Label-Of 'farm.action') -eq 'Upgrades') (Label-Of 'farm.action')
Check 'and does nothing yet' ((Get-Map).Screen -eq 'farm') (Get-Map).Screen
Shot 'P31-11-upgrades-chosen'
[void](Tap-Id 'farm.action' 1500)
Check 'the big button then opens it' ((Get-Map).Screen -like 'upgrades*') (Get-Map).Screen
Send-Debug 'screen farm' 1500

# ---- the moon ----
[void](Tap-Id 'farm.moon' 1500)
Check 'end of day: the moon asks, with its own Keep working' (Has 'endofday.keepworking') ((Get-Map).Screen)
Shot 'P31-12-end-of-day'
[void](Tap-Id 'endofday.keepworking' 1200)

# ---- plot: the tool is the big button, the card's jobs are small ----
Send-Debug 'teleport plot:B2' 900
[void](Tap-Id 'farm.action' 1200)
[void](Tap-Id 'farm.dock.seeds' 700)
[void](Tap-Id 'farm.action' 1200)
Send-Debug 'grow' 1200
Check 'plot: Details is offered as a small icon' (Action-Offered 'farm.plotcard.details' 'Details') ((Get-Map).Controls.Keys -join ',')
Shot 'P31-13-plot-satellites'
[void](Use-Action 'farm.plotcard.digup' 800)
Check 'dig up: the first press asks in words (Sure?)' ((Label-Of 'farm.action') -eq 'Sure?') (Label-Of 'farm.action')
Shot 'P31-14-digup-sure'
[void](Tap-Id 'farm.card.close' 700)
Check 'closing the card takes the small icons away' ((Any-Prefix 'farm.action.alt.').Count -eq 0) ((Any-Prefix 'farm.action.alt.') -join ',')

# ---- 31.4: bars stand beside the plants ----
Send-Debug 'look 700 400' 1500
Shot 'P31-15-crop-bars'

# ---- 31.5: clutter is cleared from a little way off ----
Send-Debug 'walk clutter:yard3' 400
$deadline = (Get-Date).AddSeconds(40)
while ((Get-Date) -lt $deadline -and (Label-Of 'farm.action') -ne 'Clear') { Start-Sleep -Milliseconds 700 }
Check 'clutter: the button says Clear once the farmer is in reach' ((Label-Of 'farm.action') -eq 'Clear') (Label-Of 'farm.action')
Shot 'P31-16-clutter-reach'
Finish-Checks 'P31-hud'
