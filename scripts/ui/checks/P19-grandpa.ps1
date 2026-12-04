# Phase 19 UI checks: the practice farm as the spring holidays at Grandpa's (OWN G29 to G33).
# The walkthrough is a conversation: the first step is narration, Grandpa speaks the rest with his portrait and name, the child answers now and then, and
# the last step is Grandpa saying goodbye. The child is drawn smaller and Grandpa walks beside them (look at the screenshots: P19-03 to P19-06).
# At the end the storybook plays "The end of the holidays", then "Twenty-five years later", then "The Last Commute"; the arrival scene ends with a thought of Grandpa.
#   .\scripts\ui\checks\P19-grandpa.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }

function Read-Scene {
    for ($i = 0; $i -lt 10; $i++) {
        if (-not (Panel-Open 'scene')) { break }
        [void](Tap-Id 'scene.next' 700)
    }
}

Restart-App
Send-Debug 'deleteslots' 1500

# ---- Begin: the holidays start with narration ----
Begin-Practice
Check 'begin: the practice farm opens on the welcome (the apostrophe is typographic, so a wildcard)' ((Screen-Is 'farm') -and ((Label-Of 'tutorial.title') -like 'Welcome to Grandpa*s farm')) (Label-Of 'tutorial.title')
Check 'narration: no portrait and no speaker name on the first step' ((-not (Has 'tutorial.portrait')) -and (-not (Has 'tutorial.speaker'))) ''
Check 'narration: it says this is practice, nothing is kept, and skipping is fine' (((Label-Of 'tutorial.text') -like '*nothing here is kept*') -and ((Label-Of 'tutorial.text') -like '*skip*')) (Label-Of 'tutorial.text')
Shot 'P19-01-narration'

# ---- Grandpa speaks ----
[void](Tap-Id 'tutorial.next' 900)
Check 'grandpa: the next step has his portrait' (Has 'tutorial.portrait') ''
Check 'grandpa: and his name' ((Label-Of 'tutorial.speaker') -eq 'GRANDPA') (Label-Of 'tutorial.speaker')
Check 'grandpa: the name token is filled in with the child' (((Label-Of 'tutorial.text') -like 'Morning, *!*') -and ((Label-Of 'tutorial.text') -notlike '*{name}*')) (Label-Of 'tutorial.text')
Shot 'P19-02-grandpa-speaks'

# ---- The child answers now and then ----
Send-Debug 'tutorial 4' 900      # Zoom out: Grandpa's line has the child's answer
Check 'reply: the child answers under Grandpa''s line' ((Has 'tutorial.reply') -and ((Label-Of 'tutorial.reply') -like '*bigger than I remembered*')) (Label-Of 'tutorial.reply')
Check 'reply: with their own small portrait' (Has 'tutorial.reply.portrait') ''
Shot 'P19-03-reply'
Send-Debug 'tutorial 6' 900      # The cottage card: Grandpa's line, no answer
Check 'reply: a step without an answer shows none' (-not (Has 'tutorial.reply')) ''

# ---- The child is small and Grandpa walks with them (screenshots) ----
Send-Debug 'tutorial 5' 1500
Shot 'P19-04-cottage-step'
[void](Tap-Id 'farm.world.building:cottage' 500)
$deadline = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $deadline -and -not (Has 'farm.card.close')) { Start-Sleep -Milliseconds 700 }
Start-Sleep -Milliseconds 1500
Shot 'P19-05-arrived-cottage-grandpa-follows'
[void](Tap-Id 'farm.card.close' 800)

# ---- Sitting: Grandpa sits beside the child ----
Send-Debug 'tutorial 25' 1500
[void](Tap-Id 'farm.world.bench' 800)
$deadline = (Get-Date).AddSeconds(30)
while ((Get-Date) -lt $deadline -and -not (Has 'farm.bench.getup')) { Start-Sleep -Milliseconds 700 }
Start-Sleep -Milliseconds 2500
Shot 'P19-06-bench-grandpa-sits-beside'
[void](Tap-Id 'farm.bench.getup' 1200)

# ---- The goodbye and the storybook ----
Send-Debug 'tutorial 58' 1200
Check 'goodbye: the last step is Grandpa''s' (((Label-Of 'tutorial.title') -eq 'Back to school') -and ((Label-Of 'tutorial.speaker') -eq 'GRANDPA')) (Label-Of 'tutorial.title')
Check 'goodbye: the button says Say goodbye' ((Label-Of 'tutorial.next') -eq 'Say goodbye') (Label-Of 'tutorial.next')
Shot 'P19-07-goodbye'
[void](Tap-Id 'tutorial.next' 2500)
Check 'storybook: it opens on the end of the holidays' ((Screen-Is 'intro') -and ((Label-Of 'intro.heading') -eq 'The end of the holidays')) (Label-Of 'intro.heading')
Check 'storybook: seven pages' ((Label-Of 'intro.page') -eq 'Page 1 of 7') (Label-Of 'intro.page')
Shot 'P19-08-end-of-the-holidays'
[void](Tap-Id 'intro.next' 700)
Check 'storybook: then twenty-five years later' ((Label-Of 'intro.heading') -eq 'Twenty-five years later') (Label-Of 'intro.heading')
Shot 'P19-09-twenty-five-years-later'
[void](Tap-Id 'intro.next' 700)
Check 'storybook: then The Last Commute begins' ((Label-Of 'intro.heading') -eq 'Every weekday, the same') (Label-Of 'intro.heading')
foreach ($i in 1..3) { [void](Tap-Id 'intro.next' 600) }
Check 'storybook: the listing page remembers Grandpa''s farm' ((Label-Of 'intro.text') -like '*Grandpa*farm*') (Label-Of 'intro.text')
Shot 'P19-10-listing-page'
[void](Tap-Id 'intro.next' 600)
Check 'storybook: the last page says Begin' ((Label-Of 'intro.next') -eq 'Begin') (Label-Of 'intro.next')
[void](Tap-Id 'intro.next' 2500)

# ---- The real farm: the arrival letter, then one thought of Grandpa ----
Check 'arrival: the real farm opens with the lease letter' (Panel-Open 'scene') ''
Shot 'P19-11-arrival-letter'
[void](Tap-Id 'scene.next' 900)
Check 'arrival: the letter is followed by a thought of Grandpa' ((Label-Of 'scene.text') -like '*Grandpa would have liked this place*') (Label-Of 'scene.text')
Shot 'P19-12-arrival-thought'
Read-Scene
Check 'real: the real farm has the story task, not the practice one' ((Label-Of 'farm.hud.task') -like '*Open up the cottage*') (Label-Of 'farm.hud.task')

# ---- Skip tutorial leads to the same pages ----
Restart-App
Send-Debug 'deleteslots' 1500
Begin-Practice
Skip-Tutorial 2500
Check 'skip: skipping the practice goes to the end of the holidays too' ((Screen-Is 'intro') -and ((Label-Of 'intro.heading') -eq 'The end of the holidays')) (Label-Of 'intro.heading')
[void](Tap-Id 'intro.skip' 2500)
Check 'skip: then the real farm' (Screen-Is 'farm') ''

Finish-Checks 'P19'
