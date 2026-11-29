# Living street: the Lantern Walk and the crowd's sound (phase 2 "Scale A")

Status: **built on `feature/lantern-walk`, not merged; CI run 247 green.** Implements two items of `docs/living-street.md` §9 phase 2
(Scale A): the Lantern Walk loop that grows per case (§4.3, §1 anchor 2, §3.2) and crowd audio (§8 "Audio"). Evidence:
the CI run and frames in §7.

## Resumo para o dono

**O que a criança vê:** a Treinadora Amara e três crianças fantasiadas, cada uma com uma lanterna de papel acesa, fazem
uma volta devagar pela rua: saem do lado sul da rua, sobem pela beira do quarteirão do mistério (sem entrar nele),
param um instante para erguer as lanternas ("Lanternas bem alto!"), seguem pela calçada norte, contornam o cantinho
da pracinha e voltam. No fim todo mundo comemora ("Viva! Que passeio lindo!") e a fila espera um pouco antes da
próxima volta. Cada volta leva dois minutos.

**O que a criança faz:** chega perto da fila e aperta "Entrar", ou simplesmente anda até o lugar dela no fim da fila.
A partir daí a Pip anda sozinha com o grupo, no ritmo das lanternas, sem precisar segurar o direcional. Para sair,
aperta "Sair" ou empurra o direcional para onde quiser ir. Pode entrar em qualquer volta, a qualquer momento.

**O que fica:** a Pip anda sempre no fim da fila, assim ninguém passa entre a câmera e ela. Depois da primeira volta
completa, a Amara diz "Esse lugar agora é seu, Pip!": o fim da fila fica guardado para ela. Quando a Pip volta, a Amara diz "Guardei um lugar pra você, Pip!" e as crianças da fila
acenam para ela. A cada caso resolvido a fila ganha mais uma criança com lanterna (lido do carimbo do caso, nunca de
texto da tela). Nada é contado na frente da criança.

**O que se ouve:** lá longe, o burburinho de famílias conversando e uma risada de criança de vez em quando, mais
forte quando há gente perto da Pip; os passinhos da fila na calçada (pedra) e na grama, diferentes; e um "eba!"
pequeno quando um doce cai no balde de uma criança. Tudo isso fica baixinho por baixo do mistério: quando as batidas
tocam, ou quando o caderno, uma conversa ou uma cena está na tela, a rua quase some.

**Provisório:** a Amara usa o corpo de adulto do kit com roupas dos vizinhos que ninguém mais usa na rua: gorro
laranja de pompom, suéter listrado laranja e ameixa, óculos e cabelo ruivo. A fantasia de espantalho dela é reservada
e vem no kit v2. Os sons novos foram feitos como os outros, mas ainda esperam
o seu ouvido (prévia em `docs/evidence/living-street/audio/crowd_preview.mp3`).

## 1. What was built

