# Progression systems: plan

Status: **plan, 2026-12-07, for the owner's review.** Roadmap item 2 (`docs/roadmap.md` §0), built from the proposal's
§4.2 (`docs/proposal-story-and-progression.md`) and the owner's decisions D38 (visible progress without numbers), D39
(no currency), D40 (album frames for the current night only) and D41 (detective tools that open new spots). Docs only;
nothing here is built. Profiles from `.claude/agents/` (`dev-jogo`, `artista-3d`, `textos-e-traducao`); at most two
agents at once (CLAUDE.md). Sizes are agent-days (one Opus session ≈ one day, CI included). Every package branches
from `main` as `feature/progression-<topic>`, uses `[skip ci]` on intermediate commits, runs `./tools/check-local.sh`
before pushing and is merged by the orchestrator; no agent merges to main or adds `[testflight]`.

## Resumo para o dono

**O problema que isto resolve:** você disse que hoje não há motivo para continuar. O caso da lanterna já entrega um
distintivo e as primeiras luzes no cordão da varanda. Este plano faz o crescimento da Pip aparecer a noite toda, e
de noite em noite, sem números, sem moedas e sem pressa.

**O que a criança ganha logo depois do caso da lanterna (sem esperar o caso 2):**

- **Uma lupa de presente da June.** Assim que o caso termina, há um pacotinho com uma estrela no capacho da Pip.
  Ela abre, ganha uma lupa, e a June acena da janela. Com a lupa, a criança acha **coisinhas escondidas na rua**: uma fila de formigas
  carregando um doce, um caracol dormindo, uma abelhinha numa flor, a corujinha antiga entalhada no teatrinho da Tia Kit
  (lista final em `docs/progression-finds.md`). A rua
  que ela já conhece fica nova de novo. Nada disso é pista de caso, e nada é contado.
- **A porta da Pip abre.** Até aqui a casa dela era só fachada. Depois do caso, a porta fica entreaberta e a Bea grita da
  bicicleta: "É o seu quarto? Me mostra!". Lá dentro, um quartinho aconchegante, com uma prateleira onde ficam os
  presentes dos amigos. O primeiro é um desenho de estrela feito pela June. A cada amigo novo, um presente novo na prateleira.
- **O álbum da Semana das Lanternas.** Um livro de recortes, aberto pelo caderno. Cada noite tem uma página dupla com
  fotos dos momentos dela (a varanda acesa, a June, o distintivo, as coisinhas da lupa). Enquanto o mistério da noite
  está aberto, aparecem alguns cantinhos de foto vazios, sem número e sem desenho do que falta, só para coisas que
  com certeza chegam quando ela resolver (a foto da varanda, o amigo, o presente). As
  noites que vêm depois não aparecem.
- **O nome dela na capa do caderno.** "Detetive Júnior" aparece na capa e os vizinhos passam a chamá-la de detetive.

**O que vem com cada caso novo (a partir do caso 2):** uma peça nova bordada no distintivo e, em algumas noites, um
título novo (Detetive da Rua, Detetive da Rua das Lanternas e, no fim da temporada, Detetive de Candlebrook); um novo
pedaço do cordão de lanternas, pendurado pelo amigo da noite, que vai da varanda até a rua (no final da temporada o
cordão inteiro vira o desfile); um presente novo no quarto; uma página nova no álbum; e um lugar novo que abre (por
exemplo, a escadinha atrás da mesa de cidra no caso 2), anunciado pelo amigo que o abre. A lanterna de mão chega mais
tarde, no caso 3.

**O que fica de fora, de propósito:** pontos, níveis com número, moedas, lojinha, sequência de dias, prêmio por
tempo jogado, aviso para voltar. Nada se perde por não jogar hoje.

**Tamanho:** cerca de **25 dias de agente** para tudo o que não depende do caso 2 (umas duas semanas e meia com dois
agentes), em nove pacotes. Depois, cada caso novo traz a sua parte (cerca de um dia e meio por caso). Pode começar
enquanto você testa o caso 1 com as crianças: se o teste pedir ajustes no caso 1, os ajustes vêm primeiro.

**Preciso que você decida 4 coisas** (§9), cada uma com a recomendada primeiro: como o cordão cresce na temporada;
como a lupa chega; se a Pip ganha um quarto de verdade; e em que noites o distintivo muda de título.

## 1. What case 01 already gives (on `main`, reused, not redone)

