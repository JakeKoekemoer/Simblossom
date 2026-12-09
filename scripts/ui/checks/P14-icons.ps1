# SB-6 / P30.16 UI checks: "Show words on labels". The building view's markers (field signs, lots, the bridge) show only their icon by
# default, and add their words when the setting is on.
#   .\scripts\ui\checks\P14-icons.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Marker-Widths {
    $m = Get-Map
    $w = @{}
    foreach ($c in $m.Controls.Values) { if ($c.Id -like 'buildview.sign.*' -or $c.Id -like 'buildview.lot.*') { $w[$c.Id] = $c.W } }
    $w
}
function Open-Build { [void](Tap-Id 'farm.hud.build' 1800) }
function Close-Build { [void](Tap-Id 'buildview.back' 1500) }

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

Open-Build
$icons = Marker-Widths
Check 'default: markers are on screen' ($icons.Count -gt 0) (($icons.Keys | Sort-Object) -join ', ')
Shot 'P14-icons-01-icons-default'
Close-Build

Send-Debug 'setting iconlabels on' 2000
Open-Build
$words = Marker-Widths
Check 'words: the same markers are still there' ((($icons.Keys | Sort-Object) -join ',') -eq (($words.Keys | Sort-Object) -join ','))
$allBigger = $true
foreach ($id in $words.Keys) { if ($icons.ContainsKey($id) -and $words[$id] -lt 1.4 * $icons[$id]) { $allBigger = $false } }
Check 'words: every marker is wider with its words' $allBigger (($words.Keys | ForEach-Object { "$_ $($icons[$_]) -> $($words[$_])" }) -join '; ')
Shot 'P14-icons-02-words'
Close-Build

Send-Debug 'screen settings:display' 1500
Check 'settings: the switch is there and says On' ((Label-Of 'settings.iconlabels') -eq 'On') (Label-Of 'settings.iconlabels')
Shot 'P14-icons-03-settings'
Send-Debug 'setting iconlabels off' 1500
Send-Debug 'screen settings:display' 1500
Check 'settings: switching it off says Off' ((Label-Of 'settings.iconlabels') -eq 'Off') (Label-Of 'settings.iconlabels')
Send-Debug 'screen farm' 1500
Open-Build
$back = Marker-Widths
$restored = $true
foreach ($id in $icons.Keys) { if (-not $back.ContainsKey($id) -or [math]::Abs($back[$id] - $icons[$id]) -gt 6) { $restored = $false } }
Check 'icons again: the markers are back to their first widths' $restored (($back.Keys | ForEach-Object { "$_ $($back[$_])" }) -join '; ')
Close-Build

Finish-Checks 'P14-icons'
