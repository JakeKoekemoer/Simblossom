# Art guide (short)

**Source of truth.** The approved design (`design/exports/`, `design/layout/`) and the extracted art in `assets/` (index: `assets/asset-manifest.json`; fonts in `assets/fonts/`). Use the extracted art; do not redraw it. Spec: `docs/spec/E-assets.md`.

**Look.** "Hedgerow Tales": parchment backgrounds, ink outlines, soft golden-hour tints, hand-drawn proportions. Headings in Fraunces, body in Nunito (several weights).

**Buttons.** One green main action per screen; cream outlined = option; gold = suggested; greyed = still tappable and says why; dark pill = information only; sparkle = tappable world object; x closes a panel; the back chevron goes back a screen; tapping outside a panel closes it.

**Rendering.** All art is SVG, parsed by `Simblossom.Rendering` (343 files, no unknown elements), turned into draw lists and cached as bitmaps (budget 64 MB). The farm and village are drawn by a `GraphicsView`; the renderer only draws.

**Authored in code.** Intro pictures, decorations the design leaves out, small icons: drawn with the same palette and ink outlines, explained in code comments.

**Rules.** Colour is never the only cue (add a label, shape or word). No clocks or countdowns in any picture. Large text and Strong outlines settings must keep every screen readable.

**Changed after extraction.** The level 1 field border (the wild hedgerow, `assets/farm/fences/fence_*_1_*.svg`) stands lower and thinner than in the design export: the owner asked for it to be visually smaller (13 Nov). It was not redrawn. `scripts/art/Shrink-Hedge.ps1` scaled every bush of the design's art to 62% about its own centre, so colours, outline weight, flowers and positions are the design's.
