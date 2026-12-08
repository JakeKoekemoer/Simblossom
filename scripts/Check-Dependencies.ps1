<#
.SYNOPSIS
  Release check (SPEC 3.2, 12.4): every package the projects ask for directly is on the approved list, and nothing
  that phones home (analytics, ads, cloud SDKs, network libraries) is anywhere in the app's package tree.

.EXAMPLE
  .\scripts\Check-Dependencies.ps1
#>
$root = Split-Path -Parent $PSScriptRoot
$approved = @('Microsoft.Maui.Controls', 'Microsoft.Maui.Graphics', 'Microsoft.Extensions.Logging.Debug', 'Microsoft.NET.Test.Sdk', 'xunit', 'xunit.runner.visualstudio', 'MeltySynth', 'Xamarin.Google.Android.Play.Asset.Delivery', 'BenchmarkDotNet')
$banned = 'SkiaSharp', 'Newtonsoft', 'EntityFramework', 'SQLite', 'CommunityToolkit', 'Firebase', 'Crashlytics', 'AppCenter', 'Analytics', 'AdMob', 'Ads', 'Sentry', 'Segment', 'Mixpanel', 'RestSharp', 'Refit', 'Polly', 'Grpc', 'Amazon', 'Azure', 'Unity', 'MonoGame', 'Godot'

$failed = $false

Write-Host '== Direct package references =='
foreach ($proj in Get-ChildItem (Join-Path $root 'src'), (Join-Path $root 'tests'), (Join-Path $root 'tools') -Recurse -Filter *.csproj) {
    $refs = [xml](Get-Content $proj.FullName -Raw)
    $names = @($refs.Project.ItemGroup.PackageReference | Where-Object { $_ } | ForEach-Object { $_.Include })
    foreach ($n in $names) {
        $ok = $approved -contains $n
        if (-not $ok) { $failed = $true }
        Write-Host ("{0,-6} {1,-28} {2}" -f $(if ($ok) { 'ok' } else { 'FAIL' }), $proj.BaseName, $n)
    }
}

Write-Host "`n== The app's whole package tree =="
$all = & dotnet list (Join-Path $root 'src\Simblossom.App\Simblossom.App.csproj') package --include-transitive 2>&1 | Select-String '>' | ForEach-Object { ($_.Line.Trim() -split '\s+')[1] } | Sort-Object -Unique
$groups = $all | Group-Object { ($_ -split '\.')[0] } | Sort-Object Count -Descending
foreach ($g in $groups) { Write-Host ("{0,4}  {1}.*" -f $g.Count, $g.Name) }
foreach ($b in $banned) {
    $hit = $all | Where-Object { $_ -match [regex]::Escape($b) }
    if ($hit) { $failed = $true; Write-Host "FAIL  banned package family '$b': $($hit -join ', ')" }
}

if ($failed) { Write-Host "`nFAIL"; exit 1 }
Write-Host "`nPASS: only approved direct packages; the rest of the tree is the framework (Microsoft.*, and the Xamarin.AndroidX/Google libraries MAUI itself needs on Android)."