| Piece | Where | What it does today | What is missing for the season |
|---|---|---|---|
| Badge steps | `Core/Case/Lantern/LanternProgress.cs` (`BadgeStep`, `Badge`, `BadgeTitleKey`) | two steps, New Kid and Junior Detective; the badge is derived from the street (`streetRemembersCase`) or the current save's stamp; a replay keeps it | the later steps and titles, derived from solved nights, not from one case |
| Badge art | `Core/World/Case01Art.cs` (`BadgeSteps`: `BadgeStar1`, `BadgeStar2`, `BadgeRibbon`, `BadgeStar3`, `BadgeRim`), `DetectiveBadge` model, `Runtime/Case/LanternSet.cs` | five parts already modelled; case 01 shows `BadgeStar1`; pinned on the cape bone `Cape_M1` | showing the parts per step; nights 05–07 need three more pieces when those cases are committed |
| Badge titles | `ui.badge.new_kid`, `ui.badge.junior_detective` in `en.json`/`pt-BR.json` | keys exist ("Novata", "Detetive Júnior") | **not on screen yet**: nothing in `Runtime` reads `BadgeTitleKey` (no notebook cover title, no title-screen line); later titles have no keys |
| Lantern string | `LanternString` in `LanternProgress.cs`; `Case01Art.StringLanternCount` = 5, big lantern 3; `LanternSet` lights the `_Glow` children | lights one small lantern per solved question (who, way, the extra why) and the big middle one at the stamp; derived from the case's facts; the street memory `street.c01.porch_lanterns` keeps it glowing | a season shape: five lanterns cannot hold eight nights; today a replay of case 01 dims it (D29 rests the case's memories) |
| Badge ceremony | `cs.c01.ending` beat 4, `c01.line.kit.badge`, Kit's `PinBadge` pose | a 5 s pin by Aunt Kit; rewatchable from the case page's "Watch: the badge" disc | each later case stages its own pin on the same system (per-case cost, §5) |
| Notebook discs | `Runtime/UI/NotebookRewatch.cs`, `CutscenePolicy.Rewatchable` | felt "watch" discs: the opening anywhere, the reveal, ending and "back on Lantern Lane" on the case page; keyboard V and gamepad North | the album reuses the disc pattern (a "watch" disc on each past night's spread) and the wobble the notebook disc gives when a lantern lights |
| Save slots | `Core/Save/SaveSlotStore.cs` (atomic write, previous copy, kept file, crash-safe), slots `case-c01-lantern`, `street`, `keepsakes`, `neighbourhood`, `case-c01-cutscenes`, `playtime`, `preferences` | every slot has a tested recovery path; `StreetState.SolvedCases` lists stamped cases | one small new slot for what cannot be derived (§3.4); everything else derives from the slots above |
| Street memory and greetings | `Core/Street/StreetMemory.cs`, `StreetGreetings.cs` | five lantern-case memories (porch lanterns, June's bat lantern, the owl show, Bea's lantern, groups at Pip's) | memories for the new things (gift parcel opened, Pip's door open) |
| Keepsakes | `Core/Keepsakes/**`, `Runtime/World/BatMobile.cs` | 30 bats, sketch pages, costume pieces, the bat mobile on Pip's porch eave; "no empty slots" | untouched; the album shows the pages already earned, never the missing ones |
| Parent page | `Runtime/UI/ParentPage.cs` behind the gate | cases solved, places visited, time this week | a line for tools and places, grown-ups only |

**Single-case assumptions to undo.** Two case IDs are constants (`CaseDefinition.CaseId` "c01", the retired knocks
case, and `LanternCase.CaseId` "c01-lantern"); every progress rule reads the lantern case directly. The season needs a
small table of nights that later cases add a row to, so the badge, string, album, room and places read "the nights
solved" instead of "the lantern case".

## 2. Bible checklist pass (`docs/narrative-bible.md` §6)

This is a plan of progression systems, not a case: items about a case's own mystery are checked as "the systems must
not break the case's rule", with the reason given.

| # | Check | Result for this plan |
|---|---|---|
| 1 | Kind true story behind every clue and testimony | N/A as a case; every new thing has a kind in-world reason: June's parcel is her thank-you for the bat lantern; the room is Pip's own; gifts come from friends made |
| 2 | Questions raised by the world, not as tasks | no new questions; no system adds a to-do list. The album's empty frames show no task and no count (D40) |
| 3 | Answers only from the child's placed stickers | the album shows a night's answers only after the child's own placements (its comics come from the notebook's right sets); the string lights only on the child's solved questions |
| 4 | Diegetic attraction, no precision moves | magnifier spots attract by a tiny glint or a motion seen close up (ants marching, a moth on a post), on the walk-and-jump route; none needs a skilled move |
| 5 | Testimonies partial | N/A: no testimony is added |
| 6 | Nothing states a conclusion | album captions describe the picture ("June's window", "The badge"), never why; magnifier lines are perceptions ("Tiny ants! Carrying a sweet."); the conclusion lint runs on every new key |
| 7 | Hints to areas, moves only | the radio stays the case's; magnifier spots and the room get no hint (they are free play), so no hint can point at a find while a case is open |
| 8 | One decoy at most | N/A: no decoy added; magnifier spots stay 1.5 m from every clue and never look like one (§3.4) |
| 9 | Reveal pays off the child's clues and action | the badge pin and the string's big lantern still come only after the child's stamp; the parcel appears only after it |
| 10 | No deadlocks, any order | progress is derived, never gated: a child who skips the parcel, the room or the album loses nothing in the case; tests enumerate night states (§4, P1) |
| 11 | The street visibly remembers | Pip's door stays open, the parcel's ribbon on the porch rail, the room's shelf, the string's segments, the badge's pieces, greetings by title |
| 12 | Seed and continuity | magnifier finds may carry Players lore (the owl crest) but never on Mr. Vale's bench or things (the recommended finale twist, proposal §3.3); Vale stays on his bench until case 05; June's cape stays the only silver cloth |
| 13 | New mechanics serve mystery or exploration | the magnifier lets the child revisit old places for something new (bible §5); the string and badge show progress; the album retells the street's story; the room tells Pip's belonging |
| 14 | Strings in `en.json`/`pt-BR.json` with context, stable IDs | about 45 keys (P2), stable IDs `season.*`, `ui.album.*`, `ui.badge.*`, `lens.*`, `room.*` |
| 15 | Engagement guardrails | no number or count before the child (D38), no currency or shop (D39), frames only for tonight (D40), tools permanent (D41), gifts by stamp not time, no streaks, no timers, no reminders; counts only on the parent page behind the gate |
| 16 | Cutscenes short, skippable, never ahead | no new cutscene in this plan: the parcel and the door are play moments; each later case's badge pin is a beat of that case's own ending, designed with it |

