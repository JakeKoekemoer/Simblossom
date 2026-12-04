# Phase 15 UI checks (reordered in P20: the names and the pace come first, then the farmer): the character creator of the 12 Nov design, on New farm (both steps) and in the Wardrobe: the top bar
# (title, Surprise me, step marks), the farmer card, the icon tabs, the zoomed option tiles, the previous / next category
# buttons (greyed at the ends, with a hint; the last forward button is Begin), the sideways-scrolling tiles, the colour swatches of every
# piece of clothing, the Woman / Man / Non-binary icons, and every visit starting fresh.
#   .\scripts\ui\checks\P15-creator.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
$dot = [string][char]0xB7

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'screen newfarm' 2500

# ---- New farm, step 1: the names and the pace (P20) ----
Check 'names: the title and step marks say step 1 of 2' (((Label-Of 'newfarm.title') -eq 'Name your farm') -and ((Label-Of 'newfarm.step') -eq 'Step 1 of 2')) (Label-Of 'newfarm.title')
Check 'names: Surprise me waits for the farmer step, the back arrow leaves for the title' ((-not (Has 'newfarm.surprise')) -and (Has 'newfarm.back') -and (Has 'newfarm.next')) ''
Check 'names: the card says of Rowan''s Farm (the farm name is built from the name)' ((Label-Of 'newfarm.preview.farm') -eq 'of Rowan''s Farm') (Label-Of 'newfarm.preview.farm')
Check 'names: Classic is the pace to begin with, and is explained' ((Label-Of 'newfarm.pacenote') -like 'Dry crops slow down*') (Label-Of 'newfarm.pacenote')
[void](Tap-Id 'newfarm.pace.relaxed' 700)
Check 'names: Relaxed is explained' ((Label-Of 'newfarm.pacenote') -like 'Crops never wilt*') (Label-Of 'newfarm.pacenote')
[void](Tap-Id 'newfarm.pace.classic' 700)
Check 'names: Classic again' ((Label-Of 'newfarm.pacenote') -like 'Dry crops slow down*') (Label-Of 'newfarm.pacenote')
[void](Tap-Id 'newfarm.suggest' 800)
Check 'names: Suggest gives another farm name from the player name, and the card follows' ((Label-Of 'newfarm.preview.farm') -eq 'of Rowan''s Patch') (Label-Of 'newfarm.preview.farm')
Shot 'P15-04-newfarm-names'
[void](Tap-Id 'newfarm.next' 1200)

# ---- New farm, step 2: the farmer ----
Check 'step 2: the top bar has the title, Surprise me and the step marks' (((Label-Of 'newfarm.title') -eq 'Your farmer') -and (Has 'newfarm.surprise') -and ((Label-Of 'newfarm.step') -eq 'Step 2 of 2')) (Label-Of 'newfarm.title')
Check 'step 2: the farmer card names the farmer and says Woman, she/her' (((Label-Of 'newfarm.preview.name') -eq 'Rowan') -and ((Label-Of 'newfarm.preview.detail') -eq "Woman $dot she/her")) (Label-Of 'newfarm.preview.detail')
Check 'step 2: all seven icon tabs are there' (@('skin','hair','top','bottoms','shoes','hat','item' | Where-Object { -not (Has "newfarm.tab.$_") }).Count -eq 0)
Check 'step 2: the Skin tab shows five skin tiles' ((Has 'newfarm.tile.skin.0') -and (Has 'newfarm.tile.skin.4') -and -not (Has 'newfarm.tile.skin.5'))
Check 'step 2: Previous is greyed on the first category and says Back' ((Label-Of 'newfarm.category.prev.name') -eq 'Back') (Label-Of 'newfarm.category.prev.name')
Check 'step 2: Next says where it goes (Hair)' ((Label-Of 'newfarm.category.next.name') -eq 'Hair') (Label-Of 'newfarm.category.next.name')
Check 'step 2: the three Woman / Man / Non-binary icons are there' ((Has 'newfarm.farmer.woman') -and (Has 'newfarm.farmer.man') -and (Has 'newfarm.farmer.nb'))
Shot 'P15-01-newfarm-skin'

[void](Tap-Id 'newfarm.category.prev' 900)
Check 'step 2: Previous on the first category gives a hint' (@((Get-Toasts) -match 'first category').Count -gt 0)

