# Plays through the game by touch alone (so it works on a release build) and records, for each stretch of play, the
# CPU time of every thread, the frames put on screen and Android's own account of the memory. A screenshot at the end of
# each stretch shows it was where it says. The tap places are for the 2400 x 1080 emulator.
#   .\scripts\perf\New-MeasureFarm.ps1          (on a Debug build)
#   adb install -r <the release apk>
#   .\scripts\perf\Measure-Resources.ps1 -Name release [-Only start,idle,...]
param([string]$Name = 'release', [string[]]$Only = @())
. "$PSScriptRoot\..\env.ps1"
Add-Type -AssemblyName System.Drawing
$out = Join-Path $SbRepoRoot "artifacts\perf\resources-$Name"
New-Item -ItemType Directory -Force $out | Out-Null
$rows = New-Object System.Collections.Generic.List[object]

function Tap([int]$X, [int]$Y, [int]$WaitMs = 800) { & $SbAdb shell input tap $X $Y; Start-Sleep -Milliseconds $WaitMs }
function Back([int]$WaitMs = 800) { & $SbAdb shell input keyevent BACK; Start-Sleep -Milliseconds $WaitMs }
function App-Pid { "$(& $SbAdb shell pidof $SbAppId)".Trim() }
function Picture([string]$File) {
    & $SbAdb shell screencap -p /sdcard/sb-measure.png
    & $SbAdb pull /sdcard/sb-measure.png $File 2>$null | Out-Null
}
function Pixel-At([int]$X, [int]$Y) {
    $file = Join-Path $out 'poll.png'
    Picture $file
    $image = [System.Drawing.Bitmap]::FromFile($file)
    try { $image.GetPixel($X, $Y) } finally { $image.Dispose() }
}

# CPU time so far, in hundredths of a second: every thread of the game, the game as a whole, and the two system services
# that work on its behalf (the one that puts pictures on the screen and the one that mixes sound).
function Cpu-Now([string]$AppPid) {
    $threads = @{}
    foreach ($line in (& $SbAdb shell "cat /proc/$AppPid/task/*/stat 2>/dev/null")) {
        if ($line -match '^(\d+) \((.*)\) \S (.*)$') {
            $f = $Matches[3] -split ' '
            $threads[$Matches[1]] = [pscustomobject]@{ Name = $Matches[2]; Ticks = [long]$f[10] + [long]$f[11] }
        }
    }
    $others = @{}
    foreach ($service in 'surfaceflinger', 'audioserver') {
        $id = "$(& $SbAdb shell pidof $service)".Trim()
        if ($id -and ("$(& $SbAdb shell cat /proc/$id/stat)" -match '\) \S (.*)$')) { $f = $Matches[1] -split ' '; $others[$service] = [long]$f[10] + [long]$f[11] }
    }
    $total = 0
    if ("$(& $SbAdb shell cat /proc/$AppPid/stat)" -match '\) \S (.*)$') { $f = $Matches[1] -split ' '; $total = [long]$f[10] + [long]$f[11] }
    [pscustomobject]@{ Threads = $threads; Total = $total; Others = $others; At = [Diagnostics.Stopwatch]::GetTimestamp() }
}

function Memory-Now([string]$File) {
    $text = (& $SbAdb shell dumpsys meminfo $SbAppId) -join "`n"
    if ($File) { [IO.File]::WriteAllText($File, $text) }
    $m = [ordered]@{}
    foreach ($key in 'TOTAL PSS', 'Java Heap', 'Native Heap', 'Code', 'Stack', 'Graphics', 'Private Other', 'System') {
        $summary = $text.Substring([Math]::Max(0, $text.IndexOf('App Summary')))
        if ($summary -match "$($key):\s+(\d+)") { $m[$key] = [Math]::Round([long]$Matches[1] / 1024.0, 1) }
    }
    if ($text -match 'Views:\s+(\d+)') { $m['Views'] = [int]$Matches[1] }
    $m
}

