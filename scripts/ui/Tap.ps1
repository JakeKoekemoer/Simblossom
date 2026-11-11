# Taps a control by its UiProbe id (centre of its rectangle), or a raw device-pixel point.
#   .\scripts\ui\Tap.ps1 -Id farm.hud.map        .\scripts\ui\Tap.ps1 -X 1200 -Y 540
param([string]$Id, [int]$X = -1, [int]$Y = -1, [int]$WaitMs = 400)
. "$PSScriptRoot\..\env.ps1"
if ($Id) {
    $map = & "$PSScriptRoot\Get-UiMap.ps1"
    $c = $map.Controls[$Id]
    if (-not $c) { Write-Host "Tap: control '$Id' is not on screen '$($map.Screen)'." -ForegroundColor Yellow; exit 2 }
    $X = $c.X + [int]($c.W / 2); $Y = $c.Y + [int]($c.H / 2)
}
if ($X -lt 0 -or $Y -lt 0) { throw 'Give -Id or -X and -Y.' }
& $SbAdb shell input tap $X $Y
if ($WaitMs -gt 0) { Start-Sleep -Milliseconds $WaitMs }