**Engagement guardrails (`docs/engagement.md` §2), item by item.** 1 no ads: none. 2 no purchases: none. 3 no streaks,
timers, daily rewards or FOMO: the parcel waits forever; tonight's frames never expire; nothing changes with the
clock (the in-game night is story time). 4 no notifications: none. 5 no random rewards: every find is placed and fixed.
6 no data: everything stays in the device's save. 7 never gated by time spent: rewards come from stamps and finds. 8 no
social pressure: no sharing of album pages. 9 parents see progress: the parent page gains tools and places. 10 breaks
welcome: the album adds no goodbye or return line of its own; the case's warm chapter-end card stays the only one.

## 3. The systems, as the child meets them

### 3.1 The season table and progress (Core)

One engine-free table, `SeasonNights`, lists the nights in order. Each row holds: night number (story order, never
shown), case ID, friend, badge piece, title (or none), string segment (its small lanterns, one per question including
extras, and one big one), gift, place that opens (or none), tool given (or none). **Only case 01's row is content
now**; later rows arrive with each case's design (§5). Tests use fixture rows so multi-night layouts are proved
before case 02 exists.

`SeasonProgress` derives everything the world draws from the existing slots: nights solved
(`StreetState.SolvedCases`), the current case's facts, and the new slot (§3.4). Nothing is counted in a stored
number; there is no XP. Rules:

- **New game** clears all (D31). **Replay** of a night keeps the badge, tools, room gifts, places and album pages
  (they belong to the street), and rests only that night's string segment until its own stamp, as case 01 does today
  (D29).
- A night's rewards appear at its stamp, in the order of the ending; if the child quits mid-ending, the next load
  shows them all (derived, not event-driven).

### 3.2 Badge and titles (D38)

