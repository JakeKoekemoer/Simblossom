# Reads the UiProbe lines (logcat tag SBUI) and returns the latest screen, its controls and the toasts.
#   $map = .\scripts\ui\Get-UiMap.ps1        $map.Screen   $map.Controls['farm.hud.map']   $map.Toasts
param([switch]$Raw)
. "$PSScriptRoot\..\env.ps1"
$lines = & $SbAdb logcat -d -v raw -s SBUI:V 2>$null
if ($Raw) { return $lines }

$viewW = 2400; $viewH = 1080   # device pixels; the app reports its real view size with every screen (1080 by 2400 when held upright)
$screen = $null; $controls = @{}; $toasts = New-Object System.Collections.Generic.List[string]; $panels = New-Object System.Collections.Generic.List[string]
foreach ($line in $lines) {
    if ($line -match '^screen=(\S+)(?:\s+panels=(\S*))?') {
        $screen = $Matches[1]
        $panels = New-Object System.Collections.Generic.List[string]
        if ($Matches[2]) { $Matches[2].Split(',') | Where-Object { $_ } | ForEach-Object { $panels.Add($_) } }
        $controls = @{}        # a new layout pass replaces the control list
    }
    elseif ($line -match '^ctrl id=(\S+) x=(-?\d+) y=(-?\d+) w=(\d+) h=(\d+) enabled=(\w+) label="(.*)"$') {
        $controls[$Matches[1]] = [pscustomobject]@{
            Id = $Matches[1]; X = [int]$Matches[2]; Y = [int]$Matches[3]; W = [int]$Matches[4]; H = [int]$Matches[5]
            Enabled = ($Matches[6] -eq 'true'); Label = $Matches[7]
        }
    }
    elseif ($line -match '^note view w=(\d+) h=(\d+)') { $viewW = [int]$Matches[1]; $viewH = [int]$Matches[2] }
    elseif ($line -match '^toast="(.*)"$') { $toasts.Add($Matches[1]) }
}
[pscustomobject]@{ Screen = $screen; Panels = $panels; Controls = $controls; Toasts = $toasts; ViewW = $viewW; ViewH = $viewH }