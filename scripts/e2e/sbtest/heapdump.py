"""Heap snapshots: exactly which .NET types hold the app's managed memory, grouped into parts of the game.

Needs a heap-snapshot build (Profile + `-p:AndroidEnableProfiler=true`, see docs/testing/E2E.md §7.1) and the host tools
`dotnet-dsrouter` and `dotnet-gcdump` (`dotnet tool install -g ...`). The app connects out to dsrouter (10.0.2.2:9000 from an
emulator), and `dotnet-gcdump collect -p <dsrouter pid>` takes the snapshot through it. A snapshot runs a full collection first,
so it lists live objects only.

The sizes come from our own reader, `tools/HeapParts` (dotnet-gcdump's own `report` prints one object's size for small types, not
the total, so it can't be used for bytes). The reader gives, for every type, its exact bytes and count, and for every object the
nearest game, MeltySynth, MAUI or Android object that holds it (on PerfView's path from the roots), so a string inside the art
catalog is charged to the art catalog.

Each snapshot leaves in `<results>/heap/`: the `.gcdump` (open it in PerfView or Visual Studio to follow paths to roots), the
reader's JSON, and one entry in `heap.json`: total, the parts by owner and by type, and the top types and owners.
"""
from __future__ import annotations

import json
import os
import re
import shutil
import subprocess
import time
from pathlib import Path

BUCKET = re.compile(r"\s*\(Bytes > [^)]*\)")

# (part, test on the full type name). The first match wins, tried on the type's own name and then on each type inside its
# generic arguments, so Dictionary.Entry<String, DrawList>[] belongs to the art catalog, not to "collections".
PARTS: list[tuple[str, str]] = [
    ("Audio: SoundFont (MeltySynth)", r"^MeltySynth\."),
    ("Audio: synth, music and voices", r"^Simblossom\.Audio\."),
    ("Art: SVG documents and draw lists", r"^Simblossom\.Rendering\.(Svg|Assets)\."),
    ("Art: picture cache and map tiles", r"^Simblossom\.Rendering\.Cache\."),
    ("Art: other rendering", r"^Simblossom\.Rendering\."),
    ("App: farm view", r"^Simblossom\.App\.World\."),
    ("App: screens and panels", r"^Simblossom\.App\.(Screens|Shell|Controls)\."),
    ("App: other", r"^Simblossom\.App\."),
    ("Game: state, rules and content", r"^Simblossom\.(Domain|Engine|Contracts|Infrastructure)\."),
    ("MAUI: views, handlers and layout", r"^Microsoft\.Maui\."),
    ("Android: Java bindings and peers", r"^(Android|AndroidX|Java|Xamarin|Google)\."),
]
FALLBACK = [
    ("Int16 arrays (the SoundFont's samples)", r"^System\.Int16\[\]$"),
    ("Strings", r"^System\.String$"),
    ("Byte arrays", r"^System\.Byte\[\]$"),
    ("Float arrays (audio and drawing buffers)", r"^System\.Single\[\]$"),
    (".NET runtime and collections", r"^System\."),
    ("Other", r""),
]


def type_names(full: str) -> list[str]:
    """The type itself, then every type named inside its generic arguments, outermost first."""
    names = [full.strip()]
    for inner in re.split(r"[<>,]", full)[1:]:
        inner = inner.strip()
        if inner and inner not in ("[]",):
            names.append(inner.rstrip("[]").strip() if inner.endswith("[]") and "." not in inner[:-2] else inner)
    return names


def part_of(full: str) -> str:
    for name in type_names(full):
        for part, pattern in PARTS:
            if re.search(pattern, name):
                return part
    for part, pattern in FALLBACK:
        if re.search(pattern, full.strip()):
            return part
    return "Other"


def clean(name: str) -> str:
    """A type name without the size bucket the dump adds to big objects ("System.Int16[] (Bytes > 10M)")."""
    return BUCKET.sub("", name).strip()


def parts(rows: list[dict], total: int) -> list[dict]:
    """Rows of {type, bytes, count} -> the parts table: bytes, share of the heap and the biggest types in each, biggest part first."""
    out: dict[str, dict] = {}
    for row in rows:
        name = clean(row["type"])
        part = "Runtime, unowned" if name.startswith("[no ") else part_of(name)
        p = out.setdefault(part, {"part": part, "bytes": 0, "count": 0, "top": {}})
        p["bytes"] += row["bytes"]
        p["count"] += row["count"]
        p["top"][name] = p["top"].get(name, 0) + row["bytes"]
    result = []
    for p in out.values():
        p["share"] = round(100 * p["bytes"] / max(1, total), 1)
        p["top"] = [{"type": n, "bytes": b} for n, b in sorted(p["top"].items(), key=lambda kv: -kv[1])[:6]]
        result.append(p)
    return sorted(result, key=lambda r: -r["bytes"])


