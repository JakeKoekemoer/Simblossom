# Phase 15 UI checks: the character creator of the 12 Nov design, on New farm (both steps) and in the Wardrobe: the top bar
# (title, Surprise me, step marks), the farmer card, the icon tabs, the zoomed option tiles, the previous / next category
# buttons (greyed at the ends, with a hint), the Woman / Man / Non-binary icons, and every visit starting fresh.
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

# ---- New farm, step 1 ----
Check 'step 1: the top bar has the title, Surprise me and the step marks' (((Label-Of 'newfarm.title') -eq 'Your farmer') -and (Has 'newfarm.surprise') -and ((Label-Of 'newfarm.step') -eq 'Step 1 of 2')) (Label-Of 'newfarm.title')
Check 'step 1: the farmer card names the farmer and says Woman, she/her' (((Label-Of 'newfarm.preview.name') -eq 'Rowan') -and ((Label-Of 'newfarm.preview.detail') -eq "Woman $dot she/her")) (Label-Of 'newfarm.preview.detail')
Check 'step 1: all seven icon tabs are there' (@('skin','hair','top','bottoms','shoes','hat','item' | Where-Object { -not (Has "newfarm.tab.$_") }).Count -eq 0)
Check 'step 1: the Skin tab shows five skin tiles' ((Has 'newfarm.tile.skin.0') -and (Has 'newfarm.tile.skin.4') -and -not (Has 'newfarm.tile.skin.5'))
Check 'step 1: Previous is greyed on the first category and says Back' ((Label-Of 'newfarm.category.prev.name') -eq 'Back') (Label-Of 'newfarm.category.prev.name')
Check 'step 1: Next says where it goes (Hair)' ((Label-Of 'newfarm.category.next.name') -eq 'Hair') (Label-Of 'newfarm.category.next.name')
Check 'step 1: the three Woman / Man / Non-binary icons are there' ((Has 'newfarm.farmer.woman') -and (Has 'newfarm.farmer.man') -and (Has 'newfarm.farmer.nb'))
Shot 'P15-01-newfarm-skin'

[void](Tap-Id 'newfarm.category.prev' 900)
Check 'step 1: Previous on the first category gives a hint' (@((Get-Toasts) -match 'first category').Count -gt 0)

[void](Tap-Id 'newfarm.category.next' 900)
Check 'step 1: Next moves to the Hair tab, with six style tiles and the colour swatches' (((Has 'newfarm.tile.hair.pony') -and (Has 'newfarm.tile.hair.crop') -and (Has 'newfarm.haircolour.4')))
Check 'step 1: now Previous says Skin and Next says Top' ((Label-Of 'newfarm.category.prev.name') -eq 'Skin' -and (Label-Of 'newfarm.category.next.name') -eq 'Top') "$(Label-Of 'newfarm.category.prev.name') / $(Label-Of 'newfarm.category.next.name')"
[void](Tap-Id 'newfarm.haircolour.2' 700)
Shot 'P15-02-newfarm-hair'

[void](Tap-Id 'newfarm.tab.top' 700)
Check 'step 1: the Top tab names its pieces in full' ((Label-Of 'newfarm.tile.top.oat') -like 'Oatmeal knit*') (Label-Of 'newfarm.tile.top.oat')
[void](Tap-Id 'newfarm.tab.bottoms' 700)
Check 'step 1: the Bottoms tab has five' ((Has 'newfarm.tile.bottoms.skirt') -and -not (Has 'newfarm.tile.bottoms.none'))
[void](Tap-Id 'newfarm.tab.item' 700)
Check 'step 1: the Item tab has Empty hands and a crate' ((Has 'newfarm.tile.item.none') -and (Has 'newfarm.tile.item.crate'))
Check 'step 1: on the last category Next is greyed and says Next' ((Label-Of 'newfarm.category.next.name') -eq 'Next') (Label-Of 'newfarm.category.next.name')
Shot 'P15-03-newfarm-item'
[void](Tap-Id 'newfarm.category.next' 900)
Check 'step 1: Next on the last category says to finish' (@((Get-Toasts) -match 'everything').Count -gt 0)

[void](Tap-Id 'newfarm.farmer.nb' 800)
Check 'step 1: Non-binary changes the card to they/them' ((Label-Of 'newfarm.preview.detail') -eq "Non-binary $dot they/them") (Label-Of 'newfarm.preview.detail')
[void](Tap-Id 'newfarm.surprise' 800)
Check 'step 1: Surprise me keeps the farmer choice' ((Label-Of 'newfarm.preview.detail') -eq "Non-binary $dot they/them") (Label-Of 'newfarm.preview.detail')
[void](Tap-Id 'newfarm.farmer.woman' 800)