Each solved night pins one new piece on the felt badge (case 01 `BadgeStar1`, then `BadgeStar2`, `BadgeRibbon`,
`BadgeStar3`, `BadgeRim` for the finale). The title changes on some nights (owner decision 4). The title shows on the
**notebook cover**, under Pip on the **title screen**, and in neighbours' greetings ("Evening, detective!"), with the
pt-BR feminine forms ("Novata", "Detetive Júnior", "Detetive da Rua", "Detetive da Rua das Lanternas", "Detetive de
Candlebrook"). The cover and title-screen lines are new work even for case 01 (§1).

### 3.3 The lantern string across the season (D38; shape is owner decision 1)

Recommended shape: **one segment per night.** Case 01's five-lantern string on the eave is segment 1. At each later
stamp, that night's friend hangs a new segment that continues from Pip's porch post along her front fence toward the
lane (positions settled against `PipHouseArt` and the front path). The current night's segment hangs from the case's
intro with its lanterns unlit (as case 01 does); future segments are not hung (in the spirit of D40). On a finished
night the big lantern and every solved question's lantern glow. Two lanterns can stay dark there, and the rule is the
same as the album's "only what happened": a skipped detective's extra stays a plain paper lantern without glow (it
still lights if the child solves the extra later, so it is never a gap that cannot be filled); and segment 1's fifth
lantern, which no question owns today (`LanternSet.SlotOf` maps only lanterns 1, 2 and 4), lights with the big one at
the stamp (P4, after the playtest fixes merge). Later segments hang no lantern without an owner. The finale's parade takes the whole string down the lane. A segment has one small lantern per question and one
big one; nothing is labelled. Re-uses the `PaperLanternString` lantern model and `_Glow` convention.

### 3.4 The magnifier and its spots (D41; how it arrives is owner decision 2)

- **Arrival (recommended):** from the stamp on, in the same session, a small parcel with a star sticker sits on
  Pip's doormat (derived from the stamp, so a child who keeps playing finds it at once and one who comes back later
  finds it then; nothing rewards quitting, guardrail 3). Use opens it: a magnifier, and from the round window June
  waves (her idle wave, no cutscene). The parcel's ribbon stays tied to the porch rail. No change to case 01's ending,
  which the owner is playtesting. Order after the stamp: the ending ends, play resumes, the parcel waits; Pip's door
  stands ajar (§3.5); the "street remembers" cutscene keeps its place on the next load and does not show the parcel.
- **Use:** with the magnifier, near a spot, the Use prompt shows the magnifier glyph (per control scheme, D25) and
  "Look closer" opens a close shot of the spot, Pip's perception line, and a snapshot in tonight's album spread. The
  magnifier is never needed for a case, is never spent, and stays forever.
- **Spots in Lantern Lane:** 8 tiny finds, each a little story. **Settled by P2 in `docs/progression-finds.md`**
  (ants, snail, leaf cup, owl crest, ladybird, bee, mushrooms, frog); the first list, kept for the record: an ant line
  carrying a candy corn along the plaza kerb; a moth asleep on a lamp post; a mouse's tiny door at the foot of the
  maple; a snail whose shell curls like a lantern on Mr. Fogg's gate; the owl crest stamped on the old base of Kit's
  booth; a child's chalk drawing on the Green's path; an old Night of Lanterns ticket tucked in a fence crack; a
  ladybird on a pumpkin stalk by the lane. Rules for the final list:
  ≥ 1.5 m from every case 01 clue and hint area, not in a paused street-extra's zone, none in case 01's reserved looks
  (star shapes, silver glitter, pointy boots), crowd exclusion as for clues, no finale spoiler.
- **Saved:** spot IDs found, in a new slot `season.json` (schema 1, `SaveSlotStore`), with the parcel opened and the
  door announced. Nothing else is stored; no total is shown.
- **Later tools:** the hand torch (case 03) is a row of its own case; this plan builds the tool framework (held prop,
  Use verb per tool, spot list per tool) so it is data then.

### 3.5 Pip's room with friends' gifts (owner decision 3)

Recommended: **Pip's front door opens after case 01** and leads, by the page-turn threshold (D24, D24.1, "bigger on
the inside"), to her small bedroom: bed, window over the porch, a moving box or two, and a **gift shelf**. The
shelf shows one gift per friend made. June's gift is **a new prop**: her own star drawing, signed with a little star
(P5 models it); the old drawing with the owl crest is the case's seed and stays with June in her loft. Later rows add
their gifts. The room is the first "place that opens" (§3.6). The door stands ajar from the stamp on, and the opening
is announced in play by one friend in one place: the first time Pip comes near her door after the stamp, Bea calls
from her bike corner "Is that your room? Show me!" ("É o seu quarto? Me mostra!"). June stays at her window (she is
the one who waves when the parcel opens), so nobody is in two places.
This unpauses one street extra, "Pip's own door" (roadmap §0), and nothing else of phase 2. The bat mobile stays on the
porch eave (S004), visible from the room's window.

### 3.6 Places that open

A Core rule and a Runtime hook: a place opens at a night's stamp, a named friend announces it in play with one line at
its threshold, and it stays open (street memory). Case 01 uses it once (Pip's door). Places of later cases (the steps
past the cider table for 02, the park gate for 03) are **not** built here: they need the S006 place framework and
their own approved designs (roadmap §1, D37). This plan only makes their opening a table row.

