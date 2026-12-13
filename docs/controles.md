# Controles del mando en Potion Craft (con Gamepad Stir)

Qué hace el juego por sí solo con el mando, qué cambia el mod y cómo se usan la barra de ayuda y los
ajustes. Está sacado del código del juego (versión 2.0.2.0), no de la wiki.

*[English version](controls.md)*

## Nombres de los botones

| Nombre | Dónde está |
|---|---|
| L1 / R1 | Botones superiores, pegados al borde del mando (en Xbox, LB / RB). |
| L2 / R2 | Gatillos: los de abajo, más grandes. Son analógicos (en Xbox, LT / RT). |
| L3 / R3 | Hundir el stick izquierdo / derecho como si fuera un botón. |
| Select / Start | Los dos botones pequeños del centro (en Xbox, View y Menu). |
| A / B / X / Y | Botones de la derecha, con la disposición de Xbox: A abajo, B derecha, X izquierda, Y arriba. |

## Cómo funciona el mando en el juego

- **Selección por huecos.** Con el stick izquierdo no mueves un cursor: saltas entre objetos (cuchara,
  cazo, mano del mortero, fuelle, inventario…).
- **A agarra.** Al pulsar A sobre un objeto, se queda agarrado sin mantener el botón. Mientras lo tienes, el
  stick izquierdo lo mueve. A otra vez lo suelta.
- **B guarda.** Con un objeto suelto (poción, regadera, decoración…), B lo manda de vuelta al inventario,
  como el clic derecho. Con la cuchara o la mano del mortero, B las devuelve a su sitio. Si no hay nada,
  B cancela o vuelve atrás.
- **X e Y** son atajos para echar ingredientes: con un ingrediente del inventario o un montón seleccionado
  (en la mesa o en el mortero), X lo echa al mortero e Y al caldero.
- **R2 mantenido** activa el *cursor libre*: un cursor normal que mueves con el stick izquierdo. En el
  laboratorio, con el mod, R2 se usa para remover.

## Laboratorio: botón por botón

Columna «Con el mod»: vacía si el botón hace lo mismo que en el juego original.

| Botón | Juego original | Con el mod |
|---|---|---|
| Stick izquierdo | Saltar entre objetos. Con algo agarrado, lo mueve (remover = mover la cuchara de lado a lado). | |
| Stick derecho | Mover el mapa de la receta. En listas o libros, desplazarse. | |
| A | Agarrar / soltar el objeto seleccionado. | |
| B | Guardar o devolver a su sitio. Ingrediente del inventario: echarlo junto al caldero. Poción: a la balanza. | |
| X | Ingrediente del inventario o montón en la mesa: al **mortero**. | |
| Y | Ingrediente del inventario o montón en la mesa o en el mortero: al **caldero**. | |
| L1 / R1 | Mantener: zoom del mapa. Sobre el inventario o un libro: página anterior / siguiente. | **L1**: modificador lento. **R1**: moler; dos toques: vaciar el mortero. |
| L2 | Mantener: menú radial (libros, talentos, modo construcción, calendario…). | **Fuelle.** El menú radial pasa a Select. |
| R2 | Mantener: cursor libre. | **Remover.** |
| L3 | Centrar el mapa en el frasco. | |
| R3 | Nada. | **Zoom del mapa por niveles.** |
| Cruceta | Cambiar de habitación. En menús: cambiar valores. | **↑ mantenido: echar agua** (un toque corto sigue subiendo). **L1 + ←/→**: pestañas del inventario. |
| Start | Pausa. | |
| Select | Pausa (igual que Start). | **Menú radial.** En la pausa: ajustes del mod. |

## Cómo se hace cada tarea sin el mod

