# Phase 30 UI checks: the Journal's Records tab with its two charts (P30.28).
#   .\scripts\ui\checks\P30-records.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

# No nights yet: the tab says so.
Send-Debug 'screen journal:records' 1500
Check 'records: the tab opens' (Has 'journal.records.coins') (Get-Map).Screen
Check 'records: with no days it says so' ((Label-Of 'journal.records.empty') -like '*sleep*') (Label-Of 'journal.records.empty')
Shot 'P30-29-records-empty'

# A few nights later the charts speak for themselves.
Send-Debug 'screen farm' 1000
Send-Debug 'item lettuce 3' 300
Send-Debug 'day 6' 6000
Send-Debug 'screen journal:records' 1500
Check 'records: the coins chart describes itself in words' ((Label-Of 'journal.records.coins.words') -like 'Coins at the end*') (Label-Of 'journal.records.coins.words')
Check 'records: the harvest chart describes itself in words' ((Label-Of 'journal.records.harvest.words') -like 'Crops picked*') (Label-Of 'journal.records.harvest.words')
Shot 'P30-30-records'
[void](Tap-Id 'journal.records.all' 1000)
Check 'records: All days still draws' ((Label-Of 'journal.records.coins.words') -like '*6 days*') (Label-Of 'journal.records.coins.words')
Check 'records: the other tabs still open' ((Tap-Id 'journal.tab.story' 800) -ne $null -and (Has 'journal.page')) ''

Finish-Checks 'P30records'
