# Builds the whole solution.  .\scripts\build.ps1 [-Configuration Debug|Release]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Debug')
. "$PSScriptRoot\env.ps1"
Set-Location $SbRepoRoot
& dotnet build Simblossom.sln -c $Configuration -nologo -v q
exit $LASTEXITCODE