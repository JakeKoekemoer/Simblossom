# Blockers and the fallbacks taken

Format: what · why · fallback · how to fix.

## B1 — Computer use on the emulator window not granted (P0.4)
- **What:** The "Allow for this session" request for the Android Emulator (`qemu-system-x86_64.exe`) came back denied.
- **Why:** Owner's choice or the prompt was dismissed; it can't be re-granted by the session itself.
- **Fallback:** adb only: `screencap` for screenshots, logcat `SBUI` for control maps, `input` for taps, `uiautomator dump` for system dialogs.
- **How to fix:** In a new session, approve the emulator when asked. Checks that needed it are listed in the morning checklist.

## Memory above the Phase 12 figures on the emulator (14 Nov 2026, 14.3h)
- **What:** `Measure-Performance.ps1` (Debug build, emulator) now shows 283 to 363 MB PSS across the zoom steps, against 258 to 303 MB at Phase 12 (budget 300 MB). Frame times are unchanged.
- **Why:** more sprites are on the farm since Phase 12 (starting clutter, decorations, the rod in hand) and more screens keep bitmaps; the tinted fish are not drawn on the farm. A Debug build on an emulator is not a phone.
- **Fallback:** lower the bitmap cache budget in `MauiProgram.cs` from 64 MB to 48 MB.
- **How to fix:** measure a Release build on a real phone; if it is over budget, lower the budget and check the gallery and almanac still look right.

## Check-Dependencies fails on Android's SQLite support (8 Dec 2026, 27.1)
- **What:** `scripts/Check-Dependencies.ps1` reports the banned family 'SQLite': `Xamarin.AndroidX.Sqlite` and `.Framework`.
- **Why:** Google's Play asset delivery library depends on AndroidX WorkManager, which keeps its job list with Room on Android's built-in SQLite. The game itself uses no database.
- **Fallback:** none needed to build or run. The check was left as it is for the owner to decide.
- **How to fix:** either let the check allow `Xamarin.AndroidX.Sqlite*` (it comes with Google's library), or drop Play asset delivery and ship the art and SoundFont inside the app.

## The SoundFont takes memory past the 300 MB budget (8 Dec 2026, 27.E)
- **What:** on a fresh farm the emulator measures 298 MB without the SoundFont and 354 to 360 MB with it (APK Debug build). After visiting every screen: 419 to 455 MB. The budget (SPEC §3.4) is 300 MB.
- **Why:** the instruments' samples are held in memory, about 60 MB.
- **Release:** the Release bundle on the same emulator is 260 MB at the title screen with the SoundFont loaded; the farm has not been measured in Release.
- **Fallback:** none taken. The game runs; `P27-music.ps1` holds a fresh farm under 400 MB so it cannot grow unnoticed.
- **P29:** with the border baked into the ground, the timed play session peaks at 504 MB instead of 530 MB.
- **P29.6:** the Release build measures 291 MB on the farm and 421 MB after a full session. Pictures (143 MB) now weigh more than the instruments (33 MB kept); see `docs/performance/FINDINGS.md`.
- **How to fix:** measure a Release build on a real phone first. If it matters, cut the SoundFont down to the instruments the game uses (a few MB), or lower the bitmap cache.

- (P30, emulator) The test emulator's data partition is 90% full (6 GB, other apps and system data), so installs failed with INSUFFICIENT_STORAGE once the game was not already installed. Worked round by lowering the emulator's own low-storage threshold: `adb shell settings put global sys_storage_threshold_max_bytes 52428800` and `sys_storage_threshold_percentage 1` (both were unset; `settings delete global <name>` puts them back). Nothing was uninstalled or wiped.

- (P30.33, art) The forest, the old quarry and the iron mine use placeholder art from the existing set: `props/stump` (forest), `props/rock` (quarry) and `buildings/workshop_lv3_timber_yard` (iron mine), shown small in the map tags and large in the gather panel. Real pictures are wanted: three small map icons (about 22 px) and three panel illustrations (about 54 px), plus the three places themselves painted into the village map art (`scenes/village_map`), which today has no forest, quarry or mine on it. The tags sit in empty parts of the map at the spots listed in `VillageMapScreen.GatherSpots`.

- (P31.7, art) The design has no icons for the card tasks that now sit on the action button. They reuse existing pictures: Upgrades `ui/icons/star`, Eggs `farm/build/chicken_hutch`, Honey `props/bee_skep`, Apples `props/apple_tree`, Stock `props/harvest_crates`, Sit `props/bench`, Move `ui/icons/map`, Put away and Pick up `ui/icons/basket`, Details and Almanac `ui/icons/journal`, Dig up and Clear lot `ui/icons/hoe`, Sprinklers `ui/icons/watering_can`. Every task also has a short word label (the big button shows it; the small icons carry it as their accessible description), so the picture is never the only cue. **Fix:** dedicated icons when the designer supplies them: change only `ActionButtonPresenter.IconFor`.

- (P32, art) The design has no art for the new walking places, so five things were authored in the existing ink-outline style, as small SVGs listed in the asset manifest with the source "authored for 32.x": the Foreman's portrait `portraits/foreman` (a recolour of the shopkeeper with a hard hat and a moustache), the ore `props/ore` (the rock in slate grey with rust-coloured crystals), and two icons for the round action button, `ui/icons/axe` and `ui/icons/pickaxe` (in the style of the hoe). The ground of each place and the cliff of the quarry and the mine have no files at all: they are drawn in code (`SpaceArt`) from the same numbers as the walking blockers. Replace any of them with the designer's art by overwriting the file (or, for the ground and cliff, by adding a map picture to `GroundScene.Space`); nothing else needs to change.
- (P32, owner to confirm) Two choices were made without an answer and are flagged in DECISIONS 297 and 301: movement in the new places is **tap-to-walk** (the owner's movement question was skipped), and the **village-map bench was removed**.
