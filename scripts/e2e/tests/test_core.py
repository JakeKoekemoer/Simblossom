import unittest
from pathlib import Path

from sbtest import guard, perf, softlock, state, ui
from sbtest.adb import LogLine
from sbtest.results import Recorder


class FakeAdb:
    def __init__(self):
        self.sent = []

    def broadcast(self, command):
        self.sent.append(command)


class GuardTests(unittest.TestCase):
    def test_coins_and_items_are_refused(self):
        g = guard.DebugGuard(FakeAdb())
        for cmd in ("coins 500", "item lettuce 5", "seeds turnip 3", "chapter 3", "day 5", "stamina 100", "storage 50", "newfarm"):
            with self.assertRaises(guard.ForbiddenDebugCommand, msg=cmd):
                g.send(cmd)
        self.assertEqual(g.adb.sent, [])

    def test_items_only_after_a_crop_was_grown_by_hand(self):
        g = guard.DebugGuard(FakeAdb())
        with self.assertRaises(guard.ForbiddenDebugCommand):
            g.send("item lettuce Fresh 8")
        g.verified("manual_grow_verified")
        g.send("item lettuce Fresh 8")
        for cmd in ("coins 500", "setcoins 9", "seeds turnip 3"):
            with self.assertRaises(guard.ForbiddenDebugCommand, msg=cmd):
                g.send(cmd)

    def test_the_speed_ups_wait_for_a_real_walk(self):
        g = guard.DebugGuard(FakeAdb())
        with self.assertRaises(guard.ForbiddenDebugCommand):
            g.send("instantmove on")
        with self.assertRaises(guard.ForbiddenDebugCommand):
            g.send("animations off")
        g.send("instantmove off")  # switching back off is always fine
        g.send("animations on")
        g.send("where")
        g.verified("manual_walk_verified")
        g.send("instantmove on")
        g.send("animations off")
        self.assertEqual(g.adb.sent, ["instantmove off", "animations on", "where", "instantmove on", "animations off"])

    def test_the_speed_ups_never_open_the_other_gates(self):
        g = guard.DebugGuard(FakeAdb())
        g.verified("manual_walk_verified")
        for cmd in ("water", "grow", "item lettuce Fine 3", "coins 500"):
            with self.assertRaises(guard.ForbiddenDebugCommand):
                g.send(cmd)

    def test_water_and_grow_wait_for_the_manual_check(self):
        g = guard.DebugGuard(FakeAdb())
        with self.assertRaises(guard.ForbiddenDebugCommand):
            g.send("water")
        with self.assertRaises(guard.ForbiddenDebugCommand):
            g.send("grow")
        g.verified("manual_water_verified")
        g.send("water")
        with self.assertRaises(guard.ForbiddenDebugCommand):
            g.send("grow")
        g.verified("manual_grow_verified")
        g.send("grow")
        self.assertEqual(g.adb.sent, ["water", "grow"])

    def test_read_only_commands_always_pass(self):
        g = guard.DebugGuard(FakeAdb())
        for cmd in ("probe", "state", "perfreport", "memory clean"):
            g.send(cmd)
        self.assertEqual(len(g.adb.sent), 4)


def L(*msgs):
    return [LogLine(1000.0 + i, m) for i, m in enumerate(msgs)]


class UiParseTests(unittest.TestCase):
    def test_a_screen_line_starts_a_new_pass(self):
        m = ui.parse(L('screen=old', 'ctrl id=a x=0 y=0 w=10 h=10 enabled=true label="A"', 'screen=farm panels=tip,menu',
                       'ctrl id=farm.hud.coins x=10 y=20 w=100 h=40 enabled=true label="150 coins"', 'toast="Planted"', 'note view w=2400 h=1080'))
        self.assertEqual(m.screen, "farm")
        self.assertEqual(m.panels, ["tip", "menu"])
        self.assertEqual(list(m.controls), ["farm.hud.coins"])
        self.assertEqual((m.controls["farm.hud.coins"].cx, m.controls["farm.hud.coins"].cy), (60, 40))
        self.assertEqual(m.toasts, ["Planted"])
        self.assertEqual((m.view_w, m.view_h), (2400, 1080))
        self.assertEqual(m.top(), "menu")


class StateTests(unittest.TestCase):
    def test_pieces_are_put_back_in_order(self):
        data = '{"coins": 150, "x": [1,2,3]}'
        lines = L(f"note state.part 2/2 {data[10:]}", f"note state.part 1/2 {data[:10]}")
        self.assertEqual(state.assemble(lines), {"coins": 150, "x": [1, 2, 3]})

    def test_missing_piece_gives_nothing(self):
        self.assertIsNone(state.assemble(L("note state.part 1/2 {")))


def sample_state(**kw):
    s = {"coins": 150, "chapter": 1, "date": {"season": "Summer", "dayIndex": 40, "day": 10}, "buildings": {"store": 1, "cottage": 1},
         "objectives": [{"id": "c1a", "done": False}], "plots": [], "seeds": [], "shelf": [], "satchel": [], "storage": [], "crops": []}
    s.update(kw)
    return state.GameState(s)


