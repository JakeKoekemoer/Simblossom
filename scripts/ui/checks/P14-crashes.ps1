# SB-35 and SB-36 crash report UI checks: force real crashes with the Debug-only "crash" commands, relaunch, and find the reports in the
# Menu's Crash reports screen; read one, share it through the system sheet, delete it. Nothing is sent anywhere.
#   .\scripts\ui\checks\P14-crashes.ps1
. "$PSScriptRoot\Common.ps1"

function Has([string]$Id) { (Get-Map).Controls.ContainsKey($Id) }
function Label-Of([string]$Id) { $c = (Get-Map).Controls[$Id]; if ($c) { $c.Label } else { '' } }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 14) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 500 }
    return $false
}
function Has-Note([string]$Text) { @(@(& $SbAdb logcat -d -v raw -s SBUI:V) | Where-Object { $_ -like "note $Text*" }).Count -gt 0 }
# The report files on the phone (the Debug build lets run-as read its own folder).
function Report-Files { @(& $SbAdb shell run-as $SbAppId ls files/crash 2>$null | Where-Object { $_ -like 'crash-*.txt' }) }
function Report-Text([string]$Name) { (& $SbAdb shell run-as $SbAppId cat "files/crash/$Name") -join "`n" }
# Removes the report files but not the note of which Android exits were already seen.
function Clear-Reports { & $SbAdb shell "run-as $SbAppId sh -c 'rm -f files/crash/crash-*.txt'" | Out-Null }
# Waits for the app to be gone after a forced crash, then starts it again.
function Crash-And-Restart([string]$Command) {
    Send-Debug $Command 2500
    $gone = Wait-Until { -not (& $SbAdb shell pidof $SbAppId) } 12
    Restart-App
    return $gone
}

& $SbAdb shell am force-stop $SbAppId | Out-Null
Restart-App
# Start-up may already have reported how an earlier run ended; clear the reports (not the note of which exits were seen).
Clear-Reports
Send-Debug 'deleteslots' 1500
Send-Debug 'newfarm 2026 1' 5000
Check 'start: no reports yet' ((Report-Files).Count -eq 0)

# 1. The empty state, reached from the Menu row.
Send-Debug 'screen settings:game' 1200
for ($i = 0; $i -lt 10; $i++) {
    $m = Get-Map
    $c = $m.Controls['settings.crashreports']
    if ($c -and $c.Y -gt 200 -and ($c.Y + $c.H) -lt ($m.ViewH - 150)) { break }
    & $SbAdb shell input swipe 1200 900 1200 450 300
    Start-Sleep -Milliseconds 500
}
$row = Tap-Id 'settings.crashreports' 900
Check 'menu: the Crash reports row opens the screen' ($row -and (Has 'crashreports.panel'))
Check 'empty: the good-news line shows' ((Label-Of 'crashreports.empty') -like 'No crash reports*') (Label-Of 'crashreports.empty')
Check 'empty: the privacy line shows' ((Label-Of 'crashreports.privacy') -like 'Nothing is sent anywhere*') (Label-Of 'crashreports.privacy')
Shot 'P14-crashes-01-empty'
[void](Tap-Id 'crashreports.close' 500)

# 2. A real crash on the UI thread: the game dies, and the next start finds the report.
$died = Crash-And-Restart 'crash'
Check 'crash: the game really stopped' $died
$files = @(Report-Files)
Check 'crash: a report file was written' ($files.Count -ge 1) ($files -join ',')
$text = if ($files.Count) { Report-Text $files[-1] } else { '' }
Check 'crash: the title names the exception type' ($text -match 'InvalidOperationException') ($text -split "`n")[0]
Check 'crash: the report has the device, the breadcrumbs and no farm name' (($text -match 'Android:') -and ($text -match 'Last steps') -and ($text -notmatch 'Bramble'))
Send-Debug 'screen crashreports' 1200
Check 'list: the report is listed' (Has 'crashreports.item.0')
Check 'list: it says Crash' ((Label-Of 'crashreports.item.0') -match 'Crash') (Label-Of 'crashreports.item.0')
Shot 'P14-crashes-02-list'

