# Potion Craft – Gamepad Stir

Mod de BepInEx 5 para *Potion Craft: Alchemist Simulator*. Con el mando, remueve, echa agua y muele
manteniendo un botón, sin agarrar la cuchara, el cucharón ni la mano del mortero. Añade además una barra
de ayuda y un panel de ajustes. Guía completa en `docs/controles-laboratorio.pdf` (la genera
`docs/make_controls_pdf.py`).

| Mando (en el laboratorio) | Acción |
|---|---|
| R2 mantenido | Remover |
| L2 mantenido | Echar agua |
| R1 mantenido | Moler (empieza tras `GrindHoldDelayMs`, para que un toque suelto no muela) |
| R1 dos toques | Vaciar el mortero en el caldero |
| L1 + R2 / L2 / R1 | Lo mismo, ultra lento |
| R3 | Zoom del mapa por niveles (desde el máximo vuelve al primero) |
| L1 + ← / → | Pestañas del inventario |
| Select | Menú radial (en todo el juego; antes iba con L2) |
| Select en la pausa | Panel de ajustes del mod |

En el laboratorio, sin menús abiertos, el juego no recibe L1, R1, L2 ni R2. Start abre la pausa y
Select ya no.

Cómo funciona por dentro:
- **Remover:** cambia `Cauldron.StirringValue`.
- **Agua:** llama a `RecipeMapManager.MoveIndicatorByLadle`, lo mismo que hace el cucharón al verter.
- **Moler:** `IngredientFromStack.TryToGrind` para los trozos, y las mismas cuentas que
  `SubstanceGrinding` para el polvo.
- **Vaciar el mortero:** `Stack.VacuumItem` con el modificador de «todo», que es lo que hace Y en el juego.
- **Botones que no recibe el juego:** postfix de `UpdateGamepadInput` en `GamepadButton`, `GamepadTrigger`
  y `GamepadDpad`.
- **Menú radial a Select:** se cambian las teclas de `Commands.showRadialMenu` y `Commands.gamepadMenu`.

## Instalación (Linux + Proton)
1. Descomprime BepInEx 5 (win_x64) en la carpeta del juego.
2. Opciones de lanzamiento en Steam: `WINEDLLOVERRIDES="winhttp=n,b" %command%`
3. Ejecuta `./deploy.sh` (necesita el SDK de .NET 8 en `~/.dotnet`).

## Configuración
Desde el juego: abre la pausa (Start) y pulsa Select. Se guarda en
`BepInEx/config/alfredo.potioncraft.gamepadstir.cfg` (velocidades normal y lenta de remover, agua y moler;
calor; barra de ayuda; cursor libre; niveles de zoom; y en `[Input]`, el umbral de los gatillos, el
tiempo del doble toque y el retraso para empezar a moler).

Log: `BepInEx/LogOutput.log`.