# ---- New farm, step 2 ----
[void](Tap-Id 'newfarm.next' 1200)
Check 'step 2: the title and step marks change' (((Label-Of 'newfarm.title') -eq 'Name your farm') -and ((Label-Of 'newfarm.step') -eq 'Step 2 of 2')) (Label-Of 'newfarm.title')
Check 'step 2: Surprise me is gone, the back arrow goes to the look' ((-not (Has 'newfarm.surprise')) -and (Has 'newfarm.changelook'))
Check 'step 2: the card says of Hollyhock Farm' ((Label-Of 'newfarm.preview.farm') -eq 'of Hollyhock Farm') (Label-Of 'newfarm.preview.farm')
Check 'step 2: Relaxed is explained' ((Label-Of 'newfarm.pacenote') -like 'Crops never wilt*') (Label-Of 'newfarm.pacenote')
[void](Tap-Id 'newfarm.pace.classic' 700)
Check 'step 2: Classic is explained' ((Label-Of 'newfarm.pacenote') -like 'Dry crops slow down*') (Label-Of 'newfarm.pacenote')
[void](Tap-Id 'newfarm.suggest' 800)
Check 'step 2: Suggest gives another farm name, and the card follows' ((Label-Of 'newfarm.preview.farm') -eq 'of Bramble End') (Label-Of 'newfarm.preview.farm')
Shot 'P15-04-newfarm-step2'
[void](Tap-Id 'newfarm.changelook' 900)
Check 'step 2: the back arrow returns to step 1 with the choices kept' (((Label-Of 'newfarm.title') -eq 'Your farmer') -and ((Label-Of 'newfarm.preview.detail') -eq "Woman $dot she/her") -and (Has 'newfarm.surprise'))

# ---- every visit starts fresh ----
[void](Tap-Id 'newfarm.farmer.man' 700)
Send-Debug 'screen title' 1500
Send-Debug 'screen newfarm' 2500
Check 'fresh: opening New farm again starts from Rowan, Woman, on the Skin tab' (((Label-Of 'newfarm.preview.detail') -eq "Woman $dot she/her") -and (Has 'newfarm.tile.skin.0') -and ((Label-Of 'newfarm.step') -eq 'Step 1 of 2')) (Label-Of 'newfarm.preview.detail')

# ---- The Wardrobe, same editor ----
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'screen wardrobe' 2500
Check 'wardrobe: the top bar has Wardrobe, Surprise me and close' (((Label-Of 'wardrobe.title') -eq 'Wardrobe') -and (Has 'wardrobe.surprise') -and (Has 'wardrobe.close'))
Check 'wardrobe: same tabs, tiles and category buttons' ((Has 'wardrobe.tab.hat') -and (Has 'wardrobe.tile.skin.1') -and (Has 'wardrobe.category.prev') -and (Has 'wardrobe.category.next') -and ((Label-Of 'wardrobe.category.next.name') -eq 'Hair'))
Check 'wardrobe: the card says how you look' ((Label-Of 'wardrobe.preview.detail') -like 'Woman*') (Label-Of 'wardrobe.preview.detail')
[void](Tap-Id 'wardrobe.category.next' 700)
[void](Tap-Id 'wardrobe.category.next' 700)
[void](Tap-Id 'wardrobe.tab.item' 700)
[void](Tap-Id 'wardrobe.category.next' 900)
Check 'wardrobe: at the end the hint says to tap Done' (@((Get-Toasts) -match 'Tap Done').Count -gt 0)
Shot 'P15-05-wardrobe'
[void](Tap-Id 'wardrobe.farmer.nb' 900)
Check 'wardrobe: Non-binary changes the card straight away' ((Label-Of 'wardrobe.preview.detail') -eq "Non-binary $dot they/them") (Label-Of 'wardrobe.preview.detail')
[void](Tap-Id 'wardrobe.undo' 900)
Check 'wardrobe: Undo puts it back and says so' (@((Get-Toasts) -match 'Back to how you looked').Count -gt 0)
Check 'wardrobe: after Undo the card says Woman again' ((Label-Of 'wardrobe.preview.detail') -like 'Woman*') (Label-Of 'wardrobe.preview.detail')
[void](Tap-Id 'wardrobe.done' 1500)
Check 'wardrobe: Done returns to the farm' (Screen-Is 'farm')

Finish-Checks 'P15'