| Tarea | Pasos | Qué decide el resultado |
|---|---|---|
| Remover | Seleccionar la cuchara → A → mover el stick izquierdo de lado a lado → A para soltar. | Lo rápido que mueves el stick y cuánto lo inclinas. Con las brasas frías se avanza menos. |
| Echar agua | Seleccionar el cazo → A → inclinarlo con el stick → A. | Cuanto más lo inclinas, más chorro y más rápido va el frasco hacia el centro. También enfría las brasas. |
| Moler | Ingrediente en el inventario → X (al mortero) → seleccionar la mano del mortero → A → moverla con el stick. | Primero se rompen los trozos y luego se muele el polvo. Molerlo solo en parte acorta el camino. |
| Echar al caldero | Ingrediente en el inventario → Y. Lo molido: seleccionar el mortero → Y. | |
| Calentar | Seleccionar el fuelle → A → bombear con el stick. | |

## Lo que hace el mod en el laboratorio

Solo actúa en el laboratorio, sin libros ni menús abiertos. No hace falta agarrar nada: mantienes el botón y
el utensilio se mueve en pantalla mientras el frasco avanza. El juego apunta los pasos en la receta igual que
si lo hicieras a mano.

| Botones | Acción | Detalle |
|---|---|---|
| R2 mantenido | Remover | Depende del calor, como en el juego (se puede quitar en los ajustes). |
| ↑ mantenido | Echar agua | Empieza tras 0,2 s; un toque corto sigue subiendo de habitación. Enfría las brasas, como el cazo. |
| L2 mantenido | Fuelle | Se apunta en la receta como el fuelle de verdad. |
| R1 mantenido | Moler | Empieza tras 0,18 s, para que un toque suelto no muela. El camino del mapa crece a velocidad constante, y mientras mantienes R1 se ve el camino de lo que hay en el mortero: suelta cuando esté donde quieres. |
| R1 dos toques | Vaciar el mortero en el caldero | Lo mismo que seleccionar lo molido y pulsar Y. No muele nada. |
| L1 + cualquiera de los anteriores | Lo mismo, ultra lento | L1 se puede pulsar antes o durante. |
| R3 | Zoom del mapa por niveles | Desde el máximo vuelve al primero. |
| L3 | Centrar el mapa | Como en el juego. |
| Stick derecho | Mover el mapa | Como en el juego. |
| L1 + ← / → | Pestañas del inventario | Antes iba con L1 / R1. |
| L1 + stick derecho | Rosa de los vientos del inventario | Apunta en una dirección y el inventario se ordena por los ingredientes que llevan hacia allí en el mapa. Mientras mantienes L1, el stick derecho no mueve el mapa. |
| Select | Menú radial | En todo el juego (antes, L2). Se mantiene, eliges con el stick y se abre al soltar. |

Además:

- En el laboratorio **el juego ya no recibe** L1, R1, L2 ni R2. Fuera del laboratorio, y con libros o menús
  abiertos, funcionan como siempre.
- Mientras remueves o echas agua, **se oculta el camino** del ingrediente señalado, porque parecía la ruta
  que iba a seguir el frasco (se puede desactivar).
- El ratón sigue funcionando igual: el mod solo actúa mientras pulsas sus botones.

## Fuera del laboratorio

- **L1 / R1 cambian las pestañas del inventario** aunque no tengas el inventario seleccionado (tienda,
  sótano, jardín…). Si hay algo en pantalla que usa L1/R1 (regateo, libros, modo construcción), lo sigue
  usando. L1 cambia la pestaña al soltarlo, para poder mantenerlo con el stick derecho sin cambiar de
  pestaña.
- **L1 + stick derecho** también mueve la rosa de los vientos del inventario.

## Libros

- **L1 + stick derecho ← / →** salta a la receta anterior o siguiente, sin pasar por las páginas vacías.
  Si mantienes el stick sigue pasando; ves cada receta al pasar y te quedas en la que se ve al soltar.
- **L1 solo** sigue pasando una página, al soltarlo. **R1** pasa hacia delante como siempre.

## Arreglos para el mando (en todo el juego)

