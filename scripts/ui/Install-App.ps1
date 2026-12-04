# Emulator check helper: make sure the emulator is up, then build, install and launch the app.
param([ValidateSet('Debug','Release')][string]$Configuration = 'Debug', [switch]$NoBuild)
& "$PSScriptRoot\Start-Emulator.ps1"
& "$PSScriptRoot\..\install.ps1" -Configuration $Configuration -NoBuild:$NoBuild