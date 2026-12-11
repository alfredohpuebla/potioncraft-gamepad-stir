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
        t = Table([[Paragraph(text, NOTE)]], colWidths=[56 * mm])
        t.setStyle(TableStyle([("BACKGROUND", (0, 0), (-1, -1), color), ("BOX", (0, 0), (-1, -1), 0.4, GRID),
                               ("TOPPADDING", (0, 0), (-1, -1), 2), ("BOTTOMPADDING", (0, 0), (-1, -1), 3)]))
        return t
    t = Table([[chip(MOD_BG, "Lo cambia el mod (v1.1)"), chip(WARN_BG, "Choca con el mod"),
                chip(FREE_BG, "Libre o repetido: se puede usar")]], colWidths=[57 * mm] * 3)
    t.setStyle(TableStyle([("LEFTPADDING", (0, 0), (-1, -1), 0), ("VALIGN", (0, 0), (-1, -1), "MIDDLE")]))
    return t


def on_page(canvas, doc):
    canvas.saveState()
    canvas.setFont("DV", 7.5)
    canvas.setFillColor(MUTED)
    canvas.drawString(18 * mm, 10 * mm, "Potion Craft · controles del mando en el laboratorio · Gamepad Stir 1.1")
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
               "solo, qué cambia el mod Gamepad Stir 1.1 y qué botones quedan libres para la siguiente versión. "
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
         ["Back / Start", "Los dos botones pequeños del centro (Select/View y Start/Menu)."],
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
    s.append(P("Botón por botón: juego original", H2))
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
                    "anterior / siguiente.", "L1: el mod lo usa como «lento»."],
        ["L2", "Mantener: <b>menú radial</b> (libro de recetas, objetivos, talentos, manual, receta legendaria, "
               "mejoras, modo construcción, calendario). Eliges con un stick y lo abres al soltar.",
         "No usarlo: el agua con L2 abría este menú."],
        ["R2", "Mantener: <b>cursor libre</b>. En menús de opciones: subir un valor.", "El mod lo usa para remover."],
        ["L3", "Centrar el mapa en el frasco (indicador).", ""],
        ["R3", "<b>Nada.</b> El juego no lo usa.", "El mod lo usa para el agua."],
        ["Cruceta", "Cambiar de habitación (arriba / abajo / izquierda / derecha). En menús: cambiar valores.",
         ""],
        ["Start", "Menú de pausa.", ""],
        ["Back", "Menú de pausa. <b>Hace lo mismo que Start.</b>", "Repetido: se puede reasignar."],
    ]
    bg = {7: MOD_BG, 8: WARN_BG, 9: MOD_BG, 11: MOD_BG, 14: FREE_BG}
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

    # ---------- mod actual ----------
    s.append(P("Lo que hace ahora el mod (Gamepad Stir 1.1)", H2))
    s.append(P("Solo actúa en el laboratorio, sin libros ni menús abiertos. No hace falta agarrar nada: mantienes "
               "el botón y el frasco avanza. La cuchara y el cucharón que ves no se mueven, pero el juego apunta "
               "los pasos en la receta igual que si lo hicieras a mano."))
    s.append(table(
        ["Botones", "Acción", "Valor (configurable)"],
        [["R2 mantenido", "Remover", "0,5 (1 = lo más rápido a mano)"],
         ["L1 y luego R2", "Remover ultra lento", "0,05"],
         ["R3 mantenido", "Echar agua", "1,0 (chorro completo)"],
         ["L1 y luego R3", "Echar agua ultra lento", "0,1"]],
        [38 * mm, 60 * mm, W - 98 * mm], {1: MOD_BG, 2: MOD_BG, 3: MOD_BG, 4: MOD_BG}))
    s.append(Spacer(1, 4))
    s += bullets([
        "<b>L1 en el laboratorio.</b> El mod lo retiene 250 ms. Si en ese tiempo pulsas R2 o R3, L1 solo sirve "
        "para ir lento y el juego no lo recibe. Si no, el juego lo recibe con ese retraso (zoom, páginas). Si ya "
        "estás removiendo, L1 cambia a lento al momento.",
        "<b>Remover sigue dependiendo del calor</b>, como en el juego. Se puede desactivar (<i>IgnoreHeat</i>).",
        "<b>Problemas conocidos:</b> mantener R3 es incómodo, y R2 también activa el cursor libre del juego "
        "(de momento no molesta).",
        "Configuración: <i>BepInEx/config/alfredo.potioncraft.gamepadstir.cfg</i> en la carpeta del juego.",
    ])

    # ---------- botones disponibles ----------
    s.append(P("Qué botones hay disponibles", H2))
    s.append(table(
        ["Botón", "¿Se puede usar?"],
        [["R3", "Sí, está libre del todo (pero es incómodo de mantener)."],
         ["Back", "Sí: repite lo de Start. Buen sitio para el menú radial si liberamos L2."],
         ["L2", "Solo si el menú radial se mueve a otro botón (p. ej. Back)."],
         ["R2", "Sí. Lo que se pierde es el cursor libre en el laboratorio (casi no se usa allí)."],
         ["L1 / R1", "Sí, con el truco de retenerlos un instante. Si se usan como acción directa, se pierde el zoom "
                     "del mapa con ellos."],
         ["Cruceta", "Mejor no: es para cambiar de habitación."],
         ["A / B / X / Y", "Mejor no: cada objeto los usa para cosas distintas."],
         ["Gatillos a medias", "Son analógicos: «poco apretado = lento, a fondo = normal» es posible sin otro botón."]],
        [32 * mm, W - 32 * mm], {1: FREE_BG, 2: FREE_BG}))

    # ---------- propuestas ----------
    s.append(PageBreak())
    s.append(P("Opciones para la siguiente versión (con mortero)", H2))
    s.append(P("Lo que buscamos: remover, agua y mortero con botones cómodos, sin mantener R3, con un modo ultra "
               "lento para los tres. Moler con el mod es posible: el juego calcula el molido a partir de la "
               "velocidad de la mano del mortero, así que el mod puede llamar a ese cálculo directamente, igual que "
               "hace con remover."))

    def option(title, rows, pros, cons):
        block = [P(title, H3),
                 table(["Botones", "Acción"], rows, [45 * mm, W - 45 * mm]),
                 Spacer(1, 3)]
        block += bullets([f"<b>A favor:</b> {pros}", f"<b>En contra:</b> {cons}"])
        return KeepTogether(block)

    s.append(option(
        "Opción A · Gatillos y botón superior derecho; L1 para ir lento",
        [["R2", "Remover"], ["L2", "Echar agua"], ["R1", "Moler"], ["L1 + cualquiera", "Ultra lento"],
         ["Back", "Menú radial (sustituye a L2)"]],
        "cada herramienta tiene su botón y se maneja sin mirar. Funciona igual que ahora con L1.",
        "el menú radial pasa a Back. En el laboratorio R1 deja de hacer zoom (o hay que moverlo a otro botón)."))
    s.append(option(
        "Opción B · La presión del gatillo da la velocidad",
        [["R2 (poco / a fondo)", "Remover lento / normal"], ["L2 (poco / a fondo)", "Agua lenta / normal"],
         ["R1 (+ L1 para lento)", "Moler"], ["Back", "Menú radial (sustituye a L2)"]],
        "control fino con un solo dedo: puedes ir acelerando poco a poco. L1 y el zoom siguen como en el juego.",
        "hay que dosificar la presión. R1 no es analógico: el mortero lento necesitaría L1 igualmente."))
    s.append(option(
        "Opción C · Elegir herramienta y un solo botón de acción",
        [["R1", "Cambiar de herramienta: cuchara → cucharón → mortero (se ve en pantalla)"],
         ["R2", "Usar la herramienta elegida"], ["L1 + R2", "Ultra lento"]],
        "L2 y el menú radial no se tocan. Solo hace falta un botón de acción.",
        "un paso más al cambiar de tarea, y hay que fijarse en qué herramienta está elegida."))
    s.append(Spacer(1, 6))
    s.append(P("Recomendación: la <b>A</b> es la más directa, y la <b>B</b> si quieres ir de lento a rápido sin "
               "cambiar de botón. Se pueden combinar: A con gatillos analógicos, y L1 para el mortero lento.", BODY))
    s.append(P("Pendiente de decidir: qué hacer con el zoom del mapa si R1 pasa a moler, y si queremos ver "
               "en pantalla la velocidad o herramienta activa.", NOTE))

    doc.build(s, onFirstPage=on_page, onLaterPages=on_page)


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                                            "controles-laboratorio.pdf")
    build(out)
    print(out)
