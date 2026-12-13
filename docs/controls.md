# Gamepad controls in Potion Craft (with Gamepad Stir)

What the game does with a gamepad on its own, what the mod changes, and how to use the help bar and the
settings. Taken from the game's code (version 2.0.2.0), not from the wiki.

*[Versión en español](controles.md)*

## Button names

| Name | Where |
|---|---|
| L1 / R1 | Shoulder buttons (Xbox: LB / RB). |
| L2 / R2 | Triggers, analog (Xbox: LT / RT). |
| L3 / R3 | Clicking the left / right stick. |
| Select / Start | The two small centre buttons (Xbox: View and Menu). |
| A / B / X / Y | Face buttons, Xbox layout: A bottom, B right, X left, Y top. |

## How the gamepad works in the game

- **Slot selection.** The left stick does not move a cursor: it jumps between objects (spoon, ladle,
  pestle, bellows, inventory…).
- **A grabs.** Pressing A on an object grabs it without holding the button; the left stick then moves it.
  A again drops it.
- **B puts away.** A loose object (potion, watering can, decoration…) goes back to the inventory, like a
  right click. The spoon and pestle go back to their place. With nothing to do, B cancels or goes back.
- **X and Y** are shortcuts for ingredients: with an inventory ingredient or a pile selected (on the table or
  in the mortar), X throws it into the mortar and Y into the cauldron.
- **Holding R2** enables the *free cursor*, a regular cursor moved with the left stick. In the lab, with the
  mod, R2 stirs instead.

## Lab: button by button

The "With the mod" column is empty when the button does the same as in the original game.

| Button | Original game | With the mod |
|---|---|---|
| Left stick | Jump between objects. With something grabbed, move it (stirring = moving the spoon side to side). | |
| Right stick | Move the recipe map. In lists and books, scroll. | |
| A | Grab / drop the selected object. | |
| B | Put away or back in place. Inventory ingredient: throw it next to the cauldron. Potion: onto the scales. | |
| X | Inventory ingredient or pile on the table: into the **mortar**. | |
| Y | Inventory ingredient or pile on the table or in the mortar: into the **cauldron**. | |
| L1 / R1 | Hold: map zoom. On the inventory or a book: previous / next page. | **L1**: slow modifier. **R1**: grind; double tap: empty the mortar. |
| L2 | Hold: radial menu (books, talents, build mode, calendar…). | **Bellows.** The radial menu moves to Select. |
| R2 | Hold: free cursor. | **Stir.** |
| L3 | Centre the map on the potion. | |
| R3 | Nothing. | **Map zoom by levels.** |
| D-pad | Change room. In menus: change values. | **Hold ↑: pour water** (a short tap still goes up). **L1 + ←/→**: inventory tabs. |
| Start | Pause. | |
| Select | Pause (same as Start). | **Radial menu.** In the pause menu: mod settings. |

## Doing each task without the mod

| Task | Steps | What decides the result |
|---|---|---|
| Stir | Select the spoon → A → move the left stick side to side → A to drop. | How fast and how far you move the stick. Cold coals make it slower. |
| Pour water | Select the ladle → A → tilt it with the stick → A. | The more you tilt it, the thicker the stream and the faster the potion moves to the centre. It also cools the coals. |
| Grind | Inventory ingredient → X (into the mortar) → select the pestle → A → move it with the stick. | First the pieces break, then the powder is ground. Grinding only partly gives a shorter path. |
| Add to the cauldron | Inventory ingredient → Y. Ground ingredient: select the mortar → Y. | |
| Heat | Select the bellows → A → pump with the stick. | |

## What the mod does in the lab

It only acts in the lab, with no book or menu open. You don't grab anything: hold the button and the tool
moves on screen while the potion advances. The game records the steps in the recipe as if done by hand.

| Buttons | Action | Details |
|---|---|---|
| Hold R2 | Stir | Depends on heat like in the game (can be turned off). |
| Hold ↑ | Pour water | Starts after 0.2 s; a short tap still goes to the upper room. Cools the coals like the ladle. |
| Hold L2 | Bellows | Recorded in the recipe like the real bellows. |
| Hold R1 | Grind | Starts after 0.18 s so a single tap never grinds. The map path grows at a constant speed, and while R1 is held the map shows the path of what is in the mortar: release when it is where you want. |
| R1 double tap | Empty the mortar into the cauldron | Same as selecting the ground ingredient and pressing Y. Never grinds. |
| L1 + any of the above | Same, ultra slow | L1 can be pressed before or during. |
| R3 | Map zoom by levels | From the maximum it wraps to the first level. |
| L3 | Centre the map | As in the game. |
| Right stick | Move the map | As in the game. |
| L1 + ← / → | Inventory tabs | Was L1 / R1. |
| L1 + right stick | Inventory compass | Point in a direction and the inventory is sorted by the ingredients that go that way on the map. While L1 is held the right stick does not move the map. |
| Select | Radial menu | Everywhere in the game (was L2). Hold, choose with a stick, release to open. |

