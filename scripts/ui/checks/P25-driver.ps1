# Phase 25 UI checks: the delivery driver moves from the bus stop to the depot after the Chapter 4 talk.
#   .\scripts\ui\checks\P25-driver.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Read-Scenes { for ($i = 0; $i -lt 14 -and (Has 'scene.next'); $i++) { [void](Tap-Id 'scene.next' 900) } }
function Open-Place([string]$Place) {
    Send-Debug 'screen farm' 2000
    Send-Debug 'screen map' 2500
    Read-Scenes
    [void](Tap-Id "map.tag.$Place" 4000)
}

Restart-App
Send-Debug 'newfarm 2026 3' 5000
Read-Scenes
Send-Debug 'chapter 4' 600
Send-Debug 'date 6' 600 # a Saturday

Open-Place 'bus'
Check 'before the talk: the driver is at the bus stop' (Has 'map.card.resident.delivery_driver')
Shot 'P25-01-driver-at-bus'

Send-Debug 'screen resident:delivery_driver' 2200
Read-Scenes

Open-Place 'depot'
Check 'after the talk: the driver is at the depot' (Has 'map.card.resident.delivery_driver')
Check 'after the talk: the way out is still on the card' (Has 'map.card.go')
Shot 'P25-02-driver-at-depot'

Open-Place 'bus'
Check 'after the talk: the bus stop is empty of them' ((Has 'map.card.title') -and -not (Has 'map.card.resident.delivery_driver'))

# ---- The neighbouring grower: the mill on weekdays ----
Send-Debug 'date 8' 600 # a Monday
Open-Place 'mill'
Check 'weekday: the grower is at the mill' (Has 'map.card.resident.neighbouring_grower')
Check 'weekday: the way out is still on the card' (Has 'map.card.go')
Shot 'P25-03-grower-at-mill'
Finish-Checks 'P25'
