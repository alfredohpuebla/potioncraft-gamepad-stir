"""Genera docs/controles-laboratorio.pdf (controles del mando en el laboratorio de Potion Craft)."""
import os
import sys

from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (KeepTogether, PageBreak, Paragraph, SimpleDocTemplate, Spacer, Table,
                                TableStyle)

FONT_DIR = "/usr/share/fonts/truetype/dejavu"
pdfmetrics.registerFont(TTFont("DV", f"{FONT_DIR}/DejaVuSans.ttf"))
pdfmetrics.registerFont(TTFont("DVB", f"{FONT_DIR}/DejaVuSans-Bold.ttf"))
pdfmetrics.registerFont(TTFont("DVI", f"{FONT_DIR}/DejaVuSans-Oblique.ttf"))
pdfmetrics.registerFontFamily("DV", normal="DV", bold="DVB", italic="DVI", boldItalic="DVB")

INK = colors.HexColor("#222222")
MUTED = colors.HexColor("#666666")
ACCENT = colors.HexColor("#5b3a8c")  # morado poción
HEAD_BG = colors.HexColor("#ece6f5")
MOD_BG = colors.HexColor("#e6f2ea")
WARN_BG = colors.HexColor("#fbeee0")
FREE_BG = colors.HexColor("#e3eefb")
GRID = colors.HexColor("#c9c3d3")

H1 = ParagraphStyle("H1", fontName="DVB", fontSize=19, leading=23, textColor=ACCENT, spaceAfter=2)
SUB = ParagraphStyle("SUB", fontName="DV", fontSize=9.5, leading=13, textColor=MUTED, spaceAfter=10)
H2 = ParagraphStyle("H2", fontName="DVB", fontSize=13, leading=17, textColor=ACCENT, spaceBefore=12, spaceAfter=5)
H3 = ParagraphStyle("H3", fontName="DVB", fontSize=10.5, leading=14, textColor=INK, spaceBefore=7, spaceAfter=3)
BODY = ParagraphStyle("BODY", fontName="DV", fontSize=9.5, leading=13.2, textColor=INK, alignment=TA_LEFT,
                      spaceAfter=5)
CELL = ParagraphStyle("CELL", fontName="DV", fontSize=8.8, leading=11.6, textColor=INK)
CELLB = ParagraphStyle("CELLB", parent=CELL, fontName="DVB")
CELLH = ParagraphStyle("CELLH", parent=CELL, fontName="DVB", textColor=ACCENT)
NOTE = ParagraphStyle("NOTE", parent=BODY, fontSize=8.5, leading=11.5, textColor=MUTED)
BUL = ParagraphStyle("BUL", parent=BODY, leftIndent=11, bulletIndent=2, spaceAfter=2.5)


def P(text, style=BODY):
    return Paragraph(text, style)


def bullets(items):
    return [Paragraph(t, BUL, bulletText="•") for t in items]


def table(header, rows, widths, row_bg=None):
    """row_bg: dict row_index(1-based, sin cabecera) -> color."""
    data = [[Paragraph(h, CELLH) for h in header]]
    for r in rows:
        data.append([Paragraph(c, CELLB if i == 0 else CELL) for i, c in enumerate(r)])
    t = Table(data, colWidths=widths, repeatRows=1)
    st = [
        ("BACKGROUND", (0, 0), (-1, 0), HEAD_BG),
        ("LINEBELOW", (0, 0), (-1, 0), 0.8, ACCENT),
        ("GRID", (0, 1), (-1, -1), 0.4, GRID),
        ("BOX", (0, 0), (-1, -1), 0.6, GRID),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5),
        ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 3.5),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 3.5),
    ]
    for idx, col in (row_bg or {}).items():
        st.append(("BACKGROUND", (0, idx), (-1, idx), col))
    t.setStyle(TableStyle(st))
    return t


def legend():
    def chip(color, text):
        t = Table([[Paragraph(text, NOTE)]], colWidths=[95 * mm])
        t.setStyle(TableStyle([("BACKGROUND", (0, 0), (-1, -1), color), ("BOX", (0, 0), (-1, -1), 0.4, GRID),
                               ("TOPPADDING", (0, 0), (-1, -1), 2), ("BOTTOMPADDING", (0, 0), (-1, -1), 3)]))
        return t
    t = Table([[chip(MOD_BG, "En verde: lo cambia el mod en el laboratorio")]], colWidths=[100 * mm])
    t.setStyle(TableStyle([("LEFTPADDING", (0, 0), (-1, -1), 0), ("VALIGN", (0, 0), (-1, -1), "MIDDLE")]))
    return t


