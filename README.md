# Potion Craft – Gamepad Stir

Mod de BepInEx 5 para *Potion Craft: Alchemist Simulator*. Con el mando, remueve el caldero y echa
agua con el cucharón con solo mantener un gatillo, sin tener que agarrar la cuchara o el cucharón.

| Mando | Acción |
|---|---|
| RT mantenido | Remover (velocidad normal) |
| RT + LB | Remover ultra lento |
| LT mantenido | Echar agua (velocidad normal) |
| LT + LB | Echar agua ultra lento |

Solo funciona en el laboratorio y sin ningún libro ni menú abierto. Mientras tienes pulsado un gatillo,
LB solo sirve para ir lento (el juego no recibe esa pulsación). Los pasos quedan apuntados en la
receta igual que si lo hicieras a mano.

Cómo funciona: el remover cambia el valor `Cauldron.StirringValue` (sigue dependiendo del calor de
las brasas, igual que en el juego normal). El agua llama a `RecipeMapManager.MoveIndicatorByLadle`,
que es lo mismo que hace el cucharón cuando vierte, incluido el enfriamiento de las brasas.
No se mueve la cuchara ni el cucharón que se ven en pantalla.

## Instalación (Linux + Proton)
1. Descomprime BepInEx 5 (win_x64) en la carpeta del juego.
2. Opciones de lanzamiento en Steam: `WINEDLLOVERRIDES="winhttp=n,b" %command%`
3. Ejecuta `./deploy.sh` (necesita el SDK de .NET 8 en `~/.dotnet`).

## Configuración
Al arrancar el juego por primera vez se crea `BepInEx/config/alfredo.potioncraft.gamepadstir.cfg`:
- `Stir.NormalSpeed` (0.5), `Stir.SlowSpeed` (0.05), `Stir.IgnoreHeat` (false)
- `Pour.NormalSpeed` (1.0), `Pour.SlowSpeed` (0.1)
- `Input.TriggerThreshold`, y teclas opcionales del teclado (`KeyboardStirKey`, `KeyboardPourKey`,
  `KeyboardSlowKey`, con nombres de `UnityEngine.InputSystem.Key`, p. ej. `F`, `G`, `LeftShift`).

Log: `BepInEx/LogOutput.log`.