### 3.7 The Lantern Week album (D40)

- **Where:** a ribbon tab at the back of the notebook (no new button on the play screen).
  It is a scrapbook, not the deduction notebook: no questions, no tray.
- **A spread per night**, in story order: the porch shot after the stamp, the friend's portrait, the badge piece,
  the gift, the place, the magnifier finds pasted there, and the night's solved comics drawn from the child's own stickers.
  A past night's spread shows only what was found or happened; it never shows gaps. A "watch" disc on a past night
  replays its ending (the notebook disc pattern).
- **"Tonight"** is the night whose case is open (not yet stamped). At the stamp it becomes a past night; after case
  01's stamp, until case 02 exists, there is no tonight and night 1 is the last spread.
- **Tonight's frames:** a few empty paper photo corners, all the same size, **no silhouettes, no number, no labels**.
  They stand only for things that are not clues and that tonight's stamp is sure to fill (the porch shot, the friend,
  the gift), so they never tell how many clues a question needs or who the answer is (bible §5's notebook rule), and
  no corner ever shows that cannot be filled while it shows. Magnifier finds never get frames: each one is pasted onto
  the latest spread when it is found, with no space kept for the others.
- **Future nights are not shown.** Before case 01's stamp, the album holds only tonight's spread.
- **Pictures** are staged from shot data, as sticker memories are (D32, `StickerMemoryStage`), so no image files are
  written to the device.

## 4. Work packages

### Ownership rule (so two agents never touch the same files)

| Area | Owner package | Files |
|---|---|---|
| Season logic and save | P1 | new `Core/Season/**` and its tests in `Tests/EditMode/Core/Season/`; `Core/Case/Lantern/LanternProgress.cs` (the badge and string rules move behind `SeasonProgress`); `Core/Street/StreetMemory.cs` (new memories); `Core/Parent/**` for the parent page's lines |
| Strings | P2, P8 | `Content/Resources/Localization/en.json`, `pt-BR.json`, `Core/Localization/LocalizationKeys*.cs`, `PortugueseTableTests` cases, `tools/l10n/**` data |
| Street art | P3 | `tools/blender/**` (new scripts only), new FBX/PNG under `Content/Resources/Models/`, new `Core/World/SeasonArt.cs` and `Core/World/LensSpotsArt.cs` contracts |
| Room art | P5 | `tools/blender/**` (new room scripts only), room FBX/PNG, `Core/World/PipRoomArt.cs`; the door leaf split of `PipHouse.fbx` (its script only) |
| World wiring (street) | P4 | `Runtime/Case/LanternSet.cs`, `Runtime/Case/CaseDirector*.cs`, `Runtime/Case/CaseUseTargets.cs`, new `Runtime/Season/**` (tools, spots, string segments, parcel), `Core/LivingStreet/LivingStreetRules.cs` (exclusion zones), `Core/Street/StreetGreetings.cs` (greetings by title), PlayMode tests for them |
| Album UI | P6 | new `Runtime/UI/AlbumView*.cs`, new painters in `Core/Art/` for album paper, `Runtime/UI/NotebookView.cs` (only the ribbon tab and the cover title), `Runtime/UI/NotebookRewatch.cs`, title screen in `Runtime/UI/GameUi.cs`, `Runtime/UI/ParentPage.cs` (tools and places lines), `Runtime/Case/StickerMemoryStage.cs` (staging album pictures), album PlayMode tests |
| Room and places | P7 | `Core/World/Thresholds.cs` (Pip's door ends), `Core/World/InteriorWalkMap.cs`/`InteriorCamera.cs` additions, new `Runtime/World/PipRoom*.cs`, `Runtime/Case/CaseDirector*.cs` (in wave 4 only, after P4 has merged), room PlayMode tests |
| Evidence and kit | P8, P9 | `docs/**`, `docs/playtest/**`, `docs/evidence/progression/**` |

Rules: `CaseDirector*.cs` and `LanternSet.cs` have one owner per wave (P4 in wave 2, P7 in wave 4). New `.meta` files
come from `python3 tools/unity_meta.py`; existing metas are never touched. **Case 01 playtest fixes come first:** if the
owner's family playtest asks for changes to case 01, those fixes merge before any progression package that touches the
same files, and the progression package rebases on them (it yields, not the fix).

### Wave 1 (two agents; can start now, during the case 01 playtest)

**P1. Season core and save** (`dev-jogo`, 3 days)
- Goal: one tested place that says what Pip has earned across the season, so every later package only draws it.
- Scope: `SeasonNights` with case 01's row and fixture rows for tests; `SeasonProgress` (badge step and pieces,
  title key, string segments and their lit lanterns, album spreads and tonight's frames, gifts on the shelf, tools
  owned, places open, parcel waiting); `BadgeStep` grows to the five steps of D38; `LanternProgress.Badge` and
  `LanternString` read through it with unchanged results for case 01; `season.json` slot (lens finds, parcel opened,
  door announced) with `SaveSlotStore`; the tool framework (tool → spot list → Use verb); New game and Replay rules
  (§3.1); new street memories (parcel ribbon, Pip's door open); parent page lines (grown-ups only, counts allowed
  there).
- Done: Core tests in `tools/core-tests` enumerate every subset of fixture nights solved, with and without a replay
  open, and prove: no reward before its stamp, nothing lost on replay except that night's segment, tools never lost,
  tonight's frames only for the open night and every corner shown filled by that night's stamp, no future night in the album, no count reachable from any child-facing
  value; `season.json` survives a crash at every file step and reads old saves (absent file = nothing found);
  existing `LanternProgress` and `StreetMemory` tests unchanged and green; `check-local.sh` green. Keys referenced by
  name only (P2 adds them).

**P2. Strings and the finds list** (`textos-e-traducao`, 2 days)
- Goal: every line and caption of the systems in en and pt-BR, and the final list of magnifier finds, checked
  against the rules of §3.4.
- Scope: about 45 keys: the three later badge titles; Pip's perception line for each of 8 finds; the parcel's examine line
  and June's wave caption; Bea's "Is that your room? Show me!" and the room's examine lines (bed, window, shelf, June's drawing); album
  tab name, spread captions, "watch" disc names, the Use prompt "Look closer";
  the parent page's tools and places lines. Pip feminine; Vale calm and old-fashioned, June shy, Kit theatrical, Bea
  excited.