def on_page(canvas, doc):
    canvas.saveState()
    canvas.setFont("DV", 7.5)
    canvas.setFillColor(MUTED)
    canvas.drawString(18 * mm, 10 * mm, "Potion Craft · controles del mando en el laboratorio · Gamepad Stir 2.1")
    canvas.drawRightString(A4[0] - 18 * mm, 10 * mm, f"{doc.page}")
    canvas.restoreState()


def build(out):
    doc = SimpleDocTemplate(out, pagesize=A4, leftMargin=18 * mm, rightMargin=18 * mm, topMargin=16 * mm,
                            bottomMargin=17 * mm, title="Potion Craft – controles del mando en el laboratorio",
                            author="Gamepad Stir")
    W = A4[0] - 36 * mm
    s = []

    s.append(P("Controles del mando en el laboratorio", H1))
    s.append(P("Potion Craft: Alchemist Simulator, con el mando (8BitDo / estilo Xbox). Qué hace el juego por sí "
               "solo, qué cambia el mod Gamepad Stir 2.1, la barra de ayuda y los ajustes. "
               "Sacado del código del juego, no de la wiki.", SUB))

    # ---------- nombres ----------
    s.append(P("Nombres de los botones", H2))
    s.append(table(
        ["Nombre", "Dónde está"],
        [["L1 / R1", "Botones superiores, los de arriba, pegados al borde del mando "
                     "(en Xbox se llaman LB / RB)."],
         ["L2 / R2", "Gatillos: los de abajo, más grandes, que se aprietan con el índice. Son analógicos "
                     "(el juego sabe cuánto los aprietas). En Xbox se llaman LT / RT."],
         ["L3 / R3", "Hundir el stick izquierdo / derecho como si fuera un botón."],
         ["Select / Start", "Los dos botones pequeños del centro (en Xbox, View y Menu)."],
         ["A / B / X / Y", "Botones de la derecha. En un 8BitDo, A abajo, B derecha, X izquierda, Y arriba."]],
        [32 * mm, W - 32 * mm]))

    # ---------- concepto ----------
    s.append(P("Cómo funciona el mando en el laboratorio", H2))
    s += bullets([
        "<b>Selección por huecos.</b> Con el stick izquierdo no mueves un cursor: saltas entre objetos "
        "(cuchara, cucharón, mano del mortero, fuelle, inventario...).",
        "<b>A agarra.</b> Al pulsar A sobre un objeto, se queda agarrado sin mantener el botón. Mientras lo "
        "tienes, el stick izquierdo lo mueve. A otra vez lo suelta.",
        "<b>B</b> deja el objeto o lo devuelve a su sitio, y si no hay nada que hacer, cancela o vuelve atrás.",
        "<b>X e Y</b> son atajos para echar ingredientes: con un ingrediente del inventario o un montón "
        "seleccionado (en la mesa o en el mortero), X lo echa al mortero e Y al caldero.",
        "<b>R2 mantenido</b> cambia a <i>cursor libre</i>: un cursor normal que mueves con el stick izquierdo, "
        "en vez de saltar de objeto en objeto.",
    ])

    # ---------- tabla original ----------
    s.append(P("Botón por botón: juego original y qué cambia el mod", H2))
    s.append(legend())
    s.append(Spacer(1, 4))
    rows = [
        ["Stick izquierdo", "Saltar entre objetos. Con algo agarrado, lo mueve (remover = mover la cuchara de lado "
                            "a lado). Con el cursor libre, mueve el cursor.", ""],
        ["Stick derecho", "Mover el mapa de la receta. En listas o libros, desplazarse.", ""],
        ["A", "Agarrar / soltar el objeto seleccionado (acción principal).", ""],
        ["B", "Devolver la cuchara o la mano del mortero a su sitio. Con un ingrediente del inventario: echarlo "
              "junto al caldero. Con una poción: ponerla en la balanza. Si no hay nada: atrás o cancelar.", ""],
        ["X", "Ingrediente del inventario, o montón en la mesa: echarlo al <b>mortero</b>.", ""],
        ["Y", "Ingrediente del inventario, o montón en la mesa o <b>en el mortero</b>: echarlo al <b>caldero</b>. Así se pasa lo molido al caldero sin arrastrarlo.", ""],
        ["L1 / R1", "Mantener: zoom del mapa (L1 aleja, R1 acerca). Sobre el inventario o un libro: página "
                    "anterior / siguiente.", "L1: lento. R1: moler. Zoom → R3; pestañas → L1 + ←/→."],
        ["L2", "Mantener: <b>menú radial</b> (libro de recetas, objetivos, talentos, manual, receta legendaria, "
               "mejoras, modo construcción, calendario). Eliges con un stick y lo abres al soltar.",
         "Echar agua. El menú radial pasa a Select."],
        ["R2", "Mantener: <b>cursor libre</b>. En menús de opciones: subir un valor.", "Remover (sin cursor libre)."],
        ["L3", "Centrar el mapa en el frasco (indicador).", ""],
        ["R3", "<b>Nada.</b> El juego no lo usa.", "Zoom del mapa por niveles."],
        ["Cruceta", "Cambiar de habitación (arriba / abajo / izquierda / derecha). En menús: cambiar valores.",
         "↑ mantenido: fuelle (toque corto: subir de cuarto). L1 + ←/→: pestañas del inventario."],
        ["Start", "Menú de pausa.", ""],
        ["Select", "Menú de pausa. <b>Hace lo mismo que Start.</b>", "Menú radial. En la pausa: ajustes del mod."],
    ]
    bg = {7: MOD_BG, 8: MOD_BG, 9: MOD_BG, 11: MOD_BG, 12: MOD_BG, 14: MOD_BG}
    s.append(table(["Botón", "Qué hace en el laboratorio", "Relación con el mod"], rows,
                   [27 * mm, W - 27 * mm - 46 * mm, 46 * mm], bg))

    # ---------- tareas ----------
    s.append(KeepTogether([P("Cómo se hace cada tarea sin mod", H2), table(
        ["Tarea", "Pasos", "Qué decide el resultado"],
        [["Remover", "Seleccionar la cuchara con el stick izquierdo → A (se queda agarrada) → mover el stick "
                     "izquierdo de lado a lado → A para soltar.",
          "Lo <b>rápido</b> que mueves el stick y <b>cuánto</b> lo inclinas. También el calor del fuelle: con "
          "las brasas frías se avanza menos."],
         ["Echar agua", "Seleccionar el cucharón → A → inclinarlo con el stick → A para soltar.",
          "Cuanto más lo inclinas, más grueso es el chorro y más rápido va el frasco hacia el centro. "
          "También enfría las brasas."],
         ["Mortero", "Con el ingrediente en el inventario, X lo echa al mortero → seleccionar la mano del mortero → "
                     "A → moverla con el stick.",
          "Primero se rompen los trozos y luego se muele el polvo. Cuenta la velocidad y el giro de la mano. "
          "Molerlo solo en parte cambia la longitud del camino."],
         ["Echar al caldero", "Ingrediente en el inventario → Y. Lo molido: seleccionar lo que hay en el mortero → Y.",
          "Sin arrastrar nada."],
         ["Calentar", "Seleccionar el fuelle → A → bombear con el stick.", ""]],
        [26 * mm, 72 * mm, W - 98 * mm])]))

    # ---------- mod 2.0 ----------
    s.append(PageBreak())
    s.append(P("Lo que hace el mod (Gamepad Stir 2.1)", H2))
    s.append(P("Solo actúa en el laboratorio, sin libros ni menús abiertos. No hace falta agarrar nada: mantienes "
               "el botón y el frasco avanza. La cuchara, el cucharón y la mano del mortero que ves no se mueven, "
               "pero el juego apunta los pasos en la receta igual que si lo hicieras a mano."))
    s.append(table(
        ["Botones", "Acción", "Detalle"],
        [["R2 mantenido", "Remover", "Sigue dependiendo del calor, como en el juego (se puede quitar)."],
         ["L2 mantenido", "Echar agua", "También enfría las brasas, como el cucharón."],
         ["R1 mantenido", "Moler", "Empieza tras 0,18 s, para que un toque suelto nunca muela. Primero rompe los "
                                   "trozos y luego muele el polvo."],
         ["R1 (mientras lo mantienes)", "Ver el camino del mortero", "El mapa muestra el camino de lo que hay en el "
                                       "mortero y se actualiza mientras mueles: suelta cuando esté donde quieres."],
         ["Cruceta ↑ mantenida", "Fuelle (calentar)", "Se apunta en la receta como el fuelle de verdad. Un toque corto "
                                                      "sigue subiendo al cuarto de arriba."],
         ["R1 dos toques", "Vaciar el mortero en el caldero", "Lo mismo que seleccionar lo molido y pulsar Y. "
                                                              "No muele nada."],
         ["L1 + R2 / L2 / R1 / ↑", "Lo mismo, ultra lento", "L1 se puede pulsar antes o durante."],
         ["R3", "Zoom del mapa por niveles", "Cada pulsación acerca un nivel; desde el máximo vuelve al primero."],
         ["L1 + ← / →", "Pestaña anterior / siguiente del inventario", "Antes iba con L1 / R1."],
         ["Select", "Menú radial", "Antes iba con L2. Se mantiene, eliges con el stick y se abre al soltar."]],
        [37 * mm, 46 * mm, W - 83 * mm], {i: MOD_BG for i in range(1, 11)}))
    s.append(Spacer(1, 4))
    s += bullets([
        "<b>En el laboratorio el juego ya no recibe</b> L1, R1, L2 ni R2 (adiós al zoom con L1/R1 y al cursor libre "
        "con R2). Fuera del laboratorio, y con libros o menús abiertos, todo funciona como en el juego.",
        "<b>Start</b> abre la pausa; Select ya no.",
        "<b>Cruceta ↑ en el laboratorio:</b> el mod espera 0,2 s para saber si es toque (subir de cuarto) o "
        "pulsación (fuelle).",
    ])

    s.append(P("Barra de ayuda", H2))
    s.append(P("Una línea abajo de la pantalla en el laboratorio. A la izquierda, lo que puedes hacer con lo que "
               "tienes seleccionado; a la derecha, los botones del mod (y «(lento)» mientras pulsas L1). Ejemplos:"))
    s.append(table(
        ["Seleccionado", "La barra dice"],
        [["Ingrediente del inventario", "Y al caldero · X al mortero · B junto al caldero · A coger · L1+←/→ pestañas"],
         ["Poción del inventario", "B a la balanza · A coger · L1+←/→ pestañas"],
         ["Montón (mesa o mortero)", "Y al caldero · X al mortero · A coger"],
         ["Cuchara / mano del mortero", "A agarrar · B devolver a su sitio"],
         ["Algo agarrado", "Stick izq. mover · A soltar (· B guardar)"],
         ["Nada", "Stick izq. elegir · Cruceta habitación"]],
        [48 * mm, W - 48 * mm]))

    s.append(KeepTogether([P("Ajustes (desde el menú de pausa)", H2), P("Con la pausa abierta (Start), pulsa <b>Select</b>. Se abre el panel del mod; mientras está abierto "
               "el juego no recibe el mando. ↑/↓ elegir, ←/→ cambiar (mantén para ir más rápido), A sí/no, "
               "B / Select / Start cerrar. Se guarda al cerrar. También funciona con el ratón. Tiene el aspecto de los "
               "menús del juego (pergamino, su fuente y sus deslizadores)."), table(
        ["Ajuste", "Por defecto"],
        [["Remover / Remover lento (L1)", "0,50 / 0,050"],
         ["Agua / Agua lenta (L1)", "1,00 / 0,100"],
         ["Moler / Moler lento (L1)", "0,50 / 0,100 (1 = 12 golpes/s y polvo completo en ~1,3 s)"],
         ["Fuelle / Fuelle lento (L1)", "0,50 / 0,100 (1 = 1,5 de calor por segundo; el calor máximo es 1)"],
         ["Ver el camino del mortero con R1", "Sí"],
         ["Remover depende del calor", "Sí"],
         ["Barra de ayuda", "Sí"],
         ["R2 sin cursor libre en el laboratorio", "Sí"],
         ["Niveles de zoom (R3)", "4"]],
        [70 * mm, W - 70 * mm]), P("Todo queda en <i>BepInEx/config/alfredo.potioncraft.gamepadstir.cfg</i>, en la carpeta del juego.",
               NOTE)]))


    doc.build(s, onFirstPage=on_page, onLaterPages=on_page)


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                                            "controles-laboratorio.pdf")
    build(out)
    print(out)
