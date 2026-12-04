# Makes the level 1 field border (the wild hedgerow) visually smaller, as the owner asked on 13 Nov.
# The hedge art is the design's own: rows of bushes, each bush a cluster of circles (five outlined dark puffs, six light puffs
# and sometimes two flowers). This does not redraw it: every bush is scaled about its own centre, so the hedge stays on the
# field's edge, keeps its colours, outline weight and flowers, and simply stands lower and thinner. The view box is unchanged,
# so the layout data still fits.
#   .\scripts\art\Shrink-Hedge.ps1 [-Scale 0.62]
# It skips a file whose bushes are already small (largest puff under 8.5), so it is safe to run twice.
param([double]$Scale = 0.62)
$ErrorActionPreference = 'Stop'
$inv = [Globalization.CultureInfo]::InvariantCulture
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$files = Get-ChildItem (Join-Path $root 'assets\farm\fences') -Filter 'fence_*_1_?.svg'
$utf8 = New-Object Text.UTF8Encoding($false)
$circle = [regex]'<circle cx="(?<x>-?[\d.]+)" cy="(?<y>-?[\d.]+)" r="(?<r>[\d.]+)"(?<rest>[^>]*)>'

foreach ($file in $files) {
    $text = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8)
    $found = $circle.Matches($text)
    if ($found.Count -eq 0) { Write-Host "skip  $($file.Name) (no circles)"; continue }
    # The design's bushes have puffs of radius 9 to 11. If the largest is already under 8.5 this file has been done.
    $largest = ($found | ForEach-Object { [double]::Parse($_.Groups['r'].Value, $inv) } | Measure-Object -Maximum).Maximum
    if ($largest -lt 8.5) { Write-Host "skip  $($file.Name) (already done)"; continue }

    # Group the circles into bushes: a bush starts at an outlined circle that follows one without an outline.
    $bushes = New-Object System.Collections.Generic.List[object]
    $current = $null
    $previousOutlined = $false
    foreach ($m in $found) {
        $outlined = -not $m.Groups['rest'].Value.Contains('stroke="none"')
        if ($null -eq $current -or ($outlined -and -not $previousOutlined)) {
            $current = New-Object System.Collections.Generic.List[object]
            $bushes.Add($current)
        }
        $current.Add($m)
        $previousOutlined = $outlined
    }

    # The centre of each bush is the middle of its outlined puffs.
    $centres = @{}
    foreach ($bush in $bushes) {
        $sx = 0.0; $sy = 0.0; $n = 0
        foreach ($m in $bush) {
            if ($m.Groups['rest'].Value.Contains('stroke="none"')) { continue }
            $sx += [double]::Parse($m.Groups['x'].Value, $inv); $sy += [double]::Parse($m.Groups['y'].Value, $inv); $n++
        }
        if ($n -eq 0) { foreach ($m in $bush) { $sx += [double]::Parse($m.Groups['x'].Value, $inv); $sy += [double]::Parse($m.Groups['y'].Value, $inv); $n++ } }
        foreach ($m in $bush) { $centres[$m.Index] = @(($sx / $n), ($sy / $n)) }
    }

    $new = $circle.Replace($text, {
        param($m)
        $c = $centres[$m.Index]
        $x = $c[0] + ([double]::Parse($m.Groups['x'].Value, $inv) - $c[0]) * $Scale
        $y = $c[1] + ([double]::Parse($m.Groups['y'].Value, $inv) - $c[1]) * $Scale
        $r = [double]::Parse($m.Groups['r'].Value, $inv) * $Scale
        '<circle cx="{0}" cy="{1}" r="{2}"{3}>' -f $x.ToString('0.0', $inv), $y.ToString('0.0', $inv), $r.ToString('0.0', $inv), $m.Groups['rest'].Value
    })
    [IO.File]::WriteAllText($file.FullName, $new, $utf8)
    Write-Host ("done  {0}: {1} bushes, {2} circles" -f $file.Name, $bushes.Count, $found.Count)
}
