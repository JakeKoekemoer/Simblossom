# Art guide (short)

**Source of truth.** The approved design (`design/exports/`, `design/layout/`) and the extracted art in `assets/` (index: `assets/asset-manifest.json`; fonts in `assets/fonts/`). Use the extracted art; do not redraw it. Spec: `docs/spec/E-assets.md`.

**Look.** "Hedgerow Tales": parchment backgrounds, ink outlines, soft golden-hour tints, hand-drawn proportions. Headings in Fraunces, body in Nunito (several weights).

**Buttons.** One green main action per screen; cream outlined = option; gold = suggested; greyed = still tappable and says why; dark pill = information only; sparkle = tappable world object; x closes a panel; the back chevron goes back a screen; tapping outside a panel closes it.

**Rendering.** All art is SVG, parsed by `Simblossom.Rendering` (343 files, no unknown elements), turned into draw lists and cached as bitmaps (budget 64 MB). The farm and village are drawn by a `GraphicsView`; the renderer only draws.

**Authored in code.** Intro pictures, decorations the design leaves out, small icons: drawn with the same palette and ink outlines, explained in code comments.

**Rules.** Colour is never the only cue (add a label, shape or word). No clocks or countdowns in any picture. Large text and Strong outlines settings must keep every screen readable.