# Runs $Drive again and again for $Seconds (or once, and waits out the rest) and records what it cost.
function Measure-Stretch([string]$Id, [string]$What, [int]$Seconds, [scriptblock]$Drive) {
    if ($Only.Count -and $Only -notcontains $Id) { return }
    $app = App-Pid
    & $SbAdb shell dumpsys gfxinfo $SbAppId reset | Out-Null
    $before = Cpu-Now $app
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $turn = 0
    while ($clock.Elapsed.TotalSeconds -lt $Seconds) {
        if ($Drive) { & $Drive ($turn++) } else { Start-Sleep -Seconds $Seconds }
    }
    $after = Cpu-Now $app
    $elapsed = ($after.At - $before.At) / [double][Diagnostics.Stopwatch]::Frequency
    $gfx = (& $SbAdb shell dumpsys gfxinfo $SbAppId) -join "`n"
    $frames = 0; if ($gfx -match 'Total frames rendered: (\d+)') { $frames = [int]$Matches[1] }
    $p95 = $null; if ($gfx -match '95th percentile: (\d+)ms') { $p95 = [int]$Matches[1] }

    $byThread = @{}
    foreach ($tid in $after.Threads.Keys) {
        $was = 0; if ($before.Threads.ContainsKey($tid)) { $was = $before.Threads[$tid].Ticks }
        $label = $after.Threads[$tid].Name
        if ($tid -eq $app) { $label = 'main (screen) thread' }
        $label = $label -replace '[-#_ ]?\d+$', ''
        $byThread[$label] = [double]$byThread[$label] + ($after.Threads[$tid].Ticks - $was)
    }
    $percent = { param($ticks) [Math]::Round($ticks / $elapsed, 1) }   # ticks are 1/100 s, so ticks per second is % of one core
    $threads = $byThread.GetEnumerator() | Sort-Object Value -Descending | Where-Object { (& $percent $_.Value) -ge 0.5 } |
        ForEach-Object { [pscustomobject]@{ thread = $_.Key; percent = (& $percent $_.Value) } }
    $services = @{}; foreach ($s in $after.Others.Keys) { $services[$s] = (& $percent ($after.Others[$s] - $before.Others[$s])) }

    Picture (Join-Path $out "$Id.png")
    $memory = Memory-Now (Join-Path $out "$Id-meminfo.txt")
    $row = [pscustomobject]@{
        id = $Id; what = $What; seconds = [Math]::Round($elapsed, 1)
        appCpu = (& $percent ($after.Total - $before.Total)); threads = @($threads); services = $services
        framesPerSecond = [Math]::Round($frames / $elapsed, 1); frame95ms = $p95; memory = $memory
    }
    $rows.Add($row)
    Write-Host ("{0,-14} app CPU {1,6}%  surfaceflinger {2,5}%  audioserver {3,5}%  {4,5} frames/s  {5,6} MB  views {6}" -f $Id, $row.appCpu, $services['surfaceflinger'], $services['audioserver'], $row.framesPerSecond, $memory['TOTAL PSS'], $memory['Views'])
    foreach ($t in ($row.threads | Select-Object -First 6)) { Write-Host ("                 {0,-22} {1,6}%" -f $t.thread, $t.percent) }
}

# ---- start-up: from the launch command to the title's Continue button being on screen ----
$starts = @()
if (-not $Only.Count -or $Only -contains 'start') {
    foreach ($i in 1..3) {
        & $SbAdb shell am force-stop $SbAppId
        Start-Sleep -Seconds 3
        $clock = [Diagnostics.Stopwatch]::StartNew()
        $am = (& $SbAdb shell am start -W -n $SbActivity) -join "`n"
        $first = $null; if ($am -match 'TotalTime: (\d+)') { $first = [int]$Matches[1] / 1000.0 }
        $title = $null
        while ($clock.Elapsed.TotalSeconds -lt 60) {
            $c = Pixel-At 560 434
            if ($c.G -gt $c.R + 15 -and $c.R -lt 110 -and $c.G -lt 140) { $title = [Math]::Round($clock.Elapsed.TotalSeconds, 1); break }
        }
        $starts += [pscustomobject]@{ firstFrameSeconds = $first; titleSeconds = $title }
        Write-Host "start $($i): first frame $first s, title $title s"
    }
} else {
    & $SbAdb shell am force-stop $SbAppId
    & $SbAdb shell am start -W -n $SbActivity | Out-Null
    Start-Sleep -Seconds 12
}
Start-Sleep -Seconds 8   # the SoundFont loads in the background after the title is up

