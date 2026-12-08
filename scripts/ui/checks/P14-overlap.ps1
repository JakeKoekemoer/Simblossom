# P15.4: lists overlapping interactive controls on the farm screen in several states and fails when a tappable control is mostly
# covered by another one. Uses the UI probe's control rectangles in the order the probe walks the tree (later = painted on top).
#   .\scripts\ui\checks\P14-overlap.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 500 }
    return $false
}

# Containers and text-only things: they can hold or cover controls but are not themselves something to tap.
$script:NotTappable = '(\.panel|\.scrim|\.hint|\.hintpill|\.toast|\.stamina|\.coins|\.version|\.stage|\.quality|\.title|\.state|\.progress|\.reel|\.vignette|\.rest|\.bar|\.next|\.detail|\.canvas|\.value)$|\.row\.|^farm\.(card|sheet|dock|canvas)$'
# Panels, sheets and cards that open over the HUD on purpose: what they cover is meant to be covered.
$script:Overlay = '^farm\.(card|sheet)$|\.panel$'
# A tag or a world target is allowed to sit under the HUD (the HUD is drawn above the world on purpose).
$script:WorldPrefix = '^farm\.(world|tag)[.:]|^farm\.bench\.(flower|tube|visitor)'

function Get-OrderedControls {
    [void](Get-Map)   # asks the app to report again
    $lines = & $SbAdb logcat -d -v raw -s SBUI:V
    $view = @{ W = 2400; H = 1080 }
    $ordered = New-Object System.Collections.Generic.List[object]
    foreach ($line in $lines) {
        if ($line -match '^screen=') { $ordered.Clear() }
        elseif ($line -match '^note view w=(\d+) h=(\d+)') { $view.W = [int]$Matches[1]; $view.H = [int]$Matches[2] }
        elseif ($line -match '^ctrl id=(\S+) x=(-?\d+) y=(-?\d+) w=(\d+) h=(\d+) enabled=(\w+) label="(.*)"$') {
            $id = $Matches[1]
            for ($i = $ordered.Count - 1; $i -ge 0; $i--) { if ($ordered[$i].Id -eq $id) { $ordered.RemoveAt($i) } }
            $ordered.Add([pscustomobject]@{ Id = $id; X = [int]$Matches[2]; Y = [int]$Matches[3]; W = [int]$Matches[4]; H = [int]$Matches[5]; Label = $Matches[7] })
        }
    }
    return [pscustomobject]@{ Controls = $ordered; View = $view }
}

function Intersect-Area($a, $b) {
    $w = [Math]::Min($a.X + $a.W, $b.X + $b.W) - [Math]::Max($a.X, $b.X)
    $h = [Math]::Min($a.Y + $a.H, $b.Y + $b.H) - [Math]::Max($a.Y, $b.Y)
    if ($w -le 0 -or $h -le 0) { return 0 }
    return $w * $h
}

