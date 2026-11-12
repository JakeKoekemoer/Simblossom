# Measures the farm screen while the farmer walks, at each of the five zoom steps: frame times from
# `dumpsys gfxinfo` and memory from `dumpsys meminfo` (Debug build on the emulator: slower than Release).
#   .\scripts\ui\Measure-Performance.ps1 [-Seconds 12]
param([int]$Seconds = 12)
. "$PSScriptRoot\..\env.ps1"
. "$PSScriptRoot\checks\Common.ps1"

function Parse-Gfx([string[]]$lines) {
    $get = {
        param($pattern)
        $m = $lines | Select-String -Pattern $pattern | Select-Object -First 1
        if ($m) { [regex]::Match($m.Line, ':\s*([\d.]+)').Groups[1].Value } else { '' }
    }
    $jank = ($lines | Select-String -Pattern 'Janky frames:' | Select-Object -First 1)
    [pscustomobject]@{
        frames = & $get 'Total frames rendered'
        jankyPercent = if ($jank) { [regex]::Match($jank.Line, '\(([\d.]+)%\)').Groups[1].Value } else { '' }
        p50 = & $get '50th percentile'
        p90 = & $get '90th percentile'
        p95 = & $get '95th percentile'
        p99 = & $get '99th percentile'
    }
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'coins 9999' 300

$rows = @()
foreach ($step in 1..5) {
    Send-Debug "zoom $step" 800
    Send-Debug 'teleport building:cottage' 800
    Send-Debug 'probe' 500
    & $SbAdb shell dumpsys gfxinfo $SbAppId reset | Out-Null
    $end = (Get-Date).AddSeconds($Seconds)
    $targets = 'building:shed', 'building:cottage', 'plot:A1', 'building:coop', 'plot:D4'
    $i = 0
    while ((Get-Date) -lt $end) {
        Send-Debug "walk $($targets[$i % $targets.Count])" 600
        Start-Sleep -Seconds 3
        $i++
    }
    $gfx = Parse-Gfx (& $SbAdb shell dumpsys gfxinfo $SbAppId)
    $mem = & $SbAdb shell dumpsys meminfo $SbAppId
    $pss = [regex]::Match(($mem | Select-String 'TOTAL PSS:' | Select-Object -First 1).Line, 'TOTAL PSS:\s+(\d+)').Groups[1].Value
    if (-not $pss) { $pss = [regex]::Match(($mem | Select-String '^\s+TOTAL\s+\d+' | Select-Object -First 1).Line, 'TOTAL\s+(\d+)').Groups[1].Value }
    $row = [pscustomobject]@{ step = $step; zoom = (0.5, 0.65, 0.8, 1.0, 1.25)[$step - 1]; frames = $gfx.frames; jankyPercent = $gfx.jankyPercent; p50 = $gfx.p50; p90 = $gfx.p90; p95 = $gfx.p95; p99 = $gfx.p99; pssMB = [math]::Round(([int]$pss) / 1024, 0) }
    $rows += $row
    Write-Host ("step {0} zoom {1}: {2} frames, janky {3}%, p50 {4} ms, p90 {5} ms, p95 {6} ms, p99 {7} ms, PSS {8} MB" -f $row.step, $row.zoom, $row.frames, $row.jankyPercent, $row.p50, $row.p90, $row.p95, $row.p99, $row.pssMB)
}

$out = Join-Path $SbRepoRoot 'docs\overnight\perf-P12.json'
[System.IO.File]::WriteAllText($out, ($rows | ConvertTo-Json), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Saved $out"
