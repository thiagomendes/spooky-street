# Case 01: The Lantern on Pip's Porch (design)

Status: **design for the build, from the owner's decision of 2026-12-06 (D36–D42).** Docs only; nothing is built.
Filled from the case template (`docs/world-and-cases.md` §3), under `docs/narrative-bible.md` (checklist in §15),
D26 (mystery first), D30 (Pip is a girl), D32 (sticker memories), D34 (living street) and the proposal
`docs/proposal-story-and-progression.md` (§1 child-sense tests, §2.1 concept A). Build plan:
`docs/case01-lantern-build-plan.md`. It replaces "Three Knocks on Lantern Lane" (D42).

## Resumo para o dono

**O que a criança vê:** a Pip chega na rua nova. A varanda dela está escura, e os grupos de crianças passam reto
("varanda apagada, aqui não tem doce"). Ela leva uma caixa para dentro e, quando volta, tem uma lanterna de estrela
acesa no gancho dela, e um grupo tocando a campainha. Aparece a pergunta: **"Quem pendurou a lanterna?"**

**O que a criança faz:** olha a lanterna (estrela, brilho prateado). Fala com o Sr. Vale, que jura que ninguém subiu
o caminho da frente; daí aparece a segunda pergunta: **"Por onde a pessoa veio?"**. Acha o portãozinho novo do lado
da casa da Pip aberto e, logo depois dele, pegadas pequenas e pontudas no canteiro; encosta a bota da Pip do lado e vê
que a pegada é menor. Toca a campainha da Vovó Pearl, que viu "uma pessoinha de chapéu pontudo" passar pelo portão do
jardim. Na mesa das lanternas da pracinha acha recortes de estrela e brilho prateado. Da varanda, olhando a janela
redonda da casa da coruja, vê um chapéu pontudo se abaixar. No caderno, junta as figurinhas. Sobe pela casa da árvore
até o sótão e encontra a June, com papel de estrela no colo: "Sua varanda estava apagada. Todo mundo passava reto."

**O fim:** as duas vão à mesa das lanternas e a Pip faz uma lanterna de morcego para a June. A Tia Kit abre a cabine
da coruja (a coruja agora é o show dela) e prende na capa da Pip o primeiro distintivo: **Detetive Júnior**. Sobre a
varanda da Pip, o cordão de lanternas acende as primeiras luzes. A June mostra um desenho antigo com o brasão da
turma da Tia Kit: "Quem são esses amigos?"

**O que eu decidi sozinho** (dá para mudar): a June sai da pracinha pelo portão do jardim (que fica bem em frente à
porta da Vovó Pearl, por isso ela viu); abre-se um portãozinho do lado leste da casa da Pip; a mesa das lanternas só
volta a fazer lanternas depois do caso; a lanterna que a criança já tinha feito em jogos antigos fica "guardada numa
caixa" até o caso fechar; nenhum morceguinho de papel precisa mudar de lugar (os testes confirmam).

## 1. Card

| Field | Value |
|---|---|
| Case | `c01` "The Lantern on Pip's Porch" (pt-BR "A Lanterna na Varanda da Pip") |
| Place | Lantern Lane: Pip's porch and side passage, the plaza, the east lane, the Green, the side yard, treehouse and attic loft |
| Level | 1 (bible §4: 2 questions plus one extra, one decoy, one testimony conflict, walk and tap jump only) |
| New friend | June (shy, whispery) |
| Seed | June's copied drawing with the Players' owl crest |
| Badge | Junior Detective (the first step of D38) |
| Child-sense tests (proposal §1) | T1–T7 pass (proposal §2.1) |

## 2. True story, minute by minute

Lantern Week, Pip's first evening. Times are story time, not timers.

1. **Late afternoon.** June, at the lantern table on the Green, folds a star lantern from night-blue paper with silver
   glitter, as she does every year for her own window. Offcuts and glitter stay on the table.
2. **Dusk.** From the round attic window of Aunt Kit's house (her lookout; Kit lets the children use the treehouse and
   the attic beyond its bridge), June watches the moving van leave. The new girl's porch stays dark, and the
   trick-or-treat groups walk past it. June has a star lantern in her lap and an idea, but she is too shy to knock.
