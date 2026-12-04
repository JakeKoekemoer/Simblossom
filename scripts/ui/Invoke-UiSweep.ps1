# The UI sweep: for each control in tests/ui/controls.json -> set up state with DEBUG commands -> tap ->
# assert the expected screen / panel / control -> save a screenshot.
#   .\scripts\ui\Invoke-UiSweep.ps1 [-Screen Farm] [-Id farm.hud.map] [-Row 24] [-NoScreenshots] [-NoReset]
# Before the first control the sweep restarts the app and builds one test farm (Debug build only): chapter 3, 9000 coins.
# Entries:
#   expect.screen / panel / control / prefix / toast   -> must appear after the tap
#   expect.stay                                        -> the screen (or panel) is still showing after the tap
#   expect.closed                                      -> the panel is gone after the tap
#   expect.coveredBy                                   -> a phase check script drives this control (state the sweep cannot cheaply build);
#                                                         the row passes when that script's results file has no failures
#   expect.hidden                                      -> intentionally not in the app (recorded, not tapped)
# Writes docs/overnight/ui-sweep-results.json and prints a summary. Exit code 0 when nothing failed.
param([string]$Screen, [string]$Id, [string]$Row, [switch]$NoScreenshots, [switch]$NoReset, [switch]$Merge, [string]$Prefix = 'sweep')
. "$PSScriptRoot\..\env.ps1"
. "$PSScriptRoot\checks\Common.ps1"

$controlsPath = Join-Path $SbRepoRoot 'tests\ui\controls.json'
if (-not (Test-Path $controlsPath)) { throw "Missing $controlsPath" }
$spec = Get-Content -Raw -Encoding utf8 $controlsPath | ConvertFrom-Json
$items = @($spec.controls)
if ($Screen) { $items = @($items | Where-Object { $_.screen -eq $Screen }) }
if ($Id) { $items = @($items | Where-Object { $_.id -eq $Id }) }
if ($Row) { $wanted = $Row -split ','; $items = @($items | Where-Object { $wanted -contains $_.row }) }  # -Row 9,10,34
# Entries that change the whole session (Save and quit, Continue, a second New farm) run last.
$items = @($items | Sort-Object { [int]$_.order }, { [array]::IndexOf(@($spec.controls), $_) })

function Wait-For([scriptblock]$Test, [int]$TimeoutMs = 4000) {
    $deadline = (Get-Date).AddMilliseconds($TimeoutMs)
    do {
        $map = & "$PSScriptRoot\Get-UiMap.ps1"
        if (& $Test $map) { return $map }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)
    return $null
}

function Tap-Control($c) {
    $x = [Math]::Min(2390, [Math]::Max(10, $c.X + [int]($c.W / 2)))
    $y = [Math]::Min(1070, [Math]::Max(10, $c.Y + [int]($c.H / 2)))
    & $SbAdb shell input tap $x $y
}

function Phase-Failures([string]$script) {
    $phase = [regex]::Match($script, 'checks/(P\d+)').Groups[1].Value
    $file = Join-Path $SbRepoRoot "docs\overnight\ui-checks-$phase.json"
    if (-not (Test-Path $file)) { return "no results file for $phase" }
    $all = @(Get-Content -Raw $file | ConvertFrom-Json)
    $bad = @($all | Where-Object { $_.status -ne 'pass' })
    if ($bad.Count -gt 0) { return "$($bad.Count) failing checks in $phase" }
    return $null
}

if (-not $NoReset -and @($items | Where-Object { -not $_.expect.coveredBy -and -not $_.expect.hidden }).Count -gt 0) {
    Restart-App
    Send-Debug 'deleteslots' 1500
    Send-Debug 'newfarm 2026 1' 5000
    Send-Debug 'chapter 3' 1000
    Send-Debug 'coins 9000' 300
    Send-Debug 'closepanels' 300
}

