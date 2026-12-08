# Installs a build made for measuring: a Debug build (so it records) without the interpreter (so the speeds are close to
# a release build's). Play the game on the emulator or a plugged-in phone, then run Get-PerfReport.ps1.
#   .\scripts\perf\Start-Profiling.ps1
. "$PSScriptRoot\..\env.ps1"
Set-Location $SbRepoRoot

# AndroidIncludeDebugSymbols: an optimised build is otherwise not "debuggable", and its report could not be read off the device.
& dotnet build src\Simblossom.App\Simblossom.App.csproj -c Debug -p:UseInterpreter=false -p:Optimize=true -p:AndroidIncludeDebugSymbols=true -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
# Not scripts\install.ps1: that uninstalls when the signatures differ, which on a phone would delete the saved farms.
$apk = Get-ChildItem 'src\Simblossom.App\bin\Debug\net10.0-android' -Recurse -Filter "$SbAppId-Signed.apk" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $apk) { throw 'No signed APK found.' }
$out = cmd /c "`"$SbAdb`" install -r -t `"$($apk.FullName)`" 2>&1"
$out | ForEach-Object { Write-Host $_ }
if (-not ($out -match 'Success')) {
    throw 'Install failed. A copy of the game signed differently (from Google Play, say) has to be removed first, which also removes its saved farms: do that yourself only if you can lose them.'
}
& $SbAdb shell am start -n $SbActivity | ForEach-Object { Write-Host $_ }
Write-Host 'Play the game, then run: .\scripts\perf\Get-PerfReport.ps1'
