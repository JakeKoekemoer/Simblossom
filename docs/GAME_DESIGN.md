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

**Learning the game.** The tutorial is apart from the game. Pressing Begin on a new farm drops the player on a **practice farm**: a small, tidy farm built from their name and look, with no story, no village and no lots for sale, and never saved. It has what each lesson needs: ripe lettuce to pick, turnips already growing, cleared soil, and weeds to clear. A **guided walkthrough** assumes the player knows nothing and waits for them to do each thing: drag to look around, tap + to zoom in, tap - to zoom out (each said in the middle of the screen), then the camera flies to the cottage, the rest of the screen goes light grey and a ring says tap it; it explains the card, the field and the tools, and walks through clearing a weedy plot, planting, watering, picking a ripe lettuce, the satchel, stamina, the village button and going to bed. It never blocks, can be skipped at any time, and ends with **Go to my farm**: the intro storybook, then the real farm and its story. Closing the app in the middle starts the practice again on Continue. How to play can replay it at any time without touching the real farm.

After that, short **tip cards** appear the first time a place opens (the plot card, the satchel, the store, the market and so on), one at a time, never over a story scene or while the walkthrough runs. Every card stays readable in **How to play** (Menu, title screen, Settings, or the card itself), in four sections, with a tick on the ones already seen. Tips (cards and walkthrough) can be switched off in Settings or on the guide screen; what has been seen, and which step the walkthrough is on, is saved with each farm. The text is in `content/tutorial.json` and `content/tips.json`: short, no clocks or countdowns.

**Farm charm.** The farm starts untidy on purpose. A single charm score (shown on the HUD pill beside the stamina bar and explained on the Charm sheet) rises as the player clears the 12 pieces of starting clutter and the weeds, upgrades buildings and fences, grows sunflowers and places decorations, and falls when new land with its own clutter is bought. The label is always in words (Neglected, Untidy, Plain, Tidy, Lovely, Charming) and prices follow it from 0.80 to 1.20 on every sale of produce, with one line under the Sell lists saying why. A new farm reads -100. The Prologue's optional "Tidy the yard", the Shopkeeper's advice, the Morning summary row and a tip card teach it gently; nothing requires it.

**Fishing.** The pond is a place to stand and wait while crops grow. The farmer finds a battered rod behind the cottage door in the Prologue, walks to the south bank and fishes. Fourteen fish live in the pond, from the minnow to one Golden Blossom Carp, and which of them bite depends on the season and the weather (a rainy day wakes the eel, a bright one the mirror carp). The numbers are in `content/fish.json` (Appendix B23).
The pond is a tap target: the farmer walks to a spot on the south bank, faces the water with the rod in hand and the Pond card opens (the state of the water in words, **Cast a line**, **Pond almanac**). Before the rod is found the cast button is greyed and says "You need a rod".
Casting is calm: the line goes out, the bobber waits (no clock is shown), a ripple and a "plip" say something bit, and a tap sets the hook. Reeling is one big button: hold it to lift the green zone and keep the fish's marker inside it. It costs nothing, never moves the day, and on Relaxed pace a fish is never lost; Classic pace lets one slip away if you let go for too long.
Every fish is its own: a colour a little different from its cousins and a length in centimetres, both of which change what it sells for. Fish take a space each in the satchel, the shed or on the stall, sell at the store counter on weekdays, and the weekend crowd sometimes comes for fish. Two common fish make a Smoked fish in the kitchen; the finest are too fine to smoke.
A landed fish is a small event: the Catch card shows it large, says how big it is in words, and asks whether to keep it. The Pond almanac in the Journal collects the fourteen. The Golden Blossom Carp is very rare, once a season at most, and the village hears about it.
Fishing has its own small sounds (a cast, a plop, two plucks for the bite, a ratchet while reeling and a chime that grows with the fish); the golden carp gets a bell fanfare while the music sinks for a moment.
