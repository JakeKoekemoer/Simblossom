# Appendix E — Assets, fonts and layout data

## E1. What is in the repo
| Path | What |
|---|---|
| `assets/` | All 345 design assets as named files (342 SVG + 3 WebP backdrops), plus the derived base map `scenes/farm_world_map_nobuildings.svg`. **Use these; do not redraw them.** |
| `assets/asset-manifest.json` | One entry per asset (345 design assets + 1 derived map): `key`, `file`, design `blob` id, `present` (all true), `sha256`. |
| `assets/fonts/` | Static TTFs made from the Google Fonts variable fonts with fontTools: Fraunces 500/600/700/800 + Italic 500 (opsz 72, SOFT 0, WONK 0), Nunito 400/600/700/800. OFL licences alongside. MAUI on Android cannot pick weights from a variable font, so use these files. |
| `design/layout/farm-layout.json` | The farm screen's data, extracted from the design screen: world size 1480 × 700, fields (plots, sign and centre points), every plot centre, lots (key, name, kind, size, plot centres, box, price), build menu (name, effect, cost, sprite size and anchor), building hit boxes, sparkle points, crop sprite frame 96 × 156 with anchor (48, 130), zoom steps, fence levels, and `buildingPlacement` (starting origin and scale for drawing building sprites; tune visually). Asset references are `asset:<key>`. |
| `design/layout/village-layout.json` | Village map building hit boxes and label points (915 × 412 units). |
| `design/layout/farm-nav.json` | Starting walk-blocker data: 18 tree footprints from the map's shadow ellipses, the pond, scarecrow, bee skep, bushes, crates, raised beds, order box, spawn and bench points, and the rules for fences (with gates), buildings and placed objects. Check and correct it with the debug nav overlay. |
| `design/exports/` | The three original design exports. They open offline in a browser and are the visual reference for every screen. |

