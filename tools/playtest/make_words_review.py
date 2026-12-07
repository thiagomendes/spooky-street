#!/usr/bin/env python3
"""Write the owner's words review of case 01 "The Lantern on Pip's Porch" (pt-BR page, en and pt-BR side by side).

Every line, caption, hint and UI string the child meets in case 01, grouped by the moment of the game, with a picture
of that moment taken only from files already in docs/evidence/ (CI game frames, art renders, pose sheets). The words
are read from the two string tables, so the page never drifts from the game:

    python3 tools/playtest/make_words_review.py           # writes docs/playtest/c01-words-review.md and .html
    python3 tools/playtest/make_words_review.py --check   # fails if the written files are out of date

The script fails if a key is missing from a table, listed twice, or a picture is missing.
"""

import argparse
import html
import json
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
TABLES = REPO / "Assets" / "SpookyStreet" / "Content" / "Resources" / "Localization"
OUT_DIR = REPO / "docs" / "playtest"
EVIDENCE = REPO / "docs" / "evidence"

# Picture kinds, as the owner reads them.
GAME = "quadro do jogo, do teste automático"
ART = "desenho da peça (render da arte)"
POSE = "folha de poses (render da animação)"

# A key written in the tables but not shown by the game yet: the page says so beside it.
NOT_IN_GAME = "ainda não aparece no jogo"

# Flags for lines the owner may want to look at: key -> note in plain pt-BR.
FLAGS = {
    "c01.notebook.q_way": "“A pessoa” é neutro de propósito: a pergunta não pode contar que foi uma menina.",
    "c01.line.vale.watch": "O Sr. Vale fala só do caminho da frente; é isso que deixa a criança pensar “então veio por outro lado”.",
    "c01.line.nana.hat": "A fala mais longa do caso (12 palavras em inglês; o máximo combinado é 14). As vozes são "
                         "balbucio, então a criança lê ou vê a animação.",
    "c01.examine.small_prints_boot": "É o momento da medida: a criança compara sozinha. A frase diz o tamanho, nunca “é de criança”.",
    "ui.verb.look_up": "“Espiar” em vez de “Olhar para cima”: cabe no botão e soa como brincadeira de detetive.",
    "c01.hint.green.observe": "“The green” em inglês é o gramado da pracinha; em português ficou “pracinha”, que a criança conhece.",
    "c01.cutscene.ending.booth": "“Booth” virou “teatrinho”, como no resto do jogo (é a cabine do show da coruja).",
    "ui.badge.new_kid": "O distintivo antes do caso: “Novata” (feminino, a Pip é menina).",
    "c01.line.kit.ask": "Só aparece se a criança jogar o caso de novo, quando a Tia Kit já está no teatrinho.",
    "c01.line.june.dark": "Esta fala conta o porquê (a varanda apagada), que é a resposta da pergunta extra "
                          "“Por que ela fez isso?”. Se a criança ainda não resolveu essa pergunta, a June "
                          "conta antes dela. O caso foi desenhado assim (a pergunta extra nunca é obrigatória); se preferir, dá "
                          "para guardar esta fala para depois que a criança resolver a pergunta extra.",
    "c01.cutscene.street.june_window": "“Um morcego aceso” é mais curto que “uma lanterna de "
                                       "morcego”; a imagem mostra a lanterna, então dá para entender.",
}

# (title, what happens, pictures [(path under docs/evidence, kind, caption)], keys).
# A key in NOT_SHOWN is listed with the NOT_IN_GAME mark.
NOT_SHOWN = {
    "c01.cutscene.opening.walk_past",
    "c01.cutscene.opening.carry_in",
    "c01.cutscene.opening.lantern",
    "c01.caption.doorbell",
    "c01.line.june.thanks",
    "c01.line.june.seed",
}

