# Game design (short)

The numbers live in `docs/spec/B-rules-and-balance.md` and in the content JSON; this page is the shape of the game.

**Promise.** A cosy, offline farming-and-community game. No clocks, no countdowns, no deadlines, no penalties for a slow start. Every order slip says "no deadline".

**The day.** A farm day has stamina, not time. Tools (can, hoe, seeds, basket) cost stamina; sleeping at the cottage or the bench ends the day and runs the night. Pace is chosen at New farm: Relaxed (gentler stamina) or Classic. It can be switched in Settings.

**The farm.** Four fields of plots (levelled up with coins and materials), a tool shed, cottage (10 levels), greenhouse, coop and bought lots (east meadow, road lot) where a stand, shelf or extra buildings go. Overgrown land and debris are cleared by hand. Crops have seeds, stages, water, compost and quality (Low / Fair / High / Exceptional by care).

**The village.** A general store (seeds and supplies, the lease book, order slips), a workshop (tool and farm-item recipes, the mill), a cafe to restore a little at a time, a market square with your stall, and seven neighbours known by role. Walking takes no game time.

**Market.** The stall holds a few spaces; the crowd wants something each day; prices Low / Fair / High change how fast things sell. A market day ends in a results screen with the best seller and the regular.

**Order slips.** Story slips, weekly slips and pooled slips. Slips are packed into crates and delivered by cart; they pay coins and friendship.

**Friendship.** Chat once a day, give a gift (likes pay more). Hearts unlock thank-you items at 3 and 5.

**Story.** Prologue plus five chapters, then a finale choice with two endings (commercial farm, or the cooperative), credits and a post-game that keeps collecting slips. See `STORY_BIBLE.md`.

**Accessibility.** Colour is never the only cue (labels and icons carry meaning); Large text, Strong outlines, Reduced effects, Haptics and Left-handed layout are switches in Settings; every control has an automation id and label.

**Learning the game.** A new farm starts a **guided walkthrough** that assumes the player knows nothing. After the arrival letter it says, in the middle of the screen, what to do and then waits until they do it: drag to look around, tap + to zoom in, tap − to zoom out. Then the camera flies to the cottage and a gold ring says tap it; it explains the card, shows the field and the tools, and walks through clearing a weedy plot, picking seeds, planting, picking the can, watering, stamina, the task chip, the moon and sleeping. It never blocks the game, can be skipped at any time, and can be replayed from How to play.

After that, short **tip cards** appear the first time a place opens (the plot card, the satchel, the store, the market and so on), one at a time, never over a story scene or while the walkthrough runs. Every card stays readable in **How to play** (Menu, title screen, Settings, or the card itself), in four sections, with a tick on the ones already seen. Tips (cards and walkthrough) can be switched off in Settings or on the guide screen; what has been seen, and which step the walkthrough is on, is saved with each farm. The text is in `content/tutorial.json` and `content/tips.json`: short, no clocks or countdowns.
