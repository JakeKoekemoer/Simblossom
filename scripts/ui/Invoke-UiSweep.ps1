# The UI sweep: for each control in tests/ui/controls.json -> set up state with DEBUG commands -> tap ->
# assert the expected screen= or toast= line -> save a screenshot.
#   .\scripts\ui\Invoke-UiSweep.ps1 [-Screen farm] [-Id farm.hud.map] [-NoScreenshots]
# Writes docs/overnight/ui-sweep-results.json and prints a summary. Exit code 0 when nothing failed.
param([string]$Screen, [string]$Id, [switch]$NoScreenshots, [string]$Prefix = 'sweep')
. "$PSScriptRoot\..\env.ps1"

$controlsPath = Join-Path $SbRepoRoot 'tests\ui\controls.json'
if (-not (Test-Path $controlsPath)) { throw "Missing $controlsPath" }
$spec = Get-Content -Raw $controlsPath | ConvertFrom-Json
$items = @($spec.controls)
if ($Screen) { $items = @($items | Where-Object { $_.screen -eq $Screen }) }
if ($Id) { $items = @($items | Where-Object { $_.id -eq $Id }) }

function Wait-For([scriptblock]$Test, [int]$TimeoutMs = 4000) {
    $deadline = (Get-Date).AddMilliseconds($TimeoutMs)
    do {
        $map = & "$PSScriptRoot\Get-UiMap.ps1"
        if (& $Test $map) { return $map }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)
    return $null
}

$results = New-Object System.Collections.Generic.List[object]
foreach ($item in $items) {
    $r = [ordered]@{ id = $item.id; screen = $item.screen; status = 'fail'; detail = ''; screenshot = '' }
    try {
        & $SbAdb logcat -c
        foreach ($cmd in @($item.setup)) { if ($cmd) { & "$PSScriptRoot\Send-Debug.ps1" $cmd } }

        $ready = Wait-For { param($m) $m.Controls.ContainsKey($item.id) }
        if (-not $ready) { $r.detail = "control not found on screen '$((& "$PSScriptRoot\Get-UiMap.ps1").Screen)'"; throw 'x' }

        & $SbAdb logcat -c
        $c = $ready.Controls[$item.id]
        & $SbAdb shell input tap ($c.X + [int]($c.W / 2)) ($c.Y + [int]($c.H / 2))

        $expect = $item.expect
        $ok = $null
        if ($expect.screen) { $ok = Wait-For { param($m) $m.Screen -eq $expect.screen } }
        elseif ($expect.panel) { $ok = Wait-For { param($m) $m.Panels -contains $expect.panel } }
        elseif ($expect.toast) { $ok = Wait-For { param($m) @($m.Toasts | Where-Object { $_ -like "*$($expect.toast)*" }).Count -gt 0 } }
        elseif ($expect.control) { $ok = Wait-For { param($m) $m.Controls.ContainsKey($expect.control) } }
        elseif ($expect.log) {
            Start-Sleep -Milliseconds 800
            $ok = (& $SbAdb logcat -d -v raw -s SBUI:V Simblossom:V) -match [regex]::Escape($expect.log)
        }
        else { Start-Sleep -Milliseconds 500; $ok = $true }

        if ($ok) { $r.status = 'pass' } else { $r.detail = "expected $($expect | ConvertTo-Json -Compress)" }
    }
    catch { if (-not $r.detail) { $r.detail = "$_" } }

    if (-not $NoScreenshots) {
        $name = "$Prefix-$($item.id -replace '[^A-Za-z0-9_.-]', '_')"
        try { & "$PSScriptRoot\Screenshot.ps1" -Name $name | Out-Null; $r.screenshot = "docs/overnight/screens/$name.png" } catch { }
    }
    $mark = if ($r.status -eq 'pass') { 'PASS' } else { 'FAIL' }
    Write-Host ("{0}  {1}  {2}" -f $mark, $item.id, $r.detail)
    $results.Add([pscustomobject]$r)
}

$out = Join-Path $SbRepoRoot 'docs\overnight\ui-sweep-results.json'
$results | ConvertTo-Json -Depth 5 | Set-Content -Path $out -Encoding utf8
$pass = @($results | Where-Object { $_.status -eq 'pass' }).Count
Write-Host "UI sweep: $pass / $($results.Count) passed. Results: $out"
if ($pass -ne $results.Count) { exit 1 }