# Installs a build made for measuring: a Debug build (so it records) without the interpreter (so the speeds are close to
# a release build's). Play the game on the emulator or a plugged-in phone, then run Get-PerfReport.ps1.
#   .\scripts\perf\Start-Profiling.ps1
. "$PSScriptRoot\..\env.ps1"
Set-Location $SbRepoRoot

# AndroidIncludeDebugSymbols: an optimised build is otherwise not "debuggable", and its report could not be read off the device.
& dotnet build src\Simblossom.App\Simblossom.App.csproj -c Debug -p:UseInterpreter=false -p:Optimize=true -p:AndroidIncludeDebugSymbols=true -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
& "$SbRepoRoot\scripts\install.ps1" -NoBuild
Write-Host 'Play the game, then run: .\scripts\perf\Get-PerfReport.ps1'
