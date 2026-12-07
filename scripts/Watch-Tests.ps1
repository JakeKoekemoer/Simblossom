# The test window itself (SPEC 23.0): follows .testrun\current.log and shows what is being tested and each outcome.
# It stays open after DONE and shows the next run when one starts. Close it whenever you like.
. "$PSScriptRoot\TestLog.ps1"
$ErrorActionPreference = 'Continue'
if (-not (Test-Path $SbTestDir)) { [void](New-Item -ItemType Directory -Force $SbTestDir) }
[System.IO.File]::WriteAllText($SbTestPid, "$PID")
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
$host.UI.RawUI.WindowTitle = 'SimBlossom tests'

# Put this window on the right of the screen and the emulator on the left. Cosmetic: any failure is ignored.
try {
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -Namespace Sb -Name Win -MemberDefinition @'
[DllImport("kernel32.dll")] public static extern IntPtr GetConsoleWindow();
[DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int height, bool repaint);
'@
    $area = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
    $width = [Math]::Min(760, [int]($area.Width * 0.4))
    [void][Sb.Win]::MoveWindow([Sb.Win]::GetConsoleWindow(), $area.Right - $width, $area.Top, $width, $area.Height, $true)
} catch { }

$offset = 0; $passed = 0; $failed = 0; $unitPassed = 0; $unitFailed = 0
$failures = New-Object System.Collections.Generic.List[string]
$partial = ''

while ($true) {
    $text = ''
    try {
        $stream = New-Object System.IO.FileStream($SbTestLog, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
        try {
            if ($stream.Length -lt $offset) { $offset = 0; $partial = '' }   # a new run emptied the log
            [void]$stream.Seek($offset, [System.IO.SeekOrigin]::Begin)
            $reader = New-Object System.IO.StreamReader($stream, (New-Object System.Text.UTF8Encoding($false)))
            $text = $reader.ReadToEnd()
            $offset = $stream.Length
        } finally { $stream.Dispose() }
    } catch { }

    if ($text) {
        $lines = ($partial + $text) -split "`r`n"
        $partial = $lines[$lines.Count - 1]
        for ($i = 0; $i -lt $lines.Count - 1; $i++) {
            $kind, $body = $lines[$i] -split '\|', 2
            switch ($kind) {
                'BEGIN' {
                    Clear-Host
                    $passed = 0; $failed = 0; $unitPassed = 0; $unitFailed = 0; $failures.Clear()
                    Write-Host "SimBlossom tests: $body" -ForegroundColor Cyan
                    Write-Host ('Started ' + (Get-Date -Format 'HH:mm'))
                }
                'SECTION' { Write-Host ''; Write-Host "== $body ==" -ForegroundColor Cyan }
                'PASS' { $passed++; Write-Host "PASS  $body" -ForegroundColor Green }
                'FAIL' { $failed++; $failures.Add($body); Write-Host "FAIL  $body" -ForegroundColor Red }
                'NOTE' { Write-Host "      $body" -ForegroundColor Gray }
                'UNIT' { $p, $f = $body -split '\|'; $unitPassed += [int]$p; $unitFailed += [int]$f }
                'END' {
                    Write-Host ''
                    Write-Host '================ DONE ================' -ForegroundColor Cyan
                    if ($unitPassed + $unitFailed -gt 0) { Write-Host "Unit tests:  $unitPassed passed, $unitFailed failed" }
                    Write-Host "Checks:      $passed passed, $failed failed"
                    if ($failures.Count -eq 0) { Write-Host 'RESULT: everything passed' -ForegroundColor Green }
                    else {
                        Write-Host "RESULT: $($failures.Count) FAILED:" -ForegroundColor Red
                        foreach ($f in $failures) { Write-Host "  - $f" -ForegroundColor Red }
                    }
                    Write-Host ('Finished ' + (Get-Date -Format 'HH:mm') + '. This window stays open.')
                }
            }
        }
    }
    Start-Sleep -Milliseconds 300
}