- Done: `PortugueseTableTests` (identical contexts, +35 % budget, Pip feminine) and the conclusion lint pass; no
  number words or counting phrases in child-facing keys; the finds list with one line each on why it is clear of
  clues, reserved looks and the finale; a list of lines the writer is unsure about.

### Wave 2 (two agents; after P1 and P2 merge)

**P3. Street art kit** (`artista-3d`, 4 days)
- Scope: the magnifier (held prop, on Pip's hand bone, and a close-shot version); the star-sticker parcel and its
  ribbon; the eight lens finds as tiny dioramas, each readable only in its close shot and calm at play distance; the
  string segment module (three small lanterns and one big, the existing lantern model) with fence hooks; Pip's
  "look closer" pose (bend and peer, rest-frame start and end); June's wave at the round window if not already a
  clip.
- Done: renders and review sheets at play distance and close (scorecard 4 of 5), import tests, contracts in
  `Core/World/`, metas; no existing model changed; frames from the next CI run looked at.

**P4. Season in the street** (`dev-jogo`, 4 days)
- Scope: badge pieces per step on the cape; segments hung and lit from `SeasonProgress`; the parcel on the doormat
  and its Use; the magnifier in hand and the "Look closer" Use on spots with a close shot, line and album snapshot;
  spot attractions (glint, ant march, moth flutter) visible only within a short radius; crowd exclusion round spots;
  greetings by title; greybox fallbacks until P3 lands.
- Done: PlayMode tests: the parcel from the stamp in the same session and on later loads, never before; every spot reachable by walk and tap jump,
  1.5 m from clues and hint areas, out of case 01's shots; Use by touch, keyboard and gamepad; a replay of case 01
  dims only its segment; one green CI run with frames of the parcel, each find's close shot, the string from the path
  and the badge close up, looked at for clipped text.

### Wave 3 (two agents)

**P5. Pip's room art** (`artista-3d`, 4 days; after P3)
- Scope: the bedroom interior (bed, window over the porch, boxes, a rug, a lamp, the gift shelf with June's drawing
  and empty shelf space that is just wood, not outlined slots); the door leaf split from `PipHouse.fbx` with open and
  shut states; room glows by `GlowLevels`.
- Done: review sheets from the gameplay camera at 4:3 and 19.5:9, triangle budget, import tests, contract
  `PipRoomArt`; frames looked at.

**P6. The album** (`dev-jogo`, 3 days; after P4)
- Scope: the notebook's ribbon tab, the badge title on the cover and on the title screen; spreads from
  `SeasonProgress`; pictures staged from shot data; tonight's blank corners; the "watch" disc on past spreads;
  navigation by `UiNavigate` (touch, gamepad, keyboard), safe area and every aspect ratio; reduced motion turns pages
  with a cut.
- Done: PlayMode tests: before the stamp only tonight's spread, after it no gaps on the past spread, no silhouette or
  number anywhere (a test walks every element of every spread for digits and counts), every control scheme reaches
  every disc; one green CI run with frames of the album at 4:3, 16:9 and 19.5:9 in en and pt-BR, looked at for clipped
  text.

### Wave 4 (two agents)

**P7. Pip's door, room and places that open** (`dev-jogo`, 3 days; after P5 and P6)
- Scope: Pip's door threshold (page-turn, D24.1) and the room's camera and walk map; the gift shelf from
  `SeasonProgress`; the door ajar from the stamp and Bea's line the first time Pip comes near it; the place-open hook (stamp →
  announced in play → open forever) proved on Pip's door and on a fixture place in tests.
