# Builds the app and installs it on the running emulator, then launches it.
#   .\scripts\install.ps1 [-Configuration Debug|Release] [-NoBuild] [-NoLaunch]
param(
    [ValidateSet('Debug','Release')][string]$Configuration = 'Debug',
    [switch]$NoBuild,
    [switch]$NoLaunch
)
. "$PSScriptRoot\env.ps1"
Set-Location $SbRepoRoot

if (-not $NoBuild) {
    & dotnet build src\Simblossom.App\Simblossom.App.csproj -c $Configuration -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

$apk = Get-ChildItem "src\Simblossom.App\bin\$Configuration\net10.0-android" -Recurse -Filter "$SbAppId-Signed.apk" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $apk) { throw "No signed APK found for $Configuration." }

Write-Host "Installing $($apk.FullName) ($([math]::Round($apk.Length / 1MB, 1)) MB)"
$out = cmd /c "`"$SbAdb`" install -r -t `"$($apk.FullName)`" 2>&1"
$out | ForEach-Object { Write-Host $_ }
if (-not ($out -match 'Success')) {
    # A debug build over a release build (or the reverse) has a different signature: remove and retry once.
    & $SbAdb uninstall $SbAppId | Out-Null
    $out = cmd /c "`"$SbAdb`" install -t `"$($apk.FullName)`" 2>&1"
    $out | ForEach-Object { Write-Host $_ }
    if (-not ($out -match 'Success')) { throw 'Install failed.' }
}

if (-not $NoLaunch) {
    & $SbAdb logcat -c
    & $SbAdb shell am start -n $SbActivity | ForEach-Object { Write-Host $_ }
}