| Item | Where | Proof |
|---|---|---|
| The loop: data-driven sections (lane start, heart edge with the "Lanterns high!" stop, north sidewalk, the Green's corner, lane south), joined and rounded into one closed path | `Core/LivingStreet/LanternWalk.cs` (`LanternWalkSection`, `LanternWalkRoute`, `LanternWalkLayout`) | Core `LanternWalkTests`: closes where it starts; areas green, east lane, heart edge; a new section joins with `Route.With(section, "heart_edge")` |
| The clock: a lap of 120 s (walk about 70 s at 0.75 m/s with eased starts and stops, a 6 s stop, a 5 s cheer, the gathering), a pure function of the walk's own time, fixed 1/60 s steps | `Core/LivingStreet/LanternWalkClock.cs` | Core: the same poses and events at 30 and 60 fps; frozen and paused change nothing; no jump in speed; nobody overlaps in the line (closest 1.09 m) |
| Pip joins (walking up to her spot or Join) and steps out (Step out or a clear push of the stick) on any lap; auto-follow (her stick is muted the moment she joins) | `LanternWalkClock.Join/Leave`, `LanternWalkFollow`, `StepOutGesture`, `Runtime/LivingStreet/LivingStreetStage.LanternWalk.cs`, `GameInput.PlayerMoveMuted` | Core: joins in every phase of four laps, steps out each time, worst gap to her spot 0.01 m (simulated motor at 30 and 60 fps); the stick only counts after it came back to rest; PlayMode `PipJoinsAndWalksWithTheLineWithNoSteeringThenStepsOut` |
| The end cheer and the saved spot (the end of the line); waves after the first walk; Amara's invitation | `LanternWalkClock` events, `NeighbourhoodState.Walked` (`lanternWalkDone` in `neighbourhood.json`) | Core `TheEndCheerSavesHerASpotAndTheChildrenWaveAfterwards`, `BeforeHerFirstWalkAmaraInvitesHerAndNobodyWaves`, save round trip; PlayMode `TheEndCheerSavesHerASpot` |
| A lantern per solved case | `LanternWalkRules.Lanterns(SolvedShown(StreetState.SolvedCases, StreetView.Remembers))`, wired in `CaseDirector.LivingStreet` | Core: 3, 4 after case 01's stamp, capped at 6; a replayed case's lantern rests until its stamp (D29); a new lantern joins at the next lap, never mid-walk |
| Walkers in the crowd's budget (one tier cap, culling, LOD, 15 Hz band, one capsule each) | `CrowdView.AddWalk` | PlayMode: every walk body built; none ever in the case block |
| Crowd audio: murmur bed, the walk's footsteps (path or grass), small cheers | `Core/Audio/CrowdAudio.cs` (`CrowdAudioMix`), `GameAudio` (crowd section), `AudioRig.SetEventTrimDb`, `tools/audio/spookyaudio/sounds.py` | Core `TheCrowdIsQuietUnderTheMystery`, `TheWalkSoundsOnThePathAndOnTheGrass`, `AudioWiringTests`; audio tests (every take passes its checks, catalog sync); PlayMode `TheCrowdMurmursUnderTheCaseAndCheersStayUnderIt` |
| Strings: 9 keys with translator context, en and pt-BR (Pip feminine) | `LocalizationKeys.LanternWalk`, `en.json`, `pt-BR.json` | Core `AmarasLinesAreKeysWithContextInBothLanguages` (same context, no digits, no case words, Portuguese within +35 %); l10n check |

## 2. The route and the case's limits

- The loop never enters the case block (every sample 0.1 m apart is outside the heart): case 01's cap of three
  walkers in the heart (D34) is untouched. "Heart edges" is the turn just outside the east hedge gap (x = 22.9, the
  block ends at 22). Closest the walk comes to a case target: 14.5 m.
- It keeps 0.9 m from every obstacle box, never walks over a door's stoop or the lantern table, and Pip in the line is
  never offered Ring, Make or Treat (the free-world prompts give way to Step out while she walks).
- No standing walker faces a hint area (the stop and the gathering are checked every 0.1 s of a lap).
- The north stretch runs on the sidewalk's slabs (feet at the slab top), the rest is lawn: the footsteps follow.
- **With the crowd:** the walk is known ahead, so the crowd keeps a door free for it. When the line will pass a door's
  visiting places (the family's gathering, the children's arc, the grown-up, the hand-over) within the next 55 s, a
  family coming to that door walks on to the next one, and a family waiting its turn gives up its place
  (`CrowdInputs.WalkCrosses`, `LanternWalkClock.DoorsCrossedSoon`). In front of Mr. Fogg's path the line steps a
  little off the slabs (z = 2.05) so it passes in front of his visitors' grown-up and his door is never kept. In 12
  simulated minutes the line never came within 0.70 m of a family standing at its door; walkers brush past each other
  where paths cross in 3.3 % of frames (the turn at the Green and the trips across the sidewalk). Only the Abbotts'
  door is kept for the line, a little over half of each two minutes; visits in those 12 minutes: Mr. Fogg 16, Nana
  Pearl 15, the Abbotts 10.
- **Pip in the line's way:** a Pip who stands still is never pulled into the line; whoever comes to her steps 0.75 m
  round her and back (closest 0.75 m over a lap). Walking up to her spot (toward it or along with it) joins her.
- A cutscene, the notebook or a conversation steps Pip out of the line (a case question always wins the screen); the
  walk freezes with the crowd during cutscenes.

## 3. People and looks (placeholders)

- **Coach Amara (placeholder):** the grown-up body in the neighbours' house-clothes parts (`CrowdNeighbours`), which no
  walker wears: an orange bobble beanie (`Beanie_Orange`), the orange-and-plum striped jumper (`Body_AbbottA`), glasses
  and freckles (`Head_AbbottB`), auburn hair, green slippers, hands free to lead (that set has no lantern). Her
  scarecrow costume is a reserved look (§3.4 rule 6) and comes with crowd kit v2; the recipe is
  `LanternWalkLayout.AmaraRecipe`, the one place to swap. A Core test proves no walker or lantern child shares her
  body, head or hat. The first placeholder (the cat mum's jumper and face without the ears) read as the cat mum
  (frame 125 of run 247), so it was replaced. The Abbotts at their door wear the same jumpers and head pieces, but
  they never leave their doorway.
- **Lantern children:** kit costumes with the kit's `Lantern_Paper` in place of the pail (the same hand bone): skeleton,
  candy corn and ghost walk from the start; cat, robot and the little queen join one per solved case.
- Pip has no cheer clip yet: at the end cheer she plays her Interact gesture.

## 4. Crowd audio

| Event | What it is | Bus, level | Plays |
|---|---|---|---|
| `amb_crowd_murmur` | far chatter of children and grown-ups, a child's laugh now and then; 3 stereo 12 s loops (Ogg q1: it is low-passed far-off chatter), −31 LUFS | Ambience (effects slider, pause, voice duck, the bed's indoor muffle and cutscene step-back) | always outdoors, its trim from −15 dB (nobody near) to 0 dB (a busy lane) |
| `street_steps_stone` / `street_steps_grass` | five children's soft shoes at the line's pace; 3 mono 4.8 s loops each (Ogg q3, to keep the imported effects under the 9 MiB lean budget), −29 LUFS | Sfx, 3D at the line's middle | while the line walks within 14 m of Pip, crossfaded at the kerb |
| `street_kid_cheer` | a small child's "yay!" (two children on even takes); 4 mono takes, −26 LUFS | Sfx, 3D at the child | a sweet drops into a crowd child's pail (door or Pip's porch); the walk's end cheer |

- **Under the mystery** (`CrowdAudioMix`): every clue sound playing (knocks, floor hum, cam, wind wheel) ducks the
  murmur and the steps by 20 dB within a quarter second, released slowly; while a cutscene, the finale, the cutaway,
  the notebook or a conversation is on screen, −12 dB; indoors −18 dB on top of the bed's muffle. A cheer is dropped,
  never delayed, in all three cases. No knock, no three-beat rhythm anywhere (voices and steps are placed at random).
- **How they are made:** `tools/audio/spookyaudio/sounds.py`, the same pipeline as every effect (seeded, mastered by
  category, checked: loudness, true peak, seam, DC, sub-bass, duration). The voices are cut from the project's own
  generated babble sources (`tools/audio/generated/voice`, D20.1), short pieces only, pitch and formants moved well
  away from the cast (children up 1 to 4 semitones and formants +6 to +16 %, grown-ups down 2 to 5 semitones and
  formants −7 to −16 %), low-passed by distance and set in a short outdoor space. Nothing is downloaded and no new
  generation request was made. The steps reuse the footstep models.
- They ship before the owner's listening review, like the doorbell did (D20.1): preview
  `docs/evidence/living-street/audio/crowd_preview.mp3` (10 s of murmur, the steps on stone then grass, the four
  cheers). The spectrograms were looked at; nobody has listened yet.

## 5. Decisions taken (reversible)

- **Auto-follow, not loose follow.** In the line Pip's motor gets a scripted stick toward her moving spot (the spot's
  own speed plus a pull on the gap, at most 2.4 m/s to catch up); the child's stick is muted, so there is no steering
  test at all and a child who keeps holding forward does not run ahead. Her real walk clip, collisions and camera play.
  A loose follow would still ask a 6-year-old to steer.
- **Stepping out with the stick** needs the stick to come back to rest once after joining, then a clear push for
  0.3 s: walking up to the line while pushing does not step her straight out again; a nudge does not either.
- **The start is on the lane's south side by the heart's edge,** not at the Green: the Green's corner is the
  strollers' turn and look stop, and a line of seven standing for half a minute there walked through them (10 % of
  frames in the first try). The cheer happens there too.
