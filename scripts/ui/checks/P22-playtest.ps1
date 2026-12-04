# Phase 22 UI checks: the owner's play-test fixes.
#   * a Debug menu behind a bug button on the farm HUD (Debug builds)
#   * the store counter says why the seed shelf is empty (summer at a Lv1 store) and links to the Field guide
#   * the market crowd only wants what the player can sell, with a ? to the Field guide
#   * the Field guide: sections with icons, search, linked pages, Back / Forward, Android Back, from the Menu and the title
#   .\scripts\ui\checks\P22-playtest.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Coins { [int]((Label-Of 'farm.hud.coins') -replace '[^0-9]', '') }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'screen farm' 1500

# ---- The Debug menu ----
Check 'debug: the bug button is on the farm HUD' (Has 'farm.hud.debug') ''
$before = Coins
[void](Tap-Id 'farm.hud.debug' 1200)
Check 'debug: it opens the Debug menu' (Panel-Open 'debug') ''
Shot 'P22-01-debug-menu'
[void](Tap-Id 'debug.coins500' 1200)
Check 'debug: Coins +500 says what it did' ((Label-Of 'debug.status') -eq 'Added 500 coins.') (Label-Of 'debug.status')
[void](Tap-Id 'debug.close' 900)
$after = Coins
Check 'debug: and the coins went up by 500' ($after -eq $before + 500) "before=$before after=$after"

# ---- The empty seed shelf in summer ----
Send-Debug 'date 33' 900          # Summer, a Saturday; the store is still Lv1
Send-Debug 'screen counter' 1500
Check 'store: the counter opens' (Screen-Is 'counter') ''
Check 'store: it says why there are no summer seeds' ((Label-Of 'counter.seednote') -like 'No summer seeds at this store yet. Upgrade the General store to Restocked*') (Label-Of 'counter.seednote')
Check 'store: no seed is on the shelf' (-not ((Get-Map).Controls.Keys | Where-Object { $_ -like 'counter.item.seed.*' })) ''
Shot 'P22-02-summer-shelf'
[void](Tap-Id 'counter.seednote.guide' 1500)
Check 'store: How the store works opens the Field guide page' ((Screen-Is 'guide') -and ((Label-Of 'guide.title') -eq 'The store and its seeds')) (Label-Of 'guide.title')
Shot 'P22-03-store-page'
[void](Tap-Id 'guide.back' 1200)
Check 'store: Back returns to the counter' (Screen-Is 'counter') ''

# ---- The crowd only wants what an early farm can sell ----
$wishes = @()
foreach ($day in 33, 34, 40, 41, 47, 48) {
    Send-Debug "date $day" 700
    Send-Debug 'screen marketstall' 1300
    $wishes += (Label-Of 'stall.preference')
}
Check 'crowd: an early farm is never asked for flowers or preserves' (-not ($wishes | Where-Object { $_ -like '*flowers*' -or $_ -like '*preserves*' })) ($wishes -join '; ')
Check 'crowd: the stall still says what the crowd wants' (($wishes | Where-Object { $_ -like 'Crowd wants * today' }).Count -eq $wishes.Count) ''
Shot 'P22-04-crowd'
[void](Tap-Id 'market.crowd.help' 1500)
Check 'crowd: the ? opens the Field guide page' ((Screen-Is 'guide') -and ((Label-Of 'guide.title') -eq 'What the crowd wants')) (Label-Of 'guide.title')
Shot 'P22-05-crowd-page'

