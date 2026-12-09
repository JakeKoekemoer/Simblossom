# Phase 30 UI checks: the day report behind the End of day and Morning "View" buttons (P30.27).
#   .\scripts\ui\checks\P30-report.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Send-Debug 'coins 3000' 300

# Two beds planted and watered, so the report has crops to list.
Send-Debug 'seeds lettuce 5' 300
Send-Debug 'screen greenhouse' 1200
[void](Tap-Id 'greenhouse.bed.G1' 1000)
[void](Tap-Id 'plotdetails.plant' 900)
[void](Tap-Id 'plotdetails.close' 900)
Send-Debug 'closepanels' 500
Send-Debug 'screen farm' 1200

# End of day: the report button opens today's report.
[void](Tap-Id 'farm.moon' 1200)
Check 'end of day: it offers the report' (Has 'endofday.report') ''
[void](Tap-Id 'endofday.report' 1500)
Check 'today: the report opens' (Screen-Is 'dayreport') (Get-Map).Screen
Check 'today: titled for today' ((Label-Of 'dayreport.title') -like 'Today*') (Label-Of 'dayreport.title')
Check 'today: it says what was spent and earned in words' ((Has 'dayreport.earned') -and (Has 'dayreport.spent')) ''
Check 'today: the growing crop is listed with its words' ((Label-Of 'dayreport.row.G1.words') -like '*Just planted*') (Label-Of 'dayreport.row.G1.words')
Shot 'P30-27-report-today'
[void](Tap-Id 'dayreport.back' 1200)
Check 'today: back returns to the farm' (Screen-Is 'farm') (Get-Map).Screen

# Sleep: the morning summary's View report shows yesterday.
Send-Debug 'day 1' 2500
Send-Debug 'screen morning' 1500
$view = (Get-Map).Controls.Keys | Where-Object { $_ -like 'morning.row*.go' -and (Label-Of $_) -eq 'View report' } | Select-Object -First 1
Check 'morning: a row offers View report' ($null -ne $view) ($view)
if ($view) { [void](Tap-Id $view 1500) }
Check 'morning: the report opens' (Screen-Is 'dayreport') (Get-Map).Screen
Check 'morning: titled Yesterday' ((Label-Of 'dayreport.title') -eq 'Yesterday') (Label-Of 'dayreport.title')
Shot 'P30-28-report-yesterday'

Finish-Checks 'P30report'