- **Avisos cuyo botón no respondía a la A** (por ejemplo, «Capítulo completado»): la mano estaba sobre el
  botón, pero el juego no lo tenía seleccionado. Ahora el mod lo selecciona y la A funciona a la primera.
- **Tienda:** lo mismo con los objetos del comerciante, que a veces necesitaban varios intentos tras una
  compra.

## Barra de ayuda

Una línea en la parte de abajo del laboratorio, la tienda y el jardín. A la izquierda, lo que puedes hacer
con lo que tienes seleccionado. A la derecha, en el laboratorio, los botones del mod: cada acción se pone
verde mientras la usas, y las del mortero salen apagadas si está vacío.

| Dónde | Seleccionado | La barra dice |
|---|---|---|
| Laboratorio | Ingrediente del inventario | Y al caldero · X al mortero · B junto al caldero · A coger · L1+←/→ pestañas |
| Laboratorio | Poción del inventario | B a la balanza · A coger · L1+←/→ pestañas |
| Laboratorio | Montón (mesa o mortero) | Y al caldero · X al mortero · A coger |
| Laboratorio | Cuchara / mano del mortero | A agarrar · B devolver a su sitio |
| Cualquiera | Algo agarrado | Stick izq. mover · A soltar · B guardar |
| Tienda | Regateo sin empezar | L1/R1 dificultad del regateo · A pulsar |
| Tienda | Regateo en marcha | A regatear cuando el puntero pase por una franja |
| Tienda | Objeto del comerciante | A coger (llévalo a tu inventario: comprar) |
| Tienda | Diálogo | A responder · Stick izq. otra respuesta |
| Jardín | Planta | A recoger (si está lista) |
| Jardín | Regadera agarrada | Stick izq. llevarla sobre las plantas · A soltar · B guardar |
| Jardín | Poción agarrada | A soltar sobre una planta: aplicar la poción |
| Jardín | Modo construcción | A coger para mover / colocar · L1/R1 variante · B guardar |

## Otras habitaciones (juego original)

| Habitación | Controles propios |
|---|---|
| Tienda | Regateo: L1/R1 eligen la dificultad antes de empezar, y A regatea. En el inventario, B pone la poción en la balanza. |
| Jardín | A recoge las plantas. En modo construcción, L1/R1 cambian la variante del objeto que colocas. |
| Sótano | Ranuras de la máquina alquímica: B saca lo que haya y lo devuelve al inventario. |
| Dormitorio | Todo con A (dormir, libro, talentos). |
| Libros | L1/R1 pasan de página y el stick derecho desplaza la lista. |

## Ajustes

Con la pausa abierta (Start), pulsa **Select**. Mientras el panel está abierto, el juego no recibe el mando.

- ↑/↓ eligen, ←/→ cambian (mantén para ir más rápido), A activa o desactiva, B / Select / Start cierran.
- Se guarda al cerrar. También funciona con el ratón.

| Ajuste | Por defecto |
|---|---|
| Remover: normal (R2) / lento (L1 + R2) | 50 % / 5 % |
| Remover depende del calor | Sí |
| Agua: normal (↑) / lenta (L1 + ↑) | 100 % / 10 % |
| Moler: normal (R1) / lento (L1 + R1) | 50 % / 10 % (100 % = molido completo en unos 2 s) |
| Mostrar camino al moler | Sí |
| Fuelle: normal (L2) / lento (L1 + L2) | 50 % / 10 % (100 % = 1,5 de calor por segundo; el máximo es 1) |
| Ocultar camino al remover / echar agua | Sí |
| Barra de ayuda | Sí |
| Bloquear el cursor libre (R2) en el laboratorio | Sí |
| Niveles de zoom (R3) | 4 |
| Idioma / Language | Auto (español si el juego está en español; si no, inglés) |

Todo queda en `BepInEx/config/alfredo.potioncraft.gamepadstir.cfg`, en la carpeta del juego. Ahí están
además los ajustes de `[Input]`: umbral de los gatillos, tiempo del doble toque de R1 y retrasos de R1 y ↑.
