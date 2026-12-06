# Case 01 "Lantern": build plan

Status: **plan, 2026-12-06.** Builds `docs/case01-lantern.md` (D36–D42). Profiles from `.claude/agents/`
(`dev-jogo`, `artista-3d`, `textos-e-traducao`); at most two agents at once (CLAUDE.md). Sizes are agent-days (one
Opus session ≈ one day, CI included). Every package branches from `main` as `feature/case01-lantern-<topic>`, uses
`[skip ci]` on intermediate commits, runs `./tools/check-local.sh` before pushing and is merged by the orchestrator;
no agent merges to main or adds `[testflight]`.

## Resumo para o dono

O caso novo sai em **oito pacotes, cerca de 25 dias de agente** (umas duas semanas e meia com dois agentes ao mesmo
tempo). Primeiro vêm a lógica do caso e os textos; depois, ao mesmo tempo, a arte nova (lanterna de estrela,
portãozinho, pegadas, distintivo, cordão de lanternas) e a montagem do caso na rua; depois as cenas e as poses da June;
por fim as frases revisadas, o kit de teste com as famílias e um teste completo no iPhone. Ao fim do pacote 7 há uma
versão no TestFlight para você jogar.

## Ownership rule (so two agents never touch the same files)

| Area | Owner package | Files |
|---|---|---|
| Case logic and saves | WP1 | `Assets/SpookyStreet/Core/Case/**`, `Core/Save/**`, `Core/Street/**`, `Core/Keepsakes/PaperBatLayout.cs`, their tests in `Tests/EditMode/Core/` |
| Strings | WP3, WP7 | `Content/Resources/Localization/en.json`, `pt-BR.json`, `Core/Localization/LocalizationKeys*.cs`, `PortugueseTableTests` |
| New art | WP2, WP6 | `tools/blender/**` (new scripts only), new FBX/PNG under `Content/Resources/Models/`, new `Core/World/*Art.cs` contracts for the new pieces |
| World wiring | WP4 | `Runtime/Case/**` except the cutscene files, `Runtime/World/**`, `Runtime/LivingStreet/**`, `Core/World/EnvironmentLayout.cs`, `Core/LivingStreet/**`, PlayMode case tests |
| Cutscenes | WP5 | `Core/Cutscenes/**`, `Runtime/Case/CaseCutscenes.cs`, `CutscenePlayer.cs`, cutscene tests |
| Evidence and kit | WP8, WP7 | `docs/**`, `docs/playtest/**` |

`CaseDirector*.cs` belongs to WP4; WP5 asks for its hooks through WP4 (or after WP4 merges). New `.meta` files come
from `python3 tools/unity_meta.py`; existing metas are never touched.

## Packages, in order

### Wave 1 (two agents in parallel)

**WP1. Case logic, saves and migration** (`dev-jogo`, 5 days)
- Goal: the new case as pure Core data and rules, so every later package builds on tested facts.
- Scope: facts, actions and the reducer for §8 of the design; the three questions, their slots and accepted sets
  (§4); the 11 stickers with places and perception-note keys (§5); scaffold and decoy set-aside unchanged; the
  stuck-deduction musing and hint areas (§7); the stamp rule (both questions + meeting June); the lantern string and
  badge as derived state; the new case file and retiring the old one, dropping retired `street.c01.*` memories,
  resting Pip's own lantern while the case is open, clearing the old cutscene seen set (§11); the new clue marks in
  `PaperBatLayout` (§12). Retire the knocks case's definitions from the case (old IDs stay only in the migration).
- Done: Core tests pass in `tools/core-tests` and enumerate every accepted set, every placement order (no deadlock),
  the decoy never completing a set, the stamp in every order of actions, idempotent repeats, and migration from real
  schema-1 and schema-2 knocks saves (case retired, keepsakes and free-street memories intact, crash at every file
  step recovers); `PaperBatLayoutTests` green with no bat moved (or bat 09 moved along its beam); `check-local.sh`
  green. String keys are referenced by name only (WP3 adds them).

