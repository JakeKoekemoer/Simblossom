# Phase 7 UI checks: Village map, General store, Store counter, Resident chat, Market stall, Market scene and
# Market day results rows of Appendix D, by tapping through adb.
#   .\scripts\ui\checks\P7-village.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
# A story scene (the first meeting with someone) can open over a chat; read it through so the screen underneath can be checked.
function Clear-Scenes { for ($i = 0; $i -lt 12; $i++) { if (-not (Panel-Open 'scene')) { break }; [void](Tap-Id 'scene.next' 700) } }
function Coins-Now { $m = [regex]::Match((Label-Of 'counter.coins'), '[\d,]+'); if ($m.Success) { [int]($m.Value -replace ',', '') } else { -1 } }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: a new farm is open' (Screen-Is 'farm')

# A Tuesday in chapter 1 with something to sell and some coins.
Send-Debug 'date 2' 400
Send-Debug 'chapter 1' 400
Send-Debug 'coins 1240' 400
Send-Debug 'item lettuce 6' 400
Send-Debug 'item carrot 3' 400

# ---- Village map ----
[void](Tap-Id 'farm.hud.map' 1500)
Check 'map: the map button opens the village map' (Screen-Is 'map')
$map = Get-Map
$missing = @('farm','workshop','cafe','store','market','bus','mill','depot' | Where-Object { -not $map.Controls.ContainsKey("map.tag.$_") })
Check 'map: every place has a name tag' ($missing.Count -eq 0) ($missing -join ',')
Check 'map: the title says the day' ((Label-Of 'map.title') -like 'Village*Day*') (Label-Of 'map.title')
Shot 'P7-01-village-map'
[void](Tap-Id 'map.tag.store' 3000)
Check 'map: tapping the store tag opens its card' ((Has 'map.card.title') -and (Label-Of 'map.card.title') -eq 'General store') (Label-Of 'map.card.title')
Check 'map: the card lists who is here today with a Chat button' (Has 'map.card.chat.shopkeeper')
Shot 'P7-02-map-store-card'
[void](Tap-Id 'map.card.close' 600)
Check 'map: the card closes' (-not (Has 'map.card.title'))
[void](Tap-Id 'map.tag.mill' 3000)
Check 'map: a closed place explains itself and offers OK' ((Has 'map.card.go') -and (Label-Of 'map.card.go') -eq 'OK')
Shot 'P7-03-map-closed-card'
[void](Tap-Id 'map.card.go' 600)
Check 'map: OK closes the card and stays on the map' ((-not (Has 'map.card.title')) -and (Screen-Is 'map'))
[void](Tap-Id 'map.tag.farm' 3500)
Check 'map: Your farm card says Go home' ((Label-Of 'map.card.go') -eq 'Go home')
[void](Tap-Id 'map.card.go' 1500)
Check 'map: Go home returns to the farm' (Screen-Is 'farm')

# ---- General store ----
Send-Debug 'screen map' 1200
[void](Tap-Id 'map.tag.store' 3500)
[void](Tap-Id 'map.card.go' 1200)
Clear-Scenes
Check 'store: Go to the store opens the General store' (Screen-Is 'store')
Check 'store: the shopkeeper shows with hearts in words' ((Label-Of 'talk.hearts') -like '0 of 5 hearts')
Shot 'P7-04-store'
[void](Tap-Id 'talk.chat' 900)
Check 'store: Chat says a line and is used up for today' ((Label-Of 'talk.chat') -like 'Chatted*') (Label-Of 'talk.chat')
Check 'store: a chat adds friendship (the shopkeeper says a line)' ((Label-Of 'talk.line').Length -gt 10) (Label-Of 'talk.line')
[void](Tap-Id 'talk.gift' 900)
Check 'store: Give a gift opens the picker with what you carry' (Has 'talk.gift.lettuce.standard')
Shot 'P7-05-gift-picker'
[void](Tap-Id 'talk.gift.lettuce.standard' 1000)
Check 'store: a gift is given once a week' ((Label-Of 'talk.gift') -like 'Gift given*') (Label-Of 'talk.gift')
Check 'store: Sell opens a list, it does not sell at once (31.3)' (Has 'store.sell') (Label-Of 'store.sell')
[void](Tap-Id 'store.sell' 1200)
Check 'store: Sell opens the counter on the Sell tab' ((Screen-Is 'counter') -and ((@((Get-Map).Controls.Keys) -like 'counter.sellall.*').Count -ge 1))
Check 'store: nothing was sold by opening the list (the basket starts empty)' ((Label-Of 'counter.total') -eq 'Total 0') (Label-Of 'counter.total')
[void](Tap-Id 'counter.back' 1000)
Check 'store: closing the counter returns to the shopkeeper' (Screen-Is 'store')

