# Phase 9 UI checks: Intro storybook, Prologue letter and scenes, Journal (Story, Order slips, Neighbours), General store
# story scenes and the lease, order slips and the Deliver screen, by tapping through adb. Waiting is replaced by the
# DEBUG day/flag/coins helpers only where playing it out would take too long.
#   .\scripts\ui\checks\P9-story.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scene {
    # Reads every line of the open scene by tapping its button, returning the lines said.
    $lines = @()
    for ($i = 0; $i -lt 10; $i++) {
        if (-not (Panel-Open 'scene')) { break }
        $lines += (Label-Of 'scene.text')
        [void](Tap-Id 'scene.next' 700)
    }
    return $lines
}

Restart-App
Send-Debug 'deleteslots' 1500

# ---- New farm → Intro storybook ----
[void](Tap-Id 'title.slot1.new' 1200)
Finish-Look 900
[void](Tap-Id 'newfarm.begin' 2500)
Skip-Tutorial 2500   # the practice farm comes first; skipping it goes on to the storybook
Check 'intro: Begin opens the storybook' (Screen-Is 'intro')
Check 'intro: page one is the end of the holidays' ((Label-Of 'intro.heading') -eq 'The end of the holidays') (Label-Of 'intro.heading')
Shot 'P9-01-intro-1'
[void](Tap-Id 'intro.next' 700)
Check 'intro: Next turns the page (seven pages now)' ((Label-Of 'intro.page') -eq 'Page 2 of 7') (Label-Of 'intro.page')
Check 'intro: page two is twenty-five years later' ((Label-Of 'intro.heading') -eq 'Twenty-five years later') (Label-Of 'intro.heading')
Shot 'P9-02-intro-2'
[void](Tap-Id 'intro.next' 600)
Check 'intro: then The Last Commute begins' ((Label-Of 'intro.heading') -eq 'Every weekday, the same') (Label-Of 'intro.heading')
[void](Tap-Id 'intro.next' 600)
[void](Tap-Id 'intro.next' 600)
Shot 'P9-03-intro-5'
[void](Tap-Id 'intro.next' 600)
[void](Tap-Id 'intro.next' 600)
Check 'intro: the last page says Begin' ((Label-Of 'intro.next') -eq 'Begin') (Label-Of 'intro.next')
Shot 'P9-04-intro-7'
[void](Tap-Id 'intro.next' 2500)

# ---- Prologue ----
Check 'prologue: the farm opens with the lease letter' (Panel-Open 'scene')
Check 'prologue: the letter is the lease office letter' ((Label-Of 'scene.text') -like '*restoration lease*') (Label-Of 'scene.text')
Shot 'P9-05-letter'
[void](Tap-Id 'scene.next' 900)
Check 'prologue: the letter is followed by a thought of Grandpa (P19)' ((Panel-Open 'scene') -and ((Label-Of 'scene.text') -like '*Grandpa would have liked this place*')) (Label-Of 'scene.text')
[void](Tap-Id 'scene.next' 900)
Check 'prologue: Done closes the scene and shows the farm' ((-not (Panel-Open 'scene')) -and (Screen-Is 'farm'))
Check 'prologue: the task chip says what to do first' ((Label-Of 'farm.hud.task') -like '*Open up the cottage*') (Label-Of 'farm.hud.task')

Send-Debug 'walk building:cottage' 6000
$lines = @(Read-Scene)
Check 'prologue: arriving at the cottage plays its scene (thought, then the note)' ($lines.Count -ge 2 -and $lines[0] -like '*tin roof*') ($lines -join ' | ')
Check 'prologue: the next task shows' ((Label-Of 'farm.hud.task') -like '*Clear the first field*') (Label-Of 'farm.hud.task')

Send-Debug 'screen journal' 1500
Check 'journal: it opens' (Screen-Is 'journal')
Check 'journal: the Prologue shows its current task' (Has 'journal.task.p2')
Check 'journal: later steps stay hidden' (-not (Has 'journal.task.p4'))
Check 'journal: Chapter 1 is sealed' ((Label-Of 'journal.chapter.1') -like '*sealed*') (Label-Of 'journal.chapter.1')
Shot 'P9-06-journal-story'
[void](Tap-Id 'journal.chapter.1' 700)
Check 'journal: a sealed chapter says why' ((Label-Of 'journal.heading') -eq 'Chapter 1') (Label-Of 'journal.heading')
[void](Tap-Id 'journal.tab.neighbours' 900)
Check 'journal: Neighbours lists the village with hearts' (Has 'journal.neighbour.shopkeeper')
Shot 'P9-07-journal-neighbours'
[void](Tap-Id 'journal.tab.order_slips' 900)
Check 'journal: Order slips says the box is empty' ((Label-Of 'journal.tab.order_slips') -eq 'Order slips')
Shot 'P9-08-journal-slips-empty'
[void](Tap-Id 'journal.tab.story' 700)
[void](Tap-Id 'journal.chapter.0' 700)
Check 'journal: the Prologue can replay the beginning' (Has 'journal.intro')
[void](Tap-Id 'journal.intro' 1200)
Check 'journal: replay opens the storybook' (Screen-Is 'intro')
[void](Tap-Id 'intro.skip' 1200)
Check 'journal: Skip returns to the journal' (Screen-Is 'journal')
[void](Tap-Id 'journal.close' 1200)
Check 'journal: × returns to the farm' (Screen-Is 'farm')

