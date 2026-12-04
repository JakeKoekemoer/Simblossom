# Phase 12 UI checks: Back up (share sheet) and Restore (file picker) open and come back safely, Large text makes the
# HUD bigger, Strong outlines and Reduced effects switch on. The share sheet and the file picker are Android's own
# windows: the check proves they open (focus leaves the game) and that Back returns to the game unharmed.
#   .\scripts\ui\checks\P12-system.ps1
. "$PSScriptRoot\Common.ps1"

function Screen-Is([string]$Id) { (Get-Map).Screen -eq $Id }
function Panel-Open([string]$Id) { (Get-Map).Panels -contains $Id }
function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Screen-Alive { $m = Get-Map; return ($null -ne $m -and -not [string]::IsNullOrEmpty($m.Screen)) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Width-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.W } else { 0 } }
function Focus-Now { (& $SbAdb shell dumpsys window | Select-String 'mCurrentFocus' | Select-Object -First 1).Line }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: a farm is open in slot 1' (Screen-Is 'farm')

# ---- Back up ----
Send-Debug 'screen backup' 1500
Check 'backup: the panel opens with the three slots' ((Has 'backup.slot1') -and (Has 'backup.slot2') -and (Has 'backup.slot3'))
Check 'backup: slot 1 shows the saved farm' ((Label-Of 'backup.slot1') -like 'Slot 1 *Farm*') (Label-Of 'backup.slot1')
Check 'backup: an empty slot says so' ((Label-Of 'backup.slot2') -like '*empty*') (Label-Of 'backup.slot2')
Shot 'P12-01-backup'
[void](Tap-Id 'backup.slot2' 900)
Check 'backup: an empty slot has nothing to back up' (@((Get-Toasts) -match 'nothing to back up').Count -gt 0)
[void](Tap-Id 'backup.slot1' 3500)
$focus = Focus-Now
Check 'backup: the share sheet opens (the game is no longer in front)' ($focus -notlike '*MainActivity*') $focus
Shot 'P12-02-share-sheet'
& $SbAdb shell input keyevent KEYCODE_BACK
Start-Sleep -Seconds 2
Check 'backup: Back closes the share sheet and the game is still there' ((Focus-Now) -like '*MainActivity*') (Focus-Now)
Check 'backup: the panel is still open and the farm is unharmed' (Panel-Open 'backup')
Send-Debug 'closepanels' 600

# ---- Restore ----
Send-Debug 'screen restore' 1500
Check 'restore: the panel opens with a Choose a file button' (Has 'restore.choose')
Shot 'P12-03-restore'
[void](Tap-Id 'restore.choose' 3500)
$focus = Focus-Now
Check 'restore: the file picker opens (the game is no longer in front)' ($focus -notlike '*MainActivity*') $focus
Shot 'P12-04-file-picker'
& $SbAdb shell input keyevent KEYCODE_BACK
Start-Sleep -Seconds 4
$back = Focus-Now
$panel = Panel-Open 'restore'
Check 'restore: cancelling the picker returns to the game, nothing changed' (($back -like '*MainActivity*') -and $panel) "$back panel=$panel"
Send-Debug 'closepanels' 600

# ---- Accessibility switches ----
Send-Debug 'screen farm' 1200
$before = Width-Of 'farm.hud.date'
Send-Debug 'setting largetext on' 2500
$after = Width-Of 'farm.hud.date'
Check 'large text: the date pill grows when Large text is on' ($after -gt $before) "$before -> $after"
Shot 'P12-05-large-text'
Send-Debug 'screen settings' 1500
Check 'large text: the Sound tab still shows its rows' ((Has 'settings.music') -and (Has 'settings.tab.help'))
[void](Tap-Id 'settings.tab.display' 600)
Check 'large text: the Display tab still shows Large text' (Has 'settings.largetext')
Shot 'P12-06-settings-large'
Send-Debug 'setting largetext off' 2500
Send-Debug 'screen farm' 1200
Check 'large text: turning it off restores the size' ((Width-Of 'farm.hud.date') -le ($before + 2)) "$(Width-Of 'farm.hud.date') vs $before"
foreach ($name in 'strongoutlines', 'reducedeffects', 'haptics', 'lefthanded') {
    $tab = if ($name -in 'haptics', 'lefthanded') { 'controls' } else { 'display' }
    Send-Debug "setting $name on" 1500
    Send-Debug "screen settings:$tab" 1500
    $on = Label-Of "settings.$name"
    Send-Debug "setting $name off" 1200
    Send-Debug "screen settings:$tab" 1500
    $off = Label-Of "settings.$name"
    Check "switches: $name goes on and off, saying so in words" ($on -eq 'On' -and $off -eq 'Off') "$on / $off"
}
Send-Debug 'setting haptics on' 800

# P21: the buzz needs no permission, and with everything muted it must not crash the game
Send-Debug 'setting sound off' 500
Send-Debug 'setting music off' 500
Send-Debug 'setting voices off' 500
Send-Debug 'setting haptics on' 500
Send-Debug 'buzz' 700
Send-Debug 'buzz strong' 700
Check 'vibration: buzzing with every sound muted does not crash' (Screen-Alive) ''
Send-Debug 'setting haptics off' 500
Send-Debug 'buzz' 700
Check 'vibration: and with it off' (Screen-Alive) ''
Send-Debug 'setting sound on' 500
Send-Debug 'setting music on' 500
Send-Debug 'setting voices on' 500
Send-Debug 'setting haptics on' 500

Finish-Checks 'P12'
