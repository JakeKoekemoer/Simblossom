# Phase 23 UI checks: the Tuning tab and "Every number".
#   .\scripts\ui\checks\P23-tuning.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

$lettuce = 'crops_crops_lettuce_seedCost'

# The numbers are kept with the app, so start from the standard ones.
& $SbAdb shell run-as $SbAppId rm -f files/tuning.json | Out-Null
Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Send-Debug 'screen settings:tuning' 2500
Read-Scenes
Check 'tuning: the tab has its dials' ((Has 'settings.dial.fish') -and (Has 'settings.dial.costs.up')) ''
Check 'tuning: a dial says it is standard' ((Label-Of 'settings.dial.fish') -like '100%*standard') (Label-Of 'settings.dial.fish')
Shot 'P23-80-tuning-tab'

foreach ($i in 1..3) { [void](Tap-Id 'settings.dial.costs.up' 1500) }
Check 'tuning: + moves the dial through its settings' ((Label-Of 'settings.dial.costs') -like '200%*changed') (Label-Of 'settings.dial.costs')

Send-Debug 'screen everynumber:Costs' 3000
Check 'every number: the groups and rows show' ((Has 'tuning.list') -and (Has "tuning.value.$lettuce")) ''
$doubled = Label-Of "tuning.value.$lettuce"
Shot 'P23-81-every-number'
[void](Tap-Id "tuning.up.$lettuce" 2000)
$raised = Label-Of "tuning.value.$lettuce"
Check 'every number: + raises one number' ([int]$raised -gt [int]$doubled) "$doubled -> $raised"
Check 'every number: the row can be reset' (Has "tuning.reset.$lettuce") ''
Shot 'P23-82-every-number-changed'

# Kept with the phone: still there after the app is closed and opened.
Restart-App
Send-Debug 'screen everynumber:Costs' 3000
Check 'tuning: the numbers are kept' ((Label-Of "tuning.value.$lettuce") -eq $raised) "$(Label-Of "tuning.value.$lettuce") = $raised"

Send-Debug 'screen settings:tuning' 2500
# The two rows under the ten dials are below the fold.
$size = (& $SbAdb shell wm size) -split '[ x]' | Select-Object -Last 2
$w = [Math]::Max([int]$size[0], [int]$size[1]); $h = [Math]::Min([int]$size[0], [int]$size[1])
foreach ($i in 1..3) { & $SbAdb shell input swipe ($w / 2) ($h * 0.8) ($w / 2) ($h * 0.35) 300; Start-Sleep -Milliseconds 700 }
Check 'tuning: Every number and Back to standard are under the dials' ((Has 'settings.everynumber') -and (Has 'settings.resettuning')) ''
Shot 'P23-83-tuning-reset'
[void](Tap-Id 'settings.resettuning' 900)
[void](Tap-Id 'settings.resettuning' 2000)
Check 'tuning: reset puts everything back' ((Label-Of 'settings.dial.costs') -like '100%*standard') (Label-Of 'settings.dial.costs')
# The line under Back to standard follows the dials at once, without leaving the tab.
[void](Tap-Id 'settings.dial.rewards.up' 1500)
$line = Label-Of 'settings.resettuning.detail'
Check 'tuning: the reset line follows a dial at once' ($line -and $line -notlike 'Everything is standard*') $line
[void](Tap-Id 'settings.dial.rewards.down' 1500)
Check 'tuning: and says standard again when the dial goes back' ((Label-Of 'settings.resettuning.detail') -like 'Everything is standard*') (Label-Of 'settings.resettuning.detail')
Send-Debug 'screen everynumber:Costs' 3000
Check 'every number: the price is the standard one again' ([int](Label-Of "tuning.value.$lettuce") -lt [int]$doubled) (Label-Of "tuning.value.$lettuce")
Finish-Checks 'P23tuning'