3. **Pip arrives** (the opening). The groups walk past her dark porch. Bea rides by and notices the dark porch.
4. **Pip carries a box inside.** June has walked down the lane to the Green with her lantern. She slips through the
   **garden gate** in the east lane's south hedge (Nana Pearl, at her door across the lane, sees "a little someone in
   a pointy hat"), follows the backyards' stepping-stone path west to Pip's yard, goes through the **new side gate**
   beside Pip's house (lifting its latch, leaving it open), steps in the soft pumpkin bed by the gate, hangs the
   lantern on Pip's hook and lights it. Mr. Vale, on his bench, has watched Pip's front path all evening and truly
   sees nobody come up it.
5. June runs back the same way and up to her lookout. A group sees the lit porch and rings Pip's bell.
6. **Pip comes out** (the case intro). June watches from the round window and ducks when Pip looks up.

Why it looked mysterious: a gift appeared from nowhere and the only watcher saw nobody. Why it is kind: a shy girl
welcomed the new girl the only way she dared. Nothing here is a machine, and no one did anything wrong.

## 3. Map: where everything is

Coordinates are metres (north +Z, origin at the plaza) from `EnvironmentLayout`, `LanternArt`, `LivingStreetLayout`,
`BackyardsLayout` and `PaperBatLayout`. New positions are proposals for the build to settle against its tests.

| Item | Where | New? |
|---|---|---|
| Pip's porch hook and the star lantern | `LanternArt.PorchHook` (−1.95, 0.6, −13.15) | lantern new; hook exists |
| Window-look spot ("Look up" at the lane) | Pip's porch front rail, middle, about (0, 0.9, −12.3) | new target |
| Decoy orange scrap | on Pip's front path, about (−1.2, 0.05, −10.4), ≥ 1.5 m from bat 04 | new |
| Side gate (open, latch up) | a new picket gate in a gap east of Pip's house, about (5.6, 0, −16.5), opening the heart's south hedge there | new geometry |
| Small pointy prints | soft soil of a pumpkin bed just inside the side gate, about (5.2, 0, −18.5) | new |
| Pip's yard to side passage | the side passage runs along the house's east wall from her yard to the gate | new geometry |
| Mr. Vale's bench and the bench view | (+8, 0) | exists |
| Bea at her bike corner | (−7.2, −1.3) | exists |
| Nana Pearl's door | (39.2, 8.7), facing the garden gate across the lane | exists |
| Garden gate (east lane → backyards) | x 36.6–39.4, z −13.5 | exists |
| Lantern table with star scraps | the Green (`LanternArt.Table`) | scraps new |
| June's lookout | attic loft interior, beside the round window (z ≈ 60 interior, D24.1) | June's pose and spot new |
| Window view (extra) | in the loft, looking out of the round window down the lane to Pip's porch | new target |

**Nana Pearl versus June's route, settled.** June does not use the west lane or the alley. She starts at the Green,
where she folded the lantern, and enters the backyards by the east lane's **garden gate**, which stands directly across
the lane from Nana Pearl's door (her door x 39.2, the gate x 36.6–39.4). Nana Pearl, handing out treats on her porch,
sees the gate, so her testimony comes from a stated position. Her east-lane door stays where it is; no neighbour
moves. The west lane and the alley take no part in the case.

**What changes in the heart.** One hedge module east of Pip's house opens for the side passage and its gate; the
backyards' rule "the heart's south hedge stays closed" (`docs/living-street-backyards.md`) is amended for this one
gap. The old case's workshop nook, grille, crank and cutaway leave the case (the nook can stay as dressing behind a
closed panel). The owl booth stays (§10).

## 4. Questions, slots and accepted sets

| Question (`c01.note.*`) | Raised by the world when | Slots | Accepted (each idea covered by a different sticker) |
|---|---|---|---|
| `q_who` "Who hung the lantern?" / "Quem pendurou a lanterna?" | the intro: the lantern is lit on Pip's hook | 3 | (a) someone seen: **girl at the window**; (b) her sign: **star lantern** or **star scraps**; (c) a child: **small prints** or **Nana's pointy hat** |
| `q_way` "Which way did they come?" / "Por onde a pessoa veio?" | Mr. Vale's first line, Nana Pearl's first line, or examining the side gate | 2 | (a) not the front: **Vale's watch** or **bench view**; (b) the side: **side gate** or **small prints** |
| `q_why` *detective's extra* "Why did she do it?" / "Por que ela fez isso?" | `q_who` solved | 2 | **dark porch** (Bea) + **window view** |

- The stamp needs `q_who`, `q_way` and meeting June (§8). `q_why` is never needed; solving it adds a comic panel and
  June's thank-you line. It is raised only after `q_who`, so its "she" gives nothing away.
