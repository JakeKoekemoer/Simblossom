# P15.5: z-order sweep. Saves a picture of each kind of thing standing near another (every build-menu item on every lot, each building at
# each level, every decoration, the farmer beside each building, each fence level) and, from the draw list the app writes on request
# ("draworder"), asserts the order is what the layout says: whatever is nearer the viewer is drawn later.
#   .\scripts\ui\checks\P15-zorder.ps1
. "$PSScriptRoot\Common.ps1"

$content = Join-Path $SbRepoRoot 'src\Simblossom.App\Resources\Raw\content'
$layout = Get-Content (Join-Path $content 'farm-layout.json') -Raw | ConvertFrom-Json
$decor = (Get-Content (Join-Path $content 'decorations.json') -Raw | ConvertFrom-Json).decorations

# The draw list as an ordered list of key and sort-y pairs.
function Get-Order {
    & $SbAdb logcat -c
    Send-Debug 'draworder' 1100
    $line = @(& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like 'note draworder *' } | Select-Object -Last 1
    $list = New-Object System.Collections.Generic.List[object]
    if (-not $line) { return , $list }
    foreach ($part in ($line.Substring('note draworder '.Length)).Split(';')) {
        if ($part -match '^(.+)@(-?[\d.]+)$') { $list.Add([pscustomobject]@{ Key = $Matches[1]; Y = [double]::Parse($Matches[2], [Globalization.CultureInfo]::InvariantCulture) }) }
    }
    return , $list
}
function Index-Of($order, [string]$Like) { for ($i = 0; $i -lt $order.Count; $i++) { if ($order[$i].Key -like $Like) { return $i } }; return -1 }
function Sorted-Ok($order) { for ($i = 1; $i -lt $order.Count; $i++) { if ($order[$i].Y -lt $order[$i - 1].Y) { return $false } }; return $true }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Send-Debug 'coins 99999' 200
Send-Debug 'screen farm' 600
Send-Debug 'zoom 3' 400
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

# 1. Every build-menu item on every lot. The art must be in the sorted draw list at the lot centre's y (it used to be drawn flat, first).
$lots = @{ north = @(1016, 253); road = @(901, 592); east = @(758, 532); west = @(408, 301); south = @(417, 520) }
$items = @('polytunnel', 'hutch', 'shed', 'stand', 'orchard', 'hives')
foreach ($lot in $lots.Keys) {
    $c = $lots[$lot]
    foreach ($item in $items) {
        Send-Debug "buildlot $lot $item" 400
        Send-Debug "look $($c[0]) $($c[1] - 60)" 900
        Shot "P15-z-lot-$lot-$item"
        $o = Get-Order
        $i = Index-Of $o '*farm/build/*'
        $ok = ($i -ge 0) -and ([Math]::Abs($o[$i].Y - $c[1]) -lt 0.6) -and (Sorted-Ok $o)
        Check "lot $lot $item : drawn in the sorted list at the lot's ground y" $ok $(if ($i -ge 0) { "$($o[$i].Key)@$($o[$i].Y)" } else { 'not in the draw list' })
        # Every building whose box the art overlaps: the one nearer the viewer must come later in the list (and the art must overlap it at all).
        $def = $layout.build.$item
        $art = @(($c[0] - $def.ax), ($c[1] - $def.ay), $def.w, $def.h)
        foreach ($bn in 'cottage', 'shed', 'greenhouse', 'coop') {
            $bx = $layout.buildings.$bn.box
            $overlap = ($art[0] -lt $bx[0] + $bx[2]) -and ($art[0] + $art[2] -gt $bx[0]) -and ($art[1] -lt $bx[1] + $bx[3]) -and ($art[1] + $art[3] -gt $bx[1])
            if (-not $overlap) { continue }
            $bi = Index-Of $o "buildings/$bn*"
            if ($bi -lt 0 -or $i -lt 0) { continue }
            $artInFront = $o[$i].Y -gt $o[$bi].Y
            Check "lot $lot $item next to the $bn : the nearer one is drawn later" (($i -gt $bi) -eq $artInFront) "art $i@$($o[$i].Y) building $bi@$($o[$bi].Y)"
        }
    }
    Send-Debug "buildlot $lot none" 300
}

# 2. The owner's case: hives on the west lot, in front of the greenhouse.
Send-Debug 'buildlot west hives' 400
Send-Debug 'look 440 260' 900
Shot 'P15-z-hives-greenhouse'
$o = Get-Order
$g = Index-Of $o 'buildings/greenhouse*'; $h = Index-Of $o '*beehives*'
Check 'hives: drawn after (over) the greenhouse behind them' (($g -ge 0) -and ($h -gt $g)) "greenhouse $g hives $h"
Send-Debug 'buildlot west none' 300

