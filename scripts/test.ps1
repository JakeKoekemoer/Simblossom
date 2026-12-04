# Runs every test project.  .\scripts\test.ps1 [-Filter "FullyQualifiedName~Lettuce"]
param([string]$Filter)
. "$PSScriptRoot\env.ps1"
Set-Location $SbRepoRoot
if ($Filter) { & dotnet test Simblossom.sln -nologo --filter $Filter } else { & dotnet test Simblossom.sln -nologo }
exit $LASTEXITCODE