- A sticker may serve two questions (the small prints are both "a child" and "the side"); the tray is shared, as
  today. The decoy completes no set.
- **No engine change is needed.** The "someone seen" idea is an ordinary slot; the other face-bearing stickers (Vale's
  watch, Nana's hat, Bea's dark porch) are wrong for it, so a child who places a grown-up's face sees the gentle wobble.
  (The proposal's "person slot" is not required.)
- The scaffold stays as D26: tries 1–2 all home, from try 3 fitting stickers stay, after try 5 the decoy is set aside.

## 5. Clues and testimonies

Every sticker has a sticker memory (D32) from its own shot. "Earned by" is the action that writes its fact.

| Sticker (`c01.sticker.*`) | Earned by | Diegetic attraction | Perception line (examine or note) |
|---|---|---|---|
| `star_lantern` | Look at the lantern on the hook | it glows and turns slowly; glitter catches the porch light | "A paper star. Silver sparkles." |
| `window_girl` | "Look up" at the porch rail; the camera frames the round window | the window's lamp flickers when Pip faces the lane | "A pointy hat, at the round window. It ducked!" |
| `vale_watch` | talk to Mr. Vale | he beckons with a sweet | testimony, below |
| `bench_view` | sit on the bench | Vale pats the seat | "From the bench: Pip's front path, all of it." |
| `side_gate` | Look at the side gate | it creaks and swings in the breeze | "The little gate is open. The latch is up." |
| `small_prints` | Look at the soil, then "Measure": Pip sets her boot beside a print | a fallen leaf skips across the dark soil | "Small prints. Smaller than my boot. Pointy!" |
| `nana_hat` | ring Nana Pearl's bell during the case | her lamp warms | testimony, below |
| `star_scraps` | Look at the lantern table | star offcuts flutter under the string lights | "Star shapes, cut out. Silver glitter." |
| `dark_porch` | talk to Bea | her wheel spins; she waves | testimony, below |
| `window_view` | in the loft, Look out of the round window | moonlight on the sill | "From here: the whole lane. And Pip's porch!" |
| `orange_scrap` *(decoy)* | Look at the scrap on the path | it twinkles in the lamp like the lantern | "A scrap of orange paper. Crinkly." |

The decoy is a scrap of Bea's pumpkin lantern. Compared by touch and in the sticker memory, it is orange, crinkly and
round-edged; the lantern is night-blue, smooth and star-pointed. No ⊘, no ring, no line debunks it.

### Testimonies (en, pt-BR; voices: Vale calm and old-fashioned, Bea excited, Nana warm and slow, June shy)

| Line key (`c01.line.*`) | Position | English | pt-BR |
|---|---|---|---|
| `vale.watch` | his bench, facing Pip's path | Nobody came up your path, my dear. I watched all evening. | Ninguém subiu o seu caminho, querida. Fiquei de olho a noite toda. |
| `vale.repeat` | | Only the groups, out on the lane. | Só os grupos, lá na rua. |
| `vale.after` | after the stamp | A lantern suits your porch, detective. | A lanterna combina com a sua varanda, detetive. |
| `nana.hat` | her porch, facing the garden gate | Oh, a little someone slipped through the garden gate. A pointy hat! | Ah, uma pessoinha passou pelo portão do jardim. De chapéu pontudo! |
| `nana.repeat` | | Quick as a mouse, that one. | Rapidinha que nem um ratinho. |
| `bea.dark_porch` | her bike corner; she rode the lane | Your porch was all dark! The groups went right past! | Sua varanda estava toda apagada! Os grupos passavam reto! |
| `bea.lantern` | | A lantern now! Lucky you! I want one too! | Agora tem lanterna! Que sorte! Também quero uma! |
| `june.shy` | the loft, before both deductions | Oh! Hello… | Ah! Oi… |
| `june.dark` | the reveal | Your porch was dark. Everyone walked past. | Sua varanda estava apagada. Todo mundo passava reto. |
| `june.welcome` | the reveal | You're the new girl. I'm June. Welcome, Pip. | Você é a menina nova. Eu sou a June. Bem-vinda, Pip. |
| `june.thanks` | the ending, given the bat lantern | For me? A bat! I love it. | Pra mim? Um morcego! Amei. |
| `june.seed` | the ending | I copied the star from this. Who are these friends? | Copiei a estrela daqui. Quem são esses amigos? |
| `kit.badge` | the ending, at her booth | A real detective on Lantern Lane! | Uma detetive de verdade na Rua das Lanternas! |
| `kit.ask` | the porch, a question still open | So, detective, who was it? | E então, detetive, quem foi? |

Each is a perception from a stated position. Vale is right about the path and silent about the side; Nana saw a hat
far away and not a face; Bea saw the dark porch, not the giver. Nobody names June before the child does. Every line
plays a vignette (D23.1) that shows only what the speaker perceived. Portuguese stays within +35 %; Pip is addressed in
the feminine ("querida", "detetive", "bem-vinda", "a menina nova"); translator contexts say so (D30).

## 6. Deduction steps (the aha)

- **`q_way`:** "Mr. Vale watched the front all evening, but the little gate is open and there are prints behind it:
  she came round the side." (Vale's watch or the bench view + the side gate or the prints.)
- **`q_who`:** "The girl at the round window, a star like the scraps, and prints smaller than my boot: it was the girl
  in the pointy hat." (Window girl + star lantern or scraps + small prints or Nana's hat.)
- **`q_why` (extra):** "My porch was dark, and from her window she can see it: she wanted the groups to come to me."

The answer comic is drawn from the child's stickers (D26). The child never needs to know June's name to solve `q_who`;
the comic shows the girl at the window, and the reveal gives her name.

## 7. Hint ladder (radio)

Hints answer "where can I look?" and "how do I get there?", never "what does it mean?" (D26 §6). Areas are authored
volumes; the target is the area of an unfound clue for the earliest open question.

| Open | Tier 1 area and sensory line | Tier 2 | Tier 3 |
|---|---|---|---|
| `q_who`, nothing found | Pip's porch: "Something glows on your porch." | bat trail to the porch | two pips (no move needed) |
| `q_who`, no `window_girl` | the porch rail: "A little lamp flickers, far up the lane." | trail circles the porch rail | two pips |
| `q_who`, no star or child clue | the Green: "String lights twinkle by the green." / Nana's porch: "A porch lamp glows warm, down the lane." | trail to the Green or Nana's porch | two pips |
| `q_way`, no front clue | Vale's bench: "Mr. Vale has a good seat for watching." | trail to the bench | two pips |
| `q_way`, no side clue | the side passage: "A little gate creaks beside the house." | trail to the gap | two pips |
| meeting June | the side yard, then the treehouse: "The treehouse ramp creaks in the wind." | trail up the ramp and bridge | the crate-hop demo only if the child is on the skilled ascent |

**Stuck in the notebook** (radio inside the notebook): the musing shows two pictures and never a pairing. `q_way`: the
front path, then the side of the house. `q_who`: a face with a "?", then a footprint beside a boot. If a needed clue
is unfound, its "?" outline lights with its **place** badge (porch, bench, side gate, Green, Nana's porch), and leaving
the notebook starts that area's tier 1. The Helper stays off by default (D23).

## 8. Reveal, ending and solvability

**World action.** Pip climbs the existing route (side yard, ramp, treehouse, bridge, attic sill) and meets June in
the loft. Any order works:

- **Met June before both deductions:** June only says "Oh! Hello…" and looks at the floor; the star paper stays behind
  her back (no prop in view). Nothing is revealed. When the second deduction lands, the reveal cutscene plays from the
  notebook (it cuts to the loft).
- **Both deductions first:** the comics play; the reveal plays when Pip reaches the loft.
- **Met June, a question still open:** June follows Pip down to the porch (the existing follow path) and waits there;
  Aunt Kit is not home before the ending, so June's shy glance at the notebook disc invites the child back to it.
  `kit.ask` is kept only for a replay, when Kit is already out at her booth.
- The stamp needs `q_who`, `q_way` and the reveal. Early actions are accepted; repeated actions change nothing twice;
  missing clues stay findable after the stamp (except `window_girl`, which can always be re-earned from the porch).

**Facts** (all new; no old `c01` ID is reused with a new meaning): `c01.porch.lantern_seen`, `c01.porch.window_girl`,
`c01.porch.scrap_examined`, `c01.bench.vale_spoke`, `c01.bench.view_checked`, `c01.side.gate_examined`,
`c01.side.prints_measured`, `c01.east.nana_spoke`, `c01.green.scraps_examined`, `c01.plaza.bea_spoke`,
`c01.loft.june_met`, `c01.loft.view_examined`, `c01.solved.who|way|why`, `c01.case.stamped`, `c01.case.lantern_gift`.

## 9. Cutscenes (each skippable, rewatchable, in-engine; bible §5)

| Cutscene | Beats (about) | Rule check |
|---|---|---|
| **Opening** `cs.c01.opening` (re-staged, ≈ 22 s) | (1) crane down over Lantern Lane at dusk, 3 s; (2) moving boxes on Pip's porch, Pip steps out, 3 s; (3) a group walks up the lane, glances at her dark porch and walks past, 4 s; (4) the round window glows up the lane, 3 s; (5) Bea rides by and waves, 3 s; (6) Pip picks up a box and carries it in; the door closes, page-turn, 3 s; (7) Pip comes back out; a star lantern glows on her hook; a group turns in and rings her bell, 3 s | it shows the question (the lantern appeared), never who or how; nobody near the porch in beat 7 but the group |
| **Reveal** `cs.c01.reveal` (≈ 24 s) | one 1.6 s shot per sticker the child placed (`q_way` 2, `q_who` 3); June in the loft looks up from her star paper, `june.dark`; June's route, as a short story beat: the Green table, the garden gate (Nana's lamp in the back), the stepping stones, the side gate, the hook; `june.welcome` | plays only after both deductions and the meeting; staged from the child's stickers |
| **Ending** `cs.c01.ending` (≈ 26 s) | (1) Pip and June at the lantern table; Pip folds a bat lantern, 4 s; (2) June hangs it in the round window, `june.thanks`, 4 s; (3) Aunt Kit opens her booth; the owl bows (her show), 4 s; (4) the badge ceremony (§10), 5 s; (5) the lantern string lights over Pip's porch, 4 s; (6) seed: June unfolds the old drawing with the owl crest, `june.seed`; the camera rests on the crest, 5 s | world effects the child caused; the seed shows the crest and five figures, not a later case's answer |
| **The street remembers** `cs.c01.street_remembers` (≈ 15 s, next load) | the lane at dusk; groups ring Pip's bell; June's bat lantern in the round window; the owl bows on the hour; Bea waves with a new lantern; back to play | memories only |

The old reveal and seed cutscenes are retired; the system, the player, the skip gate, the seen set and the rewatch
discs are reused unchanged. Crowd staging follows `living-street.md` §3.4 rule 7.

## 10. The badge ceremony and the first lanterns on the string

- **The badge.** In the ending's beat 4, Aunt Kit kneels and pins a round felt badge on Pip's cape: a small lantern
  stitched in orange on night violet, with one star. Pip's ears bounce; June claps. Line `kit.badge`. The badge stays on
  Pip's cape in play, in the dress-up trunk's mirror and on the title. Its title ("Junior Detective", pt-BR "Detetive
  Júnior") shows on the notebook cover and in greetings after the stamp ("Hello, detective!"). It is the first of the
  five steps in D38; later cases add a second star, a ribbon and so on. No number is ever shown.
- **The lantern string.** A string of small paper lanterns hangs along the eave of Pip's porch from the start, unlit.
  Each solved question lights one small lantern as its comic finishes (the notebook disc wobbles once; outside, the
  lantern glows the next time the porch is in view). The case stamp lights one big lantern in the middle, shown in the
  ending's beat 5. Case 01 can light two small lanterns and one big one (the extra question adds a third small one).
  The string is the visible progress bar of D38 and becomes the finale's parade string.
- Saved as facts of the case and as `street.c01.*` memories; replay rests them like every case memory (D29).

## 11. Save migration and what the street keeps

| File | What happens |
|---|---|
| `case-c01.json` (the knocks case, schema 1–2) | Retired on first load: renamed to `case-c01.retired.json` (kept, never read again), and the new case starts fresh at its opening. The title's Continue shows a gentle card, "A new mystery is waiting on Lantern Lane!", and Continue starts it. |
| New case save | `case-c01-lantern.json`, schema 1, the same atomic write, previous copy and recovery (`SaveSlotStore`). |
| `street.json` | Entries of the retired case (`street.c01.*`: Bea's owl sticker, the open front door, June at her treehouse, the booth) are dropped on load; the booth and the owl show return with the new stamp. Memories of free-street items stay. |
| `keepsakes.json` | Kept: paper bats, sketch pages, costume pieces and remarks. |
| `neighbourhood.json` | Kept: doors, the Lantern Walk, the street page. **Pip's own lantern rests while case 01 is open** ("packed in a box"), so the porch is dark in the opening; it returns at the stamp, beside June's star. |
| Cutscene seen set (`case-c01-cutscenes.json`) | Cleared with the retirement, so the new opening plays. |

New game clears everything (D31); Replay case keeps keepsakes, the street and the badge, and rests this case's own
memories until its stamp. **The lantern table** examines as the scraps clue while the case is open; folding Pip's own
lanterns opens at the stamp (its first use is the bat lantern for June).

## 12. Paper bats

The 30 bats stay where `PaperBatLayout` put them. Checked against the new clue spots with the 1.5 m rule:

| Bat | Nearest new target | Distance | Action |
|---|---|---|---|
| 02 (−1.95, 1.72, −14.95) | the star lantern on the hook | ≈ 2.1 m | keep |
| 01 (1.95, 1.72, −13.05) | the window-look spot | ≈ 2.1 m | keep |
| 04 (2.20, 0.12, −9.25) | the orange scrap | ≈ 3.6 m | keep |
| 09 (0.80, 5.45, 59.40) | June's spot and the window view in the loft | to check against the loft spot | move along the beam only if under 1.5 m |
| 08, 07, 11, 12, 20, 22, 24 (side yard, treehouse) | none (the treehouse is now only the way to June) | — | keep |

So **no bat is expected to move**; bat 09 is the one to re-check. `PaperBatLayoutTests` gain the new clue marks and
the side passage (no bat visible into it from the plaza or the bench).

## 13. Seed and continuity

- **Seed:** June's copied drawing: five young friends with puppets at a lantern stall, the owl crest in the corner. The
  troupe photo in Kit's hall (S004) stays as the season's second seed; Kit glances at it in the street-remembers beat.
- **Facts this case adds:** June watches from the round window and uses the back ways; Pip's porch has a lantern; Kit
  is home and runs the owl show; Pip is a Junior Detective.
- **Facts it must not contradict:** nobody is hurt or punished; June's cape stays the only silver cloth (her glitter
  is silver, which is fine); the owl booth is Kit's; Vale stays on his bench until case 05.
- **Reserved looks** (amends `living-street.md` §3.4 rule 6): star shapes, silver glitter and pointy boots are case
  01's looks; the owl motif and three-beat rhythms are freed for the crowd once the owl is Kit's show.

## 14. Risks and soft nets

| Risk | Net |
|---|---|
| A child never looks up at the round window | the window lamp flickers when Pip faces the lane from her porch; tier 1 on the porch rail |
| The side passage is missed | the gate creaks and swings; Vale's line points to "your path", inviting "then not the path"; tier 1 |
| The Green is far | the star scraps are one of two choices for (b); the lantern itself covers it |
| Measuring is not discovered | the prints count when looked at; Measure only adds the boot comparison to the memory |
| Wrong face in the who slot repeatedly | the scaffold keeps fitting stickers from try 3 |

## 15. Narrative bible checklist (§6)

| # | Check | Result |
|---|---|---|
| 1 | Kind true story explains every clue and testimony | yes (§2): every sticker and line traces to a step of June's evening |
| 2 | Questions raised by the world | the lantern raises `q_who`; Vale's or Nana's line, or the gate, raises `q_way`; `q_who` solved raises `q_why` |
| 3 | Answers only from placed stickers | yes (§4, §6) |
| 4 | Diegetic attractions; no precision moves on the mandatory route | glow, flicker, creak, leaf, flutter, beckon; walk and ramp only |
| 5 | Testimonies partial, from stated positions | Vale (path only), Nana (a hat at the gate), Bea (the dark porch) |
| 6 | No line, vignette, caption or note states a conclusion | yes; the conclusion lint runs on the new keys in both languages |
| 7 | Hints to areas, moves only | §7 |
| 8 | One decoy, disprovable by comparison | the orange scrap |
| 9 | Reveal pays off the child's clues and action | sticker shots, then the climb to June |
| 10 | No deadlocks in any order, with tests | §8; enumerating tests over facts and placements |
| 11 | The street remembers | lanterns, June's window, the owl show, Bea's lantern, groups at Pip's door, the badge |
| 12 | Seed and continuity | §13 |
| 13 | New mechanics serve the mystery | Measure compares sizes; the lantern string shows progress |
| 14 | Strings in `en.json`/`pt-BR.json` with context, stable IDs | about 70 keys (build plan WP3) |
| 15 | Engagement guardrails | no counts, timers or currency; the string is wordless (D38, D39) |
| 16 | Cutscenes short, skippable, never ahead | §9 |