MOMENTS = [
    (
        "1. A tela de início",
        "O nome do caso, os botões e o cartão “Da última vez” que ajuda a criança a lembrar onde parou.",
        [],
        [
            "ui.title.case_name_lantern", "ui.title.new_game", "ui.title.continue", "ui.title.continue_detail",
            "ui.title.recap_heading", "ui.title.recap_stickers", "ui.title.new_mystery",
            "ui.title.new_game_confirm", "ui.title.new_game_confirm_yes", "ui.title.new_game_confirm_no",
        ],
    ),
    (
        "2. A abertura (cena curta)",
        "Anoitece na rua, caixas de mudança na varanda nova da Pip, a janela redonda acesa lá longe, a Bea acena. "
        "Hoje a cena tem só essas quatro partes; as três frases marcadas abaixo foram escritas para a parte em que os "
        "grupos passam reto, a Pip leva a caixa para dentro e a lanterna aparece, mas essa parte ainda não está na cena.",
        [
            ("living-street/pip-house/ci_52_opening_town.jpg", GAME, "Anoitece na Rua das Lanternas."),
            ("living-street/pip-house/ci_53_opening_boxes.jpg", GAME, "As caixas de mudança na varanda da Pip."),
            ("s002_5/54_opening_window_run121.jpg", GAME, "A janela redonda acesa, rua acima."),
        ],
        [
            "c01.cutscene.opening.town", "c01.cutscene.opening.boxes", "c01.cutscene.opening.window",
            "c01.cutscene.opening.wave", "c01.cutscene.opening.walk_past", "c01.cutscene.opening.carry_in",
            "c01.cutscene.opening.lantern", "ui.cutscene.skip", "ui.cutscene.skip_again",
        ],
    ),
    (
        "3. Na varanda: a lanterna de estrela",
        "A cena termina e a criança já está com o controle, na varanda. A lanterna de estrela brilha no gancho e "
        "gira devagar. A primeira pergunta aparece no caderno.",
        [
            ("living-street/pip-house/ci_r_opening_porch.jpg", GAME, "Onde o jogo começa: a varanda da Pip."),
            ("case01-lantern-art/case01_review_porch_play.png", ART, "A lanterna de estrela no gancho, vista da varanda."),
            ("case01-lantern-art/case01_review_star_trio.png", ART, "A lanterna de perto: papel azul-noite, purpurina prateada."),
        ],
        [
            "prompt.first.move_touch", "prompt.first.move_keyboard", "prompt.first.move_gamepad",
            "ui.speaker.pip", "ui.verb.look", "c01.examine.star_lantern", "c01.notebook.note_star_lantern",
            "c01.notebook.tag_star_lantern", "c01.caption.doorbell", "c01.hint.porch.observe", "c01.hint.porch.locate",
        ],
    ),
    (
        "4. Espiar a janela redonda",
        "Da grade da varanda, a Pip espia a janela redonda lá no fim da rua: um chapéu pontudo se abaixa.",
        [
            ("case01-lantern-art/case01_review_window_tele.png", ART, "A janela redonda com a luzinha que pisca."),
        ],
        [
            "ui.verb.look_up", "c01.examine.window_girl", "c01.notebook.note_window_girl",
            "c01.notebook.tag_window_girl", "c01.hint.porch_rail.observe", "c01.hint.porch_rail.locate",
        ],
    ),
    (
        "5. O papel laranja no caminho (a pista falsa)",
        "Um pedaço de papel laranja cintila no caminho. É da lanterna de abóbora da Bea: laranja, amassado e "
        "redondo, bem diferente da estrela azul e lisa. Nada no jogo diz que é falso; a criança compara.",
        [
            ("case01-lantern-art/case01_review_props.png", ART, "O papel laranja (embaixo, à direita), entre as outras peças do caso."),
        ],
        ["c01.examine.orange_scrap", "c01.notebook.note_orange_scrap", "c01.notebook.tag_orange_scrap"],
    ),
    (
        "6. O Sr. Vale e o banco",
        "O Sr. Vale ficou a noite toda no banco olhando o caminho da Pip. Ele fala, e a segunda pergunta aparece. "
        "Sentando no banco, a Pip vê o caminho inteiro.",
        [("s000.5/09_vale_run35.jpg", GAME, "O Sr. Vale no banco dele.")],
        [
            "ui.speaker.vale", "ui.verb.talk", "c01.line.vale.watch", "c01.line.vale.repeat",
            "c01.notebook.note_vale_watch", "c01.notebook.tag_vale_watch", "ui.verb.sit", "c01.examine.bench_view",
            "c01.notebook.note_bench_view", "c01.notebook.tag_bench_view", "c01.hint.bench.observe",
            "c01.hint.bench.locate",
        ],
    ),
    (
        "7. A Bea e a bicicleta",
        "A Bea passou de bicicleta e viu a varanda apagada. Na segunda conversa ela já está animada com a lanterna.",
        [("s000.5/08_bea_run35.jpg", GAME, "A Bea, de abóbora, ao lado da bicicleta.")],
        [
            "ui.speaker.bea", "c01.line.bea.dark_porch", "c01.line.bea.lantern", "c01.notebook.note_dark_porch",
            "c01.notebook.tag_dark_porch",
        ],
    ),
    (
        "8. O portãozinho e as pegadas",
        "Do lado da casa da Pip, um portãozinho range e balança. Logo depois, no canteiro de abóboras, pegadas "
        "pequenas e pontudas. Com “Medir”, a Pip põe a bota do lado.",
        [
            ("case01-lantern-art/case01_review_gate_phone.png", ART, "O portãozinho aberto do lado da casa."),
            ("case01-lantern-art/case01_review_measure.png", ART, "A bota da Pip do lado das pegadas pequenas."),
            ("case01-lantern-poses/Pip_Measure.jpg", POSE, "A Pip medindo a pegada com a bota."),
        ],
        [
            "c01.caption.gate_creak", "c01.examine.side_gate", "c01.notebook.note_side_gate",
            "c01.notebook.tag_side_gate", "ui.verb.measure", "c01.examine.small_prints",
            "c01.examine.small_prints_boot", "c01.notebook.note_small_prints", "c01.notebook.tag_small_prints",
            "c01.hint.side_passage.observe", "c01.hint.side_passage.locate",
        ],
    ),
    (
        "9. A Vovó Pearl",
        "A criança toca a campainha da Vovó Pearl, na rua do lado leste. Da porta, ela vê o portão do jardim.",
        [("living-street/houses/ci_105_pearl_door_ingame.jpg", GAME, "A porta da Vovó Pearl.")],
        [
            "ui.speaker.pearl", "ui.verb.ring", "c01.line.nana.hat", "c01.line.nana.repeat",
            "c01.notebook.note_nana_hat", "c01.notebook.tag_nana_hat", "c01.hint.nana_porch.observe",
            "c01.hint.nana_porch.locate",
        ],
    ),
    (
        "10. A mesa das lanternas, na pracinha",
        "Na mesa sobraram recortes de estrela e purpurina prateada.",
        [
            ("living-street/ci_95b_lantern_table.jpg", GAME, "A mesa das lanternas na pracinha (antes dos recortes novos)."),
            ("case01-lantern-art/case01_review_table_close.png", ART, "Os recortes de estrela e a purpurina na mesa."),
        ],
        [
            "c01.examine.star_scraps", "c01.notebook.note_star_scraps", "c01.notebook.tag_star_scraps",
            "c01.hint.green.observe", "c01.hint.green.locate",
        ],
    ),
    (
        "11. A casa da árvore e o sótão: a June",
        "Pelo quintal, a rampa, a casa da árvore e a ponte, a Pip chega ao sótão. Lá está a June, tímida. Se as duas "
        "perguntas ainda não foram resolvidas, ela só diz um oi. Da janela redonda dá para ver a rua inteira.",
        [
            ("s002/37_dormer_arrival_run110.jpg", GAME, "O sótão, com a June perto da janela."),
            ("case01-lantern-poses/June_ShyHello.jpg", POSE, "O “oi” tímido da June."),
        ],
        [
            "ui.speaker.june", "c01.hint.treehouse.observe", "c01.hint.treehouse.locate", "ui.hint.move.jump",
            "ui.hint.move.high_jump", "ui.hint.move.glide", "c01.line.june.shy", "c01.examine.window_view",
            "c01.notebook.note_window_view", "c01.notebook.tag_window_view",
        ],
    ),
    (
        "12. O caderno: perguntas, figurinhas e respostas",
        "No caderno, a criança arrasta as figurinhas que achou para os espaços de cada pergunta. Errou: as "
        "figurinhas balançam e voltam. Acertou: a resposta aparece, desenhada com as figurinhas dela. Sem imagem: "
        "as fotos do caderno que temos ainda são do caso antigo.",
        [],
        [
            "ui.hud.notebook", "ui.notebook.title", "c01.notebook.q_who", "c01.notebook.q_way",
            "c01.notebook.q_why", "ui.notebook.slot", "ui.notebook.found_stamp", "c01.notebook.a_who",
            "c01.notebook.a_way", "c01.notebook.a_why", "ui.notebook.unknown", "ui.notebook.outstanding",
            "ui.notebook.place", "ui.notebook.set_aside", "ui.notebook.thinking", "c01.notebook.musing_face_question",
            "c01.notebook.musing_print_boot", "c01.notebook.musing_front_path", "c01.notebook.musing_house_side",
            "c01.notebook.musing_dark_porch", "c01.notebook.musing_round_window", "ui.notebook.memory_card",
            "ui.memory.watch_again", "ui.memory.skip", "ui.notebook.close", "c01.hint.notebook.observe",
            "c01.hint.notebook.locate",
        ],
    ),
    (
        "13. O rádio de dicas, as legendas, os movimentos e a pausa",
        "O botão de dica aponta só para um lugar (uma frase sobre o que se vê ou ouve, depois morcegos de papel "
        "voando até lá). As legendas dizem de que lado vem um som. As dicas de movimento aparecem uma vez, perto "
        "de onde o pulo serve.",
        [("s002_5/60_hint_bats_run139.jpg", GAME, "Morcegos de papel circulando uma área (dica nível 2).")],
        [
            "ui.hud.hint", "ui.hud.jump", "ui.hud.use", "ui.caption.with_direction", "ui.caption.direction.ahead",
            "ui.caption.direction.left", "ui.caption.direction.right", "ui.caption.direction.behind",
            "ui.dialogue.continue", "ui.dialogue.continue_button", "ui.dialogue.skip", "tip.move.hold_jump",
            "tip.move.chain_jump", "tip.move.glide", "tip.move.dive", "tip.move.wall_jump", "tip.move.ledge_climb",
            "ui.pause.heading", "ui.pause.resume", "ui.pause.back_to_title",
        ],
    ),
    (
        "14. A revelação (cena)",
        "Depois das duas respostas e do encontro com a June: a June fala, depois a cena mostra a janela, as "
        "figurinhas que a criança usou e o caminho que a June fez.",
        [("case01-lantern-poses/June_StarPaperLookUp.jpg", POSE, "A June com o papel de estrela, levantando os olhos.")],
        [
            "c01.line.june.dark", "c01.line.june.welcome", "c01.cutscene.reveal.table",
            "c01.cutscene.reveal.garden_gate", "c01.cutscene.reveal.stones", "c01.cutscene.reveal.hook",
            "ui.cutscene.watch_reveal",
        ],
    ),
    (
        "15. O final e o distintivo (cena)",
        "A Pip faz uma lanterna de morcego para a June, a June pendura na janela dela, a Tia Kit abre o teatrinho e "
        "prende o distintivo na capa da Pip, o cordão de lanternas acende, e a June mostra um desenho antigo. As "
        "duas falas da June marcadas abaixo estão escritas, mas a cena hoje mostra só as legendas.",
        [
            ("case01-lantern-poses/Pip_FoldLantern.jpg", POSE, "A Pip dobrando a lanterna de morcego."),
            ("case01-lantern-poses/June_HangLantern.jpg", POSE, "A June pendurando a lanterna na janela."),
            ("s002_5/62_street_booth_open_run140.jpg", GAME, "O teatrinho da Tia Kit aberto."),
            ("case01-lantern-poses/Kit_PinBadge.jpg", POSE, "A Tia Kit prendendo o distintivo."),
            ("case01-lantern-art/case01_review_string_pair.png", ART, "O cordão de lanternas, apagado e aceso."),
        ],
        [
            "ui.speaker.kit", "c01.cutscene.ending.fold", "c01.cutscene.ending.window", "c01.line.june.thanks",
            "c01.cutscene.ending.booth", "c01.cutscene.ending.badge", "c01.line.kit.badge",
            "c01.cutscene.ending.string", "c01.cutscene.ending.drawing", "c01.line.june.seed",
            "ui.badge.new_kid", "ui.badge.junior_detective", "ui.cutscene.watch_ending",
        ],
    ),
    (
        "16. Depois do caso",
        "O caderno mostra a página do caso encerrado. Os amigos falam de outro jeito, e a mesa das lanternas volta "
        "a fazer lanternas para a Pip.",
        [],
        [
            "ui.notebook.case_closed_stamp", "ui.notebook.final_heading",
            "ui.notebook.back_to_street", "ui.notebook.replay", "ui.notebook.replay_confirm",
            "ui.notebook.replay_confirm_yes", "ui.notebook.replay_confirm_no", "c01.line.vale.after",
            "c01.line.kit.ask", "ui.verb.make", "ui.lantern.shape.bat", "ui.lantern.shape.cat", "ui.lantern.shape.ghost",
            "ui.lantern.shape.leaf", "ui.lantern.colour.orange", "ui.lantern.colour.plum", "ui.lantern.colour.green",
            "ui.lantern.colour.yellow", "ui.lantern.fold", "ui.lantern.close", "line.pip.my_lantern",
        ],
    ),
    (
        "17. A rua se lembra (cena, na próxima vez que o jogo abre)",
        "Grupos tocam a campainha da Pip, a lanterna de morcego na janela da June, o Sr. Vale olha o relógio, a Bea "
        "acena com a lanterna nova.",
        [("s004/cutscenes/r_street_lane_run173.jpg", GAME, "De volta à Rua das Lanternas.")],
        [
            "c01.cutscene.street.lane", "c01.cutscene.street.bell", "c01.cutscene.street.june_window",
            "c01.cutscene.street.hour", "c01.cutscene.street.bea_lantern", "ui.cutscene.watch_opening",
            "ui.cutscene.watch_street",
        ],
    ),
]


