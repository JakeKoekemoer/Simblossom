# The test window (SPEC 23.0). Test scripts write what they are doing to a log; Watch-Tests.ps1 shows it in its
# own console beside the emulator. Dot-source this:  . "$PSScriptRoot\TestLog.ps1"
$global:SbTestDir = Join-Path (Split-Path -Parent $PSScriptRoot) '.testrun'
$global:SbTestLog = Join-Path $SbTestDir 'current.log'
$global:SbTestPid = Join-Path $SbTestDir 'window.pid'

# One record per line: KIND|text. Retries, because the window may be reading the file at the same moment.
function Write-TestLog([string]$Kind, [string]$Text = '') {
    if (-not (Test-Path $SbTestDir)) { [void](New-Item -ItemType Directory -Force $SbTestDir) }
    $line = "$Kind|" + ($Text -replace '[\r\n]+', ' ') + "`r`n"
    for ($i = 0; $i -lt 20; $i++) {
        try { [System.IO.File]::AppendAllText($SbTestLog, $line, (New-Object System.Text.UTF8Encoding($false))); return }
        catch { Start-Sleep -Milliseconds 50 }
    }
}

function Test-WindowOpen {
    if (-not (Test-Path $SbTestPid)) { return $false }
    $id = 0
    if (-not [int]::TryParse(([System.IO.File]::ReadAllText($SbTestPid)).Trim(), [ref]$id)) { return $false }
    $p = Get-Process -Id $id -ErrorAction SilentlyContinue
    return [bool]($p -and $p.ProcessName -like 'powershell*')
}

# Starts a new run: a fresh log, the window if it is not open yet, and the emulator unless -NoEmulator.
# The window only reads the log, so nothing here ever waits for input.
function Start-TestRun([string]$Title, [switch]$NoEmulator) {
    if (-not (Test-Path $SbTestDir)) { [void](New-Item -ItemType Directory -Force $SbTestDir) }
    for ($i = 0; $i -lt 20; $i++) {
        try { [System.IO.File]::WriteAllText($SbTestLog, ''); break } catch { Start-Sleep -Milliseconds 50 }
    }
    Write-TestLog 'BEGIN' $Title
    if (-not (Test-WindowOpen)) {
        $watch = Join-Path $PSScriptRoot 'Watch-Tests.ps1'
        # conhost gives a classic console window that can be placed next to the emulator.
        Start-Process -FilePath 'conhost.exe' -ArgumentList "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$watch`"" -WindowStyle Normal
    }
    if (-not $NoEmulator) {
        Write-TestLog 'SECTION' 'Emulator'
        & (Join-Path $PSScriptRoot 'ui\Start-Emulator.ps1') *> $null
        if ($?) { Write-TestLog 'PASS' 'Emulator is running' } else { Write-TestLog 'FAIL' 'Emulator did not start' }
    }
}

function Complete-TestRun { Write-TestLog 'END' }
