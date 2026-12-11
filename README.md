# Potion Craft – Gamepad Stir

Mod de BepInEx 5 para *Potion Craft: Alchemist Simulator*. Con el mando, remueve el caldero y echa
agua con el cucharón con solo mantener un gatillo, sin tener que agarrar la cuchara o el cucharón.

| Mando | Acción |
|---|---|
| RT mantenido | Remover (velocidad normal) |
| LB + RT | Remover ultra lento |
| R3 (hundir el stick derecho) mantenido | Echar agua (velocidad normal) |
| LB + R3 | Echar agua ultra lento |

Solo funciona en el laboratorio y sin ningún libro ni menú abierto. LT no se toca, porque el juego lo
usa para el menú radial, y R3 es el único botón que el juego no usa.

LB en el laboratorio: el mod lo retiene `LbDelayMs` (250 ms). Si en ese tiempo pulsas RT o R3, LB
solo sirve para ir lento y el juego no lo recibe; así puedes pulsar LB primero y empezar ya en lento.
Si no, el juego recibe LB con ese retraso (zoom del mapa, páginas del inventario). Si pulsas LB
cuando ya estás removiendo, pasa a lento al momento.

Los pasos quedan apuntados en la receta igual que si lo hicieras a mano.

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
- `Input.TriggerThreshold`, `Input.LbDelayMs`, y teclas opcionales del teclado (`KeyboardStirKey`, `KeyboardPourKey`,
  `KeyboardSlowKey`, con nombres de `UnityEngine.InputSystem.Key`, p. ej. `F`, `G`, `LeftShift`).

Log: `BepInEx/LogOutput.log`.