- Done: PlayMode tests: the door shut before case 01's stamp and open after, on New game and on Replay; walk in and out
  by every control scheme; clues of the case never inside the room; one green CI run with frames of the door, the room
  and the shelf, looked at.

**P8. Words review and playtest addendum** (`textos-e-traducao`, 1 day; in parallel with P7)
- Scope: the owner's review page of every new line with pictures; an addendum to the family playtest kit in
  `docs/playtest/` with what to watch: does the child notice the parcel, use the magnifier unasked, open the album,
  show the room; does anything feel like pressure (D40's revisit condition).
- Done: localisation tests pass; the addendum fits one page.

### Wave 5

**P9. Full pass and evidence** (`dev-jogo`, 1.5 days; last)
- Scope: one full CI run of the merged systems over case 01 from New game to the room, every frame looked at; the
  evidence doc `docs/progression-evidence.md`; device notes left pending for the owner's TestFlight build.
- Done: green CI run, the evidence doc, the list of weak points.

### Summary

| P | Owner | Wave | Days | Depends on | Needs case 02? |
|---|---|---|---|---|---|
| 1 Season core and save | dev-jogo | 1 | 3 | — | no |
| 2 Strings and finds list | textos-e-traducao | 1 | 2 | — | no |
| 3 Street art kit | artista-3d | 2 | 4 | P1 contracts | no |
| 4 Season in the street | dev-jogo | 2 | 4 | P1, P2 (art via fallbacks) | no |
| 5 Pip's room art | artista-3d | 3 | 4 | P3 | no |
| 6 The album | dev-jogo | 3 | 3 | P4 | no |
| 7 Door, room, places | dev-jogo | 4 | 3 | P5, P6 | no |
| 8 Words review, playtest addendum | textos-e-traducao | 4 | 1 | P6 | no |
| 9 Full pass and evidence | dev-jogo | 5 | 1.5 | all | no |
| | | | **25.5** | | |

If the owner chooses no room (decision 3b), P5 drops, P7 shrinks to 1 day (the gift shelf moves to the porch and
the place hook is proved on a fixture only), and the total is about 19.5.

## 5. What can start before case 02, and what needs it

**Before case 02 (all nine packages above).** Everything the child gets after case 01: the season table with one real
row, the badge's titles on the cover and title screen, the string's segment shape (segment 1 only on screen), the
magnifier with its eight finds, the parcel, Pip's door and room with June's gift, the album with night 1. Multi-night
layouts are proved with fixture rows in Core tests and a fixture night in PlayMode, never shown in a build.

**Needs case 02 (or later), per case, about 1.5 agent-days added to each case's build plan:**

| Each new case supplies | Built by | Notes |
|---|---|---|
| its `SeasonNights` row (friend, badge piece, title or none, segment size, gift, place, tool) | that case's logic package | data and a test |
| its badge pin in its ending cutscene | that case's cutscene package | a beat on the existing system |
| its string segment's hang point and the friend hanging it | that case's world package | the P3 module |
| its gift model for the shelf | that case's art package | one small prop |
| its place that opens (case 02: the steps past the cider table; case 03: the park gate) | S006 place framework, then the case | the P7 hook announces it |
| its album strings (spread captions) | that case's strings package | a handful of keys |
| a new tool (case 03: the hand torch) and its spots | that case's packages | the P1 tool framework; spots never gate a clue of an earlier case (D41) |
| badge pieces for nights 05–07 | when those cases are committed (D27) | three more parts on the `DetectiveBadge` model |

## 6. Risks

| Risk | Net |
|---|---|
| The family playtest reopens D36, D38 or D40 (for example the empty frames feel like pressure, or the string goes unnoticed) | wave 1 is mostly logic that survives a change of look; P8's addendum asks exactly these questions; frames can be switched off by one rule in `SeasonProgress` |
| Playtest fixes to case 01 collide with progression on `LanternSet.cs`, `LanternProgress.cs` or `CaseDirector*.cs` | the ownership rule: fixes merge first, progression rebases; P1 keeps `LanternProgress`'s public results unchanged |
| Magnifier finds read as clues or crowd the case | 1.5 m from clues and hint areas, no reserved looks, never visible in case shots, tested (P4) |
| A find spoils the finale (Vale as the fifth Player) | none on Vale's bench, sweets or path; P2's list states each find's clearance |
| The album leaks the number of clues or the answer | frames only for non-clue things, no silhouettes; a test walks every element for digits; the friend's corner stays blank until the stamp |
| Season string does not fit the front of Pip's house by night 8 | P3 models one segment and checks the full eight-segment run along the fence in a render before wiring |
| String segments along Pip's front fence enter case 01's shots (the bench view pans along her front path; the decoy scrap lies on it), so a Replay of case 01 would show later nights' lanterns in its clue shots | the D43 rule applies: a segment stays out of a case shot when it lies outside the frame the game really uses (checked at 4:3 and 19.5:9) or the hedge or house hides it; P3 renders the eight-segment run from the bench view first; if it cannot clear the shots, segments hang along the house front's eave line instead |
| Pip's room grows into the paused street extras | only Pip's own door unpauses; the room has no new activity beyond the shelf and examine lines |
| Pictures staged at album open cost frame time on older iPhones | render once per open at reduced size, cached for the session; measured in P9 |
| Children who finished case 01 before this lands | everything derives from `street.json`: the parcel and the door appear on their next load |
| Later cases are not designed yet, so the table's shape may not fit them | the row is small; a case that needs more adds a field with its own design, and fixture tests show the album and string handle 1–8 nights |

## 7. Decided in this plan (routine, changeable)

- The album opens from a ribbon tab at the back of the notebook, not from a new HUD button.
- Album pictures are staged from shot data, not saved images.
- Replay rests only the replayed night's string segment (D29); badge, tools, gifts, places and pages stay.
- Magnifier spots get no hints; the radio stays the case's.
- One new save slot, `season.json`, for what cannot be derived; no counters anywhere.
- The bat mobile stays on the porch eave.

## 8. Order with the rest of the roadmap

Roadmap §0 order is kept: item 2 (this plan) may run alongside item 3 (the family playtest of case 01). The case 02
design (item 4) can start once the playtest is read; it fills its row of §5's table. No package here changes case
01's questions, clues, lines or cutscenes.

## 9. Decisions for the owner

Each is ready for the question tool, in Portuguese, the recommended option first.

1. **Como o cordão de lanternas cresce na temporada?**
   - (a) Um pedaço novo de cordão a cada noite, pendurado pelo amigo da noite, indo da varanda da Pip pela cerca até
     a rua; só o pedaço da noite atual tem lanternas apagadas, e as noites futuras não aparecem. No final, o cordão
     inteiro vira o desfile. (Recomendado)
   - (b) Um cordão só, na varanda, com um gancho para cada noite já à vista desde o começo (mostra quantas noites
     faltam).
   - (c) Cada noite tem o seu cordão na varanda, que apaga quando a noite seguinte começa (simples, mas não mostra o
     caminho todo).
2. **Como a lupa chega para a Pip?**
   - (a) Um pacotinho da June com uma estrela no capacho da Pip, na volta seguinte ao jogo depois do caso 1; a June
     acena da janela. Não mexe no final do caso 1 que você está testando. (Recomendado)
   - (b) A June entrega a lupa na cena final do caso 1 (fica mais bonito na história, mas muda uma cena que está em
     teste com as crianças).
   - (c) Esperar o caso 2 para dar a lupa.
3. **A Pip ganha um quarto de verdade?**
   - (a) Sim: depois do caso 1 a porta dela abre e leva a um quartinho com uma prateleira de presentes dos amigos
     (cerca de 6 dias a mais). (Recomendado)
   - (b) Não por enquanto: os presentes ficam na varanda e na janela, vistos de fora.
   - (c) O quarto vira só uma página desenhada no álbum.
4. **Em que noites o distintivo ganha título novo?** (cada noite sempre ganha uma peça bordada nova)
   - (a) Detetive Júnior na noite 1, Detetive da Rua na 2, Detetive da Rua das Lanternas na 4 e Detetive de
     Candlebrook no final. (Recomendado)
   - (b) Um título novo a cada noite (precisamos inventar mais títulos).
   - (c) Título novo só na noite 1 e no final; nas outras, só a peça bordada.