def summarise(reader_json: dict) -> dict:
    total = reader_json["total_bytes"]
    return {"total_mb": round(total / 1048576, 1), "objects": reader_json["objects"], "sampled": reader_json["sampled"],
            "by_owner": parts(reader_json["owners"], total), "by_type": parts(reader_json["types"], total),
            "top_types": rows(reader_json["types"]),
            "top_owners": rows(reader_json["owners"]), "by_game_owner": rows(reader_json.get("game_owners", [])),
            "by_screen": rows(reader_json.get("screen_owners", [])),
            "screen_reach": [dict(r, mb=round(r["bytes"] / 1048576, 2)) for r in reader_json.get("screen_reach", [])[:40]],
            "from_app_mb": round(reader_json.get("reachable_from_app_bytes", 0) / 1048576, 1),
            "detached_mb": round(reader_json.get("detached_bytes", 0) / 1048576, 1),
            "detached": rows(reader_json.get("detached", []), 25),
            "unreached_by_root": rows(reader_json.get("unreached_by_root", []), 25)}


def rows(items: list[dict], n: int = 40) -> list[dict]:
    """The biggest n rows, with the size bucket taken off the name and rows that then share a name merged."""
    merged: dict[str, dict] = {}
    for t in items:
        r = merged.setdefault(clean(t["type"]), {"type": clean(t["type"]), "bytes": 0, "count": 0})
        r["bytes"] += t["bytes"]
        r["count"] += t["count"]
    return sorted(merged.values(), key=lambda r: -r["bytes"])[:n]


READER_DIR = Path.home() / ".cache" / "sb-tooling" / "heapparts"


def reader(env: dict) -> Path | None:
    """Builds tools/HeapParts once (against the DLLs of the installed dotnet-gcdump tool) and returns its dll."""
    dll = READER_DIR / "HeapParts.dll"
    if dll.exists():
        return dll
    store = sorted((Path.home() / ".dotnet" / "tools" / ".store" / "dotnet-gcdump").glob("*/dotnet-gcdump/*/tools/*/any"))
    if not store:
        return None
    project = Path(__file__).resolve().parents[1] / "tools" / "HeapParts"
    subprocess.run(["dotnet", "build", str(project), "-v", "q", "-nologo", f"-p:GCDUMP_DIR={store[-1]}", "-o", str(READER_DIR)],
                   env=env, capture_output=True, timeout=600)
    return dll if dll.exists() else None


def tool(name: str) -> str | None:
    return shutil.which(name) or (str(Path.home() / ".dotnet" / "tools" / name) if (Path.home() / ".dotnet" / "tools" / name).exists() else None)


class HeapDumper:
    """Starts dsrouter, points the app at it, and takes snapshots on demand or every `every_min` minutes (tick)."""

    def __init__(self, adb, folder: Path, log=print, every_min: float = 30, clean=None):
        """`clean`, when given, is called after each snapshot (it sends `memory clean`: both collectors plus pending finalizers),
        and a second snapshot `<label>-clean` follows: the gap is what is only waiting for finalizers and Android's collector."""
        self.adb, self.folder, self.log, self.every = adb, folder / "heap", log, every_min * 60
        self.clean = clean
        self.folder.mkdir(parents=True, exist_ok=True)
        self.index: list[dict] = []
        self.router: subprocess.Popen | None = None
        self.last = 0.0
        self.n = 0
        self.env = dict(os.environ, DOTNET_OPENSSL_VERSION_OVERRIDE=os.environ.get("DOTNET_OPENSSL_VERSION_OVERRIDE", "4"))

    def start(self) -> bool:
        router, gcdump = tool("dotnet-dsrouter"), tool("dotnet-gcdump")
        if not router or not gcdump:
            self.log("heapdump: dotnet-dsrouter / dotnet-gcdump not installed; no snapshots")
            return False
        self.router = subprocess.Popen([router, "android-emu"], stdout=open(self.folder / "dsrouter.log", "w"), stderr=subprocess.STDOUT,
                                       env=self.env, start_new_session=True)
        # the app reads this when it starts (Mono on Android); it lasts until the emulator reboots
        self.adb.shell("setprop debug.mono.profile '10.0.2.2:9000,nosuspend,connect'")
        self.log(f"heapdump: dsrouter pid {self.router.pid}; app pointed at 10.0.2.2:9000")
        return True

    def stop(self) -> None:
        if self.router is not None:
            self.router.terminate()
            self.router = None
        self.adb.shell("setprop debug.mono.profile ''")

    def tick(self, label: str) -> None:
        if self.router is not None and time.time() - self.last >= self.every:
            self.snapshot(label)

    def snapshot(self, label: str) -> dict | None:
        entry = self._snapshot(label)
        if entry is not None and self.clean is not None:
            self.clean()
            time.sleep(10)  # the app runs both collectors and the finalizers
            self._snapshot(f"{label}-clean")
        return entry

    def _snapshot(self, label: str) -> dict | None:
        if self.router is None:
            return None
        self.n += 1
        self.last = time.time()
        stem = f"{self.n:02d}-{re.sub(r'[^A-Za-z0-9_.-]+', '-', label)}"
        dump = self.folder / f"{stem}.gcdump"
        started = time.time()
        for attempt in range(2):  # a restarted app takes a few seconds to connect to dsrouter again
            collect = subprocess.run([tool("dotnet-gcdump"), "collect", "-p", str(self.router.pid), "-o", str(dump), "-t", "120"],
                                     capture_output=True, text=True, env=self.env, timeout=600)
            if dump.exists():
                break
            time.sleep(15)
        if not dump.exists():
            self.log(f"heapdump {label}: failed: {(collect.stdout + collect.stderr).strip()[-300:]}")
            return None
        dll = reader(self.env)
        if dll is None:
            self.log(f"heapdump {label}: saved {dump.name}, but the reader (tools/HeapParts) could not be built")
            return None
        out = subprocess.run(["dotnet", str(dll), str(dump)], capture_output=True, text=True, env=self.env, timeout=900)
        (self.folder / f"{stem}.json").write_text(out.stdout, encoding="utf-8")
        entry = {"n": self.n, "label": label, "at": time.strftime("%H:%M:%S"), "took_s": round(time.time() - started, 1),
                 **summarise(json.loads(out.stdout))}
        self.index.append(entry)
        (self.folder / "heap.json").write_text(json.dumps(self.index, indent=1), encoding="utf-8")
        self.log(f"heapdump {label}: {entry['total_mb']} MB live; " + ", ".join(f"{p['part']} {p['bytes'] / 1048576:.1f}" for p in entry["by_owner"][:4]))
        return entry


