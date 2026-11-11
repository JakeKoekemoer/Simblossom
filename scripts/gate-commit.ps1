# The gate before every commit (SPEC Â§5.0 rule 4): build Debug, run all tests, and only then commit.
# The message file may contain {TESTS}; it is replaced with "<passed>/<total>".
#   .\scripts\gate-commit.ps1 -MessageFile <path>      build + test + commit
#   .\scripts\gate-commit.ps1                          build + test only
param(
    [string]$MessageFile,
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not $SkipBuild) {
    $build = & dotnet build Simblossom.sln -c Debug -v q -nologo 2>&1
    if ($LASTEXITCODE -ne 0) {
        $build | Select-String -Pattern 'error' | Select-Object -First 40 | ForEach-Object { Write-Host $_.Line }
        Write-Host 'GATE FAILED: build' -ForegroundColor Red
        exit 1
    }
    $warn = ($build | Select-String -Pattern '^\s+(\d+) Warning\(s\)' | Select-Object -Last 1)
    Write-Host "Build OK. $($warn.Line.Trim())"
}

$passed = 0; $total = 0; $failed = 0
$hasTests = Test-Path (Join-Path $root 'tests\*\*.csproj')
if ($hasTests) {
    $test = & dotnet test Simblossom.sln -c Debug --no-build -nologo 2>&1
    $testExit = $LASTEXITCODE
    foreach ($line in $test) {
        if ("$line" -match 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+(\d+), Total:\s+(\d+)') {
            $failed += [int]$Matches[1]; $passed += [int]$Matches[2]; $total += [int]$Matches[4]
        }
    }
    if ($testExit -ne 0 -or $failed -gt 0) {
        $test | Select-String -Pattern '\[FAIL\]|error|Failed ' | Select-Object -First 40 | ForEach-Object { Write-Host $_.Line }
        Write-Host "GATE FAILED: tests ($failed failed, $passed/$total passed)" -ForegroundColor Red
        exit 1
    }
}
$summary = if ($hasTests) { "$passed/$total" } else { 'not run: no test projects yet' }
Write-Host "Tests: $summary"

if ($MessageFile) {
    $msg = (Get-Content -Raw $MessageFile).Replace('{TESTS}', $summary)
    $tmp = Join-Path $env:TEMP "sb-commit-$PID.txt"
    [System.IO.File]::WriteAllText($tmp, $msg, (New-Object System.Text.UTF8Encoding($false)))
    & git add -A 2>$null
    & git commit -q -F $tmp
    Remove-Item $tmp -ErrorAction SilentlyContinue
    if ($LASTEXITCODE -ne 0) { Write-Host 'Commit failed (nothing to commit?)' -ForegroundColor Yellow }
    & git log --oneline -1
    & git status --short
}