[void](Tap-Id 'newfarm.category.next' 900)
Check 'step 2: Next moves to the Hair tab, with six style tiles and the colour swatches' (((Has 'newfarm.tile.hair.pony') -and (Has 'newfarm.tile.hair.crop') -and (Has 'newfarm.haircolour.4')))
Check 'step 2: now Previous says Skin and Next says Top' ((Label-Of 'newfarm.category.prev.name') -eq 'Skin' -and (Label-Of 'newfarm.category.next.name') -eq 'Top') "$(Label-Of 'newfarm.category.prev.name') / $(Label-Of 'newfarm.category.next.name')"
[void](Tap-Id 'newfarm.haircolour.2' 700)
Shot 'P15-02-newfarm-hair'

[void](Tap-Id 'newfarm.tab.top' 700)
Check 'step 2: the Top tab names its pieces in full' ((Label-Of 'newfarm.tile.top.oat') -like 'Oatmeal knit*') (Label-Of 'newfarm.tile.top.oat')
[void](Tap-Id 'newfarm.tab.bottoms' 700)
Check 'step 2: the Bottoms tab has eight, the last ones off the right edge' ((Has 'newfarm.tile.bottoms.skirt') -and (Has 'newfarm.tile.bottoms.wide') -and -not (Has 'newfarm.tile.bottoms.none'))
[void](Tap-Id 'newfarm.tab.item' 700)
Check 'step 2: the Item tab has Empty hands, a crate, the rod and the seed bag' ((Has 'newfarm.tile.item.none') -and (Has 'newfarm.tile.item.crate') -and (Has 'newfarm.tile.item.rod') -and (Has 'newfarm.tile.item.seeds'))
Check 'step 2: on the last category the forward button says Begin, and there is no separate Begin button' (((Label-Of 'newfarm.category.next.name') -eq 'Begin') -and -not (Has 'newfarm.begin')) (Label-Of 'newfarm.category.next.name')
Shot 'P15-03-newfarm-item'

[void](Tap-Id 'newfarm.farmer.nb' 800)
Check 'step 2: Non-binary changes the card to they/them' ((Label-Of 'newfarm.preview.detail') -eq "Non-binary $dot they/them") (Label-Of 'newfarm.preview.detail')
[void](Tap-Id 'newfarm.surprise' 800)
Check 'step 2: Surprise me keeps the farmer choice' ((Label-Of 'newfarm.preview.detail') -eq "Non-binary $dot they/them") (Label-Of 'newfarm.preview.detail')
[void](Tap-Id 'newfarm.farmer.woman' 800)

# ---- Colours, and tiles that scroll sideways ----
[void](Tap-Id 'newfarm.tab.top' 700)
Check 'colours: the Top tab names the colour it wears (Original) at the left of the swatches' ((Label-Of 'newfarm.colour.name') -eq 'Original') (Label-Of 'newfarm.colour.name')
Check 'colours: there is the cross disc for the original and ten swatches, and no eleventh' ((Has 'newfarm.colour.original') -and (Has 'newfarm.colour.0') -and (Has 'newfarm.colour.9') -and -not (Has 'newfarm.colour.10'))
[void](Tap-Id 'newfarm.colour.5' 700)
Check 'colours: choosing a swatch names it in words' ((Label-Of 'newfarm.colour.name') -eq 'Blue') (Label-Of 'newfarm.colour.name')
Shot 'P15-06-colours-top'
[void](Tap-Id 'newfarm.colour.original' 700)
Check 'colours: the cross disc goes back to the original' ((Label-Of 'newfarm.colour.name') -eq 'Original') (Label-Of 'newfarm.colour.name')
$oat = (Get-Map).Controls['newfarm.tile.top.oat']
$tileY = [int]($oat.Y + $oat.H / 2)
& $SbAdb shell input swipe 2100 $tileY 500 $tileY 400
Start-Sleep -Milliseconds 800
$m = Get-Map
$bib = $m.Controls['newfarm.tile.top.bib']
Check 'tiles: the row scrolls sideways, so the last tile (Dungaree top) comes on to the screen' ($bib -and ($bib.X + $bib.W) -le $m.ViewW -and $bib.X -ge 0) "x=$($bib.X) w=$($bib.W) view=$($m.ViewW)"
[void](Tap-Id 'newfarm.tile.top.bib' 800)
Shot 'P15-07-tiles-scrolled'
[void](Tap-Id 'newfarm.tab.hat' 800)
Check 'colours: with the straw hat chosen the Hat tab has swatches' (Has 'newfarm.colour.0')
# The row may have been left scrolled by an earlier tab (or a Surprise me hat further along): bring the first tiles back before tapping No hat.
$hatRow = (Get-Map).Controls['newfarm.tile.hat.straw']
$hatY = [int]($hatRow.Y + $hatRow.H / 2)
& $SbAdb shell input swipe 900 $hatY 2200 $hatY 400
Start-Sleep -Milliseconds 800
[void](Tap-Id 'newfarm.tile.hat.none' 1300)
Check 'colours: with no hat there is nothing to colour, so no swatch row' (-not (Has 'newfarm.colour.0'))
[void](Tap-Id 'newfarm.tile.hat.straw' 700)
[void](Tap-Id 'newfarm.tab.item' 800)