HEAPSTATS = re.compile(r"(\w+)=([^ ]*)")


def heapstats(ctx) -> dict | None:
    """The app's `heapstats` probe line as a dict (numbers as floats, `ids` as a list)."""
    from .speed import read_note
    note = read_note(ctx.adb, ctx.guard, "heapstats", "heapstats ", timeout=20)
    if note is None:
        return None
    out: dict = {}
    for k, v in HEAPSTATS.findall(note):
        if k == "ids":
            out[k] = [i for i in v.split(",") if i]
        else:
            try:
                out[k] = float(v)
            except ValueError:
                out[k] = v
    return out


def check_screens_released(ctx, game, where: str) -> bool:
    """With only the farm showing, no other screen or panel may still be built (they are dropped when left)."""
    game.to_farm()
    stats = heapstats(ctx)
    if stats is None:
        return ctx.check(f"memory.screens_released.{where}", "memory", False, "no heapstats line from the app")
    ctx.rec.event("heapstats", where=where, **{k: v for k, v in stats.items()})
    ids = stats.get("ids", [])
    return ctx.check(f"memory.screens_released.{where}", "memory", not ids,
                     f"built besides the farm: {ids or 'none'}; released so far {stats.get('released')}; live .NET heap {stats.get('liveMB')} MB")


def reread(folder: Path, env: dict) -> int:
    """Reads every saved .gcdump in a heap folder again with the current reader and rewrites heap.json (labels and times kept).

    After changing tools/HeapParts, delete ~/.cache/sb-tooling/heapparts first so the reader is built again:
      python3 -m sbtest.heapdump reread artifacts/e2e/<run>/<build>-<device>/heap
    """
    old = {e["n"]: e for e in json.loads((folder / "heap.json").read_text())} if (folder / "heap.json").exists() else {}
    dll = reader(env)
    if dll is None:
        print("the reader could not be built")
        return 1
    index = []
    for dump in sorted(folder.glob("*.gcdump")):
        n = int(dump.name.split("-", 1)[0])
        out = subprocess.run(["dotnet", str(dll), str(dump)], capture_output=True, text=True, env=env, timeout=900)
        if out.returncode != 0:
            print(f"{dump.name}: {out.stderr.strip()[-300:]}")
            continue
        dump.with_suffix(".json").write_text(out.stdout, encoding="utf-8")
        prev = old.get(n, {})
        index.append({"n": n, "label": prev.get("label", dump.stem.split("-", 1)[1]), "at": prev.get("at", ""),
                      "took_s": prev.get("took_s", 0), **summarise(json.loads(out.stdout))})
        print(f"{dump.name}: {index[-1]['total_mb']} MB")
    (folder / "heap.json").write_text(json.dumps(index, indent=1), encoding="utf-8")
    return 0


if __name__ == "__main__":
    import os
    import sys
    if len(sys.argv) == 3 and sys.argv[1] == "reread":
        sys.exit(reread(Path(sys.argv[2]), dict(os.environ)))
    print("usage: python3 -m sbtest.heapdump reread <heap folder>")
    sys.exit(2)
