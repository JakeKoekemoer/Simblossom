# Phase 10 UI checks: Chapter 3 (the grower, the supplier board), Chapter 4 (the depot scene, the contract, opinions),
# Chapter 5 (Lay them out, the depot meeting), the Finale choice, an ending and the credits, and post-game lines.
# DEBUG chapter/flag/level helpers jump between chapters; everything else is tapped.
#   .\scripts\ui\checks\P10-late-story.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Read-Scene {
    $lines = @()
    for ($i = 0; $i -lt 12; $i++) {
        if (-not (Panel-Open 'scene')) { break }
        $lines += (Label-Of 'scene.text')
        [void](Tap-Id 'scene.next' 700)
    }
    return $lines
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: a new farm is open' (Screen-Is 'farm')
Send-Debug 'coins 9000' 300
Send-Debug 'storage 600' 300
Send-Debug 'level cottage 4' 300

# ---- Chapter 3 ----
Send-Debug 'chapter 3' 400
Send-Debug 'date 6' 400
Send-Debug 'screen resident:neighbouring_grower' 2200
Check 'ch3: meeting the grower plays the scene' (Panel-Open 'scene')
Check 'ch3: it starts with the pumpkins' ((Label-Of 'scene.text') -like '*pumpkins rotting*') (Label-Of 'scene.text')
[void](Tap-Id 'scene.next' 800)
Check 'ch3: the soil advice offers two choices' ((Has 'scene.choice.0') -and (Has 'scene.choice.1'))
Shot 'P10-01-grower-choices'
[void](Tap-Id 'scene.choice.1' 800)
Check 'ch3: selling their pumpkins gets the reply' ((Label-Of 'scene.text') -like '*honey and eggs*') (Label-Of 'scene.text')
[void](Read-Scene)
Check 'ch3: the scene ends back on the chat' ((-not (Panel-Open 'scene')) -and (Screen-Is 'resident'))
Send-Debug 'screen counter' 1500
Check 'ch3: the supplier board is open at the counter' (Has 'counter.supplier.neighbour_honey')
Shot 'P10-02-supplier-board'
[void](Tap-Id 'counter.supplier.neighbour_honey' 900)
Check 'ch3: buying a neighbour good says what it cost' (@((Get-Toasts) -match 'neighbour').Count -gt 0)

# ---- Chapter 4 ----
Send-Debug 'chapter 4' 400
Send-Debug 'screen resident:delivery_driver' 2200
Check 'ch4: the depot scene plays with the driver' ((Panel-Open 'scene') -and ((Label-Of 'scene.text') -like '*boarded up*')) (Label-Of 'scene.text')
Shot 'P10-03-depot-scene'
[void](Read-Scene)
Send-Debug 'screen contract' 1500
Check 'ch4: the contract screen opens' (Screen-Is 'contract')
Check 'ch4: it names the offer' ((Label-Of 'contract.title') -like '*Exclusive regional*') (Label-Of 'contract.title')
Check 'ch4: it has no accept button, only the journal and the neighbours' ((Has 'contract.keep') -and (Has 'contract.neighbours') -and (-not (Has 'contract.accept')))
Shot 'P10-04-contract'
[void](Tap-Id 'contract.keep' 1200)
Check 'ch4: Keep it in the journal opens the journal' (Screen-Is 'journal')
Check 'ch4: the journal shows the task as done' ((Label-Of 'journal.task.c4e') -like '*offer*') (Label-Of 'journal.task.c4e')
Send-Debug 'screen resident:shopkeeper' 2200
Check 'ch4: residents are asked what they make of the offer' (Has 'talk.opinion')
[void](Tap-Id 'talk.opinion' 1500)
Check 'ch4: the shopkeeper answers' ((Label-Of 'scene.text') -like '*Steady money*') (Label-Of 'scene.text')
Shot 'P10-05-opinion'
[void](Read-Scene)

# ---- Chapter 5 ----
Send-Debug 'chapter 5' 400
Send-Debug 'flag slip.delivered.13 1' 200
Send-Debug 'flag slip.delivered.14 1' 200
Send-Debug 'flag slip.delivered.20 1' 200
Send-Debug 'screen journal:slips' 1500
Check 'ch5: Lay them out is offered' (Has 'journal.layout')
[void](Tap-Id 'journal.layout' 1800)
$lines = @(Read-Scene)
Check 'ch5: the reveal plays: handwriting, the farmer thought, the clue recap' ($lines.Count -eq 3 -and $lines[0] -like '*ruled paper*' -and $lines[2] -like '*What you found*') ($lines.Count)
Send-Debug 'level depot 2' 300
Send-Debug 'screen map:depot' 1500
[void](Tap-Id 'map.tag.depot' 3000)
Check 'ch5: the depot card offers the meeting' ((Label-Of 'map.card.go') -eq 'Go to the meeting') (Label-Of 'map.card.go')
Shot 'P10-06-depot-card'
[void](Tap-Id 'map.card.go' 1800)
$lines = @(Read-Scene)
Check 'ch5: the meeting has five voices' ($lines.Count -eq 5) ($lines.Count)

# ---- Finale ----
Send-Debug 'flag finale.ready 1' 300
Send-Debug 'screen finale' 1500
Check 'finale: the choice screen opens' (Screen-Is 'finale')
Check 'finale: two cards, no timer' ((Has 'finale.commercial.choose') -and (Has 'finale.coop.choose') -and (Has 'finale.time'))
Check 'finale: it says you can take your time' ((Label-Of 'finale.time') -like '*take your time*') (Label-Of 'finale.time')
Shot 'P10-07-finale-choice'
[void](Tap-Id 'finale.notyet' 1500)
Check 'finale: Not yet returns to the farm' (Screen-Is 'farm')
Send-Debug 'screen journal:story' 1500
Check 'finale: the journal brings the decision back' (Has 'journal.decision')
[void](Tap-Id 'journal.decision' 1500)
Check 'finale: the decision opens the choice again' (Screen-Is 'finale')
[void](Tap-Id 'finale.coop.choose' 2800)
Check 'ending: the cooperative ending scene plays' (Panel-Open 'scene')
Check 'ending: it starts with the café owner and the cake' ((Label-Of 'scene.text') -like '*cake shaped like a delivery van*') (Label-Of 'scene.text')
Shot 'P10-08-ending-scene'
[void](Read-Scene)
Start-Sleep -Milliseconds 1500
Check 'ending: the ending screen follows' (Screen-Is 'ending')
Shot 'P10-09-ending-screen'
[void](Tap-Id 'ending.credits' 1500)
Check 'ending: Roll credits shows the credits' (Screen-Is 'credits')
Shot 'P10-10-credits'
[void](Tap-Id 'credits.back' 1500)
Check 'ending: credits go back to the ending' (Screen-Is 'ending')
[void](Tap-Id 'ending.keep' 1500)
Check 'ending: Keep farming returns to the farm' (Screen-Is 'farm')
[void](Tap-Id 'farm.hud.menu' 1000)
Check 'ending: the menu now offers Credits' (Has 'menu.credits')
Send-Debug 'closepanels' 500

# ---- Post-game ----
Send-Debug 'screen resident:shopkeeper' 2000
[void](Tap-Id 'talk.chat' 1000)
Check 'post-game: residents have new lines after an ending' ((Label-Of 'talk.line') -like "Shelf*full*") (Label-Of 'talk.line')
Shot 'P10-11-postgame-chat'
Send-Debug 'screen journal:story' 1500
Check 'post-game: the decision button is gone once chosen' (-not (Has 'journal.decision'))

Finish-Checks 'P10'
