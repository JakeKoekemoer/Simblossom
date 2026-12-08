# Installs the game on the running emulator the way Google Play would: as an app bundle whose art and SoundFont are a
# fast-follow asset pack. bundletool's local testing stands in for Play, so the game asks for the pack on first launch
# and shows its download screen. It cannot test Play's real download, network failures or waiting for Wi-Fi.
#   .\scripts\ui\Install-Bundle.ps1 [-Configuration Debug|Release] [-NoBuild] [-NoLaunch]
# The app is uninstalled first (asset packs cannot be updated this way), which removes the emulator's saved farms.
param(
    [ValidateSet('Debug','Release')][string]$Configuration = 'Debug',
    [switch]$NoBuild,
    [switch]$NoLaunch
)
. "$PSScriptRoot\..\env.ps1"
Set-Location $SbRepoRoot

if (-not $NoBuild) {
    & dotnet build src\Simblossom.App\Simblossom.App.csproj -c $Configuration -p:AndroidPackageFormat=aab -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

$aab = Get-ChildItem "src\Simblossom.App\bin\$Configuration\net10.0-android" -Recurse -Filter "$SbAppId-Signed.aab" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $aab) { throw "No bundle found under bin\$Configuration." }

# bundletool comes with the .NET Android SDK.
$bundletool = Get-ChildItem "$env:ProgramFiles\dotnet\packs\Microsoft.Android.Sdk.Windows\*\tools\bundletool.jar" |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $bundletool) { throw 'bundletool.jar not found in the .NET Android SDK.' }
$aapt2 = Join-Path $bundletool.Directory.FullName 'aapt2.exe'

$keystore = Join-Path $env:LOCALAPPDATA 'Xamarin\Mono for Android\debug.keystore'
if (-not (Test-Path $keystore)) { throw "Debug keystore not found: $keystore" }

$apks = Join-Path $env:TEMP 'simblossom-local.apks'
if (Test-Path $apks) { Remove-Item $apks -Force }

& java -jar $bundletool.FullName build-apks "--bundle=$($aab.FullName)" "--output=$apks" --local-testing "--aapt2=$aapt2" `
    "--ks=$keystore" '--ks-key-alias=androiddebugkey' '--ks-pass=pass:android' '--key-pass=pass:android'
if ($LASTEXITCODE -ne 0) { throw 'bundletool build-apks failed.' }

& $SbAdb uninstall $SbAppId | Out-Null
& java -jar $bundletool.FullName install-apks "--apks=$apks" "--adb=$SbAdb"
if ($LASTEXITCODE -ne 0) { throw 'bundletool install-apks failed.' }
Write-Host "Installed $($aab.Name) with the asset pack held back for the app to ask for."

if (-not $NoLaunch) {
    & $SbAdb logcat -c
    & $SbAdb shell am start -n $SbActivity | ForEach-Object { Write-Host $_ }
}
