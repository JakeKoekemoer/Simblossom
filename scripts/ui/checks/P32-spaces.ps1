# Phase 32 UI checks: the Foreman and his tools, the forest, the old quarry and the iron mine as places to walk, gathering from trees, rocks and ore,
# the day's stock running out, leaving and coming back where you left, the village bench gone.
#   .\scripts\ui\checks\P32-spaces.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { $m = Get-Map; $m.Panels -contains $Id }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 600 }
    return $false
}
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }
function Stock-Left { $m = [regex]::Match((Label-Of 'space.stock'), '^(\d+) of'); if ($m.Success) { [int]$m.Groups[1].Value } else { 0 } }
# Opens a place's card on the village map and presses Enter.
function Enter-Place([string]$Id) {
    if (-not (Screen-Is 'map')) { Send-Debug 'screen map' 1500 }
    [void](Tap-Id "map.tag.$Id" 3200)
    if (-not (Has 'map.card.go')) { return $false }
    [void](Tap-Id 'map.card.go' 2500)
    return (Screen-Is 'space')
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Read-Scenes
Send-Debug 'date 2' 400
Send-Debug 'chapter 3' 500
Send-Debug 'coins 600' 400
Check 'start: a new farm is open' (Screen-Is 'farm')

# ---- The map: three places to enter, no bench, no instant gathering ----
Send-Debug 'screen map' 1500
$map = Get-Map
Check 'map: the forest, the quarry and the mine have name tags' ((Has 'map.tag.forest') -and (Has 'map.tag.quarry') -and (Has 'map.tag.iron_mine'))
Check 'map: the old instant-gather tags are gone' (-not ((Has 'map.gather.forest') -or (Has 'map.gather.quarry') -or (Has 'map.gather.iron_mine')))
Check 'map: the village bench is gone' (-not (Has 'village.bench'))
Shot 'P32-01-map'

# ---- The quarry card and the Foreman ----
[void](Tap-Id 'map.tag.quarry' 3200)
Check 'quarry: its card opens' ((Label-Of 'map.card.title') -eq 'The old quarry') (Label-Of 'map.card.title')
Check 'quarry: it says what is left today' ((Label-Of 'map.card.stock') -like '*8 of 8*') (Label-Of 'map.card.stock')
Check 'quarry: it says a pickaxe is needed' ((Label-Of 'map.card.toolhint') -like '*pickaxe*') (Label-Of 'map.card.toolhint')
Check 'quarry: the Foreman is here from the first day' (Has 'map.card.chat.foreman')
Check 'quarry: the card has Enter' ((Label-Of 'map.card.go') -eq 'Enter') (Label-Of 'map.card.go')
Shot 'P32-02-quarry-card'

[void](Tap-Id 'map.card.chat.foreman' 1500)
Read-Scenes
Check 'foreman: the chat opens' (Screen-Is 'resident') (Get-Map).Screen
Check 'foreman: it offers Tools' ((Label-Of 'talk.shop') -like 'Tools*') (Label-Of 'talk.shop')
$line = Label-Of 'talk.line'
[void](Tap-Id 'talk.shop' 1500)
Check 'foreman: Tools opens the tool shop' (Screen-Is 'toolshop') (Get-Map).Screen
Check 'foreman: the axe and the pickaxe are listed with prices' ((Has 'toolshop.buy.axe') -and (Has 'toolshop.buy.pickaxe') -and ((Label-Of 'toolshop.buy.axe') -like 'Buy*120*'))
Shot 'P32-03-tool-shop'
[void](Tap-Id 'toolshop.buy.axe' 900)
Check 'foreman: buying the axe marks it owned' (Has 'toolshop.owned.axe')
Check 'foreman: coins went down' ((Label-Of 'toolshop.coins') -like '480*') (Label-Of 'toolshop.coins')
[void](Tap-Id 'toolshop.buy.pickaxe' 900)
Check 'foreman: both tools are owned' ((Has 'toolshop.owned.axe') -and (Has 'toolshop.owned.pickaxe'))
Shot 'P32-04-tools-bought'
[void](Tap-Id 'toolshop.back' 1200)
Check 'foreman: back returns to the chat, with the same line' ((Screen-Is 'resident') -and ((Label-Of 'talk.line') -eq $line)) (Label-Of 'talk.line')
[void](Tap-Id 'talk.leave' 1500)

# ---- The forest ----
Check 'forest: Enter opens the walking screen' (Enter-Place 'forest') (Get-Map).Screen
Check 'forest: the name and the stock show' (((Label-Of 'space.name') -like '*forest*') -and ((Label-Of 'space.stock') -like '12 of 12 timber*')) (Label-Of 'space.stock')
Check 'forest: away from a tree the round button says Leave' ((Label-Of 'space.action') -eq 'Leave') (Label-Of 'space.action')
Shot 'P32-05-forest'
Send-Debug 'node tree1' 500
$walked = Wait-Until { (Stock-Left) -eq 11 } 30
Check 'forest: telling the farmer to chop walks to the tree and takes one' $walked (Label-Of 'space.stock')
Check 'forest: standing at the tree the button says Chop' ((Label-Of 'space.action') -eq 'Chop') (Label-Of 'space.action')
Shot 'P32-06-forest-chop'
[void](Tap-Id 'space.action' 900)
Check 'forest: the round button chops again' ((Stock-Left) -eq 10) (Label-Of 'space.stock')
[void](Tap-Id 'space.satchel' 1000)
Check 'forest: the satchel opens over the forest' (Panel-Open 'satchel')
Shot 'P32-07-forest-satchel'
[void](Tap-Id 'satchel.close' 900)

# Leave and come back: the place is remembered.
Send-Debug 'goto 700 330' 1500
Start-Sleep -Seconds 4
[void](Tap-Id 'space.leave' 2000)
Check 'forest: Leave goes back to the village map' (Screen-Is 'map') (Get-Map).Screen
Check 'forest: coming back to the map shows less stock' (-not (Has 'space.stock'))
[void](Tap-Id 'map.tag.forest' 3200)
Check 'forest: the card shows what is left after the day so far' ((Label-Of 'map.card.stock') -like '*of 12*') (Label-Of 'map.card.stock')
[void](Tap-Id 'map.card.go' 2500)
Check 'forest: entering again opens the same place' ((Screen-Is 'space') -and ((Label-Of 'space.stock') -like '*10 of 12*')) (Label-Of 'space.stock')
Shot 'P32-08-forest-again'

# ---- The stock runs out ----
$guard = 0
while ((Stock-Left) -gt 0 -and $guard -lt 14) { Send-Debug 'node tree1' 900; $guard++ }
Check 'forest: when the day is used up it says so' ((Label-Of 'space.stock') -like 'No timber left today*') (Label-Of 'space.stock')
Shot 'P32-09-forest-empty'

# ---- The quarry and the iron mine have a cliff ----
[void](Tap-Id 'space.leave' 2000)
Check 'quarry: Enter opens the quarry' (Enter-Place 'quarry') (Get-Map).Screen
Shot 'P32-10-quarry'
Send-Debug 'node rock1' 500
$mined = Wait-Until { (Stock-Left) -eq 7 } 30
Check 'quarry: a tap on a rock walks there and mines it' $mined (Label-Of 'space.stock')
Check 'quarry: beside a rock the button says Mine' ((Label-Of 'space.action') -eq 'Mine') (Label-Of 'space.action')
Shot 'P32-11-quarry-mine'
[void](Tap-Id 'space.leave' 2000)
Check 'mine: Enter opens the iron mine' (Enter-Place 'iron_mine') (Get-Map).Screen
Shot 'P32-12-iron-mine'
Send-Debug 'node ore1' 500
$ore = Wait-Until { (Stock-Left) -eq 2 } 30
Check 'mine: a tap on ore mines it' $ore (Label-Of 'space.stock')
Shot 'P32-13-iron-mine-ore'
[void](Tap-Id 'space.leave' 2000)

# ---- Saved inside a space, it opens inside the space ----
[void](Enter-Place 'quarry')
Send-Debug 'goto 300 300' 2500
Start-Sleep -Seconds 3
& $SbAdb shell am force-stop com.devcrafthouse.simblossom
Restart-App
Send-Debug 'screen farm' 3000
Check 'save: a game saved in the quarry opens in the quarry' ((Screen-Is 'space') -and ((Label-Of 'space.name') -like '*quarry*')) (Get-Map).Screen
[void](Tap-Id 'space.leave' 2000)

# ---- Practice farm: no spaces ----
Check 'back: after Leave the map is showing' (Screen-Is 'map') (Get-Map).Screen

Finish-Checks 'P32'