Also:

- In the lab **the game no longer receives** L1, R1, L2 or R2. Outside the lab, and with books or menus open,
  they work as usual.
- While stirring or pouring, **the hovered ingredient's path is hidden**, since it looked like the route the
  potion was about to follow (can be turned off).
- The mouse still works as before: the mod only acts while its buttons are held.

## Outside the lab

- **L1 / R1 switch the inventory tabs** even when the inventory is not selected (shop, basement,
  garden…). If something on screen uses L1/R1 (haggling, books, build mode), it still gets them. L1
  switches on release, so it can be held with the right stick without changing the tab.
- **L1 + right stick** also points the inventory compass.

## Books

- **L1 + right stick ← / →** jumps to the previous / next recipe, skipping empty pages. Hold the stick to
  keep going; you see each recipe as it passes and stay on the one shown when you let go.
- **L1 alone** still turns one page, on release. **R1** turns forward as usual.

## Gamepad fixes (whole game)

- **Popups whose button ignored A** (e.g. "Chapter completed"): the cursor was on the button, but the game
  had not selected it. The mod now selects it, so A works on the first press.
- **Shop:** the same for the merchant's items, which sometimes needed several presses after a purchase.

## Help bar

A line at the bottom of the lab, the shop and the garden. On the left, what you can do with what is
selected. On the right, in the lab, the mod's buttons: each action turns green while in use, and the mortar
ones are faded when it is empty. The bar is in English or Spanish (see *Language* below).

| Where | Selected | The bar says |
|---|---|---|
| Lab | Inventory ingredient | Y to cauldron · X to mortar · B next to cauldron · A pick up · L1+←/→ tabs |
| Lab | Inventory potion | B to the scales · A pick up · L1+←/→ tabs |
| Lab | Pile (table or mortar) | Y to cauldron · X to mortar · A pick up |
| Lab | Spoon / pestle | A grab · B put back |
| Anywhere | Something grabbed | L stick move · A drop · B put away |
| Shop | Haggling not started | L1/R1 haggle difficulty · A press |
| Shop | Haggling | A haggle when the pointer crosses a band |
| Shop | Merchant's item | A pick up (drop in your inventory: buy) |
| Shop | Dialogue | A answer · L stick other answer |
| Garden | Plant | A harvest (if ready) |
| Garden | Watering can grabbed | L stick carry it over the plants · A drop · B put away |
| Garden | Potion grabbed | A drop on a plant: apply the potion |
| Garden | Build mode | A pick up to move / place · L1/R1 variant · B put away |

## Other rooms (original game)

| Room | Specific controls |
|---|---|
| Shop | Haggling: L1/R1 choose the difficulty before starting, A haggles. In the inventory, B puts a potion onto the scales. |
| Garden | A harvests plants. In build mode, L1/R1 switch the variant of the object being placed. |
| Basement | Alchemy machine slots: B takes the contents back to the inventory. |
| Bedroom | Everything with A (sleep, book, talents). |
| Books | L1/R1 turn pages, the right stick scrolls. |

## Settings

With the pause menu open (Start), press **Select**. While the panel is open, the game does not receive the
gamepad.

- ↑/↓ select, ←/→ change (hold to go faster), A toggles, B / Select / Start close.
- Saved on close. The mouse works too.

| Setting | Default |
|---|---|
| Stir: normal (R2) / slow (L1 + R2) | 50 % / 5 % |
| Stirring depends on heat | On |
| Water: normal (↑) / slow (L1 + ↑) | 100 % / 10 % |
| Grind: normal (R1) / slow (L1 + R1) | 50 % / 10 % (100 % = a full grind in about 2 s) |
| Show path while grinding | On |
| Bellows: normal (L2) / slow (L1 + L2) | 50 % / 10 % (100 % = 1.5 heat per second; the maximum is 1) |
| Hide path while stirring / pouring | On |
| Help bar | On |
| Block the free cursor (R2) in the lab | On |
| Zoom levels (R3) | 4 |
| Idioma / Language | Auto (Spanish if the game is in Spanish, English otherwise) |

Everything is stored in `BepInEx/config/alfredo.potioncraft.gamepadstir.cfg` in the game folder. The
`[Input]` section also holds the trigger threshold, the R1 double-tap window and the R1 / ↑ hold delays.
