#!/usr/bin/env python3
"""Draw the printable case 01 observation sheet, "The Lantern on Pip's Porch" (pt-BR, A4 landscape, one page per child).

The content follows docs/playtest/c01-playtest-kit.pt-BR.md sections 9 to 11, condensed so it fits one page: moments
that usually happen together share a row. Uses only reportlab's built-in Helvetica (no network, no font files).

    pip install -r tools/playtest/requirements.txt
    python3 tools/playtest/make_observation_sheet.py            # writes docs/playtest/c01-observation-sheet.pdf
    python3 tools/playtest/make_observation_sheet.py --out x.pdf

The facilitator keeps the sheet out of the child's sight: it names the clues and the questions.
"""

import argparse
from pathlib import Path

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4, landscape
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas

REPO = Path(__file__).resolve().parents[2]
DEFAULT_OUT = REPO / "docs" / "playtest" / "c01-observation-sheet.pdf"

FONT = "Helvetica"
BOLD = "Helvetica-Bold"
INK = colors.HexColor("#222222")
SOFT = colors.HexColor("#666666")
RULE = colors.HexColor("#9a9a9a")
SHADE = colors.HexColor("#ececec")
QUESTION = colors.HexColor("#fbe7cf")
HINT = colors.HexColor("#e3ecf7")
RETURN = colors.HexColor("#e6f2e1")

# (row id, moment, kind) — kind: "q" notebook question (deduction column open), "t" theory prompt,
# "h" radio log (hint column holds the tier), "v" coming back after reopening the app, "" ordinary moment (deduction column shaded).
ROWS = [
    ("1", "Abertura (cena): assistiu / passou? \u00b7 1\u00ba movimento: para onde?", ""),
    ("2", "Repara na lanterna acesa no gancho? Olha? Acha estranho? (palavras dela)", ""),
    ("3", "Espiar a janela redonda (chapéu se abaixa) \u00b7 papel laranja no caminho", ""),
    ("4", "Fala com o Sr. Vale \u00b7 senta no banco", ""),
    ("5", "Pergunte 1 vez: \u201cO que você acha que aconteceu?\u201d (anote a teoria)", "t"),
    ("6", "Fala com a Bea (varanda apagada)", ""),
    ("7", "Portãozinho que range: achou sem rádio? \u00b7 pegadas no canteiro \u00b7 usou Medir?", ""),
    ("8", "Vovó Pearl (campainha) \u00b7 mesa das lanternas na pracinha (recortes de estrela)", ""),
    ("9", "1\u00ba uso do caderno: arrasta ou toca sem ajuda? \u00b7 olhinho da lembrança?", ""),
    ("10", "Por onde a pessoa veio? \u2014 tentativas ___ \u00b7 rosto no balanço", "q"),
    ("11", "Quem pendurou a lanterna? \u2014 tentativas ___ \u00b7 usou o papel laranja?", "q"),
    ("12", "Rampa, casa da árvore, ponte: dica de pulo? \u00b7 encontra a June no sótão", ""),
    ("13", "Extra: Por que ela fez isso? \u2014 tentativas ___ \u00b7 antes ou depois da June?", "q"),
    ("14", "Fala da June e revelação: assistiu / passou? reage às figurinhas dela?", ""),
    ("15", "Cena final: lanterna de morcego, distintivo, cordão aceso: como reagiu?", ""),
    ("16", "Exploração livre: pede para continuar sem perguntarem? \u00b7 volta à mesa das lanternas?", ""),
    ("V1", "Volta (app reaberto): cartão \u201cDa última vez\u201d: olha? toca Continuar sozinha?", "v"),
    ("V2", "Volta: nota a rua mudada sem perguntarem? (lanternas, janela da June, Bea)", "v"),
    ("D1", "Rádio nível 1 (frase sobre um lugar): cada toque, tempo \u00b7 foi até lá?", "h1"),
    ("D2", "Rádio nível 2 (morcegos voam até o lugar): cada toque, tempo", "h2"),
    ("D3", "Rádio nível 3 (mostra o pulo, só onde um pulo é o caminho): toque, onde", "h3"),
    ("D4", "Rádio no caderno (Pip pensando, lugar aceso): cada toque, qual pergunta", "hC"),
    ("X", "Perdeu câmera ou controle, caiu, se assustou, quis parar", ""),
]