# ---- The Field guide from the Menu ----
Send-Debug 'screen farm' 1200
Send-Debug 'screen menu' 1200
[void](Tap-Id 'menu.guide' 1500)
Check 'guide: the Menu button opens the Field guide on its welcome page' ((Screen-Is 'guide') -and ((Label-Of 'guide.title') -eq 'Welcome to the Field guide')) (Label-Of 'guide.title')
Check 'guide: every section starts closed, so all eight headings are in reach' (-not ((Get-Map).Controls.Keys | Where-Object { $_ -like 'guide.entry.*' -or $_ -like 'guide.topic.*' })) ''
foreach ($s in 'howto', 'crops', 'items', 'fish', 'crafting', 'buildings', 'market', 'basics') { if (-not (Has "guide.section.$s")) { $missing += " $s" } }
Check 'guide: all eight sections are in the contents' (-not $missing) "missing:$missing"
Shot 'P22-06-guide-welcome'
[void](Tap-Id 'guide.section.howto' 900)
Check 'guide: opening How to play lists its tips' (Has 'guide.topic.farm-basics') ''
[void](Tap-Id 'guide.section.howto' 900)   # tapping an open section closes it
Check 'guide: tapping How to play again closes it' (-not (Has 'guide.topic.farm-basics')) ''
[void](Tap-Id 'guide.section.crops' 900)
Check 'guide: opening Crops & seeds lists the crops, and closes How to play' ((Has 'guide.entry.crop.sunflower') -and -not (Has 'guide.topic.farm-basics')) ''
& $SbAdb shell input swipe 450 950 450 450 400 | Out-Null   # Sunflower is further down the list
Start-Sleep -Milliseconds 900
[void](Tap-Id 'guide.entry.crop.sunflower' 1200)
Check 'guide: a crop page opens' ((Label-Of 'guide.title') -eq 'Sunflower') (Label-Of 'guide.title')
$facts = ((Get-Map).Controls.Values | Where-Object { $_.Id -like 'guide.fact.*' } | ForEach-Object { $_.Label }) -join ' | '
Check 'guide: the sunflower page says the store must be Restocked' ($facts -like '*Restocked*') $facts
Check 'guide: and that it counts as Flowers' ($facts -like '*Flowers*') $facts
Shot 'P22-07-sunflower'
for ($i = 0; $i -lt 3; $i++) { & $SbAdb shell input swipe 1600 950 1600 350 300 | Out-Null; Start-Sleep -Milliseconds 500 }   # See also is at the end of the page
[void](Tap-Id 'guide.seealso.article.store' 1200)
Check 'guide: a See also pill opens its page' ((Label-Of 'guide.title') -eq 'The store and its seeds') (Label-Of 'guide.title')
[void](Tap-Id 'guide.history.back' 1000)
Check 'guide: Back returns to the page before' ((Label-Of 'guide.title') -eq 'Sunflower') (Label-Of 'guide.title')
[void](Tap-Id 'guide.history.forward' 1000)
Check 'guide: Forward goes ahead again' ((Label-Of 'guide.title') -eq 'The store and its seeds') (Label-Of 'guide.title')

# ---- Search ----
[void](Tap-Id 'guide.search' 900)
& $SbAdb shell input text 'wicker' | Out-Null
Start-Sleep -Milliseconds 1200
& $SbAdb shell input keyevent KEYCODE_BACK | Out-Null   # the keyboard goes down
Start-Sleep -Milliseconds 800
$map = Get-Map
$rows = @($map.Controls.Values | Where-Object { $_.Id -like 'guide.entry.*' } | Sort-Object Y)
Check 'search: it finds pages' ((Label-Of 'guide.search.count') -like '* pages') (Label-Of 'guide.search.count')
Check 'search: the wicker page comes first' (($rows.Count -gt 0) -and ($rows[0].Id -eq 'guide.entry.item.wicker')) (($rows | Select-Object -First 3 | ForEach-Object { $_.Id }) -join ', ')
Shot 'P22-08-search'
[void](Tap-Id 'guide.entry.item.wicker' 1200)
Check 'search: the wicker page opens' ((Label-Of 'guide.title') -eq 'Wicker') (Label-Of 'guide.title')
Check 'search: it says to buy it at the store' ((Label-Of 'guide.text') -like '*General store*10 coins*Restocked*') (Label-Of 'guide.text')
Shot 'P22-09-wicker'

# ---- A link in the text ----
$text = (Get-Map).Controls['guide.text']
if ($text) { & $SbAdb shell input tap ([int]($text.X + 400)) ([int]($text.Y + 25)) | Out-Null; Start-Sleep -Milliseconds 1200 }
Check 'link: tapping "General store" in the text opens its page' ((Label-Of 'guide.title') -eq 'General store') (Label-Of 'guide.title')
Shot 'P22-10-link'
& $SbAdb shell input keyevent KEYCODE_BACK | Out-Null
Start-Sleep -Milliseconds 1000
Check 'android back: it walks back through the pages' ((Screen-Is 'guide') -and ((Label-Of 'guide.title') -eq 'Wicker')) (Label-Of 'guide.title')

# ---- From the title screen, with no farm open ----
Send-Debug 'screen title' 1500
[void](Tap-Id 'title.guide' 1500)
Check 'title: the Field guide opens from the title' ((Screen-Is 'guide') -and ((Label-Of 'guide.title') -eq 'Welcome to the Field guide')) (Label-Of 'guide.title')
[void](Tap-Id 'guide.section.fish' 900)
[void](Tap-Id 'guide.entry.fish.gudgeon' 1200)
Check 'title: pages read without a farm' ((Label-Of 'guide.title') -eq 'Gudgeon') (Label-Of 'guide.title')
Shot 'P22-11-fishing-from-title'
[void](Tap-Id 'guide.back' 1200)
Check 'title: Back returns to the title' (Screen-Is 'title') ''

Finish-Checks 'P22'
