# Living street: pumpkin carving at Nana Pearl's table (phase 2 "Scale A", §4 row 4.5)

Branch `feature/pumpkin-carving` (from `main`, 2026-11-29). Design: `docs/living-street.md` §4 (row 4.5 and "Rules for
every activity"), §3.4 (reserved looks), §6 (coherence rules). Follows the lantern table (`docs/living-street-slice.md`:
the picker, Pip's porch lantern, `neighbourhood.json`). Evidence: the CI run and frames in §7.

## Resumo para o dono

**O que a criança vê:** na frente da varanda da Vovó Pearl, ao lado da escadinha, agora há uma mesinha de jardim verde
com papel pardo, uma abóbora inteira esperando, uma tigela roxa e uma velinha. Quando a Pip chega perto, aparece o
botão "Esculpir".

**O que a criança faz:** toca em "Esculpir". A câmera chega mais perto e enquadra a mesa, a Pip vai até o lugar dela e
se vira para a abóbora, e embaixo da tela aparecem quatro cartões com desenhos de abóboras acesas: feliz, surpresa,
sonolenta e sapeca (com o nome embaixo, mas dá para escolher só pelo desenho). Enquanto isso a luz do corredor da Vovó
acende, a sombra dela passa na janela, a porta abre e ela desce a escada até a mesa: "Uma abóbora pra você, querida?
Escolha uma carinha!". A criança escolhe e toca em "Vamos esculpir!". A Vovó tira a tampa com a serrinha ("Primeiro, a
tampa!"), a Pip pega a colherona e tira as tripas duas vezes ("Que molenga!"), que vão para a tigela, depois pega a
canetinha roxa e desenha os olhos e a boca ("Assim!"). A Vovó corta cada pedaço com a serrinha, coloca a vela, fecha a
tampa e a carinha acende: "Pronto! Uma abóbora só sua." A Pip: "Vai ficar nos meus degraus!". A câmera volta, a Vovó
volta para dentro, e a abóbora fica acesa no degrau de cima da escada da casa da Pip. Leva uns 12 segundos; o botão de
fechar (ou Voltar) pula direto para a abóbora acesa, sem perder nada. Fechar antes de escolher não muda nada ("Volte
quando quiser, querida.").

**Depois:** a abóbora fica no degrau da Pip para sempre (só uma: esculpir de novo troca a carinha). Na mesa da Vovó,
quando a Pip se afasta, aparece uma abóbora nova. "Jogar o caso de novo" mantém a abóbora; "Jogo novo" apaga.

**O que não muda:** o mistério. Ninguém fala do caso, nada é contado, não há tempo nem erro. Enquanto a Vovó está na
mesa, os grupos esperam a vez para tocar a campainha dela.

## 1. What was built

| Piece | Where | State |
|---|---|---|
| Art: the carving pumpkin (lid, pulp, four faces as marker lines and cut-outs), Nana's garden table (bowl with pulp, tea light), her saw, Pip's spoon and marker | `tools/blender/env/pumpkin_carving.py`, export `env_export_pumpkin.py`, review `pumpkin_carving_review.py`; `Resources/Models/Environment/Carving*.fbx` and the `PumpkinCarving` atlas; names in `Core/World/PumpkinCarvingArt.cs` | done; review sheet `docs/evidence/living-street/pumpkin/pumpkin_carving_review.png` looked at |
| The picker's pictures (a lit pumpkin per face, ink outline) | `Resources/UI/PumpkinPicker/pumpkin_face_*.png` (`pumpkin_carving_review.py tiles`), sprite import in `KeepsakeArtImportRules` | done |
| Faces, picker state, the carving timeline, the visit's session | `Core/LivingStreet/PumpkinCarving.cs` (`PumpkinCraft`, `PumpkinPicker`, `CarvingTimeline`, `CarvingSession`) | done |
| Nana comes out to her table and back in | `NeighbourDoors.Invite / AtCraft / SetCraftPose / EndCraft`, new phase `DoorPhase.Crafting` | done |
| Where it stands | `PumpkinCarvingLayout` (Core), a `LivingStreetLayout.Props` entry (so walkers plan round it); the lane's plain pumpkin that stood on Pip's spot moved 1.6 m west | done |
| The screen | `Runtime/LivingStreet/PumpkinPickerView.cs` | done |
| Play: target, camera, Pip's walk and turn, Nana's reaches, tools, lid, pulp, lines, the step pumpkin, Replay and New game | `Runtime/LivingStreet/LivingStreetStage.Pumpkin.cs` (`CarvedPumpkin`) | done |
| Save | `neighbourhood.json` gains an optional `pumpkinFace` (stable ID; schema 1 still, as `lanternWalkDone`) | done |
| Strings | `LocalizationKeys.PumpkinCarving` (15 keys), en and pt-BR with the same contexts | done |

## 2. The sequence

`CarvingTimeline` is a pure function of the carving's clock (the same at 30 and 60 fps), about 12.7 s:

| Time (s) | Nana (GiveTreat reach, saw in her left hand) | Pip (Interact reach, left hand) | Pumpkin |
|---|---|---|---|
| 0–1.6 | lifts the lid ("First, the lid!") | watches | lid lifts and is set down beside it |
| 1.7–3.8 | watches | two scoops with the spoon ("Squishy!") | pulp halves, then gone; the bowl fills |
| 3.9–6.0 | watches | two strokes of the marker ("Like this!") | the eyes, then the mouth, drawn in purple |
| 6.0–10.8 | three reaches with the saw | watches | each drawn piece becomes a dark hole |
| 10.9–12.3 | candle in, lid back on | | the holes light ("There! Your very own pumpkin.") |

The clock starts only when Nana stands at her table, so the child never waits on a timer: she picks while Nana walks
out (about 6 s), and if she is quicker, the carving starts as Nana arrives. Back (or the close disc, which stays on
screen while carving) jumps to the lit pumpkin and saves it.

Nana's tool rides her `Fingers_L` knuckle point, its blade turned toward the piece she works on; Pip's spoon and marker
start in her hand and move up to 60 % / 50 % of the way to the pumpkin at the touch of each reach (her Interact clip is
a chest-height reach that stops short of the table's middle). No new skeletal clips.

## 3. Rules and how they are proved

| Rule | Proof |
|---|---|
| No fail state, no clock, nothing counted | `PumpkinCarvingTests.TheSessionNeverFailsAndBackSkipsToHerLitPumpkin` (close carves nothing; skip still gives the pumpkin; the clock waits for Nana); one pumpkin, a new carving replaces it (`ThePumpkinIsSavedReplayKeepsItAndANewGameClearsIt`); no digits in any string |
| The sequence reads in order | `TheCarvingReadsInOrderLidScoopDrawCutLight` (lid off while working, scooped before drawn, cut only what is drawn, lit only when all is cut, one of them works at a time) |
| Picker: pictures, touch, pad, keys | `ThePickerOpensOnHerFaceAndNothingIsCommittedUntilCarve`, `ThePickerWalksByPadAndKeysFromTheFacesToCarveAndClose`; PlayMode walks the d-pad with Submit and taps the cards; names fit at full size in en and pt-BR |
| Nana comes out and goes back; groups wait | `NanaComesOutToHerTableWorksThereAndGoesBackIn`, `AGroupAtHerDoorKeepsItAndTheTableWaitsItsTurn` (no group rings while she is out; a group already at her door goes first) |
| Placement | `TheTableStandsOnTheEastLaneClearOfTheCaseTheDoorAndTheGroups` (> 5 m from every case point, clear of the waiting arc, the grown-up and the doorbell stand; "Carve" and "Ring" never offered for the same spot); every crowd route test re-ran green with the table as an obstacle |
| Her pumpkin on her steps | `HerPumpkinSitsOnTheTopStepAndLeavesTheWayUpWide` (top tread, east end, 1.2 m of the 1.8 m steps free, clear of where groups wait) |
| Save, Replay, New game | Core test above; PlayMode `NanaCarvesPipsPumpkinAndItGlowsOnHerSteps` (file holds `"pumpkinFace": "cheeky"`, Replay keeps, New game clears) |
| Reserved looks (§3.4 rule 6) | faces happy, surprised, sleepy, cheeky: oval eyes, half-disc sleepy lids, a straight wink slit, mouths with square teeth or round; no crescent, star, owl, fox, moth or bell; test on IDs and on the strings |
| Strings | en and pt-BR, same contexts, Pip a girl; Nana calls her "querida"; the pumpkin is feminine ("Sonolenta", "Surpresa") |
| Case 01 untouched | no case file or case test changed; every Core test green (1021) |

## 4. Decisions taken (reversible)

- **Pumpkins are allowed here.** D35 kept pumpkins off Pip's lantern and the crowd's costumes because a pumpkin there
  would read as Bea's sign. A carved pumpkin on a stoop is street decoration: the lane already has jack-o'-lanterns on
  every stoop. The faces avoid every reserved motif.
- **Nana comes out of her door to the table** instead of standing at it all night: she is a door neighbour, and a second
  Nana at the table would meet the one who answers the bell. While she is out Pip holds her door (groups queue a few
  metres back, as when Pip rings).
- **The table stands on the lawn in front of the long porch**, west of the steps: the porch's own deck is too high for
  Pip to work at and would put the table in the doorway.
- **The carved pumpkin is not carried.** It appears on Pip's steps at once (as the lantern does on her hook); the lit one
  stays on Nana's table until Pip is 9 m away, then a fresh one waits there.
- **Carving again replaces her pumpkin** (one on her steps, never a collection).

## 5. iPhone budget

The table (1.1k triangles) and the waiting pumpkin are one draw call each with their own 1024 atlas; a pumpkin shows one
face's pieces (about 1.5k triangles shown of 5.7k in the file). Tools are hidden except in a hand. No shadows, no
lights; the cut-outs use the jack-o'-lantern glow level (`GlowLevels.JackFace`), under the attic window.

## 6. Weak points and what is left

- Pip's Interact reach stops short of the pumpkin, so the spoon and the marker travel the last few centimetres on their
  own at each touch; a dedicated scoop clip would read better.
- Nana's GiveTreat reach is a hand-out gesture, not a sawing motion; the saw follows her knuckles.
- The street page in the notebook does not draw her pumpkin yet (only her lantern).
- Neighbours still have no voice: Nana's lines are captions.
- The glow on the cut-outs shows faint baked shading lines up close (the atlas bake of the curved pieces).

## 7. Evidence

- Art review: `docs/evidence/living-street/pumpkin/pumpkin_carving_review.png` (faces, steps on the table, Pip at the
  table, the tools, the pumpkin on her steps); tiles in `Resources/UI/PumpkinPicker/`.
- CI run and frames: see the end of this section once the run is green.