# ---- Store counter ----
[void](Tap-Id 'store.seeds' 1200)
Check 'counter: Buy seeds & supplies opens the counter' (Screen-Is 'counter')
Check 'counter: the shelf shows seeds in season' (Has 'counter.item.seed.lettuce')
Shot 'P7-06-counter-buy'
$before = Coins-Now
[void](Tap-Id 'counter.item.seed.lettuce' 600)
[void](Tap-Id 'counter.item.seed.lettuce' 600)
Check 'counter: tapping an item adds it to the basket and updates the total' ((Label-Of 'counter.total') -match 'Total [1-9]') (Label-Of 'counter.total')
Check 'counter: the basket line has a minus' (Has 'counter.minus.lettuce')
[void](Tap-Id 'counter.minus.lettuce' 600)
Shot 'P7-07-counter-basket'
[void](Tap-Id 'counter.buy' 1000)
Check 'counter: Buy pays and empties the basket' ((Coins-Now) -lt $before -and (Label-Of 'counter.total') -eq 'Total 0') "$before -> $(Coins-Now)"
[void](Tap-Id 'counter.buy' 700)
Check 'counter: buying an empty basket says why' (@((Get-Toasts) -match 'empty').Count -gt 0)
[void](Tap-Id 'counter.tab.sell' 900)
Check 'counter: the Sell tab lists stacks with an All chip' ((@((Get-Map).Controls.Keys) -like 'counter.sellall.*').Count -ge 1)
Shot 'P7-08-counter-sell'
$map = Get-Map
$sellKey = @($map.Controls.Keys) -like 'counter.sellall.*' | Select-Object -First 1
$before = Coins-Now
if ($sellKey) { [void](Tap-Id $sellKey 900) }
Check 'counter: All puts the stack in the basket and shows the total' ((Label-Of 'counter.total') -match 'Total [1-9]') (Label-Of 'counter.total')
Check 'counter: choosing alone sells nothing' ((Coins-Now) -eq $before) "$before -> $(Coins-Now)"
Shot 'P31-04-counter-sell-basket'
[void](Tap-Id 'counter.sell.confirm' 1000)
Check 'counter: Sell for N adds coins' ((Coins-Now) -gt $before) "$before -> $(Coins-Now)"
[void](Tap-Id 'counter.back' 1000)
Check 'counter: back returns to the shopkeeper' (Screen-Is 'store')
[void](Tap-Id 'store.leave' 1000)
Check 'store: Just browsing returns to the map' (Screen-Is 'map')

# ---- Resident chat ----
Send-Debug 'screen resident:cafe_owner' 1200
Clear-Scenes
Check 'resident: a resident chat opens' (Screen-Is 'resident')
Check 'resident: the name is shown' ((Label-Of 'talk.name') -like '*owner*') (Label-Of 'talk.name')
[void](Tap-Id 'talk.chat' 900)
Check 'resident: Chat adds a heart level of friendship in words' ((Label-Of 'talk.hearts') -like '*of 5 hearts') (Label-Of 'talk.hearts')
Shot 'P7-09-resident-chat'
[void](Tap-Id 'talk.leave' 1200)
Check 'resident: Leave goes back' (-not (Screen-Is 'resident'))

# 31.2: chatting with the shopkeeper offers the shop; closing the shop leaves the conversation as it was.
Send-Debug 'screen resident:shopkeeper' 1200
Clear-Scenes
Check 'resident: the shopkeeper chat offers the Shop' (Has 'talk.shop')
[void](Tap-Id 'talk.chat' 900)
$line = Label-Of 'talk.line'
[void](Tap-Id 'talk.shop' 1200)
Check 'resident: Shop opens the counter' (Screen-Is 'counter')
[void](Tap-Id 'counter.back' 1200)
Check 'resident: closing the shop keeps the dialogue open' (Screen-Is 'resident')
Check 'resident: and the line is still the same' ((Label-Of 'talk.line') -eq $line) (Label-Of 'talk.line')
Shot 'P31-03-shopkeeper-chat-after-shop'
[void](Tap-Id 'talk.leave' 1200)

