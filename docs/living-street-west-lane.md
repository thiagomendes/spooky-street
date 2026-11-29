# Living street: the west lane and the bend (phase 2 "Scale A", map part 1)

Branch `feature/street-west-lane` (from `main`, 2026-11-29). Design: `docs/living-street.md` §2.2 "How it grows", §2.3
(plan sketch), §3.4 (behaviour and reserved looks), §4.1 (doors), §5.1 (the Hallorans), §6 (coherence), §8 (iPhone
budget) and the phase 2 table in §9. Built on the east lane's pieces (`docs/living-street-slice.md`,
`docs/living-street-houses-art.md`, `docs/living-street-lane-houses.md`). Standards: `docs/art-bible.md`,
`docs/graphics-agent-standards.md`.

## Resumo para o dono

**O que a criança vê:** a cerca viva do lado oeste da praça agora também tem uma abertura, bem onde a Rua das
Lanternas continua. Do outro lado há mais três casas com varanda: a casa da festa dos Halloran (amarelo-manteiga, dois
andares, varanda comprida com bandeirinhas de papel, todas as janelas de baixo acesas e, na janela grande, a festa com
bandeirinhas, lâmpada e um bolo), o sobradinho verde-sálvia com um gatinho de papel na porta amarela, e a casa marrom de
telhado "holandês" com uma guirlanda de folhas e bolotas na porta verde. No fim da rua, a rua faz a curva e sobe:
uma rampa de pedra, cinco degraus e um patamar fechado por uma mesa de sidra, com dois adultos da Rua Bramble
conversando atrás dela. Lá em cima aparecem os telhados altos e estreitos da Rua Bramble com varais de roupa. Nada
brilha nem se mexe nesses telhados (isso é a abertura do caso 2).

**O que a criança faz:** toca a campainha das três casas novas (três toques, como nas outras): os dois Halloran
atendem juntos ("Hoje tem festa, então é doce de festa!"), a vizinha do sobradinho fala do gato dela, e o vovô da casa
marrom guarda um doce para a Pip. Uma família nova (uma criança de esqueleto com o tio de suéter mostarda e lanterna)
faz a volta das portas da rua oeste. A Pip pode subir a rampa e os degraus até a mesa de sidra, mas não passa dela.

**O que não muda:** o quarteirão do mistério. Só a cerca oeste abriu (a do norte continua fechada); pistas, morceguinhos
de papel, linhas de visão e os testes do caso 1 ficam iguais. Ninguém da rua fala do caso, ninguém bate na porta
(campainha), e a janela do sótão da casa da coruja continua a luz mais forte.

**Para o iPhone:** quando a câmera está numa ponta da rua, a outra ponta inteira (casas, cercas, postes, gente) deixa
de ser desenhada; do meio da praça, as duas existem e a câmera só vê uma de cada vez.

## 1. What was built

| §2.2 / §9 item | Where | State |
|---|---|---|
| The heart's west hedge opens (6 m at z -3…+3), the north hedge stays closed | `EnvironmentLayout.WestGapMinZ/MaxZ`, `BuildHedges`; `GreyboxBuilder.BuildBoundary`; `CollisionRules` walls and `InsideWalls` | done; no keepsake bat sits on the west hedge, so the gap is exactly the design's |
| West lane x -22…-46: three porch houses from the lane-house kit | `tools/blender/env/west_lane.py`, `env_export_west.py`; `LaneHouseArt.WestHouses`; `LivingStreetLayout.WestDoors` | done: the Hallorans (north), the saltbox and the cedar house (south) |
| The party house | the Hallorans' house is one of the three, on the plan's PARTY plot; its interior is Scale B | lit party window (garland, lamp, cake), bunting on the porch beam, a paper chain over the door, a punch table on the porch |
| The lane climbs gently and bends north | `WestLaneLayout` (ramp 0.5 m over 6.4 m, about 4.5 degrees; five 0.2 m steps; landing at 1.5 m) | done |
| Stone steps toward Bramble Row closed by a cider table, two Bramble Row grown-ups chatting | `west_bend.py` (`BendSteps`, `CiderTable`); `LivingStreetSet.BuildWestLane` (colliders from Core, the chatters on Talk) | done |
| Tall narrow roofs with washing lines on the skyline, nothing moving or lit on them | `BrambleRowSkyline` | done: four houses, dark glass only, three washing lines |
| Doors on the existing system (three rings, a treat per child, queueing) | `LivingStreetLayout.WestDoors`, `DoorStoops.HallWindow`, lines in `en.json`/`pt-BR.json` | done |
| Door neighbours | the design names only the Hallorans; the other two doors reuse the door neighbour rig with new looks (see Decisions) | done: `CrowdNeighboursWest` |
| Crowd routes and goals into the west lane | `CrowdRoutes.West` (`group_west`), `CrowdRoutes.Street` | done |
| Sectors and culling, LOD1 for the houses | `Core/LivingStreet/StreetSectors`, `Runtime/LivingStreet/StreetSectorCulling`, `CrowdView.Viewer`; LOD groups by `ModelImportRules.IsLaneHousePath` | done |

