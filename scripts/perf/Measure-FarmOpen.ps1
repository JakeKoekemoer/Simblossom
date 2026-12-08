# How long from tapping Continue to the farm being on screen (Appendix F4)? Works on a release build: screenshots are taken
# on the device one after another, each stamped with the time since the tap, so the answer is as fine as one screenshot
# (about half a second). The tap and pixel places are for the 2400 x 1080 emulator, with a farm in slot 1.
#   .\scripts\perf\Measure-FarmOpen.ps1 [-Runs 3]
param([int]$Runs = 3)
. "$PSScriptRoot\..\env.ps1"
Add-Type -AssemblyName System.Drawing
$out = Join-Path $SbRepoRoot 'artifacts\perf\farm-open'
New-Item -ItemType Directory -Force $out | Out-Null

foreach ($run in 1..$Runs) {
    & $SbAdb shell am force-stop $SbAppId
    Start-Sleep -Seconds 3
    & $SbAdb shell am start -W -n $SbActivity | Out-Null
    Start-Sleep -Seconds 20
    # /proc/uptime counts in hundredths of a second and costs almost nothing to read.
    $stamps = & $SbAdb shell "rm -f /sdcard/fo-*.png; read a b < /proc/uptime; echo tap `$a; input tap 661 434; for i in 01 02 03 04 05 06 07 08 09 10; do read a b < /proc/uptime; screencap -p /sdcard/fo-`$i.png; read c d < /proc/uptime; echo `$i `$a `$c; done"
    $invariant = [Globalization.CultureInfo]::InvariantCulture
    $tap = [double]::Parse(($stamps[0] -split ' ')[1], $invariant)
    $first = $null
    $previousEnd = 0.0
    foreach ($stamp in $stamps[1..($stamps.Count - 1)]) {
        $id, $from, $to = $stamp -split ' '
        $file = Join-Path $out "run$run-$id.png"
        & $SbAdb pull "/sdcard/fo-$id.png" $file 2>$null | Out-Null
        $image = [System.Drawing.Bitmap]::FromFile($file)
        $p = $image.GetPixel(2230, 90)   # the parchment of the farm's menu button
        $image.Dispose()
        $end = [double]::Parse($to, $invariant) - $tap
        if ($p.R -gt 235 -and $p.G -gt 225 -and $p.B -gt 200 -and $p.B -lt 240) {
            $first = [string]::Format($invariant, 'farm on screen by {0:0.0} s (not yet at {1:0.0} s)', $end, $previousEnd)
            break
        }
        $previousEnd = [double]::Parse($from, $invariant) - $tap
    }
    if (-not $first) { $first = 'the farm was not seen' }
    "run $($run): $first"
}
"Screenshots: $out"
