# Potion Craft – Gamepad Stir

A [BepInEx 5](https://github.com/BepInEx/BepInEx) mod for *Potion Craft: Alchemist Simulator* that makes
brewing with a gamepad precise. Instead of grabbing the spoon, the ladle, the pestle or the bellows and
dragging them around, you **hold a button**, with a modifier for an ultra-slow speed. With it, gamepad
control is finer than with a mouse.

*(Versión en español más abajo.)*

## Features

- **Hold-to-use tools in the lab:** stir, pour water, grind and pump the bellows at two speeds (normal
  and slow), adjustable in game. The tools move on screen while you use them.
- **Constant grinding speed:** the path on the map grows at a steady rate, whatever the ingredient.
- **Mortar path preview** while R1 is held, so you can stop grinding exactly where you want.
- **Help bar** at the bottom of the lab, the shop and the garden, showing what each button does right
  now (including the game's hidden quick actions, such as X/Y to throw an ingredient into the
  mortar or cauldron).
- **R3 map zoom** by levels, wrapping back to the first one.
- **L1 + right stick** points the inventory's compass (sort ingredients by map direction), and outside
  the lab **L1 / R1 switch inventory tabs** wherever the focus is.
- **Books:** hold L1 and push the right stick left/right to jump to the previous/next recipe (hold the
  stick to keep going). A plain L1 tap still turns one page.
- **Radial menu on Select** (L2 is freed for the bellows).
- **In-game settings panel** styled like the game's menus: open the pause menu (Start) and press Select.
- **English / Spanish texts**, following the game's language by default.
- **Fixes:** popups whose OK button ignored A (e.g. "chapter completed") and shop items that needed
  several presses now react on the first A press.

The mod's texts (help bar and settings) are in **English or Spanish**: by default they follow the game's
language.

**Full guide:** [docs/controls.md](docs/controls.md), with every button in the original game and with
the mod, the help bar, other rooms and all settings.

## Controls in the lab

| Button | Action |
|---|---|
| R2 (hold) | Stir |
| D-pad ↑ (hold) | Pour water (a short tap still goes to the upper room) |
| L2 (hold) | Bellows |
| R1 (hold) | Grind (the map shows the mortar's path meanwhile) |
| R1 ×2 | Empty the mortar into the cauldron |
| L1 + any of the above | Same, ultra slow |
| R3 | Map zoom by levels |
| L3 | Centre the map on the potion |
| Right stick | Move the map |
| L1 + ← / → | Inventory tabs |
| L1 + right stick | Inventory compass: sort by map direction |
| L1 + right stick ← / → (book open) | Previous / next recipe |
| Select | Radial menu (anywhere in the game) |
| Start → Select | Mod settings |

While stirring or pouring, the path preview of the hovered ingredient is hidden, since it looked
like the route the potion was about to follow (this can be turned off).

## Installation

1. Install **BepInEx 5** (x64, Mono build, e.g. `BepInEx_win_x64_5.4.23.2.zip`) into the game folder,
   next to `Potion Craft.exe`.
2. **Linux / Steam Deck (Proton) only:** set the Steam launch options to
   `WINEDLLOVERRIDES="winhttp=n,b" %command%`.
3. Download `PotionCraftGamepadStir.dll` from the [Releases](../../releases) page and put it in
   `BepInEx/plugins/`.

Settings are saved in `BepInEx/config/alfredo.potioncraft.gamepadstir.cfg`, and the log in
`BepInEx/LogOutput.log`.

The settings panel and help bar use the game's own art (parchment, leaf border, font), read
from your installation at runtime. The mod does not include any of the game's files.

## Building

Requires the .NET SDK (8 or newer) and the game installed (the project references its assemblies):

```sh
dotnet build src -c Release -p:GameDir="/path/to/Potion Craft"
```

`deploy.sh` builds and copies the DLL into the game's `BepInEx/plugins` (defaults to the usual Steam path
on Linux). Tested with game version 2.0.2.0 and BepInEx 5.4.23.2.

## How it works (short)

- **Stirring:** overrides the value `Cauldron.UpdateStirringValue` computes from the spoon's motion.
- **Water:** calls `RecipeMapManager.MoveIndicatorByLadle`, as the ladle does when tilted.
- **Grinding:** smashes pieces with `IngredientFromStack.TryToGrind` and grinds the powder linearly, so
  the overall grind status grows at a constant rate.
- **Bellows:** adds heat like `BellowsCoals.Heat_Update` and records it in the recipe the same way.
- **Animations:** the ladle and bellows are rotated, and the spoon and pestle are driven through their
  rigidbodies. The effects the game would derive from that movement are blocked, so only the mod's
  values count.
- **Buttons the game must not see** in the lab are masked with postfixes on `UpdateGamepadInput`.

## License

[MIT](LICENSE). *Potion Craft* is a trademark of niceplay games and tinyBuild; this is an unofficial fan mod.

---

## En español

Mod de BepInEx 5 para *Potion Craft: Alchemist Simulator*. Con el mando, en vez de coger y arrastrar la
cuchara, el cazo, la mano del mortero o el fuelle, **mantienes un botón**, con L1 para ir ultra lento. Los
utensilios se mueven en pantalla mientras los usas.

**Controles en el laboratorio:** R2 remover · ↑ mantenido agua (un toque corto sigue llevando arriba) ·
L2 fuelle · R1 moler (se ve el camino del mortero) · R1 dos veces vaciar el mortero en el caldero ·
L1 + cualquiera de ellos, lento · R3 zoom por niveles · L3 centrar · stick derecho mover el mapa ·
L1 + ←/→ pestañas del inventario · L1 + stick derecho, rosa de los vientos del inventario (con un libro
abierto, receta anterior o siguiente) ·
Select menú radial · Start y luego Select, ajustes del mod.

**Además:** el molido avanza a velocidad constante y hay una barra de ayuda en el laboratorio, la tienda
y el jardín. Mientras remueves o echas agua se oculta el camino del ingrediente señalado. Arregla los
avisos cuyo botón «Vale» no respondía a la A, y los objetos de la tienda que necesitaban varios intentos.

**Guía completa:** [docs/controles.md](docs/controles.md), con todos los botones del juego y del mod,
la barra de ayuda, otras habitaciones y los ajustes. Los textos del mod salen en español o en inglés (por
defecto, en el idioma del juego).

**Instalación:**
1. Instala BepInEx 5 (x64) en la carpeta del juego.
2. Solo en Linux con Proton, pon en las opciones de lanzamiento de Steam
   `WINEDLLOVERRIDES="winhttp=n,b" %command%`.
3. Copia `PotionCraftGamepadStir.dll` (de la página de *Releases*) en `BepInEx/plugins/`.