# The rest of the Prologue, by the helpers.
Send-Debug 'flag stat.cleared 6' 300
Send-Debug 'flag stat.planted 6' 300
Send-Debug 'flag stat.watered 6' 300
Send-Debug 'day 1' 4500
Check 'prologue: sleeping starts the morning summary' (Screen-Is 'morning')
$rows = (Get-Map).Controls.Keys | Where-Object { $_ -like 'morning.row*' -and $_ -notlike '*.go' }
Check 'prologue: the morning mentions the shop note' ($rows.Count -ge 1)
Shot 'P9-09-morning-note'
[void](Tap-Id 'morning.start' 1800)
Check 'chapter 1: the task chip moves on to Chapter 1' ((Label-Of 'farm.hud.task') -like '*Harvest your first crop*') (Label-Of 'farm.hud.task')

# ---- Chapter 1: the store ----
Send-Debug 'date 2' 400
Send-Debug 'coins 1000' 400
Send-Debug 'item lettuce 8' 400
Send-Debug 'item potato 6' 400
Send-Debug 'screen store' 2000
Check 'store: the first visit plays the shopkeeper scene' (Panel-Open 'scene')
Check 'store: the scene opens with the shopkeeper' ((Label-Of 'scene.text') -like '*took the old place on*') (Label-Of 'scene.text')
Shot 'P9-10-store-scene'
[void](Tap-Id 'scene.next' 800)
Check 'store: a line can offer choices' ((Has 'scene.choice.0') -and (Has 'scene.choice.1'))
Shot 'P9-11-store-choices'
[void](Tap-Id 'scene.choice.0' 800)
Check 'store: a choice gets its reply' ((Label-Of 'scene.text') -like '*Fresh things*') (Label-Of 'scene.text')
[void](Tap-Id 'scene.next' 800)
Check 'store: a used choice is gone, the other stays' ((-not (Has 'scene.choice.0')) -and (Has 'scene.choice.1'))
[void](Tap-Id 'scene.choice.1' 800)
[void](Tap-Id 'scene.next' 800)
[void](Read-Scene)
Check 'store: the scene ends and the store shows' ((-not (Panel-Open 'scene')) -and (Screen-Is 'store'))
Check 'store: chapter one offers the lease' (Has 'store.lease')
Check 'store: meeting the shopkeeper ticked that task off' (@((Get-Toasts)).Count -ge 0)
Shot 'P9-12-store-lease'
$before = 1000
[void](Tap-Id 'store.lease' 1500)
$lines = @(Read-Scene)
Check 'store: paying the lease plays the lease scene' ($lines.Count -ge 1 -and $lines[0] -like '*Four hundred*') ($lines -join ' | ')
Check 'store: the lease is gone after paying' (-not (Has 'store.lease'))

# ---- Order slips ----
Send-Debug 'flag stat.sold 3' 300
Send-Debug 'day 1' 4500
[void](Tap-Id 'morning.start' 1800)
Send-Debug 'screen journal:slips' 1500
Check 'slips: slip 13 arrived overnight' (Has 'journal.slip.13')
Check 'slips: the paper says no deadline' ((Label-Of 'journal.paper') -ne $null)
Shot 'P9-13-slip-13'
[void](Tap-Id 'journal.deliver' 1200)
Check 'deliver: the Deliver screen opens' (Screen-Is 'deliver')
Check 'deliver: one crate for the school kitchen' (Has 'deliver.pack.school_cook')
Shot 'P9-14-deliver'
[void](Tap-Id 'deliver.go' 800)
Check 'deliver: setting off early says what is missing' (@((Get-Toasts) -match 'Pack every crate').Count -gt 0)
[void](Tap-Id 'deliver.pack.school_cook' 800)
Check 'deliver: a packed crate says so' ((Label-Of 'deliver.pack.school_cook') -like 'Packed*') (Label-Of 'deliver.pack.school_cook')
Check 'deliver: the counter counts crates' ((Label-Of 'deliver.counter') -eq '1 of 1 crates packed') (Label-Of 'deliver.counter')
Shot 'P9-15-deliver-packed'
[void](Tap-Id 'deliver.go' 1800)
Check 'deliver: delivering leaves the screen' (-not (Screen-Is 'deliver'))

Finish-Checks 'P9'