# For every pair where B is painted after (above) A: how much of A does B hide? B inside A is a child sitting on its parent, not a clash.
function Test-Overlaps([string]$State) {
    $o = Get-OrderedControls
    $list = $o.Controls
    $dp = 2.625   # device pixels per dp on the emulator
    $bad = New-Object System.Collections.Generic.List[string]
    $warn = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $list.Count; $i++) {
        $a = $list[$i]
        if ($a.Id -match $script:NotTappable -or $a.W -le 0 -or $a.H -le 0) { continue }
        $areaA = $a.W * $a.H
        for ($j = $i + 1; $j -lt $list.Count; $j++) {
            $b = $list[$j]
            if ($b.W -le 0 -or $b.H -le 0) { continue }
            $inter = Intersect-Area $a $b
            if ($inter -eq 0) { continue }
            $areaB = $b.W * $b.H
            if ($inter -ge 0.95 * $areaB -and $b.Id -notmatch $script:NotTappable -and $areaB -lt $areaA) { continue }   # B is a part of A (a child)
            if ($b.Id -match $script:WorldPrefix) { continue }
            if ($b.Id -match $script:Overlay -or $b.Id -match '^charm\.sheet') { continue }   # a modal sheet or card hides what is under it on purpose
            $frac = $inter / $areaA
            $text = ('{0} ({1}%) is covered by {2}' -f $a.Id, [int]($frac * 100), $b.Id)
            # A world target or tag under the HUD is by design; a HUD control hidden under something else is not.
            if ($a.Id -match $script:WorldPrefix) { if ($b.Id -match $script:WorldPrefix) { if ($frac -gt 0.5) { $warn.Add($text) } }; continue }
            if ($frac -gt 0.5) { $bad.Add($text) } elseif ($frac -gt 0.1) { $warn.Add($text) }
        }
        # A finger needs room: the smaller side of a tappable thing should be at least 32 dp (the world tags are drawn small on purpose).
        $min = [Math]::Min($a.W, $a.H) / $dp
        if ($min -lt 32 -and $a.Id -match '^(farm\.(hud|dock|moon|action|tag|bench\.getup|fishing\.hold|pond|clutter|decor)|charm\.sheet\.(where|decorations))' -and $a.Id -notmatch '\.(coins|stamina)$') { $warn.Add(('{0} is small ({1} dp)' -f $a.Id, [int]$min)) }
    }
    foreach ($w in $warn) { Write-Host ('  note [{0}] {1}' -f $State, $w) }
    Check ("{0}: no tappable control is mostly covered by another" -f $State) ($bad.Count -eq 0) ($bad -join '; ')
    Check ("{0}: no tappable control is small or partly covered" -f $State) ($warn.Count -eq 0) ($warn -join '; ')
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Send-Debug 'screen farm' 600
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# 1. A new farm, with the first-visit hint showing.
Shot 'P15-overlap-01-new-farm'
Test-Overlaps 'new farm'

# 2. The Charm sheet open over the HUD.
[void](Tap-Id 'farm.hud.charm' 700)
Shot 'P15-overlap-02-charm-sheet'
Test-Overlaps 'charm sheet'
Send-Debug 'closepanels' 300
[void](Tap-Id 'farm.sheet.close' 400)

# 3. A card open (the rubbish pile's).
Send-Debug 'look 60 200' 1200
[void](Tap-Id 'farm.world.clutter:yard3' 400)
[void](Wait-Until { (Label-Of 'farm.action') -eq 'Clear' } 25)
Shot 'P15-overlap-03-card'
Test-Overlaps 'card'
Send-Debug 'closepanels' 300

# 4. Fishing: the line out, the tap button and the reel.
Send-Debug 'item rod 1' 300
Send-Debug 'walk pond' 400
[void](Wait-Until { (Label-Of 'farm.action') -eq 'Fish' } 45)
Shot 'P15-overlap-04-pond-card'
Test-Overlaps 'pond card'
[void](Tap-Id 'farm.action' 900)
Shot 'P15-overlap-05-fishing'
Test-Overlaps 'fishing'
Send-Debug 'back' 600

# 5. Sitting on the bench.
Send-Debug 'level bench 3' 400
Send-Debug 'stamina 40' 300
Send-Debug 'sit' 1500
[void](Wait-Until { Has 'farm.bench.getup' } 20)
Shot 'P15-overlap-06-sitting'
Test-Overlaps 'sitting'
[void](Tap-Id 'farm.bench.getup' 800)

# 6. The overview panel and zoom buttons.
[void](Tap-Id 'farm.hud.overview' 700)
Shot 'P15-overlap-07-overview'
Test-Overlaps 'overview'

# 7. Left-handed.
Send-Debug 'setting lefthanded on' 800
Shot 'P15-overlap-08-left-handed'
Test-Overlaps 'left-handed'
Send-Debug 'setting lefthanded off' 600

Finish-Checks 'P14-overlap'