# Column titles and widths (mm). Total = 281 mm (A4 landscape 297 mm minus 8 mm margins).
COLUMNS = [
    ("#", 8),
    ("Momento", 92),
    ("Tempo", 13),
    ("O que a criança fez", 56),
    ("Empacou?\n(min) P/P2", 15),
    ("Dica\n1 2 3 C", 14),
    ("Falou em voz alta (L = lido)", 47),
    ("Emoção", 20),
    ("Deduziu\nsozinha?", 16),
]

# The child-sense questions (proposal \u00a71, T1\u2013T7) as things the facilitator watches for.
SENSE_QUESTIONS = [
    "Pergunta faz sentido: pergunta sozinha quem pôs a lanterna?",
    "Resposta do dia a dia: acha natural quando a June aparece?",
    "Pistas à vista: acha a maioria olhando em volta?",
    "Ligação em voz alta (\u201cé pequena, é de criança\u201d)?",
    "Reconta quem, por onde e por quê, em uma ou duas frases?",
    "Se importa: trata a lanterna como coisa da Pip?",
    "O fim agrada: reage à amizade, ao morcego, ao distintivo?",
]

CHILD_CRITERIA = [
    "Terminou (carimbo) com até 1 dica pedida",
    "\u201cPor onde?\u201d com até 1 toque no rádio",
    "Não desistiu no caderno; errou sem frustração",
    "Pediu para continuar jogando",
]

GROUP_GATE = (
    "Meta do grupo: 4 de 5 terminam com até 1 dica e recontam \u00b7 3 de 5 resolvem \u201cPor onde a pessoa veio?\u201d "
    "com até 1 rádio \u00b7 ninguém desiste no caderno \u00b7 4 de 5 pedem para continuar \u00b7 a maioria passa nas 7 "
    "perguntas \u00b7 confusão vista em 2 sessões vai para a lista de mudanças."
)

LEGEND = (
    "Tempo mm:ss desde que pegou o celular \u00b7 P/P2 = você fez pergunta neutra \u00b7 Dica: 1 frase, 2 morcegos, "
    "3 pulo, C no caderno \u00b7 L = você leu a frase da tela \u00b7 Emoção: A alegria, C confusão, F frustração, "
    "T tédio \u00b7 Deduziu: S sozinha, A após a Pip pensando, T tentativa e erro, N não resolveu"
)

MIN_SIZE = 5.6


def fit_size(c, s, max_w, size, font=FONT):
    """The largest size up to `size` at which `s` fits `max_w` (never below MIN_SIZE)."""
    while size > MIN_SIZE and c.stringWidth(s, font, size) > max_w:
        size -= 0.1
    return size


def text(c, x, y, s, size=7, font=FONT, color=INK, max_w=None):
    if max_w is not None:
        size = fit_size(c, s, max_w, size, font)
        if c.stringWidth(s, font, size) > max_w:
            raise ValueError(f"text does not fit {max_w / mm:.0f} mm: {s!r}")
    c.setFont(font, size)
    c.setFillColor(color)
    c.drawString(x, y, s)


def wrap2(c, s, max_w, size, font):
    """Split `s` into at most two lines that fit `max_w`, or None."""
    words = s.split(" ")
    for i in range(len(words) - 1, 0, -1):
        a, b = " ".join(words[:i]), " ".join(words[i:])
        if c.stringWidth(a, font, size) <= max_w and c.stringWidth(b, font, size) <= max_w:
            return a, b
    return None


def checkbox(c, x, y, size=2.6 * mm):
    c.setStrokeColor(INK)
    c.setLineWidth(0.6)
    c.rect(x, y, size, size, stroke=1, fill=0)


def blank(c, x, y, label, width, size=7.5):
    """A label followed by a write-on line."""
    text(c, x, y, label, size, BOLD)
    lx = x + c.stringWidth(label, BOLD, size) + 1.2 * mm
    c.setStrokeColor(RULE)
    c.setLineWidth(0.5)
    c.line(lx, y - 0.8 * mm, x + width, y - 0.8 * mm)


