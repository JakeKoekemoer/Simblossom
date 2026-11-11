# Saves a screenshot of the emulator to docs/overnight/screens/<Name>.png (or to -Path).
#   .\scripts\ui\Screenshot.ps1 -Name P1-logo
param([string]$Name = 'screen', [string]$Path, [int]$WaitMs = 0)
. "$PSScriptRoot\..\env.ps1"
if ($WaitMs -gt 0) { Start-Sleep -Milliseconds $WaitMs }
if (-not $Path) {
    New-Item -ItemType Directory -Force $SbScreens | Out-Null
    $Path = Join-Path $SbScreens "$Name.png"
}
# screencap to a file on the device and pull it: piping PNG bytes through PowerShell would corrupt them.
& $SbAdb shell screencap -p /sdcard/sb-screen.png | Out-Null
& $SbAdb pull /sdcard/sb-screen.png $Path 2>&1 | Out-Null
& $SbAdb shell rm /sdcard/sb-screen.png | Out-Null
if (-not (Test-Path $Path)) { throw "Screenshot failed: $Path" }
Write-Host $Path