def load(name):
    data = json.loads((TABLES / name).read_text(encoding="utf-8"))
    return {e["key"]: e for e in data["entries"]}


def text_of(entry):
    if "value" in entry:
        return entry["value"]
    plural = entry["plural"]
    return " / ".join(plural[form] for form in ("one", "other") if form in plural)


def validate(en, pt):
    seen = {}
    problems = []
    for title, _, pictures, keys in MOMENTS:
        for key in keys:
            if key in seen:
                problems.append(f"{key} listed twice ({seen[key]} and {title})")
            seen[key] = title
            if key not in en or key not in pt:
                problems.append(f"{key} missing from a table")
        for path, _, _ in pictures:
            if not (EVIDENCE / path).is_file():
                problems.append(f"picture missing: docs/evidence/{path}")
    for key in list(NOT_SHOWN) + list(FLAGS):
        if key not in seen:
            problems.append(f"{key} is flagged but not listed in a moment")
    if problems:
        raise SystemExit("words review: " + "; ".join(problems))
    return len(seen)


INTRO = (
    "Todas as frases, legendas, dicas e botões do caso 01 que a criança encontra, em inglês e em português, na "
    "ordem em que costumam aparecer. As palavras vêm direto das tabelas do jogo. As imagens são as que já existem "
    "no projeto: quadros tirados pelo teste automático do jogo, desenhos das peças novas e folhas de poses. Onde não "
    "existe imagem verdadeira do momento, está escrito “sem imagem”. Nos textos, {0} e {1} são trocados no jogo "
    "por um número ou pela pergunta aberta. Ficam de fora as telas que não fazem parte do caso: configurações, a "
    "página para adultos, créditos, idiomas e as falas dos vizinhos quando dão doce. As imagens novas do caso "
    "(caderno, conversas, final) só existem nos testes automáticos e ainda não foram guardadas no projeto, por isso "
    "alguns momentos aparecem com desenhos das peças ou poses no lugar."
)

