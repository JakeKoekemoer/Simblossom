# Turns docs/overnight/ui-sweep-results.json into the Appendix F section F6 table (docs/spec/F-morning-checklist.md).
#   .\scripts\ui\New-SweepReport.ps1
. "$PSScriptRoot\..\env.ps1"
$parsed = Get-Content -Raw -Encoding utf8 (Join-Path $SbRepoRoot 'docs\overnight\ui-sweep-results.json') | ConvertFrom-Json
$results = @($parsed | ForEach-Object { $_ })   # Windows PowerShell 5.1 hands a JSON array over as one object
function Count-Of([string]$s) { @($results | Where-Object { $_.status -eq $s }).Count }
$t = [string][char]96   # a backtick, for Markdown code spans
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('## F6. Verified by Claude Code on the emulator')
$lines.Add('')
$lines.Add(('Debug build on {0}emulator-5554{0} (Pixel 7, API 36), run with {0}scripts/ui/Invoke-UiSweep.ps1{0} over {0}tests/ui/controls.json{0}. {1} rows: every control of Appendix D4 (148) plus the D2 and D3 additions ({2}).' -f $t, $results.Count, ($results.Count - 148)))
$lines.Add('')
$lines.Add(('- **tapped:** {1} rows. The sweep set up the state with debug commands, tapped the control by its automation id and checked the screen, panel or control that should result. Screenshot in {0}docs/overnight/screens/sweep-<row>-<id>.png{0}.' -f $t, (Count-Of 'pass')))
$lines.Add(('- **covered:** {1} rows. These need a state the sweep cannot cheaply build (a planted crop, a market run, a delivery, the finale), so the phase check script named in the table drives them; the sweep passes the row only if that script''s results file ({0}docs/overnight/ui-checks-P*.json{0}) has no failures. Their screenshots are {0}docs/overnight/screens/P*-*.png{0}.' -f $t, (Count-Of 'covered')))
$lines.Add(('- **hidden:** {0} row. Settings, Language: English only by decision (Appendix A row 22), so the row is not in the app.' -f (Count-Of 'hidden')))
$lines.Add(('- **failed:** {0} rows.' -f (Count-Of 'fail')))
$lines.Add('')
$lines.Add('| Row | Screen | Control | Result | Evidence |')
$lines.Add('|---|---|---|---|---|')
foreach ($r in $results) {
    $result = switch ($r.status) { 'pass' { 'pass (tapped)' } 'covered' { 'pass (covered)' } 'hidden' { 'hidden by design' } default { 'FAIL' } }
    $evidence = if ($r.screenshot) { $t + $r.screenshot + $t } elseif ($r.status -eq 'covered') { $t + $r.detail + $t } else { $r.detail }
    $control = ($r.control -replace '\|', '/')
    $lines.Add(('| {0} | {1} | {2} | {3} | {4} |' -f $r.row, $r.screen, $control, $result, $evidence))
}
$lines -join "`n"
