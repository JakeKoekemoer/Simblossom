# SB-6 UI checks: the "Icons instead of words" setting. The tags on the farm (field signs, lots for sale, build spots) show only their
# icon when it is on, and read as before when it is off.
#   .\scripts\ui\checks\P14-icons.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Tag-Widths {
    $m = Get-Map
    $w = @{}
    foreach ($c in $m.Controls.Values) { if ($c.Id -like 'farm.tag.*') { $w[$c.Id] = $c.W } }
    $w
}

Restart-App
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Send-Debug 'date 2' 400
Check 'start: the farm is open' ((Get-Map).Screen -eq 'farm')

$words = Tag-Widths
Check 'words: at least one tag is on screen' ($words.Count -gt 0) (($words.Keys | Sort-Object) -join ', ')
Shot 'P14-icons-01-words'

Send-Debug 'setting iconlabels on' 2000
$icons = Tag-Widths
Check 'icons: the same tags are still there' ((($icons.Keys | Sort-Object) -join ',') -eq (($words.Keys | Sort-Object) -join ','))
$allSmaller = $true
foreach ($id in $icons.Keys) { if ($words.ContainsKey($id) -and $icons[$id] -ge 0.7 * $words[$id]) { $allSmaller = $false } }
Check 'icons: every tag is much narrower without its words' $allSmaller (($icons.Keys | ForEach-Object { "$_ $($words[$_]) -> $($icons[$_])" }) -join '; ')
Shot 'P14-icons-02-icons'

# A tag is still tappable and still does its job: tapping the first one sends the farmer there.
$first = ($icons.Keys | Sort-Object | Select-Object -First 1)
Check 'icons: a tag can still be tapped' (Tap-Id $first 1500)

Send-Debug 'screen settings:display' 1500
Check 'settings: the switch is there and says On' ((Label-Of 'settings.iconlabels') -eq 'On') (Label-Of 'settings.iconlabels')
Shot 'P14-icons-03-settings'
Send-Debug 'setting iconlabels off' 1500
Send-Debug 'screen settings:display' 1500
Check 'settings: switching it off says Off' ((Label-Of 'settings.iconlabels') -eq 'Off') (Label-Of 'settings.iconlabels')
Send-Debug 'screen farm' 1500
$back = Tag-Widths
$restored = $true
foreach ($id in $words.Keys) { if (-not $back.ContainsKey($id) -or [math]::Abs($back[$id] - $words[$id]) -gt 6) { $restored = $false } }
Check 'words again: the tags are back to their first widths' $restored (($back.Keys | ForEach-Object { "$_ $($back[$_])" }) -join '; ')
Shot 'P14-icons-04-words-again'

Finish-Checks 'P14-icons'
