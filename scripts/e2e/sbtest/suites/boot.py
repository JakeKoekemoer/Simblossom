"""Start-up: cold starts (timed), title screen controls, no crash on launch."""
from __future__ import annotations

import time

MECH = "startup"


def run(ctx) -> None:
    times = []
    for i in range(3):
        t = ctx.restart_app()
        times.append(t)
        ctx.rec.measurement({"name": f"cold start {i + 1}", "mechanic": MECH, "area": "startup", "device": ctx.device, "build": ctx.build, "latency_ms": t,
                             "screen": "title"})
        ctx.check(f"startup.cold{i + 1}", MECH, t > 0, f"{t} ms to the first screen (am start -W TotalTime)")
        if not ctx.alive(f"cold{i + 1}"):
            return
    m = ctx.map()
    ctx.check("startup.title", MECH, m.screen == "title", f"first screen is {m.screen}")
    for cid in ("title.slot1", "title.settings", "title.guide", "title.offline"):
        ctx.check(f"startup.title.has.{cid}", MECH, m.has(cid))
    ctx.rec.extra["cold_start_ms"] = times
