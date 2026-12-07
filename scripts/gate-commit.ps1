# The gate before every commit (SPEC 5.0 rule 4): build Debug, run all tests, and only then commit.
# The message file may contain {TESTS}; it is replaced with "<passed>/<total>".
#   .\scripts\gate-commit.ps1 -MessageFile <path> -Step 3.2 -Notes "..."   build + test + PROGRESS row + commit
#   .\scripts\gate-commit.ps1                                               build + test only
# Files are read and written with System.IO.File (UTF-8, no BOM). Never use Get-Content/Set-Content on repo
# text here: Windows PowerShell 5.1 would re-encode the non-ASCII characters.
param(
    [string]$MessageFile,
    [string]$Step,
    [string]$Notes = '',
    [string]$Status = 'done',
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$utf8 = New-Object System.Text.UTF8Encoding($false)

. "$PSScriptRoot\TestLog.ps1"
Start-TestRun $(if ($Step) { "gate for step $Step" } else { 'build and unit tests' })

if (-not $SkipBuild) {
    Write-TestLog 'SECTION' 'Build'
    $build = & dotnet build Simblossom.sln -c Debug -v q -nologo 2>&1
    if ($LASTEXITCODE -ne 0) {
        $build | Select-String -Pattern 'error' | Select-Object -First 40 | ForEach-Object { Write-Host $_.Line }
        Write-Host 'GATE FAILED: build' -ForegroundColor Red
        Write-TestLog 'FAIL' 'Build'
        Complete-TestRun
        exit 1
    }
    $warn = ($build | Select-String -Pattern '^\s+(\d+) Warning\(s\)' | Select-Object -Last 1)
    Write-Host "Build OK. $($warn.Line.Trim())"
    Write-TestLog 'PASS' 'Build'
}

$passed = 0; $total = 0; $failed = 0
$hasTests = Test-Path (Join-Path $root 'tests\*\*.csproj')
if ($hasTests) {
    Write-TestLog 'SECTION' 'Unit tests'
    $test = & dotnet test Simblossom.sln -c Debug --no-build -nologo 2>&1 | ForEach-Object {
        if ("$_" -match 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+\d+, Total:\s+\d+.*- (\S+)\.dll') {
            Write-TestLog 'UNIT' "$($Matches[2])|$($Matches[1])"
            if ([int]$Matches[1] -eq 0) { Write-TestLog 'PASS' "$($Matches[3]) ($($Matches[2]) tests)" } else { Write-TestLog 'FAIL' "$($Matches[3]) ($($Matches[1]) failed)" }
        } elseif ("$_" -match '^\s+Failed (\S+)') { Write-TestLog 'FAIL' $Matches[1] }
        $_
    }
    $testExit = $LASTEXITCODE
    foreach ($line in $test) {
        if ("$line" -match 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+(\d+), Total:\s+(\d+)') {
            $failed += [int]$Matches[1]; $passed += [int]$Matches[2]; $total += [int]$Matches[4]
        }
    }
    if ($testExit -ne 0 -or $failed -gt 0) {
        $test | Select-String -Pattern '\[FAIL\]|error|Failed ' | Select-Object -First 40 | ForEach-Object { Write-Host $_.Line }
        Write-Host "GATE FAILED: tests ($failed failed, $passed/$total passed)" -ForegroundColor Red
        Complete-TestRun
        exit 1
    }
}
$summary = if ($hasTests) { "$passed/$total" } else { 'not run: no test projects yet' }
Write-Host "Tests: $summary"
Complete-TestRun

if ($Step) {
    # PROGRESS.md: the previous step's "(pending)" becomes its commit hash; this step's row is marked,
    # and its own hash is filled in by the next commit.
    $progress = Join-Path $root 'docs\overnight\PROGRESS.md'
    $text = [System.IO.File]::ReadAllText($progress)
    $head = (& git rev-parse --short HEAD).Trim()
    $text = $text.Replace('(pending)', $head)
    $pattern = '(?m)^\| ' + [regex]::Escape($Step) + ' \| ([^|]*) \|.*$'
    $tests = if ($hasTests) { $summary } else { '-' }
    $row = [regex]::Match($text, $pattern)
    if ($row.Success) {
        $what = $row.Groups[1].Value.Trim()
        $newRow = "| $Step | $what | $Status | (pending) | $tests | $Notes |"
        $text = $text.Substring(0, $row.Index) + $newRow + $text.Substring($row.Index + $row.Length).TrimStart("`r")
        # keep the line ending that followed the old row
        if ($row.Value.EndsWith("`r")) { $text = $text.Substring(0, $row.Index + $newRow.Length) + "`r" + $text.Substring($row.Index + $newRow.Length) }
    } else {
        Write-Host "PROGRESS.md has no row for step $Step" -ForegroundColor Yellow
    }
    [System.IO.File]::WriteAllText($progress, $text, $utf8)
}

if ($MessageFile) {
    $msg = [System.IO.File]::ReadAllText($MessageFile).Replace('{TESTS}', $summary)
    $tmp = Join-Path $env:TEMP "sb-commit-$PID.txt"
    [System.IO.File]::WriteAllText($tmp, $msg, $utf8)
    & git add -A 2>$null
    & git commit -q -F $tmp
    if ($LASTEXITCODE -ne 0) { Write-Host 'Commit failed (nothing to commit?)' -ForegroundColor Yellow }
    Remove-Item $tmp -ErrorAction SilentlyContinue
    & git log --oneline -1
    & git status --short
}