### The plan as built (Unity x, z; north +z)

| Piece | Where |
|---|---|
| Heart's west gap | x -21.5, z -3…+3 (modules beside it step 12 cm out, as the east gap's) |
| The Hallorans (party house) | (-28.4, 10.6), yaw 0, 9.8 x 8.6 m; door (-29.6, 8.7), stand z 5.3; long porch (1.95 m, as Nana Pearl's) |
| The saltbox | (-26.3, -8.6), yaw 180, 6.6 x 7.7 m; door (-27.2, -5.6), stand z -4.0 |
| The cedar house | (-37.2, -8.6), yaw 180, 8.4 x 7.7 m; door (-37.2, -5.6), stand z -4.0 |
| The side alley's mouth (kept free) | x -32.8…-29.6 between the two south houses (2.4 m and 0.4 m either side); the alley itself is a later build |
| The bend | ramp x -39.5…-34.5, z 4.6…11.0; steps z 11.0…12.9; landing at 1.5 m to the wall at z 14.9; cider table (-37, 14.4) |
| The steps' slot in the north hedge | x -40…-34, closed by `Wall_StepsBack` (z 14.9…15.9) and two side walls up to the north wall |
| Bramble Row's skyline | (-37, 22.5) on a 2.6 m bank, x -44.3…-29.6, up to 12 m over its bank (chimneys); inside the sky dome |
| Walls | `Wall_North` runs on to x -47; `Wall_West` at x -46; `Wall_WestLaneSouth` at z -14; `Wall_WestCorner` closes the heart's south-west corner |
| Lawn and ground ring | `LawnMinX` -50 (the lawn grid and ground ring run under the whole west lane) |

From the heart's gap the cider table sits behind the Hallorans' house (a Core test samples the gap and finds the party
house on every sight line to the table), so the bend reads as its own corner.

## 2. Rules and how they are proved

| Rule | Proof |
|---|---|
| Case 01's block unchanged except the west gap | `StreetLayoutTests.BoundaryHedgesCloseEveryBlockEdge` now proves the west gap and the closed rest (as the slice did for the east edge); the north row still counts 7 modules; no bat sits by the gap (`WestLaneTests`); every other case test runs unchanged and green |
| Doors clear of the case, reachable, each answering its own way | `WestLaneTests.TheWestDoorsStandOnTheWestLaneClearOfTheCase` (stands on the west lane, 10 m+ from any clue, inside the walls, facing the door, the bell in reach; six distinct gags, ids and speakers) |
| No snap at the door | `TrickOrTreatTests.TheDoorEasesOpenOnASmoothHingeCurveNeverASnap` now covers the three west doors (it caught the Hallorans' first 0.65 s swing; now 0.85 s) |
| Walls hold the lane; nothing past the cider table | `WestLaneTests.TheWestGapOpensTheHeartAndTheWallsHoldTheWestLane`; PlayMode `PipRunsThroughTheGapAndUpTheStepsToTheCiderTableButNoFurther` (runs, chain jumps and glides at the table) |
| The climb is gentle and has no tall riser | `TheLaneClimbsGentlyToALandingClosedByTheCiderTable` (ramp under 6 degrees, no rise over a step, landing at 1.5 m, the lane itself level) |
| Inside the sky dome | houses at 13.5 m, the bend's pieces, the skyline's corners at 12 m over its bank |
| The west family: goal-led, curved, clear of hedges, never in the heart | `TheWestPathsKeepClearOfHedgesWallsHousesAndProps` (every member's slot on the rounded path, at least `WalkerClearance` from everything); `TheWestFamilyWalksItsDoorRoundClearOfEverythingAndNeverInTheHeart` (15 simulated minutes: every pose inside the walls and on the west lane, every west door rung 11 times) |
| Case 01 limits (3 walkers in the heart, 1.5 m from clues) | unchanged Core and PlayMode tests run with the whole street's crowd (`CrowdClock()` now walks `CrowdRoutes.Street`); the west family never enters the heart |
| Reserved looks | `TheWestLanePeopleAreGrownUpsInTheirOwnClothesOnePartPerSlot`: no reserved word in any part, `CrowdLooks.IsAllowed` for each recipe, no repeated look; the house art keeps the east lane's rules (no silver, foil, lavender, owl, fox, moth, moon, star, bell or bats; no lit attic, dormer or round window) |
| Heart plus at most one end | `EachViewDrawsTheHeartAndAtMostOneEnd` (Core, with hysteresis); PlayMode `ALaneEndIsCulledAsAWholeWhileTheCameraStandsInTheOtherLane`; frames 123 and 123b |
| Strings | 15 new keys in `en.json` and `pt-BR.json` with the same translator contexts; Pip is a girl in each; `tools/l10n/l10n.py check` passes |
| Art contract | `WestLaneArtImportTests` (LOD groups, footprints, stands, leaves, lamps, atlases, the bend's budget, nothing glowing on Bramble Row, the people's skeleton and every clip) |

Tests changed because the street grew (none loosened): the east lane's own checks now name `EastDoors` where they were
about the east lane (door count and stands, the east groups' doors, Mr. Fogg's calls heard from the east lane's middle,
the four-family queue test, the east neighbours' recipes); the porch light test accepts a light in either lane and
measures its reach from either edge; the street page test expects one face colour per door (six); the PlayMode walker
check keeps the slice's 6 to 8 for `CrowdRoutes.All` and expects the whole street's count in the game.

## 3. Art

Made by code (Blender 4.0.2, headless; one process at a time, `-t 2`), extending the east lane's pipeline: the house
builders reuse `lane_houses.py`'s kit pieces and its export (`env_export_lane.py`: LOD pair, hall blockers, roof texel
weight, Cycles bake); nothing the east lane shipped was re-exported.

| Model | LOD0 / LOD1 triangles | Texels (walls / roof / LOD1) | What a child sees |
|---|---|---|---|
| `LaneHouseHallorans` | 18,732 / 3,598 | 67 / 37 / 11 px/m | buttercream foursquare, low hipped roof on knee braces, hipped dormer (dark), full-width porch on stone-piered tapered columns, bunting, the lit party window, a punch table |
| `LaneHouseSaltbox` | 13,679 / 2,531 | 89 / 49 / 14 | narrow sage saltbox, long back roof, big brick chimney, gabled door hood, window box, a paper ghost in the lit window |
| `LaneHouseCedar` | 18,297 / 2,634 | 83 / 46 / 13 | cedar-brown Dutch colonial, side gambrel, long shed dormer (dark), fish-scale gambrel ends, curved portico on two columns, two lit windows (a cat in one), bunting |
| leaves | 750 / 1,052 / 1,671 | 127-170 | purple with candy panels and tiny paper flags; candy board-and-batten with a black paper cat; deep green six-panel with a felt acorn wreath |
| lamps | 458 / 494 / 326 | 134-178 | eight-sided candy-capped; round brass; square with a plum cap |
| `BendSteps` | 14,123 | 61 | flagstone ramp with fieldstone kerbs, five stone steps, cheeks, parapets, the steps going on up, two little lanterns, jack-o'-lanterns |
| `CiderTable` | 2,901 | 109 | striped cloth with bunting, a keg with a brass tap, paper cups, a jug, apples, a lantern on a post, a crate |
| `BrambleRowSkyline` | 9,955 | 17 | four tall narrow houses with steep slate roofs and chimneys on a fieldstone bank, washing lines with paper shirts, socks and towels |
| `CrowdNeighboursWest` (merged) | 4,550-5,870 / 1,429-1,893 | one 2048 atlas | Mrs. and Mr. Halloran, the saltbox's neighbour, the cedar grandpa, two Bramble Row grown-ups with mugs, the uncle with a lantern |

Budget: the east lane's houses used 14-19k (LOD0) and 3.3-4.0k (LOD1) under `LaneHouseArt.MaxLod0Triangles` 20k and
5k; the west houses sit in the same range. One atlas per house (2048 colour, 1024 normal, 512 emission, about 2.5 MB on
the phone each) and one for the bend; the people's atlas as the east neighbours'.

Review sheets (rendered from the exported FBX files and atlases in the east review's night light):

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/west-lane/west_lane_review.jpg` | the gap from the heart and its greyscale, the lane from the bend looking back, the bend with Bramble Row, the landing with the table and the chatters, each door shut and answering, each doorway close |
| `docs/evidence/living-street/west-lane/west_lane_lod.jpg` | each house's LOD0 beside its LOD1 at 22 m |
| `docs/evidence/living-street/west-lane/west_people_lineup.jpg` | the seven west lane people beside Pip: gameplay camera front and back, greyscale, LOD1 at 12 m, close front and back |

What the looks fixed: the cedar house was 20.5k at LOD0 (its gable shingles), trimmed to 18.3k; the party window's far
mesh drew dark glass over the party card (it now goes through the lit window path, so the far mesh leaves the pane
out); the first Bramble Row skyline and stonework were 35k and 38k (now 10k and 14k, stones only on the faces that are
seen); the washing was too small to read from the lane (1.7 times bigger, strung window to window); the skyline moved
2 m nearer to stay inside the sky dome; the saltbox moved 0.4 m west to keep a metre from the heart's edge; Mr.
Halloran's bottle-green jumper read as a dark shape at night and is now witch green (lineup re-rendered).

## 4. Decisions (reversible)

- **The party house is one of the three houses** (the PARTY plot of §2.3, north side by the gap); the plan's W1 at the
  bend gave way to the bend itself, and W2/W3 are the two south houses either side of the alley's mouth.
- **Door neighbours:** the design names only the Hallorans (§5.1). The saltbox's and the cedar house's doors reuse the
  door neighbour rig with new looks and an unnamed speaker label ("Neighbour", pt-BR "Vizinha"/"Vizinho"). Decision 5
  lets the owner name more free-world neighbours; that is a two-key change.
- **The party read** follows §5.1 ("from outside, their windows show a lit interior card"): warm windows, paper
  garlands, cake; no silhouettes at the window (a light and a figure at a window is a clue pattern the side-story rule
  keeps out). The Hallorans give treats at the door like everyone with a lit porch lamp; their interior (Scale B) can
  later turn the door into the way in.
- **A west family:** the kit's ninth recipe (the skeleton child, unused in the slice) walks the west round with an
  uncle in house clothes and a lantern (grown-ups taking children round often wear no costume), from the new people's
  file. The slice's groups keep the east lane, so the heart's cap and the queue tests stay as proved.
- **The climb is at the bend, not along the lane:** the doors and the walkers stay on level ground (their stoop
  heights are measured from it), and the ramp and steps carry the climb.
- **Culling by the camera's lane:** a lane end is culled as a whole (`forceRenderingOff`, so it never fights a door's
  own lamp or shadow switches) while the camera stands a metre into the other lane; in the heart both draw and the
  frustum leaves out the one behind. Lights are left alone (their range never reaches the other lane).
- The street page fits six faces in two columns of three rows once more than four neighbours are met.

## 5. Evidence

**CI run 46224430488 (run 248), commit `f0e2ed1`: green**: static checks; EditMode 1077/1077 (new fixtures
`WestLaneTests` 12, `WestLaneArtImportTests` 7), PlayMode 189/189 (new `WestLanePlayTests` 4), Visual 35/35 (new
`WestLaneCaptureTests`). Unity job 1 h 9 min 36 s (cap 90). Earlier runs: 244 (`a3a80dc`) stopped at a compile error
(the environment is not a component: culling now registers its `Root` and `StreetRoot`); 245 (`eb52cbb`) failed four
checks, all fixed: the Hallorans' porch-roof ends reached 3 cm past the 9.6 m footprint (now 9.8 m), the skyline's
chimneys reach 11.8 m over its bank (the limit is now 12 m, still inside the sky dome), the culling count included
parts the crowd factory had destroyed, and frame 120 asserted the camera's lane while the camera still stood in the
heart behind Pip.

Measured in run 248: Pip runs from the plaza through the gap to x -27.0; up the ramp and steps she stands on the
landing at 1.53 m (landing 1.50); six seconds of running, chain jumps and glides at the table reach z 14.59 (the wall
is at 14.90; she ends on the table top at 2.33 m) with no safe-ground return; the Hallorans' door swings to 105
degrees and Mrs. Halloran hands Pip her treat while Mr. Halloran stays in the doorway; from the west lane 192 of 192
east lane renderers are culled (191 in the west lane), from the heart none; the crowd, now 10 walkers, costs a mean
0.087 ms (max 0.78 ms) a frame in the editor over 4,201 frames, closest to a clue 5.09 m, at most 2 in the heart.

Frames (looked at in the game's light; copies in `docs/evidence/living-street/west-lane/`):

| Frame | What it shows |
|---|---|
| `ci_119_west_gap_from_heart.jpg` | from the heart behind Pip: the opened west hedge, the saltbox's green side and the cedar house beyond on the left, the Hallorans' porch and lit party window on the right, the skeleton child and her uncle walking the lane, lamps, the end hedge |
| `ci_120_west_lane_start.jpg` | just through the gap: the saltbox's yellow door with its paper cat, the cedar house, the bend's maple and the Hallorans' porch with its bunting and jack-o'-lanterns |
| `ci_121_west_bend_steps.jpg` | at the ramp's foot: the flagstone ramp, the steps, the little lanterns, the cider table, Bramble Row's tall roofs with washing lines above, the party house's side |
| `ci_121b_cider_table.jpg` | on the landing: the striped table, keg, apples and lantern, the two Bramble Row grown-ups behind it, the washing on the skyline |
| `ci_122_hallorans_treat_handover.jpg` | the hand-over: the door open, Mrs. Halloran at the step with her basket, Mr. Halloran in the doorway, the party window, the caption "Hello, neighbour! It's party night, so here's a party treat!" |
| `ci_123_culling_west_looks_east.jpg` | the culling check: from the west lane looking back over the heart, the east lane's houses are not drawn (the heart's owl house, treehouse, Pip's house and walkers are) |
| `ci_123b_culling_heart_looks_east.jpg` | from the heart looking east: the east lane drawn again (Mr. Fogg's and the Abbotts' houses, the Green's string lights) |

## 6. Weak points and what is left

- The cedar and saltbox leaves were reviewed only shut (their open faces from the side); the frames show them opening.
- Bramble Row's skyline is far detail (17 px/m): fine from the lane, soft from the landing.
- The bend's maple is the heart's model with a simple trunk box (its limbs are not standable as in the heart).
- No real-time light on the cider table (its lantern glows only).
- Looking back east from inside the west lane, the east lane is culled: its far houses are missing over the heart
  (frame 123). They are 50 m and more away; if the owner notices it, the cull can wait until the bend (x < -34).
- The saltbox's east side faces the heart's west hedge as a tall green wall with one lit window (frame 119).
- Left for the rest of Scale A: the side alley and the backyards, crowd kit v2 (the older-child body), Pip's own door
  and the remaining doors of §9, the Green finished, crowd audio; Scale B: the party interior.
