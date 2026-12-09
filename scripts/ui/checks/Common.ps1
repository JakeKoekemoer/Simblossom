# Helpers shared by the per-phase UI check scripts. Dot-source it:  . "$PSScriptRoot\Common.ps1"
. "$PSScriptRoot\..\..\env.ps1"
. "$PSScriptRoot\..\..\TestLog.ps1"

$script:CheckResults = New-Object System.Collections.Generic.List[object]
$script:UiDir = Split-Path -Parent $PSScriptRoot

# A check script run on its own opens the test window itself; under Invoke-Tests.ps1 it joins that run.
if (-not $env:SB_TEST_RUN) {
    $caller = @(Get-PSCallStack | Where-Object { $_.ScriptName -and $_.ScriptName -notlike '*Common.ps1' })
    Start-TestRun $(if ($caller.Count) { Split-Path -Leaf $caller[0].ScriptName } else { 'emulator checks' })
}

# Restarts the app and waits until its first screen is up, so every check script starts from the same place.
function Restart-App([int]$TimeoutSeconds = 60, [switch]$Free) {
    & $SbAdb shell am force-stop $SbAppId | Out-Null
    & $SbAdb logcat -c
    & $SbAdb shell am start -n $SbActivity | Out-Null
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 700
        if (@(& $SbAdb logcat -d -v raw -s SBUI:V) -match '^screen=') { Start-Sleep -Milliseconds 800; if (-not $Free) { Send-Debug 'orientation landscape' 900 }; Send-Debug 'setting tips off' 400; return }
    }
    throw 'The app did not reach its first screen in time.'
}

function Send-Debug([string]$Command, [int]$WaitMs = 500) { & "$UiDir\Send-Debug.ps1" $Command -WaitMs $WaitMs }

# New farm step 1 (name, farm name, pace) is done: go on to design the farmer.
function Next-To-Look([int]$WaitMs = 900) {
    [void](Tap-Id 'newfarm.next' $WaitMs)
}

# The look is finished: go to the last category (Item) and press its forward button, which is Begin (P20: the names come first, so the last
# button starts the farm and its practice). Give it the wait the practice farm needs.
function Finish-Look([int]$WaitMs = 900) {
    [void](Tap-Id 'newfarm.tab.item' 500)
    [void](Tap-Id 'newfarm.category.next' $WaitMs)
}

# The same in the Wardrobe: on the last category the forward button is Done.
function Done-Wardrobe([int]$WaitMs = 1000) {
    [void](Tap-Id 'wardrobe.tab.item' 500)
    [void](Tap-Id 'wardrobe.category.next' $WaitMs)
}

# New farm through the real screens (title, the names, the look), then Begin: the practice farm opens.
function Begin-Practice {
    [void](Tap-Id 'title.slot1.new' 1200)
    Next-To-Look 900
    Finish-Look 3000
}

# Skip tutorial asks twice: the first tap arms the button, the second one skips the walkthrough.
function Skip-Tutorial([int]$WaitMs = 2500) {
    [void](Tap-Id 'tutorial.skip' 500)
    [void](Tap-Id 'tutorial.skip' $WaitMs)
}

function Shot([string]$Name) { & "$UiDir\Screenshot.ps1" -Name $Name | Out-Null }

# The current UI map, after asking the app to report again (positions change when the camera moves).
function Get-Map {
    & $SbAdb logcat -c
    Send-Debug 'probe' 700
    & "$UiDir\Get-UiMap.ps1"
}

# Taps a control by id. Returns $false when it is not on screen.
function Tap-Id([string]$Id, [int]$WaitMs = 600) {
    $map = Get-Map
    $c = $map.Controls[$Id]
    if (-not $c) { return $false }
    # Tap inside the screen even when the control is partly off it (2400 by 1080, or 1080 by 2400 when the phone is held upright).
    $x = [Math]::Min($map.ViewW - 10, [Math]::Max(10, $c.X + [int]($c.W / 2)))
    $y = [Math]::Min($map.ViewH - 10, [Math]::Max(10, $c.Y + [int]($c.H / 2)))
    & $SbAdb shell input tap $x $y
    Start-Sleep -Milliseconds $WaitMs
    return $true
}


# 31.7: a card's buttons are tasks of the round action button now. A task is "offered" when it is the big button's own (matched by its label)
# or one of the small icons round it (farm.action.alt.<card button id>).
function Action-Offered([string]$Id, [string]$MainLabel = '') {
    $map = Get-Map
    if ($map.Controls.ContainsKey("farm.action.alt.$Id")) { return $true }
    $a = $map.Controls['farm.action']
    return [bool]($MainLabel -and $a -and $a.Label -eq $MainLabel)
}

# Make that task the big button's (tap its small icon), then press the big button.
function Use-Action([string]$Id, [int]$WaitMs = 800) {
    $map = Get-Map
    if ($map.Controls.ContainsKey("farm.action.alt.$Id")) { [void](Tap-Id "farm.action.alt.$Id" 500) }
    return (Tap-Id 'farm.action' $WaitMs)
}

# All toast texts since the log was last cleared.
function Get-Toasts { (& "$UiDir\Get-UiMap.ps1").Toasts }

# P20: true when the walkthrough card (or the pill that stands in for it) does not overlap a lit ring: the card never covers what the player is asked to
# press. The ring is the lit control plus a few pixels, so this is a rectangle test, not just "the middle of the control is clear".
function Card-Clear {
    $m = Get-Map
    $card = $m.Controls['tutorial.card']
    if (-not $card) { $card = $m.Controls['tutorial.expand'] }
    if (-not $card) { return $true }
    foreach ($id in 'tutorial.ring', 'tutorial.ring.2') {
        $r = $m.Controls[$id]
        if (-not $r) { continue }
        $overlapX = [Math]::Min($card.X + $card.W, $r.X + $r.W) - [Math]::Max($card.X, $r.X)
        $overlapY = [Math]::Min($card.Y + $card.H, $r.Y + $r.H) - [Math]::Max($card.Y, $r.Y)
        if ($overlapX -gt 6 -and $overlapY -gt 6) { return $false }
    }
    return $true
}

function Check([string]$Name, [bool]$Ok, [string]$Detail = '') {
    $script:CheckResults.Add([pscustomobject]@{ check = $Name; status = $(if ($Ok) { 'pass' } else { 'fail' }); detail = $Detail })
    Write-Host ("{0}  {1}  {2}" -f $(if ($Ok) { 'PASS' } else { 'FAIL' }), $Name, $Detail)
    Write-TestLog $(if ($Ok) { 'PASS' } else { 'FAIL' }) $(if ($Detail -and -not $Ok) { "$Name ($Detail)" } else { $Name })
}

function Finish-Checks([string]$Phase) {
    $out = Join-Path $SbRepoRoot "docs\overnight\ui-checks-$Phase.json"
    [System.IO.File]::WriteAllText($out, ($script:CheckResults | ConvertTo-Json -Depth 4), (New-Object System.Text.UTF8Encoding($false)))
    $pass = @($script:CheckResults | Where-Object { $_.status -eq 'pass' }).Count
    Write-Host "$Phase UI checks: $pass / $($script:CheckResults.Count) passed. Results: $out"
    Write-TestLog 'NOTE' "$Phase UI checks: $pass / $($script:CheckResults.Count) passed"
    if ($env:SB_CHECK_FINISHED) { [System.IO.File]::WriteAllText($env:SB_CHECK_FINISHED, '') }
    if (-not $env:SB_TEST_RUN) { Complete-TestRun }
    if ($pass -ne $script:CheckResults.Count) { exit 1 }
}