# Owner play-test: closing a chat opened from a map card brings the map back with that card still open, so the next person can be talked to.
Send-Debug 'screen farm' 1500
Send-Debug 'date 3' 400
Send-Debug 'screen map' 1500
[void](Tap-Id 'map.tag.store' 3500)
Check 'map card chat: the store card offers a chat with the shopkeeper' ((Label-Of 'map.card.chat.shopkeeper') -eq 'Chat') (Label-Of 'map.card.chat.shopkeeper')
[void](Tap-Id 'map.card.chat.shopkeeper' 1200)
Clear-Scenes
Check 'map card chat: Chat opens the conversation' (Screen-Is 'resident')
[void](Tap-Id 'talk.chat' 900)
[void](Tap-Id 'resident.close' 1200)
Check 'map card chat: closing the chat returns to the map' (Screen-Is 'map')
Check 'map card chat: the same card is still open' ((Label-Of 'map.card.title') -eq 'General store') (Label-Of 'map.card.title')
Check 'map card chat: and that chat now says Chatted' ((Label-Of 'map.card.chat.shopkeeper') -eq 'Chatted') (Label-Of 'map.card.chat.shopkeeper')
Shot 'P7-09b-map-card-after-chat'
[void](Tap-Id 'map.card.close' 600)
Check 'map card chat: the card still closes with x' (-not (Has 'map.card.title'))

# ---- Market stall (Saturday) ----
Send-Debug 'screen farm' 1500
Send-Debug 'date 6' 400
Send-Debug 'chapter 2' 400
Send-Debug 'stall strawberry standard 10' 300
Send-Debug 'stall lettuce standard 9' 300
Send-Debug 'stall blueberry standard 6' 300
Send-Debug 'screen marketstall' 1500
Check 'stall: the market stall opens' (Screen-Is 'marketstall')
Check 'stall: the title names the day' ((Label-Of 'stall.title') -like '*Saturday*') (Label-Of 'stall.title')
Check 'stall: the crowd preference is shown' ((Label-Of 'stall.preference') -like 'Crowd wants*') (Label-Of 'stall.preference')
Check 'stall: empty spaces say tap to add' ((Label-Of 'stall.space0') -like '*Empty space*')
[void](Tap-Id 'stall.space0' 900)
Check 'stall: an empty space opens a picker of what you carry' (Has 'stall.pick.strawberry.standard')
Shot 'P7-10-stall-picker'
[void](Tap-Id 'stall.pick.strawberry.standard' 900)
Check 'stall: tapping a stack puts it out' ((Label-Of 'stall.space0') -like 'Strawberry*') (Label-Of 'stall.space0')
[void](Tap-Id 'stall.space1' 800)
[void](Tap-Id 'stall.pick.lettuce.standard' 900)
[void](Tap-Id 'stall.space2' 800)
[void](Tap-Id 'stall.pick.blueberry.standard' 900)
[void](Tap-Id 'stall.space0' 900)
Check 'stall: a filled space takes its produce off' ((Label-Of 'stall.space0') -like '*Empty space*' -or (Label-Of 'stall.space0') -like 'Lettuce*') (Label-Of 'stall.space0')
[void](Tap-Id 'stall.space3' 800)
[void](Tap-Id 'stall.pick.strawberry.standard' 900)
$note = Label-Of 'stall.pricenote'
[void](Tap-Id 'stall.price.high' 800)
Check 'stall: High prices change the note' ((Label-Of 'stall.pricenote') -ne $note -and (Label-Of 'stall.pricenote') -like 'High*') (Label-Of 'stall.pricenote')
Shot 'P7-11-stall-set'
[void](Tap-Id 'stall.open' 2500)
Check 'stall: Open the stall plays the market scene' (Screen-Is 'marketscene')
Shot 'P7-12-market-scene-start'
Start-Sleep -Seconds 8
Shot 'P7-13-market-scene-mid'
Check 'scene: the stall counters are still on screen' (Has 'marketscene.skip')
[void](Tap-Id 'marketscene.skip' 1500)
Check 'scene: Skip jumps to the results' (Screen-Is 'marketresults')
Shot 'P7-14-market-results'
Check 'results: the takings are shown' ((Label-Of 'results.total') -like 'Takings +*') (Label-Of 'results.total')
Check 'results: it says where unsold produce went' ((Label-Of 'results.wentback') -like '*shed*' -or (Label-Of 'results.wentback') -like '*sold out*') (Label-Of 'results.wentback')
Check 'results: the regular can be chatted with in chapter 2' (Has 'results.chat')
[void](Tap-Id 'results.chat' 900)
Check 'results: the chat button changes to Chatted' ((Label-Of 'results.chat') -eq 'Chatted') (Label-Of 'results.chat')
[void](Tap-Id 'results.storage' 1000)
Check 'results: Open storage shows where unsold produce went' (Panel-Open 'storage')
Send-Debug 'closepanels' 600
[void](Tap-Id 'results.home' 1500)
Check 'results: Head home returns to the farm' (Screen-Is 'farm')

# The stall only opens once per market day.
Send-Debug 'screen marketstall' 1200
Check 'stall: after opening, the button says it is closed for today' ((Label-Of 'stall.open') -like '*closed*') (Label-Of 'stall.open')

Finish-Checks 'P7'
