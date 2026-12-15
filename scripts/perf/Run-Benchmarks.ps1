# Times the game's own code on this PC with BenchmarkDotNet (sound, nights, saves). It says which code is expensive and
# whether it makes garbage; it does not say how fast a phone is (use the end-to-end suite for that: python3 scripts/e2e/run_e2e.py --build profile, see docs/testing/E2E.md).
#   .\scripts\perf\Run-Benchmarks.ps1                      everything (several minutes)
#   .\scripts\perf\Run-Benchmarks.ps1 -Filter *Audio*      only the sound
#   .\scripts\perf\Run-Benchmarks.ps1 -Quick               rough numbers in a fraction of the time
# Reports go to artifacts\benchmarks\results (HTML, Markdown and CSV).
param([string]$Filter = '*', [switch]$Quick)
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$arguments = @('--filter', $Filter)
if ($Quick) { $arguments += @('--job', 'short') }
& dotnet run --project (Join-Path $root 'tools\Simblossom.Benchmarks') -c Release -- @arguments
Write-Host "Reports: $(Join-Path $root 'artifacts\benchmarks\results')"
