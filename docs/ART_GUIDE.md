# Art guide (short)

**Source of truth.** The approved design (`design/exports/`, `design/layout/`) and the extracted art in `assets/` (index: `assets/asset-manifest.json`; fonts in `assets/fonts/`). Use the extracted art; do not redraw it. Spec: `docs/spec/E-assets.md`.

**Look.** "Hedgerow Tales": parchment backgrounds, ink outlines, soft golden-hour tints, hand-drawn proportions. Headings in Fraunces, body in Nunito (several weights).

**Buttons.** One green main action per screen; cream outlined = option; gold = suggested; greyed = still tappable and says why; dark pill = information only; sparkle = tappable world object; x closes a panel; the back chevron goes back a screen; tapping outside a panel closes it.

**Rendering.** All art is SVG, parsed by `Simblossom.Rendering` (343 files, no unknown elements), turned into draw lists and cached as bitmaps (budget 64 MB). The farm and village are drawn by a `GraphicsView`; the renderer only draws.

**Authored in code.** Intro pictures, decorations the design leaves out, small icons: drawn with the same palette and ink outlines, explained in code comments.

**Rules.** Colour is never the only cue (add a label, shape or word). No clocks or countdowns in any picture. Large text and Strong outlines settings must keep every screen readable.

**Changed after extraction.** The level 1 field border (the wild hedgerow, `assets/farm/fences/fence_*_1_*.svg`) stands lower and thinner than in the design export: the owner asked for it to be visually smaller (13 Nov). It was not redrawn. `scripts/art/Shrink-Hedge.ps1` scaled every bush of the design's art to 62% about its own centre, so colours, outline weight, flowers and positions are the design's.

**Clutter and decoration props (SB-18, SB-19).** Twelve small props authored in code-drawn SVG in the same ink-outline style (`#5A4334`, origin at the ground anchor, a soft ground shadow): rubbish pile, broken crate, old tyre, rusty bathtub, fallen branch and bramble thicket (`assets/props/clutter_*.svg`), and planter box, bird bath, bunting, stepping stones, wind chime and the wall print (`assets/props/decor_*.svg`). The flower bed, lantern post, scarecrow, garden bench (the rest bench) and rail fence reuse the design's art. Both sets are drawn at 0.62 scale, y-sorted with the other props; the print hangs on the cottage wall and always draws over it.