def draw(out: Path) -> None:
    width, height = landscape(A4)
    margin = 8 * mm
    right = width - margin
    c = canvas.Canvas(str(out), pagesize=landscape(A4))
    c.setTitle("Spooky Street - caso 01 - ficha de observação")
    c.setAuthor("Spooky Street playtest kit")
    c.setSubject("Ficha de observação do teste em família, caso 01 (pt-BR)")

    top = height - margin
    # Title line.
    text(c, margin, top - 4.2 * mm, "Spooky Street \u00b7 A Lanterna na Varanda da Pip \u00b7 Ficha", 12, BOLD)
    note_x = margin + 112 * mm
    text(c, note_x, top - 4.2 * mm,
         "Não mostre à criança. Neutro: \u201cO que você está pensando?\u201d \u00b7 \u201cNão sei, o que você acha?\u201d "
         "\u00b7 nunca dica, resposta, lugar ou toque na tela.", 7.2, FONT, SOFT, max_w=right - note_x)

    # Header fields, two lines.
    y1 = top - 10 * mm
    fields1 = [("Criança (código):", 40), ("Idade:", 20), ("Lê:  sim / pouco / não", 52),
               ("Só figuras?  sim / não", 38), ("Dupla?  sim / não", 32), ("Data:", 52), ("Início:", 47)]
    y2 = top - 15.5 * mm
    fields2 = [("Build (versão \u00b7 build):", 80), ("Responsável presente:", 60), ("Mudanças na preparação:", 141)]
    for y, fields in ((y1, fields1), (y2, fields2)):
        x = margin
        for label, w in fields:
            blank(c, x, y, label, (w - 3) * mm)
            x += w * mm

    # Table.
    table_top = top - 18.5 * mm
    head_h = 6.6 * mm
    row_h = 5.5 * mm
    xs = [margin]
    for _, w in COLUMNS:
        xs.append(xs[-1] + w * mm)
    assert abs(xs[-1] - right) < 0.5, "columns must fill the printable width"
    table_bottom = table_top - head_h - row_h * len(ROWS)

    c.setFillColor(SHADE)
    c.rect(margin, table_top - head_h, xs[-1] - margin, head_h, stroke=0, fill=1)
    for i, (title, _) in enumerate(COLUMNS):
        lines = title.split("\n")
        for j, line in enumerate(lines):
            ly = table_top - (3.9 if len(lines) == 1 else 2.6 + j * 2.8) * mm
            text(c, xs[i] + 1.2 * mm, ly, line, 7, BOLD, max_w=xs[i + 1] - xs[i] - 2 * mm)

    moment_w = xs[2] - xs[1] - 2.4 * mm
    for r, (rid, moment, kind) in enumerate(ROWS):
        y_top = table_top - head_h - r * row_h
        y_bot = y_top - row_h
        if kind == "q":
            c.setFillColor(QUESTION)
            c.rect(margin, y_bot, xs[-1] - margin, row_h, stroke=0, fill=1)
        elif kind.startswith("h") or kind == "v":
            c.setFillColor(RETURN if kind == "v" else HINT)
            c.rect(margin, y_bot, xs[-1] - margin, row_h, stroke=0, fill=1)
        if kind not in ("q", "t"):
            c.setFillColor(SHADE)  # the deduction column does not apply
            c.rect(xs[8], y_bot, xs[9] - xs[8], row_h, stroke=0, fill=1)
        base = y_bot + 2.1 * mm
        text(c, xs[0] + 1.2 * mm, base, rid, 7.5, BOLD)
        font = BOLD if kind == "q" else FONT
        if c.stringWidth(moment, font, 7) <= moment_w:
            text(c, xs[1] + 1.2 * mm, base, moment, 7, font)
        else:
            lines = wrap2(c, moment, moment_w, 6.3, font)
            if lines is None:
                raise ValueError(f"moment does not fit two lines: {moment!r}")
            text(c, xs[1] + 1.2 * mm, y_bot + 3.45 * mm, lines[0], 6.3, font)
            text(c, xs[1] + 1.2 * mm, y_bot + 1.0 * mm, lines[1], 6.3, font)
        text(c, xs[7] + 1.6 * mm, base, "A   C   F   T", 7, FONT, SOFT)
        if kind == "q":
            text(c, xs[8] + 1.4 * mm, base, "S  A  T  N", 7, FONT, SOFT)
        elif kind == "t":
            text(c, xs[8] + 1.4 * mm, base, "teoria S / N", 6.5, FONT, SOFT)
        if kind.startswith("h"):
            text(c, xs[5] + 5 * mm, base, kind[1], 8, BOLD)

    c.setStrokeColor(RULE)
    c.setLineWidth(0.5)
    for r in range(1, len(ROWS)):
        y = table_top - head_h - r * row_h
        c.line(margin, y, xs[-1], y)
    for x in xs[1:-1]:
        c.line(x, table_bottom, x, table_top)
    c.setStrokeColor(INK)
    c.setLineWidth(0.8)
    c.rect(margin, table_bottom, xs[-1] - margin, table_top - table_bottom, stroke=1, fill=0)
    c.line(margin, table_top - head_h, xs[-1], table_top - head_h)

    # Legend.
    ly = table_bottom - 3.4 * mm
    text(c, margin, ly, LEGEND, 6.4, FONT, SOFT, max_w=right - margin)

    # Counts line.
    cy = ly - 4.6 * mm
    counts = [("Pistas antes do 1º rádio: ___ de 11", 54), ("Toques no rádio: ___", 33),
              ("Erros: por onde ___ quem ___ por quê ___", 56),
              ("Papel laranja enganou?  sim / não  \u00b7  se corrigiu?  sim / não", 82),
              ("Pedidos de leitura: ___", 34), ("Tempo: ___ min", 22)]
    x = margin
    for label, w in counts:
        text(c, x, cy, label, 7.5, BOLD, max_w=(w - 2) * mm)
        x += w * mm

    # The seven questions to watch (two columns), the per-child criteria, then a notes box.
    cy -= 8.4 * mm
    text(c, margin, cy, "As 7", 7.5, BOLD)
    text(c, margin, cy - 3.5 * mm, "perguntas", 7.5, BOLD)
    text(c, margin, cy - 7 * mm, "S / P / N", 7, FONT, SOFT)
    step = 3.75 * mm
    start_x = margin + 15 * mm
    q_w = 86 * mm
    for i, q in enumerate(SENSE_QUESTIONS):
        bx = start_x + (i // 4) * q_w
        by = cy - (i % 4) * step
        text(c, bx, by, f"{i + 1}. {q}", 6.8, max_w=q_w - 15 * mm)
        text(c, bx + q_w - 13 * mm, by, "S  P  N", 6.8, FONT, SOFT)
    crit_x = start_x + 2 * q_w + 2 * mm
    text(c, crit_x, cy + 3.6 * mm, "Por criança:", 6.8, BOLD, SOFT)
    crit_w = 62 * mm
    for i, crit in enumerate(CHILD_CRITERIA):
        by = cy - i * step
        checkbox(c, crit_x, by - 0.6 * mm)
        text(c, crit_x + 3.8 * mm, by, crit, 6.8, max_w=crit_w - 5 * mm)
    box_x = crit_x + crit_w
    box_top = cy + 3.2 * mm
    box_bottom = cy - 3 * step - 1.6 * mm
    c.setStrokeColor(RULE)
    c.setLineWidth(0.5)
    c.rect(box_x, box_bottom, right - box_x, box_top - box_bottom, stroke=1, fill=0)
    text(c, box_x + 1.5 * mm, box_top - 3 * mm, "O que me surpreendeu:", 7, BOLD, SOFT)

    gate_y = margin - 1 * mm
    assert box_bottom - gate_y > 3 * mm, "footer overlaps the group gate line"
    text(c, margin, gate_y, GROUP_GATE, 6.6, FONT, SOFT, max_w=right - margin)
    c.showPage()
    c.save()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT, help="PDF path to write")
    args = parser.parse_args()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    draw(args.out)
    print(f"wrote {args.out}")


if __name__ == "__main__":
    main()
