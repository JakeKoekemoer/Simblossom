"""New farm: names, pace, every look category and tile, the three farmer types, Surprise me, Begin."""
from __future__ import annotations

MECH = "newfarm"


def run(ctx) -> None:
    ui = ctx.ui
    m = ctx.map()
    if m.screen != "title":
        ctx.restart_app()
    if not ctx.tap_check("title.slot1.new", MECH, expect=lambda m: m.screen == "newfarm" and m.has("newfarm.name")):
        return
    m = ctx.map()
    # step 1: names and pace
    ctx.tap("newfarm.suggest", MECH)
    ctx.tap_check("newfarm.pace.classic", MECH, measured=False)
    ctx.tap_check("newfarm.pace.relaxed", MECH, measured=False)
    ctx.tap("newfarm.name", MECH, measured=False)
    ctx.adb.shell("input text Tester")
    ctx.adb.key("KEYCODE_BACK")
    m = ctx.map()
    name_ok = "Tester" in (m.controls.get("newfarm.preview.name").label if m.has("newfarm.preview.name") else "")
    ctx.check("newfarm.type_name", MECH, name_ok, f"preview name: {m.controls.get('newfarm.preview.name').label if m.has('newfarm.preview.name') else None}")
    if not ctx.tap_check("newfarm.next", MECH, expect=lambda m: m.has("newfarm.tab.skin")):
        return
    # step 2: every tab, up to a few tiles in each, the farmer types and Surprise me
    for tab in ("skin", "hair", "top", "bottoms", "shoes", "hat", "item"):
        ctx.tap_check(f"newfarm.tab.{tab}", MECH, expect=lambda m, t=tab: any(c.id.startswith(f"newfarm.tile.{t}.") for c in m.controls.values()), measured=True)
        m = ctx.map()
        tiles = sorted((c for c in m.controls.values() if c.id.startswith(f"newfarm.tile.{tab}.")), key=lambda c: c.id)
        for t in tiles[:4]:
            ctx.tap(t.id, MECH, name=f"look tile {tab}")
        ctx.check(f"newfarm.tiles.{tab}", MECH, len(tiles) > 0, f"{len(tiles)} tiles on screen")
    for who in ("man", "nb", "woman"):
        ctx.tap_check(f"newfarm.farmer.{who}", MECH, measured=False)
    ctx.tap("newfarm.surprise", MECH)
    ctx.tap_check("newfarm.changelook", MECH, expect=lambda m: m.has("newfarm.next"), measured=False)  # back to step 1
    ctx.tap_check("newfarm.next", MECH, expect=lambda m: m.has("newfarm.tab.skin"), measured=False)
    # Begin = the forward button of the last category (Item)
    ctx.tap("newfarm.tab.item", MECH, measured=False)
    ctx.tap_check("newfarm.category.next", MECH, name="begin farm", wait=3.0, expect=lambda m: m.screen == "farm", measured=True)