## E2. Conventions
- Every sprite SVG's coordinate origin (0, 0) is its **ground anchor** (where it touches the ground). Crops: viewBox `-48 -130 96 156`. Paper-doll layers: viewBox `-54 -110 110 122`, origin at the feet. Buildings and build-menu items follow the same rule. Draw a sprite by translating the canvas to the world anchor, scaling, and drawing the SVG at its own coordinates.
- Farm world units = design pixels at zoom 1 (1480 × 700). The farm map SVG has viewBox `-760 -200 1480 700`; world = svg + (760, 200).
- **Draw order** (y-sort): base map → field fences (back halves `_b`) → lot overlays / farmland → plots (soil tint, water tint) → crops, buildings, props, farmer, sorted by anchor y → fence front halves `_f` → sparkles, selection outlines, sign tags → effects (plops, puffs) → HUD (MAUI controls).
- **Base map:** use `assets/scenes/farm_world_map_nobuildings.svg` at runtime. It is the design map with the baked-in farmer group and the four baked-in buildings removed (shapes fully inside each building's hit box), so the walking farmer and the levelled building sprites (`assets/buildings/{building}_lv{n}_*.svg`) can be drawn on top. Keep `farm_world_map.svg` (original) for reference only.
- **Building sprites on the farm:** cottage, shed (storage), greenhouse, coop are drawn from the buildings atlas at their current level using `buildingPlacement` (origin, scale) in `farm-layout.json`. Starting values were fitted by eye; adjust in JSON after looking at an emulator screenshot (Phase 5).
- **Paper-doll farmer** (DES "Farmer wardrobe"): layers drawn bottom to top in one shared 110 × 122 frame: 1 shadow, 2 hair back (long and ponytail only), 3 bottoms, 4 shoes, 5 top, 6 skin, 7 face, 8 hair front, 9 hat, 10 item (right hand). Keys: `farmer/shadow`, `hairb_{long|pony}_{0-4}`, `legs_{olive|denim|cord|charcoal|skirt|cargo|rolled|wide}`, `shoes_{boots|wellies|canvas|clogs|sandals|trainers}`, `top_{oat|berry|sage|stripe|plaid|honey|vest|polo|dots|bib}`, `skin_{0-4}`, `face_{woman|man|nb}`, `hairf_{short|long|pony|bun|curly|crop}_{0-4}`, `hat_{knit|straw|cap|flat|beret|bucket|flowers}`, `item_{can|hoe|basket|pot|crate|rod|flowers|lantern|trowel|seeds}`. Phase 17 added the sixteen pieces after the design's own (vest, polo, dots, bib; cargo, rolled, wide; sandals, trainers; beret, bucket, flowers; flowers, lantern, trowel, seeds): they are authored by `scripts/art/gen-farmer-pieces.js` in the same frame and flat style, and `farmer/item_rod` is now also a creator choice. Any piece of clothing or held item can be drawn recoloured: ask for `farmer/<piece>@<swatch 0-9>` (see `FarmerColours`: ten swatches, and for each piece its main colour and the shades that follow it; the outline and any accent colours never change). Hair colours 0–4 = Chestnut, Black, Blonde, Ginger, Grey. Skins 0–4 = Fair, Peach, Tan, Brown, Deep (DES).
- On the farm the farmer is drawn at scale 0.5 of the doll frame (≈ 61 world units tall; the removed baked figure was a similar size). While walking, the item layer shows the active tool (`item_can` for the watering can, `item_hoe`, `item_basket`, none for seeds).
- **Practice farm (OWN G29–G33):** the child is the player's own doll at scale 0.375 (0.75 of 0.5), shadow and bench offset scaled with it. **Grandpa** is a doll in the same frame and flat style, authored by `scripts/art/gen-farmer-pieces.js`: `farmer/hairf_short_grey` (short grey hair), `farmer/moustache` (drawn right after the face), `farmer/item_stick` (a walking stick), with `face_man`, `top_plaid`, `legs_cord`, `shoes_wellies` and `hat_flat` from the existing pieces and the player's own skin tone. His portrait is `portraits/grandpa.svg`, in the style of the resident portraits. He is drawn only on the practice farm. The child on the message card uses the player's own doll.
- Village map token: the same doll at scale 0.3.

## E3. SVG features the renderer must support
Measured over all 343 SVGs in `assets/`: elements `path` (20,340), `circle` (9,795), `ellipse` (3,293), `rect` (8), `g` (94, with `transform` translate/scale/rotate and `opacity`), `defs`, `radialGradient` (141) and `linearGradient` (2) with `stop` (offset, stop-color, stop-opacity), `pattern` (2). Attributes: `fill`, `stroke`, `stroke-width`, `stroke-linejoin`, `stroke-linecap`, `fill-opacity`, `stroke-opacity`, `opacity`, `stroke-dasharray` (9), `paint-order` (10, "stroke" = draw stroke first), `transform`, `viewBox`, `preserveAspectRatio`. Path commands used: M, L, Q, C, A, V, H, Z and relative m, l, q. 22 arcs use compact flags (`a5 5 0 015 5`): the path tokenizer must read each flag as a single 0/1 digit. Implement our own path parser; don't rely on `PathBuilder.Build` (it reads arc flags incorrectly in that form and swallows errors in Release). `pattern`: fill with the pattern's first child's fill colour.

## E4. Missing assets — resolved
All 345 design assets are now in `assets/` (11 Nov 2026). 107 of them were not in the original HTML exports (the design screens load them from script data). They were pulled from the design through a temporary export board, which was then deleted from the design. The manifest marks them `"source": "temporary export pack (11 Nov 2026)"`.

**Fallback rule (keep it in code anyway):** if an asset key ever fails to load, draw a simple shape in the Hedgerow Tales style. Use an ink outline `#5A4334` at 1.6 units with round joins, and a fill from the palette: Leaf `#5E8050` or Thatch `#D9B25E` for props, Meadow `#A5BF7A` or soil `#8A6A4E` for tiles, Timber `#9C7650` for fences. Size it to the key's footprint, and log one line in `docs/BLOCKERS.md`.

## E5. Art you author in code (allowed and expected)
Intro storybook illustrations (C2), gates for fence levels 1–2 (B6), sign tags, selection outlines, sparkles, dust and plop puffs, rain streaks, the stamina leaf bar, tool dock frames. Author them as small SVG files in the same style (ink outlines, palette, slight wobble: jitter path points by ±0.6 units when authoring, never per frame) under `assets/authored/` and load them through the same renderer, so everything looks of a piece.

## E6. Art for 0.2.0 (drawn in the design project, approved by the owner before the Phase 23 run)
| Asset | Count | Notes |
|---|---:|---|
| Old Inn, village building | 5 | One per level, in the café's style |
| Chef portrait | 1 | Chat and the Journal's Neighbours tab |
| Dish icons | one for each of the 23 dishes that has none | |
| Kitchen screen header | 1 | Optional cottage-interior strip |
| Star icon, recipe card | 2 | UI icons |
| East base-map section with the river; footbridge broken and mended | 3 | Stitched to the farm map's east edge (world 2280 × 700) |
| Parcel lot overlays and for-sale tags | 4 | Like east, west and south |
| Farmland overlays | 4 | |
| Fence halves | 40 | 4 fields × 5 levels × back and front, made by script (`gen-world.js`) from the existing hand-drawn fences: River meadow, Ford field and Hillside are moved copies; Long acre is one row longer |
| Sprinkler, quality sprinkler | 2 | The spray is code |

Screen boards in the same project cover every new or changed screen (D2, D3). The art is **in `assets/` and the manifest** (86 files, owner approved 7 Dec 2026). Use it; do not redraw it. The generators and `install.js` are in `design/updates/2026-12-07/`.

| Keys | What | Placement |
|---|---|---|
| `dishes/{item id}` (23) | Dish icons, 64 × 64 | The icon for each dish item, including the older jam, pickles, bread, smoked fish and flower bundle |
| `ui/icons/star`, `ui/icons/recipe_card` | UI icons | |
| `props/sprinkler`, `props/sprinkler_quality` | World sprites, ground anchor (0, 0) | Also the item icons |
| `portraits/chef` | Chef portrait | Like the other portraits |
| `buildings/inn_lv{1-5}_*` | The Old Inn | Same frame as the café levels |
| `scenes/village_inn_closed`, `scenes/village_inn_open` | The inn and its lane, in village-map units (915 × 412) | Drawn over `scenes/village_map`: closed at Lv1, open from Lv2. Hit box and label: `design/layout/village-layout.json` (`inn`) |
| `scenes/farm_world_map_east` | East map section, viewBox `720 -200 800 700` | World x 1480 to 2280, beside the base map |
| `farm/footbridge_broken`, `farm/footbridge_mended` | World-sized overlays, viewBox `-760 -200 2280 700` | Over the east section |
| `farm/lots/lot_overlay_{river,ford,hillside,longacre}` | For-sale overlays, viewBox `-760 -200 2280 700` | The three older overlays keep their 1480-wide frame |
| `farm/lots/farmland_{river,ford,hillside,longacre}` | Farmland overlays | Position and size in the layout file |
| `farm/fences/fence_{river,ford,hillside,longacre}_{1-5}_{b,f}` (40) | Fence halves | Position and size in the layout file |

**Layout data:** `design/layout/farm-layout-east.json` (world width 2280, east map, footbridge hit box, the four lots with their plots, farmland, price and sign points, and their fields with fence placement). It adds to `farm-layout.json`; Phase 23 merges it into the game's content copy. Plot ids start `M` (River meadow), `F` (Ford field), `H` (Hillside), `L` (Long acre). Sizes are 3 × 4, 4 × 4, 4 × 4 and 4 × 5 (columns × rows).

No kitchen header picture was drawn (it was optional).

## E-design. The design project brought up to date; mine designs (10 Dec 2026)

- The design project ("SimBlossom — UI & Assets", page "New assets") now shows every manifest asset: board **Added to the library** (wardrobe pieces, tool and creator icons, fish shapes, clutter, decor, visitors, props, scenes), and **Residents & portraits** now includes the Chef, Grandpa and the Foreman. Fence and lot pieces are shown assembled on the 0.2.0 board. The `blob` of each added asset in the manifest is its id in that project.
- Board **Mines · one ore each** holds the designs: Old quarry (stone), Copper mine, Iron mine and Gold mine, each with a sign, seam, worked-out seam, ore icon and cart. Each ore has its own shape (slabs, knobbly nuggets, square blocks, pointed crystals).
- Files: `design/mines/*.svg`, made by `node scripts/art/gen-mines.js`. **The owner approved the stone and iron mines (10 Dec 2026)** and the same script writes their game art (17 files): `scenes/mine_{quarry,iron}_backdrop` (world units, 960 × 640: clearing, rock face, seams, tunnel mouth or hoist, rails, flowers), `props/seam_{stone,iron}` and `_spent` (the nodes, drawn at world size, ground anchor (0, 0)), `props/mine_{cart,sign}_{stone,iron}`, `props/mine_{barrel,crate,fence_a,fence_b,fence_c}`, `ui/icons/{stone,iron}` (the materials' icons). Where each stands and what blocks walking is in `spaces.json`. Copper and gold stay design only: they are not in the game's rules.