Measure-Stretch 'title' 'Title screen, untouched' 20 $null
Tap 661 434 8000   # Continue on slot 1
$ground = @(@(800, 620), @(1600, 520), @(1150, 820), @(700, 380), @(1500, 750))
Measure-Stretch 'farm-idle' 'Farm, untouched' 20 $null
# The farmer was saved at the pond. A tap on the water brings up its card and the Fish button.
Tap 520 380 6000
Measure-Stretch 'fishing' 'Line out in the pond' 20 { param($turn) if ($turn -eq 0) { Tap 2219 933 3000 } else { Start-Sleep -Seconds 2 } }
Start-Sleep -Seconds 15
Measure-Stretch 'walking' 'Walking about the farm' 30 { param($turn) $p = $ground[$turn % $ground.Count]; Tap $p[0] $p[1] 3000 }
Measure-Stretch 'panning' 'Dragging the view about' 25 { param($turn) if ($turn % 2) { & $SbAdb shell input swipe 1700 800 700 250 700 } else { & $SbAdb shell input swipe 700 250 1700 800 700 } }
Measure-Stretch 'zooming' 'Zooming out and in' 25 { param($turn) if (($turn % 8) -lt 4) { Tap 2259 571 1200 } else { Tap 2259 451 1200 } }
Measure-Stretch 'satchel' 'Satchel open' 12 { param($turn) if ($turn -eq 0) { Tap 2122 90 12000 } else { Start-Sleep -Seconds 1 } }
Back
Measure-Stretch 'village' 'Village map open' 12 { param($turn) if ($turn -eq 0) { Tap 1986 90 12000 } else { Start-Sleep -Seconds 1 } }
Back
Measure-Stretch 'night' 'Going to bed and the morning after' 14 { param($turn) if ($turn -eq 0) { Tap 2030 975 2500; Tap 1203 641 5000; Tap 1203 830 5000 } else { Start-Sleep -Seconds 1 } }

# Opening and closing the same screens over and over: memory that keeps climbing is being held on to.
Measure-Stretch 'screens-1' 'Screens opened and closed, 5 rounds' 1 { foreach ($i in 1..5) { Tap 2122 90 700; Back 500; Tap 1986 90 900; Back 500; Tap 2259 90 700; Back 500 } }
Measure-Stretch 'screens-2' 'The same, rounds 6 to 15' 1 { foreach ($i in 1..10) { Tap 2122 90 700; Back 500; Tap 1986 90 900; Back 500; Tap 2259 90 700; Back 500 } }
Measure-Stretch 'screens-3' 'The same, rounds 16 to 30' 1 { foreach ($i in 1..15) { Tap 2122 90 700; Back 500; Tap 1986 90 900; Back 500; Tap 2259 90 700; Back 500 } }
Measure-Stretch 'farm-after' 'Farm, untouched, after all that' 20 $null

if (-not $Only.Count -or $Only -contains 'background') { & $SbAdb shell input keyevent HOME; Start-Sleep -Seconds 5 }
Measure-Stretch 'background' 'Another app in front' 30 $null

$crashes = @(& $SbAdb logcat -d -b crash | Select-String -SimpleMatch $SbAppId)
$result = [pscustomobject]@{ name = $Name; starts = @($starts); stretches = $rows.ToArray(); crashes = $crashes.Count }
[IO.File]::WriteAllText((Join-Path $out 'result.json'), ($result | ConvertTo-Json -Depth 6))
Remove-Item (Join-Path $out 'poll.png') -ErrorAction SilentlyContinue
Write-Host "Crashes: $($crashes.Count). Results: $out"