SUMMARY = [
    "Nenhuma frase que a criança vê precisou de correção: todas são curtas, gentis e sem palavras de medo, a Pip e a "
    "June aparecem no feminino em português, e nenhuma dica ou depoimento conta a resposta.",
    "Seis frases já estão escritas mas **ainda não aparecem no jogo** (marcadas abaixo): três legendas da abertura "
    "(os grupos passando reto, a Pip levando a caixa, a lanterna aparecendo), a legenda da campainha, e as duas falas "
    "da June no final (“Pra mim? Um morcego! Amei.” e “Copiei a estrela daqui. Quem são esses amigos?”). "
    "Hoje a abertura não mostra a lanterna aparecendo: quando a criança pega o controle, ela já está acesa.",
    "Na revelação, a June diz por que pendurou a lanterna (“Sua varanda estava apagada”) mesmo quando a "
    "criança ainda não respondeu a pergunta extra “Por que ela fez isso?”. Isso precisa de uma escolha sua "
    "(marcado com ⚠ no momento 14).",
    "Corrigi só três notas para tradutores que ainda davam exemplos do caso antigo (a criança não vê essas notas).",
]


def write_md(en, pt, count):
    out = ["# Revisão das palavras do caso 01: “A Lanterna na Varanda da Pip”", ""]
    out += [INTRO, "", "**Resumo**", ""]
    out += [f"- {line}" for line in SUMMARY]
    out += ["", f"{count} textos, em {len(MOMENTS)} momentos. Legenda: ⚠ = vale a pena olhar; "
            f"✖ = {NOT_IN_GAME}. A versão com imagens maiores para abrir no navegador é "
            "`c01-words-review.html`, nesta mesma pasta.", ""]
    for title, what, pictures, keys in MOMENTS:
        out += [f"## {title}", "", what, ""]
        if pictures:
            for path, kind, caption in pictures:
                out.append(f"![{caption}](../evidence/{path})")
                out.append(f"*{caption} ({kind})*")
                out.append("")
        else:
            out += ["*Sem imagem.*", ""]
        out += ["| Inglês | Português | Nota |", "|---|---|---|"]
        for key in keys:
            note = []
            if key in NOT_SHOWN:
                note.append(f"✖ {NOT_IN_GAME}")
            if key in FLAGS:
                note.append(f"⚠ {FLAGS[key]}")
            cells = [text_of(en[key]), text_of(pt[key]), " ".join(note)]
            out.append("| " + " | ".join(c.replace("|", "\\|") for c in cells) + " |")
        out.append("")
    out += ["---", "", "Gerado por `tools/playtest/make_words_review.py` a partir de `en.json` e `pt-BR.json`.", ""]
    return "\n".join(out)