# 3. Read, share, delete.
[void](Tap-Id 'crashreports.item.0' 800)
Check 'read: the report text shows' ((Label-Of 'crashreports.text') -match 'What happened')
Shot 'P14-crashes-03-read'
[void](Tap-Id 'crashreports.share' 1800)
Check 'share: the file was handed to the share sheet' (Has-Note 'crash-share crash-')
Shot 'P14-crashes-04-share-sheet'
& $SbAdb shell input keyevent KEYCODE_BACK
Start-Sleep -Milliseconds 1200
Check 'share: the game is still open after the sheet closes' (Has 'crashreports.panel')
[void](Tap-Id 'crashreports.delete' 600)
Check 'delete: it asks first' ((Has 'crashreports.delete.confirm') -and (Has 'crashreports.delete.keep'))
Shot 'P14-crashes-05-delete-confirm'
[void](Tap-Id 'crashreports.delete.keep' 500)
Check 'delete: Keep it keeps the report' ((Report-Files).Count -ge 1)
[void](Tap-Id 'crashreports.delete' 500)
[void](Tap-Id 'crashreports.delete.confirm' 900)
Check 'delete: the report file is gone' ((Report-Files).Count -eq 0)
Check 'delete: the list says no crash reports' ((Label-Of 'crashreports.empty') -like 'No crash reports*')
[void](Tap-Id 'crashreports.close' 500)

# 4. A stack overflow kills the process without a managed exception; the next start reads Android's exit record.
$died = Crash-And-Restart 'crash overflow'
Check 'overflow: the game really stopped' $died
Start-Sleep -Milliseconds 1500
$files = @(Report-Files)
Check 'overflow: a report from the exit record was written' ($files.Count -ge 1) ($files -join ',')
$text = if ($files.Count) { Report-Text $files[-1] } else { '' }
Check 'overflow: the report names the overflow and shows one lap of the repeated frames' (($text -match 'StackOverflowException') -and ($text -match 'repeated')) (($text -split "`n")[0])
Send-Debug 'screen crashreports' 1200
Check 'overflow: it is listed' (Has 'crashreports.item.0')
Shot 'P14-crashes-06-exit-record'
[void](Tap-Id 'crashreports.item.0' 800)
Shot 'P14-crashes-07-exit-record-read'

# 4b. A process killed from outside leaves nothing of its own; the next start reads Android's exit record for it.
Clear-Reports
$pid1 = (& $SbAdb shell pidof $SbAppId)
& $SbAdb shell run-as $SbAppId kill -9 $pid1 | Out-Null
Start-Sleep -Milliseconds 1500
Restart-App
Start-Sleep -Milliseconds 1500
$files = @(Report-Files)
$text = if ($files.Count) { Report-Text $files[-1] } else { '' }
Check 'killed: a report from Android exit record was written' (($files.Count -ge 1) -and ($text -match "Android's record") -and ($text -match 'Reason:')) (($text -split "`n")[0])

# 5. Share all, then delete all.
[void](Tap-Id 'crashreports.back' 500)
Send-Debug 'report 3' 800
Send-Debug 'screen crashreports' 1000
[void](Tap-Id 'crashreports.shareall' 1800)
Check 'share all: one combined file was handed to the share sheet' (Has-Note 'crash-share Simblossom-crash-reports.txt')
Shot 'P14-crashes-08-share-all'
& $SbAdb shell input keyevent KEYCODE_BACK
Start-Sleep -Milliseconds 1200
[void](Tap-Id 'crashreports.deleteall' 500)
[void](Tap-Id 'crashreports.deleteall.confirm' 900)
Check 'delete all: nothing is left' ((Report-Files).Count -eq 0)

Finish-Checks 'P14-crashes'