- **Pip's spot is always the end of the line** (the spot Amara saves her). First the saved spot was right behind
  Amara, and the child walking behind Pip came between the play camera and her (frame 125b of run 247). With nobody
  behind her, the camera on its boom behind her always sees her: a Core check counts every frame of four laps with her
  in her place (0 blocked of 16,757 at 60 fps; while she trots in from afar beside the line it is not counted), and
  the PlayMode walk test checks the real play camera's sight line to her chest against every walker's body each frame.
  The game has no near-camera fade or dither for bodies, so placing her last was the simplest robust choice.
  **And the camera keeps behind her:** the line walks slower (0.75 m/s) than the camera's auto-recenter threshold
  (1 m/s) and stands still at the start, so the play camera never came round behind her and could sit in front of her,
  looking through the children ahead (run 249's PlayMode check caught it: 41 frames). While she walks in the line the
  rig is told to keep behind the line's heading (`CameraRig.KeepBehindYaw`, `CameraOrbitModel.RecenterSpeedInput`): it eases round with
  the usual gentle recenter, following the line's heading rather than Pip's own facing (run 251 still caught 8 frames
  while the camera came round slowly after she joined, so joining now swings it behind the line at once, as the recenter
  button does); the player's own orbit still wins.
  Run 253 showed Pip side-on in the line, and run 257's diagnostics why: near the hedge gap she ends up a little
  ahead of or beside her spot (the crowd's own way up at x = 24 runs right beside the line there), so her motor's
  velocity points back toward the spot while she moves on with the line, and she faced that velocity. In the line her
  motor now turns her to the line's heading instead (`PipMotor.FaceYawOverride`; walls still win), and the PlayMode
  walk test checks her facing every frame. A Core test turns a camera from in front of her to
  behind within 6 s at the line's pace (without it, it stays 180 degrees off).
- **The walk's state is not saved** (it starts at every load), only whether Pip has finished a walk.
- **The cheer is not dialogue:** on the Sfx bus, so it never ducks the music like a voice line.

## 6. Weak points and what is left

- Amara's look is a placeholder (see §3); Pip has no cheer clip and does not carry her own lantern in the line.
- The walk cannot wait for the crowd: where paths cross (the Green's turn, the door trips across the north sidewalk)
  walkers brush past each other for a moment (3.3 % of frames in Core's 12 minutes).
- The Abbotts' door sees fewer families (the line passes its garden on the south side). A first version also kept
  Mr. Fogg's door and sent both families to Nana Pearl's, where Pip then waited over 30 s to ring (CI run 243,
  `LaneHouseArtCaptureTests`); the line now bends round his visitors instead.
- The children wave only while the line stands (a wave while walking would slide their feet).
- The murmur and cheers have not been heard by the owner; the cheer is a pitched babble syllable and may sound thin.
- **The west lane is not on the route** (main's west lane is merged in; its doors, family and culling work beside the
  walk unchanged, and its families visit their doors as before). Joining it is not cheap: the only way from the east
  lane to the west lane is through the case block, and a line of four to seven walkers would break case 01's cap of
  three in the heart (D34). It needs either a walk that waits at the heart's gate like the crowd's groups (the walk is
  a pure function of time today) or a second, west-only line; the route takes a section with
  `LanternWalkRoute.With(section, "heart_edge")` once that is decided.

## 7. Evidence

**CI run 46222867816 (run 247), commit `5906897`: green**, EditMode 1081/1081, PlayMode 188/188, Visual 35/35
(new: `LanternWalkTests` 22 Core cases, `TheCrowdSoundsSitWithTheBedAndTheStreetNeverOnTheVoiceBus`,
`LanternWalkPlayTests` 3, `LanternWalkCaptureTests` 1). Earlier runs: 241 (the audio tests needed ffmpeg for the
crowd's voice sources; the CI static job has none, so there the committed cheer master is checked), 242 (no Unity run:
only tools changed), 243 (compiled; three failures: the import test's take count, the stick muted one frame late, and
families piling up at Nana Pearl's door, fixed by bending the line round Mr. Fogg's visitors), 246 (cancelled by 247).

Measured in run 247: Pip in the line kept within 0.57 m of her spot over 270 walking frames at 4x game speed (Core,
simulated motor: 0.01 m); the murmur on the busy lane at presence 1.0 sat at its mastered level (0 dB trim) with no
clue sounding; the end cheer came with Pip in the line and saved her spot (`neighbourhood.json`).

Frames (looked at; copies in `docs/evidence/living-street/lantern-walk/`):

| Frame | What it shows |
|---|---|
| `ci_125_lantern_walk_amara_leads.jpg` | Amara (purple jumper, bun, paper lantern) on the north sidewalk between Mr. Fogg's and Nana Pearl's paths with the candy-corn and skeleton children behind her, their lanterns lit; the cat mum's family crosses in front on its way to a door (the same grown-up body: see §3) |
| `ci_125b_lantern_walk_pip_in_line.jpg` | Pip (bat cape) walking in the line on the slabs behind the ghost child, the candy-corn child's head in the foreground, the Step out prompt over the line |
| `ci_125c_lantern_walk_cheer.jpg` | the end cheer at the start on the lane's south side: Pip at the end of the line, the ghost, candy-corn and skeleton children with their lanterns, Amara at the front; caption "Hooray! What a walk!" |

What the frames show that is weak: Amara and the cat mum read as the same person from a distance (placeholder);
the children's cheer is not readable in a still (they stand with lanterns down at 0.8 s into it); in 125b the
camera sits low behind a child, so Pip is half hidden.