$results = New-Object System.Collections.Generic.List[object]
foreach ($item in $items) {
    $r = [ordered]@{ row = $item.row; id = $item.id; screen = $item.screen; control = $item.control; status = 'fail'; detail = ''; screenshot = '' }
    $expect = $item.expect

    if ($expect.hidden) { $r.status = 'hidden'; $r.detail = $expect.hidden; $results.Add([pscustomobject]$r); Write-Host ("HIDE  {0}  {1}" -f $item.row, $item.control); continue }
    if ($expect.coveredBy) {
        $bad = Phase-Failures $expect.coveredBy
        if ($bad) { $r.detail = "$($expect.coveredBy): $bad" } else { $r.status = 'covered'; $r.detail = $expect.coveredBy }
        $results.Add([pscustomobject]$r)
        Write-Host ("{0}  {1}  {2}  {3}" -f $(if ($bad) { 'FAIL' } else { 'COVR' }), $item.row, $item.control, $r.detail)
        continue
    }

    try {
        Send-Debug 'setting tips off' 200   # a row that switches tips on must not leave cards in front of the next one
        foreach ($cmd in @($item.setup)) {
            if (-not $cmd) { continue }
            if ($cmd -eq 'swipe:up') {
                & $SbAdb shell input swipe 1200 950 1200 200 300
                Start-Sleep -Milliseconds 500
                & $SbAdb shell input swipe 1200 950 1200 200 300
                Start-Sleep -Milliseconds 700
                Send-Debug 'probe' 500
            }
            elseif ($cmd -like 'tap:*') {
                $m = Wait-For { param($m) $m.Controls.ContainsKey($cmd.Substring(4)) } 3000
                if (-not $m) { $r.detail = "set-up control $($cmd.Substring(4)) not found"; throw 'x' }
                & $SbAdb logcat -c
                Tap-Control $m.Controls[$cmd.Substring(4)]
                Start-Sleep -Milliseconds 900
                Send-Debug 'probe' 500
            }
            else { Send-Debug $cmd 700 }
        }
        Send-Debug 'probe' 600
        $ready = Wait-For { param($m) $m.Controls.ContainsKey($item.id) }
        if (-not $ready) { $r.detail = "control not found on screen '$((& "$PSScriptRoot\Get-UiMap.ps1").Screen)'"; throw 'x' }

        & $SbAdb logcat -c
        Tap-Control $ready.Controls[$item.id]

        $ok = $null
        # The app reports a screen only when it changes, so ask for a fresh report before reading it.
        if (-not $expect.screen -and -not $expect.toast) { Start-Sleep -Milliseconds 700; Send-Debug 'probe' 500 }
        if ($expect.screen) { $ok = Wait-For { param($m) $m.Screen -eq $expect.screen -and $m.Panels.Count -eq 0 } 5000 }
        elseif ($expect.panel) { $ok = Wait-For { param($m) $m.Panels -contains $expect.panel } }
        elseif ($expect.control) { $ok = Wait-For { param($m) $m.Controls.ContainsKey($expect.control) } }
        elseif ($expect.prefix) { $ok = Wait-For { param($m) @($m.Controls.Keys | Where-Object { $_ -like "$($expect.prefix)*" }).Count -gt 0 } }
        elseif ($expect.toast) {
            $ok = Wait-For { param($m) @($m.Toasts | Where-Object { $_ -like "*$($expect.toast)*" }).Count -gt 0 } 3000
            if (-not $ok) {   # a refused tap only shows a toast, so trying once more is safe
                & $SbAdb logcat -c
                Tap-Control $ready.Controls[$item.id]
                $ok = Wait-For { param($m) @($m.Toasts | Where-Object { $_ -like "*$($expect.toast)*" }).Count -gt 0 } 3000
            }
        }
        elseif ($expect.closed) {
            Start-Sleep -Milliseconds 600
            Send-Debug 'probe' 600
            $ok = Wait-For { param($m) -not ($m.Panels -contains $expect.closed) } 2000
        }
        elseif ($expect.stay) {
            Start-Sleep -Milliseconds 700
            Send-Debug 'probe' 700
            $ok = Wait-For { param($m) ($m.Screen -eq $expect.stay) -or ($m.Panels -contains $expect.stay) } 2500
        }
        elseif ($expect.log) {
            Start-Sleep -Milliseconds 800
            $ok = (& $SbAdb logcat -d -v raw -s SBUI:V Simblossom:V) -match [regex]::Escape($expect.log)
        }
        else { Start-Sleep -Milliseconds 500; $ok = $true }

        if ($ok) { $r.status = 'pass' } else { $r.detail = "expected $($expect | ConvertTo-Json -Compress); got screen '$((& "$PSScriptRoot\Get-UiMap.ps1").Screen)' panels '$(((& "$PSScriptRoot\Get-UiMap.ps1").Panels) -join ',')'" }
    }
    catch { if (-not $r.detail) { $r.detail = "$_" } }

    if (-not $NoScreenshots) {
        $name = "$Prefix-$($item.row)-$($item.id -replace '[^A-Za-z0-9_.-]', '_')"
        try { & "$PSScriptRoot\Screenshot.ps1" -Name $name | Out-Null; $r.screenshot = "docs/overnight/screens/$name.png" } catch { }
    }
    Write-Host ("{0}  {1}  {2}  {3}" -f $(if ($r.status -eq 'pass') { 'PASS' } else { 'FAIL' }), $item.row, $item.id, $r.detail)
    $results.Add([pscustomobject]$r)
}

$out = Join-Path $SbRepoRoot 'docs\overnight\ui-sweep-results.json'
if (-not $Screen -and -not $Id -and -not $Row) {
    [System.IO.File]::WriteAllText($out, ($results | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))
}
elseif ($Merge -and (Test-Path $out)) {
    # A partial re-run replaces just its own rows in the saved results (same order as controls.json).
    $old = @((Get-Content -Raw -Encoding utf8 $out | ConvertFrom-Json) | ForEach-Object { $_ })
    $merged = foreach ($o in $old) { $new = $results | Where-Object { $_.row -eq $o.row } | Select-Object -First 1; if ($new) { $new } else { $o } }
    # Rows the saved results do not have yet (new controls) go on the end.
    $fresh = @($results | Where-Object { $r = $_.row; -not ($old | Where-Object { $_.row -eq $r }) })
    [System.IO.File]::WriteAllText($out, (@($merged) + $fresh | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))
}
$pass = @($results | Where-Object { $_.status -eq 'pass' }).Count
$cov = @($results | Where-Object { $_.status -eq 'covered' }).Count
$hid = @($results | Where-Object { $_.status -eq 'hidden' }).Count
$fail = @($results | Where-Object { $_.status -eq 'fail' }).Count
Write-Host "UI sweep: $($results.Count) rows: $pass tapped and passed, $cov covered by phase checks, $hid hidden by design, $fail failed. Results: $out"
if ($fail -gt 0) { exit 1 }
