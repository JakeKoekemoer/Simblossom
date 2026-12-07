# Phase 23 UI checks: the Old Inn.
#   .\scripts\ui\checks\P23-inn.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'screen map' 2000
Read-Scenes
Check 'map: the Old Inn is boarded up' ((Label-Of 'map.tag.inn') -like 'Old Inn*boarded up') (Label-Of 'map.tag.inn')
Shot 'P23-11-map-boarded'

Send-Debug 'chapter 3' 500
Send-Debug 'flag chefs_notebook 1' 300
Send-Debug 'coins 5000' 300
Send-Debug 'storage 600' 300
foreach ($item in 'timber', 'stone', 'paint') { Send-Debug "stall $item standard 60" 300 }
Send-Debug 'screen innrestore' 2000
Read-Scenes
Check 'inn: the restoration screen opens' (Screen-Is 'innrestore') ''
Shot 'P23-12-inn-restoration'
foreach ($item in 'timber', 'stone', 'paint', 'coins') { [void](Tap-Id "innrestore.give.$item" 900) }
[void](Tap-Id 'innrestore.reopen' 1500)
Read-Scenes
Check 'inn: it reopens' ((Label-Of 'innrestore.state') -eq 'Open for business') (Label-Of 'innrestore.state')
Shot 'P23-13-inn-open'

Send-Debug 'screen map' 2000
Read-Scenes
Check 'map: the tag loses boarded up' ((Label-Of 'map.tag.inn') -eq 'Old Inn') (Label-Of 'map.tag.inn')
Shot 'P23-14-map-open'

[void](Tap-Id 'map.tag.inn' 2500)
Check 'map: the Chef is at the inn' (Has 'map.card.chat.chef') (Label-Of 'map.card.resident.chef')
Shot 'P23-15-chef-card'
[void](Tap-Id 'map.card.chat.chef' 2000)
Check 'chef: the first meeting plays' (Has 'scene.next') (Label-Of 'scene.speaker')
Shot 'P23-16-chef-meeting'
Read-Scenes
Shot 'P23-17-chef-chat'

# The board (B26): two cards the moment the inn reopens.
Send-Debug 'screen map' 2000
Read-Scenes
[void](Tap-Id 'map.tag.inn' 2500)
[void](Tap-Id 'map.card.go' 2000)
Read-Scenes
$cards = @((Get-Map).Controls.Keys | Where-Object { $_ -like 'inn.have.*' })
Check 'board: it opens from the map' (Screen-Is 'inn') ''
Check 'board: a card is showing' ($cards.Count -ge 1) ($cards -join ' ')
Check 'board: no stars yet' ((Label-Of 'inn.stars') -eq '0 stars') (Label-Of 'inn.stars')
Shot 'P23-18-board'

$dish = ($cards | Select-Object -First 1) -replace '^inn.have.', ''
[void](Tap-Id 'inn.cook' 2000)
Check 'board: Cook it opens the kitchen on the dish' (Screen-Is 'kitchen') (Label-Of 'kitchen.dish')
Shot 'P23-19-cook-it'

Send-Debug "stall $dish exceptional 8" 500
Send-Debug 'screen inn' 2000
Read-Scenes
Check 'board: ready to send' (Has 'inn.send') (Label-Of 'inn.state')
Shot 'P23-20-board-ready'
[void](Tap-Id 'inn.send' 1500)
Check 'board: stars are earned' ((Label-Of 'inn.stars') -match '^[12] stars?$') (Label-Of 'inn.stars')
Shot 'P23-21-board-sent'

# The Cookbook (B26): a dish is a silhouette until it has been cooked.
Send-Debug 'item lettuce 5' 300
Send-Debug 'screen kitchen:lettuce_salad' 2000
Read-Scenes
[void](Tap-Id 'kitchen.cook1' 1500)
Send-Debug 'screen journal:cookbook' 2000
Read-Scenes
Check 'cookbook: the cooked dish is named' ((Label-Of 'journal.dish.lettuce_salad') -eq 'Lettuce salad') (Label-Of 'journal.cookbook.count')
Check 'cookbook: an uncooked dish is hidden' ((Label-Of 'journal.dish.valley_feast') -eq '? ? ?') (Label-Of 'journal.dish.valley_feast')
Shot 'P23-22-cookbook'

Finish-Checks 'P23inn'