# ---- Back to the names, and on again ----
[void](Tap-Id 'newfarm.changelook' 900)
Check 'back: the back arrow returns to the names with the choices kept' (((Label-Of 'newfarm.title') -eq 'Name your farm') -and ((Label-Of 'newfarm.step') -eq 'Step 1 of 2') -and ((Label-Of 'newfarm.preview.farm') -eq 'of Rowan''s Patch') -and ((Label-Of 'newfarm.preview.detail') -eq "Woman $dot she/her")) (Label-Of 'newfarm.preview.farm')
Check 'back: Surprise me is gone again' (-not (Has 'newfarm.surprise'))
[void](Tap-Id 'newfarm.next' 1200)
Check 'back: Design your farmer opens the farmer step again, on the same tab' ((Label-Of 'newfarm.title') -eq 'Your farmer') (Label-Of 'newfarm.title')

# ---- every visit starts fresh ----
[void](Tap-Id 'newfarm.farmer.man' 700)
Send-Debug 'screen title' 1500
Send-Debug 'screen newfarm' 2500
Check 'fresh: opening New farm again starts on the names: Rowan, Rowan''s Farm, Classic' ((((Label-Of 'newfarm.preview.name') -eq 'Rowan') -and ((Label-Of 'newfarm.preview.farm') -eq 'of Rowan''s Farm') -and ((Label-Of 'newfarm.pacenote') -like 'Dry crops slow down*')) -and ((Label-Of 'newfarm.step') -eq 'Step 1 of 2')) (Label-Of 'newfarm.preview.farm')
[void](Tap-Id 'newfarm.next' 1000)
Check 'fresh: and the farmer is Woman again, on the Skin tab' (((Label-Of 'newfarm.preview.detail') -eq "Woman $dot she/her") -and (Has 'newfarm.tile.skin.0')) (Label-Of 'newfarm.preview.detail')

# ---- The Wardrobe, same editor ----
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'screen wardrobe' 2500
Check 'wardrobe: the top bar has Wardrobe, Surprise me and close' (((Label-Of 'wardrobe.title') -eq 'Wardrobe') -and (Has 'wardrobe.surprise') -and (Has 'wardrobe.close'))
Check 'wardrobe: same tabs, tiles and category buttons' ((Has 'wardrobe.tab.hat') -and (Has 'wardrobe.tile.skin.1') -and (Has 'wardrobe.category.prev') -and (Has 'wardrobe.category.next') -and ((Label-Of 'wardrobe.category.next.name') -eq 'Hair'))
Check 'wardrobe: the card says how you look' ((Label-Of 'wardrobe.preview.detail') -like 'Woman*') (Label-Of 'wardrobe.preview.detail')
[void](Tap-Id 'wardrobe.category.next' 700)
[void](Tap-Id 'wardrobe.category.next' 700)
[void](Tap-Id 'wardrobe.tab.item' 700)
Check 'wardrobe: on the last category the forward button says Done, and there is no separate Done button' (((Label-Of 'wardrobe.category.next.name') -eq 'Done') -and -not (Has 'wardrobe.done')) (Label-Of 'wardrobe.category.next.name')
[void](Tap-Id 'wardrobe.tab.top' 700)
[void](Tap-Id 'wardrobe.colour.2' 800)
Check 'wardrobe: the colour swatches are there too, and the choice is named' ((Label-Of 'wardrobe.colour.name') -eq 'Sage') (Label-Of 'wardrobe.colour.name')
[void](Tap-Id 'wardrobe.tab.item' 700)
Shot 'P15-05-wardrobe'
[void](Tap-Id 'wardrobe.farmer.nb' 900)
Check 'wardrobe: Non-binary changes the card straight away' ((Label-Of 'wardrobe.preview.detail') -eq "Non-binary $dot they/them") (Label-Of 'wardrobe.preview.detail')
[void](Tap-Id 'wardrobe.undo' 900)
Check 'wardrobe: Undo puts it back and says so' (@((Get-Toasts) -match 'Back to how you looked').Count -gt 0)
Check 'wardrobe: after Undo the card says Woman again' ((Label-Of 'wardrobe.preview.detail') -like 'Woman*') (Label-Of 'wardrobe.preview.detail')
[void](Tap-Id 'wardrobe.category.next' 1500)
Check 'wardrobe: Done returns to the farm' (Screen-Is 'farm')

Finish-Checks 'P15'
