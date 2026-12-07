# Phase 23 UI check: a 0.1.x farm opens in 0.2.0. A made-up schema 1 save (built from the test fixture) goes into slot 1.
#   .\scripts\ui\checks\P23-oldsave.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

$fixture = Join-Path $PSScriptRoot '..\..\..\tests\Simblossom.Infrastructure.Tests\Fixtures\save-v1.json'
$save = Get-Content $fixture -Raw | ConvertFrom-Json
$save.village.buildingLevels.cottage = 4
$save.story.flags.chapter = 3
$temp = Join-Path $env:TEMP 'sb-old-save.json'
[System.IO.File]::WriteAllText($temp, ($save | ConvertTo-Json -Depth 20))

Restart-App
Send-Debug 'deleteslots' 1500
& $SbAdb shell am force-stop $SbAppId | Out-Null
& $SbAdb push $temp /data/local/tmp/sb-old-save.json | Out-Null
& $SbAdb shell "run-as $SbAppId mkdir -p files/Saves/Slot1"
& $SbAdb shell "run-as $SbAppId cp /data/local/tmp/sb-old-save.json files/Saves/Slot1/save.json"
& $SbAdb shell rm /data/local/tmp/sb-old-save.json
Remove-Item $temp

Restart-App
Check 'title: the old farm is offered' (Has 'title.slot1.continue') ''
[void](Tap-Id 'title.slot1.continue' 5000)
Shot 'P23-50-oldsave-loaded'
Check 'farm: the note from across the river opens on load' (Has 'scene.next') ''
for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) }
Shot 'P23-51-oldsave-farm'
Send-Debug 'screen kitchen' 2500
Shot 'P23-52-oldsave-kitchen'
Finish-Checks 'P23oldsave'
