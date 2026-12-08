# Phase 24 UI checks: the building perks that show on screen.
#   .\scripts\ui\checks\P24-perks.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }
function Morning-Says([string]$Like) {
    $map = Get-Map
    [bool]@($map.Controls.Keys | Where-Object { $_ -like 'morning.row*' -and $_ -notlike '*.go' } | Where-Object { $map.Controls[$_].Label -like $Like }).Count
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes

# ---- Mornings: the co-op sign, the harvest supper, the kitchen garden ----
Send-Debug 'level cottage 9' 600
Send-Debug 'level depot 4' 600
Send-Debug 'screen resident:shopkeeper' 2000
Read-Scenes
Send-Debug 'screen farm' 2000
Send-Debug 'flag stat.sold 3' 300
Send-Debug 'date 27' 600
Send-Debug 'day 1' 4500
Check 'morning: the harvest supper' (Morning-Says 'Harvest supper at the farmhouse*')
Check 'morning: the co-op sign' (Morning-Says 'The co-op sign is up*')
Shot 'P24-01-supper-and-sign'
[void](Tap-Id 'morning.start' 1800)
Send-Debug 'day 1' 4500
Check 'morning: the kitchen garden' (Morning-Says 'The kitchen garden left you*')
Shot 'P24-02-kitchen-garden'
[void](Tap-Id 'morning.start' 1800)
Read-Scenes

# ---- The flour wagon ----
Send-Debug 'level mill 5' 600
Send-Debug 'item lettuce 8' 300
Send-Debug 'item potato 6' 300
Send-Debug 'screen journal:slips' 1800
[void](Tap-Id 'journal.slip.13' 900)
[void](Tap-Id 'journal.deliver' 1500)
Check 'wagon: the button sends the wagon' ((Label-Of 'deliver.go') -eq 'Send the flour wagon') (Label-Of 'deliver.go')
Check 'wagon: there is nothing to pack' (-not (Has 'deliver.pack.school_cook'))
Shot 'P24-03-flour-wagon'
[void](Tap-Id 'deliver.go' 3000)
Check 'wagon: one tap delivers' (-not (Has 'deliver.go')) ((Get-Map).Screen)
Shot 'P24-03b-after-wagon'
Read-Scenes

# ---- The neighbours at the market ----
Send-Debug 'screen farm' 2000
Send-Debug 'level stall 5' 600
Send-Debug 'chapter 3' 600
Send-Debug 'date 6' 600
Send-Debug 'item lettuce 20' 300
Send-Debug 'screen marketstall' 2500
Read-Scenes
[void](Tap-Id 'stall.space0' 900)
[void](Tap-Id 'stall.pick.lettuce.standard' 2500)
Read-Scenes # a story scene may open over the stall
[void](Tap-Id 'stall.open' 2500)
[void](Tap-Id 'marketscene.skip' 2000)
Check 'market: the neighbours are in the results' ((Label-Of 'results.neighbours') -like "Neighbours' produce: sold*") (Label-Of 'results.neighbours')
Shot 'P24-04-neighbours'

# ---- The co-op hall on meeting day ----
Send-Debug 'screen farm' 2000
Send-Debug 'level depot 5' 600
Send-Debug 'flag ending 2' 300
Send-Debug 'flag ending.shown 1' 300
Send-Debug 'flag chefs_notebook 1' 300
Send-Debug 'chapter 5' 600
Send-Debug 'date 10' 600
Send-Debug 'screen map' 2500
Read-Scenes
[void](Tap-Id 'map.tag.depot' 4000)
Read-Scenes
# A farm past an ending has been to the Chapter 5 meeting: play it, then look at the depot again.
if ((Label-Of 'map.card.go') -eq 'Go to the meeting') {
    [void](Tap-Id 'map.card.go' 2500)
    Read-Scenes
    Send-Debug 'screen map' 2500
    Read-Scenes
    [void](Tap-Id 'map.tag.depot' 4000)
}
Check 'hall: the depot card says it is meeting day' ((Label-Of 'map.card.text') -like 'Meeting day*') (Label-Of 'map.card.text')
Check 'hall: the way out is still on the card' (Has 'map.card.go')
Shot 'P24-05-coop-hall'
Finish-Checks 'P24'
