# Decisions made without the owner (one line each)

| # | Step | Decision | Why |
|---|---|---|---|
| 1 | P0.4 | Computer use not granted → every UI check runs through adb; system dialogs adb can't show go to the morning checklist. | Spec §3.13: computer use is optional. |
| 2 | P0.5 | Commit trailer is `Co-Authored-By: Claude <noreply@anthropic.com>` as written in SPEC §5.0. | Repo instructions win over the tool default. |
| 3 | P0 | End check for "nothing pushed" uses `git log origin/live..development`. | `origin/development` doesn't exist and `git remote`/`fetch` are denied. |
| 4 | P0.3 | Emulator starts with `-no-snapshot-save -no-boot-anim`. | Faster, repeatable boots. |
| 5 | P2.1 | TDD is done as: write the test file first, then the code, then run. The separate "watch it fail" run is skipped when the failure would only be a compile error. | Keeps the night moving; every rule still has its tests written before its code. |
| 6 | P2.2 | Group opacity is multiplied into each child's opacity instead of compositing the group off-screen. | No overlapping translucent children in the assets that would show the difference; far cheaper. |
| 7 | P2.2 | The parser also accepts S/T path commands, skew/matrix transforms, rgb() colours, fill-rule and percentages, though the assets don't use them. | Authored art (E5) may; unknown things are still counted, never silently dropped. |
| 8 | P2.6 | The painter places art with canvas Translate + Scale, not ICanvas.ConcatenateTransform. | On Android (MAUI 10.0.110) ConcatenateTransform applied the scale twice; seen in the first gallery screenshot. It is kept only for matrices with rotation or skew, which placement never uses. |
| 9 | P2.6 | Debug commands (DebugReceiver, DebugCommandBus) and a minimal UiProbe arrive now instead of P6.1. | The gallery and the P2.7 timing run need adb control; P6.1 extends them. |
| 10 | P3.1 | Scripts read and write repo text with System.IO.File (UTF-8, no BOM), never Get-Content/Set-Content. | Windows PowerShell 5.1 re-encoded non-ASCII characters in PROGRESS.md; found and repaired in the same step. |
| 11 | P3.3 | Added content/farming.json (water, growth, quality, soil, nibbling, yield numbers); pricing multipliers sit in market.json and satchel/storage sizes in items.json. | SPEC 4.6 lists no file for these numbers, and Appendix B says every number lives in JSON. |
| 12 | P3.3 | Quality scores are whole thousandths (0.90 = 900). | Determinism rule: integers for stats, no floating point in Domain. |
| 13 | P3.3 | A first ContentLoader (Infrastructure) arrives with the content model so rule tests run on the real JSON; P4.5 extends it. | Tests the balance data and the rules together. |
| 14 | P3.9 | A tool action is refused only at 0 stamina; with less than its cost left it still happens and takes what remains. | B12 says actions are refused "at 0"; this keeps stamina a pause, not a punishment (owner D16). |
| 15 | P4.2 | The determinism test of P4.2 compares a full text digest of the state; the same script is compared again as save JSON in P4.5 once the save format exists. | The save repository is a later step; the digest covers every saved field and the random streams. |
| 16 | P4.2 | Night steps 4-7 and 10 (animals, jobs, passive sales, story, morning jobs) are named hooks on the session that later phases fill. | Keeps the B2 order in one method from the start. |