CSS = """
:root { --ink:#24203a; --soft:#625c7a; --paper:#fbf8f2; --card:#ffffff; --rule:#ddd6ea; --flag:#fff3d6;
        --off:#fde3e1; --accent:#5b3fa0; }
@media (prefers-color-scheme: dark) {
  :root:not([data-theme="light"]) { --ink:#ece8f7; --soft:#b2abc9; --paper:#17142a; --card:#221e38;
        --rule:#3a3458; --flag:#4a3d16; --off:#4d2224; --accent:#c7b2ff; }
}
:root[data-theme="dark"] { --ink:#ece8f7; --soft:#b2abc9; --paper:#17142a; --card:#221e38; --rule:#3a3458;
        --flag:#4a3d16; --off:#4d2224; --accent:#c7b2ff; }
* { box-sizing: border-box; }
body { margin:0; background:var(--paper); color:var(--ink); font: 16px/1.5 system-ui, -apple-system, sans-serif; }
main { max-width: 980px; margin: 0 auto; padding: 24px 16px 64px; }
h1 { font-size: 1.6rem; line-height:1.25; margin: 0 0 12px; }
h2 { font-size: 1.2rem; margin: 40px 0 8px; color: var(--accent); }
p { margin: 0 0 12px; }
.summary { background: var(--card); border: 1px solid var(--rule); border-radius: 12px; padding: 12px 16px; }
.summary li { margin: 6px 0; }
.pics { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: 12px; margin: 12px 0; }
figure { margin: 0; background: var(--card); border: 1px solid var(--rule); border-radius: 10px; overflow: hidden; }
figure img { width: 100%; display: block; }
figcaption { padding: 6px 10px; font-size: .85rem; color: var(--soft); }
.none { color: var(--soft); font-style: italic; }
.lines { width: 100%; border-collapse: collapse; background: var(--card); border-radius: 10px; overflow: hidden; }
.lines th, .lines td { text-align: left; vertical-align: top; padding: 8px 10px; border-top: 1px solid var(--rule); }
.lines th { font-size: .8rem; text-transform: uppercase; letter-spacing: .04em; color: var(--soft); border-top: 0; }
.lines td.pt { font-weight: 600; }
.lines tr.off td { background: var(--off); }
.note { display:block; font-size: .85rem; font-weight: 400; color: var(--soft); margin-top: 4px; }
.flag { background: var(--flag); border-radius: 4px; padding: 0 4px; }
@media (max-width: 640px) {
  .lines thead { display: none; }
  .lines tr { display: block; border-top: 1px solid var(--rule); }
  .lines td { display: block; border-top: 0; padding: 4px 10px; }
  .lines td.en { color: var(--soft); padding-top: 8px; }
}
"""


