"""Emulator profiles and control. Only one emulator runs at a time (the host has 7.7 GB)."""
from __future__ import annotations

import os
import subprocess
import time
from dataclasses import dataclass
from pathlib import Path

from .adb import Adb


@dataclass(frozen=True)
class Profile:
    key: str
    avd: str
    api: int
    width: int
    height: int
    dpi: int
    cores: int
    ram_mb: int
    heap_mb: int
    note: str


PROFILES = {
    "high": Profile("high", "e2e-high", 36, 1344, 2992, 480, 4, 4096, 512, "new flagship: Android 16, 1344x2992, 4 cores, 4 GB (host-limited)"),
    "low": Profile("low", "e2e-low", 28, 720, 1600, 320, 2, 2048, 256, "budget phone: Android 9, 720x1600, 2 cores, 2 GB"),
}


def sdk() -> Path:
    for v in (os.environ.get("ANDROID_HOME"), os.environ.get("ANDROID_SDK_ROOT"), str(Path.home() / "Android" / "Sdk")):
        if v and Path(v).exists():
            return Path(v)
    raise RuntimeError("Android SDK not found: set ANDROID_HOME")


def avd_home() -> Path:
    return Path(os.environ.get("ANDROID_AVD_HOME") or Path.home() / ".android" / "avd")


def make_avd(p: Profile) -> None:
    """Writes the AVD definition directly (no avdmanager). The system image must already be installed."""
    d = avd_home() / f"{p.avd}.avd"
    d.mkdir(parents=True, exist_ok=True)
    (avd_home() / f"{p.avd}.ini").write_text(
        f"avd.ini.encoding=UTF-8\npath={d}\npath.rel=avd/{p.avd}.avd\ntarget=android-{p.api}\n", encoding="utf-8")
    (d / "config.ini").write_text(
        f"AvdId={p.avd}\navd.ini.displayname={p.avd}\nabi.type=x86_64\nhw.cpu.arch=x86_64\nhw.cpu.ncore={p.cores}\nhw.ramSize={p.ram_mb}\n"
        f"vm.heapSize={p.heap_mb}\ndisk.dataPartition.size=8G\nimage.sysdir.1=system-images/android-{p.api}/google_apis/x86_64/\n"
        f"tag.id=google_apis\nhw.lcd.width={p.width}\nhw.lcd.height={p.height}\nhw.lcd.density={p.dpi}\nhw.keyboard=yes\n"
        f"hw.gpu.enabled=yes\nhw.gpu.mode=swiftshader_indirect\nfastboot.forceColdBoot=yes\n", encoding="utf-8")


def stop_all(adb_path: str) -> None:
    out = subprocess.run([adb_path, "devices"], capture_output=True, text=True).stdout
    for line in out.splitlines()[1:]:
        if line.startswith("emulator-"):
            subprocess.run([adb_path, "-s", line.split()[0], "emu", "kill"], capture_output=True)
    time.sleep(4)


def boot(p: Profile, log_path: Path, adb_path: str, port: int = 5554) -> tuple[subprocess.Popen, Adb]:
    make_avd(p)
    stop_all(adb_path)
    log = open(log_path, "w")
    proc = subprocess.Popen(
        [str(sdk() / "emulator" / "emulator"), "-avd", p.avd, "-port", str(port), "-no-snapshot", "-no-boot-anim", "-no-audio", "-no-window",
         "-memory", str(p.ram_mb)], stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
    adb = Adb(f"emulator-{port}", adb_path)
    adb.wait_boot(300)
    time.sleep(5)
    adb.shell("settings put global window_animation_scale 0; settings put global transition_animation_scale 0; settings put global animator_duration_scale 0")
    adb.shell("settings put global stay_on_while_plugged_in 3; input keyevent KEYCODE_WAKEUP; wm dismiss-keyguard")
    adb.shell("settings put secure immersive_mode_confirmations confirmed")  # Android 16 shows a "Viewing full screen" prompt on the first launch that swallows taps and typing
    return proc, adb
