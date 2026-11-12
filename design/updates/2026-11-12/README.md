# Design update, 12 Nov 2026: the character creator

The owner changed the approved design of the character creator on New game (and the Wardrobe, which shares it).
Source: design artifact "Simblossom - UI & Assets" (`claude.ai/artifact/MoE6XsHi357fE4NdxxSR8B`), version `1794489295-0a30`.
These two pages are copies of the changed screens, kept here as the reference (the HTML exports in `../../exports/` are the earlier version):

- `AndNewFarm.dc.html` : New farm, step 1 (your farmer) and step 2 (name your farm).
- `AndWardrobe.dc.html` : the Wardrobe, with the same editor.

What changed against the earlier design:

- **Top bar** on both: the title, **Surprise me** (moved up here) and, on New farm, a two-bar **Step 1 of 2** indicator.
- **Left card**: the farmer in a round green backdrop, the name, "Woman . she/her" (and "of {farm}" on step 2).
- **Icon tabs**: Skin, Hair, Top, Bottoms, Shoes, Hat, Item each have an icon above the label.
- **Option tiles** are 6 across, each a zoomed picture of just that piece on the farmer (not a whole small farmer), with its full name
  (Oatmeal knit, Berry jumper, Floral skirt, Wooden clogs...). Hair colour swatches sit in a row above them on the Hair tab.
- **Bottom bar**: **Previous category** and **Next category** (each shows the category it goes to; greyed at the ends) either side of
  the **Woman / Man / Non-binary** choice, now three icon buttons in one pill instead of text buttons at the top.
- New farm: **Finish: Name your farm** (was "Next: name your farm"); step 2 has the pace as one pill with a note, the line
  "Your farm saves on this phone. No account, no internet needed.", **Change look** and **Begin**.
- Control count: New farm 12 -> 13 and Wardrobe 7 -> 8 (the Previous / Next row), so the design now lists 148 controls.
- New art: 7 tab icons and 3 gender icons (`assets/ui/icons/creator_*.svg`). Every farmer layer is unchanged.
