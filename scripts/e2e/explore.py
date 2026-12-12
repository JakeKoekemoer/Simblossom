#!/usr/bin/env python3
"""Developer aid for writing suites: poke a running emulator/phone by hand.

  python3 scripts/e2e/explore.py install <apk>      install (uninstall first) a Debug apk
  python3 scripts/e2e/explore.py start              cold start the app
  python3 scripts/e2e/explore.py map                print the current screen, panels and controls
  python3 scripts/e2e/explore.py tap <id> [<id>..]  tap controls by AutomationId (map is re-read before each)
  python3 scripts/e2e/explore.py state              print the game state JSON (the `state` command)
  python3 scripts/e2e/explore.py shot <name>        screenshot to artifacts/e2e/explore/<name>.png
Set SB_SERIAL to pick a device.
"""
import json
import os
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from sbtest.adb import Adb  # noqa: E402
from sbtest.guard import DebugGuard  # noqa: E402
from sbtest.state import read_state  # noqa: E402
from sbtest.ui import Ui  # noqa: E402

REPO = Path(__file__).resolve().parents[2]


def main(argv):
    adb = Adb(os.environ.get("SB_SERIAL"))
    guard = DebugGuard(adb)
    ui = Ui(adb, guard)
    cmd = argv[0] if argv else "map"
    if cmd == "install":
        adb.uninstall()
        adb.install_apk(argv[1])
        print("installed")
    elif cmd == "start":
        adb.logcat_clear()
        print("TotalTime ms:", adb.start_timed())
    elif cmd == "map":
        m = ui.map()
        print(f"screen={m.screen} panels={m.panels} view={m.view_w}x{m.view_h} toasts={m.toasts}")
        for c in m.controls.values():
            print(f"  {c.id:48} {c.x:5},{c.y:5} {c.w:4}x{c.h:<4} {'on ' if c.enabled else 'off'} {c.label[:70]}")
    elif cmd == "tap":
        for cid in argv[1:]:
            print(cid, ui.tap(cid, 1.0))
    elif cmd == "state":
        s = read_state(adb, guard)
        print(json.dumps(s, indent=1) if s else "no state")
    elif cmd == "shot":
        adb.screenshot(REPO / "artifacts" / "e2e" / "explore" / f"{argv[1]}.png")
        print("saved")
    else:
        print(__doc__)


if __name__ == "__main__":
    main(sys.argv[1:])