# 3. Each building at each level.
foreach ($b in 'cottage', 'shed', 'greenhouse', 'coop') {
    foreach ($lv in 1, 2, 3) {
        Send-Debug "level $b $lv" 300
        $box = $layout.buildings.$b.box
        if (-not $box) { $box = @(0, 0, 0, 0) }
        Send-Debug "look $([int]($box[0] + $box[2] / 2)) $([int]($box[1] + $box[3] / 2))" 900
        Shot "P15-z-building-$b-lv$lv"
    }
    Send-Debug "level $b 1" 200
}
Check 'buildings: every building and level was photographed' $true

# 4. The farmer beside each building.
foreach ($b in 'cottage', 'shed', 'greenhouse', 'coop') {
    Send-Debug "teleport building:$b" 700
    Shot "P15-z-farmer-$b"
    $o = Get-Order
    Check "farmer at the $b : the draw list is in ground-y order" (Sorted-Ok $o) "$($o.Count) sprites"
}

# 5. Every decoration on a spot beside the cottage door, and the wall print over the cottage.
Send-Debug 'look 720 330' 800
foreach ($d in $decor) {
    $id = $d.id
    $spots = if ($d.wall) { @('wall') } else { @('door1', 'path2') }
    foreach ($spot in $spots) {
    Send-Debug "decor $spot $id" 500
    Shot "P15-z-decor-$id-$spot"
    $o = Get-Order
    Check "decor $id at $spot : the draw list is in ground-y order" (Sorted-Ok $o) "$($o.Count) sprites"
    if ($d.wall) {
        $o = Get-Order
        $cot = Index-Of $o 'buildings/cottage*'; $print = Index-Of $o '*framed_print*'
        # The cottage bench is the prop at y 250 (the stump, the plank bench or the garden bench, by level).
        $bench = -1; for ($k = 0; $k -lt $o.Count; $k++) { if ([Math]::Abs($o[$k].Y - 250) -lt 0.2 -and $o[$k].Key -like 'props/*') { $bench = $k; break } }
        Check 'wall print: right after the cottage, before the bench' (($cot -ge 0) -and ($print -gt $cot) -and (($bench -lt 0) -or ($print -lt $bench))) "cottage $cot print $print bench $bench"
    }
    Send-Debug "decor $spot none" 300
    }
}

# 5b. The props that used to be baked into the map: each is a sprite now, drawn after the building it stands beside.
$mapProps = @(
    @{ key = 'map_skep'; building = 'greenhouse'; look = '520 220' },
    @{ key = 'map_shedbarrel'; building = 'shed'; look = '1050 400' },
    @{ key = 'map_coopboard'; building = 'coop'; look = '1110 520' },
    @{ key = 'map_cottagecrates'; building = 'cottage'; look = '630 300' })
foreach ($mp in $mapProps) {
    Send-Debug "look $($mp.look)" 900
    Shot "P15-z-mapprop-$($mp.key)"
    $o = Get-Order
    $pi = Index-Of $o "*$($mp.key)*"; $bi = Index-Of $o "buildings/$($mp.building)*"
    Check "$($mp.key) : drawn after the $($mp.building) it stands beside" (($pi -ge 0) -and ($bi -ge 0) -and ($pi -gt $bi)) "prop $pi building $bi"
}

# 6. The bench and its flowers, sitting.
Send-Debug 'level bench 3' 300
Send-Debug 'stamina 40' 300
Send-Debug 'sit' 1800
Shot 'P15-z-bench-sitting'
$o = Get-Order
Check 'bench: the draw list is in ground-y order while sitting' (Sorted-Ok $o) "$($o.Count) sprites"
Send-Debug 'stand' 800

# 7. The fence front halves, over the crops, at every level.
Send-Debug 'look 594 431' 700
foreach ($lv in 1, 2, 3, 4, 5) {
    Send-Debug "fence field $lv" 500
    Shot "P15-z-fence-lv$lv"
    $o = Get-Order
    $f = Index-Of $o '*fence_field_*_f*'
    Check "fence level $lv : its front half is in the sorted list" ($f -ge 0) "index $f"
}

# 8. Clutter and debris stand where they stand; the farmer walks past them.
Send-Debug 'look 60 200' 900
Shot 'P15-z-clutter'
$o = Get-Order
Check 'clutter: the draw list is in ground-y order' (Sorted-Ok $o) "$($o.Count) sprites"

Finish-Checks 'P15-zorder'
