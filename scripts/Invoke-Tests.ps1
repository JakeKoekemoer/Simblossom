# One test run, shown live in the test window (SPEC 23.0): build, unit tests, then (optionally) the end-to-end suite on an emulator.
#   .\scripts\Invoke-Tests.ps1                                   build and unit tests
#   .\scripts\Invoke-Tests.ps1 -E2E                              also run the end-to-end suite (docs/testing/E2E.md) with its defaults
#   .\scripts\Invoke-Tests.ps1 -E2E -E2EArgs '--device','high','--suites','boot,newfarm'   pass options through to run_e2e.py
param([switch]$E2E, [string[]]$E2EArgs = @(), [switch]$SkipBuild, [switch]$SkipUnit)
. "$PSScriptRoot\env.ps1"
. "$PSScriptRoot\TestLog.ps1"
Set-Location $SbRepoRoot

$title = if ($E2E) { 'build, unit tests, end-to-end suite' } else { 'build and unit tests' }
$bad = 0
$env:SB_TEST_RUN = '1'
try {
    Start-TestRun $title

    if (-not $SkipBuild) {
        Write-TestLog 'SECTION' 'Build'
        Write-TestLog 'NOTE' 'dotnet build Simblossom.sln (a few minutes)'
        $build = & dotnet build Simblossom.sln -c Debug -v q -nologo 2>&1
        if ($LASTEXITCODE -eq 0) { Write-TestLog 'PASS' 'Build' }
        else {
            $bad++
            Write-TestLog 'FAIL' 'Build'
            $build | Select-String -Pattern 'error' | Select-Object -First 10 | ForEach-Object { Write-TestLog 'NOTE' $_.Line; Write-Host $_.Line }
        }
    }

    if (-not $SkipUnit -and $bad -eq 0) {
        Write-TestLog 'SECTION' 'Unit tests'
        & dotnet test Simblossom.sln -c Debug --no-build -nologo 2>&1 | ForEach-Object {
            $line = "$_"
            if ($line -match 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+\d+, Total:\s+\d+.*- (\S+)\.dll') {
                $f = [int]$Matches[1]; $p = [int]$Matches[2]; $name = $Matches[3]
                Write-TestLog 'UNIT' "$p|$f"
                if ($f -eq 0) { Write-TestLog 'PASS' "$name ($p tests)" } else { $script:bad++; Write-TestLog 'FAIL' "$name ($f of $($p + $f) tests)" }
                Write-Host $line
            } elseif ($line -match '^\s+Failed (\S+)') {
                Write-TestLog 'FAIL' $Matches[1]
                Write-Host $line
            }
        }
        if ($LASTEXITCODE -ne 0 -and $bad -eq 0) { $bad++; Write-TestLog 'FAIL' 'dotnet test stopped with an error' }
    }

    if ($E2E -and $bad -eq 0) {
        Write-TestLog 'SECTION' 'End-to-end suite (scripts/e2e/run_e2e.py)'
        $py = if (Get-Command python3 -ErrorAction SilentlyContinue) { 'python3' } elseif (Get-Command py -ErrorAction SilentlyContinue) { 'py' } else { 'python' }
        & $py -I (Join-Path $PSScriptRoot 'e2e\run_e2e.py') @E2EArgs 2>&1 | ForEach-Object {
            $line = "$_"
            if ($line -match '^(PASS|FAIL|SOFTLOCK)\s+(.*)$') { Write-TestLog ($(if ($Matches[1] -eq 'PASS') { 'PASS' } else { 'FAIL' })) $Matches[2] }
            Write-Host $line
        }
        if ($LASTEXITCODE -ne 0) { $bad++; Write-TestLog 'FAIL' 'The end-to-end suite reported failures (see artifacts/e2e/<run-id>/)' }
    }
}
finally {
    Complete-TestRun
    $env:SB_TEST_RUN = $null
}
if ($bad) { exit 1 }
exit 0
