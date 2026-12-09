# Phase 30 UI checks: the crop bars setting and the Crop overview (P30.19-20).
#   .\scripts\ui\checks\P30-crops.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

# Nothing is growing yet.
Check 'farm: the Crops button is there' (Has 'farm.hud.crops') ''
[void](Tap-Id 'farm.hud.crops' 1500)
Check 'overview: the screen opens' (Screen-Is 'crops') (Get-Map).Screen
Check 'overview: with nothing planted it says so' (Has 'cropoverview.none') (Label-Of 'cropoverview.summary')
Shot 'P30-20-crops-empty'
[void](Tap-Id 'cropoverview.back' 1500)

# Plant a bed in the greenhouse.
Send-Debug 'coins 3000' 300
Send-Debug 'seeds lettuce 5' 300
Send-Debug 'greenhouse' 500
Send-Debug 'screen greenhouse' 1200
[void](Tap-Id 'greenhouse.bed.G1' 1000)
[void](Tap-Id 'plotdetails.plant' 900)
[void](Tap-Id 'plotdetails.close' 900)
Send-Debug 'closepanels' 500

Send-Debug 'screen farm' 1500
[void](Tap-Id 'farm.hud.crops' 1500)
Check 'overview: the planted bed has a row' (Has 'cropoverview.row.G1') (Label-Of 'cropoverview.summary')
Check 'overview: the row says what it is in words' ((Label-Of 'cropoverview.row.G1.words') -like '*Just planted*') (Label-Of 'cropoverview.row.G1.words')

Shot 'P30-21-crops-planted'

# Tapping the row opens that plot's details; closing them returns here.
[void](Tap-Id 'cropoverview.row.G1' 1200)
Check 'overview: a row opens the plot details' (Has 'plotdetails.close') ''
[void](Tap-Id 'plotdetails.close' 900)
Check 'overview: and closing them returns to the overview' (Screen-Is 'crops') (Get-Map).Screen

# The bars setting.
Send-Debug 'setting cropbars off' 800
Send-Debug 'screen settings:display' 1500
Check 'settings: Show crop bars says Off' ((Label-Of 'settings.cropbars') -eq 'Off') (Label-Of 'settings.cropbars')
Send-Debug 'setting cropbars on' 800
Send-Debug 'screen settings:display' 1500
Check 'settings: Show crop bars says On' ((Label-Of 'settings.cropbars') -eq 'On') (Label-Of 'settings.cropbars')

Finish-Checks 'P30crops'
