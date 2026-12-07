# One test run, shown live in the test window (SPEC 23.0): build, unit tests, then emulator checks.
#   .\scripts\Invoke-Tests.ps1                              build and unit tests
#   .\scripts\Invoke-Tests.ps1 -Checks P6-shell,P22-playtest   also install the app and run those checks
#   .\scripts\Invoke-Tests.ps1 -Checks all                   every script in scripts\ui\checks
param([string[]]$Checks = @(), [switch]$SkipBuild, [switch]$SkipUnit, [switch]$SkipInstall)
. "$PSScriptRoot\env.ps1"
. "$PSScriptRoot\TestLog.ps1"
Set-Location $SbRepoRoot

if ($Checks.Count -eq 1 -and $Checks[0] -like '*,*') { $Checks = $Checks[0] -split ',' }
if ($Checks -contains 'all') {
    $Checks = Get-ChildItem "$PSScriptRoot\ui\checks\P*.ps1" | Sort-Object { [int]($_.BaseName -replace '^P(\d+).*', '$1') }, Name | ForEach-Object { $_.BaseName }
}

$title = if ($Checks.Count) { 'build, unit tests, ' + ($Checks -join ', ') } else { 'build and unit tests' }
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

    if ($Checks.Count -and $bad -eq 0) {
        if (-not $SkipInstall) {
            Write-TestLog 'SECTION' 'Install on the emulator'
            try { & "$PSScriptRoot\install.ps1"; Write-TestLog 'PASS' 'App installed' }
            catch { $bad++; Write-TestLog 'FAIL' "App install: $_"; Write-Host $_ }
        }
        if ($bad -eq 0) {
            foreach ($check in $Checks) {
                Write-TestLog 'SECTION' $check
                $env:SB_CHECK_FINISHED = Join-Path $SbTestDir "finished-$check"
                Remove-Item $env:SB_CHECK_FINISHED -ErrorAction SilentlyContinue
                & powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\ui\checks\$check.ps1" 2>&1 | ForEach-Object { Write-Host $_ }
                if ($LASTEXITCODE -ne 0) { $bad++ }
                if (-not (Test-Path $env:SB_CHECK_FINISHED)) { $bad++; Write-TestLog 'FAIL' "$check stopped before the end" }
                Remove-Item $env:SB_CHECK_FINISHED -ErrorAction SilentlyContinue
            }
        }
    }
}
finally {
    Complete-TestRun
    $env:SB_TEST_RUN = $null
    $env:SB_CHECK_FINISHED = $null
}
if ($bad) { exit 1 }
exit 0
