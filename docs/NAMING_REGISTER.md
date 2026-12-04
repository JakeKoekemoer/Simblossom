# Naming register

| Thing | Name in the game | Id in code and content |
|---|---|---|
| Player home | Cottage (the farmhouse, 10 levels) | `cottage` |
| Storage | Tool shed | `shed` |
| Glass house | Greenhouse | `greenhouse` |
| Hens | Chicken coop | `coop` |
| Player stall | Market stall | `stall` |
| Shop | General store | `store` |
| Crafting | Workshop (tabs: Tools, Farm items, Mill) | `workshop` |
| Flour | Mill | `mill` |
| Cafe | Cafe | `cafe` |
| Trade | Co-op depot | `depot` |
| Transport | Bus stop | `bus` |
| Neighbours | Shopkeeper, Cafe owner, School cook, Care worker, Delivery driver, Neighbouring grower, Market regular | `shopkeeper`, `cafe_owner`, `school_cook`, `care_worker`, `delivery_driver`, `neighbouring_grower`, `market_regular` |
| Chapters | Prologue to Chapter 5 | chapter numbers 0 to 5 |
| Tutorial | Tip card, How to play (sections: Getting started, On the farm, Around the village, Neighbours and story) | `TipDef`, `tip` panel, `guide` screen, flags `tip.<id>`, setting `Tips` |
| Walkthrough | Guided walkthrough, coach (steps in tutorial.json) | `TutorialDef`, `CoachOverlay`, flags `tutorial.step`, `tutorial.done`, `tutorial.pending` |
| Practice farm | Practice farm | `PracticeFarm`, flag `practice`, `GameServices.BeginPractice` / `EndPractice` |
| Grandpa | Grandpa (the practice farm companion, a memory), the child (the player drawn smaller) | `CompanionFollower`, `CompanionPose`, `GameSession.Companion`, `GameSession.FarmerIsChild`, `TutorialSpeakers`, `TutorialStepDef.Speaker` / `Reply`, `{name}`, `DollLayers.Grandpa`, `portraits/grandpa` |
| Pace | Relaxed / Classic | `Pace.Relaxed`, `Pace.Classic` |
| Quality | Low / Fair / High / Exceptional | `Quality` enum |
| Order slip | Order slip (story, weekly, pooled) | slip ids (story 1 to 29, weekly from 30) |
| Counters | story counters | flags named `stat.*` |
| Screens | Title, New farm, Farm, Menu, Settings and so on | `ScreenHost` ids (`title`, `newfarm`, `farm`, `menu`, `settings`, ...) |
| Automation ids | `screen.control` | for example `farm.hud.map`, `satchel.tab.seeds` |

Rule: player-facing words are British English and live in content or `Strings`; ids are lower-case ASCII with dots or underscores.