def write_html(en, pt, count):
    e = html.escape
    out = ["<!doctype html>", '<html lang="pt-BR">', "<head>", '<meta charset="utf-8">',
           '<meta name="viewport" content="width=device-width, initial-scale=1">',
           "<title>Palavras do caso 01</title>", f"<style>{CSS}</style>", "</head>", "<body><main>",
           f"<h1>Revisão das palavras do caso 01: “A Lanterna na Varanda da Pip”</h1>", f"<p>{e(INTRO)}</p>",
           '<div class="summary"><strong>Resumo</strong><ul>']
    for line in SUMMARY:
        out.append("<li>" + e(line).replace("**", "") + "</li>")
    out.append("</ul></div>")
    out.append(f"<p>{count} textos, em {len(MOMENTS)} momentos. ⚠ = vale a pena olhar; "
               f"✖ = {NOT_IN_GAME} (linha em vermelho claro).</p>")
    for title, what, pictures, keys in MOMENTS:
        out += [f"<h2>{e(title)}</h2>", f"<p>{e(what)}</p>"]
        if pictures:
            out.append('<div class="pics">')
            for path, kind, caption in pictures:
                out.append(f'<figure><img src="../evidence/{e(path)}" alt="{e(caption)}" loading="lazy">'
                           f"<figcaption>{e(caption)} ({e(kind)})</figcaption></figure>")
            out.append("</div>")
        else:
            out.append('<p class="none">Sem imagem.</p>')
        out.append('<table class="lines"><thead><tr><th>Inglês</th><th>Português</th></tr></thead><tbody>')
        for key in keys:
            notes = []
            if key in NOT_SHOWN:
                notes.append(f"✖ {NOT_IN_GAME}")
            if key in FLAGS:
                notes.append(f'<span class="flag">⚠</span> {e(FLAGS[key])}')
            note = "".join(f'<span class="note">{n}</span>' for n in notes)
            cls = ' class="off"' if key in NOT_SHOWN else ""
            out.append(f'<tr{cls}><td class="en">{e(text_of(en[key]))}</td>'
                       f'<td class="pt">{e(text_of(pt[key]))}{note}</td></tr>')
        out.append("</tbody></table>")
    out += ['<p class="none">Gerado por tools/playtest/make_words_review.py a partir de en.json e pt-BR.json.</p>',
            "</main></body></html>", ""]
    return "\n".join(out)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--check", action="store_true", help="fail if the written files are out of date")
    args = parser.parse_args()
    en, pt = load("en.json"), load("pt-BR.json")
    count = validate(en, pt)
    files = {OUT_DIR / "c01-words-review.md": write_md(en, pt, count),
             OUT_DIR / "c01-words-review.html": write_html(en, pt, count)}
    for path, content in files.items():
        if args.check:
            if not path.is_file() or path.read_text(encoding="utf-8") != content:
                sys.exit(f"{path.relative_to(REPO)} is out of date: run tools/playtest/make_words_review.py")
        else:
            path.write_text(content, encoding="utf-8")
            print(f"wrote {path.relative_to(REPO)}")


if __name__ == "__main__":
    main()