class SoftlockTests(unittest.TestCase):
    def test_the_summer_shelf_bug_is_found(self):
        findings = softlock.check(sample_state())
        self.assertEqual([f.rule for f in findings], ["empty-seed-shelf"])

    def test_a_seed_for_the_wrong_season_does_not_count(self):
        self.assertEqual([f.rule for f in softlock.check(sample_state(seeds=[{"id": "turnip", "count": 2}]))], ["empty-seed-shelf"])

    def test_the_last_day_of_autumn_with_winter_seeds_on_the_shelf_is_not_a_soft_lock(self):
        # 2026-12 false alarm: on Autumn 28 the rule said the shelf had no Autumn seed, but turnip and carrot grow on into Winter
        # (and out-of-season crops only rest, they never die), so the shelf was never a dead end.
        s = sample_state(coins=2261, date={"season": "Autumn", "dayIndex": 83, "day": 28}, buildings={"store": 2, "cottage": 2},
                         shelf=[{"id": "turnip", "seed": True, "price": 8}, {"id": "carrot", "seed": True, "price": 12}])
        self.assertEqual(softlock.check(s), [])

    def test_seed_in_hand_is_fine(self):
        self.assertEqual(softlock.check(sample_state(seeds=[{"id": "tomato", "count": 2}])), [])

    def test_no_money_no_seed_nothing_to_sell(self):
        s = sample_state(coins=3, date={"season": "Spring", "dayIndex": 3, "day": 3}, shelf=[{"id": "turnip", "seed": True, "price": 8}])
        self.assertEqual([f.rule for f in softlock.check(s)], ["no-money-no-seed"])

    def test_something_to_sell_is_a_way_out(self):
        s = sample_state(coins=3, date={"season": "Spring", "dayIndex": 3, "day": 3}, shelf=[{"id": "turnip", "seed": True, "price": 8}], satchel=[{"id": "lettuce", "count": 4, "value": 14, "kind": "Crop"}])
        self.assertEqual(softlock.check(s), [])

    def test_stall_detector_needs_days_without_progress(self):
        w = softlock.Watchdog(stall_days=21)
        for day in range(0, 30, 3):
            w.note(sample_state(date={"season": "Spring", "dayIndex": day}))
        self.assertEqual(w.stalled().rule, "no-progress")
        w2 = softlock.Watchdog(stall_days=21)
        for day in range(0, 30, 3):
            w2.note(sample_state(date={"season": "Spring", "dayIndex": day}, objectives=[{"id": "a", "done": day > 12}]))
        self.assertIsNone(w2.stalled())


class PerfParseTests(unittest.TestCase):
    def test_thread_groups(self):
        text = "\n".join([
            "100 (simblossom) S 1 1 1 0 0 0 0 0 0 0 50 10 0 0 20 0 1 0 1",
            "101 (RenderThread) S 1 1 1 0 0 0 0 0 0 0 30 5 0 0 20 0 1 0 1",
            "102 (HeapTaskDaemon) S 1 1 1 0 0 0 0 0 0 0 4 1 0 0 20 0 1 0 1",
        ])
        self.assertEqual(perf.parse_thread_stats(text, 100), {"main": 60, "render": 35, "gc": 5})

    def test_meminfo_summary(self):
        text = "App Summary\n  Java Heap:    20480\n  Native Heap:   10240\n  Graphics:  5120\n  TOTAL PSS:   204800  TOTAL RSS: 1\n"
        got = perf.parse_meminfo(text)
        self.assertEqual((got["java"], got["native"], got["graphics"], got["total_pss"]), (20.0, 10.0, 5.0, 200.0))

    def test_framestats(self):
        head = "Flags,IntendedVsync,Vsync,OldestInputEvent,NewestInputEvent,HandleInputStart,AnimationStart,PerformTraversalsStart,DrawStart,SyncQueued,SyncStart,IssueDrawCommandsStart,SwapBuffers,FrameCompleted"
        text = ("Total frames rendered: 3\nJanky frames: 1 (33.33%)\n95th percentile: 20ms\n---PROFILEDATA---\n" + head + "\n"
                "0,1000000000,0,0,0,0,0,0,0,0,0,1005000000,1008000000,1010000000,\n"
                "1,2000000000,0,0,0,0,0,0,0,0,0,2000000000,2000000000,2900000000,\n"
                "0,3000000000,0,0,0,0,0,0,0,0,0,3004000000,3006000000,3030000000,\n---PROFILEDATA---\n")
        got = perf.parse_framestats(text)
        self.assertEqual((got["frames"], got["janky"], got["p95"], got["frames_sampled"]), (3, 1, 20, 2))
        self.assertEqual(got["frame_max_ms"], 30.0)


class RecorderTests(unittest.TestCase):
    def test_summary_groups_by_mechanic(self):
        import tempfile
        with tempfile.TemporaryDirectory() as d:
            r = Recorder(Path(d), {"build": "debug", "device": "low"})
            r.check("a", "farming", True)
            r.check("b", "farming", False, "broke")
            r.softlock("empty-seed-shelf", "no seed")
            r.measurement({"name": "x", "mechanic": "farming", "area": "input", "latency_ms": 100, "cpu_pct_all": 10.0})
            r.measurement({"name": "y", "mechanic": "farming", "area": "input", "latency_ms": 300, "cpu_pct_all": 30.0})
            out = r.finish()
            self.assertEqual(out["counts"]["pass"], 1)
            self.assertEqual(out["counts"]["fail"], 1)
            self.assertEqual(out["counts"]["softlock"], 1)
            self.assertEqual(out["perf_by_mechanic"]["farming"]["latency_ms"]["median"], 200.0)
            self.assertTrue((Path(d) / "summary.md").exists())


if __name__ == "__main__":
    unittest.main()