**WP3. Strings, en and pt-BR** (`textos-e-traducao`, 2 days)
- Goal: every line of the case in both languages, with translator context, before the world is wired.
- Scope: about 70 keys: questions, answers, sticker notes and tags, examine lines, testimonies (§5 table as a
  starting point), June, Kit, hint area lines, musing captions, the badge title ("Junior Detective" / "Detetive
  Júnior"), the Continue card for retired saves, cutscene captions; retire the knocks case's keys.
- Done: `PortugueseTableTests` (identical contexts, +35 % budget, Pip feminine) and the conclusion lint pass; every
  line checked against the narrative bible voice rules (Bea excited, Vale calm and old-fashioned, June shy, Kit
  theatrical; no fear words; 8 words average); a list of lines the writer is unsure about.

### Wave 2 (two agents in parallel; starts when WP1 and WP3 are merged)

**WP2. New art kit** (`artista-3d`, 5 days)
- Goal: every new object of the case, reviewed by render before it enters the game.
- Scope: the star lantern (night-blue paper, silver glitter, a warm glow under the bloom threshold, slow turn); the
  orange scrap; star offcuts and glitter for the lantern table; the side passage with its picket gate and latch (open
  and shut states) and the hedge module beside Pip's house; a pumpkin bed with soft soil; small pointy print and Pip
  boot-print decals; the lantern string for Pip's eave (five lanterns, unlit and lit); the felt detective badge for
  Pip's cape (one star, with the later steps planned as variants); June's star paper prop and the old drawing with the
  owl crest; the window lamp flicker card for the round window.
- Done: renders and review sheets at gameplay distance and close (scorecard 4 of 5 for finished pieces), import tests
  green, new contracts in `Core/World/`, metas made; no change to existing models; frames from the next CI run
  looked at.

**WP4. The case in the world** (`dev-jogo`, 5 days)
- Goal: the case playable end to end on the street with greybox fallbacks until WP2's art lands.
- Scope: the new Use targets and verbs (Look, Look up, Measure) at the §3 positions; clue attractions (§5); the side
  passage's collision and route (the heart's south hedge opened for one module); Vale, Bea, Nana Pearl and June wired
  to the new lines and vignettes; June's lookout in the loft and her follow path to the porch; the lantern table as a
  clue until the stamp, then folding again; groups ringing Pip's bell once the star lantern is lit; the hint areas;
  crowd exclusion zones round the new clues; removing the workshop's clue roles (the booth, its show clock and the
  knock toy stay, gated by the new stamp); the lantern string lighting and the badge on the cape in play.
- Done: PlayMode tests for the canonical route, a curious child's route (window and loft first, Green before the
  bench), resume at every major step, the side passage walked by keyboard and stick, the crowd never within 1.5 m of a
  clue; the case 01 sightline test re-pointed (bench sees Pip's path; porch sees the round window); one green CI run
  with frames of every clue, the side gate, the prints with Pip's boot, the loft and the porch string, looked at for
  clipped text and camera.

### Wave 3 (two agents in parallel)

**WP5. Cutscenes** (`dev-jogo`, 4 days; after WP4)
- Goal: the opening, reveal, ending and street-remembers cutscenes of §9 as data on the existing system.
- Done: cutscene Core tests at 30 and 60 fps (every cue once, skip at any time, never ahead: the reveal cannot be built
  before both deductions and the meeting), rewatch discs on the case page, reduced motion; CI frames of every beat
  looked at (nobody but the group near the porch in the intro's last beat).

**WP6. June's and Pip's new poses** (`artista-3d`, 2 days; in parallel with WP5)
- Scope: June sitting by the round window with star paper, her shy "hello" and her hanging of the bat lantern; Pip's
  Measure (setting a boot beside a print) and folding at the table; Aunt Kit kneeling to pin the badge. Clips start and
  end on the rest frame (graphics standards).
- Done: review sheets (8+ frames per clip, hands never through costumes), import tests; WP5 swaps them in by ID.

### Wave 4

**WP7. Words review and playtest kit** (`textos-e-traducao`, 1.5 days; after WP5)
- Scope: the owner's review page of every line in en and pt-BR with pictures; the family playtest kit and observation
  sheet rewritten for the new case (`docs/playtest/`), with the child-sense tests of the proposal §1 as questions.
- Done: localisation tests pass; the sheet renders on one page.

**WP8. Full pass and evidence** (`dev-jogo`, 1.5 days; last)
- Scope: one full CI run of the merged case, every frame looked at for clipped text and camera; `docs/S005-case01-lantern.md`
  evidence; device notes left as pending for the owner's TestFlight build.
- Done: green CI run, the evidence doc, the list of weak points.

## Summary

| WP | Owner | Wave | Days | Depends on |
|---|---|---|---|---|
| 1 Case logic, saves, migration | dev-jogo | 1 | 5 | — |
| 3 Strings en/pt-BR | textos-e-traducao | 1 | 2 | — |
| 2 Art kit | artista-3d | 2 | 5 | WP1 contracts |
| 4 Case in the world | dev-jogo | 2 | 5 | WP1, WP3 (art via fallbacks) |
| 5 Cutscenes | dev-jogo | 3 | 4 | WP4 |
| 6 New poses | artista-3d | 3 | 2 | WP2 |
| 7 Words review, playtest kit | textos-e-traducao | 4 | 1.5 | WP5 |
| 8 Full pass and evidence | dev-jogo | 4 | 1.5 | all |
| | | | **26** | |

After WP8, the orchestrator merges and asks the owner whether to send a TestFlight build. The progression systems
(the badge's later steps, the album, the magnifier, Pip's room) follow as their own plan (`docs/roadmap.md` §0).
