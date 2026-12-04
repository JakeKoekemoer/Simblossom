# Design update, 30 Nov 2026: the logo reads SimBlossom

The owner changed the logo so that Blossom starts with a capital B: **SimBlossom**.
Source: design artifact "Simblossom - UI & Assets" (`claude.ai/artifact/MoE6XsHi357fE4NdxxSR8B`), version `1796033989-b5ab`.
These two pages are copies of the changed boards, kept here as the reference (the HTML exports in `../../exports/` show the earlier logo):

- `AndTitle.dc.html` : the title screen, which shows the logo top left.
- `AssetsBrand.dc.html` : the brand sheet (primary logo, logo on the scene, logo on dark).

What changed against the earlier design:

- **The letter b is now a capital B**, outlined from the same face as the other letters: Fraunces at wght 800, opsz 14, SOFT 0,
  WONK 0. The letters already in the logo match that instance exactly. Like the rest of the "blossom" letters it uses the rose
  gradient, with the same cream outer outline, ink drop shadow and ink stroke.
- The B is 14.2 units wider than the b (viewBox 844 x 200). So that the word stays centred, "Sim" with its blossom and the left
  petal moved 7.1 left, and "lossom" with its shines and the right sprig moved 7.1 right. The B keeps the b's place and its
  3 degree tilt, and its shine sits on the B's stem.
- New asset: `assets/brand/logo.svg` (design blob `5f90c6b120562d2e277a3f74da82d7b5`, which replaces `e58c8f8e60b7c49dfab54bf9618de7b1`).
  The splash screen and the title screen build from that file.
- **Later the same day the name in text became SimBlossom too** (version `1796034803-ade2`): the canvas title
  ("SimBlossom - UI & Assets"), the brand board's title, its heading and its home-screen app label. In the game: the app label,
  the finale heading, the backup, crash-report and save-error wording and the version line in Settings. Code names
  (Simblossom.* projects, namespaces), the package id `com.koekemoer.simblossom` and the logcat tag stay as they were.
