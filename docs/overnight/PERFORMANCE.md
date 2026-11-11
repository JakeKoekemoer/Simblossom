# Performance — emulator numbers

Budgets (SPEC §3.4): 60 fps target (16.6 ms a frame), never under 30 fps, PSS under 300 MB. Real-phone numbers are a morning check (Appendix F4).

Emulator: Pixel 7 API 36 AVD, 2400 × 1080, density 2.625, Debug build (slower than Release).

## P2.7 — farm map from cached tiles (11 Nov 2026)
`Send-Debug.ps1 "mapperf"`: the base map drawn full-screen (914 × 411 dp) from 512 px tiles at each zoom step, 60 frames per step while panning across the map. "Draw" is the time our `Draw` method takes to issue the frame.

| Zoom step | Zoom | Tiles in view | First fill (tiles) | Draw avg | Draw p95 | Draw max | Cache after |
|---|---|---|---|---|---|---|---|
| 1 | 0.5 | 8 | 502 ms (8, includes parsing the map once) | 1.12 ms | 3.79 ms | 8.86 ms | 6.8 MB |
| 2 | 0.65 | 15 | 345 ms (15) | 1.65 ms | 5.75 ms | 7.32 ms | 18.3 MB |
| 3 | 0.8 | 18 | 203 ms (15) | 1.67 ms | 1.75 ms | 32.1 ms | 35.8 MB |
| 4 | 1.0 | 18 | 148 ms (15) | 2.79 ms | 22.0 ms | 40.6 ms | 61.8 MB |
| 5 | 1.25 | 18 | 119 ms (15) | 3.81 ms | 26.0 ms | 40.8 ms | 95.9 MB |

- **Gate (§3.13):** a full-screen redraw from cache must stay under 8 ms. Averages are 1.1–3.8 ms → **passes; the half-resolution fallback is not applied.**
- The p95 and max values at steps 3–5 are frames that panned onto tiles not yet rendered (10–30 ms per new tile). The farm screen will render at most a couple of new tiles per frame and warm the tiles around the view.
- All five zoom levels were kept at once here, which fills the 96 MB budget (3 evictions). The farm screen keeps one zoom level's tiles and drops the others when the zoom settles.
- `dumpsys gfxinfo` over the run (306 frames): 50th percentile 17 ms, 90th 30 ms, 95th 38 ms; 7.8% janky. These include the cache fills.
- `dumpsys meminfo`: total PSS 240 MB with every zoom level cached (worst case) — under the 300 MB budget.
- Tile rendering culls shapes outside the tile, so a tile costs about 10–30 ms instead of the whole map each time.

## P12.3 — farm screen while walking
_Filled in at P12.3._
